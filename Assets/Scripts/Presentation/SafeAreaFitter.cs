using UnityEngine;

namespace DTTR.Presentation
{
    /// <summary>
    /// Keeps its RectTransform inside <see cref="Screen.safeArea"/>, clear of notches,
    /// camera cut-outs, the status bar and the gesture/navigation bar.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _applied;
        Vector2Int _screen;

        public event System.Action Changed;

        void OnEnable() => Apply(force: true);
        void Update() => Apply(force: false);

        void Apply(bool force)
        {
            Rect safe = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == _applied && screen == _screen) return;
            _applied = safe;
            _screen = screen;
            if (screen.x <= 0 || screen.y <= 0) return;

            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            rt.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Changed?.Invoke();
        }
    }
}
