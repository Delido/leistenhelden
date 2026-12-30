using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Ein Material: fällt in genau einem Akt und bringt bestimmte Werte in ein Teil</summary>
sealed record Stuff(string Name, uint Color, Stat[] Gives, string Grid);

/// <summary>Handwerk: Materialien, Kosten und Schmiederang</summary>
static class Smithy
{
    public const int Heart = 8;
    public static readonly Stuff[] All =
    [
        new("Grasfaser", 0xFF7ED957, [Stat.Hp, Stat.Gold], ".......1.|..1...11.|..11..12.|1..1.112.|11.1112..|.111122..|..1122...|...22....|...23...."),
        new("Frostsplitter", 0xFF9FDCFF, [Stat.Def, Stat.Cdr], "....1....|...112...|...112...|.1.112.1.|.12112.12|.12112112|.12112123|..2112123|...22.23."),
        new("Knochenstaub", 0xFFE0D6C0, [Stat.Crit, Stat.Leech], ".11...11.|1112.1112|.11211122|..11112..|...112...|..11112..|.11122112|1112..112|.12....2."),
        new("Glutkern", 0xFFFF7A30, [Stat.Atk], "...111...|..11w12..|.11ww122.|.1ww1122.|11w111223|111112223|.1112223.|..12233..|...233..."),
        new("Tiefseeperle", 0xFF7FE6E0, [Stat.Xp, Stat.Magic], "...111...|.1111112.|.1ww1122.|11w111122|111111123|111111223|.1111223.|.1122233.|...233..."),
        new("Wolkenseide", 0xFFC8D4FF, [Stat.Speed, Stat.Dodge], ".........|..111....|.11111.1.|111w11112|1ww111122|111111222|.12222223|..23..23.|........."),
        new("Giftdorn", 0xFFB07CFF, [Stat.Boss], "1........|11.....1.|.112..11.|.1112112.|..11122..|.111122..|11.11223.|1...1223.|......223"),
        new("Leersplitter", 0xFFF07CF0, [Stat.CritDmg], "....1....|...1w2...|..11w22..|.11w1223.|1ww111223|.1111223.|..11223..|...123...|....3...."),
        new("Bossherz", 0xFFFF5468, [], ".11...11.|1ww1.1112|1w1111122|111111122|111111223|.1111223.|..11223..|...123...|....3...."),
    ];
    public static Sprite Pic(int m) => Sprites.Small(All[m].Grid, All[m].Color);
    public static int For(Stat s) => Array.FindIndex(All, a => a.Gives.Contains(s));
    static readonly int[] Mats = [6, 10, 18, 34, 60, 100, 160, 240, 340, 480], Hearts = [0, 0, 0, 1, 2, 4, 7, 11, 16, 24], RankFor = [1, 1, 2, 4, 7, 11, 16, 22, 30, 40];
    public static int Need(int rarity) => Mats[rarity]; public static int HeartsFor(int rarity) => Hearts[rarity]; public static int RankOf(int rarity) => RankFor[rarity];
    public static double XpFor(int rank) => Math.Round(20 * Math.Pow(rank, 1.7));
    public static double Gold(Save s, int rarity) => Math.Ceiling(50 * Data.Scale(s.MaxStage) * (1 + rarity));
    /// <summary>Auffrischen hebt ein Teil auf die eigene höchste Stufe, alles andere daran bleibt</summary>
    public static int RefreshStuff(Item i) => i.Affixes.Count > 0 ? For(i.Affixes[0].Stat) : 0;
    public static int RefreshNeed(Item i) => (int)Math.Ceiling(Need(i.Rarity) * .4); public static int RefreshHearts(Item i) => Hearts[i.Rarity] / 2;
}

