using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipHop.EditorTools
{
    /// <summary>
    /// Applies the project settings of Pip &amp; Hop from code (identifiers, orientation, SDK levels, icon, the
    /// one empty scene). It runs once when the project is opened for the first time and can be repeated from
    /// PipHop > Setup > Apply Project Settings. Values that belong to the owner (signing, team id) are not here.
    /// </summary>
    [InitializeOnLoad]
    public static class PipHopSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string CompanyName = "Protek Games";
        public const string ProductName = "Pip & Hop";
        /// <summary>Application id of the Android 1.7 project. Change both ids here if the store listings differ.</summary>
        public const string AndroidId = "com.protekgames.piphop";
        public const string IosBundleId = "com.protekgames.piphop";
        /// <summary>Marketing version. The native builds were 1.7; the Unity port continues from there.</summary>
        public const string Version = "1.8.2";
        /// <summary>Must be higher than every versionCode already uploaded to Google Play (native 1.7 used 17001).</summary>
        public const int AndroidVersionCode = 18200;
        public const string IosBuildNumber = "1";
        /// <summary>Target API level that Google Play requires for new uploads.</summary>
        public const int TargetApi = 36;

        static PipHopSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!Application.isBatchMode && !File.Exists(ScenePath)) Apply();
            };
        }

        [MenuItem("PipHop/Setup/Apply Project Settings")]
        public static void Apply()
        {
            EnsureScene();

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, IosBundleId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.statusBarHidden = true;
            // The art and all blending were authored for gamma space (Android Canvas / Core Graphics).
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; // Android 8.0, as in the native build
#if UNITY_ANDROID
            // Google Play asks for API 36. Use it when that SDK platform is installed, otherwise the newest one there is.
            string sdk = UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath;
            bool has36 = !string.IsNullOrEmpty(sdk) && Directory.Exists(Path.Combine(sdk, "platforms", "android-" + TargetApi));
            PlayerSettings.Android.targetSdkVersion = has36 ? (AndroidSdkVersions)TargetApi : AndroidSdkVersions.AndroidApiLevelAuto;
            if (!has36) Debug.LogWarning("PipHop: Android SDK platform " + TargetApi + " is not installed (" + sdk + "); the target API is left on Auto. Install it with sdkmanager \"platforms;android-" + TargetApi + "\".");
#else
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
#endif
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.iOS.buildNumber = IosBuildNumber;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/AppIcon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else Debug.LogWarning("PipHop: Assets/Icons/AppIcon.png not found; the app icon was not set.");

            CheckInputHandling();
            AssetDatabase.SaveAssets();
            Debug.Log("PipHop: project settings applied (" + ProductName + " " + Version + ", Android " + AndroidId + ", iOS " + IosBundleId + ").");
        }

        /// <summary>The game builds itself from code at start-up, so the only scene is an empty one.</summary>
        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>
        /// The UI uses uGUI's StandaloneInputModule, which needs the classic Input Manager to be active
        /// ("Input Manager (Old)" or "Both" in Player > Active Input Handling).
        /// </summary>
        private static void CheckInputHandling()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            SerializedObject settings = new SerializedObject(assets[0]);
            SerializedProperty handler = settings.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue != 1) return; // 0 = old, 1 = new only, 2 = both
            handler.intValue = 2;
            settings.ApplyModifiedProperties();
            Debug.LogWarning("PipHop: Active Input Handling was 'Input System Package (New)'; it is now 'Both'. Restart the editor once for this to take effect.");
        }

        [MenuItem("PipHop/Setup/Open Release Config")]
        public static void OpenConfig()
        {
            Object config = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Config/piphop-config.json");
            if (config != null) AssetDatabase.OpenAsset(config);
        }
    }
}
