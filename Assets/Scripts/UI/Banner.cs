using TMPro;
using UnityEngine;

namespace DTTR.UI
{
    /// <summary>
    /// Small non-blocking card at the bottom of the play area, used for "Level up" and
    /// (later) achievement unlocks. Messages queue up and each shows for about 1.5 s.
    /// </summary>
    public sealed class Banner
    {
        const float ShowSeconds = 1.5f;
        const float FadeSeconds = 0.18f;
        const int QueueSize = 4;

        readonly RectTransform _root;
        readonly CanvasGroup _group;
        readonly TextMeshProUGUI _title;
        readonly TextMeshProUGUI _body;
        readonly UnityEngine.UI.Image _accent;

        readonly string[] _titles = new string[QueueSize];
        readonly string[] _bodies = new string[QueueSize];
        readonly Color[] _colors = new Color[QueueSize];
        int _head, _count;
        float _time = -1f;

        public Banner(RectTransform parent)
        {
            var card = UIFactory.Panel("Banner", parent, Theme.Surface, Theme.RadiusCard);
            _root = card.rectTransform;
            UIFactory.Place(_root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(300f, 60f));
            UIFactory.Outline(_root, Theme.Border, Theme.RadiusCard);
            _group = card.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            _accent = UIFactory.Panel("Accent", _root, Color.white, 2f);
            UIFactory.Place(_accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(4f, 28f));

            _title = UIFactory.Label("Title", _root, "LEVEL UP", Color.white, TextAlignmentOptions.Left);
            UIFactory.Place(_title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -11f), new Vector2(250f, 16f));
            _body = UIFactory.Text("Body", _root, "", Fonts.SemiBold, 16f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Place(_body.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 10f), new Vector2(250f, 22f));

            _root.gameObject.SetActive(false);
        }

        public void Enqueue(string title, string body, Color color)
        {
            if (_count == QueueSize) { _head = (_head + 1) % QueueSize; _count--; }
            int i = (_head + _count) % QueueSize;
            _titles[i] = title;
            _bodies[i] = body;
            _colors[i] = color;
            _count++;
            if (_time < 0f) ShowNext();
        }

        public void Clear()
        {
            _count = 0;
            _time = -1f;
            _root.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (_time < 0f) return;
            _time += dt;
            float total = ShowSeconds + FadeSeconds * 2f;
            float a = _time < FadeSeconds ? _time / FadeSeconds
                    : _time > total - FadeSeconds ? (total - _time) / FadeSeconds
                    : 1f;
            _group.alpha = Mathf.Clamp01(a);
            _root.anchoredPosition = new Vector2(0f, 20f - 10f * (1f - Mathf.Clamp01(a)));

            if (_time >= total)
            {
                _time = -1f;
                _root.gameObject.SetActive(false);
                if (_count > 0) ShowNext();
            }
        }

        void ShowNext()
        {
            _title.text = _titles[_head];
            _title.color = _colors[_head];
            _accent.color = _colors[_head];
            _body.text = _bodies[_head];
            _head = (_head + 1) % QueueSize;
            _count--;
            _time = 0f;
            _group.alpha = 0f;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
        }
    }
}
