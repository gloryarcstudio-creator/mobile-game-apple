// Google Mobile Ads + UMP consent. Compiled only when the scripting define PIPHOP_ADMOB is set, which
// PipHop > Release > "Enable AdMob" does after the Google Mobile Ads Unity plugin has been imported.
// Written against the plugin's 9.x/10.x API; it could not be compiled in the environment that produced
// this port, so build once after enabling and fix whatever the installed plugin version reports.
#if PIPHOP_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace PipHop
{
    public sealed class AdMobAds : AdsService
    {
        private RewardedAd rewarded;
        private InterstitialAd interstitial;
        private bool loading, initialized;

        public AdMobAds(GameApp app) : base(app) { }

        public override void Prepare()
        {
            if (App.Wallet.NoAds()) return;
            ConsentInformation.Update(new ConsentRequestParameters(), updateError => App.Post(() =>
            {
                if (updateError != null)
                {
                    if (ConsentInformation.CanRequestAds()) Load();
                    return;
                }
                if (ConsentInformation.ConsentStatus == ConsentStatus.Required)
                {
                    App.Engine.Pause();
                    App.Invalidate();
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => App.Post(() =>
                {
                    if (ConsentInformation.CanRequestAds()) Load();
                }));
            }));
        }

        public override void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(formError => App.Post(Load));
        }

        private void Load()
        {
            if (App.Wallet.NoAds() || loading || !ConsentInformation.CanRequestAds()) return;
            if (!initialized)
            {
                initialized = true;
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
                MobileAds.Initialize(status => App.Post(Load));
                return;
            }
            string rewardUnit = App.Config.RewardedUnit, fullUnit = App.Config.InterstitialUnit;
            if (string.IsNullOrEmpty(rewardUnit) || string.IsNullOrEmpty(fullUnit)) return;
            loading = true;
            // Non-personalised ads, as in the Android 1.7 build.
            if (rewarded == null)
            {
                AdRequest request = new AdRequest();
                request.Extras.Add("npa", "1");
                RewardedAd.Load(rewardUnit, request, (ad, error) => App.Post(() =>
                {
                    loading = false;
                    if (error == null && ad != null) rewarded = ad;
                }));
            }
            else loading = false;
            if (interstitial == null)
            {
                AdRequest request = new AdRequest();
                request.Extras.Add("npa", "1");
                InterstitialAd.Load(fullUnit, request, (ad, error) => App.Post(() =>
                {
                    if (error == null && ad != null) interstitial = ad;
                }));
            }
        }

        public override void Reward(Action grant)
        {
            if (busy) return;
            if (App.Wallet.NoAds()) { grant(); return; }
            if (rewarded == null || !rewarded.CanShowAd())
            {
                App.Dialogs.Toast(App.L.T("Видео пока недоступно. Можно продолжить играть без него."));
                Load();
                return;
            }
            busy = true;
            bool earned = false;
            RewardedAd ad = rewarded;
            rewarded = null;
            ad.OnAdFullScreenContentOpened += MarkShown;
            ad.OnAdFullScreenContentClosed += () =>
            {
                busy = false;
                ad.Destroy();
                if (earned) grant();
                App.Invalidate();
                Load();
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                busy = false;
                ad.Destroy();
                App.Invalidate();
                Load();
            };
            ad.Show(reward => { earned = true; });
        }

        public override void Between(Action next)
        {
            if (busy) return;
            if (!InterstitialDue) { next(); return; }
            if (interstitial == null || !interstitial.CanShowAd())
            {
                next();
                Load();
                return;
            }
            busy = true;
            InterstitialAd ad = interstitial;
            interstitial = null;
            ad.OnAdFullScreenContentOpened += MarkShown;
            ad.OnAdFullScreenContentClosed += () =>
            {
                busy = false;
                ad.Destroy();
                next();
                App.Invalidate();
                Load();
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                busy = false;
                ad.Destroy();
                next();
                App.Invalidate();
                Load();
            };
            ad.Show();
        }
    }
}
#endif
