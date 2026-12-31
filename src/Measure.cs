using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Leistenhelden;

/// <summary>Messlauf mit einem echten Spielstand: --kampf save.json [Minuten] [Startwert] [Stufen darüber]. Zeigt je Held, was er einsteckt und woher die Heilung kommt.</summary>
static class Measure
{
    /// <summary>Speicher mit einem echten Spielstand: spielt zehn Minuten mit Anzeige durch. --speicher save.json</summary>
    public static unsafe int Memory(string file)
    {
        if (Save.FromJson(File.ReadAllText(file)) is not { } s) return 1; s.Set.Sound = 0; var g = new Game(s, 5); g.T.Width = 2560; g.T.H = new float[854]; g.T.HudY = 900; g.StartStage(); var r = new Renderer(g); var px = new uint[2560 * 230]; void Say(string t) { using var p = System.Diagnostics.Process.GetCurrentProcess(); Console.WriteLine($"{t}: lebt {GC.GetTotalMemory(false) / 1048576} MB, Haufen {GC.GetGCMemoryInfo().TotalCommittedBytes / 1048576} MB, Prozess {p.WorkingSet64 / 1048576} MB, erzeugt {GC.GetTotalAllocatedBytes() / 1048576} MB, Läufe {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}, Figuren {Wear.Count}"); }
        fixed (uint* p = px) { var c = new Canvas((IntPtr)p, 2560, 230); for (int i = 0; i <= 30 * 600; i++) { g.Tick(1 / 30.0); r.Tick(1 / 30.0); if (i % 2 == 0) { Array.Clear(px); r.Draw(c); } if (i % 3600 == 0) Say($"{i / 1800} min"); } }
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); Say("aufgeräumt");
        // Menü: echtes Fenster außerhalb des Bildschirms, alle Seiten und Helden reihum
        var menu = new Panel(null, g) { ShowActivated = false, WindowStartupLocation = System.Windows.WindowStartupLocation.Manual, Left = -9000, Top = 0 }; menu.Show(); void Pump() => System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        for (int round = 0; round < 6; round++) { for (int i = 0; i < 16; i++) { menu.ShowHero(round * 16 + i); menu.ShowTab(i); for (int k = 0; k < 9; k++) { menu.Live(.15); Pump(); } } Say($"Menü Runde {round + 1}, Bilder {Panel.Images}"); }
        menu.Hide(); Pump(); for (int i = 0; i < 2; i++) { var w = System.Diagnostics.Stopwatch.StartNew(); Panel.Tidy(); double ms = w.Elapsed.TotalMilliseconds; GC.WaitForPendingFinalizers(); Pump(); Say($"Menü zu ({ms:0} ms)"); } menu.ShowTab(15); menu.Show(); Pump(); Say("wieder offen"); return 0;
    }
    /// <summary>Eine Menüseite mit einem echten Spielstand als Bild: --seite save.json Nummer bild.png</summary>
    public static int Page(string file, int tab, string to)
    {
        if (Save.FromJson(File.ReadAllText(file)) is not { } s) return 1; var g = new Game(s, 5) { Visual = false }; g.StartStage(); var p = new Panel(null, g); var w = System.Diagnostics.Stopwatch.StartNew(); p.ShowTab(tab); double first = w.Elapsed.TotalMilliseconds; w.Restart(); p.ShowTab(tab); Console.WriteLine($"Seite {tab}: {first:0} ms, danach {w.Elapsed.TotalMilliseconds:0} ms");
        var root = (System.Windows.FrameworkElement)p.Content; root.Measure(new(p.Width, p.Height)); root.Arrange(new(0, 0, p.Width, p.Height)); root.UpdateLayout(); var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)p.Width, (int)p.Height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); b.Render(root); var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); using var f = File.Create(to); e.Save(f); return 0;
    }
    public static int Run(string[] a)
    {
        double min = a.Length > 2 ? double.Parse(a[2]) : 60; int seed = a.Length > 3 ? int.Parse(a[3]) : 1, up = a.Length > 4 ? int.Parse(a[4]) : 0; if (Save.FromJson(File.ReadAllText(a[1])) is not { } s) return 1;
        s.AutoAdvance = false; s.Stage = Math.Min(s.MaxStage, s.Stage) + up; s.MaxStage = Math.Max(s.MaxStage, s.Stage); s.EventIn = 1e9; s.AutoDungeon = -1; var g = new Game(s, seed) { Visual = false }; g.StartStage();
        foreach (int c in s.Party) { var h = s.Heroes[c]; double now = HeroStats.Of(s, h).Score; var better = s.Bag.Where(i => Game.Fits(h, i)).Select(i => (i, g: HeroStats.Of(s, h, i).Score / now - 1)).Where(x => x.g > Game.Worth).OrderByDescending(x => x.g).Take(3); Console.WriteLine($"  Beutel für {Data.Classes[c].Name}: " + string.Join(", ", better.Select(x => $"{Data.ItemName(x.i)} +{x.g * 100:0} %")) + " · auffrischbar: " + string.Join(", ", h.Gear.OfType<Item>().Where(i => i.Level < s.MaxStage && g.CanRefresh(i)).Select(i => $"{i.Slot} {i.Level}"))); }
        Console.WriteLine("  Training kostet " + string.Join(" / ", Enumerable.Range(0, 6).Select(i => Fmt.N(g.UpgradeCostOf(i)))) + $", Gold {Fmt.N(s.Gold)}");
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
