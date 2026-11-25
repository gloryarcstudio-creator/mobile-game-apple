using UnityEngine;

namespace PipHop
{
    /// <summary>Animates the weather particles inside one shop card.</summary>
    public sealed class WeatherPreview : MonoBehaviour
    {
        private ParticleField field;
        private string theme, weather;
        private float width, height;

        public void Show(ParticleField particles, string world, string weatherId, float w, float h)
        {
            field = particles;
            theme = world;
            weather = weatherId;
            width = w;
            height = h;
        }

        private void Update()
        {
            // The +7 s offset matches the original previews; with reduced motion the picture is frozen there.
            if (field != null) field.Render(theme, weather, width, height, GameApp.ReducedMotion ? 7 : GameApp.BgTime + 7, 1, false);
        }
    }
}
