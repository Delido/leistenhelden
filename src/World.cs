using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Ein Weltboss, seine Trophäe und deren dauerhafter Wert je Stufe</summary>
sealed record Titan(DungeonDef Place, MonsterDef Boss, string Relic, string Grid, uint Color, Stat Stat, double Per);

/// <summary>Jeder Wochentag hat seinen eigenen Weltboss. Reihenfolge wie DayOfWeek: Sonntag zuerst</summary>
static class Titans
{
    public const int From = 17, Tries = 5; public const double Seconds = 75;
    /// <summary>Weltbosse haben so viel Leben, dass ihre Heilung sonst den halben Anlauf zunichtemacht</summary>
    public const double Mending = .2;
    static Titan M(string name, string sprite, double hue, double sat, double light, int theme, uint col, string relic, string grid, Stat st, double per, float range) =>
        new(new DungeonDef(name, "", "", From, theme, col), new MonsterDef(name, sprite, hue, sat, light, 18, 2.2, 20, range), relic, grid, col, st, per);
    public static readonly Titan[] All =
    [
        M("Sir Reboot, der Sonnentitan", "titan", 42, .85, .5, 5, 0xFFFFD75E, "Sonnensplitter", "....1....|.1..1..1.|..11111..|..1ww12..|1111w1122|..11122..|..12222..|.1..2..2.|....2....", Stat.Atk, 3, 40),
        M("Montagor, Drache des Weckers", "dragon", 8, .85, .48, 3, 0xFFFF7040, "Drachenwecker", ".11...11.|1111.1112|.1wwwww2.|1wwwkwww2|1wwwkwww2|1wwwkkkw2|1wwwwwww2|.2wwwww2.|.22...22.", Stat.Boss, 4, 70),
        M("Terabyte, Krake der Tiefe", "kraken", 168, .7, .42, 4, 0xFF50E8D0, "Tintenherz", ".11..11..|1111112..|1w1111122|111111122|.1111122.|..11222..|...122.1.|..1.2.12.|.1..2..2.", Stat.Hp, 4, 60),
        M("Mittgard, der Glutkoloss", "golem", 18, .8, .45, 3, 0xFFFF9A50, "Eisenkern", "..11111..|.1122211.|112www211|12wwwww21|12wwwww22|12wwwww22|112www222|.1222222.|..22222..", Stat.Def, 5, 34),
        M("Ampere, die Donnerspinne", "spinne", 52, .9, .5, 7, 0xFFFFF070, "Blitzfaden", ".....111.|....111..|...111...|..111111.|.11w112..|...112...|..112....|.112.....|.12......", Stat.CritDmg, 5, 36),
        M("Feierabend, der ewige Lich", "lich", 118, .7, .42, 2, 0xFF8CFF7A, "Feierabendglocke", "...111...|..11122..|.1w11122.|.1w11122.|.1w11122.|.1w11122.|111111222|222222222|...ww2...", Stat.Xp, 4, 95),
        M("Samtor, der Unermessliche", "slime", 325, .75, .55, 6, 0xFFFF8AD8, "Samtkrone", ".........|1...1...1|11.111.12|111111122|1w1w1w122|111111122|222222222|122222222|.........", Stat.Gold, 6, 30),
    ];
    /// <summary>Was der Riese kann, was gegen ihn hilft und wer das am besten kann. Reihenfolge wie All</summary>
    public static readonly (string Bane, string Boon, int[] Best)[] Quirks =
    [
        ("Gleißendes Licht blendet Fernkämpfer: Sie machen 20 % weniger Schaden.", "Aus der Nähe sieht er nichts: Nahkämpfer machen 50 % mehr Schaden.", [0, 4, 5]),
        ("Er schwebt über dem Boden: Nahkämpfer machen 40 % weniger Schaden.", "Ein großes Ziel am Himmel: Fernkämpfer machen 20 % mehr Schaden.", [1, 2, 7]),
        ("Er ruft immer wieder zwei Tentakel. Solange einer lebt, nimmt er 40 % weniger Schaden.", "Fällt der letzte Tentakel, nimmt er 8 Sekunden lang 60 % mehr Schaden.", [2, 5, 7]),
        ("Dicker Panzer: Normale Treffer machen 40 % weniger Schaden.", "Kritische Treffer finden die Risse: Sie machen 30 % mehr Schaden.", [0, 1, 4]),
        ("Steht unter Strom: Ihre Treffer sind 50 % härter.", "Fähigkeiten verursachen einen Kurzschluss: Sie machen 30 % mehr Schaden.", [2, 3, 8]),
        ("Erntet Seelen: Alle 10 Sekunden heilt er sich.", "Gift und Brand wirken dreifach. Solange er vergiftet ist oder brennt, heilt er sich nicht.", [1, 4, 6]),
        ("Federt alles ab: Er nimmt 25 % weniger Schaden.", "Ist er geschwächt, betäubt oder markiert, nimmt er stattdessen 30 % mehr Schaden.", [1, 6, 8]),
    ];
    /// <summary>Jeder passende Held macht die ganze Gruppe stärker, auch wenn er selbst wenig Schaden macht (Help). Life gleicht aus, damit alle sieben ähnlich lange dauern.</summary>
    public static readonly double[] Help = Tune.L("TD_HELP", [.35, .25, .2, .35, .45, .5, .5]), Life = Tune.L("TD_LIFE", [1.15, .95, .85, 1.15, 1.5, 1.6, 1.4]); public static int Match(int kind, IEnumerable<int> team) => team.Count(c => Quirks[kind].Best.Contains(c));
    public static Titan Of(Save s) => All[Math.Clamp(s.WorldKind, 0, 6)];
}

