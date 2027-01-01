using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

enum Deed { Damage, Heal, Taken, Block }
/// <summary>Strichliste: wer hat in einem Abschnitt was geleistet? Zählt nur Kampfzeit</summary>
sealed class Tally
{
    public string Name = ""; public double Time; readonly double[,] _n = new double[4, 9]; public readonly int[] Falls = new int[9]; public List<int> Team = new(); public bool? Won; public bool Slow;
    public double this[Deed d, int cls] => _n[(int)d, cls]; public double Sum(Deed d) { double s = 0; for (int c = 0; c < 9; c++) s += _n[(int)d, c]; return s; }
    public void Add(Deed d, int cls, double v) { if (cls is >= 0 and < 9 && v > 0 && double.IsFinite(v)) _n[(int)d, cls] += v; }
}

sealed partial class Game
{
    /// <summary>Diese Stufe, der letzte Bosskampf und alles seit dem Start des Spiels</summary>
    public Tally NowT = new(), AllT = new(); public Tally? BossT; bool _bossOn;
    readonly double[] _drip = new double[9];
    void Count(Deed d, int cls, double v) { NowT.Add(d, cls, v); AllT.Add(d, cls, v); if (_bossOn) BossT!.Add(d, cls, v); }
    void CountFall(int cls) { if (cls is < 0 or > 8) return; NowT.Falls[cls]++; AllT.Falls[cls]++; if (_bossOn) BossT!.Falls[cls]++; }
    string PlaceName => Run == null ? Data.StageName(S.Stage) : Run.World != null ? "Weltboss" : Run.Trial != null ? "Wochenprüfung" : Run.Tower ? $"Turm, Etage {Run.Floor}" : Run.Def_.Name;
    void CountStage() { EndBoss(null); NowT = new() { Name = PlaceName }; }
    void CountTime(double dt)
    {
        if (!_bossOn && Mobs.Find(m => m.Boss) is { } b) { _bossOn = true; BossT = new() { Name = $"{b.Mob?.Name ?? "Boss"}, {PlaceName}" }; }
        foreach (var t in new[] { NowT, AllT, _bossOn ? BossT : null }) if (t != null) { t.Time += dt; foreach (var h in Heroes) if (!t.Team.Contains(h.Cls)) t.Team.Add(h.Cls); }
    }
    void EndBoss(bool? won) { if (!_bossOn) return; _bossOn = false; BossT!.Won = won; BossT.Slow = won == false && TooSlow; }
    /// <summary>Gift und Brand laufen lassen und jedem Helden seinen Anteil gutschreiben</summary>
    void Drip(Unit m, int from, double dt) { Array.Clear(_drip); double was = Math.Max(0, m.Hp); m.Suffer(from, dt, _drip); double all = _drip.Sum(), k = all > was ? was / all : 1; for (int c = 0; c < 9; c++) if (_drip[c] > 0) Count(Deed.Damage, c, _drip[c] * k); }
}

