using DTTR.Game;
using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>Settings: sound and feel toggles, about, version.</summary>
    public sealed class SettingsScreen : ScreenBase
    {
        const float RowHeight = 60f;

        readonly AppContext _ctx;
        readonly ToggleSwitch _sound, _music, _vibration;
        readonly AboutDialog _about;
        readonly UnityAction _onBack;
        readonly RectTransform _privacyCard;
        readonly Image[] _tileBorders = new Image[ThemeUnlocks.Count];
        readonly TextMeshProUGUI[] _tileNames = new TextMeshProUGUI[ThemeUnlocks.Count];
        readonly Image[] _tileLocks = new Image[ThemeUnlocks.Count];

        public SettingsScreen(RectTransform parent, AppContext ctx, UnityAction onBack) : base("SettingsScreen", parent)
        {
            _ctx = ctx;
            _onBack = onBack;

            var back = UIFactory.IconButton("Back", Root, 48f, Icons.ChevronLeft, 24f, onBack, out _);
            UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(48f, 48f));
            var title = UIFactory.Text("Title", Root, "Settings", Fonts.Heading, 30f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(86f, -24f), new Vector2(240f, 40f));

            float y = 92f;
            SectionLabel("SOUND & FEEL", y);
            y += 24f;
            var sound = Card("SoundCard", y, 3);
            _sound = ToggleRow(sound, 0, "Sound effects", ctx.Data.soundOn, ctx.SetSound);
            _music = ToggleRow(sound, 1, "Music", ctx.Data.musicOn, ctx.SetMusic);
            _vibration = ToggleRow(sound, 2, "Vibration", ctx.Data.vibrationOn, ctx.SetVibration);
            y += RowHeight * 3f + 28f;

            SectionLabel("THEMES", y);
            y += 24f;
            BuildThemes(y);
            y += 104f + 28f;

            SectionLabel("ABOUT", y);
            y += 24f;
            // The privacy policy row appears once its URL is set in AppLinks.
            bool hasPolicy = AppLinks.PrivacyPolicyUrl.Length > 0;
            int aboutRows = hasPolicy ? 2 : 1;
            var about = Card("AboutCard", y, aboutRows);
            LinkRow(about, 0, "About the game", () => _about.Show());
            if (hasPolicy) LinkRow(about, 1, "Privacy policy", () => Application.OpenURL(AppLinks.PrivacyPolicyUrl));

            // Required by Google's consent rules where privacy laws apply (e.g. EEA, UK); hidden elsewhere.
            _privacyCard = Card("PrivacyCard", y + RowHeight * aboutRows + 12f, 1);
            LinkRow(_privacyCard, 0, "Ad privacy choices", () => _ctx.Ads.ShowPrivacyOptions(null));

            var version = UIFactory.Text("Version", Root, "Don't Touch the Red · Version " + Application.version,
                Fonts.Body, 13f, Theme.TextSecondary);
            UIFactory.Strip(version.rectTransform, top: false, offset: 24f, height: 20f);

            _about = new AboutDialog(Root);
        }

        void BuildThemes(float top)
        {
            const float gap = 10f;
            var row = UIFactory.Rect("Themes", Root);
            UIFactory.Strip(row, top: true, offset: top, height: 104f, sideInset: 24f);
            int n = ThemeUnlocks.Count;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                var tile = UIFactory.Panel(ThemeUnlocks.Names[i], row, Theme.Surface, 16f, raycast: true);
                var rt = tile.rectTransform;
                float w = 1f / n;
                rt.anchorMin = new Vector2(i * w, 0f);
                rt.anchorMax = new Vector2((i + 1) * w, 1f);
                rt.offsetMin = new Vector2(i == 0 ? 0f : gap * 0.5f, 0f);
                rt.offsetMax = new Vector2(i == n - 1 ? 0f : -gap * 0.5f, 0f);
                UIFactory.Clickable(tile, () => OnThemeTapped(index));

                var swatch = UIFactory.Panel("Swatch", tile.transform, BackgroundThemes.BackgroundOf(i), 10f);
                UIFactory.Fill(swatch.rectTransform, 8f, 40f, 8f, 8f);
                UIFactory.Outline(swatch.transform, Theme.Border, 10f);

                _tileLocks[i] = UIFactory.Icon("Lock", swatch.transform, Icons.Lock, Theme.TextSecondary, 18f);
                UIFactory.Place(_tileLocks[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));

                _tileNames[i] = UIFactory.Text("Name", tile.transform, ThemeUnlocks.Names[i], Fonts.Medium, 13f, Theme.TextPrimary);
                UIFactory.Strip(_tileNames[i].rectTransform, top: false, offset: 10f, height: 22f, sideInset: 4f);

                // Drawn last so the selection ring sits on top.
                _tileBorders[i] = UIFactory.Image("Selected", tile.transform, SpriteFactory.RoundedOutline, Theme.Green);
                _tileBorders[i].type = Image.Type.Sliced;
                UIFactory.SetRadius(_tileBorders[i], 16f);
                _tileBorders[i].pixelsPerUnitMultiplier *= 0.5f; // thicker (≈2 dp) ring
                UIFactory.Fill(_tileBorders[i].rectTransform);
            }
        }

        void OnThemeTapped(int index)
        {
            if (!_ctx.SetTheme(index)) return; // locked
            RefreshThemes();
        }

        void RefreshThemes()
        {
            int best = _ctx.Data.bestScore;
            for (int i = 0; i < ThemeUnlocks.Count; i++)
            {
                bool unlocked = ThemeUnlocks.IsUnlocked(i, best);
                _tileLocks[i].gameObject.SetActive(!unlocked);
                _tileNames[i].text = unlocked ? ThemeUnlocks.Names[i] : "Score " + ThemeUnlocks.UnlockScores[i];
                _tileNames[i].color = unlocked ? Theme.TextPrimary : Theme.TextSecondary;
                _tileBorders[i].color = i == _ctx.Data.themeIndex ? Theme.Green : Theme.Border;
            }
        }

        void SectionLabel(string text, float top)
        {
            var label = UIFactory.Label(text, Root, text, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Strip(label.rectTransform, top: true, offset: top, height: 16f, sideInset: 24f);
        }

        RectTransform Card(string name, float top, int rows)
        {
            var card = UIFactory.Panel(name, Root, Theme.Surface, Theme.RadiusCard);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusCard);
            UIFactory.Strip(card.rectTransform, top: true, offset: top, height: RowHeight * rows, sideInset: 24f);
            for (int i = 1; i < rows; i++)
            {
                var line = UIFactory.Image("Divider", card.transform, null, Theme.Border);
                UIFactory.Strip(line.rectTransform, top: true, offset: RowHeight * i, height: 1f);
            }
            return card.rectTransform;
        }

        static RectTransform Row(RectTransform card, int index, string text)
        {
            var row = UIFactory.Rect(text, card);
            UIFactory.Strip(row, top: true, offset: RowHeight * index, height: RowHeight);
            var label = UIFactory.Text("Label", row, text, Fonts.Body, 17f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Fill(label.rectTransform, 18f, 0f, 90f, 0f);
            return row;
        }

        static ToggleSwitch ToggleRow(RectTransform card, int index, string text, bool on, System.Action<bool> changed)
        {
            var row = Row(card, index, text);
            var toggle = ToggleSwitch.Create(row, on, changed);
            UIFactory.Place((RectTransform)toggle.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(52f, 30f));
            return toggle;
        }

        static void LinkRow(RectTransform card, int index, string text, UnityAction onClick)
        {
            var row = Row(card, index, text);
            // Whole row is the touch target.
            var hit = UIFactory.Image("Hit", row, null, Color.clear, raycast: true);
            UIFactory.Fill(hit.rectTransform);
            hit.transform.SetAsFirstSibling();
            UIFactory.Clickable(hit, onClick);
            var chevron = UIFactory.Icon("Chevron", row, Icons.ChevronRight, Theme.TextSecondary, 20f);
            UIFactory.Place(chevron.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(20f, 20f));
        }

        public override void OnShow()
        {
            var d = _ctx.Data;
            _sound.Set(d.soundOn);
            _music.Set(d.musicOn);
            _vibration.Set(d.vibrationOn);
            RefreshThemes();
            _privacyCard.gameObject.SetActive(_ctx.Ads.PrivacyOptionsRequired);
            _about.Hide();
        }

        public override bool OnBack()
        {
            if (_about.Visible)
            {
                _about.Hide();
                return true;
            }
            _onBack();
            return true;
        }
    }
}
