
using System.Globalization;
using DTTR.Game;
using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>Daily Challenge: today's target, best today, streak, and Start.</summary>
    public sealed class DailyChallengeScreen : ScreenBase
    {
        readonly AppContext _ctx;
        readonly UnityAction _onBack;
        readonly TextMeshProUGUI _date;
        readonly TextMeshProUGUI _target;
        readonly TextMeshProUGUI _bestToday;
        readonly RectTransform _bestProgress;
        readonly TextMeshProUGUI _streak;
        readonly Image[] _segments = new Image[DailyChallenge.StreakBarDays];

        public DailyChallengeScreen(RectTransform parent, AppContext ctx, UnityAction onBack, UnityAction onStart)
            : base("DailyChallengeScreen", parent)
        {
            _ctx = ctx;
            _onBack = onBack;

            var back = UIFactory.IconButton("Back", Root, 48f, Icons.ChevronLeft, 24f, onBack, out _);
            UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(48f, 48f));
            var title = UIFactory.Text("Title", Root, "Daily Challenge", Fonts.Heading, 28f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -18f), new Vector2(280f, 34f));
            _date = UIFactory.Text("Date", Root, "", Fonts.Body, 15f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Place(_date.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -52f), new Vector2(280f, 20f));

            // Target card.
            var card = UIFactory.Panel("TargetCard", Root, Theme.Surface, Theme.RadiusPanel);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusPanel);
            UIFactory.Strip(card.rectTransform, top: true, offset: 92f, height: 282f, sideInset: 24f);
            var c = card.transform;

            var iconBg = UIFactory.Image("IconBg", c, SpriteFactory.Disc, Theme.WithAlpha(Theme.Blue, 0.16f));
            UIFactory.Place(iconBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(64f, 64f));
            var icon = UIFactory.Icon("Icon", iconBg.transform, Icons.Target, Theme.Blue, 30f);
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));

            var label = UIFactory.Label("Label", c, "TODAY'S TARGET", Theme.TextSecondary);
            UIFactory.Strip(label.rectTransform, top: true, offset: 104f, height: 16f);
            _target = UIFactory.Text("Target", c, "60", Fonts.Heading, 56f, Theme.TextPrimary);
            UIFactory.Strip(_target.rectTransform, top: true, offset: 122f, height: 64f);
            var unit = UIFactory.Text("Unit", c, "points in one run", Fonts.Medium, 16f, Theme.TextPrimary);
            UIFactory.Strip(unit.rectTransform, top: true, offset: 188f, height: 22f);
            var note = UIFactory.Text("Note", c, "Everyone gets the same circles today.\nNew challenge every midnight.",
                Fonts.Body, 14f, Theme.TextSecondary);
            note.lineSpacing = 6f;
            UIFactory.Strip(note.rectTransform, top: true, offset: 218f, height: 42f, sideInset: 16f);

            // Best today and streak.
            var row = UIFactory.Rect("Stats", Root);
            UIFactory.Strip(row, top: true, offset: 390f, height: 98f, sideInset: 24f);
            var best = StatCard(row, true, "Your best today", out _bestToday);
            _bestProgress = UIFactory.ProgressBar("Progress", best, Theme.Blue, 6f, out var track);
            UIFactory.Strip(track, top: false, offset: 18f, height: 6f, sideInset: 16f);

            var streak = StatCard(row, false, "Streak", out _streak);
            var bar = UIFactory.Rect("StreakBar", streak);
            UIFactory.Strip(bar, top: false, offset: 18f, height: 6f, sideInset: 16f);
            for (int i = 0; i < _segments.Length; i++)
            {
                var seg = UIFactory.Panel("Day" + i, bar, Theme.Border, 3f);
                var rt = seg.rectTransform;
                float w = 1f / _segments.Length;
                rt.anchorMin = new Vector2(i * w, 0f);
                rt.anchorMax = new Vector2((i + 1) * w, 1f);
                rt.offsetMin = new Vector2(i == 0 ? 0f : 3f, 0f);
                rt.offsetMax = new Vector2(i == _segments.Length - 1 ? 0f : -3f, 0f);
                _segments[i] = seg;
            }

            var start = UIFactory.Button("Start", Root, "Start challenge", UIFactory.ButtonStyle.Primary, onStart, 22f, Icons.Play, 20f);
            UIFactory.Strip((RectTransform)start.transform, top: false, offset: 28f, height: 64f, sideInset: 24f);
        }

        static RectTransform StatCard(RectTransform row, bool left, string caption, out TextMeshProUGUI value)
        {
            const float gap = 12f;
            var card = UIFactory.Panel(caption, row, Theme.Surface, Theme.RadiusCard);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusCard);
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            rt.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
            rt.offsetMin = new Vector2(left ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(left ? -gap * 0.5f : 0f, 0f);

            var label = UIFactory.Text("Caption", card.transform, caption, Fonts.Body, 14f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Strip(label.rectTransform, top: true, offset: 14f, height: 20f, sideInset: 16f);
            value = UIFactory.Text("Value", card.transform, "0", Fonts.Heading, 26f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Strip(value.rectTransform, top: true, offset: 38f, height: 32f, sideInset: 16f);
            return rt;
        }

        public override void OnShow()
        {
            int today = _ctx.Today;
            int target = DailyChallenge.TargetFor(today);
            var daily = _ctx.Data.daily;

            _date.text = System.DateTime.Now.ToString("dddd, d MMMM", CultureInfo.InvariantCulture);
            _target.SetText("{0}", target);

            int best = daily.BestToday(today);
            _bestToday.SetText("{0}", best);
            UIFactory.SetProgress(_bestProgress, (float)best / target);
            _bestProgress.GetComponent<Image>().color = best >= target ? Theme.Green : Theme.Blue;

            int streak = daily.CurrentStreak(today);
            _streak.text = streak == 1 ? "1 day" : streak + " days";
            // Fill one segment per day of the current week-long run (a full bar at 7, 14, 21…).
            int lit = streak == 0 ? 0 : (streak - 1) % DailyChallenge.StreakBarDays + 1;
            for (int i = 0; i < _segments.Length; i++) _segments[i].color = i < lit ? Theme.Green : Theme.Border;
        }

        public override bool OnBack()
        {
            _onBack();
            return true;
        }
    }
}