sealed partial class Game
{
    /// <summary>Material aus besiegten Gegnern. Welches, entscheidet der Akt, durch den die Gruppe gerade läuft</summary>
    void DropStuff(Unit m, double mf)
    {
        int act = S.Stage % 80 / 10, n = m.Boss ? 4 : m.Goblin ? 5 : m.Elite ? 1 + R.Next(2) : R.NextDouble() < .15 * (1 + mf / 300) ? 1 : 0;
        if (n > 0) { S.Mats[act] += n; if (Visual) Drops.Add(new Drop { X = Math.Min(T.W - 6, m.X + R.Next(-6, 7)), Y = m.Y + 8, Vy = 80, Life = 1.6, Mat = act }); if (Visual && m.Elite) Text(m, $"+{n} {Smithy.All[act].Name}", Smithy.All[act].Color); }
        if (m.Boss) { S.Mats[Smithy.Heart]++; if (Visual) Drops.Add(new Drop { X = Math.Max(4, m.X - 8), Y = m.Y + 12, Vy = 100, Life = 2.4, Mat = Smithy.Heart }); }
    }
    bool PayForge(int mat, int n, int hearts, double gold) { if (S.Mats[mat] < n || S.Mats[Smithy.Heart] < hearts || S.Gold < gold) return false; S.Mats[mat] -= n; S.Mats[Smithy.Heart] -= hearts; S.Gold -= gold; ForgeXp(n + hearts * 5); return true; }
    void ForgeXp(double x) { S.ForgeXp += x; while (S.ForgeXp >= Smithy.XpFor(S.ForgeRank)) { S.ForgeXp -= Smithy.XpFor(S.ForgeRank); S.ForgeRank++; Say($"Schmiederang {S.ForgeRank}", 0xFFFFB050); if (Visual) Play(Sfx.Rare); } }
    public bool CanForge(Stat wish, int rarity) => rarity is >= 1 and <= 9 && S.ForgeRank >= Smithy.RankOf(rarity) && S.Mats[Smithy.For(wish)] >= Smithy.Need(rarity) && S.Mats[Smithy.Heart] >= Smithy.HeartsFor(rarity) && S.Gold >= Smithy.Gold(S, rarity);
    /// <summary>Ein neues Teil: Platz, Seltenheit und ein Wert sind gewählt, der Rest ist Glück</summary>
    public Item? Craft(Slot slot, int cls, Stat wish, int rarity)
    {
        if (!CanForge(wish, rarity) || !PayForge(Smithy.For(wish), Smithy.Need(rarity), Smithy.HeartsFor(rarity), Smithy.Gold(S, rarity))) return null;
        var i = RollItem(S.MaxStage, 1, 0, rarity); i.Slot = slot; i.Cls = cls; i.Shape = R.Next(Data.Shapes(slot)); i.Rarity = rarity; i.Power = rarity >= 4 ? R.Next(Data.Powers.Length) : -1; i.Affixes.Clear(); var d = Data.Stats[(int)wish];
        i.Affixes.Add(new Affix { Stat = wish, Value = Math.Round(d.Max * (1 + rarity * .12) * (1 + Math.Min(50, S.ForgeRank) * .005), 1) }); while (i.Affixes.Count < Data.MaxAffixes(rarity)) AddAffix(i);
        S.Crafted++; S.ItemsFound++; S.BestRarity = Math.Max(S.BestRarity, rarity); S.Bag.Add(i); if (Visual) Play(Sfx.Rare); Changed(); return i;
    }
    public bool CanRefresh(Item i) => i.Level < S.MaxStage && S.Mats[Smithy.RefreshStuff(i)] >= Smithy.RefreshNeed(i) && S.Mats[Smithy.Heart] >= Smithy.RefreshHearts(i) && S.Gold >= Smithy.Gold(S, i.Rarity) / 2;
    public bool Refresh(Item i) { if (!CanRefresh(i) || !PayForge(Smithy.RefreshStuff(i), Smithy.RefreshNeed(i), Smithy.RefreshHearts(i), Smithy.Gold(S, i.Rarity) / 2)) return false; i.Level = S.MaxStage; if (Visual) Play(Sfx.Rare); Changed(); return true; }
}

