using DTTR.Game;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace DTTR.Tests
{
    /// <summary>The game loop must not allocate managed memory per frame (spec section 8).</summary>
    public class AllocationTests
    {
        sealed class NullListener : IGameListener
        {
            public void OnCircleSpawned(Circle c) { }
            public void OnCircleTapped(Circle c, int p) { }
            public void OnCircleExpired(Circle c) { }
            public void OnCircleCleared(Circle c) { }
            public void OnScoreChanged(int s) { }
            public void OnLevelChanged(int l) { }
            public void OnGameOver(Circle c) { }
            public void OnShieldUsed(Circle c) { }
        }

        static GameEngine NewEngine()
        {
            var e = new GameEngine();
            e.SetListener(new NullListener());
            e.SetBounds(360f, 600f);
            e.StartRun(123);
            return e;
        }

        static void PlayFrames(GameEngine e, int frames)
        {
            for (int f = 0; f < frames; f++)
            {
                e.Update(1f / 60f);
                for (int i = 0; i < GameEngine.PoolSize; i++)
                {
                    var c = e.GetCircle(i);
                    if (c.Active && c.IsSafe && c.AgeMs > 100f) { e.Tap(c.X, c.Y); break; }
                }
            }
        }

        [Test]
        public void EngineUpdateAndTapsDoNotAllocate()
        {
            var e = NewEngine();
            PlayFrames(e, 120); // warm up (first calls may JIT)
            Assert.That(() => PlayFrames(e, 60 * 30), Is.Not.AllocatingGCMemory());
            Assert.Greater(e.Score, 0);
        }

        [Test]
        public void AchievementChecksDoNotAllocate()
        {
            var cfg = DifficultyConfig.Default;
            Achievements.CheckRun(0, 1, 1, 0, cfg);
            Assert.That(() =>
            {
                int m = 0;
                for (int s = 0; s < 600; s++) m = Achievements.CheckRun(m, s, Difficulty.LevelForScore(s, cfg), s / 20, cfg);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
