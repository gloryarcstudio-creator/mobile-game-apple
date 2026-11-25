using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PipHop
{
    /// <summary>A light tap: View.performHapticFeedback on Android, UIImpactFeedbackGenerator on iOS.</summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject activity, view;
        private static bool failed;

        public static void Tap()
        {
            if (failed) return;
            try
            {
                if (activity == null)
                {
                    using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using (AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow"))
                        view = window.Call<AndroidJavaObject>("getDecorView");
                }
                // HapticFeedbackConstants.VIRTUAL_KEY = 1; needs no permission.
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() => view.Call<bool>("performHapticFeedback", 1)));
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogWarning("PipHop: haptics unavailable. " + e.Message);
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void PipHopHapticLight();

        public static void Tap()
        {
            try { PipHopHapticLight(); }
            catch (Exception) { }
        }
#else
        public static void Tap() { }
#endif
    }
}
