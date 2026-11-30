using System;
using System.Collections.Generic;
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
        // Ink is the dark brown of the plate outlines; Smoke is the marker colour of the dark translucent chip.
        public static readonly Color Ink = Rgb(0x3A2414), Paper = Rgb(0xFFFAED), Coral = Rgb(0xF0433D), Smoke = new Color(.2f, .12f, .06f, .8f);

        /// <summary>Body text font and the heavier face used for titles, numbers and buttons.</summary>
        public static Font Font, HeavyFont;
        /// <summary>True when the heavy face is a separate font file rather than a synthesized bold.</summary>
        private static bool heavyIsFace;
        /// <summary>Line height of the font divided by its size, used to reproduce the original 1.35 line spacing.</summary>
        public static float LineRatio = 1.15f;

        private static Sprite round, ring;
        private static ArtStore art;

        /// <summary>
        /// A 9-slice plate from tools/art/render.js: a 64px-cornered body with a baked shadow and a bottom lip.
        /// The picture is larger than the body, so the image rectangle is inflated around the logical one.
        /// </summary>
        private sealed class Skin
        {
            public Sprite Sprite;
            public float Lip;
        }

        private const float SkinSide = 24, SkinTop = 20, SkinBelow = 30, SkinFoot = 24;
        private static readonly Dictionary<string, Skin> buttons = new Dictionary<string, Skin>();
        private static Skin paper, card, chip;

        /// <param name="bundledFont">False keeps the system font (languages the bundled font has no glyphs for).</param>
        public static void Init(ArtStore store, bool bundledFont = true)
        {
            art = store;
            Font = HeavyFont = null;
            heavyIsFace = false;
            if (bundledFont)
            {
                Font = Resources.Load<Font>("Fonts/Nunito-Bold");
                HeavyFont = Resources.Load<Font>("Fonts/Nunito-Black");
                heavyIsFace = Font != null && HeavyFont != null;
            }
            if (!heavyIsFace) Font = HeavyFont = LoadFont();
            buttons.Clear();
            foreach (string tone in new[] { "green", "yellow", "blue", "red", "cream", "mint" })
                buttons[tone] = LoadSkin("ui-btn-" + tone, SkinFoot);
            paper = LoadSkin("ui-panel", SkinFoot);
            card = LoadSkin("ui-card", SkinFoot);
            chip = LoadSkin("ui-chip", SkinFoot);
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

        private static Skin LoadSkin(string name, float lip)
        {
            Texture2D texture = art.Get(name);
            if (texture == null) return null;
            Skin skin = new Skin();
            skin.Lip = lip;
            // Borders are left, bottom, right, top.
            skin.Sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect,
                new Vector4(SkinSide + 64, 64 + lip + SkinBelow, SkinSide + 64, SkinTop + 64));
            return skin;
        }

        /// <summary>Lays a plate image out so that its body covers the logical rectangle (x, y, w, h).</summary>
        private static void PlaceSkin(Image image, Skin skin, float x, float y, float w, float h, float radius)
        {
            radius = Mathf.Clamp(radius, 1, Mathf.Min(w, h) / 2);
            float k = radius / 64f;
            Place(image.rectTransform, x - SkinSide * k, y - SkinTop * k, w + 2 * SkinSide * k, h + (SkinTop + skin.Lip + SkinBelow) * k);
            image.sprite = skin.Sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 64f / radius;
            image.color = Color.white;
        }

        private static Skin PanelSkin(Color color, float radius)
        {
            if (radius <= 0) return null;
            if (color == Paper) return paper;
            if (color == Color.white) return card;
            if (color == Smoke) return chip;
            return null;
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

        /// <summary>
        /// A rounded panel. Paper and white panels get the plate look (soft shadow, lighter rim, bottom lip);
        /// any other colour is a flat tinted shape. Resize one afterwards with <see cref="ResizePanel"/>.
        /// </summary>
        public static Image Panel(Transform parent, float x, float y, float w, float h, Color color, float radius)
        {
            Image image = Box("Panel", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            Skin skin = PanelSkin(color, radius);
            if (skin != null)
            {
                PlaceSkin(image, skin, x, y, w, h, radius);
                return image;
            }
            Round(image, radius, round);
            image.color = color;
            return image;
        }

        /// <summary>Moves and resizes a panel made by <see cref="Panel"/> with the same colour and radius.</summary>
        public static void ResizePanel(Image panel, float x, float y, float w, float h, Color color, float radius)
        {
            Skin skin = PanelSkin(color, radius);
            if (skin != null) PlaceSkin(panel, skin, x, y, w, h, radius);
            else Place(panel.rectTransform, x, y, w, h);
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
            text.font = heavy ? HeavyFont : Font;
            text.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
            text.fontStyle = heavy && !heavyIsFace ? FontStyle.Bold : FontStyle.Normal;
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
        public static Button MakeButton(Transform parent, string label, float x, float y, float w, float h, bool primary, Action action, string icon = null, float size = 17, float radius = -1, bool white = false, bool bare = false, string tone = null)
        {
            RectTransform rt = Box("Button", parent, x, y, w, h);
            label = label ?? "";
            bool check = label.EndsWith("✓", StringComparison.Ordinal);
            if (check) label = label.Substring(0, label.Length - 1).TrimEnd();
            if (radius < 0) radius = Mathf.Min(22, h / 2);

            // Tones: green for the main action, mint for "already chosen", cream for neutral rows; yellow, blue
            // and red are picked by the caller. A bare button has no plate of its own (a segment of a track).
            if (tone == null) tone = primary ? "green" : check ? "mint" : "cream";
            Skin skin;
            buttons.TryGetValue(tone, out skin);
            Image background = Box("Plate", rt, 0, 0, w, h).gameObject.AddComponent<Image>();
            if (bare) background.color = Color.clear;
            else if (skin != null) PlaceSkin(background, skin, 0, 0, w, h, radius);
            else
            {
                Round(background, radius, round);
                background.color = primary ? Coral : white ? Color.white : Paper;
            }
            bool bright = !bare && (tone == "green" || tone == "blue" || tone == "red");
            Color ink = bright ? Color.white : tone == "yellow" && !bare ? Rgb(0x5A2E0A) : Ink;

            float iconSize = Mathf.Min(h * .5f, size * 1.15f), gap = label.Length > 0 ? size * .35f : 0;
            float lead = icon != null ? iconSize + gap : 0, trail = check ? iconSize * .8f + size * .25f : 0;
            // The plate's inner shade takes the bottom of the body, so the content sits a little higher.
            float lift = bare ? 0 : radius * .1f;
            Text text = null;
            float textWidth = 0;
            if (label.Length > 0)
            {
                text = NewText(Box("Label", rt, 0, 0, w, h), label, size, ink, true, TextAnchor.MiddleCenter);
                Fit(text, size, w - 16 - lead - trail);
                textWidth = Mathf.Min(text.preferredWidth, w - 16 - lead - trail);
                text.rectTransform.anchoredPosition = new Vector2((lead - trail) / 2, lift);
                if (bright) Stroke(text, tone == "green" ? Rgb(0x2B6B12) : tone == "blue" ? Rgb(0x1B5E9E) : Rgb(0x8E1D22), Mathf.Max(1, text.fontSize * .075f), 0);
            }
            float start = (w - (lead + textWidth + trail)) / 2;
            if (icon != null) Picture(rt, art.Get(icon), start + iconSize / 2, h / 2 - lift, iconSize, iconSize, icon == "GoldenLeaf" ? Color.white : ink);
            if (check) Picture(rt, art.Get("icon-check"), start + lead + textWidth + size * .25f + iconSize * .4f, h / 2 - lift, iconSize * .8f, iconSize * .8f, ink);

            background.raycastTarget = action != null;
            if (action != null)
            {
                Button button = rt.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => action());
                CenterPivot(rt);
                rt.gameObject.AddComponent<PressScale>();
                return button;
            }
            return null;
        }

        /// <summary>A solid outline around text, optionally with a hard drop below it.</summary>
        public static void Stroke(Text text, Color color, float width, float drop)
        {
            TextStroke stroke = text.gameObject.AddComponent<TextStroke>();
            stroke.Color = color;
            stroke.Width = width;
            stroke.Drop = drop;
        }
    }
}
