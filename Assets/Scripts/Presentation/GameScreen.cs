using DTTR.Game;
using DTTR.Platform;
using DTTR.UI;
using UnityEngine;
using UnityEngine.Events;

namespace DTTR.Presentation
{
    /// <summary>
    /// The game screen: feeds frame time and taps into <see cref="GameEngine"/>, turns engine
    /// events into visuals, and records results. This is the only place the two meet.
    /// </summary>
    public sealed class GameScreen : ScreenBase, IGameListener
    {
        const float GameOverDelay = 0.45f; // let the player see which red they touched
        const float HintSeconds = 6f;

        readonly AppContext _ctx;
        readonly UnityAction _goHome;
        readonly GameEngine _engine;
        readonly PlayfieldRenderer _renderer;
        readonly GameHud _hud;
        readonly Banner _banner;
        readonly PauseOverlay _pause;
        readonly GameOverOverlay _gameOver;
        readonly HowToPlayOverlay _howTo;
        readonly RectTransform _layer;
        readonly CanvasGroup _hint;

        float _gameOverTimer = -1f;
        float _hintTimer;
        int _bestAtStart;
        int _achievementsAtStart;
        Vector2 _bounds;

        // Daily challenge
        bool _daily;
        int _dayKey;
        int _target;
        bool _targetDoneAtStart;
        bool _targetAnnounced;
        int _themeAnnounced;

        // Rewarded "shield start": applies to the next run only.
        bool _shieldNextRun;

        public GameEngine Engine => _engine;

        public GameScreen(RectTransform parent, AppContext ctx, UnityAction goHome) : base("GameScreen", parent)
        {
            _ctx = ctx;
            _goHome = goHome;
            _engine = new GameEngine();
            _engine.SetListener(this);

            _hud = new GameHud(Root, OnPausePressed);

            // Play area panel below the top bar.
            var panel = BackgroundThemes.Register(
                UIFactory.Panel("PlayArea", Root, Theme.PlayArea, Theme.RadiusPanel, raycast: true), ThemeRole.PlayArea);
            UIFactory.Fill(panel.rectTransform, 16f, 16f, 16f, GameHud.Height);

            var hint = UIFactory.Text("Hint", panel.transform, "Tap green and blue · avoid red", Fonts.Body, 14f, Theme.TextSecondary);
            UIFactory.Strip(hint.rectTransform, top: false, offset: 18f, height: 20f);
            _hint = hint.gameObject.AddComponent<CanvasGroup>();

            _layer = UIFactory.Fill(UIFactory.Rect("Circles", panel.transform));
            _layer.pivot = Vector2.zero;
            // Own canvas: circles change every frame, and this keeps that from rebuilding the rest of the UI.
            _layer.gameObject.AddComponent<Canvas>();

            _renderer = panel.gameObject.AddComponent<PlayfieldRenderer>();
            _renderer.Build(_layer);

            var input = panel.gameObject.AddComponent<PlayAreaInput>();
            input.Layer = _layer;
            input.OnTap = OnTap;

            _banner = new Banner(panel.rectTransform);
            _howTo = new HowToPlayOverlay(panel.rectTransform, OnTutorialDone);
            _pause = new PauseOverlay(Root, ctx, OnResumePressed, OnRestartPressed, OnHomePressed);
            _gameOver = new GameOverOverlay(Root, OnPlayAgainPressed, OnHomeFromGameOver, OnShare, OnRevivePressed);
        }

        // ── Entry ──────────────────────────────────────────────

        /// <summary>Called when the player presses Play (or Start challenge for the daily run).</summary>
        public void Begin(bool daily, bool shield = false)
        {
            _daily = daily;
            _shieldNextRun = shield && !daily; // the daily challenge stays the same for everyone
            _dayKey = _ctx.Today;
            _target = daily ? DailyChallenge.TargetFor(_dayKey) : 0;

            ResetView();
            if (!_ctx.Data.tutorialSeen)
            {
                if (_daily) _hud.ResetDaily(_target);
                else _hud.ResetRun(_ctx.Data.bestScore);
                _howTo.Show();
                return;
            }
            StartNewRun();
        }

        void OnTutorialDone()
        {
            _ctx.Data.tutorialSeen = true;
            _ctx.Save();
            _howTo.Hide();
            StartNewRun();
        }

        public void StartNewRun()
        {
            ResetView();
            _bestAtStart = _ctx.Data.bestScore;
            _achievementsAtStart = _ctx.Data.achievements;
            _targetDoneAtStart = _daily && _ctx.Data.daily.CompletedToday(_dayKey);
            _targetAnnounced = false;
            _themeAnnounced = -1;
            UpdateBounds();

            // The daily challenge uses the date as its seed, so every player gets the same circles.
            uint seed = _daily ? DailyChallenge.SeedFor(_dayKey) : (uint)System.Environment.TickCount;
            _engine.StartRun(seed, _shieldNextRun);
            _hud.SetShield(_shieldNextRun);
            _shieldNextRun = false;
            if (_daily) _hud.ResetDaily(_target);
            else _hud.ResetRun(_bestAtStart);
        }

