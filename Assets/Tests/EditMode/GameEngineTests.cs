using System.Collections.Generic;
using DTTR.Game;
using NUnit.Framework;

namespace DTTR.Tests
{
    public class GameEngineTests
    {
        const float W = 360f, H = 560f;
        const float Frame = 1f / 60f;

        sealed class Recorder : IGameListener
        {
            public readonly List<string> Events = new List<string>();
            public int Spawned, Tapped, Expired, Cleared, GameOvers, LevelUps, Shields;
            public void OnCircleSpawned(Circle c) { Spawned++; Events.Add($"S{c.Kind}:{c.X:F1},{c.Y:F1}"); }
            public void OnCircleTapped(Circle c, int p) { Tapped++; }
            public void OnCircleExpired(Circle c) { Expired++; }
            public void OnCircleCleared(Circle c) { Cleared++; }
            public void OnScoreChanged(int s) { }
            public void OnLevelChanged(int l) { LevelUps++; }
            public void OnGameOver(Circle c) { GameOvers++; }
            public void OnShieldUsed(Circle c) { Shields++; }
        }

        static GameEngine NewEngine(out Recorder rec, uint seed = 42, DifficultyConfig cfg = null, bool shield = false)
        {
            var e = new GameEngine(cfg);
            rec = new Recorder();
            e.SetListener(rec);
            e.SetBounds(W, H);
            e.StartRun(seed, shield);
            return e;
        }

        static Circle WaitForRed(GameEngine e)
        {
            for (float t = 0; t < 60f; t += Frame)
            {
                e.Update(Frame);
                var r = FindActive(e, false);
                if (r != null) return r;
            }
            return null;
        }

        static IEnumerable<Circle> Active(GameEngine e)
        {
            for (int i = 0; i < GameEngine.PoolSize; i++)
                if (e.GetCircle(i).Active) yield return e.GetCircle(i);
        }

        static Circle FindActive(GameEngine e, bool safe)
        {
            foreach (var c in Active(e)) if (c.IsSafe == safe) return c;
            return null;
        }

        static void Run(GameEngine e, float seconds)
        {
            for (float t = 0; t < seconds; t += Frame) e.Update(Frame);
        }

        /// <summary>Plays like a perfect player: taps every safe circle, never a red.</summary>
        static void PlayPerfectly(GameEngine e, float seconds)
        {
            for (float t = 0; t < seconds; t += Frame)
            {
                e.Update(Frame);
                var safe = FindActive(e, true);
                if (safe != null && safe.AgeMs > 150f) e.Tap(safe.X, safe.Y);
            }
        }

        static void AssertSpawnRules(GameEngine e)
        {
            var cfg = e.Config;
            var list = new List<Circle>(Active(e));
            bool anyRed = false, anySafe = false;
            foreach (var c in list)
            {
                Assert.GreaterOrEqual(c.X - c.Radius, 0f, "off left edge");
                Assert.GreaterOrEqual(c.Y - c.Radius, 0f, "off bottom edge");
                Assert.LessOrEqual(c.X + c.Radius, W, "off right edge");
                Assert.LessOrEqual(c.Y + c.Radius, H, "off top edge");
                if (c.IsSafe) anySafe = true; else anyRed = true;
            }
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    var a = list[i]; var b = list[j];
                    float d = (float)System.Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
                    Assert.GreaterOrEqual(d - a.Radius - b.Radius, cfg.MinGapDp - 0.01f, "circles too close");
                }
            if (anyRed) Assert.IsTrue(anySafe, "red visible without a safe circle");
        }

        [Test]
        public void FirstCircleAppearsQuicklyAndIsNeverRed()
        {
            var e = NewEngine(out var rec);
            Run(e, 0.5f);
            Assert.AreEqual(1, rec.Spawned);
            Assert.IsTrue(FindActive(e, true) != null);
        }

        [Test]
        public void SpawnRulesHoldThroughALongRun()
        {
            for (uint seed = 1; seed <= 20; seed++)
            {
                var e = NewEngine(out _, seed);
                for (float t = 0; t < 120f; t += Frame)
                {
                    e.Update(Frame);
                    var safe = FindActive(e, true);
                    if (safe != null && safe.AgeMs > 120f) e.Tap(safe.X, safe.Y);
                    AssertSpawnRules(e);
                    Assert.LessOrEqual(e.ActiveCount, e.Config.MaxCirclesCap + 1);
                }
                Assert.AreEqual(GameState.Playing, e.State);
            }
        }

