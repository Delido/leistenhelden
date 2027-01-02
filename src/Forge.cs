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
    static readonly int[] Mats = [6, 10, 18, 34, 60, 100, 160, 240, 340, 480], Hearts = [0, 0, 0, 1, 2, 4, 7, 11, 16, 24], RankFor = [1, 1, 2, 5, 9, 13, 18, 24, 32, 42];
    public static int Need(int rarity) => Mats[rarity]; public static int HeartsFor(int rarity) => Hearts[rarity]; public static int RankOf(int rarity) => RankFor[rarity];
    public static double XpFor(int rank) => Math.Round(20 * Math.Pow(rank, 1.7));
    public static double Gold(Save s, int rarity) => Math.Ceiling(50 * Data.Scale(s.MaxStage) * (1 + rarity));
    /// <summary>So viele Stufen lässt sich ein Teil insgesamt auffrischen. Danach ist es am Ende, und es braucht ein neues.</summary>
    public static readonly int Reach = (int)Tune.Reach;
    /// <summary>Auffrischen hebt ein Teil in Richtung der eigenen höchsten Stufe, alles andere daran bleibt</summary>
    public static int RefreshStuff(Item i) => i.Affixes.Count > 0 ? For(i.Affixes[0].Stat) : 0;
    public static int RefreshNeed(Item i) => (int)Math.Ceiling(Need(i.Rarity) * .5); public static int RefreshHearts(Item i) => Hearts[i.Rarity] / 2;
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
    public bool CanForge(Stat wish, int rarity) => rarity is >= 1 and <= 9 && rarity <= RarityBest && S.ForgeRank >= Smithy.RankOf(rarity) && S.Mats[Smithy.For(wish)] >= Smithy.Need(rarity) && S.Mats[Smithy.Heart] >= Smithy.HeartsFor(rarity) && S.Gold >= Smithy.Gold(S, rarity);
    /// <summary>Ein neues Teil: Platz, Seltenheit und ein Wert sind gewählt, der Rest ist Glück</summary>
    public Item? Craft(Slot slot, int cls, Stat wish, int rarity)
    {
        if (!CanForge(wish, rarity) || !PayForge(Smithy.For(wish), Smithy.Need(rarity), Smithy.HeartsFor(rarity), Smithy.Gold(S, rarity))) return null;
        var i = RollItem(S.MaxStage, 1, 0, rarity); i.Slot = slot; i.Cls = cls; i.Shape = R.Next(Data.Shapes(slot)); i.Rarity = rarity; i.Power = rarity >= 4 ? R.Next(Data.Powers.Length) : -1; i.Affixes.Clear();
        i.Affixes.Add(new Affix { Stat = wish, Value = Wished(wish, rarity) }); while (i.Affixes.Count < Data.MaxAffixes(rarity)) AddAffix(i);
        S.Crafted++; S.ItemsFound++; S.BestRarity = Math.Max(S.BestRarity, rarity); S.Bag.Add(i); if (Visual) Play(Sfx.Rare); Changed(); return i;
    }
    double Wished(Stat wish, int rarity) => Math.Round(Data.Stats[(int)wish].Max * (1 + rarity * .12) * (1 + Math.Min(50, S.ForgeRank) * .005), 1);
    /// <summary>Was beim Schmieden mindestens herauskommt: Grundwerte und Wunschwert, ohne das Glück obendrauf</summary>
    public Item Sure(Slot slot, int cls, Stat wish, int rarity) => new() { Slot = slot, Cls = cls, Level = S.MaxStage, Rarity = rarity, Affixes = [new Affix { Stat = wish, Value = Wished(wish, rarity) }] };
    /// <summary>Bis zu dieser Stufe lässt sich das Teil jetzt auffrischen</summary>
    public int FreshLevel(Item i) => Math.Max(i.Level, Math.Min(S.MaxStage, i.Level + Math.Max(0, Smithy.Reach - i.Up)));
    /// <summary>Dasselbe Teil, so weit aufgefrischt wie möglich</summary>
    public Item Renewed(Item i) => new() { Slot = i.Slot, Cls = i.Cls, Shape = i.Shape, Mat = i.Mat, Rarity = i.Rarity, Level = FreshLevel(i), Up = i.Up + FreshLevel(i) - i.Level, Fine = i.Fine, Affixes = i.Affixes, Power = i.Power, Set = i.Set, Gems = i.Gems };
    public bool CanRefresh(Item i) => FreshLevel(i) > i.Level && S.Mats[Smithy.RefreshStuff(i)] >= Smithy.RefreshNeed(i) && S.Mats[Smithy.Heart] >= Smithy.RefreshHearts(i) && S.Gold >= Smithy.Gold(S, i.Rarity) / 2;
    public bool Refresh(Item i) { if (!CanRefresh(i) || !PayForge(Smithy.RefreshStuff(i), Smithy.RefreshNeed(i), Smithy.RefreshHearts(i), Smithy.Gold(S, i.Rarity) / 2)) return false; int to = FreshLevel(i); i.Up += to - i.Level; i.Level = to; Renews++; if (Visual) Play(Sfx.Rare); Changed(); return true; }
}