        void ResetView()
        {
            _pause.Hide();
            _hud.SetVisible(true);
            _gameOver.Hide();
            _howTo.Hide();
            _banner.Clear();
            _renderer.ClearAll();
            _gameOverTimer = -1f;
            _hintTimer = 0f;
            _hint.alpha = 1f;
        }

        // ── Frame ──────────────────────────────────────────────

        public override void Tick(float dt)
        {
            UpdateBounds();

            _engine.Update(dt);
            _renderer.Tick(_engine, dt, animate: _engine.State != GameState.Paused);
            _banner.Tick(_engine.State == GameState.Paused ? 0f : dt);
            _hud.Tick(dt);
            _gameOver.Tick(dt);

            if (_engine.State == GameState.Playing && _hintTimer < HintSeconds + 1f)
            {
                _hintTimer += dt;
                _hint.alpha = Mathf.Clamp01(HintSeconds + 1f - _hintTimer);
            }

            if (_gameOverTimer >= 0f)
            {
                _gameOverTimer += dt;
                if (_gameOverTimer >= GameOverDelay)
                {
                    _gameOverTimer = -1f;
                    _gameOver.Show(_engine.Score, _bestAtStart, _daily ? _target : 0, UnlockedSummary(),
                        revivesLeft: _ctx.Ads.IsRewardedReady ? _engine.RevivesLeft : 0);
                }
            }
        }

        void UpdateBounds()
        {
            Rect r = _layer.rect;
            var size = new Vector2(r.width, r.height);
            if (size == _bounds) return;
            _bounds = size;
            _engine.SetBounds(size.x, size.y);
        }

        void OnTap(float x, float y) => _engine.Tap(x, y);

        // ── Pause, navigation, lifecycle ───────────────────────

        void OnPausePressed()
        {
            if (_engine.State != GameState.Playing) return;
            _engine.Pause();
            _hud.SetVisible(false);
            _pause.Show(_engine.Score);
        }

        void OnResumePressed()
        {
            _pause.Hide();
            _hud.SetVisible(true);
            _engine.Resume();
        }

        void OnRestartPressed()
        {
            RecordAbandonedRun();
            StartNewRun();
        }

        void OnHomePressed()
        {
            RecordAbandonedRun();
            LeaveToHome();
        }

        // Leaving a finished game is the only moment an interstitial may appear.
        void OnPlayAgainPressed()
        {
            _gameOver.SetInteractable(false);
            _ctx.AfterGameEnded(StartNewRun);
        }

        void OnHomeFromGameOver()
        {
            _gameOver.SetInteractable(false);
            _ctx.AfterGameEnded(LeaveToHome);
        }

        // ── Revive ─────────────────────────────────────────────

        void OnRevivePressed()
        {
            if (!_engine.CanRevive || !_ctx.Ads.IsRewardedReady)
            {
                _gameOver.SetReviveVisible(false);
                return;
            }
            _gameOver.SetInteractable(false);
            _ctx.Ads.ShowRewarded(OnRewardedFinished);
        }

        void OnRewardedFinished(bool earned)
        {
            if (!earned || !_engine.CanRevive)
            {
                // Closed early or failed: stay on Game Over without the button.
                _gameOver.SetInteractable(true);
                _gameOver.SetReviveVisible(false);
                return;
            }

            // The run continues, so it no longer counts as a finished game.
            var d = _ctx.Data;
            d.gamesPlayed = Mathf.Max(0, d.gamesPlayed - 1);
            d.gamesSinceInterstitial = Mathf.Max(0, d.gamesSinceInterstitial - 1);
            d.hasRevived = true;
            int newAchievement = _ctx.CheckTotalAchievements();
            _ctx.Save();

            _engine.Revive(); // clears every red and gives a 1.5 s grace period
            Sfx.Play(Sound.Revive);
            _gameOver.Hide();
            _hud.SetVisible(true);
            if (newAchievement >= 0)
                _banner.Enqueue("ACHIEVEMENT UNLOCKED", Achievements.Title((AchievementId)newAchievement), Theme.Green);
        }

        void LeaveToHome()
        {
            ResetView();
            _engine.Pause();
            _goHome();
        }

        void OnShare()
        {
            string text = _daily
                ? "I scored " + _engine.Score + " in today's Don't Touch the Red daily challenge. Can you beat it?"
                : "I scored " + _engine.Score + " in Don't Touch the Red. Can you beat it?";
            AndroidSystem.ShareText(text, "Share your score");
        }

        /// <summary>App went to the background or lost focus.</summary>
        public void OnAppPaused()
        {
            OnPausePressed();
            // If the process gets killed while in the background, keep the best score reached so far.
            if (_engine.State == GameState.Paused && _engine.Score > _ctx.Data.bestScore)
            {
                _ctx.Data.bestScore = _engine.Score;
                _ctx.Save();
            }
        }

        public override bool OnBack()
        {
            if (_howTo.Visible) { LeaveToHome(); return true; }
            if (_gameOver.Visible) { LeaveToHome(); return true; }
            if (_pause.Visible) { OnResumePressed(); return true; }
            if (_engine.State == GameState.Playing) { OnPausePressed(); return true; }
            return true; // game-over delay: ignore
        }

