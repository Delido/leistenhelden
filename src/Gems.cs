using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Wo ein Stein steckt, entscheidet, was er tut</summary>
enum Nook { Hero, Weapon, Guard, Jewel }
/// <summary>Was ein Stein kann: erst die normalen Werte in der Reihenfolge von Stat, dann fünf eigene Wirkungen</summary>
enum Charm { Atk, Hp, Def, Crit, CritDmg, Speed, Leech, Dodge, Cdr, Gold, Magic, Xp, Boss, Ember, Reaper, Stand, Barrier, Thorns }
/// <summary>Eine Fassung: Gear = -1 ist eine des Helden, sonst der Platz der Ausrüstung</summary>
readonly record struct Seat(int Cls, int Gear, int At);

/// <summary>Edelsteine. Ein Stein ist eine Zahl: Schliff * 10000 + Art * 100 + Stufe. Arten ab 6 sind die sieben Steine der Weltbosse.</summary>
static class Jewel
{
    public const int Kinds = 6, CutFrom = 5;
    public static int Kind(int k) => k % 10000 / 100; public static int Level(int k) => k % 100; public static int Cut(int k) => k / 10000; public static bool Boss(int k) => Kind(k) >= Kinds; public static int Plain(int k) => k % 10000;
    static readonly (string Name, Charm A, Charm B)[] Giants = [("Sonnenauge", Charm.Atk, Charm.CritDmg), ("Weckerstein", Charm.Speed, Charm.Boss), ("Tiefenperle", Charm.Hp, Charm.Leech), ("Glutherz", Charm.Def, Charm.Stand), ("Donnerkeil", Charm.Crit, Charm.Cdr), ("Seelenlicht", Charm.Atk, Charm.Ember), ("Samtauge", Charm.Dodge, Charm.Magic)];
    public static string Name(int kind) => kind < Kinds ? Data.Gems[kind].Name : Giants[kind - Kinds].Name; public static uint Color(int kind) => kind < Kinds ? Data.Gems[kind].Color : Titans.All[kind - Kinds].Color;
    /// <summary>Je Art: Wirkung in Waffe, Schutz und Schmuck</summary>
    static readonly Charm[][] In = [[Charm.Ember, Charm.Stand, Charm.Atk], [Charm.Leech, Charm.Hp, Charm.Barrier], [Charm.Crit, Charm.Dodge, Charm.Magic], [Charm.CritDmg, Charm.Thorns, Charm.Boss], [Charm.Speed, Charm.Def, Charm.Cdr], [Charm.Reaper, Charm.Xp, Charm.Gold]];
    public static readonly (string Name, Charm What)[][] Cuts =
    [
        [("Jägerschliff", Charm.Boss), ("Adlerschliff", Charm.Crit)], [("Turmschliff", Charm.Def), ("Quellschliff", Charm.Leech)], [("Klingenschliff", Charm.Atk), ("Windschliff", Charm.Speed)],
        [("Sturmschliff", Charm.Speed), ("Richterschliff", Charm.Boss)], [("Blitzschliff", Charm.Atk), ("Wallschliff", Charm.Hp)], [("Weisheitsschliff", Charm.Xp), ("Glücksschliff", Charm.Magic)],
    ];
    /// <summary>Wert auf Stufe 1 in einer Heldenfassung</summary>
    static readonly double[] Base = [6, 8, 8, 1.35, 8, 2.4, .3, .8, 2, 8, 5, 4, 7, 6, 7, 2, 1.5, 20];
    static readonly string[] Names = ["Angriff", "Leben", "Rüstung", "Krit-Chance", "Krit-Schaden", "Angriffstempo", "Lebensraub", "Ausweichen", "Fähigkeitstempo", "Goldfund", "Beuteglück", "Erfahrung", "Bossschaden", "Brandschaden", "Schaden gegen Angeschlagene", "Schutz bei wenig Leben", "Schild zu Kampfbeginn", "Dornen"];
    public static readonly string[] Help = ["", "", "", "", "", "", "", "", "", "", "", "", "", "Treffer setzen Gegner in Brand. Der Wert ist der Anteil an deinem normalen Schaden.", "Gegner unter 40 % Leben bekommen mehr Schaden.", "Unter 50 % Leben steckt der Held weniger ein, höchstens 50 %.", "Der Held beginnt jeden Kampf mit einem Schild in Höhe dieses Anteils seines Lebens.", "So viel vom erlittenen Schaden trifft den Angreifer."];
    public static Nook PlaceOf(Slot s) => s switch { Slot.Waffe => Nook.Weapon, Slot.Ring or Slot.Amulett => Nook.Jewel, _ => Nook.Guard };
    public static double Grow(int level) => level * (1 + .06 * level);
    /// <summary>Was dieser Stein an diesem Platz bringt. In Ausrüstung halbe Kraft, ein Schliff bringt noch einmal halb so viel dazu.</summary>
    public static IEnumerable<(Charm What, double V)> Gives(int k, Nook p)
    {
        int t = Kind(k); double g = Grow(Level(k)) * Tune.Gem * (p == Nook.Hero ? 1 : .5); double V(Charm f) => Base[(int)f] * g;
        if (Boss(k)) { var b = Giants[t - Kinds]; yield return (b.A, V(b.A)); yield return (b.B, V(b.B)); yield break; }
        var w = p == Nook.Hero ? (Charm)(int)Data.Gems[t].Stat : In[t][(int)p - 1]; yield return (w, V(w)); if (Cut(k) is int c and > 0) { var q = Cuts[t][c - 1].What; yield return (q, V(q) * .5); }
    }
    public static void Apply(int k, Nook p, double[] add, double[] own) { foreach (var (f, v) in Gives(k, p)) if (f < Charm.Ember) add[(int)f] += v; else own[f - Charm.Ember] += v; }
    public static string Tell(Charm f, double v) => $"+{v.ToString(v < 10 ? "0.#" : "0", Fmt.De)} % {Names[(int)f]}";
    public static string Tell(int k, Nook p) => string.Join(", ", Gives(k, p).Select(x => Tell(x.What, x.V)));
    public static string Title(int k) => $"{Name(Kind(k))} {Level(k)}" + (Cut(k) > 0 ? $" ({Cuts[Kind(k)][Cut(k) - 1].Name})" : ""); public static string What(Charm f) => Names[(int)f];
    public static (double Dust, int Hearts) Price(int k) => (150.0 * Level(k) * Level(k), 1 + Level(k) / 5);
}

