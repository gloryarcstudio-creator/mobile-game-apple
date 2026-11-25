using System;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// Pip with the equipped wardrobe: four trail sprites, wings, the apple and a hat, all on the 128 x 144 frame
    /// of the apple art. The transform position is the point the original code calls (cx, cy).
    /// </summary>
    public sealed class PipView : MonoBehaviour
    {
        private readonly RawImage[] trail = new RawImage[4];
        private RawImage wings, apple, hat;
        private float width = 50;
        private bool flap, hasTrail, hasWings;

        public static PipView Create(RectTransform root, ArtStore art)
        {
            PipView view = root.gameObject.AddComponent<PipView>();
            for (int i = 3; i >= 0; i--) view.trail[i] = Part(root, "Trail" + i);
            view.wings = Part(root, "Wings");
            view.apple = Part(root, "Apple");
            view.hat = Part(root, "Hat");
            return view;
        }

        private static RawImage Part(RectTransform root, string name)
        {
            RectTransform rt = Ui.Node(name, root);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            RawImage image = rt.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Item ids of the wardrobe (null = default apple / nothing equipped).</summary>
        public void Dress(ArtStore art, float pipWidth, string appleId, string hatId, string trailId, string wingsId, bool flapping)
        {
            width = pipWidth;
            flap = flapping;
            apple.texture = art.Get(appleId ?? "Apple");
            Texture2D hatTexture = art.Get(hatId), trailTexture = art.Get(trailId), wingsTexture = art.Get(wingsId);
            hat.texture = hatTexture;
            hat.enabled = hatTexture != null;
            hasTrail = trailTexture != null;
            for (int i = 0; i < 4; i++)
            {
                trail[i].texture = trailTexture;
                trail[i].enabled = hasTrail;
                trail[i].color = new Color(1, 1, 1, (220 - i * 43) / 255f);
            }
            hasWings = wingsTexture != null;
            wings.texture = wingsTexture;
            wings.enabled = hasWings;
            Layout();
        }

        private void Update() { Layout(); }

        private void Layout()
        {
            if (apple == null) return;
            float w = width, h = w * 144f / 128f, centerY = -h * (.5f - 60f / 144f);
            bool still = GameApp.ReducedMotion;
            double time = GameApp.BgTime;
            apple.rectTransform.anchoredPosition = hat.rectTransform.anchoredPosition = new Vector2(0, centerY);
            apple.rectTransform.sizeDelta = hat.rectTransform.sizeDelta = new Vector2(w, h);
            if (hasTrail)
                for (int i = 0; i < 4; i++)
                {
                    float wave = still ? 0 : (float)Math.Sin(time * 3 + i) * w * .05f, size = w * (.34f - i * .045f);
                    trail[i].rectTransform.anchoredPosition = new Vector2(-w * (.48f + i * .23f), centerY - h * .1f - wave);
                    trail[i].rectTransform.sizeDelta = new Vector2(size, size);
                }
            if (hasWings)
            {
                float beat = flap && !still ? .92f + .08f * (float)Math.Sin(time * 7) : 1;
                wings.rectTransform.anchoredPosition = new Vector2(0, centerY);
                wings.rectTransform.sizeDelta = new Vector2(w * 1.5f, h * beat);
            }
        }
    }
}
