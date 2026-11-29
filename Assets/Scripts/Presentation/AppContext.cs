using System;
using DTTR.Ads;
using DTTR.Data;
using DTTR.Game;
using DTTR.Platform;
using DTTR.UI;

namespace DTTR.Presentation
{
    /// <summary>Shared services handed to every screen: saved data, ads and platform features.</summary>
    public sealed class AppContext
    {
        public readonly SaveStore Store;
        public readonly Haptics Haptics;
        public readonly IAdsManager Ads;
        public readonly InterstitialPolicy InterstitialPolicy = new InterstitialPolicy();

        /// <summary>True if this launch is the player's first session today (no interstitials then).</summary>
        public readonly bool FirstSessionToday;

        public SaveData Data => Store.Data;

        /// <summary>Today as yyyyMMdd in the device's local time.</summary>
        public int Today => DailyChallenge.DayKey(DateTime.Now);

        public AppContext(SaveStore store, Haptics haptics, IAdsManager ads)
        {
            Store = store;
            Haptics = haptics;
            Ads = ads;

            if (!ThemeUnlocks.IsUnlocked(Data.themeIndex, Data.bestScore)) Data.themeIndex = 0;

            // Grant anything already earned before achievements existed (e.g. saves from Phase 2).
            var cfg = DifficultyConfig.Default;
            Data.achievements = Achievements.CheckRun(Data.achievements, Data.bestScore,
                Difficulty.LevelForScore(Data.bestScore, cfg), 0, cfg);
            CheckTotalAchievements();

            FirstSessionToday = Data.lastSessionDay != Today;
            Data.lastSessionDay = Today;
            Save();

            ApplySettings();
        }

        public void Save() => Store.Save();

        /// <summary>Push the saved settings into the services that use them.</summary>
        public void ApplySettings()
        {
            Haptics.Enabled = Data.vibrationOn;
            Sfx.Configure(Data.soundOn, Data.musicOn);
            BackgroundThemes.Apply(Data.themeIndex);
        }

        public void SetSound(bool on) { Data.soundOn = on; ApplySettings(); Save(); }
        public void SetMusic(bool on) { Data.musicOn = on; ApplySettings(); Save(); }
        public void SetVibration(bool on) { Data.vibrationOn = on; ApplySettings(); Save(); }

        public bool SetTheme(int index)
        {
            if (!ThemeUnlocks.IsUnlocked(index, Data.bestScore)) return false;
            Data.themeIndex = index;
            ApplySettings();
            Save();
            return true;
        }

        /// <summary>
        /// Re-checks the achievements that depend on totals (games played, streak, revive).
        /// Returns the first newly unlocked one, or -1. Does not save.
        /// </summary>
        public int CheckTotalAchievements()
        {
            int before = Data.achievements;
            Data.achievements = Achievements.CheckTotals(before, Data.gamesPlayed,
                Data.daily.CurrentStreak(Today), Data.hasRevived);
            return Achievements.FirstNew(before, Data.achievements);
        }

        // ── Interstitials ──────────────────────────────────────

        static long NowUnix => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>
        /// Called when the player leaves a finished game (Play again / Home). Shows an interstitial
        /// if the pacing rules allow and one is loaded, then runs <paramref name="then"/>.
        /// </summary>
        public void AfterGameEnded(Action then)
        {
            double since = Data.lastInterstitialUnix == 0 ? double.MaxValue : NowUnix - Data.lastInterstitialUnix;
            if (!Ads.IsInterstitialReady || !InterstitialPolicy.ShouldShow(Data.gamesSinceInterstitial, since, FirstSessionToday))
            {
                then();
                return;
            }

            Data.gamesSinceInterstitial = 0;
            Data.lastInterstitialUnix = NowUnix;
            Save();
            Ads.ShowInterstitial(then);
        }
    }
}
