using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipHop.EditorTools
{
    /// <summary>
    /// Builds for the stores, from the PipHop > Build menu or from the command line, for example:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod PipHop.EditorTools.PipHopBuild.AndroidReleaseBundle
    /// Release builds refuse to start while something the stores need is missing and list what it is, like the
    /// prePlayReleaseBuild guard of the native Android project.
    /// </summary>
    public static class PipHopBuild
    {
        /// <summary>QA builds are compiled with this symbol: purchases and ads are simulated whatever the config says.</summary>
        public const string QaDefine = "PIPHOP_QA";
        /// <summary>Candidate and internal builds: Google's test ads instead of the live units.</summary>
        public const string TestAdsDefine = "PIPHOP_TEST_ADS";
        // Signing data comes from the environment (or from Player > Publishing Settings); it is never stored in the repository.
        private const string KeystoreVar = "PIPHOP_KEYSTORE", KeystorePassVar = "PIPHOP_KEYSTORE_PASS", KeyAliasVar = "PIPHOP_KEY_ALIAS", KeyPassVar = "PIPHOP_KEY_PASS", TeamVar = "PIPHOP_APPLE_TEAM_ID";
        // Optional overrides for a store upload: every upload needs a higher build number than the previous one.
        private const string VersionCodeVar = "PIPHOP_VERSION_CODE", VersionVar = "PIPHOP_VERSION";
        /// <summary>
        /// PIPHOP_INTERNAL=1: a signed bundle for Google Play internal testing that may still use Google's test
        /// ads. It lets the store entry, the products and real purchases be set up before the AdMob ids exist.
        /// </summary>
        private const string InternalVar = "PIPHOP_INTERNAL";

        public static bool InternalBuild { get { return Env(InternalVar) == "1"; } }

        [MenuItem("PipHop/Build/Android QA APK (simulated store and ads)")]
        public static void AndroidQaApk() { Build(BuildTarget.Android, false, false); }

        /// <summary>
        /// The store configuration (real billing, AdMob with the consent window) as a debug-signed APK for a
        /// phone. Unlike the release bundle it builds without the upload key and without live ad ids.
        /// </summary>
        [MenuItem("PipHop/Build/Android Candidate APK (real SDKs, debug-signed)")]
        public static void AndroidCandidateApk() { Build(BuildTarget.Android, false, false, true); }

        [MenuItem("PipHop/Build/Android Release Bundle (.aab for Google Play)")]
        public static void AndroidReleaseBundle() { Build(BuildTarget.Android, true, true); }

        [MenuItem("PipHop/Build/iOS Xcode Project (QA)")]
        public static void IosQa() { Build(BuildTarget.iOS, false, false); }

        [MenuItem("PipHop/Build/iOS Xcode Project (Release for App Store)")]
        public static void IosRelease() { Build(BuildTarget.iOS, true, false); }

        [MenuItem("PipHop/Release/Check Release Readiness")]
        public static void CheckRelease()
        {
            Report("Android", ReleaseProblems(BuildTarget.Android));
            Report("iOS", ReleaseProblems(BuildTarget.iOS));
        }

        private static void Report(string platform, List<string> problems)
        {
            if (problems.Count == 0) Debug.Log("PipHop: " + platform + " release is ready to build.");
            else Debug.LogWarning("PipHop: " + platform + " release still needs:\n - " + string.Join("\n - ", problems.ToArray()));
        }

        /// <summary>Everything that would make a store build wrong; empty when the build may proceed.</summary>
        public static List<string> ReleaseProblems(BuildTarget target)
        {
            List<string> missing = new List<string>();
            AssetDatabase.Refresh();
            AppConfig config = AppConfig.Load();
            bool ios = target == BuildTarget.iOS;
            if (config.QaMode) missing.Add("\"qaMode\": false in Assets/Resources/Config/piphop-config.json (QA mode simulates purchases and ads)");
            if (!config.HasPrivacyUrl) missing.Add("\"privacyUrl\": an https:// address of the published privacy policy");
            if (!TypeExists("UnityEngine.Purchasing.StoreController")) missing.Add("Unity IAP 5: package com.unity.purchasing (Packages/manifest.json)");
            if (!TypeExists("GoogleMobileAds.Api.MobileAds")) missing.Add("AdMob: package com.google.ads.mobile (Packages/manifest.json)");
            else if (!InternalBuild) // an internal build is compiled with test ads, whatever the config says
            {
                if (!PipHopAdMobSetup.IsAppId(ios ? config.AppIdIos : config.AppIdAndroid)) missing.Add("\"admob." + (ios ? "iosAppId" : "androidAppId") + "\": the AdMob app id (ca-app-pub-…~…)");
                if (config.TestAds) missing.Add("\"testAds\": false (the build would show Google's test ads)");
                string rewarded = ios ? config.RewardedIos : config.RewardedAndroid, interstitial = ios ? config.InterstitialIos : config.InterstitialAndroid;
                if (string.IsNullOrEmpty(rewarded) || rewarded.Contains("3940256099942544")) missing.Add("live AdMob rewarded unit id for " + (ios ? "iOS" : "Android"));
                if (string.IsNullOrEmpty(interstitial) || interstitial.Contains("3940256099942544")) missing.Add("live AdMob interstitial unit id for " + (ios ? "iOS" : "Android"));
            }
            if (!ios && config.AdsProvider == "unity" && config.UnityGameIdAndroid.Trim().Length == 0)
                missing.Add("\"unityAds.androidGameId\": the Unity Ads Game ID (Unity dashboard > Monetization), or \"adsProvider\": \"admob\"");
            if (ios)
            {
                if (string.IsNullOrEmpty(Env(TeamVar)) && string.IsNullOrEmpty(PlayerSettings.iOS.appleDeveloperTeamID))
                    missing.Add("Apple Developer Team ID (" + TeamVar + " or Player > iOS > Signing Team Id)");
            }
            else
            {
                bool fromEnvironment = !string.IsNullOrEmpty(Env(KeystoreVar));
                if (fromEnvironment)
                {
                    if (!File.Exists(Env(KeystoreVar))) missing.Add("upload keystore file " + Env(KeystoreVar));
                    foreach (string name in new[] { KeystorePassVar, KeyAliasVar, KeyPassVar })
                        if (string.IsNullOrEmpty(Env(name))) missing.Add(name);
                }
                else if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                    missing.Add("Google Play upload keystore (" + KeystoreVar + " + " + KeystorePassVar + " + " + KeyAliasVar + " + " + KeyPassVar + ", or Player > Publishing Settings)");
            }
            return missing;
        }

        private static string Env(string name) { return Environment.GetEnvironmentVariable(name) ?? ""; }

        private static void Build(BuildTarget target, bool release, bool appBundle, bool candidate = false)
        {
            try
            {
                PipHopSetup.Apply();
                if (release)
                {
                    List<string> problems = ReleaseProblems(target);
                    if (problems.Count > 0) throw new BuildFailedException("Release build needs:\n - " + string.Join("\n - ", problems.ToArray()) + "\nSee docs/RELEASE_CHECKLIST_RU.md.");
                }
                string folder = Path.Combine("Builds", target == BuildTarget.iOS ? "iOS" : "Android");
                Directory.CreateDirectory(folder);
                if (!string.IsNullOrEmpty(Env(VersionVar))) PlayerSettings.bundleVersion = Env(VersionVar);
                int code;
                if (int.TryParse(Env(VersionCodeVar), out code) && code > 0)
                {
                    PlayerSettings.Android.bundleVersionCode = code;
                    PlayerSettings.iOS.buildNumber = code.ToString();
                }
                string name = "PipHop-" + PlayerSettings.bundleVersion + (release ? InternalBuild ? "-internal" : "" : candidate ? "-candidate" : "-qa");
                string location;
                if (target == BuildTarget.iOS)
                {
                    location = Path.Combine(folder, release ? "Xcode" : candidate ? "Xcode-Candidate" : "Xcode-QA");
                    if (!string.IsNullOrEmpty(Env(TeamVar))) PlayerSettings.iOS.appleDeveloperTeamID = Env(TeamVar);
                }
                else
                {
                    EditorUserBuildSettings.buildAppBundle = appBundle;
                    location = Path.Combine(folder, name + (appBundle ? ".aab" : ".apk"));
                    if (release && !string.IsNullOrEmpty(Env(KeystoreVar)))
                    {
                        PlayerSettings.Android.useCustomKeystore = true;
                        PlayerSettings.Android.keystoreName = Path.GetFullPath(Env(KeystoreVar));
                        PlayerSettings.Android.keystorePass = Env(KeystorePassVar);
                        PlayerSettings.Android.keyaliasName = Env(KeyAliasVar);
                        PlayerSettings.Android.keyaliasPass = Env(KeyPassVar);
                    }
                    else if (!release) PlayerSettings.Android.useCustomKeystore = false; // debug-signed QA build
                }

                BuildPlayerOptions options = new BuildPlayerOptions();
                options.scenes = new[] { PipHopSetup.ScenePath };
                options.locationPathName = location;
                options.target = target;
                options.targetGroup = target == BuildTarget.iOS ? BuildTargetGroup.iOS : BuildTargetGroup.Android;
                options.options = BuildOptions.None;
                if (!release && !candidate) options.extraScriptingDefines = new[] { QaDefine };
                else if (candidate || InternalBuild) options.extraScriptingDefines = new[] { TestAdsDefine };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build finished with result " + report.summary.result + " (" + report.summary.totalErrors + " errors).");
                Debug.Log("PipHop: built " + location + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB), version " + PlayerSettings.bundleVersion
                    + ", Android code " + PlayerSettings.Android.bundleVersionCode + ", target API " + (int)PlayerSettings.Android.targetSdkVersion + ".");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(location);
            }
            catch (Exception e)
            {
                Debug.LogError("PipHop: " + e.Message);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else EditorUtility.DisplayDialog("Pip & Hop build", e.Message, "OK");
            }
        }

        private static bool TypeExists(string fullName)
        {
            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetType(fullName, false) != null) return true;
            return false;
        }
    }
}
