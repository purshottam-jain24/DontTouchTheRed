using System;

namespace DTTR.Ads
{
    /// <summary>
    /// Everything the game needs from an ad network. The game only talks to this interface,
    /// so ads can be switched off (<see cref="NoAdsManager"/>) or replaced without touching game code.
    /// All callbacks arrive on the main thread.
    /// </summary>
    public interface IAdsManager
    {
        /// <summary>Ask for consent if needed, start the SDK and preload ads. Call once at startup.</summary>
        void Initialize();

        /// <summary>Call every frame (retries failed loads).</summary>
        void Tick(float deltaSeconds);

        bool IsRewardedReady { get; }

        /// <summary>Shows the rewarded ad. <paramref name="onFinished"/> gets true if the reward was earned.</summary>
        void ShowRewarded(Action<bool> onFinished);

        bool IsInterstitialReady { get; }

        /// <summary>Shows the interstitial; <paramref name="onClosed"/> runs when it's gone (or failed).</summary>
        void ShowInterstitial(Action onClosed);

        /// <summary>True when the privacy regulations require a "privacy options" entry point (e.g. in the EEA).</summary>
        bool PrivacyOptionsRequired { get; }

        void ShowPrivacyOptions(Action onClosed);
    }

    /// <summary>Ads switched off: nothing is ever ready, so the Revive button and interstitials never appear.</summary>
    public sealed class NoAdsManager : IAdsManager
    {
        public void Initialize() { }
        public void Tick(float deltaSeconds) { }
        public bool IsRewardedReady => false;
        public void ShowRewarded(Action<bool> onFinished) => onFinished?.Invoke(false);
        public bool IsInterstitialReady => false;
        public void ShowInterstitial(Action onClosed) => onClosed?.Invoke();
        public bool PrivacyOptionsRequired => false;
        public void ShowPrivacyOptions(Action onClosed) => onClosed?.Invoke();
    }

    /// <summary>
    /// Chooses the ads implementation. The AdMob module registers itself here at startup;
    /// without it (or with <see cref="Enabled"/> false) the game runs ad-free.
    /// </summary>
    public static class AdsRegistry
    {
        public static bool Enabled = true;
        public static Func<IAdsManager> Factory;
        /// <summary>Used instead of <see cref="Factory"/> when set (automated tests).</summary>
        public static Func<IAdsManager> Override;

        public static IAdsManager Create()
        {
            if (Override != null) return Override();
            if (!Enabled || Factory == null) return new NoAdsManager();
            return Factory();
        }
    }
}
