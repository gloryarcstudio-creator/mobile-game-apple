using System;
using System.Collections.Generic;
using PipHop.Core;
using UnityEngine;

namespace PipHop
{
    /// <summary>
    /// Release settings from Assets/Resources/Config/piphop-config.json. They are plain values that end up in
    /// the app anyway (ad unit ids, a URL), so the file is committed; signing keys never go here.
    /// </summary>
    public sealed class AppConfig
    {
        /// <summary>QA builds simulate purchases and ads with dialogs and never contact a store or ad network.</summary>
        public bool QaMode = true;
        /// <summary>Use Google's public test ad units instead of the live ones (for store-connected test builds).</summary>
        public bool TestAds = true;
        public string PrivacyUrl = "";
        public string RewardedAndroid = "", InterstitialAndroid = "", RewardedIos = "", InterstitialIos = "";
        /// <summary>AdMob app ids (ca-app-pub-…~…); the editor writes them into the Google Mobile Ads settings.</summary>
        public string AppIdAndroid = "", AppIdIos = "";
        /// <summary>
        /// "unity" serves ads on Android straight through the Unity Ads SDK, without AdMob (the studio's AdMob
        /// account is suspended until early January 2027); "admob" is the usual path. The Game ID and the placement
        /// names come from the Unity dashboard (Monetization > Placements); they are not secrets.
        /// </summary>
        public string AdsProvider = "admob", UnityGameIdAndroid = "", UnityRewardedAndroid = "", UnityInterstitialAndroid = "";

        /// <summary>Set by the screenshot tool: forces QA mode whatever the config file says.</summary>
        public static bool ForceQa;
        /// <summary>Set by the screenshot tool for store pictures: no QA marks, sample prices instead of "test".</summary>
        public static bool Showcase;

        // Google's documented sample units; they always serve test ads.
        private const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917", TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        private const string TestRewardedIos = "ca-app-pub-3940256099942544/1712485313", TestInterstitialIos = "ca-app-pub-3940256099942544/4411468910";

        public static AppConfig Load()
        {
            AppConfig config = new AppConfig();
            TextAsset asset = Resources.Load<TextAsset>("Config/piphop-config");
            if (asset == null) { config.QaMode = true; return config; }
            try
            {
                Dictionary<string, object> j = MiniJson.ParseObject(asset.text);
                config.QaMode = MiniJson.Flag(j, "qaMode", true);
                config.TestAds = MiniJson.Flag(j, "testAds", true);
                config.PrivacyUrl = MiniJson.Str(j, "privacyUrl", "");
                Dictionary<string, object> admob = MiniJson.Obj(j, "admob");
                config.AppIdAndroid = MiniJson.Str(admob, "androidAppId", "");
                config.AppIdIos = MiniJson.Str(admob, "iosAppId", "");
                config.RewardedAndroid = MiniJson.Str(admob, "androidRewarded", "");
                config.InterstitialAndroid = MiniJson.Str(admob, "androidInterstitial", "");
                config.RewardedIos = MiniJson.Str(admob, "iosRewarded", "");
                config.InterstitialIos = MiniJson.Str(admob, "iosInterstitial", "");
                Dictionary<string, object> unity = MiniJson.Obj(j, "unityAds");
                config.AdsProvider = MiniJson.Str(j, "adsProvider", "admob");
                config.UnityGameIdAndroid = MiniJson.Str(unity, "androidGameId", "");
                config.UnityRewardedAndroid = MiniJson.Str(unity, "androidRewarded", "");
                config.UnityInterstitialAndroid = MiniJson.Str(unity, "androidInterstitial", "");
            }
            catch (Exception e)
            {
                Debug.LogError("PipHop: piphop-config.json is invalid, staying in QA mode. " + e.Message);
                config.QaMode = true;
            }
            // QA builds are compiled with PIPHOP_QA (PipHop > Build > Android QA APK), so one config file serves both.
#if PIPHOP_QA
            config.QaMode = true;
#endif
            if (ForceQa) config.QaMode = true;
            // Candidate and internal-testing builds are compiled with PIPHOP_TEST_ADS: on the team's own phones
            // only Google's test ads may appear, because taps on one's own live ads can get the AdMob account blocked.
#if PIPHOP_TEST_ADS
            config.TestAds = true;
#endif
            return config;
        }

        public bool HasPrivacyUrl { get { return PrivacyUrl.StartsWith("https://", StringComparison.Ordinal); } }

        /// <summary>Ads go straight through Unity Ads: chosen in the config, Android only, and the Game ID is filled in.</summary>
        public bool UnityDirect
        {
            get { return AdsProvider == "unity" && Application.platform == RuntimePlatform.Android && UnityGameIdAndroid.Trim().Length > 0; }
        }

        public string RewardedUnit
        {
            get
            {
                bool ios = Application.platform == RuntimePlatform.IPhonePlayer;
                if (TestAds) return ios ? TestRewardedIos : TestRewardedAndroid;
                return ios ? RewardedIos : RewardedAndroid;
            }
        }

        public string InterstitialUnit
        {
            get
            {
                bool ios = Application.platform == RuntimePlatform.IPhonePlayer;
                if (TestAds) return ios ? TestInterstitialIos : TestInterstitialAndroid;
                return ios ? InterstitialIos : InterstitialAndroid;
            }
        }
    }
}
