using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Was „Gruppe ausrüsten“ tun würde: erst Teile aus dem Beutel, dann Auffrischen. Gain = um so viel wird die Gruppe im Schnitt stärker</summary>
sealed record Plan(List<(int Cls, Item It, bool New)> Steps, int[] Mats, double Gold, double Gain, int Left) { public List<(int Cls, Item It)> Wear => Steps.Where(x => !x.New).GroupBy(x => (x.Cls, x.It.Slot)).Select(g => (g.Key.Cls, g.Last().It)).ToList(); public List<(int Cls, Item It)> Renew => Steps.Where(x => x.New).Select(x => (x.Cls, x.It)).ToList(); public bool Empty => Steps.Count == 0; }

sealed partial class Game
{
    /// <summary>Auffrischen lohnt sich erst ab so viel Zuwachs, sonst fressen Kleinigkeiten das Material</summary>
    public const double RenewWorth = .02;
    double Power(HeroSave h) => HeroStats.Of(S, h).Score;
    /// <summary>Rechnet alles durch und stellt danach jedes Teil wieder zurück</summary>
    public Plan Outfit(bool renew = true)
    {
        var team = S.Party.Select(c => S.Heroes[c]).ToList(); var gear = team.Select(h => (Item?[])h.Gear.Clone()).ToList(); var lv = new List<(Item I, int Level, int Up)>(); var steps = new List<(int, Item, bool)>(); var before = team.Select(Power).ToArray(); int left = 0, was; var pay = new int[9]; double gold = 0, gain = 0;
        try
        {
            // Beutel: immer das Teil zuerst, das am meisten bringt. Abgelegtes darf der Nächste nehmen.
            var pool = S.Bag.ToList(); var best = new (Item? It, double G)[team.Count];
            void Look(int k) { var h = team[k]; double cur = Power(h); best[k] = (null, 1 + Worth); foreach (var i in pool) if (Fits(h, i) && !(h.Gear[(int)i.Slot] is { } on && lv.Any(x => x.I == on)) && h.Gear[(int)i.Slot]?.Locked != true) { double g = HeroStats.Of(S, h, i).Score / cur; if (g > best[k].G) best[k] = (i, g); } }
            do
            {
            was = steps.Count; left = 0; for (int k = 0; k < team.Count; k++) Look(k);
            for (int n = 0; n < 60; n++)
            {
                int k = Enumerable.Range(0, team.Count).MaxBy(q => best[q].It == null ? 0 : best[q].G); if (best[k].It is not { } it) break;
                var old = team[k].Gear[(int)it.Slot]; team[k].Gear[(int)it.Slot] = it; pool.Remove(it); if (old != null) pool.Add(old); steps.Add((team[k].Cls, it, false)); for (int q = 0; q < team.Count; q++) if (q == k || best[q].It == it || old != null && Fits(team[q], old)) Look(q);
            }
            // Auffrischen: was am meisten bringt zuerst, solange Vorrat und Gold reichen
            var tired = new List<(HeroSave H, Item I, double G)>(); if (renew) foreach (var h in team) { double cur = Power(h); foreach (var i in h.Gear) if (i != null && FreshLevel(i) > i.Level) { double g = HeroStats.Of(S, h, Renewed(i)).Score / cur - 1; if (g > RenewWorth) tired.Add((h, i, g)); } }
            foreach (var (h, i, _) in tired.OrderByDescending(x => x.G))
            {
                int m = Smithy.RefreshStuff(i), n = Smithy.RefreshNeed(i), e = Smithy.RefreshHearts(i); double c = Smithy.Gold(S, i.Rarity) / 2; if (S.Mats[m] < pay[m] + n || S.Mats[Smithy.Heart] < pay[Smithy.Heart] + e || S.Gold < gold + c) { left++; continue; }
                pay[m] += n; pay[Smithy.Heart] += e; gold += c; lv.Add((i, i.Level, i.Up)); int to = FreshLevel(i); i.Up += to - i.Level; i.Level = to; steps.Add((h.Cls, i, true));
            }
            } while (steps.Count > was && steps.Count < 120);   // Aufgefrischtes verschiebt, was sonst noch passt: bis nichts mehr übrig ist
            for (int k = 0; k < team.Count; k++) gain += Power(team[k]) / before[k] - 1;
        }
        finally { lv.Reverse(); foreach (var (i, l, u) in lv) { i.Level = l; i.Up = u; } for (int k = 0; k < team.Count; k++) Array.Copy(gear[k], team[k].Gear, 7); }
        return new(steps, pay, gold, gain / team.Count, left);
    }
    /// <summary>Führt den Plan aus, frisch gerechnet, falls sich inzwischen etwas geändert hat</summary>
    public Plan OutfitNow(bool renew = true) { var p = Outfit(renew); foreach (var (c, i, fresh) in p.Steps) if (fresh) Refresh(i); else Equip(S.Heroes[c], i); return p; }

