using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace DTTR.Ads.AdMob
{
    /// <summary>
    /// Google AdMob behind <see cref="IAdsManager"/>. Order of work:
    /// 1. update consent (UMP) and show the consent form if the law requires it,
    /// 2. start the Mobile Ads SDK only once ads may be requested,
    /// 3. preload one rewarded and one interstitial ad, reloading after each show
    ///    and retrying failed loads with a growing delay.
    /// If anything fails the ads simply stay "not ready" and the game carries on without them.
    /// </summary>
    public sealed class AdMobAdsManager : IAdsManager
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => AdsRegistry.Factory = () => new AdMobAdsManager();

        const float FirstRetrySeconds = 15f;
        const float MaxRetrySeconds = 300f;

        bool _sdkStarted;
        RewardedAd _rewarded;
        InterstitialAd _interstitial;
        bool _rewardedLoading, _interstitialLoading;
        float _rewardedRetryIn = -1f, _interstitialRetryIn = -1f;
        float _rewardedBackoff = FirstRetrySeconds, _interstitialBackoff = FirstRetrySeconds;

        // ── Startup: consent, then SDK ─────────────────────────

        public void Initialize()
        {
            // Ad callbacks then arrive on Unity's main thread, so they can touch game state directly.
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            Debug.Log("[Ads] Starting. Consent " + ConsentInformation.ConsentStatus + ", test ads " + AdMobConfig.UseTestAds);

            // A previous session may already have consent: start straight away, don't wait for the update.
            if (ConsentInformation.CanRequestAds()) StartSdk();

            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            ConsentInformation.Update(request, updateError =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning("[Ads] Consent info update failed: " + updateError.Message);
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    return;
                }

                Debug.Log("[Ads] Consent updated: " + ConsentInformation.ConsentStatus);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("[Ads] Consent form: " + formError.Message);
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    else Debug.Log("[Ads] Ads not allowed for this user; running without ads.");
                });
            });
        }

        void StartSdk()
        {
            if (_sdkStarted) return;
            _sdkStarted = true;
            Debug.Log("[Ads] Initialising the SDK…");
            MobileAds.Initialize(status =>
            {
                Debug.Log("[Ads] SDK initialised.");
                LoadRewarded();
                LoadInterstitial();
            });
        }

        float _consentPoll = 1f;
        ConsentStatus _lastStatus = ConsentStatus.Unknown;

        public void Tick(float dt)
        {
            if (!_sdkStarted)
            {
                // Safety net: if the consent callback never arrives (seen on some devices), check the
                // stored consent result directly once a second and start as soon as ads are allowed.
                if ((_consentPoll -= dt) > 0f) return;
                _consentPoll = 1f;
                var status = ConsentInformation.ConsentStatus;
                if (status != _lastStatus)
                {
                    _lastStatus = status;
                    Debug.Log("[Ads] Consent status now " + status);
                }
                if (status != ConsentStatus.Unknown && ConsentInformation.CanRequestAds()) StartSdk();
                return;
            }
            if (_rewardedRetryIn >= 0f && (_rewardedRetryIn -= dt) < 0f) LoadRewarded();
            if (_interstitialRetryIn >= 0f && (_interstitialRetryIn -= dt) < 0f) LoadInterstitial();
        }

        // ── Rewarded ───────────────────────────────────────────

        public bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();

        void LoadRewarded()
        {
            if (_rewardedLoading) return;
            _rewardedLoading = true;
            _rewardedRetryIn = -1f;
            _rewarded?.Destroy();
            _rewarded = null;

            RewardedAd.Load(AdMobConfig.RewardedId, new AdRequest(), (ad, error) =>
            {
                _rewardedLoading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[Ads] Rewarded failed to load: " + error);
                    _rewardedRetryIn = _rewardedBackoff;
                    _rewardedBackoff = Mathf.Min(_rewardedBackoff * 2f, MaxRetrySeconds);
                    return;
                }
                _rewardedBackoff = FirstRetrySeconds;
                _rewarded = ad;
                Debug.Log("[Ads] Rewarded loaded.");
            });
        }

        public void ShowRewarded(Action<bool> onFinished)
        {
            if (!IsRewardedReady)
            {
                onFinished?.Invoke(false);
                return;
            }

            var ad = _rewarded;
            _rewarded = null; // each ad can only be shown once
            bool earned = false, finished = false;

            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                LoadRewarded();
                onFinished?.Invoke(earned);
            }

            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning("[Ads] Rewarded failed to show: " + error);
                Finish();
            };
            ad.Show(reward => earned = true);
        }

        // ── Interstitial ───────────────────────────────────────

        public bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        void LoadInterstitial()
        {
            if (_interstitialLoading) return;
            _interstitialLoading = true;
            _interstitialRetryIn = -1f;
            _interstitial?.Destroy();
            _interstitial = null;

            InterstitialAd.Load(AdMobConfig.InterstitialId, new AdRequest(), (ad, error) =>
            {
                _interstitialLoading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[Ads] Interstitial failed to load: " + error);
                    _interstitialRetryIn = _interstitialBackoff;
                    _interstitialBackoff = Mathf.Min(_interstitialBackoff * 2f, MaxRetrySeconds);
                    return;
                }
                _interstitialBackoff = FirstRetrySeconds;
                _interstitial = ad;
                Debug.Log("[Ads] Interstitial loaded.");
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInterstitialReady)
            {
                onClosed?.Invoke();
                return;
            }

            var ad = _interstitial;
            _interstitial = null;
            bool finished = false;

            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                LoadInterstitial();
                onClosed?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning("[Ads] Interstitial failed to show: " + error);
                Finish();
            };
            ad.Show();
        }

        // ── Privacy options ────────────────────────────────────

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions(Action onClosed)
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("[Ads] Privacy options form: " + error.Message);
                // Consent may have been granted just now.
                if (ConsentInformation.CanRequestAds()) StartSdk();
                onClosed?.Invoke();
            });
        }
    }
}
