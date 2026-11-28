using TMPro;
using UnityEngine;

namespace DTTR.UI
{
    /// <summary>
    /// Centres an icon + label pair inside a button. Text can only be measured once it's active,
    /// so the layout is done when the button is shown (and again if the label text changes).
    /// </summary>
    public sealed class IconLabel : MonoBehaviour
    {
        public TextMeshProUGUI Text;
        public RectTransform Icon;
        public float IconSize = 20f;
        public float Gap = 12f;

        string _laidOut;

        void OnEnable() => _laidOut = null;

        void LateUpdate()
        {
            if (Text == null || Icon == null || ReferenceEquals(_laidOut, Text.text)) return;
            _laidOut = Text.text;

            float textWidth = Text.GetPreferredValues(Text.text).x;
            float total = IconSize + Gap + textWidth;
            Icon.anchoredPosition = new Vector2(-total * 0.5f, 0f);
            // Text is centred in the space to the right of the icon.
            var rt = Text.rectTransform;
            rt.offsetMin = new Vector2(IconSize + Gap, rt.offsetMin.y);
        }
    }
}
