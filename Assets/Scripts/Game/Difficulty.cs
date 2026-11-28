using System;

namespace DTTR.Game
{
    public enum Phase { Beginner, Intermediate, Expert }

    /// <summary>Gameplay values for a given moment in a run.</summary>
    public struct DifficultyParams
    {
        public float SpawnIntervalMs;
        public float GreenLifetimeMs;
        public float BlueLifetimeMs;
        public float RedLifetimeMs;
        public int MaxCircles;
        public float RedChance;
        public float BlueChance;
        public float DiameterDp;
    }

    /// <summary>
    /// The difficulty curve. Values are defined per level and smoothly interpolated
    /// across the 50 points of each level, so difficulty never jumps.
    /// </summary>
    public static class Difficulty
    {
        public static int LevelForScore(int score, DifficultyConfig c)
        {
            if (score < 0) score = 0;
            return score / c.PointsPerLevel + 1;
        }

        /// <summary>0 at the start of a level, approaching 1 just before the next.</summary>
        public static float ProgressInLevel(int score, DifficultyConfig c)
        {
            if (score < 0) score = 0;
            return (score % c.PointsPerLevel) / (float)c.PointsPerLevel;
        }

        public static Phase PhaseForLevel(int level, DifficultyConfig c)
        {
            if (level >= c.ExpertFromLevel) return Phase.Expert;
            if (level >= c.IntermediateFromLevel) return Phase.Intermediate;
            return Phase.Beginner;
        }

        public static float SpawnIntervalAtLevel(int level, DifficultyConfig c) =>
            TimeCurve(level, c.SpawnIntervalStartMs, c.SpawnIntervalFactor, c.SpawnIntervalFloorMs, c);

        public static float GreenLifetimeAtLevel(int level, DifficultyConfig c) =>
            TimeCurve(level, c.GreenLifetimeStartMs, c.GreenLifetimeFactor, c.GreenLifetimeFloorMs, c);

        public static float DiameterAtLevel(int level, DifficultyConfig c)
        {
            double v = c.DiameterStartDp * Math.Pow(c.DiameterFactor, Math.Max(0, level - 1));
            return (float)Math.Max(c.DiameterFloorDp, v);
        }

        public static float RedChanceAtLevel(int level, DifficultyConfig c)
        {
            int i = level - 1;
            if (i < 0) i = 0;
            float v = i < c.RedChanceByLevel.Length ? c.RedChanceByLevel[i] : c.RedChanceCap;
            return Math.Min(v, c.RedChanceCap);
        }

        public static int MaxCirclesAtLevel(int level, DifficultyConfig c)
        {
            int v = c.MaxCirclesStart + Math.Max(0, level) / c.MaxCirclesLevelsPerStep;
            return Math.Min(v, c.MaxCirclesCap);
        }

        /// <summary>Values for a score, smoothed between this level and the next.</summary>
        public static DifficultyParams Evaluate(int score, DifficultyConfig c)
        {
            int level = LevelForScore(score, c);
            float t = ProgressInLevel(score, c);
            int next = level + 1;

            float green = Lerp(GreenLifetimeAtLevel(level, c), GreenLifetimeAtLevel(next, c), t);
            return new DifficultyParams
            {
                SpawnIntervalMs = Lerp(SpawnIntervalAtLevel(level, c), SpawnIntervalAtLevel(next, c), t),
                GreenLifetimeMs = green,
                BlueLifetimeMs = green * c.BlueLifetimeRatio,
                RedLifetimeMs = green * c.RedLifetimeRatio,
                MaxCircles = MaxCirclesAtLevel(level, c),
                RedChance = Lerp(RedChanceAtLevel(level, c), RedChanceAtLevel(next, c), t),
                BlueChance = c.BlueChance,
                DiameterDp = Lerp(DiameterAtLevel(level, c), DiameterAtLevel(next, c), t),
            };
        }

        // Levels 1..(Endless-1): start × factor^(level-1). After that, × EndlessFactor per extra level.
        static float TimeCurve(int level, float start, float factor, float floor, DifficultyConfig c)
        {
            if (level < 1) level = 1;
            int lastNormal = c.EndlessFromLevel - 1;
            double v = start * Math.Pow(factor, Math.Min(level, lastNormal) - 1);
            int endlessSteps = level - lastNormal;
            if (endlessSteps > 0) v *= Math.Pow(c.EndlessFactor, endlessSteps);
            return (float)Math.Max(floor, v);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
