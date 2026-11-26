using System;
using System.Collections.Generic;

namespace PipHop.Core
{
    public enum Phase { Ready, Waiting, Playing, Paused, Over }

    public interface IGameEvents
    {
        void Leaf(int amount);
        void Missed();
        void Score(int score);
        void Finished();
    }

    /// <summary>
    /// Platform-free port of the accepted 1.7 simulation (Android GameEngine.java). Coordinates are y-up,
    /// in the 390-wide reference space. Do not change numbers here without updating Tests/CoreTests fixtures.
    /// </summary>
    public sealed class GameEngine
    {
        public const double Step = 1.0 / 120, Gravity = 760, Jump = 265, Terminal = 450, Radius = 16.5, Width = 80;
        /// <summary>Horizontal centre of Pip in reference units.</summary>
        public const double PipX = 109.2;
        public static readonly string[] Worlds = { "orchard", "meadow", "lake", "rain", "snow", "aurora", "bamboo", "jungle", "waterfall", "canyon", "mushrooms", "fireflies", "islands" };

        public IGameEvents Events;
        public Phase Phase = Phase.Ready;
        public double Height = 844, Y = 430, PreviousY = 430, Velocity, Distance, PreviousDistance, Pace = 118;
        public int Score, Leaves, Streak, CompletedRounds;
        /// <summary>A gate counts as a close call when Pip came nearer than this to one of its logs.</summary>
        public const double CloseMargin = 8;
        /// <summary>
        /// Observation only, never read by the simulation: the smallest distance between Pip and the edges of
        /// the gap while flying through the gate passed last, and the number of close calls in this attempt.
        /// </summary>
        public double LastClearance = double.PositiveInfinity;
        public int CloseCalls;
        public bool Continued, Doubled;
        public readonly List<Gate> Gates = new List<Gate>();
        public double Interpolation, FrameDuration;

        private Course course = new Course(1);
        private Plan nextPlan;
        private Journey journey = new Journey(1, null);
        private Phase beforePause = Phase.Playing;
        private double lastTime = double.NaN, accumulator, idleTime;
        private bool pendingHop;
        private int recovery, gateCount;

        public string World() { return journey.Theme(Score); }
        public string NextWorld() { return Score >= 500 ? null : journey.Theme(Math.Min(500, (Score / 29 + 1) * 29)); }
        public string StartWorld() { return journey.Theme(0); }

        public void Resize(double h)
        {
            if (h <= 0 || Math.Abs(h - Height) < .01) return;
            Height = h;
            if (Phase == Phase.Playing || Phase == Phase.Paused) Menu();
            else if (Phase == Phase.Waiting) ResetCourse(true);
            else if (Phase == Phase.Ready) Y = Home();
            ResetClock();
        }

        public double Home()
        {
            double[] b = Range(Height, Gap(0));
            return Clamp(Height * .51, b[0], b[1]);
        }

        public void Start(long seed, string previousStart)
        {
            journey = new Journey(seed, previousStart);
            Score = Leaves = Streak = 0;
            CloseCalls = 0;
            LastClearance = double.PositiveInfinity;
            Continued = Doubled = false;
            course = new Course(seed ^ 0x72dcd8ae56111235L);
            Pace = Speed(0);
            Phase = Phase.Waiting;
            ResetCourse(false);
        }

        public void Menu()
        {
            Phase = Phase.Ready;
            Gates.Clear();
            Distance = PreviousDistance = 0;
            Y = PreviousY = Home();
            Velocity = 0;
            ResetClock();
        }

        private void ResetCourse(bool keep)
        {
            Gates.Clear();
            nextPlan = null;
            Distance = PreviousDistance = 0;
            gateCount = Score;
            Y = PreviousY = Home();
            Velocity = 0;
            idleTime = 0;
            recovery = Continued ? 2 : 0;
            ResetClock();
            AddGate(475, true);
        }

        public void Begin()
        {
            if (Phase != Phase.Waiting) return;
            Phase = Phase.Playing;
            ResetClock();
            Hop();
        }

