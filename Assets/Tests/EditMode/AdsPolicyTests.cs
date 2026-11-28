using DTTR.Ads;
using NUnit.Framework;

namespace DTTR.Tests
{
    public class AdsPolicyTests
    {
        readonly InterstitialPolicy _p = new InterstitialPolicy();

        [Test]
        public void NeverInTheFirstSessionOfTheDay() =>
            Assert.IsFalse(_p.ShouldShow(10, 10000, firstSessionToday: true));

        [Test]
        public void NeedsThreeGamesSinceTheLastOne()
        {
            Assert.IsFalse(_p.ShouldShow(2, 10000, false));
            Assert.IsTrue(_p.ShouldShow(3, 10000, false));
        }

        [Test]
        public void NeedsTwoMinutesSinceTheLastOne()
        {
            Assert.IsFalse(_p.ShouldShow(5, 119, false));
            Assert.IsTrue(_p.ShouldShow(5, 120, false));
        }

        [Test]
        public void NoAdsManagerIsNeverReadyAndStillCallsBack()
        {
            var ads = new NoAdsManager();
            Assert.IsFalse(ads.IsRewardedReady);
            Assert.IsFalse(ads.IsInterstitialReady);
            bool? earned = null;
            ads.ShowRewarded(e => earned = e);
            Assert.AreEqual(false, earned);
            bool closed = false;
            ads.ShowInterstitial(() => closed = true);
            Assert.IsTrue(closed);
        }
    }
}
