using System.IO;
using DTTR.Data;
using NUnit.Framework;

namespace DTTR.Tests
{
    public class SaveStoreTests
    {
        string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "dttr-save-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void FreshInstallHasDefaults()
        {
            var d = new SaveStore(_dir).Load();
            Assert.AreEqual(0, d.bestScore);
            Assert.AreEqual(0, d.gamesPlayed);
            Assert.IsFalse(d.tutorialSeen);
            Assert.IsTrue(d.soundOn);
            Assert.IsFalse(d.musicOn);
            Assert.IsTrue(d.vibrationOn);
        }

        [Test]
        public void ValuesSurviveARestart()
        {
            var a = new SaveStore(_dir);
            a.Load();
            a.Data.bestScore = 142;
            a.Data.gamesPlayed = 7;
            a.Data.tutorialSeen = true;
            a.Data.vibrationOn = false;
            a.Save();

            var d = new SaveStore(_dir).Load();
            Assert.AreEqual(142, d.bestScore);
            Assert.AreEqual(7, d.gamesPlayed);
            Assert.IsTrue(d.tutorialSeen);
            Assert.IsFalse(d.vibrationOn);
        }

        [Test]
        public void CorruptFileFallsBackToBackup()
        {
            var a = new SaveStore(_dir);
            a.Load();
            a.Data.bestScore = 50;
            a.Save();
            a.Data.bestScore = 60;
            a.Save(); // previous file (50) is now the backup

            File.WriteAllText(Path.Combine(_dir, "save.json"), "{ not json");
            var d = new SaveStore(_dir).Load();
            Assert.AreEqual(50, d.bestScore);
        }

        [Test]
        public void MissingFieldsGetDefaults()
        {
            File.WriteAllText(Path.Combine(_dir, "save.json"), "{\"bestScore\": 9}");
            var d = new SaveStore(_dir).Load();
            Assert.AreEqual(9, d.bestScore);
            Assert.IsTrue(d.soundOn);
        }
    }
}