        public void Hop() { pendingHop = true; }

        public void Pause()
        {
            if (Phase == Phase.Playing || Phase == Phase.Waiting)
            {
                beforePause = Phase;
                Phase = Phase.Paused;
                ResetClock();
            }
        }

        /// <summary>The phase a paused game returns to (meaningful only while paused).</summary>
        public Phase PausedFrom { get { return beforePause; } }

        public void Resume()
        {
            if (Phase == Phase.Paused)
            {
                Phase = beforePause;
                ResetClock();
            }
        }

        public void ContinueRun()
        {
            if (Phase != Phase.Over || Continued || Doubled) return;
            Continued = true;
            Streak = 0;
            Phase = Phase.Waiting;
            ResetCourse(true);
        }

        public int DoubleRun()
        {
            if (Phase != Phase.Over || Leaves <= 0 || Doubled) return 0;
            Doubled = true;
            return Leaves;
        }

        public void ResetClock()
        {
            lastTime = double.NaN;
            accumulator = 0;
            pendingHop = false;
            PreviousY = Y;
            PreviousDistance = Distance;
            Interpolation = 0;
        }

        private static bool IsFinite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }

        /// <summary>Advance by wall-clock time (seconds). Fixed 120 Hz steps, at most four per frame.</summary>
        public void Frame(double time, bool reducedMotion)
        {
            FrameDuration = 0;
            if (!IsFinite(time)) return;
            if (!IsFinite(lastTime)) { lastTime = time; return; }
            double dt = Math.Min(1.0 / 30, Math.Max(0, time - lastTime));
            lastTime = time;
            FrameDuration = dt;
            if (Phase == Phase.Paused) { accumulator = 0; return; }
            if (Phase == Phase.Ready || Phase == Phase.Waiting)
            {
                idleTime += dt;
                Y = PreviousY = Home() + (reducedMotion ? 0 : Math.Sin(idleTime * 1.8) * 5);
                return;
            }
            if (Phase != Phase.Playing) return;
            accumulator += dt;
            int steps = Math.Min(4, (int)((accumulator + 1e-9) / Step));
            accumulator = Math.Max(0, accumulator - steps * Step);
            Interpolation = Math.Min(1, accumulator / Step);
            if (pendingHop) { pendingHop = false; Velocity = Jump; }
            for (int i = 0; i < steps && Phase == Phase.Playing; i++)
            {
                PreviousY = Y;
                PreviousDistance = Distance;
                Simulate(Step);
            }
        }

        public double VisibleY() { return Phase == Phase.Playing ? PreviousY + (Y - PreviousY) * Interpolation : Y; }
        public double VisibleDistance() { return Phase == Phase.Playing ? PreviousDistance + (Distance - PreviousDistance) * Interpolation : Distance; }

        private void Simulate(double dt)
        {
            Velocity = Math.Max(Velocity - Gravity * dt, -Terminal);
            Y += Velocity * dt;
            if (Y + Radius > Height) { Y = Height - Radius; Velocity = Math.Min(Velocity, 0); }
            if (Y - Radius < 0) { Crash(); return; }
            double target = Speed(Score), decay = Math.Exp(-dt / 1.25), difference = Pace - target;
            Distance += target * dt + difference * 1.25 * (1 - decay);
            Pace = target + difference * decay;
            for (int n = 0; n < Gates.Count; n++)
            {
                Gate g = Gates[n];
                double x = g.WorldX - Distance;
                if (HitsLog(x, g, false) || HitsLog(x, g, true)) { Crash(); return; }
                if (PipX >= x && PipX <= x + Width)
                {
                    double clearance = Clearance(Y, g.Bottom, g.Top);
                    if (clearance < g.Clearance) g.Clearance = clearance;
                }
                double dx = PipX - (x + 40), dy = Y - g.LeafY;
                if (!g.Collected && dx * dx + dy * dy < 26.5 * 26.5)
                {
                    g.Collected = true;
                    Streak++;
                    int amount = 1;
                    if (Streak == 5) { amount = 3; Streak = 0; }
                    Leaves += amount;
                    if (Events != null) Events.Leaf(amount);
                }
                if (!g.Passed && x + 80 < PipX - Radius)
                {
                    g.Passed = true;
                    LastClearance = g.Clearance;
                    if (LastClearance < CloseMargin) CloseCalls++;
                    if (!g.Collected) { Streak = 0; if (Events != null) Events.Missed(); }
                    Score++;
                    if (Events != null) Events.Score(Score);
                }
            }
            if (nextPlan == null) nextPlan = MakePlan(false);
            if (Gates.Count > 0)
            {
                Gate last = Gates[Gates.Count - 1];
                double x = last.WorldX - Distance;
                if (x <= 475 - nextPlan.Spacing) AddGate(x + nextPlan.Spacing, false);
            }
            for (int i = Gates.Count - 1; i >= 0; i--)
                if (Gates[i].WorldX - Distance + 80 < -45) Gates.RemoveAt(i);
        }

