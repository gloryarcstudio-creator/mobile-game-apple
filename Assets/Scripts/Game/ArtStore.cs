using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PipHop
{
    /// <summary>
    /// Textures from Resources/Art. Small sprites load on first use; the fourteen world paintings load
    /// asynchronously and only a handful stay in memory.
    /// </summary>
    public sealed class ArtStore
    {
        private const int WorldsKept = 5;

        private readonly MonoBehaviour host;
        private readonly Action changed;
        private readonly Dictionary<string, Texture2D> sprites = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Texture2D> worlds = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> loading = new HashSet<string>();
        private readonly HashSet<string> pinned = new HashSet<string>();

        public ArtStore(MonoBehaviour host, Action changed)
        {
            this.host = host;
            this.changed = changed;
        }

        /// <summary>A sprite by file name without extension (for example "Apple" or "hat-crown"); null when missing.</summary>
        public Texture2D Get(string name)
        {
            if (name == null) return null;
            Texture2D texture;
            if (sprites.TryGetValue(name, out texture)) return texture;
            texture = Resources.Load<Texture2D>("Art/" + name);
            if (texture != null)
            {
                bool tiles = name.StartsWith("LogBody", StringComparison.Ordinal) || (name.StartsWith("tile-", StringComparison.Ordinal) && name.Contains("-body-"));
                texture.wrapModeU = TextureWrapMode.Clamp;
                texture.wrapModeV = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
            }
            else Debug.LogWarning("PipHop: missing art " + name);
            sprites[name] = texture;
            return texture;
        }

        /// <summary>The obstacle texture of a non-orchard world; variant parity selects the mirrored drawing.</summary>
        public Texture2D Tile(string world, bool cap, int variant)
        {
            return Get("tile-" + world + (cap ? "-cap-" : "-body-") + (variant % 2 == 0 ? "0" : "1"));
        }

        /// <summary>A loaded world painting, or null while it is not in memory (call Request first).</summary>
        public Texture2D World(string name)
        {
            Texture2D texture;
            return name != null && worlds.TryGetValue(name, out texture) ? texture : null;
        }

        public void Request(string name)
        {
            if (name == null || worlds.ContainsKey(name) || loading.Contains(name)) return;
            loading.Add(name);
            host.StartCoroutine(Load(name));
        }

        private IEnumerator Load(string name)
        {
            ResourceRequest request = Resources.LoadAsync<Texture2D>("Art/world-" + name);
            yield return request;
            loading.Remove(name);
            Texture2D texture = request.asset as Texture2D;
            if (texture == null)
            {
                Debug.LogWarning("PipHop: missing world painting " + name);
                yield break;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            worlds[name] = texture;
            Trim();
            changed();
        }

        /// <summary>Worlds that are on screen or about to be; these are never unloaded.</summary>
        public void Pin(string a, string b, string c, string d, string e)
        {
            pinned.Clear();
            if (a != null) pinned.Add(a);
            if (b != null) pinned.Add(b);
            if (c != null) pinned.Add(c);
            if (d != null) pinned.Add(d);
            if (e != null) pinned.Add(e);
        }

        private void Trim()
        {
            if (worlds.Count <= WorldsKept) return;
            List<string> spare = new List<string>();
            foreach (string name in worlds.Keys)
                if (!pinned.Contains(name)) spare.Add(name);
            for (int i = 0; i < spare.Count && worlds.Count > WorldsKept; i++)
            {
                Resources.UnloadAsset(worlds[spare[i]]);
                worlds.Remove(spare[i]);
            }
        }

        public void PreloadCosmetics()
        {
            foreach (Core.Catalog.Item item in Core.Catalog.Items)
                if (!item.Id.StartsWith("weather-", StringComparison.Ordinal)) Get(item.Id);
        }
    }
}
