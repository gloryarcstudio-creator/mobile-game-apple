using UnityEngine;

namespace PipHop
{
    /// <summary>
    /// Hooks for the editor's screenshot tool (PipHop > Screenshots). They let it lay the game out for a fixed
    /// screen size and jump straight to a screen. Nothing here runs in a normal session.
    /// </summary>
    public sealed partial class GameApp
    {
        /// <summary>When set, the layout uses this size instead of the real screen (the canvas renders to a texture).</summary>
        public static Vector2Int CaptureSize;

        private static float ScreenWidth { get { return CaptureSize.x > 0 ? CaptureSize.x : Screen.width; } }
        private static float ScreenHeight { get { return CaptureSize.y > 0 ? CaptureSize.y : Screen.height; } }
        private static Rect SafeArea { get { return CaptureSize.x > 0 ? new Rect(0, 0, CaptureSize.x, CaptureSize.y) : Screen.safeArea; } }

        /// <summary>Opens the named screen. Unknown names are ignored.</summary>
        public void CaptureShow(string screen)
        {
            while (Dialogs.Back()) { }
            switch (screen)
            {
                case "menu": OpenMenu(); while (Dialogs.Back()) { } break;
                case "settings": OpenSettings(); break;
                case "how-to-play": OpenHowToPlay(); break;
                case "goals": OpenGoals(); break;
                case "achievements": OpenAchievements(); break;
                case "statistics": OpenStats(); break;
                case "shop": OpenShop(); break;
                case "shop-leaves": OpenShop(); ShowShopTab(1); break;
                case "shop-no-ads": OpenShop(); ShowShopTab(2); break;
                case "ready": OpenMenu(); while (Dialogs.Back()) { } StartRun(); break;
                case "flight": Tap(); break;
            }
        }
    }
}