        private Plan MakePlan(bool first)
        {
            Plan p = course.Next(Score, Height, first, first || recovery > 0);
            recovery = Math.Max(0, recovery - 1);
            return p;
        }

        private void AddGate(double x, bool first)
        {
            Plan p = nextPlan == null ? MakePlan(first) : nextPlan;
            nextPlan = null;
            Gates.Add(new Gate(x + Distance, p, gateCount++));
        }

        private bool HitsLog(double x, Gate g, bool upper)
        {
            string biome = World();
            if (biome != "orchard")
            {
                if (biome != g.GeometryWorld)
                {
                    g.GeometryWorld = biome;
                    g.LowerShape = ObstacleGeometry.Polygons(0, g.Bottom, false, biome, g.Variant);
                    g.UpperShape = ObstacleGeometry.Polygons(g.Top, Height, true, biome, g.Variant + 2);
                }
                List<double[]> shapes = upper ? g.UpperShape : g.LowerShape;
                for (int i = 0; i < shapes.Count; i++)
                    if (ObstacleGeometry.Hits(PipX - x, Y, Radius, shapes[i])) return true;
                return false;
            }
            double cap = upper ? g.Top + 12 : g.Bottom - 12;
            if (CircleRect(PipX, Y, Radius, x + 3, upper ? cap : 0, 74, upper ? Height - cap : cap)) return true;
            double dx = (PipX - x - 40) / (40 - 3 + Radius), dy = (Y - cap) / (9 + Radius);
            return dx * dx + dy * dy <= 1;
        }

        public void Crash()
        {
            if (Phase != Phase.Playing) return;
            Phase = Phase.Over;
            Streak = 0;
            if (!Continued) CompletedRounds++;
            if (Events != null) Events.Finished();
        }

        /// <summary>
        /// Gates still needed to beat the record that stood when the attempt began, when that is close enough
        /// to be worth telling (1 to 10); otherwise 0. No record yet, or already beaten, gives 0.
        /// </summary>
        public static int ToRecord(int score, int best)
        {
            if (best <= 0 || score > best) return 0;
            int left = best - score + 1;
            return left <= 10 ? left : 0;
        }

        /// <summary>Free space between Pip at height y and the nearer edge of a gap (negative when overlapping).</summary>
        public static double Clearance(double y, double bottom, double top)
        {
            return Math.Min(y - Radius - bottom, top - y - Radius);
        }

        public static bool CircleRect(double x, double y, double r, double rx, double ry, double w, double h)
        {
            double dx = x - Clamp(x, rx, rx + w), dy = y - Clamp(y, ry, ry + h);
            return dx * dx + dy * dy <= r * r;
        }

        public static double Clamp(double x, double lo, double hi) { return Math.Min(Math.Max(x, lo), hi); }

