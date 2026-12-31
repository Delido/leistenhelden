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
    public const int From = 10, Tries = 5; public const double Seconds = 75;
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
    public static Titan Of(Save s) => All[Math.Clamp(s.WorldKind, 0, 6)];
}

sealed partial class Game
{
    /// <summary>Heutiges Datum als Zahl. Die Tests setzen ihre eigene Uhr ein.</summary>
    public Func<(int Day, int Kind)> Today = () => (int.Parse(DateTime.Now.ToString("yyyyMMdd")), (int)DateTime.Now.DayOfWeek);
    public Unit? Giant => Run?.World != null ? Mobs.FirstOrDefault(m => m.Giant && m.Alive) : null; public double WorldSec => Math.Max(0, Titans.Seconds - _fightT); double _stomp;
    public bool WorldOpen => S.BestStage >= Titans.From; public bool WorldReady => WorldOpen && S.WorldHp > 0 && S.WorldTries > 0;
    void WorldDay()
    {
        if (!WorldOpen || Run?.World != null) return; var (day, kind) = Today(); if (S.WorldDay == day) return;
        S.WorldDay = day; S.WorldKind = kind; S.WorldHp = 1; S.WorldTries = Titans.Tries; S.WorldPaid = 0; S.WorldLvl = 0; Rev++; Say($"Weltboss gesichtet: {Titans.Of(S).Place.Name}", Titans.Of(S).Color); if (Visual) Play(Sfx.Boss);
    }
    public bool EnterWorld()
    {
        WorldDay(); if (!WorldReady || Run != null) return false; S.WorldTries--; if (S.WorldLvl == 0) S.WorldLvl = Math.Max(Titans.From, S.MaxStage);
        Run = new Run { Id = -1, World = Titans.Of(S), Level = S.WorldLvl, Floors = 1, Rooms = [Room.Boss] }; Drops.RemoveAll(d => d.Chest); StartStage(); Say($"{Titans.Of(S).Place.Name} kommt näher …", Titans.Of(S).Color); return true;
    }
    void SpawnGiant()
    {
        AddMob(Run!.World!.Boss, Math.Min(T.W - 50, Lead + 230), true, false, ""); var m = Mobs[^1]; m.Giant = true; m.MaxHp *= Tune.World; m.Hp = m.MaxHp * S.WorldHp; m.Atk *= .6; m.Spawn = 1; m.Summoned = S.WorldHp < .6; Enters(m); if (Entrance == null) { Shake = .7; if (Visual) Play(Sfx.Boss); }
    }
    /// <summary>Schaden bleibt den ganzen Tag bestehen; dazu stampft der Riese</summary>
    void TickWorld(double dt)
    {
        if (Giant is not { } m) return; S.WorldHp = Math.Min(S.WorldHp, Math.Max(.0001, m.Hp / m.MaxHp)); WorldPay();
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
        Sprite F(int f) => Sprites.Boss(t.Boss.Sprite, t.Boss.Hue, t.Boss.Sat, t.Boss.Light, f); var big = Pic(F(0), 7, dead ? .18 : 1); if (!dead) _soft.Add(n => big.Source = Bmp(F(Fluent.Loop(n, 8, S.Set.Smooth, 2)), 7)); big.VerticalAlignment = VerticalAlignment.Bottom; big.HorizontalAlignment = HorizontalAlignment.Center; big.Margin = new Thickness(0, 0, 0, 34);
        var g = new Grid { ClipToBounds = true }; g.Children.Add(new System.Windows.Shapes.Ellipse { Width = 560, Height = 460, VerticalAlignment = VerticalAlignment.Bottom, Fill = new RadialGradientBrush(C(0x90000000 | t.Color & 0xFFFFFF), Colors.Transparent) }); g.Children.Add(big); if (!dead) g.Children.Add(Embers(700, 460, t.Color, 26));
        var name = new Border { Background = B(0xB00C0A12), VerticalAlignment = VerticalAlignment.Top, Padding = new Thickness(16, 6, 16, 11), Child = V(T(t.Place.Name, 27, col, true), T(dead ? "Heute besiegt. Morgen kommt der Nächste." : $"Heute auf der Leiste, Stufe {(S.WorldLvl > 0 ? S.WorldLvl : Math.Max(Titans.From, S.MaxStage))}", 14, Txt)) }; g.Children.Add(name);
        // Leben mit den vier Beutemarken
        var bar = new Grid { Height = 26 }; bar.Children.Add(new Border { Background = B(Ui.Ink) }); var fill = new Border { Background = Grad(Sprites.Mix(t.Color, 0xFFFFFFFF, .3), t.Color, Sprites.Mix(t.Color, 0xFF000000, .4)), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3), Width = Math.Max(0, 680 * S.WorldHp) }; bar.Children.Add(fill); _live.Add(() => fill.Width = Math.Max(0, 680 * S.WorldHp));
        for (int i = 1; i < 4; i++) bar.Children.Add(new Border { Width = 3, Background = B(Ui.Ink), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3 + 170 * i, 0, 0, 0) }); var pct = Center(T($"{Math.Ceiling(S.WorldHp * 100)} %", 15, B(0xFFFFFFFF), true)); pct.VerticalAlignment = VerticalAlignment.Center; _live.Add(() => pct.Text = $"{Math.Ceiling(S.WorldHp * 100)} %"); bar.Children.Add(pct); bar.Width = 686;
        var pips = H(); for (int i = 0; i < Titans.Tries; i++) pips.Children.Add(new Border { Width = 26, Height = 14, Margin = new Thickness(0, 0, 5, 0), Background = B(i < S.WorldTries ? t.Color : Ui.Pit), BorderBrush = B(Ui.Ink), BorderThickness = new Thickness(2) }); pips.VerticalAlignment = VerticalAlignment.Center;
        var go = Btn(inside ? "Rückzug" : dead ? "Besiegt" : S.WorldTries <= 0 ? "Heute keine Anläufe mehr" : G.Run != null ? "Erst den Dungeon beenden" : "Angreifen!", () => { if (inside) Do(G.LeaveRun); else if (G.EnterWorld()) { Refresh(); Hide(); } }, !inside, inside || G.WorldReady && G.Run == null); go.FontSize = Pt(20); go.Height = 52; go.MinWidth = 260; AutomationProperties.SetName(go, "Weltboss angreifen");
        var until = T("", 13, Dim); void U() { var d = DateTime.Today.AddDays(1) - DateTime.Now; until.Text = $"Zieht weiter in {(int)d.TotalHours} h {d.Minutes:00} min"; } U(); _live.Add(U); var tr = V(H(T("Anläufe", 14, Txt, true), Pad(pips, 9)), until); tr.VerticalAlignment = VerticalAlignment.Center; tr.Margin = new Thickness(18, 0, 0, 0);
        var foot = new Border { Background = B(0xC80C0A12), VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(14, 12, 14, 12), Child = V(bar, Pad(H(go, tr), 0, 0, 11)) }; big.Margin = new Thickness(0, 0, 0, 122); g.Children.Add(foot);
        var left = new Plate { Child = g, Padding = new Thickness(7), Metal = C(t.Color), Fill = Vista(740, 690, t.Place.Theme, null, 31 + S.WorldKind, .3) };
        // Rechts: Beute und Trophäen
        var loot = V(T("Beute", 18, null, true), T("Der Schaden bleibt den ganzen Tag. Jeder Anlauf dauert höchstens " + $"{Titans.Seconds:0} Sekunden.", 13, Dim, false, 1)); string[] steps = ["75 %", "50 %", "25 %", "Sieg"]; for (int i = 0; i < 4; i++) { bool got = S.WorldPaid > i; var r = Cols(9, (Px(48), T(steps[i], 14, got ? Good : Txt, true)), (Star(), T((i < 3 ? "Material, 2 Bossherzen, Schlüssel, Gold, Staub" : $"{t.Relic}, seltenes Teil, 3 Edelsteine, 3 Ruhm und alles davor") + (got ? "  (erhalten)" : ""), 13, got ? Dim : Txt))); r.Margin = new Thickness(0, 7, 0, 0); loot.Children.Add(r); }
        var rel = V(T("Trophäen", 18, null, true), T("Gibt es nur hier. Jeder Sieg hebt sie um eine Stufe, sie wirken für alle und für immer.", 13, Dim, false, 1)); string[] days = ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"];
        foreach (int i in new[] { 1, 2, 3, 4, 5, 6, 0 }) { var q = Titans.All[i]; int lv = S.Relics[i]; var r = new Border { Background = B(i == S.WorldKind ? Sprites.Mix(Ui.Row, q.Color, .22) : Ui.Row), Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 6, 0, 0), Child = Cols(10, (Px(40), Pic(Sprites.Small(q.Grid, q.Color), 3, lv > 0 ? 1 : .22)), (Star(), V(T(q.Relic, 14, lv > 0 ? B(q.Color) : Dim, true), T(lv > 0 ? $"+{Num(q.Per * lv)} % {Data.Stats[(int)q.Stat].Name}" : $"{days[i]}: {q.Place.Name}", 12, lv > 0 ? Txt : Dim))), (GridLength.Auto, T(lv > 0 ? $"Stufe {lv}" : "", 13, Txt, true))) }; rel.Children.Add(r); }
        var side = V(Box(loot, 11), Box(rel, 11)); ((FrameworkElement)side.Children[1]).Margin = new Thickness(0, 10, 0, 0); return Cols(10, (Px(740), left), (Star(), Scroll(side)));
    }
}
