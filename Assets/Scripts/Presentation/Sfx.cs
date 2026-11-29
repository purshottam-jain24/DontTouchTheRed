using UnityEngine;

namespace DTTR.Presentation
{
    public enum Sound { Tap, Blue, GameOver, Shield, LevelUp, Click, Achievement, Revive }

    /// <summary>
    /// Sound effects and background music. Every sound is synthesised in code when the app starts
    /// (no audio files to license, and nothing to download). Effects play through one source
    /// with PlayOneShot, so they can overlap; music loops quietly on a second source.
    /// </summary>
    public static class Sfx
    {
        const int Rate = 44100;
        const float EffectsVolume = 0.55f;
        const float MusicVolume = 0.22f;

        static AudioSource _fx, _taps, _music;
        static AudioClip[] _clips;
        static AudioClip _musicClip;
        static bool _soundOn = true, _musicOn;
        static int _tapStreak;
        static float _lastTapTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _fx = _taps = _music = null;
            _clips = null;
            _musicClip = null;
        }

        public static void Init(GameObject host)
        {
            _fx = host.AddComponent<AudioSource>();
            _fx.playOnAwake = false;
            _fx.volume = EffectsVolume;

            // Taps get their own source, because their pitch changes with the streak.
            _taps = host.AddComponent<AudioSource>();
            _taps.playOnAwake = false;
            _taps.volume = EffectsVolume;

            _music = host.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = MusicVolume;

            _clips = new AudioClip[8];
            _clips[(int)Sound.Tap] = Make("tap", 0.09f, TapWave);
            _clips[(int)Sound.Blue] = Make("blue", 0.20f, BlueWave);
            _clips[(int)Sound.GameOver] = Make("gameover", 0.55f, GameOverWave);
            _clips[(int)Sound.Shield] = Make("shield", 0.40f, ShieldWave);
            _clips[(int)Sound.LevelUp] = Make("levelup", 0.42f, LevelUpWave);
            _clips[(int)Sound.Click] = Make("click", 0.035f, ClickWave);
            _clips[(int)Sound.Achievement] = Make("achievement", 0.55f, AchievementWave);
            _clips[(int)Sound.Revive] = Make("revive", 0.45f, ReviveWave);
        }

        public static void Configure(bool soundOn, bool musicOn)
        {
            _soundOn = soundOn;
            if (_music == null || _musicOn == musicOn) { _musicOn = musicOn; return; }
            _musicOn = musicOn;
            if (musicOn)
            {
                if (_musicClip == null) _musicClip = MakeMusic(); // built only if the player wants music
                _music.clip = _musicClip;
                _music.Play();
            }
            else _music.Stop();
        }

        public static void Play(Sound s)
        {
            if (!_soundOn || _fx == null) return;
            if (s == Sound.Tap)
            {
                // Quick consecutive taps rise gently in pitch, then reset.
                float now = Time.unscaledTime;
                _tapStreak = now - _lastTapTime < 0.9f ? Mathf.Min(_tapStreak + 1, 8) : 0;
                _lastTapTime = now;
                _taps.pitch = 1f + _tapStreak * 0.03f;
                _taps.PlayOneShot(_clips[(int)s]);
                return;
            }
            _fx.PlayOneShot(_clips[(int)s], s == Sound.Click ? 0.5f : 1f);
        }

        // ── Synthesis ──────────────────────────────────────────

        delegate float Wave(float t, float duration);