        public static double Gap(int gates)
        {
            int s = Math.Max(0, gates);
            if (s <= 12) return Math.Max(202, 252 - Math.Max(0, s - 4) * 1.35);
            if (s <= 30) return 241.2 - (s - 12) * 1.9;
            if (s <= 60) return 207 - (s - 30) * .85;
            if (s <= 100) return Math.Max(174, 181.5 - (s - 60) * .1875);
            if (s <= 500) return 174 - (s - 100) * .055;
            return 152 - Math.Min(1, (s - 500) / 500.0) * 26;
        }

        public static double Speed(int gates)
        {
            int s = Math.Max(0, gates);
            if (s <= 12) return 118 + s * 2.2;
            if (s < 29) return 144.4 + (s - 12) * 3;
            if (s <= 60) return 195.4 + (s - 29) * 2.8;
            if (s <= 100) return 282.2 + (s - 60) * .55;
            if (s <= 500) return 304.2 + (s - 100) * .1145;
            return 350 + Math.Min(1, (s - 500) / 500.0) * 100;
        }

        public static double Spacing(int score) { return Math.Max(222, 240 - Math.Max(0, score - 15) * .4); }

        public static double[] Range(double h, double g)
        {
            double lo = g * .5 + 46;
            return new[] { lo, Math.Max(lo, h - g * .5 - 110) };
        }

        /// <summary>SplitMix64, bit-identical to the Java and Swift versions.</summary>
        public sealed class Rng
        {
            private ulong state;
            public Rng(long seed) { state = unchecked((ulong)seed); }

            public ulong Next()
            {
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    ulong v = state;
                    v = (v ^ (v >> 30)) * 0xBF58476D1CE4E5B9UL;
                    v = (v ^ (v >> 27)) * 0x94D049BB133111EBUL;
                    return v ^ (v >> 31);
                }
            }