    // ---------- Material tauschen ----------
    public const int TradeRate = 5;
    /// <summary>Tauschen kann man alles, was man schon kennt. Bossherzen gibt es nur von Bossen.</summary>
    public bool Knows(int mat) => mat < Smithy.Heart && S.BestStage >= mat * 10;
    public int CanTrade(int from, int to) => from != to && Knows(from) && Knows(to) ? S.Mats[from] / TradeRate : 0;
    public bool Trade(int from, int to, int n) { if (n <= 0 || CanTrade(from, to) < n) return false; S.Mats[from] -= n * TradeRate; S.Mats[to] += n; if (Visual) Play(Sfx.Chest); Changed(); return true; }
    /// <summary>Wovon man am meisten übrig hat</summary>
    public int Spare(int to) => Enumerable.Range(0, 8).Where(m => m != to && Knows(m)).OrderByDescending(m => S.Mats[m]).DefaultIfEmpty(-1).First();

    // ---------- Festhängen ----------
    /// <summary>Merkt sich, wie oft die Gruppe an ihrer höchsten Stufe scheitert und woran</summary>
    void HitWall() { if (S.Stage > S.WallStage) { S.WallStage = S.Stage; S.WallFalls = S.WallSlow = 0; } if (S.Stage < S.WallStage) return; S.WallFalls++; if (TooSlow) S.WallSlow++; }
    void PassWall(int cleared) { if (cleared >= S.WallStage) { S.WallStage = -1; S.WallFalls = S.WallSlow = 0; } }
    public const int StuckAt = 3; public bool Stuck => S.WallFalls >= StuckAt && S.WallStage >= S.MaxStage - 1;
}

