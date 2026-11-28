using System;
using DTTR.Game;

namespace DTTR.Data
{
    /// <summary>
    /// Everything the game remembers between launches. Serialised to JSON with JsonUtility,
    /// so new fields can be added later: old save files simply get their default values.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        // Progress
        public int bestScore;
        public int gamesPlayed;

        // First-run
        public bool tutorialSeen;

        // Retention
        public int achievements;                       // bit mask, see DTTR.Game.Achievements
        public DailyRecord daily = new DailyRecord();
        public int themeIndex;                         // see DTTR.Game.ThemeUnlocks
        public bool hasRevived;

        // Ads (interstitial pacing, see DTTR.Ads.InterstitialPolicy)
        public int gamesSinceInterstitial;
        public long lastInterstitialUnix;   // seconds since 1970 (UTC), 0 = never
        public int lastSessionDay;          // yyyyMMdd of the last app launch

        // Settings
        public bool soundOn = true;
        public bool musicOn = false;
        public bool vibrationOn = true;
    }
}
