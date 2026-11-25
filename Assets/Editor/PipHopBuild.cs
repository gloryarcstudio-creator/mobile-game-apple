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
        public const string AdMobDefine = "PIPHOP_ADMOB", IapDefine = "PIPHOP_UNITY_IAP";
        // Signing data comes from the environment (or from Player > Publishing Settings); it is never stored in the repository.
        private const string KeystoreVar = "PIPHOP_KEYSTORE", KeystorePassVar = "PIPHOP_KEYSTORE_PASS", KeyAliasVar = "PIPHOP_KEY_ALIAS", KeyPassVar = "PIPHOP_KEY_PASS", TeamVar = "PIPHOP_APPLE_TEAM_ID";

        [MenuItem("PipHop/Build/Android QA APK (simulated store and ads)")]
        public static void AndroidQaApk() { Build(BuildTarget.Android, false, false); }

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
            NamedBuildTarget named = ios ? NamedBuildTarget.iOS : NamedBuildTarget.Android;
            if (config.QaMode) missing.Add("\"qaMode\": false in Assets/Resources/Config/piphop-config.json (QA mode simulates purchases and ads)");
            if (!config.HasPrivacyUrl) missing.Add("\"privacyUrl\": an https:// address of the published privacy policy");
            if (!HasDefine(named, IapDefine)) missing.Add("Unity IAP: install com.unity.purchasing, then PipHop > Release > Enable Unity IAP");
            if (!HasDefine(named, AdMobDefine)) missing.Add("AdMob: import the Google Mobile Ads Unity plugin, then PipHop > Release > Enable AdMob (or accept a build without ads)");
            else
            {
                if (config.TestAds) missing.Add("\"testAds\": false (the build would show Google's test ads)");
                string rewarded = ios ? config.RewardedIos : config.RewardedAndroid, interstitial = ios ? config.InterstitialIos : config.InterstitialAndroid;
                if (string.IsNullOrEmpty(rewarded) || rewarded.Contains("3940256099942544")) missing.Add("live AdMob rewarded unit id for " + (ios ? "iOS" : "Android"));
                if (string.IsNullOrEmpty(interstitial) || interstitial.Contains("3940256099942544")) missing.Add("live AdMob interstitial unit id for " + (ios ? "iOS" : "Android"));
            }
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

        private static void Build(BuildTarget target, bool release, bool appBundle)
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
                string name = "PipHop-" + PipHopSetup.Version + (release ? "" : "-qa");
                string location;
                if (target == BuildTarget.iOS)
                {
                    location = Path.Combine(folder, release ? "Xcode" : "Xcode-QA");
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
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build finished with result " + report.summary.result + " (" + report.summary.totalErrors + " errors).");
                Debug.Log("PipHop: built " + location + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB).");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(location);
            }
            catch (Exception e)
            {
                Debug.LogError("PipHop: " + e.Message);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else EditorUtility.DisplayDialog("Pip & Hop build", e.Message, "OK");
            }
        }

        // ---------- optional SDKs ----------

        [MenuItem("PipHop/Release/Enable Unity IAP")]
        public static void EnableIap()
        {
            if (!TypeExists("UnityEngine.Purchasing.UnityPurchasing")) { Explain("Install the In-App Purchasing package first (Window > Package Manager > Unity Registry > In-App Purchasing)."); return; }
            SetDefine(IapDefine, true);
        }

        [MenuItem("PipHop/Release/Enable AdMob")]
        public static void EnableAdMob()
        {
            if (!TypeExists("GoogleMobileAds.Api.MobileAds")) { Explain("Import the Google Mobile Ads Unity plugin first (github.com/googleads/googleads-mobile-unity/releases) and enter the AdMob app ids in Assets > Google Mobile Ads > Settings."); return; }
            SetDefine(AdMobDefine, true);
        }

        [MenuItem("PipHop/Release/Disable Unity IAP and AdMob")]
        public static void DisableSdks()
        {
            SetDefine(IapDefine, false);
            SetDefine(AdMobDefine, false);
        }

        private static void Explain(string message)
        {
            Debug.LogWarning("PipHop: " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Pip & Hop", message, "OK");
        }

        private static bool TypeExists(string fullName)
        {
            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetType(fullName, false) != null) return true;
            return false;
        }

        private static bool HasDefine(NamedBuildTarget target, string define)
        {
            string[] defines;
            PlayerSettings.GetScriptingDefineSymbols(target, out defines);
            return Array.IndexOf(defines, define) >= 0;
        }

        private static void SetDefine(string define, bool enabled)
        {
            foreach (NamedBuildTarget target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                string[] current;
                PlayerSettings.GetScriptingDefineSymbols(target, out current);
                List<string> defines = new List<string>(current);
                defines.Remove(define);
                if (enabled) defines.Add(define);
                PlayerSettings.SetScriptingDefineSymbols(target, defines.ToArray());
            }
            Debug.Log("PipHop: " + define + (enabled ? " enabled" : " disabled") + " for Android and iOS.");
        }
    }
}
