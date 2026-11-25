using System.Collections.Generic;
using PipHop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// Logs, golden leaves and Pip during a run. Children are placed in game space: origin at the bottom-left
    /// corner of the screen, y up, 390 units wide. Port of GameView.drawFlight / drawLog.
    /// </summary>
    public sealed class FlightView : MonoBehaviour
    {
        private sealed class LogView
        {
            public RawImage Body, Cap, Twig;
        }

        private sealed class GateView
        {
            public GameObject Root;
            public LogView Lower, Upper;
            public RawImage Leaf;
        }

        private readonly List<GateView> gates = new List<GateView>();
        private ArtStore art;
        private RectTransform gateRoot, pipRoot;
        private PipView pip;
        private string lookApple, lookHat, lookTrail, lookWings, tileWorld;
        private bool dressed;
        private readonly Texture2D[] bodyTiles = new Texture2D[2], capTiles = new Texture2D[2];

        public static FlightView Create(Transform parent, ArtStore art)
        {
            RectTransform rt = Ui.Stretch("Flight", parent);
            rt.gameObject.AddComponent<Canvas>();
            FlightView view = rt.gameObject.AddComponent<FlightView>();
            view.art = art;
            view.gateRoot = Ui.Stretch("Gates", rt);
            view.pipRoot = Ui.World("Pip", rt);
            view.pipRoot.sizeDelta = Vector2.zero;
            view.pip = PipView.Create(view.pipRoot, art);
            return view;
        }

        private RawImage Part(Transform parent, string name, bool body)
        {
            RectTransform rt = Ui.World(name, parent);
            if (body) rt.pivot = Vector2.zero;
            RawImage image = rt.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        private LogView MakeLog(Transform parent, string name)
        {
            LogView log = new LogView();
            log.Body = Part(parent, name + "Body", true);
            log.Cap = Part(parent, name + "Cap", false);
            log.Twig = Part(parent, name + "Twig", false);
            return log;
        }

        private GateView MakeGate()
        {
            GateView gate = new GateView();
            RectTransform root = Ui.Stretch("Gate", gateRoot);
            gate.Root = root.gameObject;
            gate.Lower = MakeLog(root, "Lower");
            gate.Upper = MakeLog(root, "Upper");
            gate.Leaf = Part(root, "Leaf", false);
            gate.Leaf.texture = art.Get("GoldenLeaf");
            gate.Leaf.rectTransform.sizeDelta = new Vector2(25, 26);
            return gate;
        }

        public void Render(GameEngine engine, Wallet wallet, float height, bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible) return;
            float distance = (float)engine.VisibleDistance();
            string biome = engine.World();
            if (biome != tileWorld)
            {
                tileWorld = biome;
                for (int v = 0; v < 2; v++)
                {
                    bodyTiles[v] = biome == "orchard" ? art.Get(v == 0 ? "LogBody" : "LogBodyAlternate") : art.Tile(biome, false, v);
                    capTiles[v] = biome == "orchard" ? art.Get("LogCut") : art.Tile(biome, true, v);
                }
            }
            while (gates.Count < engine.Gates.Count) gates.Add(MakeGate());
            for (int i = 0; i < gates.Count; i++)
            {
                GateView view = gates[i];
                bool used = i < engine.Gates.Count;
                if (view.Root.activeSelf != used) view.Root.SetActive(used);
                if (!used) continue;
                GameEngine.Gate g = engine.Gates[i];
                float x = (float)g.WorldX - distance;
                DrawLog(view.Lower, biome, x, 0, (float)g.Bottom, false, g.Variant);
                DrawLog(view.Upper, biome, x, (float)g.Top, height, true, g.Variant + 2);
                if (view.Leaf.enabled == g.Collected) view.Leaf.enabled = !g.Collected;
                view.Leaf.rectTransform.anchoredPosition = new Vector2(x + 40, (float)g.LeafY);
            }

            string apple = wallet.Selected(Catalog.Categories[Catalog.Apples]), hat = wallet.Selected(Catalog.Categories[Catalog.Hats]);
            string trail = wallet.Selected(Catalog.Categories[Catalog.Trails]), wings = wallet.Selected(Catalog.Categories[Catalog.Wings]);
            if (!dressed || apple != lookApple || hat != lookHat || trail != lookTrail || wings != lookWings)
            {
                dressed = true;
                lookApple = apple;
                lookHat = hat;
                lookTrail = trail;
                lookWings = wings;
                pip.Dress(art, 50, apple, hat, trail, wings, true);
            }
            pipRoot.anchoredPosition = new Vector2((float)GameEngine.PipX, (float)engine.VisibleY());
        }

        private void DrawLog(LogView log, string biome, float x, float low, float high, bool upper, int variant)
        {
            RectTransform body = log.Body.rectTransform, cap = log.Cap.rectTransform;
            if (biome != "orchard")
            {
                // The cap is at most 48 units tall; the body tile repeats every 128 units below (or above) it.
                float capHeight = Mathf.Min(48, high - low), bodyLow = low + (upper ? capHeight : 0), bodyHigh = high - (upper ? 0 : capHeight);
                SetBody(log.Body, bodyTiles[variant % 2], x, bodyLow, bodyHigh, variant * 27f);
                log.Cap.texture = capTiles[variant % 2];
                cap.anchoredPosition = new Vector2(x + 40, upper ? low + capHeight / 2 : high - capHeight / 2);
                cap.sizeDelta = new Vector2(80, capHeight);
                cap.localScale = new Vector3(1, upper ? -1 : 1, 1);
                if (log.Twig.enabled) log.Twig.enabled = false;
                return;
            }
            float cut = upper ? low + 12 : high - 12;
            float barkLow = upper ? low + 12 : low - 10, barkHigh = upper ? high : high - 12;
            SetBody(log.Body, bodyTiles[variant % 2], x, barkLow, barkHigh, barkLow - low + (variant % 4) * 27f);
            log.Cap.texture = capTiles[0];
            cap.anchoredPosition = new Vector2(x + 40, cut);
            cap.sizeDelta = new Vector2(80, 24);
            cap.localScale = new Vector3(1, upper ? -1 : 1, 1);
            bool twig = high - low > 110;
            if (log.Twig.enabled != twig) log.Twig.enabled = twig;
            if (!twig) return;
            bool mirrored = variant % 4 >= 2;
            RectTransform t = log.Twig.rectTransform;
            if (log.Twig.texture == null) log.Twig.texture = art.Get("Twig");
            t.anchoredPosition = new Vector2(mirrored ? x + 74 : x + 6, upper ? low + 74 + (variant % 4) * 10 : high - 74 - (variant % 4) * 10);
            t.sizeDelta = new Vector2(32, 35);
            t.localScale = new Vector3(mirrored ? -1 : 1, 1, 1);
        }

        /// <summary>An 80-unit-wide strip from y=low to y=high showing a 128-unit tile that repeats vertically.</summary>
        private static void SetBody(RawImage image, Texture texture, float x, float low, float high, float offset)
        {
            float length = high - low;
            bool visible = length > 0 && texture != null;
            if (image.enabled != visible) image.enabled = visible;
            if (!visible) return;
            image.texture = texture;
            image.rectTransform.anchoredPosition = new Vector2(x, low);
            image.rectTransform.sizeDelta = new Vector2(80, length);
            image.uvRect = new Rect(0, Mathf.Repeat(offset, 128) / 128f, 1, length / 128f);
        }
    }
}