        [Test]
        public void TappingGreenAddsOneAndBlueAddsThree()
        {
            var e = NewEngine(out _);
            int greens = 0, blues = 0;
            for (float t = 0; t < 60f && (greens == 0 || blues == 0); t += Frame)
            {
                e.Update(Frame);
                var c = FindActive(e, true);
                if (c == null) continue;
                int before = e.Score;
                var kind = c.Kind;
                Assert.AreEqual(TapResult.Safe, e.Tap(c.X, c.Y));
                Assert.AreEqual(kind == CircleKind.Blue ? 3 : 1, e.Score - before);
                if (kind == CircleKind.Blue) blues++; else greens++;
            }
            Assert.Greater(greens, 0);
            Assert.Greater(blues, 0);
        }

        [Test]
        public void TappingRedEndsTheGame()
        {
            var e = NewEngine(out var rec);
            Circle red = null;
            for (float t = 0; t < 60f && red == null; t += Frame)
            {
                e.Update(Frame);
                red = FindActive(e, false);
            }
            Assert.IsNotNull(red, "no red spawned");
            Assert.AreEqual(TapResult.Red, e.Tap(red.X, red.Y));
            Assert.AreEqual(GameState.GameOver, e.State);
            Assert.AreEqual(1, rec.GameOvers);

            // Nothing moves after game over.
            float age = red.AgeMs;
            e.Update(1f);
            Assert.AreEqual(age, red.AgeMs);
            Assert.AreEqual(TapResult.Ignored, e.Tap(red.X, red.Y));
        }

        [Test]
        public void SafeCirclesHaveFourDpForgivenessButRedHasNone()
        {
            var e = NewEngine(out _);
            Circle safe = null, red = null;
            for (float t = 0; t < 60f && (safe == null || red == null); t += Frame)
            {
                e.Update(Frame);
                safe = FindActive(e, true);
                red = FindActive(e, false);
            }
            Assert.IsNotNull(red);

            // Just outside the red: a miss.
            Assert.AreEqual(TapResult.Miss, e.Tap(red.X + red.Radius + 0.5f, red.Y));
            Assert.AreEqual(GameState.Playing, e.State);

            // 3.5 dp outside a safe circle: still a hit.
            safe = FindActive(e, true);
            Assert.AreEqual(TapResult.Safe, e.Tap(safe.X, safe.Y + safe.Radius + 3.5f));
        }

        [Test]
        public void TapJustOutsideSafeMarginMisses()
        {
            var e = NewEngine(out _);
            Run(e, 0.5f);
            var c = FindActive(e, true);
            Assert.AreEqual(TapResult.Miss, e.Tap(c.X - c.Radius - 4.5f, c.Y));
            Assert.IsTrue(c.Active);
        }

        [Test]
        public void MissingCirclesHasNoPenalty()
        {
            var e = NewEngine(out var rec);
            Run(e, 30f);
            Assert.Greater(rec.Expired, 5);
            Assert.AreEqual(0, e.Score);
            Assert.AreEqual(GameState.Playing, e.State);
        }

        [Test]
        public void LevelUpsHappenExactlyAtMultiplesOf50()
        {
            var e = NewEngine(out var rec);
            int lastScore = 0;
            for (float t = 0; t < 400f && e.Score < 260; t += Frame)
            {
                e.Update(Frame);
                var c = FindActive(e, true);
                if (c == null) continue;
                e.Tap(c.X, c.Y);
                Assert.AreEqual(e.Score / 50 + 1, e.Level);
                lastScore = e.Score;
            }
            Assert.GreaterOrEqual(lastScore, 250);
            Assert.AreEqual(lastScore / 50, rec.LevelUps);
        }

        [Test]
        public void NoRedSpawnsNearTheLastTapForAShortTime()
        {
            var cfg = new DifficultyConfig { RedChanceByLevel = new[] { 1f }, RedChanceCap = 1f, BlueChance = 0f };
            var e = NewEngine(out var rec, 7, cfg);
            int checks = 0;
            for (float t = 0; t < 60f; t += Frame)
            {
                // Tap the centre of the play area every frame, so the exclusion zone is always live.
                e.Tap(W / 2f, H / 2f);
                int before = rec.Spawned;
                e.Update(Frame);
                if (rec.Spawned == before) continue;
                foreach (var c in Active(e))
                {
                    if (c.IsSafe || c.AgeMs > Frame * 1000f + 1f) continue;
                    float dx = c.X - W / 2f, dy = c.Y - H / 2f;
                    float edgeDist = (float)System.Math.Sqrt(dx * dx + dy * dy) - c.Radius;
                    Assert.GreaterOrEqual(edgeDist, cfg.RedTapExclusionDp - 0.01f);
                    checks++;
                }
                if (e.State != GameState.Playing) break;
            }
            Assert.Greater(checks, 0, "no red was ever spawned");
        }

