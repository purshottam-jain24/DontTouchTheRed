using DTTR.Game;
using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>Scrollable list of the 12 achievements, opened from the Home statistics.</summary>
    public sealed class AchievementsDialog
    {
        const float RowHeight = 60f;

        readonly GameObject _root;
        readonly TextMeshProUGUI _summary;
        readonly ScrollRect _scroll;
        readonly Image[] _badges = new Image[Achievements.Count];
        readonly Image[] _icons = new Image[Achievements.Count];
        readonly TextMeshProUGUI[] _titles = new TextMeshProUGUI[Achievements.Count];

        public AchievementsDialog(RectTransform parent)
        {
            var root = UIFactory.Fill(UIFactory.Rect("AchievementsDialog", parent));
            _root = root.gameObject;

            var dim = BackgroundThemes.Register(UIFactory.Image("Backdrop", root, null, Color.black, raycast: true), ThemeRole.Background, 0.9f);
            UIFactory.Fill(dim.rectTransform);
            UIFactory.Clickable(dim, Hide).transition = Selectable.Transition.None;

            var card = UIFactory.Panel("Card", root, Theme.Surface, Theme.RadiusPanel, raycast: true);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusPanel);
            UIFactory.Fill(card.rectTransform, 20f, 32f, 20f, 32f);
            var c = card.transform;

            var title = UIFactory.Text("Title", c, "Achievements", Fonts.Heading, 26f, Theme.TextPrimary);
            UIFactory.Strip(title.rectTransform, top: true, offset: 22f, height: 32f);
            _summary = UIFactory.Text("Summary", c, "", Fonts.Body, 14f, Theme.TextSecondary);
            UIFactory.Strip(_summary.rectTransform, top: true, offset: 56f, height: 20f);

            // Scrolling list.
            var viewport = UIFactory.Image("Viewport", c, null, Color.clear, raycast: true);
            UIFactory.Fill(viewport.rectTransform, 12f, 88f, 12f, 88f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UIFactory.Rect("Content", viewport.transform);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, RowHeight * Achievements.Count);
            content.anchoredPosition = Vector2.zero;

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport.rectTransform;
            _scroll.content = content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.scrollSensitivity = 30f;

            for (int i = 0; i < Achievements.Count; i++) BuildRow(content, i);

            var close = UIFactory.Button("Close", c, "Close", UIFactory.ButtonStyle.Secondary, Hide, 17f);
            UIFactory.Strip((RectTransform)close.transform, top: false, offset: 20f, height: 52f, sideInset: 20f);

            _root.SetActive(false);
        }

        void BuildRow(RectTransform content, int i)
        {
            var id = (AchievementId)i;
            var row = UIFactory.Rect("Row" + i, content);
            UIFactory.Strip(row, top: true, offset: i * RowHeight, height: RowHeight);

            _badges[i] = UIFactory.Image("Badge", row, SpriteFactory.Disc, Theme.Border);
            UIFactory.Place(_badges[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(40f, 40f));
            _icons[i] = UIFactory.Icon("Icon", _badges[i].transform, Icons.Lock, Theme.TextSecondary, 20f);
            UIFactory.Place(_icons[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));

            _titles[i] = UIFactory.Text("Title", row, Achievements.Title(id), Fonts.SemiBold, 16f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Place(_titles[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(64f, 1f), new Vector2(260f, 22f));
            var desc = UIFactory.Text("Desc", row, Achievements.Description(id), Fonts.Body, 13f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Place(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(64f, -1f), new Vector2(260f, 18f));
        }

        public bool Visible => _root.activeSelf;

        public void Show(int mask)
        {
            _summary.text = Achievements.CountUnlocked(mask) + " of " + Achievements.Count + " unlocked";
            for (int i = 0; i < Achievements.Count; i++)
            {
                bool got = Achievements.Has(mask, (AchievementId)i);
                _badges[i].color = got ? Theme.WithAlpha(Theme.Green, 0.16f) : Theme.Border;
                _icons[i].sprite = got ? Icons.Trophy : Icons.Lock;
                _icons[i].color = got ? Theme.Green : Theme.TextSecondary;
                _titles[i].color = got ? Theme.TextPrimary : Theme.TextSecondary;
            }
            _scroll.verticalNormalizedPosition = 1f;
            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
