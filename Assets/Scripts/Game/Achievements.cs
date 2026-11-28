namespace DTTR.Game
{
    public enum AchievementId
    {
        FirstGame,
        Score10,
        Score50,
        Score100,
        Score150,
        Score250,
        Score500,
        ReachExpert,
        TenBlues,
        WeekStreak,
        HundredGames,
        FirstRevive,
    }

    /// <summary>
    /// The 12 achievements and the rules that unlock them. Unlocked achievements are stored as a
    /// bit mask (bit n = <see cref="AchievementId"/> n). All checks are allocation-free, so they can
    /// run during play.
    /// </summary>
    public static class Achievements
    {
        public const int Count = 12;
        public const int BluesInOneRun = 10;
        public const int StreakDays = 7;
        public const int GamesTarget = 100;

        static readonly int[] ScoreThresholds = { 10, 50, 100, 150, 250, 500 };
        static readonly AchievementId[] ScoreIds =
        {
            AchievementId.Score10, AchievementId.Score50, AchievementId.Score100,
            AchievementId.Score150, AchievementId.Score250, AchievementId.Score500,
        };

        static readonly string[] Titles =
        {
            "First game", "Warming up", "Getting good", "Century", "Sharp eyes", "Untouchable", "Legend",
            "Expert", "Blue streak", "Committed", "Regular", "Second chance",
        };

        static readonly string[] Descriptions =
        {
            "Finish your first game",
            "Score 10 in one run",
            "Score 50 in one run",
            "Score 100 in one run",
            "Score 150 in one run",
            "Score 250 in one run",
            "Score 500 in one run",
            "Reach the Expert phase",
            "Tap 10 blue circles in one run",
            "Hit the daily target 7 days in a row",
            "Play 100 games",
            "Revive for the first time",
        };

        public static string Title(AchievementId id) => Titles[(int)id];
        public static string Description(AchievementId id) => Descriptions[(int)id];

        public static bool Has(int mask, AchievementId id) => (mask & (1 << (int)id)) != 0;
        public static int With(int mask, AchievementId id) => mask | (1 << (int)id);

        public static int CountUnlocked(int mask)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if ((mask & (1 << i)) != 0) n++;
            return n;
        }

        /// <summary>Checks the in-run achievements (score, phase, blues). Returns the updated mask.</summary>
        public static int CheckRun(int mask, int score, int level, int blueTaps, DifficultyConfig cfg)
        {
            for (int i = 0; i < ScoreThresholds.Length; i++)
                if (score >= ScoreThresholds[i]) mask = With(mask, ScoreIds[i]);
            if (Difficulty.PhaseForLevel(level, cfg) == Phase.Expert) mask = With(mask, AchievementId.ReachExpert);
            if (blueTaps >= BluesInOneRun) mask = With(mask, AchievementId.TenBlues);
            return mask;
        }

        /// <summary>Checks the achievements that depend on totals. Returns the updated mask.</summary>
        public static int CheckTotals(int mask, int gamesPlayed, int dailyStreak, bool hasRevived)
        {
            if (gamesPlayed >= 1) mask = With(mask, AchievementId.FirstGame);
            if (gamesPlayed >= GamesTarget) mask = With(mask, AchievementId.HundredGames);
            if (dailyStreak >= StreakDays) mask = With(mask, AchievementId.WeekStreak);
            if (hasRevived) mask = With(mask, AchievementId.FirstRevive);
            return mask;
        }

        /// <summary>First achievement present in <paramref name="after"/> but not <paramref name="before"/>, or -1.</summary>
        public static int FirstNew(int before, int after)
        {
            int added = after & ~before;
            for (int i = 0; i < Count; i++) if ((added & (1 << i)) != 0) return i;
            return -1;
        }
    }
}
