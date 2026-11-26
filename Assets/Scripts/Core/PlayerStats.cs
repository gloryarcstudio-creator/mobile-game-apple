using System;
using System.Collections.Generic;
using System.Globalization;

namespace PipHop.Core
{
    /// <summary>
    /// Lifetime numbers shown on the statistics screen that no other document keeps: close calls and the
    /// longest run of consecutive days. Totals of gates, leaves and runs live in <see cref="Achievements"/>.
    /// Nothing here pays leaves.
    /// </summary>
    public sealed class PlayerStats
    {
        private readonly IWalletStorage storage;
        private readonly object gate = new object();

        /// <summary>Gates passed with less than <see cref="GameEngine.CloseMargin"/> to spare, over all runs.</summary>
        public int CloseCalls { get; private set; }
        /// <summary>The longest streak of consecutive days ever reached.</summary>
        public int LongestDays { get; private set; }

        public PlayerStats(IWalletStorage storage)
        {
            this.storage = storage;
            try
            {
                string text = storage != null ? storage.Read() : null;
                if (!string.IsNullOrEmpty(text))
                {
                    Dictionary<string, object> j = MiniJson.ParseObject(text);
                    CloseCalls = Math.Max(0, (int)MiniJson.Num(j, "close", 0));
                    LongestDays = Math.Max(0, (int)MiniJson.Num(j, "days", 0));
                }
            }
            catch (Exception)
            {
                CloseCalls = 0;
                LongestDays = 0;
            }
        }

        /// <summary>Adds the close calls of a finished run.</summary>
        public void Report(int closeCalls)
        {
            if (closeCalls <= 0) return;
            lock (gate)
            {
                CloseCalls = (int)Math.Min(int.MaxValue, (long)CloseCalls + closeCalls);
                Save();
            }
        }

        /// <summary>Remembers the current day streak when it is the longest so far.</summary>
        public void NoteDays(int days)
        {
            if (days <= LongestDays) return;
            lock (gate)
            {
                LongestDays = days;
                Save();
            }
        }

        /// <summary>Average gates per run with one decimal, "0" when nothing was played.</summary>
        public static string Average(long gates, long runs)
        {
            if (runs <= 0 || gates <= 0) return "0";
            return (Math.Round(gates * 10.0 / runs) / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private void Save()
        {
            if (storage == null) return;
            try
            {
                storage.Write("{\"close\":" + CloseCalls.ToString(CultureInfo.InvariantCulture) + ",\"days\":" + LongestDays.ToString(CultureInfo.InvariantCulture) + "}", false);
            }
            catch (Exception) { }
        }
    }
}
