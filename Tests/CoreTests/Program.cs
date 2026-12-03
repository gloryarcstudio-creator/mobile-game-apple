using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using PipHop.Core;

namespace PipHop.CoreTests
{
    /// <summary>
    /// Dependency-free test runner. Each test mirrors a test of the Android 1.7 project (PortParityTests,
    /// EngineTests, WalletTests) or replays a fixture produced by the Java engine (tools/parity/Trace.java).
    /// </summary>
    public static class Program
    {
        private static int failures, checks;
        private static string root;

        public static int Main(string[] args)
        {
            root = FindRoot();
            Run("courses match accepted 1.7", CoursesMatch);
            Run("journeys match accepted 1.7", JourneysMatch);
            Run("weather particles match accepted 1.7", WeatherMatches);
            Run("scenery matches Android 1.7", SceneryMatches);
            Run("full runs match Android 1.7 frame by frame", TraceMatches);
            Run("caps and bodies share collision geometry", GeometryIsConsistent);
            Run("catalog parity and collection prices", CatalogParity);
            Run("low power keeps foreground snow", LowPowerSnow);
            Run("new run and background pause", NewRunAndPause);
            Run("journey has one fixed finale", JourneyFinale);
            Run("continue and double cannot be duplicated", ContinueAndDouble);
            Run("close calls are observed without touching the flight", CloseCalls);
            Run("wallet: purchase, spend, relaunch, replay", WalletPurchaseReplay);
            Run("wallet: free weather and collection upgrade", WalletCollection);
            Run("wallet: owned items equip with zero balance", WalletZeroBalance);
            Run("wallet: invalid deliveries do not credit", WalletInvalid);
            Run("wallet: bundles stay separate and restore", WalletBundles);
            Run("wallet: corrupt ledger blocks credit, file untouched", WalletCorrupt);
            Run("wallet: queued saves never overwrite a paid delivery", WalletQueue);
            Run("daily goals: plan is stable and varied", GoalsPlan);
            Run("daily goals: progress, single payout, continue, new day", GoalsProgress);
            Run("achievements: steps pay once, continue, relaunch, 1.7 record", AchievementsProgress);
            Run("day streak: grows, caps, resets, survives relaunch", DayStreakGifts);
            Run("player statistics persist", PlayerStatistics);
            Run("reward looks: locked, unlocked by achievements, never sold", RewardLooks);
            Run("translations load for every language", Translations);
            Console.WriteLine();
            Console.WriteLine(failures == 0 ? "ALL PASSED (" + checks + " checks)" : failures + " TEST(S) FAILED");
            return failures == 0 ? 0 : 1;
        }

        private static string FindRoot()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets", "Scripts", "Core"))) dir = Path.GetDirectoryName(dir);
            if (dir == null) throw new InvalidOperationException("Run from inside the repository");
            return dir;
        }

