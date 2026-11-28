namespace DTTR.Game
{
    /// <summary>
    /// Every tunable gameplay number lives here (spec section 5 and the fairness rules in section 4).
    /// Change values here to rebalance the game without touching game logic.
    /// Times are in milliseconds, sizes in dp.
    /// </summary>
    public sealed class DifficultyConfig
    {
        public static readonly DifficultyConfig Default = new DifficultyConfig();

        // ── Levels ─────────────────────────────────────────────
        public int PointsPerLevel = 50;
        public int IntermediateFromLevel = 3;   // levels 1–2 Beginner
        public int ExpertFromLevel = 6;         // levels 3–5 Intermediate, 6+ Expert
        public int EndlessFromLevel = 11;       // score 500+

        // ── Spawn interval ─────────────────────────────────────
        public float SpawnIntervalStartMs = 900f;
        public float SpawnIntervalFactor = 0.87f;
        public float SpawnIntervalFloorMs = 220f;

        // ── Lifetimes ──────────────────────────────────────────
        public float GreenLifetimeStartMs = 1600f;
        public float GreenLifetimeFactor = 0.88f;
        public float GreenLifetimeFloorMs = 450f;
        public float BlueLifetimeRatio = 0.70f;  // of green
        public float RedLifetimeRatio = 1.00f;   // of green

        /// <summary>From <see cref="EndlessFromLevel"/> on, interval and lifetime shrink by this per level instead.</summary>
        public float EndlessFactor = 0.97f;

        // ── Circle count ───────────────────────────────────────
        public int MaxCirclesStart = 2;          // level 1
        public int MaxCirclesLevelsPerStep = 2;  // +1 every two levels
        public int MaxCirclesCap = 8;

        // ── Spawn chances ──────────────────────────────────────
        /// <summary>Red chance for levels 1, 2, 3… Levels past the end use <see cref="RedChanceCap"/>.</summary>
        public float[] RedChanceByLevel = { 0.15f, 0.20f, 0.24f, 0.28f, 0.31f, 0.34f, 0.36f, 0.38f, 0.40f };
        public float RedChanceCap = 0.40f;
        public float BlueChance = 0.10f;

        // ── Circle size ────────────────────────────────────────
        public float DiameterStartDp = 96f;
        public float DiameterFactor = 0.95f;
        public float DiameterFloorDp = 52f;

        // ── Scoring ────────────────────────────────────────────
        public int GreenPoints = 1;
        public int BluePoints = 3;

        // ── Fairness and feel ──────────────────────────────────
        public float MinGapDp = 16f;               // between circle edges
        public float EdgeMarginDp = 8f;            // between circles and the play-area edge
        public float SafeTapMarginDp = 4f;         // forgiveness for green/blue
        public float RedTapExclusionDp = 80f;      // no red this close to the last tap…
        public float RedTapExclusionMs = 300f;     // …for this long after it
        public int MaxPlacementAttempts = 20;
        public float FirstSpawnDelayMs = 350f;     // first circle appears quickly
        public float ReviveGraceMs = 1500f;
        public int MaxRevivesPerRun = 3;           // each revive needs its own rewarded ad
        public float MaxFrameDeltaMs = 100f;       // clamp hitches so circles never expire unseen
    }
}
