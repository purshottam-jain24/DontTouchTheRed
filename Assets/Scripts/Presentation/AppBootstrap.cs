using DTTR.Data;
using DTTR.Platform;
using DTTR.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DTTR.Presentation
{
    /// <summary>
    /// Entry point and screen router. Lives on the single object in the Main scene and builds
    /// everything else in code: camera, input, the dp-scaled canvas and the screens.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        const float FadeSeconds = 0.15f;

        AppContext _ctx;
        CanvasScaler _scaler;
        Vector2Int _screen;

        HomeScreen _home;
        GameScreen _game;
        SettingsScreen _settings;
        DailyChallengeScreen _daily;
        ScreenBase _current;
        float _fade = -1f;
        InputAction _backAction;
        bool _backPressed;

        // ── Hooks for the editor test bridge (Tools/Editor/TestBridge.cs) ──
        public static AppBootstrap Instance { get; private set; }
        /// <summary>Set by automated editor tests: the editor losing focus shouldn't pause the game.</summary>
        public static bool IgnoreFocusLoss;
        public AppContext Context => _ctx;
        public GameScreen Game => _game;
        public string CurrentScreen => _current != null ? _current.Root.name : "";
        public void GoHome() => Show(_home);
        public void Back() => OnBack();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            Screen.orientation = ScreenOrientation.Portrait;
            QualitySettings.vSyncCount = 0;
            UseHighestRefreshRate();

            SpriteFactory.Init();
            Icons.Init();
            Fonts.Load();

            Sfx.Init(gameObject);

            var store = new SaveStore();
            store.Load();
            var ads = DTTR.Ads.AdsRegistry.Create();
            Debug.Log("[App] Ads: " + ads.GetType().Name);
            _ctx = new AppContext(store, new Haptics(), ads);

            EnsureCamera();
            EnsureEventSystem();
            BuildUI();
            Show(_home);

            // Android's Back arrives as the Escape key. An action (rather than polling Keyboard.current)
            // also catches the very first press, which is the one that creates the keyboard device.
            _backAction = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            _backAction.performed += _ => _backPressed = true;
            _backAction.Enable();

            // Consent first, then the SDK preloads ads in the background. Nothing is shown at launch.
            ads.Initialize();
#if DTTR_TEST_BUILD
            gameObject.AddComponent<DevHook>();
#endif
        }

        void OnDestroy()
        {
            _backAction?.Dispose();
            _ctx?.Haptics.Dispose();
        }

        /// <summary>
        /// Phones with 90/120 Hz screens run apps at 60 Hz unless asked. Request the fastest mode and
        /// render at that rate (the game logic uses real frame time, so speed is the same either way).
        /// </summary>
        static void UseHighestRefreshRate()
        {
            RefreshRate current = Screen.currentResolution.refreshRateRatio, best = current;
            foreach (var r in Screen.resolutions)
                if (r.refreshRateRatio.value > best.value + 0.5) best = r.refreshRateRatio;
            if (best.value > current.value + 0.5)
                Screen.SetResolution(Screen.width, Screen.height, FullScreenMode.FullScreenWindow, best);
            Application.targetFrameRate = Mathf.Max(60, Mathf.RoundToInt((float)best.value));
            Debug.Log("[App] Refresh rate " + current.value.ToString("F0") + " Hz → target " + Application.targetFrameRate + " fps");
        }

        // ── Building ───────────────────────────────────────────

        static void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Background;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        void BuildUI()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _scaler = go.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referencePixelsPerUnit = 100f;
            go.AddComponent<GraphicRaycaster>();
            ApplyScale();

            var canvasRt = (RectTransform)go.transform;

            // Background fills the whole screen, including behind the status and navigation bars.
            var bg = BackgroundThemes.Register(UIFactory.Image("Background", canvasRt, null, Theme.Background), ThemeRole.Background);
            UIFactory.Fill(bg.rectTransform);

            var safe = UIFactory.Fill(UIFactory.Rect("SafeArea", canvasRt));
            safe.gameObject.AddComponent<SafeAreaFitter>();

            _home = new HomeScreen(safe, _ctx, OnPlay, OnShieldPlay, () => Show(_daily), () => Show(_settings));
            _game = new GameScreen(safe, _ctx, () => Show(_home));
            _settings = new SettingsScreen(safe, _ctx, () => Show(_home));
            _daily = new DailyChallengeScreen(safe, _ctx, () => Show(_home), OnStartDaily);
        }

        void ApplyScale()
        {
            _screen = new Vector2Int(Screen.width, Screen.height);
            _scaler.scaleFactor = DisplayScale.Density();
        }

        // ── Navigation ─────────────────────────────────────────

        void OnPlay()
        {
            Show(_game);
            _game.Begin(daily: false);
        }

        /// <summary>Home's "Start with a shield": show the rewarded ad, then play with a shield if earned.</summary>
        void OnShieldPlay()
        {
            _ctx.Ads.ShowRewarded(earned =>
            {
                if (!earned) { _home.OnShow(); return; } // ad skipped or failed: stay on Home
                Show(_game);
                _game.Begin(daily: false, shield: true);
            });
        }

        void OnStartDaily()
        {
            Show(_game);
            _game.Begin(daily: true);
        }

        void Show(ScreenBase next)
        {
            if (_current == next) return;
            if (_current != null)
            {
                _current.OnHide();
                _current.Root.gameObject.SetActive(false);
            }
            _current = next;
            next.Root.gameObject.SetActive(true);
            next.OnShow();
            next.Group.alpha = 0f;
            _fade = 0f;
        }

        // ── Frame ──────────────────────────────────────────────

        void Update()
        {
            // Rescale if the window/screen size changes (e.g. resizing the editor's Game view).
            if (Screen.width != _screen.x || Screen.height != _screen.y) ApplyScale();

            float dt = Time.unscaledDeltaTime;

            if (_fade >= 0f)
            {
                _fade += dt;
                _current.Group.alpha = Mathf.Clamp01(_fade / FadeSeconds);
                if (_fade >= FadeSeconds) _fade = -1f;
            }

            _current.Tick(dt);
            _ctx.Ads.Tick(dt);

            if (_backPressed)
            {
                _backPressed = false;
                OnBack();
            }
        }

        void OnBack()
        {
            if (_current.OnBack()) return;
            if (_current == _home) AndroidSystem.MoveToBackground();
            else Show(_home);
        }

        // ── App lifecycle ──────────────────────────────────────

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            _game.OnAppPaused();
            _ctx.Save();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && !IgnoreFocusLoss) _game.OnAppPaused();
        }
    }
}
