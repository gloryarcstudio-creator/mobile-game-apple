using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PipHop.Core
{
    /// <summary>
    /// Lifetime milestones in five tracks, each with rising steps that pay leaves once. The totals are counted
    /// from finished attempts and kept in their own document, so wallet-v1.json keeps the 1.7 format.
    /// </summary>
    public sealed class Achievements
    {
        /// <summary>Gates in total; best attempt; leaves caught in total; attempts in total; daily goals reached.</summary>
        public const int TotalGates = 0, BestRun = 1, TotalLeaves = 2, TotalRuns = 3, GoalsDone = 4;
        public const int Tracks = 5;

        private static readonly int[][] Steps =
        {
            new[] { 100, 500, 2000, 10000 },
            new[] { 10, 25, 50, 100, 200 },
            new[] { 50, 250, 1000 },
            new[] { 10, 50, 200 },
            new[] { 3, 15, 50 }
        };
        private static readonly int[][] Rewards =
        {
            new[] { 20, 40, 80, 150 },
            new[] { 10, 20, 40, 80, 150 },
            new[] { 20, 40, 80 },
            new[] { 10, 30, 60 },
            new[] { 20, 50, 100 }
        };
        private static readonly string[] Keys = { "gates", "best", "leaves", "runs", "goals" };

        private readonly IWalletStorage storage;
        private readonly object gate = new object();
        private readonly long[] values = new long[Tracks];
        private readonly int[] paid = new int[Tracks];
        private int runScore, runLeaves;
        private bool runCounted;

        /// <param name="knownBest">The record stored in the wallet, so that a player of 1.7 keeps it here too.</param>
        public Achievements(IWalletStorage storage, int knownBest)
        {
            this.storage = storage;
            try
            {
                string text = storage != null ? storage.Read() : null;
                if (!string.IsNullOrEmpty(text))
                {
                    Dictionary<string, object> j = MiniJson.ParseObject(text);
                    List<object> steps = MiniJson.Arr(j, "paid");
                    for (int track = 0; track < Tracks; track++)
                    {
                        values[track] = Math.Max(0, (long)MiniJson.Num(j, Keys[track], 0));
                        if (steps != null && track < steps.Count && steps[track] is double)
                            paid[track] = (int)Math.Min(Steps[track].Length, Math.Max(0, (double)steps[track]));
                    }
                }
            }
            catch (Exception)
            {
                // Milestones are a bonus: an unreadable file starts the count again.
                Array.Clear(values, 0, Tracks);
                Array.Clear(paid, 0, Tracks);
            }
            if (knownBest > values[BestRun]) values[BestRun] = knownBest;
        }

        public static int StepCount(int track) { return Steps[track].Length; }
        /// <summary>The total a step of a track asks for (step is 1-based).</summary>
        public static int StepTarget(int track, int step) { return Steps[track][step - 1]; }
        public static int TotalSteps
        {
            get
            {
                int total = 0;
                foreach (int[] steps in Steps) total += steps.Length;
                return total;
            }
        }

        public long Value(int track) { return values[track]; }
        /// <summary>How many steps of the track have been paid.</summary>
        public int Paid(int track) { return paid[track]; }
        /// <summary>The next unpaid step of the track, or 0 when the track is finished.</summary>
        public int NextTarget(int track) { return paid[track] < Steps[track].Length ? Steps[track][paid[track]] : 0; }
        public int NextReward(int track) { return paid[track] < Steps[track].Length ? Rewards[track][paid[track]] : 0; }

        public int Earned
        {
            get
            {
                int total = 0;
                for (int track = 0; track < Tracks; track++) total += paid[track];
                return total;
            }
        }

        /// <summary>Call when an attempt starts.</summary>
        public void BeginRun()
        {
            lock (gate)
            {
                runScore = 0;
                runLeaves = 0;
                runCounted = false;
            }
        }

        /// <summary>
        /// Call whenever an attempt ends, with its totals so far and the number of daily goals this call's
        /// attempt has just completed. A continued attempt ends twice; only the new part is added and the
        /// attempt counts once. Returns the leaves to pay for steps reached by this call (0 when none).
        /// </summary>
        public int Report(int score, int leaves, int goalsCompleted)
        {
            lock (gate)
            {
                values[TotalGates] += Math.Max(0, score - runScore);
                values[TotalLeaves] += Math.Max(0, leaves - runLeaves);
                if (!runCounted) values[TotalRuns]++;
                if (score > values[BestRun]) values[BestRun] = score;
                values[GoalsDone] += Math.Max(0, goalsCompleted);
                runScore = Math.Max(runScore, score);
                runLeaves = Math.Max(runLeaves, leaves);
                runCounted = true;
                int reward = Settle();
                Save();
                return reward;
            }
        }

        /// <summary>Pays every step that the totals already cover (also right after an update from 1.7).</summary>
        public int Claim()
        {
            lock (gate)
            {
                int reward = Settle();
                if (reward > 0) Save();
                return reward;
            }
        }

        private int Settle()
        {
            int reward = 0;
            for (int track = 0; track < Tracks; track++)
                while (paid[track] < Steps[track].Length && values[track] >= Steps[track][paid[track]])
                    reward += Rewards[track][paid[track]++];
            return reward;
        }

        private void Save()
        {
            if (storage == null) return;
            StringBuilder b = new StringBuilder(160);
            b.Append('{');
            for (int track = 0; track < Tracks; track++)
                b.Append('"').Append(Keys[track]).Append("\":").Append(values[track].ToString(CultureInfo.InvariantCulture)).Append(',');
            b.Append("\"paid\":[");
            for (int track = 0; track < Tracks; track++)
            {
                if (track > 0) b.Append(',');
                b.Append(paid[track].ToString(CultureInfo.InvariantCulture));
            }
            b.Append("]}");
            try { storage.Write(b.ToString(), false); }
            catch (Exception) { }
        }
    }
}
