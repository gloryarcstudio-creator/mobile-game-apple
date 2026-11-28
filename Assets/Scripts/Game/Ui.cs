using System;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// Builds uGUI elements from code in the game's 390-unit-wide reference space. Rectangles are given like in
    /// the original Canvas code: x from the left edge, y from the top edge of the parent.
    /// </summary>
    public static class Ui
    {
        public static readonly Color Ink = Rgb(0x2E4A33), Paper = Rgb(0xFFFAED), Coral = Rgb(0xDD413D);

        public static Font Font;
        /// <summary>Line height of the font divided by its size, used to reproduce the original 1.35 line spacing.</summary>
        public static float LineRatio = 1.15f;

        private static Sprite round, ring;
        private static ArtStore art;

        public static void Init(ArtStore store)
        {
            art = store;
            Font = LoadFont();
            if (Font != null && Font.fontSize > 0 && Font.lineHeight > 0) LineRatio = Mathf.Clamp((float)Font.lineHeight / Font.fontSize, 1f, 1.5f);
            round = Slice(store.Get("ui-round"));
            ring = Slice(store.Get("ui-ring"));
        }

        private static Font LoadFont()
        {
            // Prefer the platform UI font so that every language of translations.json (incl. Chinese) has glyphs.
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                foreach (string wanted in new[] { "Roboto", "SF Pro Text", "Helvetica Neue", "Segoe UI", "Arial" })
                    if (installed != null && Array.IndexOf(installed, wanted) >= 0)
                    {
                        Font os = Font.CreateDynamicFontFromOSFont(new[] { wanted, "Noto Sans CJK SC", "PingFang SC", "Arial" }, 32);
                        if (os != null) return os;
                    }
            }
            catch (Exception) { }
            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtin;
        }

        private static Sprite Slice(Texture2D texture)
        {
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(64, 64, 64, 64));
        }

        public static Color Rgb(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);
        }

        public static Color Rgba(int rgb, float alpha)
        {
            Color c = Rgb(rgb);
            c.a = alpha;
            return c;
        }

        // ---------- rectangles ----------

        public static RectTransform Node(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>A child that fills its parent.</summary>
        public static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rt = Node(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>A child at (x, y) from the parent's top-left corner.</summary>
        public static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            RectTransform rt = Node(name, parent);
            Place(rt, x, y, w, h);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>Moves the pivot to the centre without moving the rectangle, so it scales around its middle.</summary>
        public static void CenterPivot(RectTransform rt)
        {
            Vector2 size = rt.sizeDelta, pivot = rt.pivot;
            rt.anchoredPosition += new Vector2(size.x * (.5f - pivot.x), size.y * (.5f - pivot.y));
            rt.pivot = new Vector2(.5f, .5f);
        }

        /// <summary>A child centred at (cx, cy) measured from the parent's bottom-left corner, y up (game space).</summary>
        public static RectTransform World(string name, Transform parent)
        {
            RectTransform rt = Node(name, parent);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(.5f, .5f);
            return rt;
        }

        // ---------- graphics ----------

        public static Image Panel(Transform parent, float x, float y, float w, float h, Color color, float radius)
        {
            Image image = Box("Panel", parent, x, y, w, h).gameObject.AddComponent<Image>();
            Round(image, radius, round);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A 2-unit outline with rounded corners (selected shop card).</summary>
        public static Image Ring(Transform parent, float x, float y, float w, float h, Color color, float radius)
        {
            Image image = Box("Outline", parent, x, y, w, h).gameObject.AddComponent<Image>();
            Round(image, radius, ring);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Round(Image image, float radius, Sprite sprite)
        {
            if (radius <= 0 || sprite == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 64f / radius;
        }

        /// <summary>A texture centred at (cx, cy) from the parent's top-left corner.</summary>
        public static RawImage Picture(Transform parent, Texture texture, float cx, float cy, float w, float h, Color color)
        {
            RawImage image = Box("Sprite", parent, cx - w / 2, cy - h / 2, w, h).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            image.enabled = texture != null;
            return image;
        }

        public static RawImage Picture(Transform parent, string name, float cx, float cy, float w, float h)
        {
            return Picture(parent, art.Get(name), cx, cy, w, h, Color.white);
        }

        // ---------- text ----------

        private static Text NewText(RectTransform rt, string value, float size, Color color, bool heavy, TextAnchor anchor)
        {
            Text text = rt.gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            text.fontStyle = heavy ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = anchor;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = value ?? "";
            return text;
        }

        /// <summary>One line of text whose baseline is at y; x is the left edge, or the centre when center is true.</summary>
        public static Text Label(Transform parent, string value, float x, float baseline, float size, Color color, bool heavy, bool center)
        {
            const float width = 600;
            float bottom = baseline + size * .24f, height = size * 1.4f;
            RectTransform rt = Box("Label", parent, center ? x - width / 2 : x, bottom - height, width, height);
            return NewText(rt, value, size, color, heavy, center ? TextAnchor.LowerCenter : TextAnchor.LowerLeft);
        }

        /// <summary>One line centred in the box, shrunk (down to 9) until it fits the width.</summary>
        public static Text Fitted(Transform parent, string value, float x, float y, float w, float h, float size, Color color, bool heavy)
        {
            Text text = NewText(Box("Label", parent, x, y, w, h), value, size, color, heavy, TextAnchor.MiddleCenter);
            Fit(text, size, w - 16);
            return text;
        }

        public static void Fit(Text text, float size, float available)
        {
            text.fontSize = Mathf.RoundToInt(size);
            float wanted = text.preferredWidth;
            if (wanted > available && wanted > 0) text.fontSize = Mathf.Max(9, Mathf.FloorToInt(size * available / wanted));
        }

        /// <summary>Wrapped text; y is the first baseline. Returns the y of the baseline after the last line.</summary>
        public static float Paragraph(Transform parent, string value, float left, float y, float width, float size, Color color, bool center, bool heavy = false)
        {
            float line = size * 1.35f;
            RectTransform rt = Box("Paragraph", parent, left, y - size, width, line);
            Text text = NewText(rt, value, size, color, heavy, center ? TextAnchor.UpperCenter : TextAnchor.UpperLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = 1.35f / LineRatio;
            int lines = Mathf.Max(1, Mathf.RoundToInt(text.preferredHeight / line));
            rt.sizeDelta = new Vector2(width, lines * line + size * .4f);
            return y + lines * line;
        }

        // ---------- buttons ----------

        /// <summary>
        /// A pill button. A leading icon (white texture, tinted like the text) may precede the label; a trailing
        /// check mark in the label text is drawn as an icon because many system fonts lack that glyph.
        /// </summary>
        public static Button MakeButton(Transform parent, string label, float x, float y, float w, float h, bool primary, Action action, string icon = null, float size = 17, float radius = -1, bool white = false)
        {
            RectTransform rt = Box("Button", parent, x, y, w, h);
            Image background = rt.gameObject.AddComponent<Image>();
            Round(background, radius >= 0 ? radius : Mathf.Min(22, h / 2), round);
            background.color = primary ? Coral : white ? Color.white : Paper;
            Color ink = primary ? Color.white : Ink;
            label = label ?? "";
            bool check = label.EndsWith("✓", StringComparison.Ordinal);
            if (check) label = label.Substring(0, label.Length - 1).TrimEnd();

            float iconSize = Mathf.Min(h * .5f, size * 1.15f), gap = label.Length > 0 ? size * .35f : 0;
            float lead = icon != null ? iconSize + gap : 0, trail = check ? iconSize * .8f + size * .25f : 0;
            Text text = null;
            float textWidth = 0;
            if (label.Length > 0)
            {
                text = NewText(Box("Label", rt, 0, 0, w, h), label, size, ink, true, TextAnchor.MiddleCenter);
                Fit(text, size, w - 16 - lead - trail);
                textWidth = Mathf.Min(text.preferredWidth, w - 16 - lead - trail);
                text.rectTransform.anchoredPosition = new Vector2((lead - trail) / 2, 0);
            }
            float start = (w - (lead + textWidth + trail)) / 2;
            if (icon != null) Picture(rt, art.Get(icon), start + iconSize / 2, h / 2, iconSize, iconSize, icon == "GoldenLeaf" ? Color.white : ink);
            if (check) Picture(rt, art.Get("icon-check"), start + lead + textWidth + size * .25f + iconSize * .4f, h / 2, iconSize * .8f, iconSize * .8f, ink);

            background.raycastTarget = action != null;
            if (action != null)
            {
                Button button = rt.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                // A soft drop shadow lifts the button off the panel; the press animation needs a centred pivot.
                Shadow shadow = rt.gameObject.AddComponent<Shadow>();
                shadow.effectColor = Rgba(0x2E4A33, primary ? .28f : .16f);
                shadow.effectDistance = new Vector2(0, -2.5f);
                CenterPivot(rt);
                rt.gameObject.AddComponent<PressScale>();
                button.onClick.AddListener(() => action());
                return button;
            }
            return null;
        }
    }
}