sealed partial class Panel
{
    int _swap = -1, _from = -1;   // Tauschen: was gesucht wird und was dafür weggeht, -1 heißt: am meisten vorhandenes
    /// <summary>Ein Klick für die ganze Gruppe, der Preis steht vorher da</summary>
    FrameworkElement OutfitBox(Plan p)
    {
        string what = string.Join(" und ", new[] { p.Wear.Count > 0 ? $"{p.Wear.Count} aus dem Beutel anlegen" : "", p.Renew.Count > 0 ? $"{p.Renew.Count} auffrischen" : "" }.Where(x => x != "")); var price = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        void L(Sprite s, double k, string n) { var t = T(n, 13, Txt, true); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(4, 0, 12, 0); price.Children.Add(H(Pic(s, k), t)); } for (int m = 0; m < 9; m++) if (p.Mats[m] > 0) L(Smithy.Pic(m), 2, Fmt.N(p.Mats[m])); if (p.Gold > 0) L(Sprites.Misc("coin"), 2, Fmt.N(p.Gold)); if (price.Children.Count == 0) price.Children.Add(T("Kostet nichts", 12, Dim));
        var tx = V(H(T(what, 14, Txt, true), Pad(T(Pct(p.Gain), 15, Good, true), 10)), price); tx.VerticalAlignment = VerticalAlignment.Center; var b = Btn("Alles auf einmal", () => Do(() => { var d = G.OutfitNow(); _made = null; if (d.Renew.Concat(d.Wear).Select(x => x.It).FirstOrDefault() is { } it) Strike(it, $"GRUPPE {Pct(d.Gain)} STÄRKER"); }), true); b.Height = 44; b.FontSize = Pt(16); b.Padding = new Thickness(18, 0, 18, 0); b.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(b, "Gruppe ausrüsten");
        b.ToolTip = string.Join("\n", p.Wear.GroupBy(x => x.Cls).Select(g => $"{Data.Classes[g.Key].Name} legt an: {string.Join(", ", g.Select(x => x.It.Slot))}").Concat(p.Renew.GroupBy(x => x.Cls).Select(g => $"{Data.Classes[g.Key].Name} auffrischen: {string.Join(", ", g.Select(x => x.It.Slot))}")).Append("Gesperrte Teile bleiben, wo sie sind.")); tx.ToolTip = "Um so viel wird die Gruppe im Schnitt stärker. Neu geschmiedet wird dabei nichts.";
        return new Border { Child = Cols(12, (Star(), tx), (GridLength.Auto, b)), Background = B(Sprites.Mix(Ui.Row, 0xFFFFC94A, .16)), Padding = new Thickness(12, 7, 10, 8), Margin = new Thickness(0, 9, 0, 0) };
    }
    /// <summary>Nichts mehr zu tun für die ganze Gruppe: Was fehlt am meisten, und wo gibt es das?</summary>
    FrameworkElement Lack()
    {
        var miss = new int[9]; int gold = 0, n = 0; foreach (int c in S.Party) foreach (var i in S.Heroes[c].Gear) if (i != null && i.Level < S.MaxStage && Gain(S.Heroes[c], G.Renewed(i)) > Game.RenewWorth && !G.CanRefresh(i)) { n++; int m = Smithy.RefreshStuff(i); if (S.Mats[Smithy.Heart] < Smithy.RefreshHearts(i)) miss[Smithy.Heart]++; if (S.Mats[m] < Smithy.RefreshNeed(i)) miss[m]++; if (S.Gold < Smithy.Gold(S, i.Rarity) / 2) gold++; }
        if (n == 0) return T("Deine Gruppe trägt schon das Beste, was da ist.", 13, Dim, false, 10); int top = Array.IndexOf(miss, miss.Max()); bool coin = gold > miss[top]; string what = coin ? "Gold" : top == Smithy.Heart ? "Bossherzen" : Smithy.All[top].Name, from = coin ? "" : top == Smithy.Heart ? " Jeder Boss lässt eins fallen, Weltbosse gleich mehrere." : $" Fällt auf den Stufen {top + 1}-1 bis {top + 1}-10, oder klick links darauf und tausche.";
        var t = V(T($"Für {(n == 1 ? "1 weiteres Teil" : $"{n} weitere Teile")} fehlt dir vor allem: {what}", 14, Txt, true), T(from.Trim(), 12, Dim)); t.VerticalAlignment = VerticalAlignment.Center; return new Border { Child = Cols(10, (Px(30), coin ? Pic(Sprites.Misc("coin"), 4) : Pic(Smithy.Pic(top), 3)), (Star(), t)), Background = B(Ui.Row), Padding = new Thickness(10, 4, 10, 6), Margin = new Thickness(0, 8, 0, 0) };
    }
    /// <summary>Beim Schmied tauschen: Übriges gegen das, was fehlt</summary>
    FrameworkElement TradeBox()
    {
        int to = _swap, from = _from >= 0 && _from != to && G.Knows(_from) ? _from : G.Spare(to); if (from < 0) return T("Zum Tauschen brauchst du mindestens zwei Materialien.", 12, Dim, false, 8); int max = G.CanTrade(from, to); var others = Enumerable.Range(0, 8).Where(m => m != to && G.Knows(m)).ToList();
        FrameworkElement Side(int m, int n) { var t = T($"{n} {Smithy.All[m].Name}", 13, Txt, true); t.VerticalAlignment = VerticalAlignment.Center; return H(Pic(Smithy.Pic(m), 2), Pad(t, 6)); }
        var next = Btn("Anderes", () => Do(() => _from = others[(others.IndexOf(from) + 1) % others.Count]), false, others.Count > 1); next.Padding = new Thickness(7, 1, 7, 2); next.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(next, "Anderes Material hergeben");
        var row = new UniformGrid { Rows = 1, Margin = new Thickness(0, 7, 0, 0) }; foreach (int n in new[] { 1, 10, max }.Where(n => n == 1 || n <= max).Distinct()) { int k = n; var b = Btn(n == max && n > 1 ? "Alle" : $"{n}×", () => Do(() => G.Trade(from, to, k)), n == 1, max >= n); b.Margin = new Thickness(0, 0, 4, 0); b.ToolTip = $"{Fmt.N(n * Game.TradeRate)} {Smithy.All[from].Name} werden zu {Fmt.N(n)} {Smithy.All[to].Name}"; AutomationProperties.SetName(b, $"Tauschen {(n == max && n > 1 ? "alle" : n)}"); row.Children.Add(b); }
        var close = Btn("✕", () => Do(() => _swap = -1)); close.Padding = new Thickness(6, 0, 6, 1); AutomationProperties.SetName(close, "Tauschen schließen"); return new Border { Child = V(Cols(4, (Star(), T($"{Smithy.All[to].Name} eintauschen", 14, Txt, true)), (GridLength.Auto, close)), Pad(Cols(4, (Star(), Side(from, Game.TradeRate)), (GridLength.Auto, next)), 0, 0, 5), T($"wird zu 1 {Smithy.All[to].Name}", 12, Dim, false, 2), row), Background = B(Ui.Row), Padding = new Thickness(9, 6, 7, 8), Margin = new Thickness(0, 4, 5, 0) };
    }
}
