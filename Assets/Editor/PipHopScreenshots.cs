using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipHop.EditorTools
{
    /// <summary>
    /// Plays the game in the editor and saves a PNG of each screen to Screenshots/. Used by CI so the interface
    /// can be reviewed without a device:
    ///   Unity -batchmode -projectPath . -executeMethod PipHop.EditorTools.PipHopScreenshots.Capture
    /// (no -quit and no -nographics: the tool exits by itself and needs a graphics device).
    /// </summary>
    public static class PipHopScreenshots
    {
        private const int Width = 780, Height = 1688; // a 390 x 844 phone at 2x
        private const double Timeout = 240;

        // Screen name and how long to let it settle before the shot, in seconds.
        private static readonly string[] Names = { "start", "menu", "settings", "how-to-play", "goals", "achievements", "statistics", "shop", "shop-leaves", "shop-no-ads", "ready", "flight", "results" };
        private static readonly double[] Waits = { 1.5, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.5, 1.0, 1.0, 1.0, 0.45, 6.0 };

        private static int index;
        private static double started, shownAt;
        private static bool shown;
        private static Camera camera;
        private static RenderTexture target;

        [MenuItem("PipHop/Screenshots")]
        public static void Capture()
        {
            PipHopSetup.Apply();
            EditorSceneManager.OpenScene(PipHopSetup.ScenePath, OpenSceneMode.Single);
            // Keep this class's state alive across entering play mode.
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            Directory.CreateDirectory("Screenshots");
            GameApp.CaptureSize = new Vector2Int(Width, Height);
            AppConfig.ForceQa = true; // no store and no ad network while the screens are photographed
            index = 0;
            shown = false;
            camera = null;
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            try
            {
                double now = EditorApplication.timeSinceStartup;
                if (now - started > Timeout) throw new TimeoutException("screens were not captured in " + Timeout + " s (reached " + index + " of " + Names.Length + ")");
                if (!EditorApplication.isPlaying || GameApp.Instance == null) return;
                if (camera == null) Attach();
                if (!shown)
                {
                    if (Names[index] != "start" && Names[index] != "results") GameApp.Instance.CaptureShow(Names[index]);
                    shown = true;
                    shownAt = now;
                    return;
                }
                if (now - shownAt < Waits[index]) return;
                Save(Names[index]);
                shown = false;
                index++;
                if (index >= Names.Length) Finish(0);
            }
            catch (Exception e)
            {
                Debug.LogError("PipHop screenshots: " + e);
                Finish(1);
            }
        }

        /// <summary>Moves the overlay canvas onto a camera that renders into a phone-sized texture.</summary>
        private static void Attach()
        {
            Canvas canvas = GameApp.Instance.GetComponentInChildren<Canvas>();
            if (canvas == null) throw new InvalidOperationException("the game canvas was not found");
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            target.Create();
            GameObject go = new GameObject("ScreenshotCamera");
            UnityEngine.Object.DontDestroyOnLoad(go);
            camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ui.Rgb(0x1E3524);
            camera.orthographic = true;
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
        }

        private static void Save(string name)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            string path = Path.Combine("Screenshots", (index + 1).ToString("00") + "-" + name + ".png");
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("PipHop screenshots: saved " + path);
        }

        private static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            GameApp.CaptureSize = Vector2Int.zero;
            if (Application.isBatchMode) EditorApplication.Exit(code);
            else EditorApplication.isPlaying = false;
        }
    }
}