sealed partial class Game
{
    public int GemNeed => S.Has("fuse") ? 2 : 3; public const int TradeNeed = 3;
    void AddGem(int k, int n = 1) { S.Gems[k] = S.Gems.GetValueOrDefault(k) + n; S.BestGem = Math.Max(S.BestGem, Jewel.Level(k)); }
    void TakeGem(int k, int n = 1) { int c = S.Gems.GetValueOrDefault(k) - n; if (c <= 0) S.Gems.Remove(k); else S.Gems[k] = c; }
    /// <summary>Neuer Stein. Im Wunschfall (Kristallhöhle) ist es jedes zweite Mal die gewählte Art.</summary>
    public void GainGem(int level, bool wish = false) { int t = wish && S.GemWish is >= 0 and < Jewel.Kinds && R.NextDouble() < .5 ? S.GemWish : R.Next(Jewel.Kinds); AddGem(t * 100 + Math.Clamp(level, 1, Data.MaxGem)); if (S.Set.AutoGem) AutoGems(); Rev++; }

    // ---------- Fassungen ----------
    public IEnumerable<Seat> Seats(int cls) { var h = S.Heroes[cls]; for (int i = 0; i < h.GemSlots; i++) yield return new(cls, -1, i); for (int g = 0; g < 7; g++) if (h.Gear[g] is { } it) for (int i = 0; i < Data.Sockets(it.Rarity); i++) yield return new(cls, g, i); }
    public int GemAt(Seat q) { var h = S.Heroes[q.Cls]; return q.Gear < 0 ? q.At < 4 ? h.Gems[q.At] : 0 : h.Gear[q.Gear] is { } it && q.At < it.Gems.Count ? it.Gems[q.At] : 0; }
    static Nook PlaceOf(Seat q) => q.Gear < 0 ? Nook.Hero : Jewel.PlaceOf((Slot)q.Gear);
    /// <summary>Jede Art einmal je Held und einmal je Teil, Steine der Weltbosse nur beim Helden und nur einer</summary>
    public static bool Clash(IEnumerable<int> others, int k) => others.Any(o => o > 0 && (Jewel.Kind(o) == Jewel.Kind(k) || Jewel.Boss(o) && Jewel.Boss(k)));
    public bool Allowed(Seat q, int k) { var h = S.Heroes[q.Cls]; if (q.Gear < 0) return q.At < h.GemSlots && !Clash(h.Gems.Where((_, i) => i != q.At), k); return h.Gear[q.Gear] is { } it && q.At < Data.Sockets(it.Rarity) && !Jewel.Boss(k) && !Clash(it.Gems.Where((_, i) => i != q.At), k); }
    public bool PutGem(Seat q, int k) { if (S.Gems.GetValueOrDefault(k) == 0 || !Allowed(q, k)) return false; var h = S.Heroes[q.Cls]; if (q.Gear >= 0) return Inlay(h.Gear[q.Gear]!, q.At, k); SetGem(h, q.At, k); return h.Gems[q.At] == k; }
    public void PullGem(Seat q) { if (GemAt(q) == 0) return; if (q.Gear < 0) SetGem(S.Heroes[q.Cls], q.At, 0); else Unlay(S.Heroes[q.Cls].Gear[q.Gear]!, q.At); }
    void Swap(Seat q, int k) { var h = S.Heroes[q.Cls]; if (q.Gear < 0) h.Gems[q.At] = k; else h.Gear[q.Gear]!.Gems[q.At] = k; S.BestGem = Math.Max(S.BestGem, Jewel.Level(k)); }
    public void SetGem(HeroSave h, int slot, int k) { if (slot < 0 || slot >= 4 || k > 0 && (slot >= h.GemSlots || S.Gems.GetValueOrDefault(k) == 0 || Clash(h.Gems.Where((_, i) => i != slot), k))) return; if (h.Gems[slot] > 0) AddGem(h.Gems[slot]); if (k > 0) TakeGem(k); h.Gems[slot] = k; Changed(); }
    /// <summary>Alle Edelsteine aus einem Teil zurück in den Vorrat</summary>
    void TakeOut(Item i) { foreach (int k in i.Gems) AddGem(k); i.Gems.Clear(); }
    /// <summary>Edelstein in ein Teil setzen; at = belegte Fassung zum Tauschen, sonst die nächste freie. Jede Art nur einmal je Teil.</summary>
    public bool Inlay(Item i, int at, int k)
    {
        if (S.Gems.GetValueOrDefault(k) == 0 || at < 0 || at >= Data.Sockets(i.Rarity) || Jewel.Boss(k) || Clash(i.Gems.Where((_, n) => n != at), k)) return false;
        TakeGem(k); if (at < i.Gems.Count) { int old = i.Gems[at]; i.Gems[at] = k; AddGem(old); } else i.Gems.Add(k); Changed(); return true;
    }
    public void Unlay(Item i, int at) { if (at < 0 || at >= i.Gems.Count) return; int k = i.Gems[at]; i.Gems.RemoveAt(at); AddGem(k); Changed(); }