            public double Fraction() { return (Next() >> 11) / 9007199254740992.0; }
        }

        public static int Family(string w)
        {
            switch (w)
            {
                case "orchard": case "meadow": case "bamboo": case "jungle": return 0;
                case "lake": case "rain": case "waterfall": return 1;
                case "snow": case "aurora": return 2;
                case "mushrooms": case "fireflies": return 3;
                default: return 4;
            }
        }

        /// <summary>The order of worlds for one attempt: 18 stops, a new world every 29 gates, golden from 500.</summary>
        public sealed class Journey
        {
            public readonly string[] Order;

            public Journey(long seed, string previous)
            {
                Rng rng = new Rng(seed);
                List<string> route = new List<string>();
                while (route.Count < 18)
                {
                    List<string> bag = new List<string>(Worlds);
                    while (bag.Count > 0)
                    {
                        string last = route.Count == 0 ? previous : route[route.Count - 1];
                        List<int> choices = new List<int>();
                        for (int i = 0; i < bag.Count; i++)
                            if (bag[i] != last && (last == null || Family(bag[i]) != Family(last))) choices.Add(i);
                        if (choices.Count == 0)
                            for (int i = 0; i < bag.Count; i++) if (bag[i] != last) choices.Add(i);
                        if (choices.Count == 0)
                            for (int i = 0; i < bag.Count; i++) choices.Add(i);
                        int pick = choices[(int)(rng.Next() % (ulong)choices.Count)];
                        route.Add(bag[pick]);
                        bag.RemoveAt(pick);
                    }
                }
                Order = route.ToArray();
            }

            public string Theme(int score)
            {
                return score >= 500 ? "golden" : Order[Math.Min(Order.Length - 1, Math.Max(0, score) / 29)];
            }
        }

        public sealed class Gate
        {
            public string GeometryWorld;
            public List<double[]> LowerShape, UpperShape;
            public double WorldX, Bottom, Top, LeafY;
            public readonly int Variant;
            public bool Passed, Collected;
            /// <summary>Smallest clearance seen while Pip was inside the gate (observation only).</summary>
            public double Clearance = double.PositiveInfinity;

            internal Gate(double x, Plan p, int v)
            {
                WorldX = x;
                Bottom = p.Center - p.Gap / 2;
                Top = p.Center + p.Gap / 2;
                LeafY = p.Center + p.LeafOffset;
                Variant = v;
            }
        }

        public sealed class Plan
        {
            public double Center, Gap, Spacing, LeafOffset;
            public int Style;
            public bool Centered;
        }

        public sealed class Course
        {
            private readonly Rng rng;
            private double target = .5, previousStep;
            private int targetLife, narrowCooldown = 12, generated, flatSteps;
            private Plan last;

            public Course(long seed) { rng = new Rng(seed); }

            public Plan Next(int score, double h, bool first, bool recovering)
            {
                double normal = GameEngine.Gap(score);
                double[] b = Range(h, normal + 12);
                double span = b[1] - b[0], home = Clamp(h * .51, b[0], b[1]);
                double previous = last == null ? home : last.Center, center = previous, g = normal;
                int style = 0;
                bool leaving = last != null && last.Style == 1;
                narrowCooldown = Math.Max(0, narrowCooldown - 1);
                double spacing = GameEngine.Spacing(score) + (first || recovering ? 0 : rng.Fraction() * 24 - 8);
                if (first || recovering)
                {
                    center = first ? home : previous;
                    g = Math.Max(normal, 202);
                    targetLife = 0;
                }
                else
                {
                    if (targetLife <= 0 || Math.Abs(previous - (b[0] + target * span)) < 12)
                    {
                        double spread = score < 15 ? .25 : .47;
                        target = .5 + (rng.Fraction() * 2 - 1) * spread;
                        targetLife = 1 + (int)(rng.Fraction() * 4);
                    }
                    targetLife--;
                    double desired = b[0] + target * span, early = score < 8 ? 42 : score < 30 ? 65 : 105;
                    double free = Math.Max(.1, (spacing - Width) / Speed(score + 3)), motion = Jump * free * .72;
                    double overlap = ((last == null ? normal : last.Gap) + normal) * .5 - 2 * Radius - 25;
                    double limit = Math.Max(0, Math.Min(early, Math.Min(motion, overlap)));
                    double delta = (desired - previous) * (.55 + rng.Fraction() * .45) + (rng.Fraction() * 2 - 1) * 15;
                    double safe = leaving ? Math.Min(limit, 18) : limit;
                    center += Clamp(delta, -safe, safe);
                    if (flatSteps >= 2 && Math.Abs(center - previous) < 10 && !leaving)
                    {
                        double direction = previous < (b[0] + b[1]) / 2 ? 1 : -1;
                        center = previous + direction * Math.Min(limit, 20);
                        targetLife = 0;
                    }
                    center = Clamp(center, b[0], b[1]);
                    double step = Math.Abs(center - previous);
                    if (score >= 32 && narrowCooldown == 0 && step <= 18 && Math.Abs(previousStep) <= 18 && !leaving && rng.Fraction() < .55)
                    {
                        style = 1;
                        g = Math.Max(118, normal - (8 + rng.Fraction() * 10));
                        narrowCooldown = 10 + (int)(rng.Fraction() * 9);
                    }
                    else if (score >= 60 && step < 24 && !leaving && rng.Fraction() < .12)
                    {
                        style = 2;
                        g = normal + 12;
                    }
                }
                double shift = center - previous;
                spacing += Math.Min(32, Math.Max(0, Math.Abs(shift) - 60) * .65);
                bool centered = first || recovering || generated < 3 || style == 1;
                double leafRange = Math.Min(26, Math.Max(0, g * .5 - 45));
                Plan p = new Plan();
                p.Center = center;
                p.Gap = g;
                p.Spacing = spacing;
                p.Style = style;
                p.Centered = centered;
                p.LeafOffset = centered ? 0 : (rng.Fraction() * 2 - 1) * leafRange;
                flatSteps = Math.Abs(shift) < 3 ? flatSteps + 1 : 0;
                previousStep = shift;
                last = p;
                generated++;
                return p;
            }
        }
    }
}
