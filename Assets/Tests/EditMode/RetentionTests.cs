using System;
using DTTR.Game;
using NUnit.Framework;

namespace DTTR.Tests
{
    public class RetentionTests
    {
        static readonly DifficultyConfig C = DifficultyConfig.Default;

        // ── Daily challenge ────────────────────────────────────

        [Test]
        public void DayKeyRoundTrips()
        {
            var d = new DateTime(2026, 11, 27);
            Assert.AreEqual(20261127, DailyChallenge.DayKey(d));
            Assert.AreEqual(d, DailyChallenge.FromDayKey(20261127));
        }

        [Test]
        public void YesterdayHandlesMonthAndYearBoundaries()
        {
            Assert.IsTrue(DailyChallenge.IsYesterday(20261126, 20261127));
            Assert.IsTrue(DailyChallenge.IsYesterday(20261130, 20261201));
            Assert.IsTrue(DailyChallenge.IsYesterday(20261231, 20270101));
            Assert.IsTrue(DailyChallenge.IsYesterday(20280228, 20280229)); // leap year
            Assert.IsFalse(DailyChallenge.IsYesterday(20261125, 20261127));
            Assert.IsFalse(DailyChallenge.IsYesterday(0, 20261127));
        }

        [Test]
        public void TargetIsStablePerDayAndVaries()
        {
            Assert.AreEqual(DailyChallenge.TargetFor(20261127), DailyChallenge.TargetFor(20261127));
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 60; i++)
            {
                int key = DailyChallenge.DayKey(new DateTime(2026, 1, 1).AddDays(i));
                int t = DailyChallenge.TargetFor(key);
                CollectionAssert.Contains(DailyChallenge.Targets, t);
                seen.Add(t);
            }
            Assert.GreaterOrEqual(seen.Count, 4, "targets barely vary");
        }

        [Test]
        public void SameDayGivesSameRunOnTwoEngines()
        {
            uint seed = DailyChallenge.SeedFor(20261127);
            var a = new GameEngine(); a.SetBounds(360, 560); a.StartRun(seed);
            var b = new GameEngine(); b.SetBounds(360, 560); b.StartRun(seed);
            for (int i = 0; i < 60 * 20; i++)
            {
                a.Update(1f / 60f);
                b.Update(1f / 60f);
                for (int s = 0; s < GameEngine.PoolSize; s++)
                {
                    Circle ca = a.GetCircle(s), cb = b.GetCircle(s);
                    Assert.AreEqual(ca.Active, cb.Active);
                    if (!ca.Active) continue;
                    Assert.AreEqual(ca.Kind, cb.Kind);
                    Assert.AreEqual(ca.X, cb.X);
                    Assert.AreEqual(ca.Y, cb.Y);
                }
            }
        }

        [Test]
        public void StreakCountsConsecutiveDays()
        {
            var r = new DailyRecord();
            Assert.IsTrue(r.RecordRun(20261125, 70, 60));
            Assert.IsTrue(r.RecordRun(20261126, 60, 60));
            Assert.IsTrue(r.RecordRun(20261127, 99, 60));
            Assert.AreEqual(3, r.CurrentStreak(20261127));
            Assert.AreEqual(3, r.CurrentStreak(20261128), "streak still alive the next day");
            Assert.AreEqual(0, r.CurrentStreak(20261129), "missed a day");
        }

        [Test]
        public void CompletingTwiceInADayCountsOnce()
        {
            var r = new DailyRecord();
            Assert.IsTrue(r.RecordRun(20261127, 60, 60));
            Assert.IsFalse(r.RecordRun(20261127, 80, 60));
            Assert.AreEqual(1, r.CurrentStreak(20261127));
            Assert.AreEqual(80, r.BestToday(20261127));
        }