        static AudioClip Make(string name, float seconds, Wave wave)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(wave((float)i / Rate, seconds), -1f, 1f);
            // Short fade at both ends so nothing clicks.
            int edge = Mathf.Min(64, n / 4);
            for (int i = 0; i < edge; i++)
            {
                float k = (float)i / edge;
                data[i] *= k;
                data[n - 1 - i] *= k;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
        static float Decay(float t, float rate) => Mathf.Exp(-t * rate);

        // Soft rising "bloop" with a touch of the octave.
        static float TapWave(float t, float d)
        {
            float f = Mathf.Lerp(700f, 1050f, t / d);
            return (Sin(f, t) * 0.8f + Sin(f * 2f, t) * 0.12f) * Decay(t, 38f) * 0.7f;
        }

        // Two bright notes for the +3 circle.
        static float BlueWave(float t, float d)
        {
            float a = Sin(1046.5f, t) * Decay(t, 30f);
            float t2 = t - 0.07f;
            float b = t2 > 0f ? Sin(1568f, t2) * Decay(t2, 22f) : 0f;
            return (a * 0.55f + b * 0.6f) * 0.75f;
        }

        // Low falling thump with a little grit.
        static float GameOverWave(float t, float d)
        {
            float f = Mathf.Lerp(220f, 55f, Mathf.Sqrt(t / d));
            float body = Mathf.Sin(2f * Mathf.PI * f * t) * Decay(t, 6f);
            float buzz = Sign(Sin(f * 0.5f, t)) * 0.12f * Decay(t, 10f);
            return (body * 0.9f + buzz) * 0.85f;
        }

        // Bell-like ping: the shield absorbed a red.
        static float ShieldWave(float t, float d)
        {
            float env = Decay(t, 9f);
            return (Sin(784f, t) * 0.5f + Sin(1176f, t) * 0.25f + Sin(2350f, t) * 0.08f * Decay(t, 25f)) * env;
        }

        // Rising three-note arpeggio (C, E, G).
        static float LevelUpWave(float t, float d)
        {
            float s = 0f;
            s += Note(523.25f, t, 0.00f);
            s += Note(659.25f, t, 0.09f);
            s += Note(783.99f, t, 0.18f) * 1.1f;
            return s * 0.45f;
        }

        static float AchievementWave(float t, float d)
        {
            float s = 0f;
            s += Note(659.25f, t, 0.00f);
            s += Note(783.99f, t, 0.08f);
            s += Note(1046.5f, t, 0.16f);
            s += Note(1318.5f, t, 0.24f) * 1.1f;
            return s * 0.38f;
        }

        static float ReviveWave(float t, float d)
        {
            float f = Mathf.Lerp(330f, 880f, Mathf.SmoothStep(0f, 1f, t / d));
            return (Sin(f, t) * 0.6f + Sin(f * 1.5f, t) * 0.15f) * Mathf.Sin(Mathf.PI * t / d) * 0.6f;
        }

        static float ClickWave(float t, float d) => Sin(1500f, t) * Decay(t, 140f) * 0.6f;

        static float Note(float hz, float t, float start)
        {
            float u = t - start;
            if (u < 0f) return 0f;
            float attack = Mathf.Clamp01(u / 0.006f);
            return (Sin(hz, u) + Sin(hz * 2f, u) * 0.15f) * attack * Decay(u, 9f);
        }

        static float Sign(float v) => v >= 0f ? 1f : -1f;

        /// <summary>
        /// A calm 16-second loop: soft pad chords (Am, F, C, G) with a quiet plucked arpeggio.
        /// Every note finishes inside the loop, so it repeats without a seam.
        /// </summary>
        static AudioClip MakeMusic()
        {
            const int rate = 22050;
            const float bar = 4f;
            int n = (int)(rate * bar * 4);
            var data = new float[n];

            float[][] chords =
            {
                new[] { 220.00f, 261.63f, 329.63f }, // Am
                new[] { 174.61f, 220.00f, 261.63f }, // F
                new[] { 196.00f, 261.63f, 329.63f }, // C (2nd inversion)
                new[] { 196.00f, 246.94f, 293.66f }, // G
            };

            for (int c = 0; c < 4; c++)
            {
                float[] notes = chords[c];
                int start = (int)(c * bar * rate);
                int len = (int)(bar * rate);

                // Pad: slow swell in and out within the bar.
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / rate;
                    float env = Mathf.Sin(Mathf.PI * t / bar);
                    env *= env;
                    float s = 0f;
                    for (int k = 0; k < notes.Length; k++)
                    {
                        float hz = notes[k];
                        s += Mathf.Sin(2f * Mathf.PI * hz * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * hz * 1.003f * t);
                    }
                    s += 0.5f * Mathf.Sin(2f * Mathf.PI * notes[0] * 0.5f * t); // bass
                    data[start + i] += s * env * 0.07f;
                }

                // Pluck: eighth notes up and down the chord, an octave up.
                for (int step = 0; step < 8; step++)
                {
                    float hz = notes[(step < 4 ? step : 7 - step) % 3] * 2f;
                    int s0 = start + (int)(step * 0.5f * rate);
                    int plen = (int)(0.45f * rate);
                    for (int i = 0; i < plen && s0 + i < n; i++)
                    {
                        float t = (float)i / rate;
                        float env = Mathf.Exp(-t * 7f) * Mathf.Clamp01(t / 0.004f);
                        data[s0 + i] += Mathf.Sin(2f * Mathf.PI * hz * t) * env * 0.09f;
                    }
                }
            }

            var clip = AudioClip.Create("music", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
