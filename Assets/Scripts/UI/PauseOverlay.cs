using DTTR.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DTTR.UI
{
    /// <summary>Paused screen: dims the frozen game, shows the score, Resume / Restart / Home and quick toggles.</summary>
    public sealed class PauseOverlay
    {
        readonly AppContext _ctx;
        readonly GameObject _root;
        readonly TextMeshProUGUI _score;
        readonly Image _soundIcon, _vibrationIcon;

        public PauseOverlay(RectTransform parent, AppContext ctx, UnityAction onResume, UnityAction onRestart, UnityAction onHome)
        {
            _ctx = ctx;

            // Full-screen dim that also swallows taps, so nothing behind it can be touched.
            var dim = BackgroundThemes.Register(
                UIFactory.Image("PauseOverlay", parent, null, Color.black, raycast: true), ThemeRole.Background, 0.86f);
            UIFactory.Fill(dim.rectTransform);
            _root = dim.gameObject;

            var label = UIFactory.Label("ScoreLabel", dim.transform, "SCORE", Theme.TextSecondary);
            UIFactory.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(200f, 16f));
            _score = UIFactory.Text("Score", dim.transform, "0", Fonts.Heading, Theme.ScoreSize, Theme.TextPrimary);
            UIFactory.Place(_score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(240f, 76f));

            var card = UIFactory.Panel("Card", dim.transform, Theme.Surface, Theme.RadiusPanel);
            UIFactory.Outline(card.transform, Theme.Border, Theme.RadiusPanel);
            var cardRt = card.rectTransform;
            cardRt.anchorMin = new Vector2(0f, 0.5f);
            cardRt.anchorMax = new Vector2(1f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(-64f, 354f);
            cardRt.anchoredPosition = new Vector2(0f, -10f);
            var c = card.transform;

            var title = UIFactory.Text("Title", c, "Paused", Fonts.Heading, 28f, Theme.TextPrimary);
            UIFactory.Strip(title.rectTransform, top: true, offset: 26f, height: 36f);

            var resume = UIFactory.Button("Resume", c, "Resume", UIFactory.ButtonStyle.Primary, onResume, 20f, Icons.Play, 18f);
            UIFactory.Strip((RectTransform)resume.transform, top: true, offset: 80f, height: 60f, sideInset: 22f);
            var restart = UIFactory.Button("Restart", c, "Restart", UIFactory.ButtonStyle.Secondary, onRestart, 17f);
            UIFactory.Strip((RectTransform)restart.transform, top: true, offset: 152f, height: 52f, sideInset: 22f);
            var home = UIFactory.Button("Home", c, "Home", UIFactory.ButtonStyle.Secondary, onHome, 17f);
            UIFactory.Strip((RectTransform)home.transform, top: true, offset: 216f, height: 52f, sideInset: 22f);

            var sound = UIFactory.IconButton("SoundToggle", c, 48f, Icons.Speaker, 22f, ToggleSound, out _soundIcon);
            UIFactory.Place((RectTransform)sound.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-30f, 24f), new Vector2(48f, 48f));
            var vibration = UIFactory.IconButton("VibrationToggle", c, 48f, Icons.Vibrate, 22f, ToggleVibration, out _vibrationIcon);
            UIFactory.Place((RectTransform)vibration.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(30f, 24f), new Vector2(48f, 48f));

            _root.SetActive(false);
        }

        void ToggleSound()
        {
            _ctx.SetSound(!_ctx.Data.soundOn);
            RefreshToggles();
        }

        void ToggleVibration()
        {
            _ctx.SetVibration(!_ctx.Data.vibrationOn);
            if (_ctx.Data.vibrationOn) _ctx.Haptics.Tap(); // a little confirmation buzz
            RefreshToggles();
        }

        void RefreshToggles()
        {
            bool s = _ctx.Data.soundOn, v = _ctx.Data.vibrationOn;
            _soundIcon.sprite = s ? Icons.Speaker : Icons.SpeakerOff;
            _soundIcon.color = s ? Theme.TextPrimary : Theme.TextSecondary;
            _vibrationIcon.sprite = v ? Icons.Vibrate : Icons.VibrateOff;
            _vibrationIcon.color = v ? Theme.TextPrimary : Theme.TextSecondary;
        }

        public bool Visible => _root.activeSelf;

        public void Show(int score)
        {
            _score.SetText("{0}", score);
            RefreshToggles();
            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
