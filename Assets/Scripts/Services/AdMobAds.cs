// Google Mobile Ads with the UMP consent window: rewarded and interstitial only, no banners.
// Compiled with PIPHOP_ADMOB (Assets/csc.rsp); needs the package com.google.ads.mobile (Packages/manifest.json).
// App ids are written into the plugin settings by Assets/Editor/PipHopAdMobSetup.cs; unit ids come from
// Assets/Resources/Config/piphop-config.json. With "testAds": true Google's sample units are used.
#if PIPHOP_ADMOB
using System;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace PipHop
{
    public sealed class AdMobAds : AdsService
    {
        private RewardedAd rewarded;
        private InterstitialAd interstitial;
        private bool prepared, started, initialized, rewardedLoading, interstitialLoading;
        private int consentRetry, rewardedRetry, interstitialRetry;
        private string lastError = "";

        public AdMobAds(GameApp app) : base(app) { }

        public override string Status
        {
            get
            {
                string consent = "?", canRequest = "?";
                try
                {
                    consent = ConsentInformation.ConsentStatus.ToString();
                    canRequest = ConsentInformation.CanRequestAds().ToString();
                }
                catch (Exception e) { consent = "error " + e.Message; }
                return "admob consent=" + consent + " canRequest=" + canRequest
                    + " init=" + (initialized ? "ok" : started ? "pending" : prepared ? "no" : "off")
                    + " rewarded=" + (rewarded != null ? "ready" : rewardedLoading ? "loading" : "none")
                    + " interstitial=" + (interstitial != null ? "ready" : interstitialLoading ? "loading" : "none")
                    + (App.Config.TestAds ? " test" : "") + (lastError.Length > 0 ? " | " + lastError : "");
            }
        }

        private void Fail(string where, string message)
        {
            lastError = where + ": " + message;
            Debug.LogWarning("PipHop AdMob " + lastError);
        }

        /// <summary>Runs an action on the main thread after a pause (retries).</summary>
        private void Later(double seconds, Action action)
        {
            Task.Delay(TimeSpan.FromSeconds(seconds)).ContinueWith(_ => App.Post(action));
        }

        public override void Prepare()
        {
            if (App.Wallet.NoAds() || prepared) return;
            prepared = true;
            // SDK answers arrive off the main thread and wait in a queue that the plugin's executor object drains.
            // That object is otherwise created only by MobileAds.Initialize, which runs after consent, so without
            // this line the very first consent answer never arrives and neither the form nor ads ever start.
            GoogleMobileAds.Common.MobileAdsEventExecutor.Initialize();
#pragma warning disable CS0618
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
#pragma warning restore CS0618
            UpdateConsent();
            // Consent from an earlier launch is already stored: start loading without waiting for the server.
            if (ConsentInformation.CanRequestAds()) StartSdk();
        }

        private void UpdateConsent()
        {
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null) Fail("UMP update", updateError.ErrorCode + " " + updateError.Message);
                else if (lastError.StartsWith("UMP update", StringComparison.Ordinal)) lastError = "";
                // The form is shown only to players who need it (EEA, UK; on iOS also the ATT explainer).
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null && updateError == null) Fail("UMP form", formError.ErrorCode + " " + formError.Message);
                    StartSdk();
                    App.Invalidate();
                    // No answer from the consent server (no network at launch): ads stay off, so try again
                    // after 4, 8, 16 and 32 seconds.
                    if ((updateError != null || formError != null) && !started && consentRetry < 4)
                    {
                        consentRetry++;
                        Later(Math.Pow(2, consentRetry + 1), UpdateConsent);
                    }
                });
            });
        }

        private void StartSdk()
        {
            if (started || App.Wallet.NoAds()) return;
            if (!ConsentInformation.CanRequestAds())
            {
                if (!lastError.StartsWith("UMP", StringComparison.Ordinal)) Fail("consent", "ads not allowed yet (" + ConsentInformation.ConsentStatus + ")");
                return;
            }
            started = true;
            try
            {
                MobileAds.Initialize(status =>
                {
                    initialized = true;
                    LoadRewarded();
                    LoadInterstitial();
                });
            }
            catch (Exception e)
            {
                started = false;
                Fail("init", e.Message);
            }
        }

        public override void ShowPrivacyOptions()
        {
            // Owners of No Ads skip Prepare, but the privacy form must still open for them.
            GoogleMobileAds.Common.MobileAdsEventExecutor.Initialize();
            ConsentForm.ShowPrivacyOptionsForm(formError =>
            {
                if (formError != null) Fail("UMP privacy options", formError.Message);
                StartSdk(); // the player may have agreed only now
                App.Invalidate();
            });
        }

        private void Retry(ref int attempt, Action load)
        {
            // 4, 8, 16, 32, 64 seconds, then every 64 seconds.
            attempt = Math.Min(attempt + 1, 5);
            Later(Math.Pow(2, attempt + 1), load);
        }

        // ---------- rewarded ----------

        private void LoadRewarded()
        {
            string unit = App.Config.RewardedUnit;
            if (!initialized || rewardedLoading || rewarded != null || string.IsNullOrEmpty(unit) || App.Wallet.NoAds()) return;
            rewardedLoading = true;
            RewardedAd.Load(unit, new AdRequest(), (ad, error) =>
            {
                rewardedLoading = false;
                if (error != null || ad == null)
                {
                    Fail("rewarded load", error != null ? error.GetCode() + " " + error.GetMessage() : "no ad");
                    Retry(ref rewardedRetry, LoadRewarded);
                    return;
                }
                rewardedRetry = 0;
                if (lastError.StartsWith("rewarded load", StringComparison.Ordinal)) lastError = "";
                rewarded = ad;
                App.Invalidate();
            });
        }

        public override void Reward(Action grant)
        {
            if (busy) return;
            if (App.Wallet.NoAds()) { grant(); return; }
            if (rewarded == null || !rewarded.CanShowAd())
            {
                App.Dialogs.Toast(App.L.T("Видео пока недоступно. Можно продолжить играть без него."));
                if (rewarded != null) { rewarded.Destroy(); rewarded = null; }
                if (!started) StartSdk(); else LoadRewarded();
                return;
            }
            busy = true;
            bool earned = false, finished = false;
            RewardedAd ad = rewarded;
            rewarded = null;
            Action<bool> finish = closed =>
            {
                if (finished) return;
                finished = true;
                busy = false;
                ad.Destroy();
                if (earned) grant();
                App.Invalidate();
                LoadRewarded();
            };
            ad.OnAdFullScreenContentOpened += MarkShown;
            // The reward sometimes arrives a moment after the close event, so wait briefly for it.
            ad.OnAdFullScreenContentClosed += () => { if (earned) finish(true); else Later(.3, () => finish(true)); };
            ad.OnAdFullScreenContentFailed += error =>
            {
                Fail("rewarded show", error != null ? error.GetMessage() : "unknown");
                finish(false);
            };
            ad.Show(reward => { earned = true; });
        }

        // ---------- interstitial ----------

        private void LoadInterstitial()
        {
            string unit = App.Config.InterstitialUnit;
            if (!initialized || interstitialLoading || interstitial != null || string.IsNullOrEmpty(unit) || App.Wallet.NoAds()) return;
            interstitialLoading = true;
            InterstitialAd.Load(unit, new AdRequest(), (ad, error) =>
            {
                interstitialLoading = false;
                if (error != null || ad == null)
                {
                    Fail("interstitial load", error != null ? error.GetCode() + " " + error.GetMessage() : "no ad");
                    Retry(ref interstitialRetry, LoadInterstitial);
                    return;
                }
                interstitialRetry = 0;
                if (lastError.StartsWith("interstitial load", StringComparison.Ordinal)) lastError = "";
                interstitial = ad;
            });
        }

        public override void Between(Action next)
        {
            if (busy) return;
            if (!InterstitialDue) { next(); return; }
            if (interstitial == null || !interstitial.CanShowAd())
            {
                next();
                if (interstitial != null) { interstitial.Destroy(); interstitial = null; }
                LoadInterstitial();
                return;
            }
            busy = true;
            bool finished = false;
            InterstitialAd ad = interstitial;
            interstitial = null;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                busy = false;
                ad.Destroy();
                next();
                App.Invalidate();
                LoadInterstitial();
            };
            ad.OnAdFullScreenContentOpened += MarkShown;
            ad.OnAdFullScreenContentClosed += finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                Fail("interstitial show", error != null ? error.GetMessage() : "unknown");
                finish();
            };
            ad.Show();
        }
    }
}
#endif