sealed partial class Panel
{
    int _fSlot = 1, _fStat = 1, _fRar = 1, _fMode; Item? _made;
    public void ForgeMode(int m) => _fMode = m;
    FrameworkElement ForgePage()
    {
        // Links: Schmied, Rang und Vorrat
        var smith = Pic(Sprites.Mob("schmied", 0, .6, .5, 0), 4); smith.Height = 120; _anim.Add(f => smith.Source = Bmp(Sprites.Mob("schmied", 0, .6, .5, f % 8), 4)); int next = Enumerable.Range(1, 9).Where(r => Smithy.RankOf(r) > S.ForgeRank).DefaultIfEmpty(0).First();
        var rank = V(smith, Center(T($"Schmiederang {S.ForgeRank}", 19, null, true, 6)), Progress(S.ForgeXp / Smithy.XpFor(S.ForgeRank), Accent), Center(T(next > 0 ? $"Rang {Smithy.RankOf(next)}: {Data.Rarities[next]} schmieden" : "Du kannst alles schmieden.", 12, Dim, false, 5)));
        var store = new UniformGrid { Columns = 3, Margin = new Thickness(0, 6, 0, 0) }; for (int m = 0; m < 9; m++)
        {
            var q = Smithy.All[m]; bool known = m == Smithy.Heart || S.BestStage >= m * 10; int k = m; var n = T(Fmt.N(S.Mats[m]), 15, S.Mats[m] > 0 ? Txt : Dim, true); _live.Add(() => n.Text = Fmt.N(S.Mats[k]));
            var cell = new Border { Child = V(Center2(Pic(Smithy.Pic(m), 4, known ? 1 : .15)), Center(n), Center(T(known ? q.Name : "???", 11, Dim))), Background = B(known ? Sprites.Mix(Ui.Ink, q.Color, .18) : Ui.Deep), Padding = new Thickness(2, 7, 2, 5), Margin = new Thickness(0, 0, 5, 5) };
            cell.ToolTip = m == Smithy.Heart ? "Bossherz: jeder Boss lässt eins fallen. Nötig ab Episch." : $"{(known ? q.Name : "Noch unbekannt")}: fällt in „{Data.Acts[m].Name}“ (Stufen {m + 1}-1 bis {m + 1}-10)\nBringt: {string.Join(" oder ", q.Gives.Select(s => Data.Stats[(int)s].Name))}"; store.Children.Add(cell);
        }
        var left = V(Box(rank, 10), Box(V(T("Dein Material", 16, null, true), T("Jedes Gebiet hat sein eigenes. Fahr drüber und lies, wo es fällt.", 12, Dim), store), 10)); ((FrameworkElement)((StackPanel)left).Children[1]).Margin = new Thickness(0, 10, 0, 0);
        var modes = H(); foreach (var (n, k) in new[] { ("Neu schmieden", 0), ("Auffrischen", 1) }) { var b = Btn(n, () => Do(() => _fMode = k), _fMode == k); b.Margin = new Thickness(0, 0, 7, 0); b.Padding = new Thickness(16, 5, 16, 6); modes.Children.Add(b); }
        var (mid, right) = _fMode == 0 ? NewPiece() : Renew(); var body = new DockPanel(); modes.Margin = new Thickness(0, 0, 0, 10); DockPanel.SetDock(modes, Dock.Top); body.Children.Add(modes); body.Children.Add(mid);
        return Cols(10, (Px(296), left), (Star(), Box(body, 11)), (Px(330), Box(right, 11)));
    }
    static FrameworkElement Center2(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; return e; }
    FrameworkElement HeroRow() { var who = H(); foreach (int c in S.Party.Contains(_hero) ? S.Party : S.Party.Append(_hero)) { int k = c; var b = Btn(Face(k, 2, 44, 14), () => Do(() => { _hero = k; _made = null; }), _hero == k, true, 10); b.Padding = new Thickness(6, 3, 6, 3); b.Margin = new Thickness(0, 0, 6, 0); b.ToolTip = Data.Classes[k].Name; AutomationProperties.SetName(b, "Schmied: " + Data.Classes[k].Name); who.Children.Add(b); } return who; }
    /// <summary>Kosten mit Vorrat, was fehlt ist rot</summary>
    FrameworkElement Price(int mat, int n, int hearts, double gold)
    {
        var p = new StackPanel(); void L(Sprite s, double k, string name, double have, double need) { if (need <= 0) return; var d = new DockPanel { Margin = new Thickness(0, 4, 0, 0) }; var r = T($"{Fmt.N(have)} / {Fmt.N(need)}", 14, have >= need ? Txt : Bad, true); r.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); d.Children.Add(H(new Border { Width = 30, Child = Pic(s, k) }, Pad(T(name, 13, Txt), 6))); p.Children.Add(d); }
        L(Smithy.Pic(mat), 2, Smithy.All[mat].Name, S.Mats[mat], n); L(Smithy.Pic(Smithy.Heart), 2, "Bossherz", S.Mats[Smithy.Heart], hearts); L(Sprites.Misc("coin"), 3, "Gold", S.Gold, gold); return p;
    }
    (FrameworkElement, FrameworkElement) NewPiece()
    {
        var slot = (Slot)_fSlot; var wish = (Stat)_fStat; int mat = Smithy.For(wish), rar = _fRar; var p = new StackPanel(); T1("1. Für welchen Helden und welchen Platz?"); void T1(string s) { p.Children.Add(T(s, 15, Txt, true, p.Children.Count > 0 ? 14 : 0)); }
        p.Children.Add(Pad(HeroRow(), 0, 0, 7)); var sl = H(); sl.Margin = new Thickness(0, 8, 0, 0); for (int i = 0; i < 7; i++) { int k = i; var b = Btn(Pic(Sprites.Icon(i == 0 ? _hero : 8 + i, 3), 2), () => Do(() => { _fSlot = k; _made = null; }), _fSlot == k, true, 10); b.Padding = new Thickness(4); b.Margin = new Thickness(0, 0, 5, 0); b.ToolTip = ((Slot)k).ToString(); AutomationProperties.SetName(b, "Platz: " + (Slot)k); sl.Children.Add(b); } p.Children.Add(sl);
        T1("2. Welcher Wert soll sicher drauf sein?"); var g = new UniformGrid { Columns = 3, Margin = new Thickness(0, 7, 0, 0) }; foreach (var s in Enumerable.Range(0, 13).OrderBy(x => Smithy.For((Stat)x)))
        {
            int k = s, m = Smithy.For((Stat)k); bool known = S.BestStage >= m * 10; var b = Btn(H(new Border { Width = 28, Child = Pic(Smithy.Pic(m), 2, known ? 1 : .2) }, Pad(T(Data.Stats[k].Name, 13, Txt, _fStat == k), 6)), () => Do(() => { _fStat = k; _made = null; }), _fStat == k, known, 10); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(7, 4, 4, 4); b.Margin = new Thickness(0, 0, 5, 5);
            b.ToolTip = known ? $"Braucht {Smithy.All[m].Name}, du hast {Fmt.N(S.Mats[m])}" : $"Das Material dafür fällt ab Stufe {m + 1}-1"; ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Wunsch: " + Data.Stats[k].Name); g.Children.Add(b);
        }
        p.Children.Add(g); T1("3. Wie selten?"); var rw = new UniformGrid { Columns = 3, Margin = new Thickness(0, 7, 0, 0) }; for (int r = 1; r < 10; r++) { int k = r; bool can = S.ForgeRank >= Smithy.RankOf(r); var b = Btn(T(can ? Data.Rarities[r] : $"Ab Rang {Smithy.RankOf(r)}", 13, can ? B(Data.RarityColor[r]) : Dim, true), () => Do(() => { _fRar = k; _made = null; }), _fRar == k, can, 10); b.Padding = new Thickness(4, 5, 4, 5); b.Margin = new Thickness(0, 0, 5, 5); b.ToolTip = Data.Rarities[r]; ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Seltenheit: " + Data.Rarities[r]); rw.Children.Add(b); } p.Children.Add(rw);
        // Rechts: was dabei herauskommt
        if (_made is { } done && S.Bag.Contains(done))
        {
            var c = B(Data.RarityColor[done.Rarity]); var h = S.Heroes[_hero]; var ok = Btn("Anlegen", () => Do(() => { G.Equip(h, done); _made = null; }), true); ok.Height = 40; ok.Margin = new Thickness(0, 12, 0, 0); AutomationProperties.SetName(ok, "Geschmiedetes anlegen"); var again = Btn("In den Beutel und weiter", () => Do(() => _made = null)); again.Margin = new Thickness(0, 7, 0, 0);
            return (p, V(Center(T("Frisch geschmiedet", 17, null, true)), Center2(Pad(new Border { Child = ItemPic(done, 4), Width = 104, Height = 104, BorderBrush = c, BorderThickness = new Thickness(2), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Card, Data.RarityColor[done.Rarity], .6)), C(Ui.Pit)) }, 0, 0, 8)), Center(T(Data.ItemName(done), 16, c, true, 7)), Center(T($"{Data.Rarities[done.Rarity]} · Stufe {done.Level}", 12, Dim)), T("Links angelegt, rechts das neue Teil", 12, Dim, false, 10), Table(h.Gear[(int)done.Slot], done), done.Power >= 0 ? T($"{Data.Powers[done.Power].Name}: {Data.Powers[done.Power].Desc}", 12, Shine, false, 8) : new Border(), ok, again));
        }
        var col = B(Data.RarityColor[rar]); int free = Data.MaxAffixes(rar) - 1; var go = Btn("Schmieden", () => Do(() => { _made = G.Craft(slot, _hero, wish, rar); if (_made != null) Strike(_made, "GESCHMIEDET"); }), true, G.CanForge(wish, rar)); go.Height = 42; go.FontSize = Pt(16); go.Margin = new Thickness(0, 14, 0, 0); AutomationProperties.SetName(go, "Schmieden"); _live.Add(() => go.IsEnabled = G.CanForge(wish, rar));
        return (p, V(Center(T("Das kommt dabei heraus", 17, null, true)), Center2(Pad(new Border { Child = Pic(Sprites.Icon(slot == Slot.Waffe ? _hero : 8 + _fSlot, Math.Clamp(S.MaxStage / 14, 0, Data.MaterialCount - 1)), 4), Width = 104, Height = 104, BorderBrush = col, BorderThickness = new Thickness(2), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Card, Data.RarityColor[rar], .5)), C(Ui.Pit)) }, 0, 0, 8)),
            Center(T($"{Data.Rarities[rar]}: {slot}", 16, col, true, 7)), Center(T($"Stufe {S.MaxStage}, für {Data.Classes[_hero].Name}", 12, Dim)), T($"Sicher: {Data.Stats[_fStat].Name}, sehr hoch gewürfelt", 14, Txt, true, 12), T((free > 0 ? $"Dazu {(free == 1 ? "1 zufälliger Wert" : $"{free} zufällige Werte")}" : "Keine weiteren Werte") + (rar >= 4 ? " und eine zufällige Kraft" : ""), 13, Dim, false, 2), T("Kosten", 14, null, true, 14), Price(mat, Smithy.Need(rar), Smithy.HeartsFor(rar), Smithy.Gold(S, rar)), go));
    }
    (FrameworkElement, FrameworkElement) Renew()
    {
        var h = S.Heroes[_hero]; if (_made != null && !h.Gear.Contains(_made)) _made = null; var p = V(T("Alte Lieblingsteile wieder stark machen", 15, Txt, true), T("Auffrischen hebt ein Teil auf deine höchste Stufe. Seltenheit, Werte und Kraft bleiben genau so, wie sie sind.", 13, Dim, false, 2), Pad(HeroRow(), 0, 0, 12)); var g = new UniformGrid { Columns = 2, Margin = new Thickness(0, 12, 0, 0) };
        foreach (var sl in Enum.GetValues<Slot>()) if (h.Gear[(int)sl] is { } it) { var t = Tile(it, sl, _hero, () => Do(() => _made = it), _made == it, 58); t.Margin = new Thickness(0); AutomationProperties.SetName(t, "Auffrischen: " + sl); var bx = new Border { Child = Cols(9, (Px(63), t), (Star(), V(T(Data.ItemName(it), 12, B(Data.RarityColor[it.Rarity]), true), T(it.Level >= S.MaxStage ? $"Stufe {it.Level}, frischer geht es nicht" : $"Stufe {it.Level} → {S.MaxStage}", 12, Dim)))), Background = B(Ui.Row), Padding = new Thickness(6), Margin = new Thickness(0, 0, 6, 6) }; g.Children.Add(bx); }
        if (g.Children.Count == 0) p.Children.Add(T($"{Data.Classes[_hero].Name} trägt noch nichts.", 13, Dim, false, 12)); p.Children.Add(g);
        if (_made is not { } i) return (p, V(T("Kein Teil gewählt", 16, Txt, true), T("Klick in der Mitte auf ein Teil, das der Held trägt.", 13, Dim, false, 4)));
        bool fresh = i.Level >= S.MaxStage; var go = Btn("Auffrischen", () => Do(() => { if (G.Refresh(i)) Strike(i, $"JETZT STUFE {i.Level}"); }), true, G.CanRefresh(i)); go.Height = 42; go.FontSize = Pt(16); go.Margin = new Thickness(0, 14, 0, 0); AutomationProperties.SetName(go, "Jetzt auffrischen"); _live.Add(() => go.IsEnabled = G.CanRefresh(i)); var now = new Item { Slot = i.Slot, Cls = i.Cls, Shape = i.Shape, Rarity = i.Rarity, Level = Math.Max(i.Level, S.MaxStage), Affixes = i.Affixes };
        var r = V(Center(T(Data.ItemName(i), 16, B(Data.RarityColor[i.Rarity]), true)), Center(T(fresh ? "Schon auf deiner höchsten Stufe" : $"Links Stufe {i.Level}, rechts Stufe {S.MaxStage}", 12, Dim)), Table(i, now)); if (!fresh) { r.Children.Add(T("Kosten", 14, null, true, 14)); r.Children.Add(Price(Smithy.RefreshStuff(i), Smithy.RefreshNeed(i), Smithy.RefreshHearts(i), Smithy.Gold(S, i.Rarity) / 2)); r.Children.Add(go); } return (p, r);
    }
}
