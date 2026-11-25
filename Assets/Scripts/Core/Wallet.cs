using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PipHop.Core
{
    /// <summary>Where the wallet document lives. Implementations must replace the file atomically.</summary>
    public interface IWalletStorage
    {
        /// <summary>The stored document, or null when nothing has been saved yet. Throws when unreadable.</summary>
        string Read();

        /// <summary>
        /// Stores a snapshot. With wait=true the call returns only after the data is durable and throws on failure;
        /// with wait=false the write may be queued, and a later snapshot always wins over an earlier one.
        /// </summary>
        void Write(string json, bool wait);

        /// <summary>True after a queued write failed.</summary>
        bool Faulted { get; }
    }

    /// <summary>
    /// The balance, wardrobe, settings and delivered purchase tokens are one durable document
    /// (same fields as Android wallet-v1.json). Paid deliveries are stored before they are acknowledged.
    /// </summary>
    public sealed class Wallet
    {
        public int Balance = 30, Best;
        public bool Sound = true, Haptics = true, ReducedMotion;
        public string LastWorld, LastMenuWorld;
        public readonly HashSet<string> Owned = new HashSet<string>();
        public readonly HashSet<string> Entitlements = new HashSet<string>();
        public readonly HashSet<string> Delivered = new HashSet<string>();
        public readonly Dictionary<string, string> Equipped = new Dictionary<string, string>();

        private readonly IWalletStorage storage;
        private readonly object gate = new object();
        private bool healthy = true;

        /// <summary>False when the stored wallet could not be read or written; paid delivery is then refused.</summary>
        public bool StorageHealthy { get { return healthy && !storage.Faulted; } }

        /// <summary>The reason the wallet was marked unhealthy while loading, for logs.</summary>
        public string LoadError { get; private set; }

        public Wallet(IWalletStorage storage)
        {
            this.storage = storage;
            try
            {
                string text = storage.Read();
                if (text == null) return;
                Dictionary<string, object> j = MiniJson.ParseObject(text);
                object balance;
                if (!j.TryGetValue("balance", out balance) || !(balance is double)) throw new FormatException("Missing balance");
                Balance = (int)(double)balance;
                Best = (int)MiniJson.Num(j, "best", 0);
                Sound = MiniJson.Flag(j, "sound", true);
                Haptics = MiniJson.Flag(j, "haptics", true);
                ReducedMotion = MiniJson.Flag(j, "reducedMotion", false);
                LastWorld = MiniJson.Str(j, "lastWorld", null);
                LastMenuWorld = MiniJson.Str(j, "lastMenuWorld", null);
                ReadSet(j, "owned", Owned);
                ReadSet(j, "entitlements", Entitlements);
                ReadSet(j, "delivered", Delivered);
                Dictionary<string, object> equipped = MiniJson.Obj(j, "equipped");
                if (equipped != null)
                    foreach (KeyValuePair<string, object> pair in equipped)
                    {
                        if (!(pair.Value is string)) throw new FormatException("Invalid equipped item");
                        Equipped[pair.Key] = (string)pair.Value;
                    }
                if (Balance < 0) throw new FormatException("Invalid balance");
            }
            catch (Exception e)
            {
                healthy = false;
                LoadError = e.Message;
            }
        }

        private static void ReadSet(Dictionary<string, object> j, string key, HashSet<string> target)
        {
            List<object> list = MiniJson.Arr(j, key);
            if (list == null) return;
            foreach (object value in list)
            {
                if (!(value is string)) throw new FormatException("Invalid entry in " + key);
                target.Add((string)value);
            }
        }

        private string Snapshot()
        {
            StringBuilder b = new StringBuilder(512);
            b.Append("{\"balance\":").Append(Balance.ToString(CultureInfo.InvariantCulture));
            b.Append(",\"best\":").Append(Best.ToString(CultureInfo.InvariantCulture));
            b.Append(",\"sound\":").Append(Sound ? "true" : "false");
            b.Append(",\"haptics\":").Append(Haptics ? "true" : "false");
            b.Append(",\"reducedMotion\":").Append(ReducedMotion ? "true" : "false");
            if (LastWorld != null) { b.Append(",\"lastWorld\":"); MiniJson.AppendQuoted(b, LastWorld); }
            if (LastMenuWorld != null) { b.Append(",\"lastMenuWorld\":"); MiniJson.AppendQuoted(b, LastMenuWorld); }
            AppendSet(b, "owned", Owned);
            AppendSet(b, "entitlements", Entitlements);
            AppendSet(b, "delivered", Delivered);
            b.Append(",\"equipped\":{");
            bool first = true;
            foreach (KeyValuePair<string, string> pair in Equipped)
            {
                if (!first) b.Append(',');
                first = false;
                MiniJson.AppendQuoted(b, pair.Key);
                b.Append(':');
                MiniJson.AppendQuoted(b, pair.Value);
            }
            b.Append("}}");
            return b.ToString();
        }

        private static void AppendSet(StringBuilder b, string key, HashSet<string> values)
        {
            b.Append(",\"").Append(key).Append("\":[");
            bool first = true;
            foreach (string value in values)
            {
                if (!first) b.Append(',');
                first = false;
                MiniJson.AppendQuoted(b, value);
            }
            b.Append(']');
        }

        /// <summary>Queues an ordinary save (settings, earned leaves, wardrobe).</summary>
        public void Save()
        {
            lock (gate)
            {
                if (!StorageHealthy) return;
                try { storage.Write(Snapshot(), false); }
                catch (Exception) { healthy = false; }
            }
        }

        /// <summary>
        /// Credits a consumable leaf pack exactly once per purchase token. Returns true when the leaves are
        /// durably stored (or were already delivered for this token); only then may the purchase be consumed.
        /// </summary>
        public bool Deliver(string product, string token, int quantity)
        {
            lock (gate)
            {
                int amount = Catalog.LeavesFor(product);
                if (amount == 0 || string.IsNullOrEmpty(token) || quantity < 1 || quantity > 10 || !StorageHealthy) return false;
                if (Delivered.Contains(token)) return true;
                long credit = (long)amount * quantity;
                if (Balance + credit > int.MaxValue) return false;
                int before = Balance;
                Balance += (int)credit;
                Delivered.Add(token);
                try
                {
                    storage.Write(Snapshot(), true);
                    return true;
                }
                catch (Exception)
                {
                    Balance = before;
                    Delivered.Remove(token);
                    healthy = false;
                    return false;
                }
            }
        }

        /// <summary>Stores a non-consumable entitlement (No Ads, Winter, Stars) durably.</summary>
        public bool GrantPermanent(string id)
        {
            lock (gate)
            {
                if (!Catalog.IsPermanent(id) || !StorageHealthy) return false;
                bool existed = Entitlements.Contains(id);
                Entitlements.Add(id);
                try
                {
                    storage.Write(Snapshot(), true);
                    return true;
                }
                catch (Exception)
                {
                    if (!existed) Entitlements.Remove(id);
                    healthy = false;
                    return false;
                }
            }
        }

        /// <summary>Replaces the permanent entitlements with what the store currently reports (restore).</summary>
        public void ReplaceEntitlements(IEnumerable<string> active)
        {
            lock (gate)
            {
                Entitlements.Clear();
                foreach (string id in active)
                    if (Catalog.IsPermanent(id)) Entitlements.Add(id);
            }
            Save();
        }

        public bool Owns(Catalog.Item item)
        {
            if (item.IsReward) return Owned.Contains(item.Id);
            return item.Product == null ? (item.Price == 0 || Owned.Contains(item.Id)) : Entitlements.Contains(item.Product);
        }

        /// <summary>The equipped item of a category, or null when nothing (owned) is equipped.</summary>
        public string Selected(string category)
        {
            string id;
            if (!Equipped.TryGetValue(category, out id)) return null;
            Catalog.Item item = Catalog.Find(id);
            return item != null && Owns(item) ? id : null;
        }

        /// <summary>
        /// Gives every reward item whose achievement steps are reached and returns the newly unlocked ones.
        /// Unlocked items are only added to the wardrobe; nothing is equipped for the player.
        /// </summary>
        public List<Catalog.Item> GrantRewards(Achievements achievements)
        {
            List<Catalog.Item> unlocked = new List<Catalog.Item>();
            if (achievements == null || !StorageHealthy) return unlocked;
            foreach (Catalog.Item item in Catalog.Items)
                if (item.IsReward && !Owned.Contains(item.Id) && achievements.Paid(item.RewardTrack) >= item.RewardSteps)
                {
                    Owned.Add(item.Id);
                    unlocked.Add(item);
                }
            if (unlocked.Count > 0) Save();
            return unlocked;
        }

        public bool Buy(Catalog.Item item)
        {
            if (!StorageHealthy || item == null || item.Product != null) return false;
            if (item.IsReward && !Owns(item)) return false; // earned, never bought
            if (Owns(item))
            {
                Equipped[item.Category] = item.Id;
                Save();
                return true;
            }
            if (Balance < item.Price) return false;
            Balance -= item.Price;
            Owned.Add(item.Id);
            Equipped[item.Category] = item.Id;
            Save();
            return true;
        }

        public bool BuyCollection(Catalog.Collection group)
        {
            lock (gate)
            {
                int cost = group.Cost(Owned);
                if (!StorageHealthy || cost <= 0 || Balance < cost) return false;
                Balance -= cost;
                foreach (string id in group.Ids)
                {
                    Catalog.Item item = Catalog.Find(id);
                    Owned.Add(id);
                    Equipped[item.Category] = id;
                }
            }
            Save();
            return true;
        }

        public void EquipCollection(Catalog.Collection group)
        {
            foreach (string id in group.Ids)
            {
                Catalog.Item item = Catalog.Find(id);
                if (Owns(item)) Equipped[item.Category] = id;
            }
            Save();
        }

        public void Unequip(string category)
        {
            Equipped.Remove(category);
            Save();
        }

        public void Equip(Catalog.Item item)
        {
            Equipped[item.Category] = item.Id;
            Save();
        }

        public void Earn(int count)
        {
            if (count > 0 && Balance <= int.MaxValue - count)
            {
                Balance += count;
                Save();
            }
        }

        public bool NoAds() { return Entitlements.Contains(Catalog.NoAds); }
    }
}
