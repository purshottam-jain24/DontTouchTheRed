using DTTR.Game;
using NUnit.Framework;

namespace DTTR.Tests
{
    public class DifficultyTests
    {
        static readonly DifficultyConfig C = DifficultyConfig.Default;

        [TestCase(0, 1)]
        [TestCase(49, 1)]
        [TestCase(50, 2)]
        [TestCase(99, 2)]
        [TestCase(100, 3)]
        [TestCase(150, 4)]
        [TestCase(500, 11)]
        public void LevelIsScoreDiv50PlusOne(int score, int level)
        {
            Assert.AreEqual(level, Difficulty.LevelForScore(score, C));
        }

        [TestCase(1, Phase.Beginner)]
        [TestCase(2, Phase.Beginner)]
        [TestCase(3, Phase.Intermediate)]
        [TestCase(5, Phase.Intermediate)]
        [TestCase(6, Phase.Expert)]
        [TestCase(40, Phase.Expert)]
        public void Phases(int level, Phase phase)
        {
            Assert.AreEqual(phase, Difficulty.PhaseForLevel(level, C));
        }

        // Reference table from the spec (section 5), rounded the same way.
        [TestCase(1, 0.90f, 1.60f, 2, 0.15f, 96)]
        [TestCase(2, 0.79f, 1.41f, 3, 0.20f, 91)]
        [TestCase(3, 0.68f, 1.24f, 3, 0.24f, 87)]
        [TestCase(4, 0.59f, 1.09f, 4, 0.28f, 82)]
        [TestCase(5, 0.52f, 0.96f, 4, 0.31f, 78)]
        [TestCase(6, 0.45f, 0.85f, 5, 0.34f, 74)]
        [TestCase(7, 0.39f, 0.75f, 5, 0.36f, 71)]
        [TestCase(8, 0.34f, 0.66f, 6, 0.38f, 67)]
        [TestCase(9, 0.30f, 0.58f, 6, 0.40f, 64)]
        [TestCase(10, 0.26f, 0.51f, 7, 0.40f, 60)]
        public void MatchesSpecTable(int level, float intervalS, float lifetimeS, int max, float red, int size)
        {
            Assert.AreEqual(intervalS, Difficulty.SpawnIntervalAtLevel(level, C) / 1000f, 0.01f, "interval");
            // The spec table rounds loosely (e.g. level 2 interval 0.783 s is listed as 0.79 s; level 7 lifetime 0.743 s as 0.75 s).
            Assert.AreEqual(lifetimeS, Difficulty.GreenLifetimeAtLevel(level, C) / 1000f, 0.01f, "lifetime");
            Assert.AreEqual(max, Difficulty.MaxCirclesAtLevel(level, C), "max circles");
            Assert.AreEqual(red, Difficulty.RedChanceAtLevel(level, C), 0.0001f, "red chance");
            Assert.AreEqual(size, Difficulty.DiameterAtLevel(level, C), 0.6f, "diameter");
        }

        [Test]
        public void BlueLifetimeIs70PercentOfGreen()
        {
            var p = Difficulty.Evaluate(120, C);
            Assert.AreEqual(p.GreenLifetimeMs * 0.7f, p.BlueLifetimeMs, 0.001f);
        }

        [Test]
        public void EndlessShrinksThreePercentPerLevelUntilFloors()
        {
            float l10 = Difficulty.SpawnIntervalAtLevel(10, C);
            float l11 = Difficulty.SpawnIntervalAtLevel(11, C);
            Assert.AreEqual(l10 * 0.97f, l11, 0.01f);

            Assert.AreEqual(C.SpawnIntervalFloorMs, Difficulty.SpawnIntervalAtLevel(200, C), 0.001f);
            Assert.AreEqual(C.GreenLifetimeFloorMs, Difficulty.GreenLifetimeAtLevel(200, C), 0.001f);
            Assert.AreEqual(C.DiameterFloorDp, Difficulty.DiameterAtLevel(200, C), 0.001f);
            Assert.AreEqual(C.MaxCirclesCap, Difficulty.MaxCirclesAtLevel(200, C));
            Assert.AreEqual(C.RedChanceCap, Difficulty.RedChanceAtLevel(200, C), 0.0001f);
        }

        [Test]
        public void DifficultyNeverGetsEasierAndNeverJumps()
        {
            var prev = Difficulty.Evaluate(0, C);
            for (int score = 1; score <= 2000; score++)
            {
                var p = Difficulty.Evaluate(score, C);
                Assert.LessOrEqual(p.SpawnIntervalMs, prev.SpawnIntervalMs + 0.001f, "interval at " + score);
                Assert.LessOrEqual(p.GreenLifetimeMs, prev.GreenLifetimeMs + 0.001f, "lifetime at " + score);
                Assert.LessOrEqual(p.DiameterDp, prev.DiameterDp + 0.001f, "size at " + score);
                Assert.GreaterOrEqual(p.RedChance, prev.RedChance - 0.0001f, "red at " + score);

                // One point of score never moves a value by more than a few percent.
                Assert.Less(prev.SpawnIntervalMs - p.SpawnIntervalMs, prev.SpawnIntervalMs * 0.01f, "interval step at " + score);
                Assert.Less(prev.DiameterDp - p.DiameterDp, prev.DiameterDp * 0.01f, "size step at " + score);
                prev = p;
            }
        }

        [Test]
        public void SmoothingInterpolatesHalfwayThroughALevel()
        {
            var p = Difficulty.Evaluate(25, C); // halfway through level 1
            float expected = (Difficulty.SpawnIntervalAtLevel(1, C) + Difficulty.SpawnIntervalAtLevel(2, C)) / 2f;
            Assert.AreEqual(expected, p.SpawnIntervalMs, 0.01f);
        }
    }
}
