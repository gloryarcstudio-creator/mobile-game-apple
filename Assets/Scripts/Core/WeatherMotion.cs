using System;

namespace PipHop.Core
{
    /// <summary>Platform-free equations from the accepted 1.7 EnvironmentStyle model (Android WeatherMotion.java).</summary>
    public static class WeatherMotion
    {
        public sealed class Sample
        {
            public double X, Y, W, H, Angle, A, R = 1, G = 1, B = 1;
            public string Kind;
        }

        public static bool Night(string w) { return w == "aurora" || w == "mushrooms" || w == "fireflies"; }

        public static string Natural(string w)
        {
            switch (w)
            {
                case "snow": case "aurora": return "snow";
                case "rain": return "rain";
                case "orchard": return "petals";
                case "bamboo": case "jungle": return "leaves";
                case "mushrooms": case "fireflies": case "golden": return "fireflies";
                default: return "pollen";
            }
        }

        /// <summary>Resolves a wardrobe weather id ("weather-rain", null or "automatic") to a particle style.</summary>
        public static string Style(string id, string w)
        {
            if (id == null || id == "automatic") return Natural(w);
            return id.StartsWith("weather-", StringComparison.Ordinal) ? id.Substring(8) : id;
        }

        public static int Count(string s, bool low)
        {
            int n;
            switch (s)
            {
                case "clear": n = 0; break;
                case "rain": n = 72; break;
                case "snow": n = 64; break;
                case "petals": case "leaves": case "fireflies": n = 36; break;
                default: n = 32; break;
            }
            return low ? Math.Min(36, n) : n;
        }

        public static int Variant(int i) { return i % 8 < 3 ? 0 : i % 8 < 5 ? 1 : 2; }

        public static double Noise(int i, int salt)
        {
            unchecked
            {
                ulong v = (((ulong)(long)i * 0x9E3779B97F4A7C15UL) ^ (ulong)(long)salt) + 0x9E3779B97F4A7C15UL;
                v = (v ^ (v >> 30)) * 0xBF58476D1CE4E5B9UL;
                v = (v ^ (v >> 27)) * 0x94D049BB133111EBUL;
                v ^= v >> 31;
                return (v >> 11) / 9007199254740992.0;
            }
        }

        public static double Edge(double x, double margin)
        {
            double v = Math.Max(0, Math.Min(1, Math.Min(x, 1 - x) / margin));
            return v * v * (3 - 2 * v);
        }

        private static bool IsFinite(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }

