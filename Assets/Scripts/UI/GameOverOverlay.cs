using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DTTR.UI
{
    /// <summary>Game Over screen: final score, comparison with the best, Play again.</summary>
    public sealed class GameOverOverlay
    {
        readonly GameObject _root;
        readonly CanvasGroup _group;
        readonly TextMeshProUGUI _score;
        readonly TextMeshProUGUI _bestLabel;
        readonly TextMeshProUGUI _bestValue;
        readonly TextMeshProUGUI _unlocked;
        readonly TextMeshProUGUI _message;
        readonly RectTransform _progress;
        readonly RectTransform _column;
        readonly GameObject _revive;
        readonly TextMeshProUGUI _reviveNote;
        float _fade = -1f;
        float _lastHeight = -1f;

        // Top content height, and the space the bottom buttons need. Short screens scale the column down.
        const float ColumnHeight = 600f;
        const float BottomHeight = 172f;

        public GameOverOverlay(RectTransform parent, UnityAction onPlayAgain, UnityAction onHome, UnityAction onShare,
            UnityAction onRevive)
        {
            var bg = BackgroundThemes.Register(
                UIFactory.Image("GameOverOverlay", parent, null, Theme.Background, raycast: true), ThemeRole.Background);
            UIFactory.Fill(bg.rectTransform);
            _root = bg.gameObject;
            _group = _root.AddComponent<CanvasGroup>();

            _column = UIFactory.Rect("Column", bg.transform);
            _column.anchorMin = new Vector2(0f, 1f);
            _column.anchorMax = new Vector2(1f, 1f);
            _column.pivot = new Vector2(0.5f, 1f);
            _column.sizeDelta = new Vector2(0f, ColumnHeight);
            _column.anchoredPosition = Vector2.zero;
            var t = _column;

            // Red ✕ badge with halo and glow.
            var badge = UIFactory.Rect("Badge", t);
            UIFactory.Place(badge, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(56f, 56f));
            var glow = UIFactory.Image("Glow", badge, SpriteFactory.Glow, Theme.WithAlpha(Theme.Red, 0.30f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            var halo = UIFactory.Image("Halo", badge, SpriteFactory.Disc, Theme.WithAlpha(Theme.Red, 0.16f));
            UIFactory.Place(halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            var disc = UIFactory.Image("Disc", badge, SpriteFactory.Disc, Theme.Red);
            UIFactory.Fill(disc.rectTransform);
            var cross = UIFactory.Image("Cross", badge, SpriteFactory.Cross, Theme.OnColor);
            UIFactory.Place(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));

            var title = UIFactory.Text("Title", t, "Game over", Fonts.Heading, 30f, Theme.TextPrimary);
            UIFactory.Strip(title.rectTransform, top: true, offset: 128f, height: 38f);
            var sub = UIFactory.Text("Subtitle", t, "You touched the red.", Fonts.Body, 16f, Theme.TextSecondary);
            UIFactory.Strip(sub.rectTransform, top: true, offset: 168f, height: 22f);

            var scoreLabel = UIFactory.Label("ScoreLabel", t, "SCORE", Theme.TextSecondary);
            UIFactory.Strip(scoreLabel.rectTransform, top: true, offset: 210f, height: 16f);
            _score = UIFactory.Text("Score", t, "0", Fonts.Heading, Theme.FinalScoreSize, Theme.TextPrimary);
            UIFactory.Strip(_score.rectTransform, top: true, offset: 226f, height: 104f);

            // Comparison card.
            var card = UIFactory.Panel("BestCard", t, Theme.Surface, Theme.RadiusCard);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusCard);
            UIFactory.Strip(card.rectTransform, top: true, offset: 346f, height: 112f, sideInset: 24f);
            _bestLabel = UIFactory.Text("BestLabel", card.transform, "Best score", Fonts.Body, 15f, Theme.TextSecondary, TextAlignmentOptions.Left);
            UIFactory.Strip(_bestLabel.rectTransform, top: true, offset: 22f, height: 22f, sideInset: 20f);
            _bestValue = UIFactory.Text("BestValue", card.transform, "0", Fonts.Heading, 20f, Theme.TextPrimary, TextAlignmentOptions.Right);
            UIFactory.Strip(_bestValue.rectTransform, top: true, offset: 20f, height: 26f, sideInset: 20f);
            _progress = UIFactory.ProgressBar("Progress", card.transform, Theme.Green, 6f, out var track);
            UIFactory.Strip(track, top: true, offset: 56f, height: 6f, sideInset: 20f);
            _message = UIFactory.Text("Message", card.transform, "", Fonts.Medium, 15f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Strip(_message.rectTransform, top: true, offset: 74f, height: 22f, sideInset: 20f);

            // Revive: watch a rewarded ad, once per run. Shown only when an ad is loaded.
            var revive = UIFactory.Panel("Revive", t, Theme.WithAlpha(Theme.Blue, 0.08f), Theme.RadiusCard, raycast: true);
            UIFactory.Outline(revive.transform, Theme.Blue, Theme.RadiusCard);
            UIFactory.Strip(revive.rectTransform, top: true, offset: 474f, height: 60f, sideInset: 24f);
            UIFactory.Clickable(revive, onRevive);
            var reviveIcon = UIFactory.Icon("Icon", revive.transform, Icons.Restart, Theme.Blue, 22f);
            UIFactory.Place(reviveIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(22f, 22f));
            var reviveLabel = UIFactory.Text("Label", revive.transform, "Revive", Fonts.SemiBold, 18f, Theme.TextPrimary, TextAlignmentOptions.Left);
            UIFactory.Fill(reviveLabel.rectTransform, 54f, 0f, 150f, 0f);
            var reviveNote = UIFactory.Text("Note", revive.transform, "Watch a short ad · once", Fonts.Body, 14f, Theme.TextSecondary, TextAlignmentOptions.Right);
            UIFactory.Fill(reviveNote.rectTransform, 130f, 0f, 18f, 0f);
            _revive = revive.gameObject;
            _reviveNote = reviveNote;

            // Achievements / themes unlocked by this run.
            _unlocked = UIFactory.Text("Unlocked", t, "", Fonts.Medium, 14f, Theme.Green);
            _unlocked.textWrappingMode = TextWrappingModes.Normal;
            UIFactory.Strip(_unlocked.rectTransform, top: true, offset: 546f, height: 40f, sideInset: 24f);

            var play = UIFactory.Button("PlayAgain", bg.transform, "Play again", UIFactory.ButtonStyle.Primary, onPlayAgain, 22f, Icons.Play, 20f);
            UIFactory.Strip((RectTransform)play.transform, top: false, offset: 92f, height: 64f, sideInset: 24f);

            // Home and Share side by side.
            var row = UIFactory.Rect("SecondaryRow", bg.transform);
            UIFactory.Strip(row, top: false, offset: 28f, height: 52f, sideInset: 24f);
            var home = UIFactory.Button("Home", row, "Home", UIFactory.ButtonStyle.Secondary, onHome, 17f, Icons.Home, 20f);
            Half((RectTransform)home.transform, left: true);
            var share = UIFactory.Button("Share", row, "Share score", UIFactory.ButtonStyle.Secondary, onShare, 17f, Icons.Share, 20f);
            Half((RectTransform)share.transform, left: false);

            _root.SetActive(false);
        }

        void FitColumn()
        {
            var root = (RectTransform)_root.transform;
            float h = root.rect.height;
            if (Mathf.Approximately(h, _lastHeight)) return;
            _lastHeight = h;
            float s = Mathf.Clamp((h - BottomHeight) / ColumnHeight, 0.7f, 1f);
            _column.localScale = new Vector3(s, s, 1f);
            _column.sizeDelta = new Vector2(root.rect.width * (1f / s - 1f), ColumnHeight);
        }

        static void Half(RectTransform rt, bool left)
        {
            const float gap = 12f;
            rt.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            rt.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
            rt.offsetMin = new Vector2(left ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(left ? -gap * 0.5f : 0f, 0f);
        }

        public bool Visible => _root.activeSelf;

        /// <param name="previousBest">Best score before this run.</param>
        /// <param name="dailyTarget">Today's target in a daily challenge, otherwise 0.</param>
        /// <param name="unlocked">Text listing what this run unlocked, or null.</param>
        /// <param name="revivesLeft">Revives this run may still use; 0 hides the button (also hidden if no ad is ready).</param>
        public void Show(int score, int previousBest, int dailyTarget, string unlocked, int revivesLeft)
        {
            _reviveNote.text = revivesLeft == 1 ? "Watch a short ad · last one" : "Watch a short ad · " + revivesLeft + " left";
            SetReviveVisible(revivesLeft > 0);
            SetInteractable(true);
            _lastHeight = -1f;
            _score.SetText("{0}", 0);
            _countTarget = score;
            _count = 0f;

            if (dailyTarget > 0) ShowDaily(score, dailyTarget);
            else ShowBest(score, previousBest);

            _unlocked.text = unlocked ?? "";
            _root.transform.SetAsLastSibling();
            _group.alpha = 0f;
            _fade = 0f;
            _root.SetActive(true);
        }

        void ShowBest(int score, int previousBest)
        {
            _bestLabel.text = "Best score";
            bool newBest = score > previousBest;
            _bestValue.SetText("{0}", newBest ? score : previousBest);

            if (newBest && score > 0)
            {
                _message.text = "New best!";
                _message.color = Theme.Green;
                UIFactory.SetProgress(_progress, 1f);
            }
            else if (previousBest == 0)
            {
                _message.text = "Tap green and blue to score";
                _message.color = Theme.TextPrimary;
                UIFactory.SetProgress(_progress, 0f);
            }
            else
            {
                int gap = previousBest - score;
                _message.text = gap == 0 ? "You matched your best" : gap + " more to beat your best";
                _message.color = Theme.TextPrimary;
                UIFactory.SetProgress(_progress, (float)score / previousBest);
            }
        }

        void ShowDaily(int score, int target)
        {
            _bestLabel.text = "Today's target";
            _bestValue.SetText("{0}", target);
            bool done = score >= target;
            _message.text = done ? "Target reached!" : (target - score) + " more to reach today's target";
            _message.color = done ? Theme.Green : Theme.TextPrimary;
            UIFactory.SetProgress(_progress, (float)score / target);
        }

        public void SetReviveVisible(bool visible) => _revive.SetActive(visible);

        /// <summary>Blocks all buttons while an ad is on its way.</summary>
        public void SetInteractable(bool interactable)
        {
            _group.interactable = interactable;
            _group.blocksRaycasts = true;
        }

        public void Hide()
        {
            _fade = -1f;
            _root.SetActive(false);
        }

        const float CountSeconds = 0.55f;
        int _countTarget;
        float _count = -1f;

        public void Tick(float dt)
        {
            FitColumn();
            if (_count >= 0f && _root.activeSelf)
            {
                // Final score counts up quickly, easing out.
                _count += dt;
                float t = Mathf.Clamp01(_count / CountSeconds);
                float e = 1f - (1f - t) * (1f - t) * (1f - t);
                _score.SetText("{0}", Mathf.RoundToInt(_countTarget * e));
                if (t >= 1f) _count = -1f;
            }
            if (_fade < 0f) return;
            _fade += dt;
            _group.alpha = Mathf.Clamp01(_fade / 0.18f);
            if (_fade >= 0.18f) _fade = -1f;
        }
    }
}
