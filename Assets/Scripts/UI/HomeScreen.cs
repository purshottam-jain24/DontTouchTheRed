using DTTR.Game;
using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DTTR.UI
{
    /// <summary>Home: logo, title, best score, Play, statistics and the colour key.</summary>
    public sealed class HomeScreen : ScreenBase
    {
        // Height of the content column, used to shrink it on short screens.
        const float ColumnHeight = 700f;
        const float ShieldRowHeight = 64f; // extra height when the shield card is shown
        const float KeyHeight = 56f;

        readonly AppContext _ctx;
        readonly RectTransform _column;
        readonly TextMeshProUGUI _best;
        readonly TextMeshProUGUI _games;
        readonly TextMeshProUGUI _highest;
        readonly TextMeshProUGUI _achievements;
        readonly TextMeshProUGUI _dailyTarget;
        readonly AchievementsDialog _achievementsDialog;
        readonly RectTransform _shieldCard, _dailyCard, _statsRow;
        bool _shieldShown;
        float _lastHeight = -1f;

        public HomeScreen(RectTransform parent, AppContext ctx, UnityAction onPlay, UnityAction onShieldPlay,
            UnityAction onDaily, UnityAction onSettings)
            : base("HomeScreen", parent)
        {
            _ctx = ctx;

            var settings = UIFactory.IconButton("Settings", Root, 48f, Icons.Gear, 24f, onSettings, out _);
            UIFactory.Place((RectTransform)settings.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(48f, 48f));

            // Everything except the settings button and the key lives in one column that can scale down.
            _column = UIFactory.Rect("Column", Root);
            _column.anchorMin = new Vector2(0f, 1f);
            _column.anchorMax = new Vector2(1f, 1f);
            _column.pivot = new Vector2(0.5f, 1f);
            _column.sizeDelta = new Vector2(0f, ColumnHeight);
            _column.anchoredPosition = Vector2.zero;
            var col = _column;

            // Logo: big red ✕ with a small green and blue beside it.
            var logo = UIFactory.Rect("Logo", col);
            UIFactory.Place(logo, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(160f, 120f));
            var green = UIFactory.CircleBadge("Green", logo, CircleKind.Green, 34f, mark: false);
            UIFactory.Place(green, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-50f, 36f), green.sizeDelta);
            var blue = UIFactory.CircleBadge("Blue", logo, CircleKind.Blue, 24f, mark: false);
            UIFactory.Place(blue, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(52f, 46f), blue.sizeDelta);
            var red = UIFactory.CircleBadge("Red", logo, CircleKind.Red, 70f);
            UIFactory.Place(red, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), red.sizeDelta);

            var title = UIFactory.Text("Title", col, "Don’t Touch\nthe Red", Fonts.Heading, 36f, Theme.TextPrimary);
            title.lineSpacing = -12f;
            UIFactory.Strip(title.rectTransform, top: true, offset: 212f, height: 86f);

            var tagline = UIFactory.Text("Tagline", col, "Tap the safe circles. Never the red.", Fonts.Body, 16f, Theme.TextSecondary);
            UIFactory.Strip(tagline.rectTransform, top: true, offset: 298f, height: 22f);

            // Best score card.
            var bestCard = UIFactory.Panel("BestCard", col, Theme.Surface, Theme.RadiusCard);
            UIFactory.Outline(bestCard.transform, Theme.Border, Theme.RadiusCard);
            UIFactory.Strip(bestCard.rectTransform, top: true, offset: 338f, height: 98f, sideInset: 24f);
            var bestLabel = UIFactory.Label("Label", bestCard.transform, "BEST SCORE", Theme.TextSecondary);
            UIFactory.Strip(bestLabel.rectTransform, top: true, offset: 18f, height: 16f);
            _best = UIFactory.Text("Value", bestCard.transform, "0", Fonts.Heading, 44f, Theme.TextPrimary);
            UIFactory.Strip(_best.rectTransform, top: true, offset: 36f, height: 50f);

            var play = UIFactory.Button("Play", col, "Play", UIFactory.ButtonStyle.Primary, onPlay, 24f, Icons.Play, 22f);
            UIFactory.Strip((RectTransform)play.transform, top: true, offset: 456f, height: 64f, sideInset: 24f);

            // Rewarded "shield start": shown only while a rewarded ad is loaded.
            var shield = UIFactory.Panel("Shield", col, Theme.WithAlpha(Theme.Blue, 0.08f), Theme.RadiusCard, raycast: true);
            UIFactory.Outline(shield.transform, Theme.WithAlpha(Theme.Blue, 0.6f), Theme.RadiusCard);
            UIFactory.Strip(shield.rectTransform, top: true, offset: 532f, height: 52f, sideInset: 24f);
            UIFactory.Clickable(shield, onShieldPlay);
            var shieldIcon = UIFactory.Icon("Icon", shield.transform, Icons.Shield, Theme.Blue, 22f);
            UIFactory.Place(shieldIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(22f, 22f));
            var shieldLabel = UIFactory.Text("Label", shield.transform, "Start with a shield", Fonts.SemiBold, 16f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Fill(shieldLabel.rectTransform, 54f, 0f, 100f, 0f);
            var shieldNote = UIFactory.Text("Note", shield.transform, "Watch ad", Fonts.Medium, 14f, Theme.TextSecondary, TextAlignmentOptions.Right);
            UIFactory.Fill(shieldNote.rectTransform, 180f, 0f, 18f, 0f);
            _shieldCard = shield.rectTransform;

            // Daily challenge: secondary card with a blue calendar and today's target on the right.
            var daily = UIFactory.Panel("Daily", col, Theme.Surface, Theme.RadiusCard, raycast: true);
            UIFactory.Outline(daily.transform, Theme.Border, Theme.RadiusCard);
            UIFactory.Strip(daily.rectTransform, top: true, offset: 532f, height: 56f, sideInset: 24f);
            UIFactory.Clickable(daily, onDaily);
            _dailyCard = daily.rectTransform;
            var cal = UIFactory.Icon("Icon", daily.transform, Icons.Calendar, Theme.Blue, 22f);
            UIFactory.Place(cal.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(22f, 22f));
            var dailyLabel = UIFactory.Text("Label", daily.transform, "Daily Challenge", Fonts.SemiBold, 17f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Fill(dailyLabel.rectTransform, 54f, 0f, 110f, 0f);
            _dailyTarget = UIFactory.Text("Target", daily.transform, "", Fonts.Medium, 15f, Theme.TextSecondary, TextAlignmentOptions.Right);
            UIFactory.Fill(_dailyTarget.rectTransform, 160f, 0f, 18f, 0f);

            // Statistics.
            var stats = UIFactory.Rect("Stats", col);
            UIFactory.Strip(stats, top: true, offset: 604f, height: 72f, sideInset: 24f);
            _statsRow = stats;
            _games = StatCard(stats, 0, 3, "Games played");
            _highest = StatCard(stats, 1, 3, "Highest score");
            _achievements = StatCard(stats, 2, 3, "Achievements");
            // The achievements card opens the list.
            var achCard = (UnityEngine.UI.Image)_achievements.transform.parent.GetComponent<UnityEngine.UI.Image>();
            achCard.raycastTarget = true;
            UIFactory.Clickable(achCard, () => _achievementsDialog.Show(_ctx.Data.achievements));

            BuildKey();
            _achievementsDialog = new AchievementsDialog(Root);
        }

        TextMeshProUGUI StatCard(RectTransform row, int index, int count, string caption)
        {
            const float gap = 12f;
            var card = UIFactory.Panel("Stat" + index, row, Theme.Surface, Theme.RadiusCard);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusCard);
            var rt = card.rectTransform;
            float w = 1f / count;
            rt.anchorMin = new Vector2(index * w, 0f);
            rt.anchorMax = new Vector2((index + 1) * w, 1f);
            rt.offsetMin = new Vector2(index == 0 ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(index == count - 1 ? 0f : -gap * 0.5f, 0f);

            var value = UIFactory.Text("Value", card.transform, "0", Fonts.Heading, 24f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Strip(value.rectTransform, top: true, offset: 12f, height: 30f, sideInset: 14f);
            var label = UIFactory.Text("Caption", card.transform, caption, Fonts.Body, 12f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Strip(label.rectTransform, top: true, offset: 44f, height: 16f, sideInset: 14f);
            return value;
        }

        void BuildKey()
        {
            var key = UIFactory.Rect("Key", Root);
            UIFactory.Strip(key, top: false, offset: 16f, height: KeyHeight - 16f);
            AddKeyItem(key, CircleKind.Green, "Green", -118f);
            AddKeyItem(key, CircleKind.Blue, "Blue", -8f);
            AddKeyItem(key, CircleKind.Red, "Game over", 86f);
        }

        static void AddKeyItem(RectTransform key, CircleKind kind, string text, float x)
        {
            var item = UIFactory.Rect(text, key);
            UIFactory.Place(item, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x - 40f, 0f), new Vector2(110f, 24f));
            var badge = UIFactory.CircleBadge("Badge", item, kind, 22f, glow: false);
            UIFactory.Place(badge, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, badge.sizeDelta);
            var label = UIFactory.Text("Label", item, text, Fonts.Body, 14f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Fill(label.rectTransform, 30f);
        }

        public override void OnShow()
        {
            var d = _ctx.Data;
            _best.SetText("{0}", d.bestScore);
            _games.SetText("{0}", d.gamesPlayed);
            _highest.SetText("{0}", d.bestScore);
            _achievements.text = Achievements.CountUnlocked(d.achievements) + "/" + Achievements.Count;

            int today = _ctx.Today;
            _dailyTarget.text = d.daily.CompletedToday(today)
                ? "Done today"
                : "Reach " + DailyChallenge.TargetFor(today);
            _dailyTarget.color = d.daily.CompletedToday(today) ? Theme.Green : Theme.TextSecondary;
            _achievementsDialog.Hide();
            LayoutShield(_ctx.Ads.IsRewardedReady);
            _lastHeight = -1f;
        }

        public override bool OnBack()
        {
            if (!_achievementsDialog.Visible) return false;
            _achievementsDialog.Hide();
            LayoutShield(_ctx.Ads.IsRewardedReady);
            return true;
        }

        void LayoutShield(bool show)
        {
            _shieldShown = show;
            _shieldCard.gameObject.SetActive(show);
            float shift = show ? ShieldRowHeight : 0f;
            _dailyCard.anchoredPosition = new Vector2(0f, -(532f + shift));
            _statsRow.anchoredPosition = new Vector2(0f, -(604f + shift));
            _column.sizeDelta = new Vector2(_column.sizeDelta.x, ColumnHeight + shift);
            _lastHeight = -1f; // re-fit the column
        }

        public override void Tick(float dt)
        {
            // The rewarded ad may finish loading (or be used) while Home is open.
            if (_ctx.Ads.IsRewardedReady != _shieldShown) LayoutShield(!_shieldShown);

            // Shrink the column to fit short screens, keeping the key clear.
            float h = Root.rect.height;
            if (Mathf.Approximately(h, _lastHeight)) return;
            _lastHeight = h;
            float columnHeight = ColumnHeight + (_shieldShown ? ShieldRowHeight : 0f);
            float s = Mathf.Clamp((h - KeyHeight) / columnHeight, 0.7f, 1f);
            _column.localScale = new Vector3(s, s, 1f);
            _column.sizeDelta = new Vector2(Root.rect.width * (1f / s - 1f), columnHeight);
        }
    }
}
