#if DTTR_TEST_BUILD
using System.IO;
using System.Text;
using DTTR.Game;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DTTR.Presentation
{
    /// <summary>
    /// On-device test hook, compiled only into test builds (DTTR_TEST_BUILD). It reads commands
    /// that adb writes to devcmd.txt in the app's files folder and appends results to devout.txt
    /// (and logcat, tag "Unity", prefix [DevHook]). Real touches come from `adb shell input tap`;
    /// this hook only reports where things are on screen and can auto-play for long runs.
    ///
    /// Commands: state · pos safe|red · where Canvas/Path · autoplay SECONDS · tapred · perf SECONDS
    /// </summary>
    public sealed class DevHook : MonoBehaviour
    {
        string _cmdPath, _outPath;
        float _poll;
        float _autoplayUntil = -1f;
        int _autoTaps;
        bool _tapRed;
        bool _touchLog;

        // perf sampling
        float _perfUntil = -1f, _perfTime, _worstMs;
        int _perfFrames, _slowFrames, _gcStart;
        long _monoStart;

        void Awake()
        {
            _cmdPath = Path.Combine(Application.persistentDataPath, "devcmd.txt");
            _outPath = Path.Combine(Application.persistentDataPath, "devout.txt");
            Out("ready " + Application.version + " " + Screen.width + "x" + Screen.height);
        }

        void Out(string line)
        {
            Debug.Log("[DevHook] " + line);
            try { File.AppendAllText(_outPath, line + "\n"); } catch { /* ignore */ }
        }

        void Update()
        {
            _poll -= Time.unscaledDeltaTime;
            if (_poll <= 0f)
            {
                _poll = 0.05f;
                if (File.Exists(_cmdPath))
                {
                    string[] lines;
                    try { lines = File.ReadAllLines(_cmdPath); File.Delete(_cmdPath); }
                    catch { lines = null; }
                    if (lines != null)
                        foreach (string l in lines)
                            if (l.Trim().Length > 0) Execute(l.Trim());
                }
            }
            RunActions();
            SamplePerf();
            if (_touchLog)
            {
                var ts = UnityEngine.InputSystem.Touchscreen.current;
                if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
                {
                    Vector2 p = ts.primaryTouch.position.ReadValue();
                    var d = ToDevice(p);
                    Out("touch unity=" + p.x.ToString("F0") + "," + p.y.ToString("F0") + " asDevice=" + d.x + "," + d.y);
                }
            }
        }

        void Execute(string cmd)
        {
            string[] p = cmd.Split(' ');
            string arg = p.Length > 1 ? cmd.Substring(p[0].Length + 1) : "";
            switch (p[0])
            {
                case "state": Out(State()); break;
                case "pos": Out(Pos(arg == "red")); break;
                case "where": Out(Where(arg)); break;
                case "autoplay":
                    _autoplayUntil = Time.realtimeSinceStartup + float.Parse(arg);
                    _autoTaps = 0;
                    break;
                case "tapred": _tapRed = true; break;
                case "touchlog": _touchLog = arg != "off"; Out("touchlog " + _touchLog); break;
                case "perf":
                    _perfUntil = Time.realtimeSinceStartup + float.Parse(arg);
                    _perfTime = _worstMs = 0f;
                    _perfFrames = _slowFrames = 0;
                    _gcStart = System.GC.CollectionCount(0);
                    _monoStart = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                    break;
                default: Out("error unknown command: " + cmd); break;
            }
        }

        static GameEngine Engine => AppBootstrap.Instance != null ? AppBootstrap.Instance.Game.Engine : null;

        string State()
        {
            var app = AppBootstrap.Instance;
            var e = Engine;
            var d = app.Context.Data;
            var ads = app.Context.Ads;
            var sb = new StringBuilder("state");
            sb.Append(" screen=").Append(app.CurrentScreen);
            sb.Append(" game=").Append(e.State).Append(" score=").Append(e.Score).Append(" level=").Append(e.Level);
            sb.Append(" revivesLeft=").Append(e.RevivesLeft).Append(" shield=").Append(e.ShieldActive);
            sb.Append(" best=").Append(d.bestScore).Append(" games=").Append(d.gamesPlayed);
            sb.Append(" sinceInterstitial=").Append(d.gamesSinceInterstitial).Append(" firstSession=").Append(app.Context.FirstSessionToday);
            sb.Append(" achievements=").Append(d.achievements).Append(" sound=").Append(d.soundOn).Append(" music=").Append(d.musicOn);
            sb.Append(" vibration=").Append(d.vibrationOn).Append(" theme=").Append(d.themeIndex);
            sb.Append(" rewardedReady=").Append(ads.IsRewardedReady).Append(" interstitialReady=").Append(ads.IsInterstitialReady);
            sb.Append(" privacyRequired=").Append(ads.PrivacyOptionsRequired);
            sb.Append(" fpsTarget=").Append(Application.targetFrameRate);
            sb.Append(" unityScreen=").Append(Screen.width).Append('x').Append(Screen.height);
            sb.Append(" physical=").Append(Display.main.systemWidth).Append('x').Append(Display.main.systemHeight);
            sb.Append(" safe=").Append(Screen.safeArea);
            return sb.ToString();
        }

        /// <summary>Converts a Unity screen point (y up) to the device's touch coordinates (y down).</summary>
        static Vector2Int ToDevice(Vector2 screen)
        {
            float sx = (float)Display.main.systemWidth / Screen.width;
            float sy = (float)Display.main.systemHeight / Screen.height;
            return new Vector2Int(Mathf.RoundToInt(screen.x * sx), Mathf.RoundToInt((Screen.height - screen.y) * sy));
        }

        /// <summary>Touch coordinates of a circle with plenty of time left, for `adb shell input tap`.</summary>
        string Pos(bool red)
        {
            var e = Engine;
            var input = FindAnyObjectByType<PlayAreaInput>();
            if (e == null || input == null || e.State != GameState.Playing) return "pos none (not playing)";
            Circle best = null;
            float bestLeft = 0f;
            for (int i = 0; i < GameEngine.PoolSize; i++)
            {
                var c = e.GetCircle(i);
                if (!c.Active || c.IsSafe == red || c.AgeMs < 60f) continue;
                float left = c.LifetimeMs - c.AgeMs;
                if (left > bestLeft) { bestLeft = left; best = c; }
            }
            if (best == null) return "pos none";
            Vector3 world = input.Layer.TransformPoint(new Vector3(best.X, best.Y, 0f));
            var p = ToDevice(RectTransformUtility.WorldToScreenPoint(null, world));
            return "pos " + p.x + " " + p.y + " kind=" + best.Kind + " leftMs=" + (int)bestLeft + " score=" + e.Score;
        }

        string Where(string path)
        {
            var go = GameObject.Find(path);
            if (go == null || !go.activeInHierarchy) return "where none " + path;
            var rt = (RectTransform)go.transform;
            Vector3 world = rt.TransformPoint(rt.rect.center);
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, world);
            var p = ToDevice(sp);
            return "where " + p.x + " " + p.y + " " + path + " unity=" + sp.x.ToString("F0") + "," + sp.y.ToString("F0") +
                   " parent=" + (go.transform.parent != null ? go.transform.parent.name : "-");
        }

        void RunActions()
        {
            var e = Engine;
            if (e == null) return;
            if (_autoplayUntil >= 0f)
            {
                if (Time.realtimeSinceStartup > _autoplayUntil || e.State == GameState.GameOver)
                {
                    Out("autoplay done taps=" + _autoTaps + " score=" + e.Score + " level=" + e.Level + " state=" + e.State);
                    _autoplayUntil = -1f;
                }
                else if (Tap(e, safe: true, 90f)) _autoTaps++;
            }
            if (_tapRed && Tap(e, safe: false, 150f))
            {
                _tapRed = false;
                Out("tapped red state=" + e.State + " score=" + e.Score);
            }
        }

        /// <summary>Taps through the same PlayAreaInput handler a real touch uses.</summary>
        static bool Tap(GameEngine e, bool safe, float minAgeMs)
        {
            if (e.State != GameState.Playing) return false;
            var input = FindAnyObjectByType<PlayAreaInput>();
            if (input == null) return false;
            for (int i = 0; i < GameEngine.PoolSize; i++)
            {
                var c = e.GetCircle(i);
                if (!c.Active || c.IsSafe != safe || c.AgeMs < minAgeMs) continue;
                Vector3 world = input.Layer.TransformPoint(new Vector3(c.X, c.Y, 0f));
                var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, world) };
                ExecuteEvents.Execute(input.gameObject, data, ExecuteEvents.pointerDownHandler);
                return true;
            }
            return false;
        }

        void SamplePerf()
        {
            if (_perfUntil < 0f) return;
            float ms = Time.unscaledDeltaTime * 1000f;
            _perfFrames++;
            _perfTime += Time.unscaledDeltaTime;
            if (ms > _worstMs) _worstMs = ms;
            float budget = 1000f / Mathf.Max(30, Application.targetFrameRate);
            if (ms > budget * 1.5f) _slowFrames++;
            if (Time.realtimeSinceStartup < _perfUntil) return;
            _perfUntil = -1f;
            Out("perf frames=" + _perfFrames + " avgFps=" + (_perfFrames / _perfTime).ToString("F1") +
                " worstMs=" + _worstMs.ToString("F1") + " slowFrames=" + _slowFrames +
                " gcCollections=" + (System.GC.CollectionCount(0) - _gcStart) +
                " monoDeltaKB=" + ((UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - _monoStart) / 1024));
        }
    }
}
#endif
