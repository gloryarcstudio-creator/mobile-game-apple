package com.protekgames.piphop;
import java.io.*;
public final class Trace {
    static long first(String world) { for (long s = 1000; ; s++) if (new GameEngine.Journey(s, null).order[0].equals(world)) return s; }
    public static void main(String[] a) throws Exception {
        try (PrintWriter out = new PrintWriter(new FileWriter(a[1]))) {
            WeatherMotion.Sample p = new WeatherMotion.Sample();
            String[] themes = java.util.Arrays.copyOf(GameEngine.WORLDS, 14); themes[13] = "golden";
            for (String theme : themes) for (int i = 0; i < 18; i++) for (double t : new double[]{0, 3.7, 12.25, 61.5, 300.125}) {
                WeatherMotion.scenery(theme, i, t, p);
                out.println(theme + "," + i + "," + t + "," + p.kind + "," + p.x + "," + p.y + "," + p.w + "," + p.h + "," + p.angle + "," + p.a + "," + p.r + "," + p.g + "," + p.b);
            }
        }
        try (PrintWriter out = new PrintWriter(new FileWriter(a[0]))) {
            long[] seeds = {1L, 17L, 123456789L, -5L, 0x7fffffffffffL, 99L, first("orchard"), first("snow"), first("mushrooms")};
            double[] heights = {693, 844, 932, 844, 760, 844, 844, 800, 900};
            for (int run = 0; run < seeds.length; run++) {
                GameEngine e = new GameEngine();
                e.resize(heights[run]);
                e.start(seeds[run], run % 2 == 0 && run < 6 ? "orchard" : null);
                e.begin();
                double t = 0; e.frame(t, false);
                for (int f = 1; f <= 9000; f++) {
                    t += 1.0 / 60;
                    if (e.phase == GameEngine.Phase.OVER) {
                        if (!e.continued) { e.continueRun(); e.begin(); e.frame(t, false); }
                        else break;
                    }
                    GameEngine.Gate next = null;
                    for (GameEngine.Gate g : e.gates) if (g.worldX - e.distance + 80 > 109.2 - 16.5) { next = g; break; }
                    double aim = next == null ? e.height * .5 : (next.bottom + next.top) / 2 - 14;
                    // A deliberately imperfect pilot after gate 70 so that runs end in a collision.
                    if (e.score > 70 + run * 9) aim -= 60;
                    if (e.y < aim && e.velocity < 40) e.hop();
                    e.frame(t, false);
                    if (f % 6 == 0 || e.phase == GameEngine.Phase.OVER)
                        out.println(seeds[run] + "," + heights[run] + "," + (run % 2 == 0 && run < 6 ? "orchard" : "-") + "," + run + "," + f + "," + e.phase.ordinal() + "," + e.score + "," + e.leaves + "," + e.streak + "," + e.gates.size() + "," + e.world() + "," + e.y + "," + e.distance + "," + e.velocity);
                }
            }
        }
    }
}
