using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using DTTR.Game;
using DTTR.Presentation;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DTTR.EditorTools
{
    /// <summary>
    /// Lets automated tooling drive the open editor through files, for testing without clicking.
    /// Write commands (one per line) to Temp/DTTRBridge/queue.txt; results are appended to
    /// Temp/DTTRBridge/out.log. The queue survives domain reloads (compiles).
    ///
    /// Commands:
    ///   refresh                 import changed files and recompile
    ///   test                    run all EditMode tests
    ///   resolve                 re-resolve packages after editing Packages/manifest.json
    ///   play / stop             enter / exit Play mode (play also stops focus-loss pausing)
    ///   wait SECONDS            pause the queue
    ///   click PATH              invoke a Button's onClick (path under the Canvas, e.g. SafeArea/HomeScreen/Column/Play)
    ///   shot NAME               save a Game view screenshot to Temp/DTTRBridge/NAME.png
    ///   tapsafe COUNT           tap that many green/blue circles (through the real input handler)
    ///   tapred                  tap a red circle (waits for one)
    ///   autoplay SECONDS        tap every safe circle for a while
    ///   state                   print screen, game state and save data
    ///   resetsave / setbest N   edit the save file (only outside Play mode)
    ///   viewsize W H            set the Game view to a fixed resolution (e.g. 720 1600 for a phone)
    ///   back                    Android back button
    ///   fakeads MODE            before play: "fill" (instant rewarded + interstitials), "nofill", or "off" (real AdMob)
    ///   adstate                 print ad readiness
    ///   notfirstsession         mark today as already played (so interstitials are allowed); outside Play mode
    ///   extclick                press the first visible button outside our UI (consent form, placeholder ads)
    ///   echo TEXT               write TEXT to the log
    /// </summary>
    [InitializeOnLoad]
    public static class TestBridge
    {
        const string Dir = "Temp/DTTRBridge";
        const string QueuePath = Dir + "/queue.txt";
        const string OutPath = Dir + "/out.log";

        static double _waitUntil;
        static Func<bool> _waitFor;
        static double _waitForDeadline;
        static string _waitLabel;
        static double _nextPoll;

        // Running actions during Play mode.
        static float _autoplayUntil = -1f;
        static int _tapSafeLeft;
        static bool _tapRedPending;
        static double _actionDeadline;
        static int _autoTaps;

        static TestBridge()
        {
            Directory.CreateDirectory(Dir);
            EditorApplication.update += Update;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
            Application.logMessageReceived += OnLog;
        }

        // ── Logging ────────────────────────────────────────────

        static void Out(string line)
        {
            File.AppendAllText(OutPath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + line + "\n");
        }

        static readonly HashSet<string> SeenErrors = new HashSet<string>();

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            string key = type + message;
            if (!SeenErrors.Add(key)) return;
            Out("[" + type + "] " + message + "\n" + stack);
        }

        static void OnAssemblyCompiled(string assembly, CompilerMessage[] messages)
        {
            foreach (var m in messages)
                if (m.type == CompilerMessageType.Error)
                    Out("[CompileError] " + m.file + "(" + m.line + "): " + m.message);
        }

        // ── Queue ──────────────────────────────────────────────

        static string PopCommand()
        {
            if (!File.Exists(QueuePath)) return null;
            var lines = new List<string>(File.ReadAllLines(QueuePath));
            while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[0])) lines.RemoveAt(0);
            if (lines.Count == 0)
            {
                File.Delete(QueuePath);
                return null;
            }
            string cmd = lines[0].Trim();
            lines.RemoveAt(0);
            if (lines.Count == 0) File.Delete(QueuePath);
            else File.WriteAllLines(QueuePath, lines);
            return cmd;
        }

        static void Update()
        {
            RunPlayActions();

            double now = EditorApplication.timeSinceStartup;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (now < _waitUntil) return;
            if (_waitFor != null)
            {
                if (_waitFor()) { _waitFor = null; }
                else if (now > _waitForDeadline) { Out("[Timeout] " + _waitLabel); _waitFor = null; }
                else return;
            }
            if (IsActionRunning()) return;
            if (now < _nextPoll) return;
            _nextPoll = now + 0.2;

            string cmd = PopCommand();
            if (cmd == null) return;
            Out("> " + cmd);
            try { Execute(cmd); }
            catch (Exception e) { Out("[BridgeError] " + e); }
        }

        static void WaitFor(string label, Func<bool> condition, double timeout)
        {
            _waitLabel = label;
            _waitFor = condition;
            _waitForDeadline = EditorApplication.timeSinceStartup + timeout;
        }

        static void Execute(string cmd)
        {
            string[] parts = cmd.Split(new[] { ' ' }, 2);
            string arg = parts.Length > 1 ? parts[1].Trim() : "";
            switch (parts[0])
            {
                case "echo": Out(arg); break;
                case "refresh":
                    SeenErrors.Clear();
                    AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                    _waitUntil = EditorApplication.timeSinceStartup + 1.0;
                    WaitFor("refresh", () => !EditorApplication.isCompiling && !EditorApplication.isUpdating, 300);
                    Out("refresh requested (results above/below; a compile reloads the bridge)");
                    break;
                case "test": RunTests(); break;
                case "resolve":
                    UnityEditor.PackageManager.Client.Resolve();
                    _waitUntil = EditorApplication.timeSinceStartup + 2.0;
                    WaitFor("package resolve", () => !EditorApplication.isCompiling && !EditorApplication.isUpdating, 600);
                    Out("package resolve requested");
                    break;
                case "play":
                    SeenErrors.Clear();
                    // The test runner may leave a temporary scene open: always play the game scene.
                    if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Main.unity")
                        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
                    AppBootstrap.IgnoreFocusLoss = true;
                    PlayerSettings.runInBackground = true;
                    EditorApplication.EnterPlaymode();
                    WaitFor("enter play mode", () => EditorApplication.isPlaying && AppBootstrap.Instance != null, 60);
                    _waitUntil = EditorApplication.timeSinceStartup + 0.5;
                    break;
                case "stop":
                    EditorApplication.ExitPlaymode();
                    AppBootstrap.IgnoreFocusLoss = false;
                    WaitFor("exit play mode", () => !EditorApplication.isPlaying, 60);
                    break;
                case "wait":
                    _waitUntil = EditorApplication.timeSinceStartup + double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "click": Click(arg); break;
                case "shot": Shot(arg); break;
                case "tapsafe": _tapSafeLeft = int.Parse(arg); _actionDeadline = EditorApplication.timeSinceStartup + 30; break;
                case "tapred": _tapRedPending = true; _actionDeadline = EditorApplication.timeSinceStartup + 60; break;
                case "autoplay":
                    _autoTaps = 0;
                    StartGcStats();
                    _autoplayUntil = Time.realtimeSinceStartup + float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    _actionDeadline = EditorApplication.timeSinceStartup + 600;
                    break;
                case "state": Out(State()); break;
                case "fakeads":
                    FakeAds.Shown = 0;
                    DTTR.Ads.AdsRegistry.Override = arg == "off" ? null
                        : (Func<DTTR.Ads.IAdsManager>)(() => new FakeAds(fill: arg != "nofill"));
                    Out("ads: " + (arg == "off" ? "real AdMob" : "fake, " + arg));
                    break;
                case "adstate":
                {
                    var app = AppBootstrap.Instance;
                    if (app == null) { Out("[BridgeError] not playing"); break; }
                    var ads = app.Context.Ads;
                    Out("ads=" + ads.GetType().Name + " rewardedReady=" + ads.IsRewardedReady +
                        " interstitialReady=" + ads.IsInterstitialReady + " privacyRequired=" + ads.PrivacyOptionsRequired +
                        " fakeShown=" + FakeAds.Shown + " firstSessionToday=" + app.Context.FirstSessionToday);
                    break;
                }
                case "extclick":
                {
                    Button found = null;
                    foreach (var b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                    {
                        if (!b.gameObject.activeInHierarchy || b.transform.root.name == "Canvas") continue;
                        found = b;
                        break;
                    }
                    if (found == null) { Out("extclick: no external button visible"); break; }
                    Out("extclick: " + found.transform.root.name + "/" + found.name);
                    found.onClick.Invoke();
                    _waitUntil = EditorApplication.timeSinceStartup + 0.5;
                    break;
                }
                case "notfirstsession":
                    EditSave(d => { d.lastSessionDay = DTTR.Game.DailyChallenge.DayKey(DateTime.Now); return d; });
                    break;
                case "back":
                    AppBootstrap.Instance.Back();
                    _waitUntil = EditorApplication.timeSinceStartup + 0.3;
                    break;
                case "viewsize":
                {
                    var wh = arg.Split(' ');
                    SetViewSize(int.Parse(wh[0]), int.Parse(wh[1]));
                    break;
                }
                case "resetsave": EditSave(d => { var fresh = new DTTR.Data.SaveData(); return fresh; }); break;
                case "setbest": EditSave(d => { d.bestScore = int.Parse(arg); return d; }); break;
                default: Out("[BridgeError] unknown command: " + cmd); break;
            }
        }

        // ── Tests ──────────────────────────────────────────────

        sealed class TestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor tests) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed)
                    Out("[TestFailed] " + result.FullName + "\n" + result.Message);
            }
            public void RunFinished(ITestResultAdaptor result)
            {
                Out("[Tests] passed " + result.PassCount + ", failed " + result.FailCount +
                    ", skipped " + result.SkipCount + " (" + result.Duration.ToString("F1") + " s)");
                _testsRunning = false;
                // The runner still restores the previous scene after this callback; give it time.
                _waitUntil = EditorApplication.timeSinceStartup + 3.0;
            }
        }

        static bool _testsRunning;
        static TestRunnerApi _api;

        static void RunTests()
        {
            if (_api == null)
            {
                _api = ScriptableObject.CreateInstance<TestRunnerApi>();
                _api.RegisterCallbacks(new TestCallbacks());
            }
            _testsRunning = true;
            _api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
            WaitFor("tests", () => !_testsRunning, 300);
        }

        // ── UI and game actions ────────────────────────────────

        static void Click(string path)
        {
            var go = GameObject.Find("Canvas/" + path);
            if (go == null || !go.activeInHierarchy) { Out("[BridgeError] not found or not visible: " + path); return; }
            var button = go.GetComponent<Button>();
            if (button == null) { Out("[BridgeError] no Button on " + path); return; }
            button.onClick.Invoke();
            _waitUntil = EditorApplication.timeSinceStartup + 0.3;
        }

        static void Shot(string name)
        {
            if (!EditorApplication.isPlaying) { Out("[BridgeError] shot needs Play mode"); return; }
            string path = Path.GetFullPath(Path.Combine(Dir, name + ".png"));
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            WaitFor("screenshot " + name, () => File.Exists(path), 10);
            Out("screenshot " + path);
        }

        static bool IsActionRunning()
        {
            if (_autoplayUntil < 0f && _tapSafeLeft <= 0 && !_tapRedPending) return false;
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > _actionDeadline)
            {
                Out("[Action] stopped (left: safe " + _tapSafeLeft + ", red " + _tapRedPending + ")");
                _autoplayUntil = -1f; _tapSafeLeft = 0; _tapRedPending = false;
                return false;
            }
            return true;
        }

        static void RunPlayActions()
        {
            if (!EditorApplication.isPlaying) return;
            var app = AppBootstrap.Instance;
            if (app == null) return;
            var engine = app.Game.Engine;

            if (_autoplayUntil >= 0f)
            {
                if (Time.realtimeSinceStartup > _autoplayUntil || engine.State == GameState.GameOver)
                {
                    Out("autoplay done: taps " + _autoTaps + ", score " + engine.Score + ", level " + engine.Level + ", state " + engine.State);
                    Out(StopGcStats());
                    _autoplayUntil = -1f;
                }
                else
                {
                    SampleGc();
                    if (TapCircle(engine, safe: true, minAgeMs: 90f)) _autoTaps++;
                }
                return;
            }
            if (_tapSafeLeft > 0 && TapCircle(engine, safe: true, minAgeMs: 90f))
            {
                _tapSafeLeft--;
                if (_tapSafeLeft == 0) Out("tapsafe done: score " + engine.Score);
            }
            if (_tapRedPending && TapCircle(engine, safe: false, minAgeMs: 150f))
            {
                _tapRedPending = false;
                Out("tapped red: state " + engine.State + ", score " + engine.Score);
            }
        }

        /// <summary>Taps the first matching circle through the real PlayAreaInput handler.</summary>
        static bool TapCircle(GameEngine engine, bool safe, float minAgeMs)
        {
            if (engine.State != GameState.Playing) return false;
            var input = UnityEngine.Object.FindAnyObjectByType<PlayAreaInput>();
            if (input == null) return false;
            for (int i = 0; i < GameEngine.PoolSize; i++)
            {
                var c = engine.GetCircle(i);
                if (!c.Active || c.IsSafe != safe || c.AgeMs < minAgeMs) continue;
                Vector3 world = input.Layer.TransformPoint(new Vector3(c.X, c.Y, 0f));
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
                var data = new PointerEventData(EventSystem.current) { position = screen };
                ExecuteEvents.Execute(input.gameObject, data, ExecuteEvents.pointerDownHandler);
                return true;
            }
            return false;
        }

        // GC allocation sampling (main thread, whole editor player loop, includes the bridge's own taps).
        static UnityEngine.Profiling.Recorder _gcRecorder;
        static int _gcFrames, _gcFramesWithAlloc, _gcMaxPerFrame, _lastFrame;
        static long _gcTotal;

        static void StartGcStats()
        {
            _gcRecorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            _gcRecorder.enabled = true;
            _gcFrames = _gcFramesWithAlloc = _gcMaxPerFrame = 0;
            _gcTotal = 0;
            _lastFrame = Time.frameCount;
        }

        static void SampleGc()
        {
            if (_gcRecorder == null || Time.frameCount == _lastFrame) return;
            _lastFrame = Time.frameCount;
            int n = _gcRecorder.sampleBlockCount; // GC.Alloc calls in the last completed frame
            _gcFrames++;
            _gcTotal += n;
            if (n > 0) _gcFramesWithAlloc++;
            if (n > _gcMaxPerFrame) _gcMaxPerFrame = n;
        }

        static string StopGcStats()
        {
            if (_gcRecorder == null) return "gc: no data";
            _gcRecorder.enabled = false;
            return "gc: frames " + _gcFrames + ", frames with allocations " + _gcFramesWithAlloc +
                   ", total allocation calls " + _gcTotal + ", max per frame " + _gcMaxPerFrame;
        }

        static string State()
        {
            var sb = new StringBuilder();
            sb.Append("playing=").Append(EditorApplication.isPlaying);
            var app = AppBootstrap.Instance;
            if (EditorApplication.isPlaying && app != null)
            {
                var e = app.Game.Engine;
                sb.Append(" screen=").Append(app.CurrentScreen)
                  .Append(" game=").Append(e.State).Append(" score=").Append(e.Score)
                  .Append(" level=").Append(e.Level).Append(" circles=").Append(e.ActiveCount)
                  .Append(" bounds=").Append(e.Width.ToString("F0")).Append('x').Append(e.Height.ToString("F0"))
                  .Append(" screenPx=").Append(Screen.width).Append('x').Append(Screen.height)
                  .Append("\n  save=").Append(JsonUtility.ToJson(app.Context.Data));
                sb.Append("\n  active overlays:");
                foreach (var name in new[] { "PauseOverlay", "GameOverOverlay", "HowToPlay", "AboutDialog", "AchievementsDialog" })
                {
                    var go = GameObject.Find(name);
                    if (go != null) sb.Append(' ').Append(name);
                }
            }
            return sb.ToString();
        }

        /// <summary>Selects (adding if needed) a fixed Game view resolution. Uses editor internals via reflection.</summary>
        static void SetViewSize(int w, int h)
        {
            var asm = typeof(Editor).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instance = singleton.GetProperty("instance").GetValue(null);
            var groupType = sizesType.GetProperty("currentGroupType").GetValue(instance);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new[] { groupType });
            var groupT = group.GetType();

            string name = "DTTR " + w + "x" + h;
            int index = Array.FindIndex((string[])groupT.GetMethod("GetDisplayTexts").Invoke(group, null), t => t.StartsWith(name));
            if (index < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var kindType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { kindType, typeof(int), typeof(int), typeof(string) });
                var size = ctor.Invoke(new object[] { Enum.Parse(kindType, "FixedResolution"), w, h, name });
                groupT.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                index = Array.FindIndex((string[])groupT.GetMethod("GetDisplayTexts").Invoke(group, null), t => t.StartsWith(name));
            }

            var gameViewType = asm.GetType("UnityEditor.GameView");
            var gameView = EditorWindow.GetWindow(gameViewType, false, null, false);
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var select = gameViewType.GetMethod("SizeSelectionCallback", any);
            if (select != null) select.Invoke(gameView, new object[] { index, null });
            else gameViewType.GetProperty("selectedSizeIndex", any).SetValue(gameView, index);
            gameView.Repaint();
            Out("game view size " + w + "x" + h + " (index " + index + ")");
        }

        /// <summary>Instant, always-filled (or never-filled) ads for automated tests.</summary>
        sealed class FakeAds : DTTR.Ads.IAdsManager
        {
            public static int Shown;
            readonly bool _fill;
            public FakeAds(bool fill) { _fill = fill; }
            public void Initialize() { }
            public void Tick(float dt) { }
            public bool IsRewardedReady => _fill;
            public void ShowRewarded(Action<bool> done) { Shown++; Out("[FakeAds] rewarded shown"); done(_fill); }
            public bool IsInterstitialReady => _fill;
            public void ShowInterstitial(Action closed) { Shown++; Out("[FakeAds] interstitial shown"); closed(); }
            public bool PrivacyOptionsRequired => false;
            public void ShowPrivacyOptions(Action closed) => closed?.Invoke();
        }

        static void EditSave(Func<DTTR.Data.SaveData, DTTR.Data.SaveData> edit)
        {
            if (EditorApplication.isPlaying) { Out("[BridgeError] stop Play mode before editing the save"); return; }
            var store = new DTTR.Data.SaveStore();
            store.Load();
            var data = edit(store.Data);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data), store.Data);
            store.Save();
            Out("save now: " + JsonUtility.ToJson(store.Data));
        }
    }
}