        [Test]
        public void PauseFreezesEverything()
        {
            var e = NewEngine(out _);
            Run(e, 0.5f);
            var c = FindActive(e, true);
            float age = c.AgeMs;
            e.Pause();
            Run(e, 5f);
            Assert.AreEqual(age, c.AgeMs);
            Assert.AreEqual(TapResult.Ignored, e.Tap(c.X, c.Y));
            e.Resume();
            e.Update(Frame);
            Assert.Greater(c.AgeMs, age);
        }

        [Test]
        public void SpeedIsTheSameAt60And120Hz()
        {
            var a = NewEngine(out var ra, 99);
            var b = NewEngine(out var rb, 99);
            for (int i = 0; i < 60 * 20; i++) a.Update(1f / 60f);
            for (int i = 0; i < 120 * 20; i++) b.Update(1f / 120f);
            Assert.AreEqual(a.ElapsedMs, b.ElapsedMs, 5f);
            Assert.AreEqual(ra.Spawned, rb.Spawned, 1);
            Assert.AreEqual(ra.Expired, rb.Expired, 1);
        }

        [Test]
        public void HugeFrameDeltaIsClamped()
        {
            var e = NewEngine(out _);
            Run(e, 0.5f);
            var c = FindActive(e, true);
            e.Update(10f); // e.g. the app hitched
            Assert.IsTrue(c.Active, "circle expired during a single long frame");
        }

        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = NewEngine(out var ra, XorShiftRandom.SeedForDate(2026, 11, 27));
            var b = NewEngine(out var rb, XorShiftRandom.SeedForDate(2026, 11, 27));
            Run(a, 30f);
            Run(b, 30f);
            CollectionAssert.AreEqual(ra.Events, rb.Events);

            var c = NewEngine(out var rc, XorShiftRandom.SeedForDate(2026, 11, 28));
            Run(c, 30f);
            CollectionAssert.AreNotEqual(ra.Events, rc.Events);
        }

        [Test]
        public void ReviveClearsRedsAndGivesGrace()
        {
            var e = NewEngine(out var rec);
            var red = WaitForRed(e);
            e.Tap(red.X, red.Y);
            Assert.IsTrue(e.CanRevive);
            Assert.IsTrue(e.Revive());
            Assert.IsNull(FindActive(e, false));
            Assert.AreEqual(GameState.Playing, e.State);

            int spawned = rec.Spawned;
            Run(e, 1.4f);
            Assert.AreEqual(spawned, rec.Spawned, "spawned during grace");
        }

        [Test]
        public void RevivesAreLimitedPerRun()
        {
            var e = NewEngine(out _);
            int max = e.Config.MaxRevivesPerRun;
            for (int i = 0; i < max; i++)
            {
                var red = WaitForRed(e);
                Assert.IsNotNull(red);
                e.Tap(red.X, red.Y);
                Assert.AreEqual(max - i, e.RevivesLeft);
                Assert.IsTrue(e.Revive(), "revive " + (i + 1));
            }
            var last = WaitForRed(e);
            e.Tap(last.X, last.Y);
            Assert.AreEqual(GameState.GameOver, e.State);
            Assert.AreEqual(0, e.RevivesLeft);
            Assert.IsFalse(e.CanRevive);
            Assert.IsFalse(e.Revive());

            e.StartRun(1);
            Assert.AreEqual(max, e.RevivesLeft, "revives reset for a new run");
        }

        [Test]
        public void ShieldAbsorbsTheFirstRedOnly()
        {
            var e = NewEngine(out var rec, shield: true);
            Assert.IsTrue(e.ShieldActive);
            var red = WaitForRed(e);
            Assert.AreEqual(TapResult.Shielded, e.Tap(red.X, red.Y));
            Assert.AreEqual(GameState.Playing, e.State);
            Assert.IsFalse(red.Active, "shielded red is removed");
            Assert.IsFalse(e.ShieldActive);
            Assert.AreEqual(1, rec.Shields);

            var second = WaitForRed(e);
            Assert.AreEqual(TapResult.Red, e.Tap(second.X, second.Y));
            Assert.AreEqual(GameState.GameOver, e.State);
        }

        [Test]
        public void NoShieldUnlessRequested()
        {
            var e = NewEngine(out _);
            Assert.IsFalse(e.ShieldActive);
            e.StartRun(3, shield: true);
            e.StartRun(3);
            Assert.IsFalse(e.ShieldActive, "shield doesn't carry over to the next run");
        }

        [Test]
        public void RestartResetsTheRun()
        {
            var e = NewEngine(out _);
            PlayPerfectly(e, 20f);
            Assert.Greater(e.Score, 0);
            e.StartRun(5);
            Assert.AreEqual(0, e.Score);
            Assert.AreEqual(1, e.Level);
            Assert.AreEqual(0, e.ActiveCount);
            Assert.AreEqual(GameState.Playing, e.State);
        }
    }
}
