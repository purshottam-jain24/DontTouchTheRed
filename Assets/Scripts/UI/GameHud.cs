using DTTR.Game;
using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>Top bar during play: pause, score, best, level tag and level progress.</summary>
    public sealed class GameHud
    {
        public const float Height = 148f;

        readonly TextMeshProUGUI _score;
        readonly TextMeshProUGUI _bestLabel;
        readonly TextMeshProUGUI _bestValue;
        readonly Image _tagBg;
        readonly Image _tagBorder;
        readonly TextMeshProUGUI _tagText;
        readonly RectTransform _tag;
        readonly RectTransform _progressFill;
        readonly Image _progressFillImage;

        int _best;
        bool _newBest;
        int _target;     // > 0 in a daily challenge
        bool _reached;

        readonly CanvasGroup _group;
        float _pop = -1f; // score "pop" animation time, or -1
        readonly GameObject _shield;

        public GameHud(RectTransform parent, UnityAction onPause)
        {
            var bar = UIFactory.Strip(UIFactory.Rect("TopBar", parent), top: true, offset: 0f, height: Height);
            _group = bar.gameObject.AddComponent<CanvasGroup>();

            var pause = UIFactory.IconButton("Pause", bar, 48f, onPause, out var icon);
            UIFactory.Place((RectTransform)pause.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(48f, 48f));
            UIFactory.PauseIcon(icon, Theme.TextPrimary);

            // Shield indicator (rewarded "shield start"), under the pause button.
            var shield = UIFactory.Image("Shield", bar, SpriteFactory.Disc, Theme.WithAlpha(Theme.Blue, 0.16f));
            UIFactory.Place(shield.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -78f), new Vector2(36f, 36f));
            var shieldIcon = UIFactory.Icon("Icon", shield.transform, DTTR.Presentation.Icons.Shield, Theme.Blue, 20f);
            UIFactory.Place(shieldIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));
            _shield = shield.gameObject;
            _shield.SetActive(false);

            _score = UIFactory.Text("Score", bar, "0", Fonts.Heading, Theme.ScoreSize, Theme.TextPrimary);
            UIFactory.Place(_score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(220f, 76f));

            _bestLabel = UIFactory.Label("BestLabel", bar, "BEST", Theme.TextSecondary, TextAlignmentOptions.Right);
            UIFactory.Place(_bestLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -22f), new Vector2(110f, 16f));
            _bestValue = UIFactory.Text("BestValue", bar, "0", Fonts.Heading, 20f, Theme.TextPrimary, TextAlignmentOptions.Right);
            UIFactory.Place(_bestValue.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -40f), new Vector2(110f, 26f));

            _tagBg = UIFactory.Panel("LevelTag", bar, Color.clear, 14f);
            _tag = _tagBg.rectTransform;
            UIFactory.Place(_tag, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(200f, 26f));
            _tagBorder = UIFactory.Outline(_tag, Color.clear, 13f);
            _tagText = UIFactory.Label("Text", _tag, "LEVEL 1 · BEGINNER", Color.white);
            _tagText.fontSize = 13f;
            UIFactory.Fill(_tagText.rectTransform);

            _progressFill = UIFactory.ProgressBar("LevelProgress", bar, Color.white, 4f, out var progressRoot);
            _progressFillImage = _progressFill.GetComponent<Image>();
            UIFactory.Place(progressRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(120f, 4f));
        }

        /// <summary>Normal run: the right slot shows the best score.</summary>
        public void ResetRun(int best) => Reset(best, 0);

        /// <summary>Daily challenge: the right slot shows today's target.</summary>
        public void ResetDaily(int target) => Reset(0, target);

        void Reset(int best, int target)
        {
            _best = best;
            _target = target;
            _newBest = false;
            _reached = false;
            _bestLabel.text = target > 0 ? "TARGET" : "BEST";
            _bestLabel.color = Theme.TextSecondary;
            _bestValue.SetText("{0}", target > 0 ? target : best);
            SetScore(0, 0f);
            SetLevel(1, Phase.Beginner);
        }

        public void SetScore(int score, float levelProgress)
        {
            _score.SetText("{0}", score);
            _pop = score > 0 ? 0f : -1f;
            if (score == 0) _score.rectTransform.localScale = Vector3.one;
            UIFactory.SetProgress(_progressFill, levelProgress);

            if (_target > 0)
            {
                if (!_reached && score >= _target)
                {
                    _reached = true;
                    _bestLabel.text = "REACHED";
                    _bestLabel.color = Theme.Green;
                }
                return;
            }

            if (_best == 0)
            {
                _bestValue.SetText("{0}", score); // first game: best is whatever this run reaches
                return;
            }

            if (score > _best)
            {
                if (!_newBest)
                {
                    _newBest = true;
                    _bestLabel.text = "NEW BEST";
                    _bestLabel.color = Theme.Green;
                }
                _bestValue.SetText("{0}", score);
            }
        }

        public void SetShield(bool on) => _shield.SetActive(on);

        const float PopSeconds = 0.16f;

        /// <summary>Score pops up slightly and settles back each time it changes.</summary>
        public void Tick(float dt)
        {
            if (_pop < 0f) return;
            _pop += dt;
            float t = Mathf.Clamp01(_pop / PopSeconds);
            float s = 1f + 0.14f * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f);
            _score.rectTransform.localScale = new Vector3(s, s, 1f);
            if (t >= 1f)
            {
                _pop = -1f;
                _score.rectTransform.localScale = Vector3.one;
            }
        }

        /// <summary>Hidden while the Pause screen shows its own score.</summary>
        public void SetVisible(bool visible)
        {
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = visible;
        }

        public void SetLevel(int level, Phase phase)
        {
            Color c = Theme.ForPhase(phase);
            _tagText.text = "LEVEL " + level + " · " + Theme.PhaseName(phase);
            _tagText.color = c;
            _tagBg.color = Theme.WithAlpha(c, 0.08f);
            _tagBorder.color = Theme.WithAlpha(c, 0.45f);
            _progressFillImage.color = c;
            _tag.sizeDelta = new Vector2(_tagText.GetPreferredValues().x + 36f, 26f);
        }
    }
}
