using DTTR.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>On/off switch (52 × 30 dp) with a sliding knob, as in the Settings mockup.</summary>
    public sealed class ToggleSwitch : MonoBehaviour
    {
        const float W = 52f, H = 30f, Knob = 22f, Slide = 0.12f;

        Image _track;
        Image _outline;
        Image _knob;
        bool _on;
        float _pos;  // 0 = off, 1 = on (animated)

        public System.Action<bool> Changed;
        public bool On => _on;

        public static ToggleSwitch Create(Transform parent, bool on, System.Action<bool> changed)
        {
            var track = UIFactory.Panel("Switch", parent, Theme.Border, H * 0.5f, raycast: true);
            track.rectTransform.sizeDelta = new Vector2(W, H);
            var t = track.gameObject.AddComponent<ToggleSwitch>();
            t._track = track;
            t._outline = UIFactory.Outline(track.transform, Color.clear, H * 0.5f);
            t._knob = UIFactory.Image("Knob", track.transform, SpriteFactory.Disc, Color.white);
            UIFactory.Place(t._knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Knob, Knob));
            UIFactory.Clickable(track, t.Flip);
            t._on = on;
            t._pos = on ? 1f : 0f;
            t.Changed = changed;
            t.Apply();
            return t;
        }

        /// <summary>Set without animation or callback (e.g. when another screen changed the value).</summary>
        public void Set(bool on)
        {
            _on = on;
            _pos = on ? 1f : 0f;
            Apply();
        }

        void Flip()
        {
            _on = !_on;
            Changed?.Invoke(_on);
        }

        void Update()
        {
            float target = _on ? 1f : 0f;
            if (Mathf.Approximately(_pos, target)) return;
            _pos = Mathf.MoveTowards(_pos, target, Time.unscaledDeltaTime / Slide);
            Apply();
        }

        void Apply()
        {
            float x = Mathf.Lerp(H * 0.5f, W - H * 0.5f, _pos);
            _knob.rectTransform.anchoredPosition = new Vector2(x, 0f);
            _track.color = Color.Lerp(Theme.Border, Theme.Green, _pos);
            _outline.color = Theme.WithAlpha(Theme.Green, _pos);
            _knob.color = Color.Lerp(Theme.TextSecondary, Theme.OnColor, _pos);
        }
    }
}