    // ---------- Verschmelzen, tauschen, schleifen ----------
    /// <summary>Aus drei gleichen wird einer der nächsten Stufe. Eingesetzte und geschliffene Steine wachsen zuerst, sie behalten Platz und Schliff.</summary>
    public int MergeGems()
    {
        int n = 0, need = GemNeed; var seats = Enumerable.Range(0, 9).SelectMany(Seats).Where(q => GemAt(q) > 0 && !Jewel.Boss(GemAt(q))).ToList();
        for (int l = 1; l < Data.MaxGem; l++) for (int t = 0; t < Jewel.Kinds; t++)
        {
            int k = t * 100 + l; int Have() => S.Gems.GetValueOrDefault(k); if (Have() < need - 1) continue;
            foreach (var q in seats.Where(q => Jewel.Plain(GemAt(q)) == k).OrderByDescending(q => S.Party.Contains(q.Cls)).ToList()) { if (Have() < need - 1) break; TakeGem(k, need - 1); Swap(q, GemAt(q) + 1); n++; }
            foreach (int c in new[] { 1, 2 }) while (S.Gems.GetValueOrDefault(c * 10000 + k) > 0 && Have() >= need - 1) { TakeGem(k, need - 1); TakeGem(c * 10000 + k); AddGem(c * 10000 + k + 1); n++; }
            while (Have() >= need) { TakeGem(k, need); AddGem(k + 1); n++; }
        }
        if (n > 0) Changed(); return n;
    }
    /// <summary>Drei gleiche gegen einen derselben Stufe in einer anderen Art</summary>
    public bool TradeGem(int k, int kind) { if (Jewel.Boss(k) || Jewel.Cut(k) > 0 || kind < 0 || kind >= Jewel.Kinds || kind == Jewel.Kind(k) || S.Gems.GetValueOrDefault(k) < TradeNeed) return false; TakeGem(k, TradeNeed); AddGem(kind * 100 + Jewel.Level(k)); Changed(); return true; }
    public bool CanCut(int k, int cut) { var (d, h) = Jewel.Price(k); return k > 0 && !Jewel.Boss(k) && cut is 1 or 2 && Jewel.Cut(k) != cut && Jewel.Level(k) >= Jewel.CutFrom && S.Dust >= d && S.Mats[Smithy.Heart] >= h; }
    /// <summary>Einen Stein schleifen, im Vorrat oder gleich dort, wo er steckt. Gibt den neuen Stein zurück, 0 = ging nicht.</summary>
    public int CutGem(int k, int cut, Seat? at = null)
    {
        if (Jewel.Boss(k) || !CanCut(k, cut) || (at is { } q ? GemAt(q) != k : S.Gems.GetValueOrDefault(k) == 0)) return 0; var (d, h) = Jewel.Price(k); S.Dust -= d; S.Mats[Smithy.Heart] -= h; int neu = cut * 10000 + Jewel.Plain(k);
        if (at is { } s) Swap(s, neu); else { TakeGem(k); AddGem(neu); } Changed(); return neu;
    }
    /// <summary>Der Stein eines Weltbosses. Jeden gibt es nur einmal, ein weiterer Fund macht ihn eine Stufe stärker.</summary>
    public int GiantGem(int kind, int lvl)
    {
        int t = Jewel.Kinds + kind; foreach (int c in Enumerable.Range(0, 9)) for (int i = 0; i < 4; i++) if (S.Heroes[c].Gems[i] is int w and > 0 && Jewel.Kind(w) == t) { if (Jewel.Level(w) < Data.MaxGem) S.Heroes[c].Gems[i] = ++w; S.BestGem = Math.Max(S.BestGem, Jewel.Level(w)); Changed(); return w; }
        int old = S.Gems.Keys.FirstOrDefault(k => Jewel.Kind(k) == t); int neu = old > 0 ? Math.Min(old + 1, t * 100 + Data.MaxGem) : t * 100 + Math.Clamp(1 + lvl / 25, 1, Data.MaxGem); if (old > 0) TakeGem(old); AddGem(neu); Changed(); return neu;
    }

