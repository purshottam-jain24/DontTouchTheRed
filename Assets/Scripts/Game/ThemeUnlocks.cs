namespace DTTR.Game
{
    /// <summary>Background themes and the best score that unlocks each one. Colours live in the UI layer.</summary>
    public static class ThemeUnlocks
    {
        public static readonly string[] Names = { "Midnight", "Graphite", "Forest", "Ocean" };
        public static readonly int[] UnlockScores = { 0, 0, 150, 300 };

        public static int Count => Names.Length;

        public static bool IsUnlocked(int index, int bestScore) =>
            index >= 0 && index < Count && bestScore >= UnlockScores[index];

        /// <summary>Index of a theme unlocked by reaching <paramref name="score"/> that <paramref name="previousBest"/> hadn't, or -1.</summary>
        public static int NewlyUnlocked(int previousBest, int score)
        {
            for (int i = 0; i < Count; i++)
                if (UnlockScores[i] > previousBest && UnlockScores[i] <= score) return i;
            return -1;
        }
    }
}