        /// <summary>One weather particle. x,y are fractions of the view (y-up); w,h are reference units.</summary>
        public static void SampleParticle(string style, int i, double time, string theme, double aspect, Sample p)
        {
            string k = Style(style, theme);
            double t = IsFinite(time) ? Math.Min(1e9, Math.Max(0, time)) : 0;
            int layer = i % 8;
            double d = layer < 3 ? .05 + Noise(i, 3) * .18 : layer < 5 ? .4 + Noise(i, 3) * .22 : .82 + Noise(i, 3) * .18;
            double seed = Noise(i, 7), n = Noise(i, 11) * 2 * Math.PI, speed;
            switch (k)
            {
                case "rain": speed = .38 + d * .4; break;
                case "snow": speed = .022 + d * .052; break;
                case "leaves": case "petals": speed = .028 + d * .04; break;
                case "embers": speed = .022 + d * .026; break;
                default: speed = .009 + d * .012; break;
            }
            double travel = t * speed / 1.24 + seed, cycle = Math.Floor(travel), phase = travel - cycle;
            double sx = -.10 + Noise(i, unchecked(19 + (int)cycle * 13)) * 1.20;
            double breeze = Math.Sin(t * .19 + n) * .012 + Math.Sin(t * .43 + n * 1.7) * .006;
            p.X = p.Y = .5;
            p.W = p.H = 2;
            p.A = p.Angle = 0;
            p.Kind = k;
            switch (k)
            {
                case "rain":
                    p.X = sx - phase * (.16 + d * .09) + Math.Sin(t * .23) * .008;
                    p.Y = 1.12 - phase * 1.24;
                    p.W = 1.25 + d * 1.45;
                    p.H = 16 + d * 20;
                    p.Angle = -Math.Atan((.16 + d * .09) * Math.Max(.2, Math.Min(3, aspect)) / 1.24);
                    p.A = .52 + d * .35;
                    break;
                case "snow":
                    p.X = sx + (phase - .5) * .12 + breeze * (.45 + d) + Math.Sin(t * (.4 + d * .36) + n) * .012;
                    p.Y = 1.12 - phase * 1.24;
                    p.W = 4 + d * 14;
                    p.H = p.W * (.94 + .06 * Math.Sin(n));
                    p.Angle = t * (.15 + d * .22) + n;
                    p.A = .66 + d * .3;
                    break;
                case "petals":
                case "leaves":
                    p.X = sx + (phase - .5) * .19 + breeze * 2 + Math.Sin(t * (.55 + d * .2) + n) * .018;
                    p.Y = 1.12 - phase * 1.24;
                    double size = 6 + d * 8.5;
                    p.W = size * (.55 + .45 * Math.Abs(Math.Sin(t * .9 + n)));
                    p.H = size * (k == "petals" ? .8 : 1.2);
                    p.Angle = n + Math.Sin(t * (.6 + d * .3) + n) * 1.1;
                    p.A = .62 + d * .3;
                    break;
                case "pollen":
                case "embers":
                    p.X = sx + breeze + Math.Sin(t * .32 + n) * .022;
                    p.Y = -.12 + phase * 1.24;
                    p.W = k == "embers" ? 4.5 + d * 5.5 : 3.5 + d * 4.5;
                    p.H = p.W;
                    p.A = (.48 + d * .35) * (.8 + .2 * Math.Sin(t * .63 + n));
                    break;
                case "fireflies":
                    p.X = .07 + Noise(i, 23) * .86 + Math.Sin(t * (.21 + d * .13) + n) * .025;
                    p.Y = .1 + Noise(i, 29) * .46 + Math.Sin(t * .28 + n * 1.7) * .021;
                    p.W = p.H = 7.5 + d * 7.5;
                    double glow = .5 + .5 * Math.Sin(t * (.7 + Noise(i, 31) * .5) + n);
                    p.A = (.52 + d * .4) * (.4 + .6 * glow * glow);
                    break;
            }
            p.A *= Edge(p.X, .085) * Edge(p.Y, .085);
            bool night = Night(theme);
            p.R = p.G = p.B = 1;
            switch (k)
            {
                case "rain": p.R = night ? .56 : .69; p.G = night ? .75 : .82; p.B = night ? .88 : .87; break;
                case "snow": p.R = night ? .75 : .96; p.G = night ? .86 : .98; break;
                case "petals": p.R = night ? .87 : 1; p.G = night ? .71 : .72; p.B = night ? .94 : .77; break;
                case "leaves":
                    if (theme == "canyon" || theme == "golden") { p.R = .95; p.G = .65; p.B = .3; }
                    else { p.R = night ? .48 : .69; p.G = night ? .7 : .81; p.B = night ? .65 : .36; }
                    break;
                case "embers": p.G = night ? .59 : .7; p.B = night ? .33 : .38; break;
                case "fireflies":
                    p.R = theme == "mushrooms" ? .52 : 1;
                    p.G = theme == "mushrooms" ? .91 : .88;
                    p.B = theme == "mushrooms" ? .91 : .48;
                    break;
                default: p.R = night ? .68 : 1; p.G = night ? .83 : .91; p.B = night ? 1 : .67; break;
            }
        }

        private static bool Is(string w, string a, string b, string c) { return w == a || w == b || w == c; }

