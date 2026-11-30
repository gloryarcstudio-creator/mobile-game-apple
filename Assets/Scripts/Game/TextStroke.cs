using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// A solid outline around text, drawn as eight shifted copies, with an optional second ring shifted down
    /// that reads as a hard drop shadow. uGUI's Outline only offsets along the diagonals, which leaves gaps
    /// at this thickness.
    /// </summary>
    public sealed class TextStroke : BaseMeshEffect
    {
        public Color Color = Color.black;
        public float Width = 1.5f;
        public float Drop;

        private static readonly Vector2[] Ring =
        {
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
            new Vector2(.7071f, .7071f), new Vector2(-.7071f, .7071f), new Vector2(.7071f, -.7071f), new Vector2(-.7071f, -.7071f)
        };

        private static readonly List<UIVertex> source = new List<UIVertex>(), result = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Width <= 0) return;
            source.Clear();
            result.Clear();
            vh.GetUIVertexStream(source);
            if (Drop > 0) AddRing(new Vector2(0, -Drop));
            AddRing(Vector2.zero);
            result.AddRange(source);
            vh.Clear();
            vh.AddUIVertexTriangleStream(result);
        }

        private void AddRing(Vector2 shift)
        {
            for (int d = 0; d < Ring.Length; d++)
            {
                Vector3 offset = new Vector3(Ring[d].x * Width + shift.x, Ring[d].y * Width + shift.y, 0);
                for (int i = 0; i < source.Count; i++)
                {
                    UIVertex v = source[i];
                    v.position += offset;
                    Color32 c = Color;
                    c.a = (byte)(c.a * v.color.a / 255);
                    v.color = c;
                    result.Add(v);
                }
            }
        }
    }
}