sealed partial class Game
{
    /// <summary>Heutiges Datum als Zahl. Die Tests setzen ihre eigene Uhr ein.</summary>
    public Func<(int Day, int Kind)> Today = () => (int.Parse(DateTime.Now.ToString("yyyyMMdd")), (int)DateTime.Now.DayOfWeek);
    public Unit? Giant => Run?.World != null ? Mobs.FirstOrDefault(m => m.Giant && m.Alive) : null; public double WorldSec => Math.Max(0, Titans.Seconds - _fightT); double _stomp;
    public bool WorldOpen => Data.Open(S, "Weltboss"); public bool WorldReady => WorldOpen && S.WorldHp > 0 && S.WorldTries > 0;
    void WorldDay()
    {
        if (!WorldOpen || Run?.World != null) return; var (day, kind) = Today(); if (S.WorldDay == day) return;
        S.WorldDay = day; S.WorldKind = kind; S.WorldHp = 1; S.WorldTries = Titans.Tries; S.WorldPaid = 0; S.WorldLvl = 0; S.WorldTeam.Clear(); Rev++; Say($"Weltboss gesichtet: {Titans.Of(S).Place.Name}", Titans.Of(S).Color); if (Visual) Play(Sfx.Boss);
    }
    public bool EnterWorld()
    {
        WorldDay(); if (!WorldReady || Run != null) return false; S.WorldTries--; S.WorldLvl = WorldStage();
        Run = new Run { Id = -1, World = Titans.Of(S), Level = S.WorldLvl, Floors = 1, Rooms = [Room.Boss], Team = WorldTeam().Select(Lend).ToList() }; _limbT = 6; _reapT = 10; _bare = 0; Drops.RemoveAll(d => d.Chest); StartStage(); Say($"{Titans.Of(S).Place.Name} kommt näher …", Titans.Of(S).Color); return true;
    }
    /// <summary>So stark ist der Riese heute: Er richtet sich nach der Kampfkraft eurer Gruppe. Werdet ihr im Lauf des Tages stärker, bleibt er, wie er war.</summary>
    public int WorldStage() { int l = Math.Clamp(Strength.Level(Strength.Of(S, S.Party.Select(Lend)) * Tune.Giant, S.MaxStage), 10, Math.Max(10, S.MaxStage)); return S.WorldLvl > 0 ? Math.Min(S.WorldLvl, l) : l; }
    /// <summary>Wer gegen den Riesen antritt. Ohne eigene Auswahl geht die normale Gruppe.</summary>
    public List<int> WorldTeam() { bool Ok(int c) => Data.Classes[c].UnlockStage <= S.BestStage; var l = S.WorldTeam.Where(Ok).ToList(); return (l.Count > 0 ? l : S.Party.Where(Ok)).Distinct().Take(Data.PartySlots(S.BestStage)).ToList(); }
    public bool PickWorld(int cls)
    {
        if (Run?.World != null || Data.Classes[cls].UnlockStage > S.BestStage) return false; var l = WorldTeam(); if (l.Contains(cls)) { if (l.Count < 2) return false; l.Remove(cls); } else { if (l.Count >= Data.PartySlots(S.BestStage)) return false; l.Add(cls); }
        S.WorldTeam = [.. l.OrderBy(c => Data.Guard(c)).ThenBy(c => Data.Classes[c].Range)]; Rev++; return true;
    }
    double _limbT, _reapT, _bare;
    /// <summary>Brennt oder vergiftet: dann kann sich Feierabend nicht heilen</summary>
    bool Choked(Unit m) => m.Giant && S.WorldKind == 5 && (m.PoisonLeft > 0 || m.BurnLeft > 0);
    /// <summary>Was die Eigenschaft des Riesen am Schaden ändert. skill: kommt von einer Fähigkeit</summary>
    double Quirk(Unit h, Unit m, bool crit, bool skill) => S.WorldKind switch
    {
        0 => h.Range < 40 ? 1.5 : .8, 1 => h.Range < 40 ? .6 : 1.2, 2 => Mobs.Any(x => x.Limb && x.Alive) ? .6 : _bare > 0 ? 1.6 : 1, 3 => crit ? 1.3 : .6, 4 => skill ? 1.3 : 1, 6 => m.Weak > 0 || m.Stun > 0 || m.Mark > 0 ? 1.3 : .75, _ => 1
    } * (1 + Titans.Help[S.WorldKind] * Titans.Match(S.WorldKind, Heroes.Select(x => x.Cls)));
    void TickQuirk(Unit m, double dt)
    {
        _bare = Math.Max(0, _bare - dt); m.Taint = (S.WorldKind == 5 ? 3 : 1) * (1 + Titans.Help[S.WorldKind] * Titans.Match(S.WorldKind, Heroes.Select(x => x.Cls)));
        if (S.WorldKind == 5 && (_reapT -= dt) <= 0) { _reapT = 10; if (Choked(m)) Text(m, "HEILUNG ERSTICKT", 0xFF7ED957, 2); else { double a = m.MaxHp * .012; m.Hp = Math.Min(m.MaxHp, m.Hp + a); Text(m, "SEELENERNTE +" + Fmt.N(a), 0xFF8CFF7A, 2); Add(Vfx.Aura, m.X, m.Y, 0xFF8CFF7A, 1.2, 30); } }
        if (S.WorldKind != 2 || Mobs.Any(x => x.Limb && x.Alive) || (_limbT -= dt) > 0) return; _limbT = 12; Text(m, "TENTAKEL!", 0xFF50E8D0, 2);
        for (int i = 0; i < 2; i++) { AddMob(Data.Acts[4].Mobs[i % Data.Acts[4].Mobs.Length], Math.Clamp(m.X - 30 - i * 16, 10, T.W - 10), false, false, ""); var l = Mobs[^1]; l.Limb = true; l.Affix = -1; l.Speed = l.Mob!.Speed; l.Name = "Tentakel"; l.MaxHp = l.Hp = m.MaxHp * .006; l.Atk = m.Atk * .25; }
    }
    void LimbFalls(Unit m) { m.Limb = false; if (Mobs.Any(x => x.Limb && x.Alive && x != m) || Giant is not { } g) return; _bare = 8; Text(g, "UNGESCHÜTZT!", 0xFFFFE27A, 2); Add(Vfx.Ring, g.X, g.Y + 1, 0xFFFFE27A, .7, 70); }
    void SpawnGiant()
    {
        AddMob(Run!.World!.Boss, Math.Min(T.W - 50, Lead + 230), true, false, ""); var m = Mobs[^1]; m.Giant = true; m.MaxHp *= Tune.World * Titans.Life[S.WorldKind]; m.Hp = m.MaxHp * S.WorldHp; m.Atk *= Tune.Stomp; m.Spawn = 1; m.Summoned = S.WorldHp < .6; Enters(m); if (Entrance == null) { Shake = .7; if (Visual) Play(Sfx.Boss); }
    }
    /// <summary>Schaden bleibt den ganzen Tag bestehen; dazu stampft der Riese</summary>
    void TickWorld(double dt)
    {
        if (Giant is not { } m) return; TickQuirk(m, dt); S.WorldHp = Math.Min(S.WorldHp, Math.Max(.0001, m.Hp / m.MaxHp)); WorldPay();
        if ((_stomp -= dt) <= 0 && m.Spawn <= 0 && (m.Moving || m.Swing > 0)) { _stomp = .75; Shake = Math.Max(Shake, .22); Add(Vfx.Ring, m.X, m.Y + 1, Run!.World!.Color, .6, 60); Add(Vfx.Crack, m.X, T.At(m.X), Run.World.Color, .9, 30); }
        if (Visual && R.NextDouble() < dt * 16) Fx.Add(new Particle { X = m.X + R.Next(-34, 35), Y = m.Y + R.Next(4, 50), Vy = 14, G = -12, Life = 1.4, Max = 1.4, Color = Run!.World!.Color, Lit = true });
    }
    /// <summary>Je ein Viertel seines Lebens gibt sofort Beute, der Sieg die Trophäe</summary>
    void WorldPay()
    {
        while (S.WorldPaid < 4 && S.WorldHp <= .75 - .25 * S.WorldPaid + 1e-9)
        {
            S.WorldPaid++; int lv = S.WorldLvl, mat = Math.Min(7, lv % 80 / 10), n = 12 + lv / 4; S.Mats[mat] += n; S.Mats[Smithy.Heart] += 2; S.Keys++; double dust = 20 * (1 + lv * .12), gold = 200 * Data.Scale(lv); S.Dust += dust; AddGold(gold);
            if (S.WorldPaid < 4) { Say($"Weltboss auf {100 - 25 * S.WorldPaid} %: {n} {Smithy.All[mat].Name}, 2 Bossherzen, 1 Schlüssel", 0xFFFFE27A); Shake = Math.Max(Shake, .5); if (Giant is { } g) { Burst(g.X, g.Y + 30, Run!.World!.Color, 40); Text(g, $"NOCH {100 - 25 * S.WorldPaid} %", 0xFFFFE27A, 2); } Rev++; continue; }
            var t = Titans.Of(S); S.Relics[S.WorldKind]++; S.WorldKills++; S.Fame += 3; var it = RollItem(lv, 2, 60, Lim(3 + lv / 25)); S.ItemsFound++; S.BestRarity = Math.Max(S.BestRarity, it.Rarity); S.Bag.Add(it); for (int i = 0; i < 3; i++) GainGem(1 + lv / 30);
            if (!S.Heroes.SelectMany(h => h.Gems).Concat(S.Gems.Keys).Any(k => k > 0 && Jewel.Kind(k) == Jewel.Kinds + S.WorldKind) || R.NextDouble() < .5) { int stone = GiantGem(S.WorldKind, lv); if (S.Set.AutoGem) AutoGems(); Say($"Stein des Weltbosses: {Jewel.Name(Jewel.Kind(stone))} Stufe {Jewel.Level(stone)}", t.Color); }
            Say($"{t.Relic} Stufe {S.Relics[S.WorldKind]}: +{t.Per * S.Relics[S.WorldKind]:0.#} % {Data.Stats[(int)t.Stat].Name} für alle", t.Color); if (Visual) Play(Sfx.Rare); Changed();
        }
    }
    void GiantFalls(Unit m)
    {
        S.WorldHp = 0; Shake = 1.2; for (int i = 0; i < 9; i++) { float x = m.X + R.Next(-40, 41); uint c = i % 2 == 0 ? Run!.World!.Color : 0xFFFFE27A; _later.Add((Time + i * .14, () => { Add(Vfx.Explosion, x, T.At(x) + R.Next(6, 44), c, .7, 34); Shake = Math.Max(Shake, .3); })); } Add(Vfx.Pillar, m.X, m.Y, 0xFFFFF0C0, 1.6, 26); Text(m, "WELTBOSS BESIEGT", 0xFFFFE27A, 2); WorldPay();
    }
}

