using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>
    /// Small helpers for building uGUI from code. Every size is in dp (the canvas is scaled so 1 unit = 1 dp).
    /// </summary>
    public static class UIFactory
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Stretch to fill the parent, with optional insets (left, bottom, right, top).</summary>
        public static RectTransform Fill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Fixed-size rect anchored at a point of the parent (0..1), offset by pos.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Full-width strip anchored to the top (or bottom) of the parent.</summary>
        public static RectTransform Strip(RectTransform rt, bool top, float offset, float height, float sideInset = 0)
        {
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = new Vector2(0f, top ? -offset : offset);
            rt.sizeDelta = new Vector2(-sideInset * 2f, height);
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Rounded rectangle with the given corner radius in dp.</summary>
        public static Image Panel(string name, Transform parent, Color color, float radius, bool raycast = false)
        {
            var img = Image(name, parent, SpriteFactory.Rounded, color, raycast);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            SetRadius(img, radius);
            return img;
        }

        /// <summary>A 1 dp border drawn over a rounded panel.</summary>
        public static Image Outline(Transform parent, Color color, float radius)
        {
            var img = Image("Border", parent, SpriteFactory.RoundedOutline, color);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            SetRadius(img, radius);
            Fill(img.rectTransform);
            return img;
        }

        public static void SetRadius(Image img, float radiusDp)
        {
            img.pixelsPerUnitMultiplier = SpriteFactory.RoundedRadiusPx / Mathf.Max(1f, radiusDp);
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>Uppercase, letter-spaced 12 sp section label.</summary>
        public static TextMeshProUGUI Label(string name, Transform parent, string text, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Text(name, parent, text, Fonts.SemiBold, Theme.LabelSize, color, align);
            t.characterSpacing = Theme.LabelSpacing;
            return t;
        }

        public enum ButtonStyle { Primary, Secondary }

        /// <summary>
        /// Full-width rounded button. Primary is green with dark text; secondary is a surface card.
        /// An optional icon sits to the left of the label, and the pair is centred.
        /// </summary>
        public static Button Button(string name, Transform parent, string label, ButtonStyle style, UnityAction onClick,
            float fontSize = 20f, Sprite icon = null, float iconSize = 20f)
        {
            bool primary = style == ButtonStyle.Primary;
            var bg = Panel(name, parent, primary ? Theme.Green : Theme.Surface, Theme.RadiusButton, raycast: true);
            if (!primary) Outline(bg.transform, Theme.Border, Theme.RadiusButton);

            var button = Clickable(bg, onClick);
            Color fg = primary ? Theme.OnColor : Theme.TextPrimary;

            var text = Text("Label", bg.transform, label, primary ? Fonts.Heading : Fonts.SemiBold, fontSize, fg);
            Fill(text.rectTransform);

            if (icon != null)
            {
                var img = Icon("Icon", bg.transform, icon, fg, iconSize);
                Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
                var layout = bg.gameObject.AddComponent<IconLabel>();
                layout.Text = text;
                layout.Icon = img.rectTransform;
                layout.IconSize = iconSize;
            }
            return button;
        }

        /// <summary>Makes a graphic tappable with a subtle press tint.</summary>
        public static Button Clickable(Graphic target, UnityAction onClick)
        {
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(PlayClick);
            if (onClick != null) button.onClick.AddListener(onClick);
            target.gameObject.AddComponent<PressScale>();
            return button;
        }

        static void PlayClick() => DTTR.Presentation.Sfx.Play(DTTR.Presentation.Sound.Click);

        public static Image Icon(string name, Transform parent, Sprite sprite, Color color, float size)
        {
            var img = Image(name, parent, sprite, color);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.preserveAspect = true;
            return img;
        }

        /// <summary>Square icon button (≥ 48 dp touch target) with a surface background.</summary>
        public static Button IconButton(string name, Transform parent, float size, UnityAction onClick, out RectTransform content)
        {
            var bg = Panel(name, parent, Theme.Surface, Theme.RadiusIconButton, raycast: true);
            Outline(bg.transform, Theme.Border, Theme.RadiusIconButton);
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            var button = Clickable(bg, onClick);
            content = Fill(Rect("Icon", bg.transform));
            return button;
        }

        /// <summary>Icon button showing a single sprite, centred.</summary>
        public static Button IconButton(string name, Transform parent, float size, Sprite icon, float iconSize, UnityAction onClick, out Image iconImage)
        {
            var button = IconButton(name, parent, size, onClick, out var content);
            iconImage = Icon("Glyph", content, icon, Theme.TextPrimary, iconSize);
            Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize));
            return button;
        }

        /// <summary>
        /// A static circle like the in-game ones: glow, red halo, body and inner mark (+1, +3 or ✕).
        /// Returns the root, sized to <paramref name="size"/> dp and centred on its anchor.
        /// </summary>
        public static RectTransform CircleBadge(string name, Transform parent, DTTR.Game.CircleKind kind, float size, bool glow = true, bool mark = true)
        {
            var root = Rect(name, parent);
            root.sizeDelta = new Vector2(size, size);
            Color color = Theme.ForKind(kind);
            Vector2 c = new Vector2(0.5f, 0.5f);

            if (glow)
            {
                var g = Image("Glow", root, SpriteFactory.Glow, Theme.WithAlpha(color, 0.30f));
                Place(g.rectTransform, c, c, Vector2.zero, Vector2.one * (size + Mathf.Max(24f, size * 0.6f)));
            }
            if (kind == DTTR.Game.CircleKind.Red)
            {
                var halo = Image("Halo", root, SpriteFactory.Disc, Theme.WithAlpha(color, 0.16f));
                Place(halo.rectTransform, c, c, Vector2.zero, Vector2.one * (size + Mathf.Max(8f, size * 0.2f)));
            }
            var body = Image("Body", root, SpriteFactory.Disc, color);
            Fill(body.rectTransform);

            if (mark)
            {
                if (kind == DTTR.Game.CircleKind.Red)
                {
                    var x = Image("Cross", root, SpriteFactory.Cross, Theme.OnColor);
                    Place(x.rectTransform, c, c, Vector2.zero, Vector2.one * (size * 0.36f));
                }
                else
                {
                    var t = Text("Mark", root, kind == DTTR.Game.CircleKind.Blue ? "+3" : "+1", Fonts.Heading, Mathf.Round(size * 0.32f), Theme.OnColor);
                    Fill(t.rectTransform);
                }
            }
            return root;
        }

        /// <summary>Two vertical bars: the pause icon.</summary>
        public static void PauseIcon(RectTransform parent, Color color)
        {
            for (int i = 0; i < 2; i++)
            {
                var bar = Panel(i == 0 ? "BarL" : "BarR", parent, color, 2f);
                Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(i == 0 ? -5f : 5f, 0f), new Vector2(5f, 18f));
            }
        }

        /// <summary>Thin rounded progress bar. Returns the fill; drive it with <see cref="SetProgress"/>.</summary>
        public static RectTransform ProgressBar(string name, Transform parent, Color fill, float height, out RectTransform root)
        {
            var track = Panel(name, parent, Theme.Border, height * 0.5f);
            root = track.rectTransform;
            var bar = Panel("Fill", track.transform, fill, height * 0.5f);
            var rt = Fill(bar.rectTransform);
            SetProgress(rt, 0f);
            return rt;
        }

        public static void SetProgress(RectTransform fill, float value01)
        {
            value01 = Mathf.Clamp01(value01);
            fill.anchorMax = new Vector2(value01, 1f);
            fill.gameObject.SetActive(value01 > 0.001f);
        }
    }
}
