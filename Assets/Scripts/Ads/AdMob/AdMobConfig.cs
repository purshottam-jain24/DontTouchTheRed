namespace DTTR.Ads.AdMob
{
    /// <summary>
    /// AdMob IDs. While <see cref="UseTestAds"/> is true the game uses Google's public test IDs,
    /// which always fill and never earn money (safe to tap during development).
    ///
    /// Before release: create the app and two ad units in the AdMob console, paste the IDs below,
    /// set the app ID in Assets ▸ Google Mobile Ads ▸ Settings, and set UseTestAds to false.
    /// </summary>
    public static class AdMobConfig
    {
        public const bool UseTestAds = true;

        // Google's sample IDs for Android: https://developers.google.com/admob/android/test-ads
        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
        const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";

        // Your production IDs (from the AdMob console).
        const string ReleaseRewarded = "";
        const string ReleaseInterstitial = "";

        public static string RewardedId => UseTestAds || ReleaseRewarded.Length == 0 ? TestRewarded : ReleaseRewarded;
        public static string InterstitialId => UseTestAds || ReleaseInterstitial.Length == 0 ? TestInterstitial : ReleaseInterstitial;
    }
}