sealed partial class Panel
{
    FrameworkElement WorldPage()
    {
        var t = Titans.Of(S); var col = B(t.Color); bool dead = S.WorldHp <= 0, inside = G.Run?.World != null;
        if (!G.WorldOpen || S.WorldDay == 0) return Box(T($"Ab Stufe {Data.StageName(Titans.From)} erscheint hier jeden Tag ein Weltboss.", 15, Txt, true));
        var q0 = Titans.Quirks[S.WorldKind]; var team = G.WorldTeam(); int slots = Data.PartySlots(S.BestStage), fit = Titans.Match(S.WorldKind, team); double per = Titans.Help[S.WorldKind] * 100; string help = $"Es helfen: {string.Join(", ", q0.Best.Select(c => Data.Classes[c].UnlockStage <= S.BestStage ? Data.Classes[c].Name : "???"))}. Jeder davon macht die ganze Gruppe {per:0} % stärker" + (fit > 0 ? $", jetzt +{per * fit:0} %." : ".");
        Sprite F(int f) => Sprites.Boss(t.Boss.Sprite, t.Boss.Hue, t.Boss.Sat, t.Boss.Light, f); var big = Pic(F(0), 5, dead ? .18 : 1); if (!dead) _soft.Add(n => big.Source = Bmp(F(Fluent.Loop(n, 8, S.Set.Smooth, 2)), 5)); big.VerticalAlignment = VerticalAlignment.Bottom; big.HorizontalAlignment = HorizontalAlignment.Center; big.Margin = new Thickness(0, 0, 0, 34);
        var g = new Grid { ClipToBounds = true }; g.Children.Add(new System.Windows.Shapes.Ellipse { Width = 560, Height = 460, VerticalAlignment = VerticalAlignment.Bottom, Fill = new RadialGradientBrush(C(0x90000000 | t.Color & 0xFFFFFF), Colors.Transparent) }); g.Children.Add(big); if (!dead) g.Children.Add(Embers(700, 460, t.Color, 26));
        var name = new Border { Background = B(0xB00C0A12), VerticalAlignment = VerticalAlignment.Top, Padding = new Thickness(16, 6, 16, 11), Child = V(T(t.Place.Name, 27, col, true), T(dead ? "Heute besiegt. Morgen kommt der Nächste." : $"Heute auf der Leiste, Stufe {G.WorldStage()}. Er ist so stark, wie es zu eurer Kampfkraft passt.", 14, Txt), T("Stärke: " + q0.Bane, 14, B(0xFFFF9A92), true, 6), T("Schwäche: " + q0.Boon, 14, B(0xFF9CF07A), true, 1), T(help, 14, B(0xFFFFE27A), true, 1)) }; g.Children.Add(name);
        // Leben mit den vier Beutemarken
        var bar = new Grid { Height = 26 }; bar.Children.Add(new Border { Background = B(Ui.Ink) }); var fill = new Border { Background = Grad(Sprites.Mix(t.Color, 0xFFFFFFFF, .3), t.Color, Sprites.Mix(t.Color, 0xFF000000, .4)), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3), Width = Math.Max(0, 680 * S.WorldHp) }; bar.Children.Add(fill); _live.Add(() => fill.Width = Math.Max(0, 680 * S.WorldHp));
        for (int i = 1; i < 4; i++) bar.Children.Add(new Border { Width = 3, Background = B(Ui.Ink), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3 + 170 * i, 0, 0, 0) }); var pct = Center(T($"{Math.Ceiling(S.WorldHp * 100)} %", 15, B(0xFFFFFFFF), true)); pct.VerticalAlignment = VerticalAlignment.Center; _live.Add(() => pct.Text = $"{Math.Ceiling(S.WorldHp * 100)} %"); bar.Children.Add(pct); bar.Width = 686;
        var pips = H(); for (int i = 0; i < Titans.Tries; i++) pips.Children.Add(new Border { Width = 26, Height = 14, Margin = new Thickness(0, 0, 5, 0), Background = B(i < S.WorldTries ? t.Color : Ui.Pit), BorderBrush = B(Ui.Ink), BorderThickness = new Thickness(2) }); pips.VerticalAlignment = VerticalAlignment.Center;
        var go = Btn(inside ? "Rückzug" : dead ? "Besiegt" : S.WorldTries <= 0 ? "Heute keine Anläufe mehr" : G.Run != null ? "Erst den Dungeon beenden" : "Angreifen!", () => { if (inside) Do(G.LeaveRun); else if (G.EnterWorld()) { Refresh(); Hide(); } }, !inside, inside || G.WorldReady && G.Run == null); go.FontSize = Pt(20); go.Height = 52; go.MinWidth = 260; AutomationProperties.SetName(go, "Weltboss angreifen");
        var until = T("", 13, Dim); void U() { var d = DateTime.Today.AddDays(1) - DateTime.Now; until.Text = $"Zieht weiter in {(int)d.TotalHours} h {d.Minutes:00} min"; } U(); _live.Add(U); var tr = V(H(T("Anläufe", 14, Txt, true), Pad(pips, 9)), until); tr.VerticalAlignment = VerticalAlignment.Center; tr.Margin = new Thickness(18, 0, 0, 0);
        var foot = new Border { Background = B(0xC80C0A12), VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(14, 12, 14, 12), Child = V(bar, Pad(T(inside ? "Diese Gruppe kämpft gerade" : $"Wer tritt an? {team.Count} von {slots}", 14, Txt, true), 0, 0, 8), Pad(Picker(team, slots, inside, t.Color, "Weltboss", c => G.PickWorld(c), q0.Best), 0, 0, 5), Pad(H(go, tr), 0, 0, 11)) }; big.Margin = new Thickness(0, 0, 0, 236); g.Children.Add(foot);
        var left = new Plate { Child = g, Padding = new Thickness(7), Metal = C(t.Color), Fill = Vista(740, 690, t.Place.Theme, null, 31 + S.WorldKind, .3) };
        // Rechts: Beute und Trophäen
        var loot = V(T("Beute", 18, null, true), T("Der Schaden bleibt den ganzen Tag. Jeder Anlauf dauert höchstens " + $"{Titans.Seconds:0} Sekunden.", 13, Dim, false, 1)); string[] steps = ["75 %", "50 %", "25 %", "Sieg"]; for (int i = 0; i < 4; i++) { bool got = S.WorldPaid > i; var r = Cols(9, (Px(48), T(steps[i], 14, got ? Good : Txt, true)), (Star(), T((i < 3 ? "Material, 2 Bossherzen, Schlüssel, Gold, Staub" : $"{t.Relic}, Edelstein {Jewel.Name(Jewel.Kinds + S.WorldKind)}, seltenes Teil, 3 Edelsteine, 3 Ruhm und alles davor") + (got ? "  (erhalten)" : ""), 13, got ? Dim : Txt))); r.Margin = new Thickness(0, 7, 0, 0); loot.Children.Add(r); }
        var rel = V(T("Trophäen", 18, null, true), T("Gibt es nur hier. Jeder Sieg hebt sie um eine Stufe, sie wirken für alle und für immer.", 13, Dim, false, 1)); string[] days = ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"];
        foreach (int i in new[] { 1, 2, 3, 4, 5, 6, 0 }) { var q = Titans.All[i]; int lv = S.Relics[i]; var r = new Border { Background = B(i == S.WorldKind ? Sprites.Mix(Ui.Row, q.Color, .22) : Ui.Row), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 6, 0, 0), Child = Cols(10, (Px(40), Pic(Sprites.Small(q.Grid, q.Color), 3, lv > 0 ? 1 : .22)), (Star(), V(T(q.Relic, 14, lv > 0 ? B(q.Color) : Dim, true), T(lv > 0 ? $"+{Num(q.Per * lv)} % {Data.Stats[(int)q.Stat].Name}" : $"{days[i]}: {q.Place.Name}", 12, lv > 0 ? Txt : Dim))), (GridLength.Auto, T(lv > 0 ? $"Stufe {lv}" : "", 13, Txt, true))) }; rel.Children.Add(r); }
        var fair = V(T("Eigene Gruppe", 18, null, true), T("Hier bekommt jeder das höchste Level und leiht sich die beste Ausrüstung. Auch wer sonst auf der Bank sitzt, ist also stark genug.", 13, Txt, false, 1));
        var side = V(Box(loot, 11), Pad(Box(fair, 11), 0, 0, 10), Pad(Box(rel, 11), 0, 0, 10)); return Cols(10, (Px(740), left), (Star(), Scroll(side)));
    }
}
