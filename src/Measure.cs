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
        fixed (uint* p = px) { var c = new Canvas((IntPtr)p, 2560, 230); long tick = 0, show = 0; for (int i = 0; i <= 30 * 600; i++) { long b0 = GC.GetAllocatedBytesForCurrentThread(); g.Tick(1 / 30.0); r.Tick(1 / 30.0); long b1 = GC.GetAllocatedBytesForCurrentThread(); tick += b1 - b0; if (i % 2 == 0) { Array.Clear(px); r.Draw(c); show += GC.GetAllocatedBytesForCurrentThread() - b1; } if (i == 30 * 600) Console.WriteLine($"erzeugt von: Spiel {tick >> 20} MB, Anzeige {show >> 20} MB, davon {Sprite.Built} neue Figurenbilder {Sprite.Waste >> 20} MB"); if (i % 3600 == 0) Say($"{i / 1800} min"); } }
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); Say("aufgeräumt");
        // Menü: echtes Fenster außerhalb des Bildschirms, alle Seiten und Helden reihum
        var menu = new Panel(null, g) { ShowActivated = false, WindowStartupLocation = System.Windows.WindowStartupLocation.Manual, Left = -9000, Top = 0 }; menu.Show(); void Pump() => System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        for (int round = 0; round < 6; round++) { for (int i = 0; i < 16; i++) { menu.ShowHero(round * 16 + i); menu.ShowTab(i); for (int k = 0; k < 9; k++) { menu.Live(.15); Pump(); } } Say($"Menü Runde {round + 1}, Bilder {Panel.Images}"); }
        menu.Hide(); Pump(); for (int i = 0; i < 2; i++) { var w = System.Diagnostics.Stopwatch.StartNew(); Panel.Tidy(); double ms = w.Elapsed.TotalMilliseconds; GC.WaitForPendingFinalizers(); Pump(); Say($"Menü zu ({ms:0} ms)"); } menu.ShowTab(15); menu.Show(); Pump(); Say("wieder offen"); return 0;
    }
    /// <summary>Bilder der kleinen Bühne auf nachgestellten Leisten: --klein Ordner. Dazu, was auf den echten Bildschirmen frei wäre.</summary>
    public static unsafe int Little(string dir)
    {
        Directory.CreateDirectory(dir); for (int i = 0; i < System.Windows.Forms.Screen.AllScreens.Length; i++) { var t = TaskbarScanner.Scan(i, 3, false); var q = t.Small(true); Console.WriteLine($"Bildschirm {i}: {t.Source}, Pille {t.HudX}+{t.HudW}, frei {t.FreeX}+{t.FreeW}, Bühne {q.Show} {q.StageX}+{q.StageW}, Höhe {q.Stage!.Height}, Kante {t.Edge} von {t.BarTop}"); }
        foreach (bool flat in new[] { false, true })
        {
            const int W = 2560, over = 172; int bar = flat ? 48 : 58, H = over + bar; var full = new Terrain { Width = W, Height = H, BarTop = over, GroundY = flat ? over : H - 9, Edge = flat ? over : over - 8, HudX = flat ? 560 : 620, HudY = over + (flat ? 3 : 2), HudH = flat ? 42 : 46, H = new float[853], FreeX = flat ? 10 : 200, FreeW = flat ? 540 : 410, Source = "Demo" };
            var rows = new List<(string, uint[])>(); void Shot(Cover mode, int act, int kind, string name)
            {
                var g = new Game(Save.New(), 5 + act); var s = g.S; s.Set.Sound = 0; s.BestStage = 90; s.MaxStage = s.Stage = act * 10 + (kind == 2 ? 9 : 3); s.Party = [0, 4, 3, 1, 2]; s.EventIn = 1e9; foreach (var h in s.Heroes) { h.Level = 60; g.PickPath(h, 1); } g.T = mode is Cover.Small or Cover.Hide ? full.Small(mode == Cover.Small) : full; g.StartStage(); var r = new Renderer(g) { Behind = true, Clear = mode == Cover.Clear }; var px = new uint[W * H];
                fixed (uint* p = px)
                {
                    var c = new Canvas((IntPtr)p, W, H); void Step() { foreach (var h in g.Heroes) { h.MaxHp = 1e9; h.Hp = 7e8; h.Atk = kind == 2 && g.Encounter < g.Encounters - 1 ? 1e7 : 50; } g.Tick(1 / 30.0); r.Tick(1 / 30.0); r.Draw(c); }
                    for (int i = 0; i < 9000 && !(kind == 0 ? g.Phase == Phase.Walk && g.PhaseT > 1.6 : g.Phase == Phase.Fight && g.PhaseT > 3 && (kind == 1 || g.Mobs.Any(m => m.Boss && m.Alive))); i++) Step(); for (int i = 0; i < 40; i++) Step();
                    for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        // Nachgestellt: oben ein Editor mit Statuszeile, unten Leiste mit Symbolen
                        uint back = y < full.Edge ? y > full.Edge - 24 ? 0xFF0A62A8 : y / 20 % 2 == 0 && x % 11 < 7 && x % 900 < 620 && y % 20 is > 4 and < 13 ? 0xFF6A7A90 : 0xFF1E1F26 : flat ? 0xFF20232B : 0xFF2A3A5A; if (y >= over) { bool icon = x is > 1060 and < 1500 && (x - 1060) % 48 is > 8 and < 40 && y - over is > 8 and < 40, isle = !flat && (x is > 1040 and < 1510 || x is > 10 and < 190 || x > 2280) && y - over is > 1 and < 48; if (icon) back = Sprites.Mix(0xFF4FA4F7, 0xFFF0B060, (x - 1060) / 48 % 5 / 4.0); else if (isle) back = 0xFF14151C; }
                        uint v = px[y * W + x], ia = 255 - (v >> 24); uint C(int sh) => Math.Min(255, (v >> sh & 255) + (back >> sh & 255) * ia / 255) << sh; px[y * W + x] = 0xFF000000 | C(16) | C(8) | C(0);
                    }
                }
                rows.Add((name, px));
            }
            Shot(Cover.Stay, 0, 1, "normal"); Shot(Cover.Small, 0, 0, "klein-lauf"); Shot(Cover.Small, 1, 1, "klein-kampf"); Shot(Cover.Small, 5, 2, "klein-boss"); Shot(Cover.Hide, 0, 1, "aus"); Shot(Cover.Clear, 0, 1, "durchsichtig");
            foreach (var (n, px) in rows) { var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(System.Windows.Media.Imaging.BitmapSource.Create(W, H, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, px, W * 4))); using var f = File.Create(Path.Combine(dir, (flat ? "windows-" : "smooth-") + n + ".png")); e.Save(f); }
        }
        return 0;
    }
    /// <summary>Eine Menüseite mit einem echten Spielstand als Bild: --seite save.json Nummer bild.png</summary>
    /// <summary>Bilder aller Feste: Leiste über dunklem Fenster, kleine Bühne und die Auftragsseite vor und nach dem Auspacken</summary>
    public static unsafe int Party(string dir)
    {
        Directory.CreateDirectory(dir); var days = new (string Name, DateTime At)[] { ("silvester", new(2026, 12, 31, 21, 0, 0)), ("mitternacht", new(2027, 1, 1, 0, 3, 0)), ("valentin", new(2027, 2, 14, 12, 0, 0)), ("ostern", new(2027, 3, 28, 12, 0, 0)), ("sommer", new(2027, 6, 21, 12, 0, 0)), ("halloween", new(2027, 10, 31, 20, 0, 0)), ("weihnachten", new(2027, 12, 5, 18, 0, 0)), ("zeitlimit", new(2027, 9, 9)), ("zeitum", new(2027, 9, 9)) };
        foreach (var (name, at) in days) foreach (bool small in new[] { false, true })
        {
            const int W = 1920, over = 172, H = over + 48; var full = new Terrain { Width = W, Height = H, BarTop = over, GroundY = over, Edge = over, HudX = 560, HudY = over + 3, HudH = 42, H = new float[W / 3], FreeX = 10, FreeW = 540, Source = "Demo" }; var g = new Game(Save.New(), 7) { Calendar = () => at }; var s = g.S; s.Set.Sound = 0; s.BestStage = 90; s.MaxStage = s.Stage = 3; s.Party = [0, 4, 3, 1, 2]; s.EventIn = 1e9; foreach (var h in s.Heroes) h.Level = 40; g.T = small ? full.Small(true) : full; g.StartStage(); var r = new Renderer(g); var px = new uint[W * H];
            fixed (uint* p = px)
            {
                var c = new Canvas((IntPtr)p, W, H); double draw = 0; int n = 0; bool slow = name.StartsWith("zeit"); double until = name == "zeitum" ? 0 : 14; int stop = 0; for (int i = 0; i < (slow ? 9000 : 380); i++) { if (slow && stop == 0 && (until > 0 ? g.TimeLeft >= 0 && g.TimeLeft < until : g.Phase == Phase.Dead && g.PhaseT > .8)) stop = i; if (slow) { if (stop > 0 && i > stop + 1) break; if (stop > 0) i = Math.Max(i, 350); } foreach (var h in g.Heroes) { h.MaxHp = 1e9; h.Hp = 7e8; h.Atk = slow ? 0 : 60; } g.Tick(1 / 30.0); r.Tick(1 / 30.0); if (i < 330) continue; var w = System.Diagnostics.Stopwatch.StartNew(); r.Draw(c); if (i >= 350) { draw += w.Elapsed.TotalMilliseconds; n++; } }
                Console.WriteLine($"{name}{(small ? " klein" : "")}: {draw / n:0.0} ms je Bild"); for (int i = 0; i < px.Length; i++) { uint v = px[i], back = i / W >= over ? 0xFF20232B : 0xFF1E2232, ia = 255 - (v >> 24); uint C(int sh) => Math.Min(255, (v >> sh & 255) + (back >> sh & 255) * ia / 255) << sh; px[i] = 0xFF000000 | C(16) | C(8) | C(0); }
                using var b = new System.Drawing.Bitmap(W, H, W * 4, System.Drawing.Imaging.PixelFormat.Format32bppArgb, (IntPtr)p); b.Save(Path.Combine(dir, name + (small ? "-klein" : "") + ".png")); if (name == "mitternacht") for (int k = 0; k < 4; k++) { for (int i = 0; i < 22; i++) { g.Tick(1 / 30.0); r.Tick(1 / 30.0); } r.Draw(c); for (int i = 0; i < px.Length; i++) if (px[i] >> 24 < 255) { uint v = px[i], ia = 255 - (v >> 24); uint C(int sh) => Math.Min(255, (v >> sh & 255) + ((0xFF1E2232 >> sh) & 255) * ia / 255) << sh; px[i] = 0xFF000000 | C(16) | C(8) | C(0); } b.Save(Path.Combine(dir, $"mitternacht{(small ? "-klein" : "")}{k}.png")); }
            }
            if (small) continue; var pg = new Panel(null, g); g.Visual = false; pg.ShowTab(4); Snap(pg, Path.Combine(dir, name + "-menue.png")); if (name != "weihnachten") continue; static System.Windows.Controls.Button? Find(System.Windows.DependencyObject o) { if (o is System.Windows.Controls.Button q && System.Windows.Automation.AutomationProperties.GetName(q) == "Geschenk auspacken") return q; for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) if (Find(System.Windows.Media.VisualTreeHelper.GetChild(o, i)) is { } r) return r; return null; } var go = Find((System.Windows.DependencyObject)pg.Content); go?.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Console.WriteLine($"{(go != null && s.Gifts.Count == 1 && g.GiftNow == null ? "OK    " : "FEHLER")} Geschenk per Klick ausgepackt"); Snap(pg, Path.Combine(dir, name + "-offen.png"));
        }
        return 0;
    }
    static void Snap(Panel p, string to)
    {
        var root = (System.Windows.FrameworkElement)p.Content; root.Measure(new(p.Width, p.Height)); root.Arrange(new(0, 0, p.Width, p.Height)); root.UpdateLayout(); var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)p.Width, (int)p.Height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); b.Render(root); var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); using var f = File.Create(to); e.Save(f);
    }
    /// <summary>Alle möglichen Gruppen gegen jeden Weltboss: Wer hilft wirklich? --gruppen save.json</summary>
    public static int Teams(string file)
    {
        string json = File.ReadAllText(file); var s0 = Save.FromJson(json)!; int slots = Data.PartySlots(s0.BestStage); var who = Enumerable.Range(0, 9).Where(c => Data.Classes[c].UnlockStage <= s0.BestStage).ToArray();
        var all = Enumerable.Range(0, 1 << who.Length).Where(b => System.Numerics.BitOperations.PopCount((uint)b) == slots).Select(b => who.Where((_, i) => (b >> i & 1) == 1).OrderBy(c => Data.Guard(c)).ThenBy(c => Data.Classes[c].Range).ToArray()).ToList();
        double Try(int[] team, int kind) { double sum = 0; for (int seed = 0; seed < 3; seed++) { var s = Save.FromJson(json)!; s.EventIn = 1e9; s.AutoDungeon = -1; var g = new Game(s, 70 + seed) { Visual = false, Today = () => (5, kind) }; s.WorldDay = 5; s.WorldKind = kind; s.WorldHp = 1; s.WorldTries = 1; s.WorldPaid = 4; s.WorldLvl = 0; g.StartStage(); s.WorldTeam = [.. team]; g.EnterWorld(); for (int i = 0; i < 12000 && g.Run != null && g.Phase != Phase.Dead; i++) g.Tick(1 / 30.0); sum += 1 - s.WorldHp; } return sum / 3 * 100; }
        for (int k = 0; k < 7; k++)
        {
            int kind = k; var r = all.AsParallel().Select(t => (Team: t, P: Try(t, kind))).OrderByDescending(x => x.P).ToList(); double own = Try(s0.Party.ToArray(), kind), mean = r.Average(x => x.P); string N(int c) => Data.Classes[c].Name[..4];
            Console.WriteLine($"{Titans.All[k].Place.Name}: eigene {own:0} %, Schnitt {mean:0} %, beste {r[0].P:0} % {string.Join("+", r[0].Team.Select(N))}, schlechteste {r[^1].P:0} %, empfohlen {Try(Titans.Quirks[k].Best.Where(who.Contains).Concat(s0.Party).Distinct().Take(slots).OrderBy(c => Data.Guard(c)).ThenBy(c => Data.Classes[c].Range).ToArray(), kind):0} % | passende 0-3: {string.Join("/", Enumerable.Range(0, 4).Select(z => r.Where(x => Titans.Match(kind, x.Team) == z).Select(x => x.P).DefaultIfEmpty(0).Average().ToString("0")))} | " + string.Join(" ", who.Select(c => (c, V: r.Where(x => x.Team.Contains(c)).Average(x => x.P) / mean)).OrderByDescending(x => x.V).Select(x => $"{N(x.c)} {x.V:0.00}")));
        }
        return 0;
    }
    /// <summary>Wie viel Leben nimmt ein Spielstand den Weltbossen ab? --riesen save.json [Stufe des Bosses] [nur dieser Wochentag, -1 = alle] [vorher: erst ausrüsten und trainieren] [passend: mit den Helden, die der Boss verlangt]</summary>
    public static int Giants(string[] a)
    {
        int at = 0, lvl = a.Length > 2 ? int.Parse(a[2]) : 0, only = a.Length > 3 ? int.Parse(a[3]) : -1; bool prep = a.Contains("vorher"), best = a.Contains("passend"); for (int kind = 0; kind < 7; kind++)
        {
            if (only >= 0 && kind != only) continue; int k = kind, n = 0, wins = 0, fell = 0; double sum = 0, time = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var s = Save.FromJson(File.ReadAllText(a[1]))!; s.EventIn = 1e9; s.AutoDungeon = -1; var g = new Game(s, 50 + seed) { Visual = false, Today = () => (5, k) }; s.WorldDay = 5; s.WorldKind = k; s.WorldHp = 1; s.WorldTries = Titans.Tries; s.WorldPaid = 0; s.WorldLvl = lvl; if (prep) { g.OutfitNow(); foreach (int c in s.Party) foreach (var x in s.Heroes[c].Gear) if (x != null) g.InlayBest(x); while (g.BuyUpgrade(0)) ; if (kind == only && seed == 0) Console.WriteLine($"vorbereitet: Angriff {s.Upgrades[0]}"); } g.StartStage(); if (best) { s.WorldTeam = Titans.Quirks[k].Best.Where(c => Data.Classes[c].UnlockStage <= s.BestStage).Concat(s.Party).Distinct().Take(Data.PartySlots(s.BestStage)).OrderBy(c => Data.Guard(c)).ThenBy(c => Data.Classes[c].Range).ToList(); }
                while (g.EnterWorld()) { double hp = s.WorldHp; for (int i = 0; i < 12000 && g.Run != null && g.Phase != Phase.Dead; i++) { g.Tick(1 / 30.0); if (g.Phase == Phase.Fight) time += 1 / 30.0; } sum += hp - s.WorldHp; n++; at = s.WorldLvl; if (g.Phase == Phase.Dead && !g.TooSlow) fell++; for (int i = 0; i < 400 && g.Run != null; i++) g.Tick(1 / 30.0); } if (s.WorldHp <= 0) wins++;
            }
            Console.WriteLine($"Stufe {at} {Titans.All[kind].Place.Name}: je Anlauf {sum / n * 100:0.0} %, {time / n:0} s, gefallen {fell}/{n}, besiegt {wins}/6");
        }
        return 0;
    }
    static double Dps(Save s) => s.Party.Sum(c => { var r = HeroStats.Of(s, s.Heroes[c]); return r.Atk * r.Speed * (1 + Math.Min(r.Crit, 100) / 100 * r.CritDmg / 100) * (1 + r.Powers.Sum(p => Data.PowerWorth[p])); });
    static double Life(Save s) => s.Party.Sum(c => HeroStats.Of(s, s.Heroes[c]).Hp);
    public static int Worth(string[] a)
    {
        Save L() => Save.FromJson(File.ReadAllText(a[1]))!; double d0 = Dps(L()), h0 = Life(L()); Console.WriteLine($"Schaden {d0:0.000e0}");
        void T(string n, Action<Save> f) { var s = L(); f(s); Console.WriteLine($"{n,-46} Schaden x{Dps(s) / d0:0.000}  Leben x{Life(s) / h0:0.000}"); }
        IEnumerable<Item> G(Save s) => s.Party.SelectMany(c => s.Heroes[c].Gear).Where(i => i != null)!; IEnumerable<HeroSave> H(Save s) => s.Party.Select(c => s.Heroes[c]);
        T("alle Teile ausziehen", s => { foreach (var h in H(s)) Array.Clear(h.Gear); }); T("alle Teile auf Stufe 93", s => { foreach (var i in G(s)) i.Level = 93; }); T("alle Teile +10 Stufen", s => { foreach (var i in G(s)) i.Level += 10; }); T("alle Teile eine Seltenheit besser (Grundwert)", s => { foreach (var i in G(s)) i.Rarity = Math.Min(9, i.Rarity + 1); }); T("alle Zusatzwerte weg", s => { foreach (var i in G(s)) i.Affixes.Clear(); }); T("alle Zusatzwerte perfekt", s => { foreach (var i in G(s)) foreach (var x in i.Affixes) x.Value = Math.Max(x.Value, Data.Stats[(int)x.Stat].Max * (1 + i.Rarity * .12)); }); T("alle Kraefte weg", s => { foreach (var i in G(s)) i.Power = -1; });
        T("Steine in Teilen weg", s => { foreach (var i in G(s)) i.Gems.Clear(); }); T("alle Steine weg", s => { foreach (var i in G(s)) i.Gems.Clear(); foreach (var h in H(s)) Array.Clear(h.Gems); }); T("alle Steine eine Stufe höher", s => { foreach (var i in G(s)) for (int k = 0; k < i.Gems.Count; k++) i.Gems[k]++; foreach (var h in H(s)) for (int k = 0; k < 4; k++) if (h.Gems[k] > 0) h.Gems[k]++; }); T("Level +10", s => { foreach (var h in H(s)) h.Level += 10; }); T("Training Angriff +10", s => s.Upgrades[0] += 10); T("Training 0", s => s.Upgrades = new int[6]); T("Sterne 0", s => Array.Clear(s.Stars)); T("Skillbaum 0", s => { foreach (var h in H(s)) Array.Clear(h.Tree); }); T("Erfolge 0", s => s.Achieved.Clear());
        foreach (int v in new[] { 20, 40, 60, 80, 93, 100, 110, 120, 150, 200 }) Console.WriteLine($"Gegner Stufe {v}: Leben {Game.MobPower(v) / Game.MobPower(93):0.00e0} von Stufe 93, +{(Game.MobPower(v + 1) / Game.MobPower(v) - 1) * 100:0.0} % je Stufe"); return 0;
    }
    /// <summary>Eine Menüseite als Bild: --seite save.json Seite bild.png [Knopf ...]. Jeder Knopf wird vorher der Reihe nach geklickt, der Anfang seines Namens genügt</summary>
    public static int Page(string file, int tab, string to, string[] clicks)
    {
        if (Save.FromJson(File.ReadAllText(file)) is not { } s) return 1; var g = new Game(s, 5) { Visual = false }; g.StartStage(); var p = new Panel(null, g); var w = System.Diagnostics.Stopwatch.StartNew(); p.ShowTab(tab); double first = w.Elapsed.TotalMilliseconds; w.Restart(); p.ShowTab(tab); Console.WriteLine($"Seite {tab}: {first:0} ms, danach {w.Elapsed.TotalMilliseconds:0} ms");
        var root = (System.Windows.FrameworkElement)p.Content; void Lay() { root.Measure(new(p.Width, p.Height)); root.Arrange(new(0, 0, p.Width, p.Height)); root.UpdateLayout(); } Lay();
        System.Windows.Controls.Button? Find(System.Windows.DependencyObject o, string n) { for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) { var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i); if (c is System.Windows.Controls.Button q && (System.Windows.Automation.AutomationProperties.GetName(q).StartsWith(n) || q.Content as string == n)) return q; if (Find(c, n) is { } f) return f; } return null; }
        foreach (var n in clicks) { var q = Find(root, n); w.Restart(); if (q?.IsEnabled == true) q.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Console.WriteLine($"  {n}: {(q == null ? "FEHLER, nicht gefunden" : q.IsEnabled ? $"geklickt, {w.Elapsed.TotalMilliseconds:0} ms" : "gesperrt")}"); p.Show_.Stop(); p.Sparks_.Stop(); Lay(); }
        var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)p.Width, (int)p.Height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); b.Render(root); var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b)); using var f = File.Create(to); e.Save(f); return 0;
    }
    /// <summary>Wie weit kommt ein echter Spielstand von selbst? --weiter save.json [Stunden] [Startwert] [Minuten zwischen zweimal „Gruppe ausrüsten“, 0 = nie] [voll: auch Gold, Staub, Punkte ausgeben und Weltbosse angreifen]</summary>
    public static int Onward(string[] a)
    {
        if (Save.FromJson(File.ReadAllText(a[1])) is not { } s) return 1; double h = a.Length > 2 ? double.Parse(a[2]) : 3; int seed = a.Length > 3 ? int.Parse(a[3]) : 1, every = a.Length > 4 ? int.Parse(a[4]) : 0; var g = new Game(s, seed) { Visual = false }; g.StartStage(); var at = new List<string>();
        for (int i = 0; i < h * 108000; i++) { if (every > 0 && i % (every * 1800) == 0) { g.OutfitNow(); if (a.Contains("voll")) { Dev.AutoSpend(g); if (g.Run == null) g.EnterWorld(); } } g.Tick(1 / 30.0); if (i % 432000 == 0) Console.WriteLine($"{i / 108000,3} h: Stufe {s.MaxStage,3}, Kampfkraft {Fmt.N(Strength.Of(s))}, verlangt {Fmt.N(Strength.Need(s.MaxStage))}, Level {s.Heroes.Max(x => x.Level)}, Teile im Schnitt Stufe {s.Party.Average(c => s.Heroes[c].Gear.Average(x => x?.Level ?? 0)):0}, Training {string.Join("/", s.Upgrades)}, Sterne {s.Stars.Sum()}, Schmiederang {s.ForgeRank}"); if ((i + 1) % 54000 == 0) at.Add(s.MaxStage.ToString()); }
        Console.WriteLine($"Höchste Stufe je halbe Stunde: {string.Join(" ", at)} · Vorrat {string.Join("/", s.Mats)}"); return 0;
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