sealed partial class Panel
{
    int _tally;   // 0 = diese Stufe, 1 = letzter Bosskampf, 2 = seit dem Start
    /// <summary>Ein Rat, wenn es nicht weitergeht</summary>
    sealed record Advise(string Title, string Text, string Button, Action Go);
    List<Advise> Hints()
    {
        var l = new List<Advise>(); var p = G.Outfit(); bool slow = S.WallSlow * 2 > S.WallFalls;
        if (p.Gain > .005) l.Add(new($"Gruppe ausrüsten: {Pct(p.Gain)}", string.Join(" und ", new[] { p.Wear.Count > 0 ? $"{p.Wear.Count} {(p.Wear.Count == 1 ? "besseres Teil liegt" : "bessere Teile liegen")} im Beutel" : "", p.Renew.Count > 0 ? $"{p.Renew.Count} {(p.Renew.Count == 1 ? "Teil ist" : "Teile sind")} veraltet" : "" }.Where(x => x != "")) + ". Ein Knopf in der Schmiede erledigt alles.", "Zur Schmiede", () => ShowTab(12)));
        var points = _todo.Where(t => t.N > 0 && t.Page is 0 or 11).ToList(); if (points.Count > 0) l.Add(new("Freie Punkte verteilen", string.Join(", ", points.Take(2).Select(t => t.Text)) + (points.Count > 2 ? " und mehr." : "."), "Hingehen", points[0].Go));
        int buy = Enumerable.Range(0, 6).Count(u => G.UpgradeCostOf(u) <= S.Gold); if (buy > 0 && Data.Open(S, "Training")) l.Add(new("Trainieren", $"Dein Gold reicht für {(buy == 1 ? "eine Übung" : $"{buy} Übungen")}. {(slow ? "Angriff" : "Leben und Rüstung")} hilft jetzt am meisten.", "Zum Training", () => ShowTab(7)));
        bool Can(int c) => Data.Classes[c].UnlockStage <= S.BestStage && !S.Party.Contains(c); int healer = new[] { 3, 8 }.FirstOrDefault(Can, -1); if (!slow && healer >= 0 && !S.Party.Contains(3) && !S.Party.Contains(8)) l.Add(new($"{Data.Classes[healer].Name} mitnehmen", "In deiner Gruppe heilt gerade niemand. Bosskämpfe werden damit deutlich länger durchgehalten.", "Zu den Helden", () => { _hero = healer; _sub = 0; ShowTab(0); }));
        if (slow && S.Party.Contains(3) && S.Party.Contains(8)) l.Add(new("Mehr Schaden aufs Feld", "Priester und Druide kämpfen beide mit. Einer von ihnen könnte einem Angreifer Platz machen.", "Zu den Helden", () => { _hero = 8; _sub = 0; ShowTab(0); }));
        if (p.Left > 0) { int m = Enumerable.Range(0, 8).Where(G.Knows).MinBy(q => S.Mats[q]); l.Add(new("Material besorgen", $"{(p.Left == 1 ? "1 Teil ist" : $"{p.Left} Teile sind")} veraltet, aber es fehlt Material. Beim Schmied kannst du tauschen oder jemanden von der Bank losschicken.", "Tauschen", () => { _swap = m; ShowTab(12); })); }
        if (Data.Open(S, "Dungeons") && S.Keys >= 3) l.Add(new($"{S.Keys} Schlüssel übrig", "In Dungeons findest du Ausrüstung und Erfahrung, auch wenn ihr auf der Karte festhängt.", "Zu den Dungeons", () => ShowTab(3))); return l;
    }
    FrameworkElement StuckBox()
    {
        bool slow = S.WallSlow * 2 > S.WallFalls; var p = V(T($"Ihr hängt an Stufe {Data.StageName(S.WallStage).Split(' ')[0]} fest", 20, null, true), T($"{S.WallFalls}-mal verloren, " + (slow ? "meistens, weil die Zeit ablief. Euch fehlt vor allem Schaden." : "weil die Gruppe gefallen ist. Euch fehlen Leben, Rüstung oder Heilung."), 14, Txt), Needs(Strength.Of(S), Strength.Need(S.WallStage), $"Kampfkraft {Fmt.N(Strength.Of(S))}, die Stufe verlangt etwa", 14)); if (Strength.Gap(S, S.WallStage) is { } gap) p.Children.Add(T($"Größte Lücke: {gap.Slot} bei {Data.Classes[gap.Cls].Name}, " + (gap.Level > 0 ? $"das Teil stammt von Stufe {Data.StageName(gap.Level).Split(' ')[0]}." : "der Platz ist leer."), 13, Dim)); if (Game.IsGate(S.WallStage)) p.Children.Add(T("Das ist eine Hürde. Hier bleibt jede Gruppe eine Weile hängen und sammelt.", 13, Dim)); var g = new UniformGrid { Columns = 2, Margin = new Thickness(0, 8, 0, 0) }; var l = Hints().Take(4).ToList();
        foreach (var h in l) { var b = Btn(h.Button, h.Go, h == l[0]); b.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(b, "Rat: " + h.Title); var tx = V(T(h.Title, 15, Txt, true), T(h.Text, 12, Dim)); tx.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(new Border { Child = Cols(10, (Star(), tx), (GridLength.Auto, b)), Background = B(Ui.Row), Padding = new Thickness(11, 6, 10, 8), Margin = new Thickness(0, 0, 7, 7) }); }
        p.Children.Add(g); p.Children.Add(T(l.Count > 0 ? "Danach von selbst weiter: Die Gruppe übt etwas weiter unten und versucht es immer wieder." : "Gerade gibt es nichts zu verbessern. Die Gruppe übt etwas weiter unten, steigt im Level und versucht es immer wieder.", 13, Dim, false, 2)); return p;
    }
    static readonly (Deed D, string Name, uint Color)[] Columns = [(Deed.Damage, "Schaden", 0xFFFF8A6A), (Deed.Heal, "Geheilt", 0xFF7ED957), (Deed.Taken, "Eingesteckt", 0xFFE8505B)];
    FrameworkElement ReportPage()
    {
        var top = H(); foreach (var (i, n) in new[] { (0, "Diese Stufe"), (1, "Letzter Bosskampf"), (2, "Seit dem Start") }) { int k = i; var b = Btn(n, () => Do(() => _tally = k), _tally == i, i != 1 || G.BossT != null); b.Margin = new Thickness(0, 0, 6, 0); AutomationProperties.SetName(b, "Bericht: " + n); top.Children.Add(b); }
        var body = new ContentControl { Focusable = false }; int beat = 0; void U() => body.Content = Report(_tally switch { 1 => G.BossT ?? G.NowT, 2 => G.AllT, _ => G.NowT }); U(); _live.Add(() => { if (++beat % 5 == 0) U(); });
        var rep = V(T("Wer macht was?", 20, null, true), T("Gezählt wird nur die Zeit im Kampf. Die Werte sind je Sekunde, der Balken zeigt den Anteil an der Gruppe.", 13, Dim), Pad(top, 0, 0, 8), body); var p = new StackPanel(); if (G.Stuck) p.Children.Add(Box(StuckBox(), 12)); var r = Box(rep, 12); r.Margin = new Thickness(0, G.Stuck ? 12 : 0, 0, 0); p.Children.Add(r); return Scroll(p);
    }
    FrameworkElement Report(Tally t)
    {
        string head = t == G.AllT ? $"Alle Kämpfe seit dem Start, {Left(TimeSpan.FromSeconds(t.Time))}" : t.Name; string end = t.Won == true ? " gewonnen" : t.Slow ? " verloren, die Zeit lief ab" : t.Won == false ? " verloren" : ""; var p = V(T($"{head}{(end != "" ? $":{end} nach {t.Time:0} s" : t != G.AllT ? $", bisher {t.Time:0} s" : "")}", 15, t.Won == false ? Bad : t.Won == true ? Good : Txt, true, 10));
        if (t.Time < 1 || t.Team.Count == 0) { p.Children.Add(T("Der Kampf beginnt gleich.", 13, Dim, false, 6)); return p; } var team = S.Party.Where(t.Team.Contains).Concat(t.Team.Where(c => !S.Party.Contains(c))).ToList();
        foreach (int c in team)
        {
            var f = Face(c, 2, 48, 14); f.VerticalAlignment = VerticalAlignment.Center; var cells = new List<(GridLength, UIElement)> { (Px(52), f) }; int falls = t.Falls[c]; var n = V(T(Data.Classes[c].Name, 15, Txt, true), T(falls == 0 ? "nie gefallen" : falls == 1 ? "1-mal gefallen" : $"{Fmt.N(falls)}-mal gefallen", 12, falls == 0 ? Dim : Bad)); n.VerticalAlignment = VerticalAlignment.Center; cells.Add((Px(150), n));
            foreach (var (d, name, col) in Columns) { double v = t[d, c], part = v / Math.Max(1e-9, t.Sum(d)); var line = new DockPanel(); var pc = T($"{part * 100:0} %", 13, v > 0 ? Txt : Dim, true); DockPanel.SetDock(pc, Dock.Right); line.Children.Add(pc); line.Children.Add(H(T(name, 12, Dim), Pad(T(v > 0 ? Fmt.N(v / t.Time) : "–", 13, Txt, true), 7))); var cell = V(line, Progress(part, B(col), 8)); cell.VerticalAlignment = VerticalAlignment.Center; if (d == Deed.Taken && t[Deed.Block, c] > 0) cell.ToolTip = $"Dazu haben Schilde {Fmt.N(t[Deed.Block, c] / t.Time)} je Sekunde abgefangen"; cells.Add((Star(), cell)); }
            p.Children.Add(new Border { Child = Cols(18, cells.ToArray()), Background = B(Ui.Row), Padding = new Thickness(10, 6, 14, 8), Margin = new Thickness(0, 6, 0, 0) });
        }
        string Top(Deed d) => Data.Classes[team.MaxBy(c => t[d, c])].Name; p.Children.Add(T($"Zusammen {Fmt.N(t.Sum(Deed.Damage) / t.Time)} Schaden je Sekunde, am meisten von: {Top(Deed.Damage)}. " + (t.Sum(Deed.Heal) > 0 ? $"Am meisten heilt: {Top(Deed.Heal)}. " : "") + (t.Sum(Deed.Taken) > 0 ? $"Am meisten steckt ein: {Top(Deed.Taken)}." : ""), 13, Txt, false, 9)); return p;
    }
}