        [Test]
        public void MissingADayRestartsTheStreak()
        {
            var r = new DailyRecord();
            r.RecordRun(20261120, 60, 60);
            r.RecordRun(20261121, 60, 60);
            r.RecordRun(20261123, 60, 60);
            Assert.AreEqual(1, r.CurrentStreak(20261123));
        }

        [Test]
        public void BestTodayResetsAtMidnightAndFailingDoesNotComplete()
        {
            var r = new DailyRecord();
            Assert.IsFalse(r.RecordRun(20261127, 41, 60));
            Assert.AreEqual(41, r.BestToday(20261127));
            Assert.AreEqual(0, r.BestToday(20261128));
            Assert.IsFalse(r.CompletedToday(20261127));
            Assert.AreEqual(0, r.CurrentStreak(20261127));
        }

        // ── Achievements ───────────────────────────────────────

        [Test]
        public void ThereAreTwelveAchievementsWithText()
        {
            Assert.AreEqual(12, Enum.GetValues(typeof(AchievementId)).Length);
            for (int i = 0; i < Achievements.Count; i++)
            {
                Assert.IsNotEmpty(Achievements.Title((AchievementId)i));
                Assert.IsNotEmpty(Achievements.Description((AchievementId)i));
            }
        }

        [Test]
        public void ScoreAchievementsUnlockAtThresholds()
        {
            int m = Achievements.CheckRun(0, 9, 1, 0, C);
            Assert.AreEqual(0, m);
            m = Achievements.CheckRun(m, 10, 1, 0, C);
            Assert.IsTrue(Achievements.Has(m, AchievementId.Score10));
            Assert.IsFalse(Achievements.Has(m, AchievementId.Score50));
            m = Achievements.CheckRun(m, 260, Difficulty.LevelForScore(260, C), 0, C);
            Assert.IsTrue(Achievements.Has(m, AchievementId.Score250));
            Assert.IsTrue(Achievements.Has(m, AchievementId.ReachExpert));
            Assert.IsFalse(Achievements.Has(m, AchievementId.Score500));
            Assert.AreEqual(6, Achievements.CountUnlocked(m)); // 10, 50, 100, 150, 250, Expert
        }

        [Test]
        public void TotalsAchievements()
        {
            int m = Achievements.CheckTotals(0, 1, 0, false);
            Assert.AreEqual(AchievementId.FirstGame, (AchievementId)Achievements.FirstNew(0, m));
            m = Achievements.CheckTotals(m, 100, 7, true);
            Assert.IsTrue(Achievements.Has(m, AchievementId.HundredGames));
            Assert.IsTrue(Achievements.Has(m, AchievementId.WeekStreak));
            Assert.IsTrue(Achievements.Has(m, AchievementId.FirstRevive));
            Assert.AreEqual(-1, Achievements.FirstNew(m, m));
        }

        [Test]
        public void TenBluesInOneRun()
        {
            Assert.IsFalse(Achievements.Has(Achievements.CheckRun(0, 30, 1, 9, C), AchievementId.TenBlues));
            Assert.IsTrue(Achievements.Has(Achievements.CheckRun(0, 30, 1, 10, C), AchievementId.TenBlues));
        }

        // ── Themes ─────────────────────────────────────────────

        [Test]
        public void ThemesUnlockByBestScore()
        {
            Assert.IsTrue(ThemeUnlocks.IsUnlocked(0, 0));
            Assert.IsTrue(ThemeUnlocks.IsUnlocked(1, 0));
            Assert.IsFalse(ThemeUnlocks.IsUnlocked(2, 149));
            Assert.IsTrue(ThemeUnlocks.IsUnlocked(2, 150));
            Assert.IsFalse(ThemeUnlocks.IsUnlocked(3, 299));
            Assert.IsTrue(ThemeUnlocks.IsUnlocked(3, 300));
            Assert.AreEqual(2, ThemeUnlocks.NewlyUnlocked(140, 151));
            Assert.AreEqual(-1, ThemeUnlocks.NewlyUnlocked(160, 170));
        }
    }
}
