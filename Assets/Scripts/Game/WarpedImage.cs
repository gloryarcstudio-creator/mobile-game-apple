using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// A texture drawn on an 11 x 17 vertex grid whose points move every frame (the wind in the world paintings).
    /// Equivalent of Canvas.drawBitmapMesh(bitmap, 10, 16, ...).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WarpedImage : MaskableGraphic
    {
        public const int Columns = 10, Rows = 16, Count = (Columns + 1) * (Rows + 1);

        private readonly Vector2[] points = new Vector2[Count];
        private Texture texture;

        public Texture Texture
        {
            get { return texture; }
            set
            {
                if (texture == value) return;
                texture = value;
                SetMaterialDirty();
                SetVerticesDirty();
            }
        }

        public override Texture mainTexture
        {
            get { return texture != null ? texture : s_WhiteTexture; }
        }

        /// <summary>Grid points in local space, row by row from the top-left corner. Call <see cref="Apply"/> after editing.</summary>
        public Vector2[] Points { get { return points; } }

        public void Apply() { SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (texture == null) return;
            Color32 tint = color;
            for (int row = 0; row <= Rows; row++)
                for (int column = 0; column <= Columns; column++)
                {
                    Vector2 p = points[row * (Columns + 1) + column];
                    vh.AddVert(new Vector3(p.x, p.y, 0), tint, new Vector2(column / (float)Columns, 1f - row / (float)Rows));
                }
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int a = row * (Columns + 1) + column, b = a + 1, c = a + Columns + 1, d = c + 1;
                    vh.AddTriangle(a, b, d);
                    vh.AddTriangle(a, d, c);
                }
        }
    }
}
