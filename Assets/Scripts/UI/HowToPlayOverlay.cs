using DTTR.Game;
using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DTTR.UI
{
    /// <summary>First-game card over the play area: the three circles, the ring, and "it gets faster".</summary>
    public sealed class HowToPlayOverlay
    {
        readonly GameObject _root;

        public HowToPlayOverlay(RectTransform parent, UnityAction onStart)
        {
            var dim = BackgroundThemes.Register(
                UIFactory.Image("HowToPlay", parent, null, Color.black, raycast: true), ThemeRole.Background, 0.80f);
            UIFactory.Fill(dim.rectTransform);
            _root = dim.gameObject;

            var card = UIFactory.Panel("Card", dim.transform, Theme.Surface, Theme.RadiusPanel);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusPanel);
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(-48f, 506f);
            rt.anchoredPosition = new Vector2(0f, 10f);
            var c = card.transform;

            var title = UIFactory.Text("Title", c, "How to play", Fonts.Heading, 28f, Theme.TextPrimary);
            UIFactory.Strip(title.rectTransform, top: true, offset: 28f, height: 36f);
            var sub = UIFactory.Text("Subtitle", c, "One finger. Three colours. One rule.", Fonts.Body, 15f, Theme.TextSecondary);
            UIFactory.Strip(sub.rectTransform, top: true, offset: 70f, height: 20f, sideInset: 16f);

            Row(c, 0, CircleKind.Green, "Green", "Tap it for 1 point");
            Row(c, 1, CircleKind.Blue, "Blue", "Rarer, worth 3 points");
            Row(c, 2, CircleKind.Red, "Red", "Touch it and the game ends");

            // Ring explainer.
            var box = BackgroundThemes.Register(UIFactory.Panel("RingInfo", c, Theme.Background, 16f), ThemeRole.Background);
            UIFactory.Strip(box.rectTransform, top: true, offset: 334f, height: 84f, sideInset: 22f);
            var track = UIFactory.Image("Track", box.transform, SpriteFactory.RingThick, Theme.Border);
            UIFactory.Place(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(38f, 0f), new Vector2(32f, 32f));
            var ring = UIFactory.Image("Ring", box.transform, SpriteFactory.RingThick, Theme.Green);
            ring.type = UnityEngine.UI.Image.Type.Filled;
            ring.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            ring.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            ring.fillClockwise = false;
            ring.fillAmount = 0.62f;
            UIFactory.Place(ring.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(38f, 0f), new Vector2(32f, 32f));
            var info = UIFactory.Text("Text", box.transform, "The ring shows how long a circle stays. It all gets faster as you score.",
                Fonts.Body, 14f, Theme.TextPrimary, TextAlignmentOptions.Left);
            info.textWrappingMode = TextWrappingModes.Normal;
            UIFactory.Fill(info.rectTransform, 68f, 8f, 16f, 8f);

            var start = UIFactory.Button("Start", c, "Got it — start", UIFactory.ButtonStyle.Primary, onStart, 20f);
            UIFactory.Strip((RectTransform)start.transform, top: false, offset: 22f, height: 60f, sideInset: 22f);

            _root.SetActive(false);
        }

        static void Row(Transform card, int index, CircleKind kind, string name, string text)
        {
            float top = 112f + index * 72f;
            var badge = UIFactory.CircleBadge(name + "Badge", card, kind, 52f);
            UIFactory.Place(badge, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(48f, -top - 26f), badge.sizeDelta);

            var title = UIFactory.Text(name, card, name, Fonts.SemiBold, 17f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -top - 4f), new Vector2(220f, 22f));
            var desc = UIFactory.Text(name + "Desc", card, text, Fonts.Body, 14f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Place(desc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -top - 26f), new Vector2(220f, 20f));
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
