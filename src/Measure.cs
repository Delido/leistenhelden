using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Leistenhelden;

/// <summary>Messlauf mit einem echten Spielstand: --kampf save.json [Minuten] [Startwert] [Stufen darüber]. Zeigt je Held, was er einsteckt und woher die Heilung kommt.</summary>
static class Measure
{
    public static int Run(string[] a)
    {
        double min = a.Length > 2 ? double.Parse(a[2]) : 60; int seed = a.Length > 3 ? int.Parse(a[3]) : 1, up = a.Length > 4 ? int.Parse(a[4]) : 0; if (Save.FromJson(File.ReadAllText(a[1])) is not { } s) return 1;
        s.AutoAdvance = false; s.Stage = Math.Min(s.MaxStage, s.Stage) + up; s.MaxStage = Math.Max(s.MaxStage, s.Stage); s.EventIn = 1e9; s.AutoDungeon = -1; var g = new Game(s, seed) { Visual = false }; g.StartStage();
        var sum = new Dictionary<(int, string), double>(); var hits = new Dictionary<int, List<double>>(); var low = new Dictionary<int, double>(); var fell = new Dictionary<int, int>(); double fight = 0; int swings = 0; var last = new Dictionary<int, bool>(); var side = new Dictionary<int, int>();
        g.Meter = (h, by, v) => { sum[(h.Cls, by)] = sum.GetValueOrDefault((h.Cls, by)) + v; if (by is "-Treffer" or "-Boss") { if (!hits.TryGetValue(h.Cls, out var l)) hits[h.Cls] = l = new(); l.Add(v); } };
        long st0 = s.StagesCleared; int wipes = 0; bool dead = false; const double dt = 1 / 30.0; for (int i = 0; i < min * 60 * 30; i++)
        {
            if (s.Stage != s.MaxStage) s.Stage = s.MaxStage; g.Tick(dt); bool now = g.Phase == Phase.Dead; if (now && !dead) wipes++; dead = now; if (g.Phase != Phase.Fight) continue; fight += dt;
            foreach (var h in g.Heroes) { double f = h.Hp / h.MaxHp; low[h.Cls] = low.GetValueOrDefault(h.Cls) + f * dt; if (last.GetValueOrDefault(h.Cls, true) && !h.Alive) fell[h.Cls] = fell.GetValueOrDefault(h.Cls) + 1; last[h.Cls] = h.Alive; int z = f < .5 ? -1 : f > .85 ? 1 : 0; if (z != 0 && side.GetValueOrDefault(h.Cls, 1) != z) { side[h.Cls] = z; swings++; } }
        }
        Console.WriteLine($"Stufe {Data.StageName(s.Stage)} · {min:0} min, davon Kampf {fight / 60:0} min · geschafft {s.StagesCleared - st0} · Gruppe gefallen {wipes} · Balken pendelt {swings / (fight / 60):0.0}x je min");
        foreach (var h in g.Heroes)
        {
            var l = hits.GetValueOrDefault(h.Cls) ?? new(); l.Sort(); double P(double q) => l.Count == 0 ? 0 : l[(int)((l.Count - 1) * q)] * 100; double inn = sum.Where(x => x.Key.Item1 == h.Cls && x.Key.Item2 is "-Treffer" or "-Boss" && x.Key.Item1 == h.Cls).Sum(x => x.Value) / fight * 100, ward = sum.GetValueOrDefault((h.Cls, "-Schild")) / fight * 100;
            var heal = sum.Where(x => x.Key.Item1 == h.Cls && x.Key.Item2[0] != '-').OrderByDescending(x => x.Value).Select(x => $"{x.Key.Item2} {x.Value / fight * 100:0.0}"); Console.WriteLine($"  {h.Name,-11} Schaden {inn,5:0.0} %/s (Schild fängt {ward:0.0}) · Treffer mittel {P(.5):0} %, hart {P(.95):0} %, max {P(1):0} % · Leben im Mittel {low.GetValueOrDefault(h.Cls) / fight * 100:0} % · gefallen {fell.GetValueOrDefault(h.Cls)} · Heilung %/s: {string.Join(", ", heal)}");
        }
        return 0;
    }
}