        // ── Results ────────────────────────────────────────────

        void RecordRun(int score)
        {
            var d = _ctx.Data;
            d.gamesPlayed++;
            d.gamesSinceInterstitial++;
            if (score > d.bestScore) d.bestScore = score;
            if (_daily) d.daily.RecordRun(_dayKey, score, _target);
            CheckRunAchievements(announce: false);
            _ctx.CheckTotalAchievements();
            _ctx.Save();
        }

        /// <summary>Checks score / phase / blue achievements. Shows a banner for each new one during play.</summary>
        void CheckRunAchievements(bool announce)
        {
            int before = _ctx.Data.achievements;
            int after = Achievements.CheckRun(before, _engine.Score, _engine.Level, _engine.BlueTaps, _engine.Config);
            if (after == before) return;
            _ctx.Data.achievements = after;
            if (!announce) return;
            for (int i = 0; i < Achievements.Count; i++)
            {
                var id = (AchievementId)i;
                if (Achievements.Has(after, id) && !Achievements.Has(before, id))
                {
                    _banner.Enqueue("ACHIEVEMENT UNLOCKED", Achievements.Title(id), Theme.Green);
                    Sfx.Play(Sound.Achievement);
                }
            }
        }

        /// <summary>"Unlocked: …" line for the Game Over screen, or null.</summary>
        string UnlockedSummary()
        {
            var sb = new System.Text.StringBuilder();
            int added = _ctx.Data.achievements & ~_achievementsAtStart;
            for (int i = 0; i < Achievements.Count; i++)
            {
                if ((added & (1 << i)) == 0) continue;
                sb.Append(sb.Length == 0 ? "Unlocked: " : ", ").Append(Achievements.Title((AchievementId)i));
            }
            for (int i = 0; i < ThemeUnlocks.Count; i++)
            {
                int need = ThemeUnlocks.UnlockScores[i];
                if (need <= _bestAtStart || need > _engine.Score) continue;
                sb.Append(sb.Length == 0 ? "Unlocked: " : " · ").Append(ThemeUnlocks.Names[i]).Append(" theme");
            }
            return sb.Length == 0 ? null : sb.ToString();
        }

        /// <summary>Leaving mid-run (Restart or Home) still counts if the player scored.</summary>
        void RecordAbandonedRun()
        {
            if ((_engine.State == GameState.Playing || _engine.State == GameState.Paused) && _engine.Score > 0)
                RecordRun(_engine.Score);
        }

        // ── Engine events ──────────────────────────────────────

        public void OnCircleSpawned(Circle c) => _renderer.Show(c);

        public void OnCircleTapped(Circle c, int points)
        {
            _renderer.TapEffect(c, points);
            _renderer.Hide(c.Slot, tapped: true);
            _ctx.Haptics.Tap();
            Sfx.Play(c.Kind == CircleKind.Blue ? Sound.Blue : Sound.Tap);
        }

        public void OnCircleExpired(Circle c) => _renderer.Hide(c.Slot, tapped: false);

        public void OnCircleCleared(Circle c) => _renderer.Hide(c.Slot, tapped: false);

        public void OnScoreChanged(int score)
        {
            _hud.SetScore(score, _engine.LevelProgress);
            CheckRunAchievements(announce: true);

            int theme = ThemeUnlocks.NewlyUnlocked(_bestAtStart, score);
            if (theme > 0 && theme != _themeAnnounced)
            {
                _themeAnnounced = theme;
                _banner.Enqueue("THEME UNLOCKED", ThemeUnlocks.Names[theme] + " · choose it in Settings", Theme.Blue);
            }

            if (_daily && !_targetDoneAtStart && !_targetAnnounced && score >= _target)
            {
                _targetAnnounced = true;
                _banner.Enqueue("TARGET REACHED", "Today's challenge complete", Theme.Green);
            }
        }

        public void OnLevelChanged(int level)
        {
            Phase phase = Difficulty.PhaseForLevel(level, _engine.Config);
            _hud.SetLevel(level, phase);
            Sfx.Play(Sound.LevelUp);
            _banner.Enqueue("LEVEL UP", "Level " + level + " · " + PhaseTitle(phase), Theme.ForPhase(phase));
            CheckRunAchievements(announce: true);
        }

        public void OnGameOver(Circle red)
        {
            _renderer.HighlightHit(red.Slot);
            _ctx.Haptics.GameOver();
            Sfx.Play(Sound.GameOver);
            RecordRun(_engine.Score);
            _gameOverTimer = 0f;
        }

        public void OnShieldUsed(Circle red)
        {
            _renderer.TapEffect(red, 0);
            _renderer.Hide(red.Slot, tapped: true);
            _hud.SetShield(false);
            _ctx.Haptics.GameOver();
            Sfx.Play(Sound.Shield);
            _banner.Enqueue("SHIELD USED", "That red was on the house", Theme.Blue);
        }

        static string PhaseTitle(Phase p) =>
            p == Phase.Beginner ? "Beginner" : p == Phase.Intermediate ? "Intermediate" : "Expert";
    }
}
