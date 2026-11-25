using System;
using PipHop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// The world painting with its wind, scenery sprites (mist, sun beams, birds, ripples ...) and weather
    /// particles, including the 1.35 s cross-fade between two worlds. Port of GameView.drawBackground + WorldArt.
    /// </summary>
    public sealed class BackgroundView : MonoBehaviour
    {
        /// <summary>One painting with everything drawn on top of it.</summary>
        private sealed class Layer
        {
            public WarpedImage Painting;
            public RectTransform Atmosphere;
            public RawImage[] Scenery;
            public ParticleField Particles;
        }

        private readonly WeatherMotion.Sample sample = new WeatherMotion.Sample();
        private ArtStore art;
        private FoliagePoses poses;
        private Layer oldLayer, currentLayer;
        private Texture2D currentWorld, oldWorld;
        private string displayed = "", oldTheme = "orchard";
        private double fade = 1;

        /// <summary>The world that is currently faded in ("" before the first painting has loaded).</summary>
        public string Displayed { get { return displayed; } }
        public string Fading { get { return oldWorld != null ? oldTheme : null; } }

        public static BackgroundView Create(Transform parent, ArtStore art, FoliagePoses poses)
        {
            RectTransform rt = Ui.Stretch("Background", parent);
            rt.gameObject.AddComponent<Canvas>();
            Image fill = Ui.Stretch("Fill", rt).gameObject.AddComponent<Image>();
            fill.color = Ui.Rgb(0xE8EED4);
            fill.raycastTarget = false;
            BackgroundView view = rt.gameObject.AddComponent<BackgroundView>();
            view.art = art;
            view.poses = poses;
            view.oldLayer = view.MakeLayer("Old");
            view.currentLayer = view.MakeLayer("Current");
            return view;
        }

        private Layer MakeLayer(string name)
        {
            RectTransform root = Ui.Stretch(name, transform);
            Layer layer = new Layer();
            RectTransform painting = Ui.Stretch("Painting", root);
            painting.pivot = Vector2.zero;
            layer.Painting = painting.gameObject.AddComponent<WarpedImage>();
            layer.Painting.raycastTarget = false;
            layer.Atmosphere = Ui.Stretch("Atmosphere", root);
            layer.Scenery = new RawImage[18];
            for (int i = 0; i < layer.Scenery.Length; i++)
            {
                RawImage image = Ui.World("s" + i, layer.Atmosphere).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.enabled = false;
                layer.Scenery[i] = image;
            }
            layer.Particles = ParticleField.Create(layer.Atmosphere, art);
            return layer;
        }

        private static double Smooth(double x) { return x * x * (3 - 2 * x); }

        /// <param name="desired">World to show.</param>
        /// <param name="weather">Equipped weather item id or null.</param>
        /// <param name="advance">Seconds to advance the cross-fade (0 while the game is paused).</param>
        public void Tick(string desired, string weather, float height, double time, float advance, bool low, bool reduced)
        {
            fade = Math.Min(1, fade + advance / 1.35);
            art.Request(desired);
            Texture2D ready = art.World(desired);
            if (ready != null && desired != displayed && (fade >= 1 || currentWorld == null))
            {
                oldWorld = currentWorld;
                oldTheme = displayed;
                currentWorld = ready;
                displayed = desired;
                fade = oldWorld == null || reduced ? 1 : 0;
            }
            float f = (float)Smooth(fade);
            if (oldWorld != null && fade < 1) Draw(oldLayer, oldWorld, oldTheme, weather, height, time, 1, 1 - f, low, reduced);
            else Draw(oldLayer, null, null, null, height, time, 0, 0, low, reduced);
            if (currentWorld != null) Draw(currentLayer, currentWorld, displayed, weather, height, time, f, f, low, reduced);
            else Draw(currentLayer, null, null, null, height, time, 0, 0, low, reduced);
            if (fade >= 1) oldWorld = null;
        }

        private void Draw(Layer layer, Texture2D world, string theme, string weather, float h, double time, float paintAlpha, float airAlpha, bool low, bool reduced)
        {
            bool visible = world != null;
            if (layer.Painting.enabled != visible) layer.Painting.enabled = visible;
            bool air = visible && !reduced && airAlpha > 0;
            if (layer.Atmosphere.gameObject.activeSelf != air) layer.Atmosphere.gameObject.SetActive(air);
            if (!visible) { layer.Painting.Texture = null; return; }

            // Cover the screen with 4.5% bleed and a slow horizontal drift.
            float scale = Mathf.Max(390f / world.width, h / world.height) * 1.045f, w = world.width * scale, dh = world.height * scale;
            float left = (390 - w) / 2 + (reduced ? 0 : (float)Math.Sin(time * .055) * 3.5f), top = (h - dh) / 2;

            layer.Painting.Texture = world;
            layer.Painting.color = new Color(1, 1, 1, paintAlpha);
            Vector2[] points = layer.Painting.Points;
            float[][] frames = reduced ? null : poses.For(theme);
            if (frames == null)
            {
                for (int row = 0, n = 0; row <= WarpedImage.Rows; row++)
                    for (int column = 0; column <= WarpedImage.Columns; column++, n++)
                        points[n] = new Vector2(left + column / (float)WarpedImage.Columns * w, h - (top + row / (float)WarpedImage.Rows * dh));
            }
            else
            {
                double phase = (time / 6.4 % 1) * FoliagePoses.Frames;
                int a = Math.Min(FoliagePoses.Frames - 1, (int)phase), q = (a + 1) % FoliagePoses.Frames;
                float lerp = (float)(phase - a);
                float[] from = frames[a], to = frames[q];
                for (int n = 0; n < WarpedImage.Count; n++)
                {
                    float x = from[n * 2] + (to[n * 2] - from[n * 2]) * lerp, y = from[n * 2 + 1] + (to[n * 2 + 1] - from[n * 2 + 1]) * lerp;
                    points[n] = new Vector2(left + x * w, h - (top + y * dh));
                }
            }
            layer.Painting.Apply();
            if (!air) return;

            int count = low ? 9 : 18;
            for (int i = 0; i < layer.Scenery.Length; i++)
            {
                RawImage image = layer.Scenery[i];
                if (i < count) WeatherMotion.Scenery(theme, i, time, sample);
                if (i >= count || sample.A <= .002)
                {
                    if (image.enabled) image.enabled = false;
                    continue;
                }
                if (!image.enabled) image.enabled = true;
                float x = left + (float)sample.X * w, y = h - (top + (1 - (float)sample.Y) * dh);
                float sw = (float)sample.W * w, sh = (float)sample.H * dh;
                RectTransform rt = image.rectTransform;
                float alpha = Mathf.Clamp01((float)sample.A * airAlpha);
                if (sample.Kind == "bird")
                {
                    // The bird sprite spans from one wing height above the bird to half a wing height below it.
                    image.texture = art.Get("glyph-bird");
                    image.color = new Color(64 / 255f, 99 / 255f, 110 / 255f, alpha);
                    rt.anchoredPosition = new Vector2(x, y + sh * .25f);
                    rt.sizeDelta = new Vector2(sw, sh * 1.5f);
                    rt.localRotation = Quaternion.identity;
                    continue;
                }
                image.texture = art.Get(sample.Kind == "ripple" ? "glyph-ripple" : sample.Kind == "butterfly" ? "glyph-butterfly" : sample.Kind == "beam" ? "fx-beam" : "fx-mist");
                image.color = new Color((float)sample.R, (float)sample.G, (float)sample.B, alpha);
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(sw, sh);
                rt.localRotation = Quaternion.Euler(0, 0, (float)(sample.Angle * Mathf.Rad2Deg));
            }
            layer.Particles.Render(theme, weather, 390, h, time, airAlpha, low);
        }
    }
}
