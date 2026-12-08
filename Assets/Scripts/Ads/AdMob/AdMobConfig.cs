namespace DTTR.Ads.AdMob
{
    /// <summary>
    /// AdMob IDs. Test builds (the DTTR_TEST_BUILD define, set by BuildScript.BuildTestApk) and any
    /// build without production IDs use Google's public test IDs, which always fill and never earn
    /// money (safe to tap during development).
    ///
    /// Before release: create the app and two ad units in the AdMob console, paste the unit IDs
    /// below and the app ID in <see cref="ReleaseAppId"/>. Never tap your own live ads.
    /// </summary>
    public static class AdMobConfig
    {
#if DTTR_TEST_BUILD
        public const bool UseTestAds = true;
#else
        public static bool UseTestAds => ReleaseRewarded.Length == 0 || ReleaseInterstitial.Length == 0;
#endif

        // Google's sample IDs for Android: https://developers.google.com/admob/android/test-ads
        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
        const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";

        // Your production IDs (from the AdMob console).
        public const string ReleaseAppId = "ca-app-pub-9454253022801833~8644166250";
        const string ReleaseRewarded = "ca-app-pub-9454253022801833/1762742337";
        const string ReleaseInterstitial = "ca-app-pub-9454253022801833/7825908600";

        /// <summary>The app ID the build should carry (written into the plugin settings at build time).</summary>
        public static string AppId => ReleaseAppId.Length == 0 ? TestAppId : ReleaseAppId;

        public static string RewardedId => UseTestAds ? TestRewarded : ReleaseRewarded;
        public static string InterstitialId => UseTestAds ? TestInterstitial : ReleaseInterstitial;
    }
}
