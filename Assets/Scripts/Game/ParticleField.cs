using System.Collections.Generic;
using PipHop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// Weather particles (petals, leaves, rain, snow, fireflies, pollen, embers) inside one rectangle.
    /// Positions come from <see cref="WeatherMotion"/>, so the motion is identical to the 1.7 builds.
    /// </summary>
    public sealed class ParticleField : MonoBehaviour
    {
        private readonly List<RawImage> pool = new List<RawImage>();
        private readonly WeatherMotion.Sample sample = new WeatherMotion.Sample();
        private readonly Texture2D[] glyphs = new Texture2D[3];
        private ArtStore art;
        private string kind, lastWeather, lastTheme;
        private bool configured;

        public static ParticleField Create(Transform parent, ArtStore art)
        {
            RectTransform rt = Ui.Stretch("Particles", parent);
            ParticleField field = rt.gameObject.AddComponent<ParticleField>();
            field.art = art;
            return field;
        }

        /// <param name="weather">Equipped weather item id, or null for the world's natural weather.</param>
        public void Render(string theme, string weather, float width, float height, double time, float alpha, bool low)
        {
            if (theme == null || alpha <= 0) { Hide(0); return; }
            if (!configured || weather != lastWeather || theme != lastTheme)
            {
                configured = true;
                lastWeather = weather;
                lastTheme = theme;
                kind = WeatherMotion.Style(weather, theme);
                bool night = WeatherMotion.Night(theme);
                for (int v = 0; v < 3; v++) glyphs[v] = kind == "clear" ? null : art.Get("glyph-" + kind + "-" + v + (night ? "-true" : "-false"));
                for (int i = 0; i < pool.Count; i++) pool[i].texture = glyphs[WeatherMotion.Variant(i)];
            }
            int count = WeatherMotion.Count(kind, low);
            while (pool.Count < count)
            {
                RawImage image = Ui.World("p", transform).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = glyphs[WeatherMotion.Variant(pool.Count)];
                pool.Add(image);
            }
            float unit = Mathf.Max(.65f, width / 390f);
            double aspect = width / height;
            for (int i = 0; i < count; i++)
            {
                RawImage image = pool[i];
                WeatherMotion.SampleParticle(kind, i, time, theme, aspect, sample);
                if (sample.A <= .002 || image.texture == null)
                {
                    if (image.enabled) image.enabled = false;
                    continue;
                }
                if (!image.enabled) image.enabled = true;
                RectTransform rt = image.rectTransform;
                rt.anchoredPosition = new Vector2((float)sample.X * width, (float)sample.Y * height);
                rt.sizeDelta = new Vector2((float)sample.W * unit, (float)sample.H * unit);
                rt.localRotation = Quaternion.Euler(0, 0, (float)(sample.Angle * Mathf.Rad2Deg));
                image.color = new Color(1, 1, 1, Mathf.Clamp01((float)sample.A * alpha));
            }
            Hide(count);
        }

        private void Hide(int from)
        {
            for (int i = from; i < pool.Count; i++)
                if (pool[i].enabled) pool[i].enabled = false;
        }
    }
}