    // ---------- Beste einsetzen ----------
    /// <summary>Was ein Stein einem Helden wirklich bringt. Beim Ritter zählt Zähigkeit so viel wie Schaden.</summary>
    double Merit(HeroSave h) { var r = HeroStats.Of(S, h); return h.Cls == 0 ? r.Score * Math.Sqrt(r.Hp * (1 + r.Def / 30 / Math.Max(1, r.Hp / 150)) * r.HoldX) : r.Score; }
    /// <summary>Für eine Fassung den Stein aus dem Vorrat suchen, der die meiste Kampfkraft bringt</summary>
    bool Better(Seat q)
    {
        var h = S.Heroes[q.Cls]; int was = GemAt(q); double base_ = Merit(h), top = base_ * 1.002; int pick = 0; var gear = q.Gear >= 0 ? h.Gear[q.Gear]! : null;
        foreach (var k in S.Gems.Keys.GroupBy(k => k / 100).Select(g => g.Max()).ToList()) { if (!Allowed(q, k)) continue; if (gear == null) h.Gems[q.At] = k; else if (was > 0) gear.Gems[q.At] = k; else gear.Gems.Add(k); double m = Merit(h); if (gear == null) h.Gems[q.At] = was; else if (was > 0) gear.Gems[q.At] = was; else gear.Gems.RemoveAt(gear.Gems.Count - 1); if (m > top || was == 0 && pick == 0 && m >= base_) { top = Math.Max(m, top); pick = k; } }
        return pick > 0 && PutGem(was == 0 && gear != null ? q with { At = gear.Gems.Count } : q, pick);
    }
    public int AutoGems()
    {
        int n = MergeGems(); if (S.Gems.Count > 0) for (int pass = 0; pass < 2; pass++) { int m = 0; foreach (bool hero in new[] { true, false }) foreach (int c in S.Party) foreach (var q in Seats(c).Where(q => q.Gear < 0 == hero).ToList()) if (Better(q)) m++; n += m; if (m == 0) break; }
        return n + MergeGems();
    }
    /// <summary>Freie Fassungen füllen und schwächere Steine gegen bessere tauschen</summary>
    public int InlayBest(Item i)
    {
        int n = 0; for (int c = 0; c < 9; c++) for (int g = 0; g < 7; g++) if (S.Heroes[c].Gear[g] == i) { foreach (var q in Seats(c).Where(q => q.Gear == g).ToList()) if (Better(q)) n++; return n; }
        for (int at = 0; at < Data.Sockets(i.Rarity); at++) { int cur = at < i.Gems.Count ? Jewel.Level(i.Gems[at]) : 0; int best = S.Gems.Keys.Where(k => Jewel.Level(k) > cur && !Jewel.Boss(k) && !Clash(i.Gems.Where((_, q) => q != at), k)).OrderByDescending(k => Jewel.Level(k) * 100 - Jewel.Kind(k)).FirstOrDefault(); if (best > 0 && Inlay(i, at, best)) n++; }
        return n;
    }
    /// <summary>Kampfbeginn: Schilde aus Diamanten im Schmuck</summary>
    void GemStart() { foreach (var h in Heroes) if (h.Alive && h.St.Own[Charm.Barrier - Charm.Ember] is > 0 and var b) Protect(h, Math.Min(.6, b / 100), 0xFFE8F4FF); }
    void Kindle(Unit h, Unit t) { double e = h.St.Own[0]; if (e > 0 && t.Alive) t.Kindle(h, h.Atk * h.St.Speed * (1 + Math.Min(h.St.Crit, 100) / 100 * h.St.CritDmg / 100) * e / 100, 3, 0xFFFF7A3C); }
}

