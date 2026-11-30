using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PipHop.EditorTools
{
    /// <summary>
    /// Fills the Google Mobile Ads settings asset (Assets/GoogleMobileAds/Resources) from piphop-config.json:
    /// the AdMob app ids and the text of the iOS tracking prompt. While the config has no app id, Google's
    /// sample app id is used: the build works and shows test ads only. Runs before every build, ahead of the
    /// plugin's own check, and from PipHop > Release > Apply AdMob Settings.
    /// </summary>
    public sealed class PipHopAdMobSetup : IPreprocessBuildWithReport
    {
        public const string SampleAndroidAppId = "ca-app-pub-3940256099942544~3347511713", SampleIosAppId = "ca-app-pub-3940256099942544~1458002511";
        /// <summary>Info.plist NSUserTrackingUsageDescription.</summary>
        public const string TrackingText = "This lets us show you ads that are more relevant. The game stays free either way.";

        public int callbackOrder { get { return -100; } }

        public void OnPreprocessBuild(BuildReport report) { Apply(); }

        [MenuItem("PipHop/Release/Apply AdMob Settings")]
        public static void Apply()
        {
            Type type = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { type = assembly.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings", false); } catch (Exception) { }
                if (type != null) break;
            }
            if (type == null) { Debug.LogWarning("PipHop: the Google Mobile Ads plugin is not installed; AdMob settings were not written."); return; }
            MethodInfo load = type.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            ScriptableObject instance = load != null ? load.Invoke(null, null) as ScriptableObject : null;
            if (instance == null) { Debug.LogWarning("PipHop: Google Mobile Ads settings were not found."); return; }

            AppConfig config = AppConfig.Load();
            SerializedObject settings = new SerializedObject(instance);
            Set(settings, "adMobAndroidAppId", IsAppId(config.AppIdAndroid) ? config.AppIdAndroid : SampleAndroidAppId);
            Set(settings, "adMobIOSAppId", IsAppId(config.AppIdIos) ? config.AppIdIos : SampleIosAppId);
            Set(settings, "userTrackingUsageDescription", TrackingText);
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(instance);
            AssetDatabase.SaveAssets();
            Debug.Log("PipHop: AdMob settings applied (Android app id " + (IsAppId(config.AppIdAndroid) ? "own" : "Google sample") + ", iOS " + (IsAppId(config.AppIdIos) ? "own" : "Google sample") + ").");
        }

        public static bool IsAppId(string id)
        {
            return !string.IsNullOrEmpty(id) && id.StartsWith("ca-app-pub-", StringComparison.Ordinal) && id.Contains("~") && !id.Contains("3940256099942544");
        }

        private static void Set(SerializedObject settings, string field, string value)
        {
            SerializedProperty property = settings.FindProperty(field);
            if (property != null) property.stringValue = value;
            else Debug.LogWarning("PipHop: Google Mobile Ads settings have no field " + field + ".");
        }
    }
}
