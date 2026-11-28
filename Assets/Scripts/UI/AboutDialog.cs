using TMPro;
using UnityEngine;

namespace DTTR.UI
{
    /// <summary>"About the game" dialog, including the font credits the OFL licence asks for.</summary>
    public sealed class AboutDialog
    {
        const string Body =
            "A one-finger reflex game. Tap green and blue circles for points, never touch the red, " +
            "and see how far you get as it speeds up.\n\n" +
            "Fonts: Space Grotesk and Inter, used under the SIL Open Font License 1.1.";

        readonly GameObject _root;

        public AboutDialog(RectTransform parent)
        {
            var root = UIFactory.Fill(UIFactory.Rect("AboutDialog", parent));
            _root = root.gameObject;

            // Tapping outside the card closes it. The backdrop is a sibling (not a parent) of the card,
            // so taps on the card don't bubble up to it.
            var dim = BackgroundThemes.Register(
                UIFactory.Image("Backdrop", root, null, Color.black, raycast: true), ThemeRole.Background, 0.86f);
            UIFactory.Fill(dim.rectTransform);
            UIFactory.Clickable(dim, Hide).transition = UnityEngine.UI.Selectable.Transition.None;

            var card = UIFactory.Panel("Card", root, Theme.Surface, Theme.RadiusPanel, raycast: true);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusPanel);
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(-48f, 330f);
            rt.anchoredPosition = Vector2.zero;

            var title = UIFactory.Text("Title", card.transform, "Don’t Touch the Red", Fonts.Heading, 24f, Theme.TextPrimary);
            UIFactory.Strip(title.rectTransform, top: true, offset: 24f, height: 30f, sideInset: 24f);
            var version = UIFactory.Text("Version", card.transform, "Version " + Application.version, Fonts.Body, 13f, Theme.TextSecondary);
            UIFactory.Strip(version.rectTransform, top: true, offset: 56f, height: 18f, sideInset: 24f);

            var body = UIFactory.Text("Body", card.transform, Body, Fonts.Body, 15f, Theme.TextPrimary, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 8f;
            UIFactory.Fill(body.rectTransform, 24f, 88f, 24f, 88f);

            var close = UIFactory.Button("Close", card.transform, "Close", UIFactory.ButtonStyle.Secondary, Hide, 17f);
            UIFactory.Strip((RectTransform)close.transform, top: false, offset: 20f, height: 52f, sideInset: 24f);

            _root.SetActive(false);
        }

        public bool Visible => _root.activeSelf;

        public void Show()
        {
            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