        private static string Fixture(string name) { return Path.Combine(root, "Tests", "CoreTests", "Fixtures", name); }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("ok    " + name);
            }
            catch (Exception e)
            {
                failures++;
                Console.WriteLine("FAIL  " + name + ": " + e.Message);
            }
        }

        private static void True(bool condition, string message)
        {
            checks++;
            if (!condition) throw new Exception(message);
        }

        private static void Equal<T>(T expected, T actual, string message)
        {
            checks++;
            if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception(message + ": expected " + expected + ", got " + actual);
        }

        private static void Near(double expected, double actual, double tolerance, string message)
        {
            checks++;
            if (!(Math.Abs(expected - actual) <= tolerance)) throw new Exception(message + ": expected " + expected.ToString("R", CultureInfo.InvariantCulture) + ", got " + actual.ToString("R", CultureInfo.InvariantCulture));
        }

        private static double D(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }
        private static int I(string s) { return int.Parse(s, CultureInfo.InvariantCulture); }
        private static long Seed(string s) { return s.StartsWith("-") ? long.Parse(s, CultureInfo.InvariantCulture) : unchecked((long)ulong.Parse(s, CultureInfo.InvariantCulture)); }

        // ---------- parity with the accepted builds ----------

        private static void CoursesMatch()
        {
            GameEngine.Course course = null;
            int count = 0;
            foreach (string line in File.ReadLines(Fixture("courses.csv")))
            {
                string[] f = line.Split(',');
                int index = I(f[3]), score = I(f[2]);
                if (index == 0) course = new GameEngine.Course(Seed(f[0]));
                GameEngine.Plan p = course.Next(score, D(f[1]), index == 0, index == 0);
                double[] values = { p.Center, p.Gap, p.Spacing, p.LeafOffset };
                for (int i = 0; i < 4; i++) Near(D(f[i + 4]), values[i], 1e-8, line);
                count++;
            }
            True(count > 1900, "courses fixture is incomplete");
        }

        private static void JourneysMatch()
        {
            int count = 0;
            foreach (string line in File.ReadLines(Fixture("journeys.csv")))
            {
                string[] f = line.Split(',');
                GameEngine.Journey j = new GameEngine.Journey(Seed(f[0]), "orchard");
                Equal(f.Length - 1, j.Order.Length, "journey length");
                for (int i = 0; i < j.Order.Length; i++) Equal(f[i + 1], j.Order[i], "journey stop " + i);
                Equal(j.Order[0], j.Theme(28), "theme(28)");
                Equal(j.Order[1], j.Theme(29), "theme(29)");
                Equal(j.Order[17], j.Theme(493), "theme(493)");
                Equal("golden", j.Theme(500), "theme(500)");
                count++;
            }
            True(count >= 4, "journeys fixture is incomplete");
        }

        private static void WeatherMatches()
        {
            WeatherMotion.Sample p = new WeatherMotion.Sample();
            int count = 0;
            foreach (string line in File.ReadLines(Fixture("weather.csv")))
            {
                string[] f = line.Split(',');
                WeatherMotion.SampleParticle(f[1], I(f[2]), D(f[3]), f[0], 390.0 / 844, p);
                double[] values = { p.X, p.Y, p.W, p.H, p.Angle, p.A, p.R, p.G, p.B };
                for (int i = 0; i < values.Length; i++) Near(D(f[i + 4]), values[i], 1e-9, line);
                count++;
            }
            True(count > 6000, "weather fixture is incomplete");
        }

        private static void SceneryMatches()
        {
            WeatherMotion.Sample p = new WeatherMotion.Sample();
            int count = 0;
            foreach (string line in File.ReadLines(Fixture("scenery.csv")))
            {
                string[] f = line.Split(',');
                WeatherMotion.Scenery(f[0], I(f[1]), D(f[2]), p);
                Equal(f[3], p.Kind, line);
                double[] values = { p.X, p.Y, p.W, p.H, p.Angle, p.A, p.R, p.G, p.B };
                for (int i = 0; i < values.Length; i++) Near(D(f[i + 4]), values[i], 1e-9, line);
                count++;
            }
            Equal(1260, count, "scenery fixture lines");
        }

        /// <summary>Replays tools/parity/Trace.java: an autopilot flies six seeded runs, one continue each.</summary>
        private static void TraceMatches()
        {
            Dictionary<int, List<string[]>> runs = new Dictionary<int, List<string[]>>();
            foreach (string line in File.ReadLines(Fixture("trace.csv")))
            {
                string[] f = line.Split(',');
                int run = I(f[3]);
                if (!runs.ContainsKey(run)) runs[run] = new List<string[]>();
                runs[run].Add(f);
            }
            True(runs.Count >= 9, "trace fixture is incomplete");
            foreach (KeyValuePair<int, List<string[]>> entry in runs)
            {
                List<string[]> rows = entry.Value;
                int row = 0, run = entry.Key;
                GameEngine e = new GameEngine();
                e.Resize(D(rows[0][1]));
                e.Start(Seed(rows[0][0]), rows[0][2] == "-" ? null : rows[0][2]);
                e.Begin();
                double t = 0;
                e.Frame(t, false);
                for (int f = 1; f <= 9000; f++)
                {
                    t += 1.0 / 60;
                    if (e.Phase == Phase.Over)
                    {
                        if (!e.Continued) { e.ContinueRun(); e.Begin(); e.Frame(t, false); }
                        else break;
                    }
                    GameEngine.Gate next = null;
                    foreach (GameEngine.Gate g in e.Gates)
                        if (g.WorldX - e.Distance + 80 > 109.2 - 16.5) { next = g; break; }
                    double aim = next == null ? e.Height * .5 : (next.Bottom + next.Top) / 2 - 14;
                    if (e.Score > 70 + run * 9) aim -= 60;
                    if (e.Y < aim && e.Velocity < 40) e.Hop();
                    e.Frame(t, false);
                    if (f % 6 == 0 || e.Phase == Phase.Over)
                    {
                        True(row < rows.Count, "run " + run + " is longer than the fixture");
                        string[] x = rows[row++];
                        string at = "run " + run + " frame " + f;
                        Equal(I(x[4]), f, at + " frame");
                        Equal(I(x[5]), (int)e.Phase, at + " phase");
                        Equal(I(x[6]), e.Score, at + " score");
                        Equal(I(x[7]), e.Leaves, at + " leaves");
                        Equal(I(x[8]), e.Streak, at + " streak");
                        Equal(I(x[9]), e.Gates.Count, at + " gates");
                        Equal(x[10], e.World(), at + " world");
                        Near(D(x[11]), e.Y, 1e-6, at + " y");
                        Near(D(x[12]), e.Distance, 1e-6, at + " distance");
                        Near(D(x[13]), e.Velocity, 1e-6, at + " velocity");
                    }
                }
                Equal(rows.Count, row, "run " + run + " ended early");
            }
        }

        private static void GeometryIsConsistent()
        {
            foreach (string world in GameEngine.Worlds)
                for (int v = 0; v < 4; v++)
                {
                    True(ObstacleGeometry.Body(world).Length >= 8, world + " body");
                    foreach (bool upper in new[] { false, true })
                    {
                        List<double[]> polygons = ObstacleGeometry.Polygons(upper ? 500 : 0, upper ? 844 : 300, upper, world, v);
                        True(polygons.Count > 0, world + " has polygons");
                        bool hit = false;
                        foreach (double[] poly in polygons)
                        {
                            for (int i = 0; i < poly.Length; i += 2)
                            {
                                True(poly[i] >= 0 && poly[i] <= 80, world + " x in range");
                                True(poly[i + 1] >= 0 && poly[i + 1] <= 844, world + " y in range");
                            }
                            hit |= ObstacleGeometry.Hits(40, upper ? 650 : 150, 16.5, poly);
                            True(!ObstacleGeometry.Hits(40, 400, 16.5, poly), world + " gap is free");
                        }
                        True(hit, world + " log is solid");
                    }
                }
        }

        private static void CatalogParity()
        {
            int sold = 0, rewards = 0;
            foreach (Catalog.Item item in Catalog.Items)
            {
                if (item.IsReward) rewards++;
                else sold++;
            }
            Equal(42, sold, "items of 1.7");
            Equal(4, rewards, "reward items");
            foreach (Catalog.Collection group in Catalog.Collections)
                foreach (string id in group.Ids) True(!Catalog.Find(id).IsReward, "collections never contain reward items");
            Equal(5, Catalog.Categories.Length, "categories");
            Equal(250, Catalog.Find("apple-green").Price, "apple-green");
            Equal(2000, Catalog.Find("wings-aurora").Price, "wings-aurora");
            int[] expected = { 1960, 2680, 3880, 3800, 5440 };
            for (int i = 0; i < 5; i++) Equal(expected[i], Catalog.Collections[i].Cost(new HashSet<string>()), "collection " + i);
            Equal(Catalog.Winter, Catalog.Find("weather-snow").Product, "weather-snow product");
            Equal(550, Catalog.LeavesFor("applehop.leaves550"), "leaves550");
            Equal(0, Catalog.LeavesFor(Catalog.NoAds), "no ads is not currency");
            True(!Catalog.IsPermanent("applehop.leaves550"), "leaf packs are consumable");
            foreach (Catalog.Collection group in Catalog.Collections)
                for (int i = 0; i < 5; i++)
                {
                    // The shop previews rely on this order: apple, hat, wings, trail, weather.
                    string[] order = { Catalog.Categories[0], Catalog.Categories[1], Catalog.Categories[3], Catalog.Categories[2], Catalog.Categories[4] };
                    Equal(order[i], Catalog.Find(group.Ids[i]).Category, group.Id + " slot " + i);
                }
        }

        private static void LowPowerSnow()
        {
            WeatherMotion.Sample p = new WeatherMotion.Sample();
            for (double time = 0; time <= 60; time += .5)
            {
                int near = 0, total = 0;
                for (int i = 0; i < WeatherMotion.Count("snow", true); i++)
                {
                    WeatherMotion.SampleParticle("snow", i, time, "snow", 390.0 / 844, p);
                    if (p.A > .5) { total++; if (p.W >= 15) near++; }
                }
                True(total >= 14, "at least 14 opaque flakes");
                True(near >= 4, "at least 4 near flakes");
            }
        }

        // ---------- engine behaviour ----------

        private static void NewRunAndPause()
        {
            GameEngine e = new GameEngine();
            e.Start(17, null);
            Equal(Phase.Waiting, e.Phase, "phase after start");
            e.Begin();
            e.Frame(0, false);
            e.Frame(1.0 / 60, false);
            double before = e.Distance;
            e.Pause();
            e.Frame(9, false);
            Near(before, e.Distance, 0, "paused");
            e.Resume();
            e.Frame(10, false);
            Near(before, e.Distance, 0, "first frame after resume only restarts the clock");
            e.Frame(10 + 1.0 / 60, false);
            True(e.Distance > before, "moves after resume");
        }

        private static void JourneyFinale()
        {
            GameEngine.Journey j = new GameEngine.Journey(11, "orchard");
            True(j.Theme(0) != "orchard", "never repeats the previous start");
            True(j.Theme(499) != "golden", "golden only from 500");
            Equal("golden", j.Theme(500), "theme(500)");
            Equal("golden", j.Theme(10000), "theme(10000)");
        }

        private static void CloseCalls()
        {
            Near(83.5, GameEngine.Clearance(300, 200, 400), 1e-9, "centre of a 200 gap");
            Near(3.5, GameEngine.Clearance(220, 200, 400), 1e-9, "near the lower log");
            Near(3.5, GameEngine.Clearance(380, 200, 400), 1e-9, "near the upper log");
            True(GameEngine.Clearance(210, 200, 400) < 0, "overlap is negative");

            Equal(0, GameEngine.ToRecord(3, 0), "no record yet");
            Equal(0, GameEngine.ToRecord(5, 40), "far from the record");
            Equal(10, GameEngine.ToRecord(31, 40), "ten gates to beat 40");
            Equal(1, GameEngine.ToRecord(40, 40), "level with the record: one more");
            Equal(0, GameEngine.ToRecord(41, 40), "record already beaten");

            // Fly with a simple autopilot that aims at the middle of the next gap and count what the engine saw.
            GameEngine e = new GameEngine();
            e.Start(11, null);
            e.Begin();
            double time = 0;
            e.Frame(time, false);
            for (int frame = 0; frame < 120 * 40 && e.Phase == Phase.Playing; frame++)
            {
                GameEngine.Gate next = null;
                foreach (GameEngine.Gate g in e.Gates)
                    if (!g.Passed) { next = g; break; }
                double aim = next == null ? e.Height / 2 : (next.Bottom + next.Top) / 2;
                if (e.Y < aim - 18 && e.Velocity < 60) e.Hop();
                time += GameEngine.Step;
                e.Frame(time, false);
            }
            True(e.CloseCalls >= 0 && e.CloseCalls <= e.Score, "close calls never exceed passed gates");
            if (e.Score > 0)
            {
                True(!double.IsInfinity(e.LastClearance), "a passed gate has a measured clearance");
                True(e.LastClearance < GameEngine.Gap(0), "clearance is smaller than the gap");
            }
            e.Start(12, null);
            Equal(0, e.CloseCalls, "a new attempt starts the count again");

            // The app asks where a paused game returns to, to decide whether to wait for a tap first.
            e.Pause();
            Equal(Phase.Waiting, e.PausedFrom, "paused before the first hop");
            e.Resume();
            e.Begin();
            e.Pause();
            Equal(Phase.Playing, e.PausedFrom, "paused in flight");
            e.Resume();
            Equal(Phase.Playing, e.Phase, "resume returns to flight");
        }

        private static void ContinueAndDouble()
        {
            GameEngine e = new GameEngine();
            e.Start(5, null);
            e.Begin();
            e.Crash();
            e.Leaves = 7;
            Equal(7, e.DoubleRun(), "first double");
            Equal(0, e.DoubleRun(), "second double");
            e.ContinueRun();
            Equal(Phase.Over, e.Phase, "no continue after doubling");
        }

        // ---------- daily goals ----------

        private static void GoalsPlan()
        {
            HashSet<string> shapes = new HashSet<string>();
            for (int day = 739000; day < 739060; day++)
            {
                DailyGoals.Goal[] a = DailyGoals.Plan(day), b = DailyGoals.Plan(day);
                Equal(DailyGoals.Count, a.Length, "three goals");
                string shape = "";
                for (int i = 0; i < a.Length; i++)
                {
                    Equal(a[i].Kind, b[i].Kind, "same kinds for the same day");
                    Equal(a[i].Target, b[i].Target, "same targets for the same day");
                    True(a[i].Target > 0 && a[i].Reward >= 10 && a[i].Reward <= 30, "sane target and reward");
                    for (int k = 0; k < i; k++) True(a[k].Kind != a[i].Kind, "kinds differ within a day");
                    shape += a[i].Kind + ":" + a[i].Target + ";";
                }
                shapes.Add(shape);
            }
            True(shapes.Count >= 20, "days differ from each other (" + shapes.Count + " shapes in 60 days)");
        }

        private static DailyGoals OpenGoals(string dir, int day)
        {
            foreach (FileWalletStorage earlier in opened) earlier.Flush();
            FileWalletStorage storage = new FileWalletStorage(dir, "goals-v1.json");
            opened.Add(storage);
            return new DailyGoals(storage, day);
        }

        private static void GoalsProgress()
        {
            const int day = 739100;
            string dir = TempDir();
            DailyGoals goals = OpenGoals(dir, day);
            int total = 0, possible = 0;
            foreach (DailyGoals.Goal g in goals.Goals) possible += g.Reward;

            // A continued attempt reports twice: 10 gates, then 12 in total. Only 12 gates and one attempt count.
            goals.BeginRun();
            total += goals.Report(day, 10, 3);
            total += goals.Report(day, 12, 4);
            foreach (DailyGoals.Goal g in goals.Goals)
            {
                int expected = g.Kind == DailyGoals.Gates ? 12 : g.Kind == DailyGoals.SingleRun ? 12 : g.Kind == DailyGoals.Leaves ? 4 : 1;
                Equal(Math.Min(expected, g.Target), g.Progress, "progress of kind " + g.Kind);
            }

            // The goal shown before a flight is the unfinished one with the largest share done.
            DailyGoals.Goal nearest = goals.Nearest;
            True(nearest != null && !nearest.Done, "an unfinished goal is offered");
            foreach (DailyGoals.Goal g in goals.Goals)
                True(g.Done || (long)g.Progress * nearest.Target <= (long)nearest.Progress * g.Target, "no unfinished goal is closer than the offered one");

            // Relaunch on the same day keeps the progress.
            DailyGoals reopened = OpenGoals(dir, day);
            for (int i = 0; i < DailyGoals.Count; i++) Equal(goals.Goals[i].Progress, reopened.Goals[i].Progress, "progress survives a relaunch");

            // Enough play to finish everything pays every goal exactly once, also across relaunches.
            for (int run = 0; run < 12; run++)
            {
                reopened.BeginRun();
                total += reopened.Report(day, 40, 10);
            }
            Equal(DailyGoals.Count, reopened.Completed, "all goals reached");
            True(reopened.Nearest == null, "nothing is offered when the day is done");
            Equal(possible, total, "every goal paid once");
            DailyGoals again = OpenGoals(dir, day);
            again.BeginRun();
            Equal(0, again.Report(day, 99, 99), "nothing is paid twice");

            // The next day brings new goals with no progress.
            DailyGoals tomorrow = OpenGoals(dir, day + 1);
            Equal(0, tomorrow.Completed, "new day starts empty");
            foreach (DailyGoals.Goal g in tomorrow.Goals) Equal(0, g.Progress, "new day progress");
            True(again.Refresh(day + 1), "an open app notices the new day");
            True(!again.Refresh(day + 1), "and only once");
        }

        // ---------- achievements ----------

        private static Achievements OpenAchievements(string dir, int best)
        {
            foreach (FileWalletStorage earlier in opened) earlier.Flush();
            FileWalletStorage storage = new FileWalletStorage(dir, "progress-v1.json");
            opened.Add(storage);
            return new Achievements(storage, best);
        }

        private static void AchievementsProgress()
        {
            string dir = TempDir();
            Achievements a = OpenAchievements(dir, 0);
            Equal(0, a.Earned, "nothing earned at first");
            Equal(18, Achievements.TotalSteps, "number of steps");
            Equal(0, a.Claim(), "nothing to claim at first");

            // A continued attempt: 8 gates, then 12 in total. One attempt, 12 gates, record 12 (first record step is 10).
            a.BeginRun();
            Equal(0, a.Report(8, 2, 0), "below every step");
            Equal(10, a.Report(12, 5, 0), "record step 10 pays 10");
            Equal(12L, a.Value(Achievements.TotalGates), "gates counted once");
            Equal(5L, a.Value(Achievements.TotalLeaves), "leaves counted once");
            Equal(1L, a.Value(Achievements.TotalRuns), "one attempt");
            Equal(25, a.NextTarget(Achievements.BestRun), "next record step");
            Equal(20, a.NextReward(Achievements.BestRun), "next record reward");

            // Relaunch keeps totals and never pays a step again.
            Achievements b = OpenAchievements(dir, 12);
            Equal(1, b.Earned, "earned survives a relaunch");
            Equal(0, b.Claim(), "no second payout");
            Equal(12L, b.Value(Achievements.TotalGates), "totals survive a relaunch");

            // Nine more attempts reach "10 attempts" (+10) and "100 gates" (+20) on the way; three goals pay +20.
            int reward = 0;
            for (int run = 0; run < 9; run++)
            {
                b.BeginRun();
                reward += b.Report(11, 0, run == 0 ? 3 : 0);
            }
            Equal(10 + 20 + 20, reward, "attempts, gates and goals steps");
            Equal(4, b.Earned, "four steps so far");

            // One long flight can cross several steps of a track at once: 25, 50, 100 and 200 gates in one attempt.
            b.BeginRun();
            Equal(20 + 40 + 80 + 150 + 40, b.Report(450, 0, 0), "several steps at once, plus 500 gates in total");
            Equal(0, b.NextTarget(Achievements.BestRun), "record track finished");

            // A player coming from 1.7 with a record of 60 is paid the record steps already covered.
            Achievements veteran = OpenAchievements(TempDir(), 60);
            Equal(10 + 20 + 40, veteran.Claim(), "existing record is honoured");
            Equal(0, veteran.Claim(), "and only once");
        }

        // ---------- reward looks ----------

        private static void RewardLooks()
        {
            string dir = TempDir();
            Wallet w = Open(dir);
            Achievements a = OpenAchievements(dir, 0);
            Catalog.Item laurel = Catalog.Find("hat-laurel"), gold = Catalog.Find("apple-gold");
            True(laurel.IsReward && gold.IsReward, "reward items are marked");
            Equal(50, Achievements.StepTarget(laurel.RewardTrack, laurel.RewardSteps), "laurel asks for a run of 50");
            True(!w.Owns(laurel), "locked at first although its price is 0");
            True(w.Deliver("applehop.leaves1400", "reward-funds", 1), "funds");
            int balance = w.Balance;
            True(!w.Buy(laurel), "cannot be bought");
            Equal(balance, w.Balance, "and costs nothing");
            True(w.Selected(laurel.Category) == null, "and is not equipped");
            Equal(0, w.GrantRewards(a).Count, "nothing to grant yet");

            a.BeginRun();
            a.Report(55, 0, 0);
            List<Catalog.Item> unlocked = w.GrantRewards(a);
            Equal(1, unlocked.Count, "one look unlocked by a run of 55");
            Equal("hat-laurel", unlocked[0].Id, "it is the laurel");
            Equal(0, w.GrantRewards(a).Count, "granted once");
            True(w.Owns(laurel) && !w.Owns(gold), "only the reached one is owned");
            True(w.Buy(laurel), "an owned look can be put on");
            Equal("hat-laurel", w.Selected(laurel.Category), "and is equipped");
            Equal(balance, w.Balance, "still for free");

            Wallet reopened = Open(dir);
            True(reopened.Owns(laurel), "the look survives a relaunch");
            Equal("hat-laurel", reopened.Selected(laurel.Category), "and stays equipped");
        }

        // ---------- day streak ----------

        private static DayStreak OpenStreak(string dir)
        {
            foreach (FileWalletStorage earlier in opened) earlier.Flush();
            FileWalletStorage storage = new FileWalletStorage(dir, "streak-v1.json");
            opened.Add(storage);
            return new DayStreak(storage);
        }

        private static void DayStreakGifts()
        {
            string dir = TempDir();
            DayStreak s = OpenStreak(dir);
            Equal(5, s.Visit(739200), "first day");
            Equal(0, s.Visit(739200), "only once a day");
            Equal(10, s.Visit(739201), "second day in a row");
            s = OpenStreak(dir);
            Equal(2, s.Days, "streak survives a relaunch");
            Equal(0, s.Visit(739201), "still only once a day after a relaunch");
            int[] expected = { 15, 20, 25, 30, 40, 40, 40 };
            for (int i = 0; i < expected.Length; i++) Equal(expected[i], s.Visit(739202 + i), "day " + (3 + i));
            Equal(0, s.Visit(739100), "a clock moved back gives nothing");
            Equal(9, s.Days, "and keeps the streak");
            Equal(5, s.Visit(739220), "a missed day starts again");
            Equal(1, s.Days, "from the first step");
            True(new DayStreak(null).Visit(5) == 5, "works without storage");
        }

        // ---------- statistics ----------

        private static PlayerStats OpenStats(string dir)
        {
            foreach (FileWalletStorage earlier in opened) earlier.Flush();
            FileWalletStorage storage = new FileWalletStorage(dir, "stats-v1.json");
            opened.Add(storage);
            return new PlayerStats(storage);
        }

        private static void PlayerStatistics()
        {
            string dir = TempDir();
            PlayerStats s = OpenStats(dir);
            Equal(0, s.CloseCalls, "starts empty");
            s.Report(3);
            s.Report(0);
            s.Report(-4);
            s.Report(2);
            s.NoteDays(4);
            s.NoteDays(2);
            s = OpenStats(dir);
            Equal(5, s.CloseCalls, "close calls add up and survive a relaunch");
            Equal(4, s.LongestDays, "longest day streak never goes down");
            s.NoteDays(6);
            Equal(6, s.LongestDays, "and grows");
            s.Report(int.MaxValue);
            Equal(int.MaxValue, s.CloseCalls, "saturates instead of overflowing");
            Equal("0", PlayerStats.Average(0, 0), "no runs");
            Equal("12.5", PlayerStats.Average(25, 2), "one decimal");
            Equal("3.0", PlayerStats.Average(9, 3), "whole numbers keep the decimal");
            Equal("0.3", PlayerStats.Average(1, 3), "rounded");
            PlayerStats loose = new PlayerStats(null);
            loose.Report(2);
            Equal(2, loose.CloseCalls, "works without storage");
        }

        // ---------- wallet ----------

        private static string TempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "piphop-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static readonly List<FileWalletStorage> opened = new List<FileWalletStorage>();

        /// <summary>
        /// Opens the wallet as a fresh launch would. Ordinary saves are queued on a worker thread, and the app
        /// flushes them when it goes to the background, so earlier instances are flushed first here as well.
        /// </summary>
        private static Wallet Open(string dir)
        {
            foreach (FileWalletStorage earlier in opened) earlier.Flush();
            FileWalletStorage storage = new FileWalletStorage(dir, "wallet-v1.json");
            opened.Add(storage);
            return new Wallet(storage);
        }

        private static void WalletPurchaseReplay()
        {
            string dir = TempDir();
            Wallet w = Open(dir);
            Equal(30, w.Balance, "starting balance");
            True(w.Deliver("applehop.leaves550", "test:1", 1), "deliver");
            Equal(580, w.Balance, "after delivery");
            True(w.Buy(Catalog.Find("apple-green")), "buy");
            Wallet reopened = Open(dir);
            Equal(330, reopened.Balance, "reopened balance");
            Equal("apple-green", reopened.Selected("Яблочки"), "reopened selection");
            True(reopened.Deliver("applehop.leaves550", "test:1", 1), "replayed token is accepted");
            Equal(330, reopened.Balance, "replayed token does not credit");
            True(reopened.Deliver("applehop.leaves550", "test:2", 1), "new token");
            Equal(880, reopened.Balance, "new token credits");
        }

        private static void WalletCollection()
        {
            string dir = TempDir();
            Wallet w = Open(dir);
            True(w.Owns(Catalog.Find("weather-clear")), "free weather is owned");
            True(w.Buy(Catalog.Find("weather-clear")), "free weather equips");
            Equal(30, w.Balance, "free weather costs nothing");
            True(w.Deliver("applehop.leaves1400", "collection-funds", 4), "funds");
            True(w.Buy(Catalog.Find("apple-honey")), "buy part of a collection");
            Catalog.Collection collection = Catalog.Collections[0];
            Equal(1480, collection.Cost(w.Owned), "discounted remainder");
            int before = w.Balance;
            True(w.BuyCollection(collection), "buy collection");
            Equal(before - 1480, w.Balance, "collection price");
            True(!w.BuyCollection(collection), "collection cannot be bought twice");
            Wallet restored = Open(dir);
            Equal(w.Balance, restored.Balance, "restored balance");
            Equal("weather-leaves", restored.Selected("Погода"), "restored weather");
        }

        private static void WalletZeroBalance()
        {
            Wallet w = Open(TempDir());
            w.Owned.Add("apple-green");
            w.Balance = 0;
            True(w.Buy(Catalog.Find("apple-green")), "equip owned");
            Equal(0, w.Balance, "balance unchanged");
        }

        private static void WalletInvalid()
        {
            Wallet w = Open(TempDir());
            True(!w.Deliver(Catalog.NoAds, "x", 1), "non-consumable");
            True(!w.Deliver("applehop.leaves100", "x", 0), "zero quantity");
            True(!w.Deliver("applehop.leaves100", "", 1), "empty token");
            True(!w.Deliver("unknown", "x", 1), "unknown product");
            Equal(30, w.Balance, "balance unchanged");
            w.Balance = int.MaxValue - 10;
            True(!w.Deliver("applehop.leaves100", "x", 1), "overflow");
            Equal(int.MaxValue - 10, w.Balance, "balance unchanged after overflow");
        }

        private static void WalletBundles()
        {
            string dir = TempDir();
            Wallet w = Open(dir);
            True(w.GrantPermanent(Catalog.Winter), "grant winter");
            True(w.Owns(Catalog.Find("wings-ice")), "winter wings");
            True(!w.Owns(Catalog.Find("wings-star")), "stars stay separate");
            True(!w.NoAds(), "bundles do not remove ads");
            w.Equipped["Крылья"] = "wings-ice";
            w.Save();
            Wallet reopened = Open(dir);
            Equal("wings-ice", reopened.Selected("Крылья"), "restored wings");
            True(reopened.GrantPermanent(Catalog.NoAds), "grant no ads");
            True(Open(dir).NoAds(), "no ads persisted");
        }

        private static void WalletCorrupt()
        {
            string dir = TempDir();
            string file = Path.Combine(dir, "wallet-v1.json");
            File.WriteAllText(file, "corrupt");
            Wallet w = Open(dir);
            True(!w.StorageHealthy, "unhealthy");
            True(!w.Deliver("applehop.leaves100", "x", 1), "no credit");
            Equal(30, w.Balance, "default balance shown");
            w.Earn(5);
            Equal("corrupt", File.ReadAllText(file), "file is not overwritten");
        }

        private static void WalletQueue()
        {
            string dir = TempDir();
            Wallet w = Open(dir);
            for (int i = 0; i < 100; i++) w.Earn(1);
            True(w.Deliver("applehop.leaves100", "paid", 1), "paid delivery");
            Wallet reopened = Open(dir);
            Equal(230, reopened.Balance, "balance after queue drains");
            True(reopened.Delivered.Contains("paid"), "token stored");
            True(reopened.Deliver("applehop.leaves100", "paid", 1), "replay accepted");
            Equal(230, reopened.Balance, "replay does not credit");
        }

        private static readonly Dictionary<string, L10n> languageCache = new Dictionary<string, L10n>();

        private static L10n byName(string json, string language)
        {
            L10n l;
            if (!languageCache.TryGetValue(language, out l)) languageCache[language] = l = new L10n(json, language);
            return l;
        }

        private static void Translations()
        {
            string json = File.ReadAllText(Path.Combine(root, "Assets", "Resources", "Data", "translations.json"));
            foreach (string language in L10n.Languages)
            {
                L10n l = new L10n(json, language);
                True(l.T("Играть").Length > 0, language + " has Play");
                if (language != "ru") True(l.T("Играть") != "Играть", language + " translates Play");
                True(l.Format("best_format", 17).Contains("17"), language + " best_format");
                True(!l.Format("streak_format", 3).Contains("%"), language + " streak_format");
                True(l.Format("to_record_format", 7).Contains("7") && !l.Format("to_record_format", 7).Contains("%"), language + " to_record_format");
                True(l.Format("visit_title_format", 4).Contains("4") && !l.Format("visit_title_format", 4).Contains("%"), language + " visit_title_format");
                True(l.Format("visit_gift_format", 25).Contains("25") && !l.Format("visit_gift_format", 25).Contains("%"), language + " visit_gift_format");
                // "готово" is left out: the Ukrainian word is spelled the same as the Russian key.
                if (language != "ru")
                    foreach (string key in new[] { "Цели", "Цели дня", "Пролёты за день", "Пролёты за одну попытку", "Листики за день", "Попытки за день", "Новый рекорд!", "ЦЕЛЬ ДНЯ ВЫПОЛНЕНА", "НОВЫЙ РЕКОРД!",
                        "Впритирку!", "Золотой Пип", "Лавровый венок", "Искры чемпиона", "Золотые крылья", "Новый облик открыт!", "Заходи каждый день, чтобы награда росла.", "Достижения", "Всего пролётов", "Лучшая попытка", "Всего листиков", "Всего попыток", "Выполнено целей дня", "ДОСТИЖЕНИЕ!", "все этапы пройдены",
                        "Отмена", "Купить", "Выйти из игры?", "Выйти", "Остаться", "Меньше движения", "вкл", "выкл", "Закрыть", "Как играть", "Загрузить цену", "Нет цены", "В среднем за попытку", "Пролётов впритирку", "Дней подряд", "Лучшая серия дней", "Покупка ожидает подтверждения" })
                        True(l.T(key) != key, language + " translates " + key);
            }
            // World names are looked up by id, so the scan of literals below does not see them.
            foreach (string language in L10n.Languages)
            {
                var names = new HashSet<string>();
                foreach (string world in new List<string>(GameEngine.Worlds) { "golden" })
                {
                    True(byName(json, language).Has("world_" + world), language + " names the world " + world);
                    names.Add(byName(json, language).T("world_" + world));
                }
                Equal(14, names.Count, language + " world names are distinct");
            }
            // Every key written as a literal in the game code must exist in every language,
            // otherwise the player sees the Russian key instead of a translation.
            var pattern = new System.Text.RegularExpressions.Regex("L\\.(?:T|Format)\\(\"((?:[^\"\\\\]|\\\\.)*)\"");
            int literals = 0;
            var byLanguage = new Dictionary<string, L10n>();
            foreach (string language in L10n.Languages) byLanguage[language] = new L10n(json, language);
            foreach (string file in Directory.GetFiles(Path.Combine(root, "Assets", "Scripts"), "*.cs", SearchOption.AllDirectories))
                foreach (System.Text.RegularExpressions.Match match in pattern.Matches(File.ReadAllText(file)))
                {
                    literals++;
                    string key = match.Groups[1].Value;
                    foreach (string language in L10n.Languages)
                        True(byLanguage[language].Has(key), language + " has key used in code: " + key);
                }
            True(literals > 50, "code scan found translation keys");
            Equal("Best: 17", new L10n(json, "en").Format("best_format", 17), "english format");
            Equal("Рекорд: 5", new L10n(json, "ru").Format("best_format", 5), "russian format");
            Equal("Play", new L10n(json, "xx").T("Играть"), "unknown language falls back to English");
        }
    }
}