        /// <summary>
        /// One scenery sprite (mist, beam, bird, ripple, butterfly, aurora, glint, waterfall) of a painting.
        /// x,y,w,h are fractions of the painting (y-up); alpha 0 means "not present for this index".
        /// </summary>
        public static void Scenery(string theme, int i, double t, Sample p)
        {
            double n = i, seed = Noise(i, 47);
            bool night = Night(theme);
            p.Kind = "mist";
            p.X = .5; p.Y = .75; p.W = .5; p.H = .035;
            p.Angle = p.A = 0;
            p.R = p.G = p.B = 1;
            if (i >= 12)
            {
                if (Is(theme, "rain", "lake", "waterfall"))
                {
                    p.Kind = "ripple";
                    double life = t * (.34 + seed * .18) + seed, phase = life - Math.Floor(life);
                    p.X = theme == "rain" ? .55 + (seed - .5) * .16 : theme == "waterfall" ? .65 + (seed - .5) * .10 : .28 + seed * .42;
                    p.Y = theme == "rain" ? .15 + Noise(i, 59) * .035 : theme == "waterfall" ? .24 + Noise(i, 59) * .025 : .23 + Noise(i, 59) * .07;
                    p.W = .008 + phase * .052;
                    p.H = p.W * .22;
                    p.A = .48 * Math.Sin(phase * Math.PI);
                    p.R = .72; p.G = .92;
                }
                else if (i < 15 && (theme == "orchard" || theme == "meadow" || theme == "bamboo" || theme == "jungle" || theme == "golden"))
                {
                    p.Kind = "butterfly";
                    p.X = .12 + seed * .76 + Math.Sin(t * .28 + n) * .035;
                    p.Y = .12 + Noise(i, 61) * .11 + Math.Sin(t * .65 + n) * .012;
                    p.W = .019 * (.35 + .65 * Math.Abs(Math.Sin(t * 3.5 + n)));
                    p.H = .009;
                    p.Angle = Math.Sin(t * .6 + n) * .15;
                    p.A = .68;
                    p.G = theme == "jungle" ? .7 : .84;
                    p.B = .42;
                }
            }
            else if (i < 4)
            {
                bool mist = theme == "rain" || theme == "lake" || theme == "bamboo" || theme == "waterfall" || theme == "mushrooms";
                double travel = t * (theme == "islands" ? .012 : .004 + seed * .003) + seed, phase = travel - Math.Floor(travel);
                p.X = -.75 + phase * 2.5;
                p.Y = (mist ? .24 : .74) + n * (mist ? .035 : .045) + Math.Sin(t * .1 + n) * .008;
                p.W = mist ? .90 : .65;
                p.H = mist ? .045 : .028;
                p.A = (mist ? .2 : .18) * Edge(phase, .16);
                if (night) { p.R = .43; p.G = .63; p.B = .82; p.A *= .85; }
                if (theme == "aurora")
                {
                    p.Kind = "aurora";
                    p.X = .25 + n * .17 + Math.Sin(t * .09 + n) * .025;
                    p.Y = .84 + n * .035 + Math.Sin(t * .15 + n) * .014;
                    p.W = .75;
                    p.H = .04 + Math.Sin(t * .16 + n) * .012;
                    p.Angle = .25 + Math.Sin(t * .12 + n) * .16;
                    p.R = i % 2 == 0 ? .32 : .59;
                    p.G = i % 2 == 0 ? .95 : .48;
                    p.B = .82;
                    p.A = .15 + .055 * Math.Sin(t * .23 + n);
                }
            }
            else if (theme == "lake")
            {
                p.Kind = "glint";
                p.X = .25 + seed * .5 + Math.Sin(t * .25 + n) * .007;
                p.Y = .23 + Noise(i, 53) * .085;
                p.W = .016 + seed * .035;
                p.H = .0015;
                p.A = .56 * Math.Pow(Math.Max(0, Math.Sin(t * (.6 + seed * .4) + n * 1.9)), 2);
                p.R = .83; p.G = .96;
            }
            else if (theme == "waterfall")
            {
                p.Kind = "waterfall";
                double flow = t * (.13 + seed * .04) + seed, phase = flow - Math.Floor(flow);
                p.Y = .465 - phase * .2;
                p.X = .6 + seed * .035 + (p.Y - .265) * .1;
                p.W = .0035 + seed * .003;
                p.H = .022;
                p.A = .52 * Edge(phase, .18);
                p.R = .8; p.G = .96;
            }
            else if (i < 7 && !night && theme != "rain")
            {
                p.Kind = "beam";
                p.X = .72 + (n - 4) * .065 + Math.Sin(t * .11 + n) * .008;
                p.Y = .66;
                p.W = .028 + seed * .018;
                p.H = .53;
                p.Angle = -.22;
                p.A = .04 + .025 * (.5 + .5 * Math.Sin(t * .19 + n));
                p.G = .95; p.B = .72;
            }
            else if (i < 9 && (theme == "meadow" || theme == "orchard" || theme == "canyon" || theme == "islands" || theme == "jungle" || theme == "golden" || theme == "bamboo" || theme == "snow"))
            {
                p.Kind = "bird";
                double flight = t * .012 + seed, phase = flight - Math.Floor(flight);
                p.X = -.12 + phase * 1.24;
                p.Y = .67 + seed * .12 + Math.Sin(t * .7 + n) * .003;
                p.W = .017 + seed * .006;
                p.H = p.W * (.20 + .35 * (.5 + .5 * Math.Sin(t * 4 + n)));
                p.A = .42 * Edge(phase, .15);
                p.R = .25; p.G = .39; p.B = .43;
            }
        }
    }
}
