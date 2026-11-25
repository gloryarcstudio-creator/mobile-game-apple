using UnityEngine;

namespace PipHop
{
    /// <summary>
    /// Starts the game in whatever scene is loaded: everything (camera, canvas, screens) is created from code,
    /// so the project needs no hand-edited scene or prefab. Assets/Scenes/Main.unity is an empty scene that
    /// PipHop > Setup creates for the build settings.
    /// </summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (GameApp.Instance != null) return;
            if (Camera.main == null && Object.FindAnyObjectByType<Camera>() == null)
            {
                // The UI is a screen-space overlay; this camera only clears the screen behind it.
                GameObject cameraObject = new GameObject("Camera");
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ui.Rgb(0x1E3524);
                camera.cullingMask = 0;
                camera.orthographic = true;
                Object.DontDestroyOnLoad(cameraObject);
            }
            GameObject app = new GameObject("PipHop");
            Object.DontDestroyOnLoad(app);
            if (Object.FindAnyObjectByType<AudioListener>() == null) app.AddComponent<AudioListener>();
            app.AddComponent<GameApp>();
        }
    }
}