sealed partial class Panel
{
    int _fSlot = 1, _fStat = -1, _fRar; bool _fPick; Item? _made;   // Wert -1 und Seltenheit 0 heißen: das Spiel sucht aus
    enum Way3 { Beutel, Frisch, Neu }
    /// <summary>Was an einem Platz jetzt sofort geht und den Helden stärker macht</summary>
    readonly record struct Advice(int Cls, Slot Slot, Way3 How, double Gain, Item It);
    static bool Known(Save s, int stat) { int m = Smithy.For((Stat)stat); return s.BestStage >= m * 10; }
    int TopRarity => Enumerable.Range(1, 9).Last(r => Smithy.RankOf(r) <= S.ForgeRank && (r == 1 || r <= G.RarityBest));
    /// <summary>Was fehlt noch für diese Seltenheit?</summary>
    string ForgeNeeds(int r) => $"{Data.Rarities[r]} schmieden: " + string.Join(" und ", new[] { Smithy.RankOf(r) > S.ForgeRank ? $"Rang {Smithy.RankOf(r)}" : "", r > G.RarityBest ? $"Stufe {Data.StageName(Data.RarityMake[r]).Split(' ')[0]}" : "" }.Where(x => x != ""));
    /// <summary>Die beste Mischung aus Wert und Seltenheit, die das Material hergibt. Reicht es für nichts, dann die beste, für die noch etwas fehlt.</summary>
    (Stat Wish, int Rar, double Gain, bool Can) BestForge(HeroSave h, Slot slot, int stat, int rar)
    {
        int top = TopRarity; (Stat, int, double, bool)? best = null; for (int s = 0; s < Data.Stats.Length; s++)
        {
            if (stat >= 0 ? s != stat : !Known(S, s)) continue; int r = rar > 0 ? rar : Enumerable.Range(1, top).LastOrDefault(q => G.CanForge((Stat)s, q)); bool can = r > 0 && G.CanForge((Stat)s, r); if (r == 0) r = top;
            double g = Gain(h, G.Sure(slot, h.Cls, (Stat)s, r)); if (best is not { } b || can && !b.Item4 || can == b.Item4 && g > b.Item3) best = ((Stat)s, r, g, can);
        }
        return best!.Value;
    }
    Item? BestInBag(HeroSave h, Slot slot, ICollection<Item>? taken = null) => S.Bag.Where(i => i.Slot == slot && Game.Fits(h, i) && taken?.Contains(i) != true).Select(i => (i, g: Gain(h, i))).Where(x => x.g > Game.Worth).OrderByDescending(x => x.g).Select(x => x.i).FirstOrDefault();
    /// <summary>Was lohnt sich an diesem Platz gerade am meisten? Nur, was Material und Gold auch hergeben.</summary>
    Advice? Best(HeroSave h, Slot slot, ICollection<Item>? taken = null)
    {
        var l = new List<Advice>(); if (BestInBag(h, slot, taken) is { } bag) l.Add(new(h.Cls, slot, Way3.Beutel, Gain(h, bag), bag)); if (h.Gear[(int)slot] is { } it && G.CanRefresh(it)) { var n = G.Renewed(it); l.Add(new(h.Cls, slot, Way3.Frisch, Gain(h, n), n)); }
        var f = BestForge(h, slot, -1, 0); if (f.Can) l.Add(new(h.Cls, slot, Way3.Neu, f.Gain, G.Sure(slot, h.Cls, f.Wish, f.Rar))); return l.Where(x => x.Gain > Game.Worth).OrderByDescending(x => x.Gain).Cast<Advice?>().FirstOrDefault();
    }
    static string Pct(double g) => (g < 0 ? "−" : "+") + (Math.Abs(g) * 100).ToString(Math.Abs(g) < .1 ? "0.#" : "0", Fmt.De) + " %";
    public void Choose_(int cls, Slot slot) => Choose(cls, slot);
    void Choose(int cls, Slot slot) { _hero = cls; _fSlot = (int)slot; _fStat = -1; _fRar = 0; _fPick = false; _made = null; }
    FrameworkElement ForgePage()
    {
        // Links: Schmied, Rang und Vorrat
        var smith = Pic(Sprites.BigSmith(0), 2); _soft.Add(n => smith.Source = Bmp(Sprites.BigSmith(Fluent.Loop(n, Mobs.SmithRound, S.Set.Smooth, 2)), 2)); int next = TopRarity < 9 ? TopRarity + 1 : 0;
        if (_swap >= 0) smith.Visibility = Visibility.Collapsed;   // Platz für den Tausch
        var rank = V(smith, Center(T($"Schmiederang {S.ForgeRank}", 19, null, true, 6)), Progress(S.ForgeXp / Smithy.XpFor(S.ForgeRank), Accent), Center(T(next > 0 ? ForgeNeeds(next) : "Du kannst alles schmieden.", 12, Dim, false, 5)));
        var store = new UniformGrid { Columns = 3, Margin = new Thickness(0, 6, 0, 0) }; for (int m = 0; m < 9; m++)
        {
            var q = Smithy.All[m]; bool known = m == Smithy.Heart || S.BestStage >= m * 10; int k = m; var n = T(Fmt.N(S.Mats[m]), 15, S.Mats[m] > 0 ? Txt : Dim, true); _live.Add(() => n.Text = Fmt.N(S.Mats[k]));
            var cell = new Border { Child = V(Center2(Pic(Smithy.Pic(m), 4, known ? 1 : .15)), Center(n), Center(T(known ? q.Name : "???", 11, Dim))), Background = B(known ? Sprites.Mix(Ui.Ink, q.Color, .18) : Ui.Deep), Padding = new Thickness(2, 7, 2, 5), Margin = new Thickness(0, 0, 5, 5) }; if (_swap == m) { cell.BorderBrush = Accent; cell.BorderThickness = new Thickness(2); cell.Padding = new Thickness(0, 5, 0, 3); }
            cell.ToolTip = m == Smithy.Heart ? "Bossherz: jeder Boss lässt eins fallen. Nötig ab Episch." : $"{(known ? q.Name : "Noch unbekannt")}: fällt in „{Data.Acts[m].Name}“ (Stufen {m + 1}-1 bis {m + 1}-10)\nBringt: {string.Join(" oder ", q.Gives.Select(s => Data.Stats[(int)s].Name))}" + (G.Knows(m) ? "\nKlick: gegen anderes Material eintauschen" : ""); if (!G.Knows(m)) { store.Children.Add(cell); continue; }
            var pick = new Button { Style = (Style)Resources["spot"], Content = cell, HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = cell.ToolTip }; cell.ToolTip = null; pick.Click += (_, _) => Do(() => { _swap = _swap == k ? -1 : k; _from = -1; }); AutomationProperties.SetName(pick, "Material: " + q.Name); store.Children.Add(pick);
        }
        var left = V(Box(rank, 10), Box(V(T("Dein Material", 16, null, true), store, _swap >= 0 ? TradeBox() : new Border()), 10)); ((FrameworkElement)((StackPanel)left).Children[1]).Margin = new Thickness(0, 10, 0, 0);
        return Cols(10, (Px(294), left), (Star(), Box(Worn(), 11)), (Px(362), Box(Detail(), 11)));
    }
    /// <summary>Mitte: die ganze Gruppe mit allem, was sie trägt, und darunter alles, was jetzt sofort geht</summary>
    FrameworkElement Worn()
    {
        var who = (S.Party.Contains(_hero) ? S.Party : S.Party.Append(_hero)).ToList(); var p = V(T("Wer trägt was?", 17, null, true)); var tips = new List<Advice>();
        var g = new Grid { Margin = new Thickness(0, 7, 0, 0) }; for (int c = 0; c < 8; c++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c == 0 ? Px(136) : Star() }); for (int r = 0; r <= who.Count; r++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        void At(FrameworkElement e, int r, int c) { Grid.SetRow(e, r); Grid.SetColumn(e, c); g.Children.Add(e); } for (int c = 0; c < 7; c++) At(Center(T(((Slot)c).ToString(), 11, c == _fSlot ? Shine : Dim)), 0, c + 1);
        for (int r = 0; r < who.Count; r++)
        {
            var h = S.Heroes[who[r]]; var f = Face(h.Cls, 2, 44, 14); f.VerticalAlignment = VerticalAlignment.Center; var nm = T(Data.Classes[h.Cls].Name, 13, Txt, true); nm.TextWrapping = TextWrapping.NoWrap; nm.VerticalAlignment = VerticalAlignment.Center; nm.Margin = new Thickness(7, 0, 0, 0); var wf = H(f, nm); wf.VerticalAlignment = VerticalAlignment.Center; if (h.Cls == _hero) { var line = new Border { Background = B(Sprites.Mix(Ui.Row, 0xFFFFC94A, .13)), Margin = new Thickness(-5, 1, 0, 1) }; Grid.SetColumnSpan(line, 8); At(line, r + 1, 0); } At(wf, r + 1, 0);
            for (int c = 0; c < 7; c++)
            {
                var sl = (Slot)c; var it = h.Gear[c]; var a = Best(h, sl); if (a is { } q) tips.Add(q); var t = Tile(it, sl, h.Cls, () => Do(() => Choose(h.Cls, sl)), h.Cls == _hero && c == _fSlot, 52); if (a is { } can) { var mk = WayPic(can.How); mk.HorizontalAlignment = HorizontalAlignment.Left; mk.VerticalAlignment = VerticalAlignment.Bottom; mk.Margin = new Thickness(-1, 0, 0, -1); mk.IsHitTestVisible = false; if (t.Content is Grid tg) tg.Children.Add(mk); } t.Margin = new Thickness(0, 3, 0, 3); t.HorizontalAlignment = HorizontalAlignment.Center;
                if (it == null) t.ToolTip = $"{sl}: leer"; AutomationProperties.SetName(t, $"Trägt: {Data.Classes[h.Cls].Name} {sl}"); At(t, r + 1, c + 1);
            }
        }
        p.Children.Add(g); if (_fPick) { p.Children.Add(Wishes()); return p; }
        // Nur, was Beutel, Material und Gold wirklich hergeben. Ein Teil aus dem Beutel steht nur bei einem Helden.
        var taken = new HashSet<Item>(); var show = new List<Advice>(); foreach (var a in tips.OrderByDescending(x => x.Gain)) { var x = a; if (a.How == Way3.Beutel && !taken.Add(a.It)) { if (Best(S.Heroes[a.Cls], a.Slot, taken) is not { } other) continue; if (other.How == Way3.Beutel) taken.Add(other.It); x = other; } show.Add(x); }
        var plan = G.Outfit(); if (show.Count == 0 && plan.Empty) { p.Children.Add(T("Gerade gibt es hier nichts zu tun", 16, null, true, 10)); p.Children.Add(Lack()); return p; }
        var head = new DockPanel { Margin = new Thickness(0, 9, 0, 0) }; var n = T(show.Count == 0 ? "" : show.Count == 1 ? "1 Teil" : $"{show.Count} Teile", 14, Dim); n.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(n, Dock.Right); head.Children.Add(n); head.Children.Add(T("Das kannst du jetzt machen", 16, null, true)); p.Children.Add(head);
        if (plan.Steps.Count > 1 || show.Count == 0) p.Children.Add(OutfitBox(plan)); var list = new StackPanel(); const int few = 10; foreach (var x in show.OrderByDescending(x => x.Gain).Take(few)) list.Children.Add(AdviceCard(x)); if (show.Count > few) list.Children.Add(Center(T($"Die übrigen {show.Count - few} rücken nach, oder klick oben auf ein Teil mit Zeichen.", 12, Dim, false, 6)));
        p.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Math.Max(160, 606 - 64 * who.Count - 62) }); if (plan.Empty) p.Children.Add(Lack());
        return p;
    }
    /// <summary>Zeichen auf den Teilen und in der Liste: Pfeil = auffrischen, Beutel = anlegen, Hammer = neu schmieden</summary>
    static FrameworkElement WayPic(Way3 w)
    {
        var (g, c) = w switch { Way3.Frisch => ("...kk...|..k11k..|.k1111k.|k111111k|kkk22kkk|..k22k..|..k22k..|..kkkk..", new uint[] { 0xFF9CFF7A, 0xFF4CC850, 0 }), Way3.Beutel => ("..k33k..|...kk...|..k33k..|.k1111k.|k111112k|k113312k|k111122k|.kkkkkk.", [0xFFE0A468, 0xFFA8703C, 0xFFFFE07A]), _ => (".kkkkkk.|k111112k|k111122k|.kk33kk.|..k33k..|..k33k..|..k33k..|..kkkk..", [0xFFF0F4FF, 0xFF9AA4BC, 0xFFC8864C]) };
        var s = Sprites.Once("weg" + w, 8, 8, g.Replace("|", "").Select(x => x switch { '.' => 0u, 'k' => 0xFF17101F, _ => c[x - '1'] }).ToArray()); var i = Pic(s, 2); i.ToolTip = w switch { Way3.Frisch => "Auffrischen", Way3.Beutel => "Aus dem Beutel anlegen", _ => "Neu schmieden" }; return i;
    }
    /// <summary>Eine Sache, die jetzt geht: wer, welches Teil, alt und neu, was es bringt, was es kostet. Der Knopf führt ihn gleich aus.</summary>
    FrameworkElement AdviceCard(Advice x)
    {
        var h = S.Heroes[x.Cls]; var it = h.Gear[(int)x.Slot]; string who = Data.Classes[x.Cls].Name; var wish = x.How == Way3.Neu ? x.It.Affixes[0].Stat : default; FrameworkElement Small(Item? i) { var t = Tile(i, x.Slot, x.Cls, () => Do(() => Choose(x.Cls, x.Slot)), false, 52); t.Margin = new Thickness(0); t.VerticalAlignment = VerticalAlignment.Center; if (i == null) t.ToolTip = $"{x.Slot}: leer"; return t; }
        var face = V(Center2(Face(x.Cls, 2, 44, 14)), Center(T(who, 12, Txt, true, 2))); ((TextBlock)face.Children[1]).TextWrapping = TextWrapping.NoWrap; face.VerticalAlignment = VerticalAlignment.Center; var arrow = T("→", 20, Dim); arrow.VerticalAlignment = VerticalAlignment.Center; arrow.Margin = new Thickness(5, 0, 5, 3);
        var sides = H(Small(it), arrow, Small(x.How == Way3.Beutel ? x.It : Shown(x.It))); sides.VerticalAlignment = VerticalAlignment.Center;
        string what = x.How switch { Way3.Beutel => $"{x.Slot} aus dem Beutel anlegen", Way3.Frisch => $"{x.Slot} auffrischen", _ => $"{x.Slot} neu schmieden ({Data.Rarities[x.It.Rarity]})" };
        var gain = T($"{(x.How == Way3.Neu ? "Mindestens " : "")}{Pct(x.Gain)[1..]} stärker", 14, Good, true); gain.ToolTip = x.How == Way3.Neu ? $"Sicher ist {Data.Stats[(int)wish].Name}. Dazu kommen zufällige Werte, es kann also nur besser werden." : null; var eff = T(Effect(h, x.It), 13, Txt);
        var cost = H(); void C(Sprite s, double k, double n, string tip) { if (n <= 0) return; var t = T(Fmt.N(n), 13, Dim, true); t.VerticalAlignment = VerticalAlignment.Center; var q = H(Pic(s, k), Pad(t, 4)); q.Margin = new Thickness(0, 0, 12, 0); q.ToolTip = tip; q.Background = Brushes.Transparent; cost.Children.Add(q); }
        if (x.How == Way3.Frisch) { C(Smithy.Pic(Smithy.RefreshStuff(it!)), 2, Smithy.RefreshNeed(it!), Smithy.All[Smithy.RefreshStuff(it!)].Name); C(Smithy.Pic(Smithy.Heart), 2, Smithy.RefreshHearts(it!), "Bossherzen"); C(Sprites.Misc("coin"), 2, Smithy.Gold(S, it!.Rarity) / 2, "Gold"); } else if (x.How == Way3.Neu) { C(Smithy.Pic(Smithy.For(wish)), 2, Smithy.Need(x.It.Rarity), Smithy.All[Smithy.For(wish)].Name); C(Smithy.Pic(Smithy.Heart), 2, Smithy.HeartsFor(x.It.Rarity), "Bossherzen"); C(Sprites.Misc("coin"), 2, Smithy.Gold(S, x.It.Rarity), "Gold"); } else cost.Children.Add(T("Kostet nichts", 12, Dim));
        var go = Btn(x.How switch { Way3.Beutel => "Anlegen", Way3.Frisch => "Auffrischen", _ => "Schmieden" }, () => Do(() =>
        {
            Choose(x.Cls, x.Slot); if (x.How == Way3.Beutel) G.Equip(h, x.It); else if (x.How == Way3.Frisch) { if (G.Refresh(it!)) Strike(it!, $"JETZT STUFE {it!.Level}"); } else { _made = G.Craft(x.Slot, x.Cls, wish, x.It.Rarity); if (_made != null) Strike(_made, "GESCHMIEDET"); }
        }), true); go.Width = 128; go.Height = 38; AutomationProperties.SetName(go, $"Machen: {who} {x.Slot}"); cost.HorizontalAlignment = HorizontalAlignment.Center; cost.Margin = new Thickness(0, 4, 0, 0); var right = V(go, cost); right.VerticalAlignment = VerticalAlignment.Center;
        var mark = WayPic(x.How); mark.Margin = new Thickness(0, 0, 7, 0); var top = Cols(0, (GridLength.Auto, mark), (Star(), T(what, 15, Txt, true))); var tx = V(top, gain, eff); tx.VerticalAlignment = VerticalAlignment.Center; return new Border { Child = Cols(12, (Px(72), face), (GridLength.Auto, sides), (Star(), tx), (GridLength.Auto, right)), Background = B(Ui.Row), BorderBrush = B(Ui.Edge), BorderThickness = new Thickness(1), Padding = new Thickness(6, 4, 8, 4), Margin = new Thickness(0, 5, 0, 0) };
    }
    /// <summary>Gerechnetes Teil ohne den Punkt für Neues</summary>
    static Item Shown(Item i) { i.New = false; return i; }
    /// <summary>Was ein Teil am Helden wirklich ändert, die größten Unterschiede zuerst: „+190K Schaden, +2 % Krit-Chance“</summary>
    string Effect(HeroSave h, Item i, int max = 3)
    {
        var a = HeroStats.Of(S, h); var b = HeroStats.Of(S, h, i); var l = new List<(double Size, string Text)>(); string Sg(double d) => d < 0 ? "−" : "+"; void Big(double u, double v, string n) { double d = v - u; if (Math.Abs(d) > u * .001) l.Add((Math.Abs(d) / Math.Max(1, u) * 100, $"{Sg(d)}{Fmt.N(Math.Abs(d))} {n}")); } void Per(double u, double v, string n) { double d = v - u; if (Math.Abs(d) >= .05) l.Add((Math.Abs(d) * .5, $"{Sg(d)}{Num(Math.Abs(d))} % {n}")); }
        Big(a.Atk, b.Atk, "Schaden"); Big(a.Hp, b.Hp, "Leben"); Big(a.Def, b.Def, "Rüstung"); if (a.Speed > 0) Per(0, (b.Speed / a.Speed - 1) * 100, "Tempo"); Per(a.Crit, b.Crit, "Krit-Chance"); Per(a.CritDmg, b.CritDmg, "Krit-Schaden"); Per(a.Dodge, b.Dodge, "Ausweichen"); Per(a.Leech, b.Leech, "Lebensraub"); Per(a.Boss, b.Boss, "gegen Bosse"); Per(a.Cdr, b.Cdr, "Fähigkeitstempo"); Per(a.Gold, b.Gold, "Goldfund"); Per(a.Magic, b.Magic, "Beuteglück");
        return l.Count == 0 ? "ändert fast nichts" : string.Join(", ", l.OrderByDescending(x => x.Size).Take(max).Select(x => x.Text));
    }
    /// <summary>Auswahl des sicheren Werts, der beste für den Helden zuerst</summary>
    FrameworkElement Wishes()
    {
        var h = S.Heroes[_hero]; var slot = (Slot)_fSlot; int rar = BestForge(h, slot, _fStat, _fRar).Rar; var g = new UniformGrid { Columns = 3, Margin = new Thickness(0, 6, 0, 0) }; var p = V(T($"Welcher Wert soll sicher auf {Data.Classes[_hero].Name}: {slot}?", 16, null, true, 12), g);
        var auto = Btn("Das Spiel sucht aus", () => Do(() => { _fStat = -1; _fPick = false; }), _fStat < 0); auto.Margin = new Thickness(0, 0, 5, 5); auto.Padding = new Thickness(4); AutomationProperties.SetName(auto, "Wunsch: automatisch"); g.Children.Add(auto);
        foreach (var (k, gain) in Enumerable.Range(0, Data.Stats.Length).Select(k => (k, Known(S, k) ? Gain(h, G.Sure(slot, h.Cls, (Stat)k, rar)) : -9)).OrderByDescending(x => x.Item2))
        {
            int m = Smithy.For((Stat)k); bool known = Known(S, k), rich = S.Mats[m] >= Smithy.Need(rar); var n = T(Data.Stats[k].Name, 13, Txt, _fStat == k); n.VerticalAlignment = VerticalAlignment.Center; var v = T(known ? Pct(gain) : "", 12, gain > 0 ? Good : Dim, true); v.VerticalAlignment = VerticalAlignment.Center;
            var b = Btn(Cols(5, (Px(24), Pic(Smithy.Pic(m), 2, known ? 1 : .2)), (Star(), n), (GridLength.Auto, v)), () => Do(() => { _fStat = k; _fPick = false; }), _fStat == k, known, 10); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new Thickness(6, 3, 7, 3); b.Margin = new Thickness(0, 0, 5, 5); if (!rich) b.Opacity = .6;
            b.ToolTip = known ? $"Braucht {Smithy.Need(rar)} {Smithy.All[m].Name}, du hast {Fmt.N(S.Mats[m])}" : $"Das Material dafür fällt ab Stufe {m + 1}-1"; ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Wunsch: " + Data.Stats[k].Name); g.Children.Add(b);
        }
        return p;
    }
    static FrameworkElement Center2(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; return e; }
    /// <summary>Kosten mit Vorrat, was fehlt ist rot</summary>
    FrameworkElement Price(int mat, int n, int hearts, double gold)
    {
        var p = new StackPanel(); void L(Sprite s, double k, string name, double have, double need) { if (need <= 0) return; var d = new DockPanel { Margin = new Thickness(0, 4, 0, 0) }; var r = T($"{Fmt.N(have)} / {Fmt.N(need)}", 14, have >= need ? Txt : Bad, true); r.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); d.Children.Add(H(new Border { Width = 30, Child = Pic(s, k) }, Pad(T(name, 13, Txt), 6))); p.Children.Add(d); }
        L(Smithy.Pic(mat), 2, Smithy.All[mat].Name, S.Mats[mat], n); L(Smithy.Pic(Smithy.Heart), 2, "Bossherz", S.Mats[Smithy.Heart], hearts); L(Sprites.Misc("coin"), 3, "Gold", S.Gold, gold); return p;
    }
    /// <summary>Rechts: alles, was man mit dem gewählten Teil tun kann</summary>
    FrameworkElement Detail()
    {
        var h = S.Heroes[_hero]; var slot = (Slot)_fSlot; string name = Data.Classes[_hero].Name; if (_made is { } done && S.Bag.Contains(done)) return Forged(h, done);
        var it = h.Gear[_fSlot]; var t = Tile(it, slot, _hero, () => { }, false, 58); t.Margin = new Thickness(0); t.IsHitTestVisible = it != null; var p = V(Cols(11, (Px(63), t), (Star(), V(T($"{name}: {slot}", 17, null, true), it != null ? T(Data.ItemName(it), 13, B(Data.RarityColor[it.Rarity]), true, 1) : T("Hier trägt der Held noch nichts.", 13, Dim, false, 1), T(it != null ? $"{Data.Rarities[it.Rarity]} · Stufe {it.Level}" : "", 12, Dim)))));
        StackPanel Part(string title, double? gain, string pre = "") { var head = new DockPanel(); if (gain is { } q) { var r = T(pre + Pct(q), 15, q > 0 ? Good : Dim, true); DockPanel.SetDock(r, Dock.Right); r.ToolTip = $"So viel {(q < 0 ? "schwächer" : "stärker")} wird {name} dadurch"; head.Children.Add(r); } head.Children.Add(T(title, 15, Txt, true)); var b = V(head); p.Children.Add(new Border { Child = b, Background = B(Ui.Row), Padding = new Thickness(10, 6, 10, 9), Margin = new Thickness(0, 9, 0, 0) }); return b; }
        Button Go(string n, string auto, Action a, Func<bool> can) { var b = Btn(n, a, true, can()); b.Height = 36; b.FontSize = Pt(15); b.Margin = new Thickness(0, 9, 0, 0); AutomationProperties.SetName(b, auto); _live.Add(() => b.IsEnabled = can()); return b; }
        if (BestInBag(h, slot) is { } bag) { var b = Part("Im Beutel liegt etwas Besseres", Gain(h, bag)); var bn = T($"{Data.ItemName(bag)}, Stufe {bag.Level}", 13, B(Data.RarityColor[bag.Rarity]), true, 1); bn.ToolTip = CompareTip(bag, h); b.Children.Add(bn); b.Children.Add(T(Effect(h, bag), 13, Txt, false, 2)); b.Children.Add(Go("Anlegen", "Aus dem Beutel anlegen", () => Do(() => G.Equip(h, bag)), () => true)); }
        if (it != null && it.Level >= S.MaxStage) p.Children.Add(T("Auffrischen ist nicht nötig, das Teil ist schon auf deiner höchsten Stufe.", 12, Dim, false, 9));
        else if (it != null && G.FreshLevel(it) <= it.Level) p.Children.Add(T($"Dieses Teil ist ausgereizt: Es wurde schon {it.Up} Stufen aufgefrischt, mehr geht nicht. Halte nach einem neuen Ausschau.", 13, Bad, true, 9));
        else if (it != null) { var b = Part("Auffrischen", Gain(h, G.Renewed(it))); b.Children.Add(T($"Stufe {it.Level} → {G.FreshLevel(it)}, sonst bleibt alles gleich. Danach {(Smithy.Reach - G.Renewed(it).Up is > 0 and var rest ? $"gehen noch {rest} Stufen" : "ist das Teil ausgereizt")}.", 12, Dim)); b.Children.Add(T(Effect(h, G.Renewed(it)), 13, Txt, false, 2)); int rm = Smithy.RefreshStuff(it), rn2 = Smithy.RefreshNeed(it), rh = Smithy.RefreshHearts(it); double rg = Smithy.Gold(S, it.Rarity) / 2;
            if (!G.CanRefresh(it)) b.Children.Add(T("Geht noch nicht. Dir fehlt: " + string.Join(", ", new[] { S.Mats[Smithy.Heart] < rh ? $"{rh - S.Mats[Smithy.Heart]} {(rh - S.Mats[Smithy.Heart] == 1 ? "Bossherz" : "Bossherzen")}" : "", S.Mats[rm] < rn2 ? $"{rn2 - S.Mats[rm]} {Smithy.All[rm].Name}" : "", S.Gold < rg ? $"{Fmt.N(rg - S.Gold)} Gold" : "" }.Where(x => x != "")), 13, Bad, true, 4));
            else { b.Children.Add(Price(rm, rn2, rh, rg)); b.Children.Add(Go("Auffrischen", "Jetzt auffrischen", () => Do(() => { if (G.Refresh(it)) Strike(it, $"JETZT STUFE {it.Level}"); }), () => G.CanRefresh(it))); } }
        // Neu schmieden: Seltenheit und Wert sind schon passend gewählt
        var f = BestForge(h, slot, _fStat, _fRar); int rar = f.Rar, top = TopRarity, free = Data.MaxAffixes(rar) - 1; var n = Part("Neu schmieden", f.Gain, f.Gain > 0 ? "mind. " : "ohne Glück "); void Step(int d) => Do(() => { _fRar = Math.Clamp(rar + d, 1, top); });
        Button Small(string c, string auto, Action a, bool on) { var b = Btn(c, a, false, on); b.Padding = new Thickness(11, 2, 11, 3); AutomationProperties.SetName(b, auto); return b; } var rn = Center(T(Data.Rarities[rar], 15, B(Data.RarityColor[rar]), true)); rn.VerticalAlignment = VerticalAlignment.Center; var more = Small("+", "Seltener", () => Step(1), rar < top); more.ToolTip = rar < top ? "Seltener, braucht mehr Material" : top < 9 ? ForgeNeeds(top + 1) : "Seltener geht es nicht"; ToolTipService.SetShowOnDisabled(more, true);
        n.Children.Add(Pad(Cols(6, (GridLength.Auto, Small("−", "Häufiger", () => Step(-1), rar > 1)), (Star(), rn), (GridLength.Auto, more)), 0, 0, 6)); var wn = T($"Sicher drauf: {Data.Stats[(int)f.Wish].Name}", 13, Txt, true); wn.VerticalAlignment = VerticalAlignment.Center; n.Children.Add(Pad(Cols(6, (Star(), wn), (GridLength.Auto, Small(_fPick ? "Zurück" : "Ändern", "Wunsch ändern", () => Do(() => _fPick = !_fPick), true))), 0, 0, 6));
        n.Children.Add(T((free > 0 ? $"Dazu {(free == 1 ? "1 zufälliger Wert" : $"{free} zufällige Werte")}" : "Keine weiteren Werte") + (rar >= 4 ? " und eine zufällige Kraft" : "") + (f.Gain <= 0 ? ". Ohne Glück schwächer als dein jetziges Teil." : ""), 12, Dim, false, 3)); n.Children.Add(Price(Smithy.For(f.Wish), Smithy.Need(rar), Smithy.HeartsFor(rar), Smithy.Gold(S, rar)));
        n.Children.Add(Go("Schmieden", "Schmieden", () => Do(() => { _made = G.Craft(slot, _hero, f.Wish, rar); if (_made != null) Strike(_made, "GESCHMIEDET"); }), () => G.CanForge(f.Wish, rar))); return p;
    }
    /// <summary>Das frisch geschmiedete Teil neben dem, was der Held gerade trägt</summary>
    FrameworkElement Forged(HeroSave h, Item done)
    {
        var c = B(Data.RarityColor[done.Rarity]); double g = Gain(h, done); var ok = Btn("Anlegen", () => Do(() => { G.Equip(h, done); _made = null; }), true); ok.Height = 40; ok.Margin = new Thickness(0, 12, 0, 0); AutomationProperties.SetName(ok, "Geschmiedetes anlegen"); var again = Btn("In den Beutel und weiter", () => Do(() => _made = null)); again.Margin = new Thickness(0, 7, 0, 0);
        return V(Center(T("Frisch geschmiedet", 17, null, true)), Center2(Pad(new Border { Child = ItemPic(done, 4), Width = 104, Height = 104, BorderBrush = c, BorderThickness = new Thickness(2), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Card, Data.RarityColor[done.Rarity], .6)), C(Ui.Pit)) }, 0, 0, 8)), Center(T(Data.ItemName(done), 16, c, true, 7)), Center(T($"{Data.Rarities[done.Rarity]} · Stufe {done.Level}", 12, Dim)), Center(T($"{Data.Classes[h.Cls].Name} wird {Pct(g)} {(g < 0 ? "schwächer" : "stärker")}".Replace("+", "").Replace("−", ""), 15, g > 0 ? Good : Bad, true, 6)), T("Links angelegt, rechts das neue Teil", 12, Dim, false, 8), Table(h.Gear[(int)done.Slot], done), done.Power >= 0 ? T($"{Data.Powers[done.Power].Name}: {Data.Powers[done.Power].Desc}", 12, Shine, false, 8) : new Border(), ok, again);
    }
}
