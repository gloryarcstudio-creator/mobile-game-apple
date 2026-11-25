using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PipHop.Core
{
    /// <summary>
    /// Three small goals that change every calendar day and pay leaves when reached. The day decides the goals
    /// (everybody gets the same set on the same date), progress is counted from finished attempts, and each goal
    /// pays exactly once. The document is separate from the wallet so that wallet-v1.json keeps the 1.7 format.
    /// </summary>
    public sealed class DailyGoals
    {
        /// <summary>Gates passed today; gates in one attempt; leaves caught today; attempts finished today.</summary>
        public const int Gates = 0, SingleRun = 1, Leaves = 2, Runs = 3;
        public const int Count = 3;

        public sealed class Goal
        {
            public int Kind, Target, Reward, Progress;
            public bool Paid;
            public bool Done { get { return Progress >= Target; } }
        }

        // Three difficulty steps per kind: target, reward.
        private static readonly int[][] Targets =
        {
            new[] { 40, 60, 80 },
            new[] { 15, 20, 30 },
            new[] { 10, 15, 20 },
            new[] { 5, 8, 10 }
        };
        private static readonly int[][] Rewards =
        {
            new[] { 15, 20, 25 },
            new[] { 15, 20, 30 },
            new[] { 10, 15, 20 },
            new[] { 10, 15, 20 }
        };

        private readonly IWalletStorage storage;
        private readonly object gate = new object();
        private int runScore, runLeaves;
        private bool runCounted;

        public int Day { get; private set; }
        public readonly Goal[] Goals = new Goal[Count];

        /// <summary>The day number of a local calendar date (days since 0001-01-01).</summary>
        public static int DayOf(DateTime localDate) { return (int)(localDate.Date.Ticks / TimeSpan.TicksPerDay); }

        public DailyGoals(IWalletStorage storage, int day)
        {
            this.storage = storage;
            bool loaded = false;
            try
            {
                string text = storage != null ? storage.Read() : null;
                if (!string.IsNullOrEmpty(text)) loaded = Load(MiniJson.ParseObject(text), day);
            }
            catch (Exception)
            {
                // Goals are a bonus: an unreadable file simply starts the day again.
            }
            if (!loaded) Roll(day);
        }

        private bool Load(Dictionary<string, object> j, int day)
        {
            if ((int)MiniJson.Num(j, "day", -1) != day) return false;
            List<object> list = MiniJson.Arr(j, "goals");
            if (list == null || list.Count != Count) return false;
            Goal[] expected = Plan(day);
            for (int i = 0; i < Count; i++)
            {
                Dictionary<string, object> g = list[i] as Dictionary<string, object>;
                if (g == null) return false;
                // Kind, target and reward always come from the plan of the day, never from the file.
                Goal goal = expected[i];
                goal.Progress = Math.Max(0, (int)MiniJson.Num(g, "progress", 0));
                goal.Paid = MiniJson.Flag(g, "paid", false);
                Goals[i] = goal;
            }
            Day = day;
            return true;
        }

        /// <summary>The goals of a day: three different kinds out of four, each at one of three difficulty steps.</summary>
        public static Goal[] Plan(int day)
        {
            ulong state = (ulong)day * 0x9E3779B97F4A7C15UL + 0x5851F42D4C957F2DUL;
            int skipped = (int)(Next(ref state) % 4);
            Goal[] goals = new Goal[Count];
            int at = 0;
            for (int kind = 0; kind < 4; kind++)
            {
                if (kind == skipped) continue;
                int step = (int)(Next(ref state) % 3);
                goals[at++] = new Goal { Kind = kind, Target = Targets[kind][step], Reward = Rewards[kind][step] };
            }
            return goals;
        }

        private static ulong Next(ref ulong state)
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private void Roll(int day)
        {
            Goal[] goals = Plan(day);
            for (int i = 0; i < Count; i++) Goals[i] = goals[i];
            Day = day;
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
        /// Call whenever an attempt ends, with its totals so far. A continued attempt ends twice; only the part
        /// flown since the previous call is added, and the attempt counts once. Returns the leaves to pay for
        /// goals reached by this call (0 when none).
        /// </summary>
        public int Report(int day, int score, int leaves)
        {
            lock (gate)
            {
                if (day != Day)
                {
                    Roll(day);
                    // The attempt started yesterday: what it had already reported does not count for today.
                }
                int gates = Math.Max(0, score - runScore), caught = Math.Max(0, leaves - runLeaves);
                runScore = Math.Max(runScore, score);
                runLeaves = Math.Max(runLeaves, leaves);
                int reward = 0;
                foreach (Goal goal in Goals)
                {
                    switch (goal.Kind)
                    {
                        case Gates: goal.Progress += gates; break;
                        case SingleRun: goal.Progress = Math.Max(goal.Progress, score); break;
                        case Leaves: goal.Progress += caught; break;
                        case Runs: if (!runCounted) goal.Progress++; break;
                    }
                    if (goal.Progress > goal.Target) goal.Progress = goal.Target;
                    if (goal.Done && !goal.Paid)
                    {
                        goal.Paid = true;
                        reward += goal.Reward;
                    }
                }
                runCounted = true;
                Save();
                return reward;
            }
        }

        /// <summary>Switches to a new day when the date changed while the app was open. True when it did.</summary>
        public bool Refresh(int day)
        {
            lock (gate)
            {
                if (day == Day) return false;
                Roll(day);
                Save();
                return true;
            }
        }

        public int Completed
        {
            get
            {
                int done = 0;
                foreach (Goal goal in Goals) if (goal.Done) done++;
                return done;
            }
        }

        /// <summary>
        /// The unfinished goal that is closest to completion (by share of its target; the earlier one on a
        /// tie), or null when every goal of the day is done.
        /// </summary>
        public Goal Nearest
        {
            get
            {
                lock (gate)
                {
                    Goal best = null;
                    foreach (Goal goal in Goals)
                    {
                        if (goal.Done) continue;
                        // Compare progress/target as cross products to stay in integers.
                        if (best == null || (long)goal.Progress * best.Target > (long)best.Progress * goal.Target) best = goal;
                    }
                    return best;
                }
            }
        }

        /// <summary>How many of today's goals have been paid.</summary>
        public int PaidCount
        {
            get
            {
                int count = 0;
                foreach (Goal goal in Goals) if (goal.Paid) count++;
                return count;
            }
        }

        private void Save()
        {
            if (storage == null) return;
            StringBuilder b = new StringBuilder(160);
            b.Append("{\"day\":").Append(Day.ToString(CultureInfo.InvariantCulture)).Append(",\"goals\":[");
            for (int i = 0; i < Count; i++)
            {
                if (i > 0) b.Append(',');
                b.Append("{\"kind\":").Append(Goals[i].Kind.ToString(CultureInfo.InvariantCulture));
                b.Append(",\"progress\":").Append(Goals[i].Progress.ToString(CultureInfo.InvariantCulture));
                b.Append(",\"paid\":").Append(Goals[i].Paid ? "true" : "false").Append('}');
            }
            b.Append("]}");
            try { storage.Write(b.ToString(), false); }
            catch (Exception) { }
        }
    }
}
