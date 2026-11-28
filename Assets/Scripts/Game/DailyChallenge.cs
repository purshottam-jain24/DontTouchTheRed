using System;

namespace DTTR.Game
{
    /// <summary>
    /// The daily challenge: one target and one random seed per calendar day (device local time),
    /// identical on every device. Days are stored as yyyyMMdd integers.
    /// </summary>
    public static class DailyChallenge
    {
        /// <summary>Possible targets. Chosen per day from the date, so everyone gets the same one.</summary>
        public static readonly int[] Targets = { 40, 50, 60, 70, 80, 90, 100 };

        public const int StreakBarDays = 7;

        public static int DayKey(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;

        public static DateTime FromDayKey(int key) => new DateTime(key / 10000, key / 100 % 100, key % 100);

        public static uint SeedFor(int dayKey) => (uint)dayKey;

        public static int TargetFor(int dayKey)
        {
            // Hash the date so neighbouring days don't follow an obvious pattern.
            uint h = (uint)dayKey * 2654435761u;
            h ^= h >> 15;
            return Targets[h % (uint)Targets.Length];
        }

        public static bool IsYesterday(int dayKey, int todayKey) =>
            dayKey > 0 && DayKey(FromDayKey(todayKey).AddDays(-1)) == dayKey;
    }

    /// <summary>The player's daily-challenge history. Serialised as part of the save file.</summary>
    [Serializable]
    public sealed class DailyRecord
    {
        public int bestDay;        // day of bestScore
        public int bestScore;      // best daily-challenge score on bestDay
        public int lastCompleted;  // last day the target was reached
        public int streak;         // consecutive days ending on lastCompleted

        public int BestToday(int today) => bestDay == today ? bestScore : 0;

        public bool CompletedToday(int today) => lastCompleted == today;

        /// <summary>Current streak: still alive if the target was met today or yesterday.</summary>
        public int CurrentStreak(int today) =>
            lastCompleted == today || DailyChallenge.IsYesterday(lastCompleted, today) ? streak : 0;

        /// <summary>Records a finished daily run. Returns true if this run completed today's target for the first time.</summary>
        public bool RecordRun(int today, int score, int target)
        {
            if (bestDay != today)
            {
                bestDay = today;
                bestScore = 0;
            }
            if (score > bestScore) bestScore = score;

            if (score < target || lastCompleted == today) return false;

            streak = DailyChallenge.IsYesterday(lastCompleted, today) ? streak + 1 : 1;
            lastCompleted = today;
            return true;
        }
    }
}
