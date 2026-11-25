using System;
using System.Collections.Generic;
using System.Globalization;

namespace PipHop.Core
{
    /// <summary>
    /// A small gift of leaves for the first visit of each calendar day, growing over a week of consecutive
    /// days and staying at the top step after that. A missed day starts again from the first step.
    /// </summary>
    public sealed class DayStreak
    {
        private static readonly int[] Gifts = { 5, 10, 15, 20, 25, 30, 40 };

        private readonly IWalletStorage storage;
        private readonly object gate = new object();

        /// <summary>The day number of the last rewarded visit (see <see cref="DailyGoals.DayOf"/>), or 0.</summary>
        public int LastDay { get; private set; }
        /// <summary>Consecutive days including the last rewarded one.</summary>
        public int Days { get; private set; }

        public DayStreak(IWalletStorage storage)
        {
            this.storage = storage;
            try
            {
                string text = storage != null ? storage.Read() : null;
                if (!string.IsNullOrEmpty(text))
                {
                    Dictionary<string, object> j = MiniJson.ParseObject(text);
                    LastDay = Math.Max(0, (int)MiniJson.Num(j, "day", 0));
                    Days = Math.Max(0, (int)MiniJson.Num(j, "days", 0));
                }
            }
            catch (Exception)
            {
                LastDay = 0;
                Days = 0;
            }
        }

        /// <summary>The gift for the n-th consecutive day (1-based).</summary>
        public static int Gift(int days) { return days < 1 ? 0 : Gifts[Math.Min(days, Gifts.Length) - 1]; }

        /// <summary>
        /// Registers a visit. Returns the leaves to give, or 0 when today was already rewarded. A date earlier
        /// than the last rewarded one (the device clock was moved back) gives nothing and changes nothing.
        /// </summary>
        public int Visit(int day)
        {
            lock (gate)
            {
                if (day <= LastDay) return 0;
                Days = day == LastDay + 1 && Days > 0 ? Days + 1 : 1;
                LastDay = day;
                if (storage != null)
                {
                    try
                    {
                        storage.Write("{\"day\":" + LastDay.ToString(CultureInfo.InvariantCulture) + ",\"days\":" + Days.ToString(CultureInfo.InvariantCulture) + "}", false);
                    }
                    catch (Exception) { }
                }
                return Gift(Days);
            }
        }
    }
}