sealed partial class Panel
{
    int _gem, _gemHero = -1; Seat? _gemAt;
    static FrameworkElement GemFace(int k, double size, int n = 0) { var t = T($"{Jewel.Level(k)}" + (n > 1 ? $"  ×{n}" : ""), 12, Txt, true); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(6, 0, 0, 0); return H(Pic(Sprites.GemIcon(Jewel.Kind(k)), size), t); }
    /// <summary>Ein Stein als Knopf. Geschliffene haben einen goldenen Rand.</summary>
    Button GemBtn(int k, int n, bool on, Action a) { var b = Btn(GemFace(k, 2, n), a, on); b.Padding = new Thickness(6, 3, 8, 4); b.Margin = new Thickness(0, 0, 5, 5); if (Jewel.Cut(k) > 0 && !on) { b.BorderBrush = B(0xFFFFD75E); b.BorderThickness = new Thickness(2); } AutomationProperties.SetName(b, "Stein: " + Jewel.Title(k)); b.ToolTip = GemTip(k); return b; }
    static readonly (Nook P, string Name)[] Spots = [(Nook.Hero, "Beim Helden"), (Nook.Weapon, "In der Waffe"), (Nook.Guard, "In Helm, Rüstung, Handschuhen, Stiefeln"), (Nook.Jewel, "In Ring und Amulett")];
    static string GemTip(int k) => Jewel.Title(k) + "\n" + string.Join("\n", Spots.Take(Jewel.Boss(k) ? 1 : 4).Select(s => $"{s.Name}: {Jewel.Tell(k, s.P)}"));
    FrameworkElement GemPage()
    {
        if (_gemHero < 0 || Data.Classes[_gemHero].UnlockStage > S.BestStage) _gemHero = S.Party[0]; if (_gemAt is { } sq) { _gem = G.GemAt(sq); if (_gem == 0) _gemAt = null; } else if (S.Gems.GetValueOrDefault(_gem) == 0) _gem = 0;
        // Links: die Tasche
        var bag = new StackPanel(); int loose = S.Gems.Values.Sum(); var best = Look(Btn("Beste einsetzen", () => Do(() => { _gem = 0; _gemAt = null; G.AutoGems(); })), Violet, IcGem); var fuse = Look(Btn($"Je {G.GemNeed} verschmelzen", () => Do(() => { _gem = 0; _gemAt = null; G.MergeGems(); })), Violet, IcFuse); fuse.Margin = new Thickness(6, 0, 0, 0);
        best.ToolTip = "Sucht für jeden Helden der Gruppe die Steine, die am meisten Kampfkraft bringen. Helden und Ausrüstung."; fuse.ToolTip = "Eingesetzte Steine wachsen dabei zuerst. Sie bleiben, wo sie sind, und behalten ihren Schliff."; var btns = H(best, fuse); DockPanel.SetDock(btns, Dock.Right); var top = new DockPanel(); top.Children.Add(btns); top.Children.Add(V(T("Edelsteintasche", 20, null, true), T(loose == 0 ? "Im Moment ist sie leer" : Count(loose, "Stein", "Steine") + " im Vorrat", 13, Dim))); bag.Children.Add(top);
        for (int t = 0; t < Jewel.Kinds; t++)
        {
            int k0 = t; var w = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 5, 0, 0) }; foreach (var (k, n) in S.Gems.Where(x => Jewel.Kind(x.Key) == k0).OrderByDescending(x => Jewel.Level(x.Key)).ThenByDescending(x => x.Key)) { int key = k; w.Children.Add(GemBtn(k, n, _gemAt == null && _gem == k, () => Do(() => { bool off = _gemAt == null && _gem == key; _gem = off ? 0 : key; _gemAt = null; }))); }
            if (w.Children.Count == 0) { var none = T("keiner im Vorrat", 12, Dim); none.Margin = new Thickness(0, 2, 0, 6); w.Children.Add(none); } var nm = T(Jewel.Name(t), 15, B(Ui.Lit(Jewel.Color(t))), true); nm.VerticalAlignment = VerticalAlignment.Center; var pic = Pic(Sprites.GemIcon(t), 2); pic.VerticalAlignment = VerticalAlignment.Center;
            bag.Children.Add(new Border { Background = B(Ui.Row), Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(9, 3, 6, 2), MinHeight = 50, Child = Cols(9, (Px(30), pic), (Px(86), nm), (Star(), w)) });
        }
        bag.Children.Add(T("Steine der Weltbosse", 16, null, true, 11)); bag.Children.Add(T("Jeden gibt es einmal. Ein weiterer Fund macht ihn stärker. Ein Held kann nur einen davon tragen.", 12, Dim)); var giants = new UniformGrid { Rows = 1, Margin = new Thickness(0, 6, 0, 0) };
        for (int i = 0; i < 7; i++)
        {
            int kind = Jewel.Kinds + i, stock = S.Gems.Keys.FirstOrDefault(k => Jewel.Kind(k) == kind); Seat? worn = null; foreach (var h in S.Heroes) for (int a = 0; a < 4; a++) if (h.Gems[a] > 0 && Jewel.Kind(h.Gems[a]) == kind) worn = new(h.Cls, -1, a); int key = worn is { } wq ? G.GemAt(wq) : stock; var lab = T(key > 0 ? Jewel.Level(key).ToString() : "?", 13, key > 0 ? Txt : Dim, true); lab.HorizontalAlignment = HorizontalAlignment.Center;
            var b = Btn(V(Pic(Sprites.GemIcon(kind), 3, key > 0 ? 1 : .16), lab), () => Do(() => { _gem = key; _gemAt = worn; if (worn is { } z) _gemHero = z.Cls; }), key > 0 && _gem == key, key > 0); b.Padding = new Thickness(2, 4, 2, 2); b.Margin = new Thickness(0, 0, 5, 0); AutomationProperties.SetName(b, "Bossstein: " + Jewel.Name(kind)); b.ToolTip = key > 0 ? GemTip(key) + (worn is { } wv ? $"\nTrägt gerade: {Data.Classes[wv.Cls].Name}" : "") : $"{Jewel.Name(kind)}\n{Titans.All[i].Place.Name} trägt ihn bei sich."; ToolTipService.SetShowOnDisabled(b, true); giants.Children.Add(b);
        }
        bag.Children.Add(giants);
        // Wunschart für die Kristallhöhle
        var wish = H(); foreach (int t in Enumerable.Range(-1, Jewel.Kinds + 1)) { int k = t; var b = Btn(t < 0 ? "Egal" : Pic(Sprites.GemIcon(t), 2), () => Do(() => S.GemWish = k), S.GemWish == t); b.Height = 38; b.Padding = new Thickness(t < 0 ? 9 : 6, 0, t < 0 ? 9 : 6, 1); b.Margin = new Thickness(0, 0, 5, 0); AutomationProperties.SetName(b, "Wunschart: " + (t < 0 ? "Egal" : Jewel.Name(t))); if (t >= 0) b.ToolTip = Jewel.Name(t); wish.Children.Add(b); }
        var wt = V(T("Wunschart in der Kristallhöhle", 15, null, true), T("Jeder zweite Stein dort ist von dieser Art.", 12, Dim)); wt.VerticalAlignment = VerticalAlignment.Center; var wr = new DockPanel { Margin = new Thickness(0, 11, 0, 0) }; DockPanel.SetDock(wish, Dock.Right); wr.Children.Add(wish); wr.Children.Add(wt); bag.Children.Add(wr);
        return Cols(10, (Px(690), Box(new ScrollViewer { Content = bag, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, 11)), (Star(), Scroll(V(Box(GemDetail(), 11), Pad(Box(GemSeats(), 11), 0, 0, 10)))));
    }
    /// <summary>Der gewählte Stein: was er wo bringt, schleifen, tauschen</summary>
    FrameworkElement GemDetail()
    {
        if (_gem == 0) return V(T("Wähle einen Stein", 20, null, true), T("Klick links auf einen Stein und dann unten auf eine Fassung. Oder klick unten auf einen eingesetzten Stein, um ihn zu schleifen oder herauszunehmen.", 13, Txt), T("Derselbe Stein wirkt je nach Platz anders: Ein Rubin gibt dem Helden Angriff, entzündet in der Waffe die Gegner und schützt in der Rüstung bei wenig Leben.", 13, Dim, false, 6));
        int k = _gem, kind = Jewel.Kind(k), lv = Jewel.Level(k); var seat = _gemAt; var p = new StackPanel(); var head = H(Pic(Sprites.GemIcon(kind), 4), Pad(V(T($"{Jewel.Name(kind)}, Stufe {lv}", 20, B(Ui.Lit(Jewel.Color(kind))), true), T(seat is { } s ? $"Steckt bei {Data.Classes[s.Cls].Name}, {(s.Gear < 0 ? "Heldenfassung" : ((Slot)s.Gear).ToString())}" : Jewel.Boss(k) ? "Im Vorrat" : $"{S.Gems.GetValueOrDefault(k)} im Vorrat", 13, Dim)), 12)); var row = new DockPanel(); if (seat is { } q0) { var o = Look(Btn("Herausnehmen", () => Do(() => { G.PullGem(q0); _gemAt = null; _gem = k; })), Blue, IcDown); o.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(o, Dock.Right); row.Children.Add(o); } row.Children.Add(head); p.Children.Add(row);
        var spots = new StackPanel { Margin = new Thickness(0, 7, 0, 0) }; foreach (var (pl, n) in Spots.Take(Jewel.Boss(k) ? 1 : 4)) { bool here = seat is { } z && pl == (z.Gear < 0 ? Nook.Hero : Jewel.PlaceOf((Slot)z.Gear)); var v = T(Jewel.Tell(k, pl), 13, here ? Good : Txt, true); var help = string.Join("\n", Jewel.Gives(k, pl).Select(x => Jewel.Help[(int)x.What]).Where(x => x != "")); var r = Cols(8, (Px(252), T(n, 13, here ? Good : Dim)), (Star(), v)); r.Background = Brushes.Transparent; if (help != "") r.ToolTip = help; r.Margin = new Thickness(0, 2, 0, 0); spots.Children.Add(r); } p.Children.Add(spots);
        if (Jewel.Boss(k)) return p;
        // Schleifen
        var (dust, hearts) = Jewel.Price(k); p.Children.Add(T("Schleifen", 15, null, true, 8)); if (lv < Jewel.CutFrom) p.Children.Add(T($"Ab Stufe {Jewel.CutFrom} bekommt ein Stein auf Wunsch eine zweite Wirkung.", 12, Dim));
        else
        {
            p.Children.Add(T($"Gibt eine zweite Wirkung, wähle eine von beiden. Kostet {Fmt.N(dust)} Staub und {Count(hearts, "Bossherz", "Bossherzen")} (du hast {Fmt.N(S.Dust)} und {S.Mats[Smithy.Heart]}).", 12, Dim)); var g = new UniformGrid { Rows = 1, Margin = new Thickness(0, 5, 0, 0) };
            for (int c = 1; c <= 2; c++) { int cut = c; bool has = Jewel.Cut(k) == c; var cd = Jewel.Cuts[kind][c - 1]; var pl = seat is { } z ? z.Gear < 0 ? Nook.Hero : Jewel.PlaceOf((Slot)z.Gear) : Nook.Hero; var eff = Jewel.Gives(c * 10000 + Jewel.Plain(k), pl).Last(); var b = Btn(V(T(cd.Name + (has ? " ✓" : ""), 14, Txt, true), T(Jewel.Tell(eff.What, eff.V), 12, has ? Good : Txt)), () => Do(() => { int neu = G.CutGem(k, cut, seat); if (neu > 0) _gem = neu; }), has, has || G.CanCut(k, c)); b.Margin = new Thickness(0, 0, 6, 0); b.Padding = new Thickness(10, 3, 10, 5); AutomationProperties.SetName(b, "Schliff: " + cd.Name); g.Children.Add(b); } p.Children.Add(g);
        }
        if (seat == null && Jewel.Cut(k) == 0)
        {
            bool ok = S.Gems.GetValueOrDefault(k) >= Game.TradeNeed; var tr = H(); var tt = T($"{Game.TradeNeed} davon tauschen gegen", 13, ok ? Txt : Dim, true); tt.VerticalAlignment = VerticalAlignment.Center; tt.Margin = new Thickness(0, 0, 9, 0); tr.Children.Add(tt); for (int t = 0; t < Jewel.Kinds; t++) if (t != kind) { int to = t; var b = Btn(Pic(Sprites.GemIcon(t), 2), () => Do(() => G.TradeGem(k, to)), false, ok); b.Padding = new Thickness(6, 2, 6, 3); b.Margin = new Thickness(0, 0, 5, 0); b.ToolTip = ok ? $"1 {Jewel.Name(t)} der Stufe {lv}" : $"Dafür brauchst du {Game.TradeNeed} gleiche"; ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Tauschen in " + Jewel.Name(t)); tr.Children.Add(b); } tr.Margin = new Thickness(0, 9, 0, 0); p.Children.Add(tr);
        }
        return p;
    }
    /// <summary>Alle Fassungen eines Helden: seine eigenen und die in seiner Ausrüstung</summary>
    FrameworkElement GemSeats()
    {
        int cls = _gemHero; var h = S.Heroes[cls]; var who = new UniformGrid { Rows = 1 }; foreach (int c in S.Party.Concat(Enumerable.Range(0, 9).Where(c => !S.Party.Contains(c) && Data.Classes[c].UnlockStage <= S.BestStage))) { int k = c; var b = Btn(Bust(c, S.Heroes[c].Look, 2, S.Party.Contains(c) ? 1 : .6), () => Do(() => { _gemHero = k; if (_gemAt != null) { _gemAt = null; _gem = 0; } }), c == cls); b.Padding = new Thickness(2, 3, 2, 2); b.Margin = new Thickness(0, 0, 4, 0); b.ToolTip = Data.Classes[c].Name; AutomationProperties.SetName(b, "Steine von " + Data.Classes[c].Name); who.Children.Add(b); }
        var p = V(who, T($"Fassungen von {Data.Classes[cls].Name}", 17, null, true, 8));
        Button One(Seat q, double w)
        {
            int k = G.GemAt(q); bool on = _gemAt == q, pick = _gem > 0 && _gemAt == null, fits = pick && G.Allowed(q, _gem); var e = T("leer", 12, Dim); e.HorizontalAlignment = HorizontalAlignment.Center; var b = Btn(k > 0 ? GemFace(k, 2) : e, () => Do(() => { if (fits) { G.PutGem(q, _gem); _gem = 0; } else if (k > 0) { _gemAt = on ? null : q; _gem = on ? 0 : k; } }), on, k > 0 || fits); b.Width = w; b.Height = 38; b.Padding = new Thickness(5, 0, 5, 1); b.Margin = new Thickness(0, 0, 5, 0); if (fits) { b.BorderBrush = B(0xFF8CE868); b.BorderThickness = new Thickness(2); } else if (k > 0 && Jewel.Cut(k) > 0 && !on) { b.BorderBrush = B(0xFFFFD75E); b.BorderThickness = new Thickness(2); }
            AutomationProperties.SetName(b, $"Fassung {(q.Gear < 0 ? "Held" : ((Slot)q.Gear).ToString())} {q.At + 1}"); b.ToolTip = k > 0 ? $"{Jewel.Title(k)}: {Jewel.Tell(k, q.Gear < 0 ? Nook.Hero : Jewel.PlaceOf((Slot)q.Gear))}" : pick ? fits ? "Hier einsetzen" : Jewel.Boss(_gem) ? "Steine der Weltbosse passen nur zum Helden" : "Diese Art steckt hier schon" : "Wähle erst links einen Stein"; ToolTipService.SetShowOnDisabled(b, true); return b;
        }
        FrameworkElement Line(string name, UIElement seats, string gives) { var n = T(name, 14, Txt, true); n.VerticalAlignment = VerticalAlignment.Center; var g = T(gives, 12, Dim); g.VerticalAlignment = VerticalAlignment.Center; return new Border { Background = B(Ui.Row), Padding = new Thickness(9, 4, 6, 4), Margin = new Thickness(0, 4, 0, 0), Child = Cols(8, (Px(92), n), (GridLength.Auto, seats), (Star(), g)) }; }
        var own = H(); for (int i = 0; i < 4; i++) { if (i < h.GemSlots) own.Children.Add(One(new(cls, -1, i), 70)); else { var l = T($"Level {Data.GemSlots[i]}", 12, Dim); l.VerticalAlignment = VerticalAlignment.Center; l.Margin = new Thickness(6, 0, 8, 0); own.Children.Add(l); } } p.Children.Add(Line("Held", own, ""));
        for (int g = 0; g < 7; g++) { var it = h.Gear[g]; int n = it == null ? 0 : Data.Sockets(it.Rarity); if (n == 0) continue; var s = H(); for (int i = 0; i < n; i++) s.Children.Add(One(new(cls, g, i), 70)); p.Children.Add(Line(((Slot)g).ToString(), s, it!.Gems.Count == 0 ? "" : string.Join(", ", it.Gems.Select(k => Jewel.Tell(k, Jewel.PlaceOf((Slot)g)))))); }
        if (Enumerable.Range(0, 7).All(g => h.Gear[g] == null || Data.Sockets(h.Gear[g]!.Rarity) == 0)) p.Children.Add(T($"Ausrüstung bekommt Fassungen ab der Seltenheit {Data.Rarities[2]}.", 12, Dim, false, 5)); return p;
    }
}
