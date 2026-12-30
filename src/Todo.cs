using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Etwas, das der Spieler gerade tun kann. Rote Zahlen gibt es nur für freie Punkte und Belohnungen, alles andere hat N = 0 und steht nur unter „Jetzt möglich“. Page = Seite in Panel.Tabs. Cls = Held oder -1, Sub = Unterseite beim Helden</summary>
sealed record Todo(int Page, int Cls, int Sub, int N, string Text, Action Go);

sealed partial class Panel
{
    List<Todo> _todo = new();
    static string Count(int n, string one, string many) => n == 1 ? "1 " + one : $"{n} {many}";
    List<Todo> Todos()
    {
        var l = new List<Todo>(); var used = new HashSet<Item>(); void At(int cls, int sub) { if (_hero != cls) _node = -1; _hero = cls; _sub = sub; ShowTab(0); }
        foreach (int c in S.Party)
        {
            int k = c; var h = S.Heroes[k]; string n = Data.Classes[k].Name;
            if (Ways.Waiting(h)) l.Add(new(0, k, 4, 1, $"{n}: Spezialisierung wählen", () => At(k, 4)));
            if (Enumerable.Range(0, Tree.Count).Any(q => Tree.Can(h, q))) l.Add(new(0, k, 1, h.TreePoints, $"{n}: {Count(h.TreePoints, "Punkt", "Punkte")} im Skillbaum", () => At(k, 1)));
            if (!S.Set.AutoSkill && h.Points > 0 && Enumerable.Range(0, 4).Any(q => h.Skills[q] < Data.SkillMax(Data.Classes[k].Skills[q].Kind))) l.Add(new(0, k, 0, h.Points, $"{n}: {Count(h.Points, "Punkt", "Punkte")} für Fähigkeiten", () => At(k, 0)));
            int gems = Math.Min(Enumerable.Range(0, h.GemSlots).Count(q => h.Gems[q] == 0), S.Gems.Values.Sum()); if (gems > 0) l.Add(new(0, k, 2, gems, $"{n}: {Count(gems, "Edelstein", "Edelsteine")} einsetzen", () => At(k, 2)));
            var free = Enum.GetValues<Slot>().Where(q => h.Gear[(int)q] == null && S.Bag.Any(i => i.Slot == q && Game.Fits(h, i))).ToArray(); foreach (var i in S.Bag) if (free.Contains(i.Slot) && Game.Fits(h, i)) used.Add(i);
            if (free.Length > 0) l.Add(new(1, k, -1, 0, free.Length == 1 ? $"{n}: {free[0]} fehlt noch" : $"{n}: {free.Length} leere Plätze", () => { Pick(h, free[0]); ShowTab(1); }));
        }
        int fresh = S.Bag.Count(x => x.New && !used.Contains(x)); if (fresh > 0) l.Add(new(1, -1, -1, 0, Count(fresh, "neues Teil", "neue Teile") + " ansehen", () => { _filter = -1; ShowTab(1); }));
        if (G.WorldReady && G.Run == null) l.Add(new(13, -1, -1, 0, $"Weltboss ({Count(S.WorldTries, "Anlauf", "Anläufe")})", () => ShowTab(13)));
        if (G.TrialOpen && S.TrialWeek > 0 && S.TrialBest == 0 && G.Run == null) l.Add(new(14, -1, -1, 0, $"Wochenprüfung: {Trials.Of(S).Name}", () => ShowTab(14)));
        int quests = S.Quests.Count(q => G.QuestProgress(q) >= q.Goal) + Guide.Now(S).Count(a => Guide.Done(S, a)); if (quests > 0) l.Add(new(4, -1, -1, quests, Count(quests, "Belohnung", "Belohnungen") + " abholen", () => ShowTab(4)));
        if (Data.Open(S, "Sterne") && S.StarPoints > 0) l.Add(new(11, -1, -1, S.StarPoints, Count(S.StarPoints, "Stern", "Sterne") + " verteilen", () => ShowTab(11)));
        if (Up?.State == UpState.Found) l.Add(new(10, -1, -1, 1, $"Version {Up.New!.Version} ist da", () => ShowTab(10)));
        return l;
    }
    int TodoN(int cls, int sub = -1) => _todo.Where(t => t.Page == 0 && t.Cls == cls && (sub < 0 || t.Sub == sub)).Sum(t => t.N);
    /// <summary>Rote Zahl in die obere rechte Ecke setzen</summary>
    static FrameworkElement Badge(FrameworkElement e, int n)
    {
        if (n <= 0) return e; var g = new Grid { Margin = e.Margin }; e.Margin = new Thickness(0); g.Children.Add(e);
        g.Children.Add(new Border { Child = new TextBlock { Text = n > 99 ? "99+" : n.ToString(), FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Brushes.White, FontFamily = Body }, Background = B(0xFFE0404E), BorderBrush = B(Ui.Ink), BorderThickness = new Thickness(2), Padding = new Thickness(5, 0, 5, 1), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -6, -4, 0), IsHitTestVisible = false }); return g;
    }
    /// <summary>Was kommt als Nächstes frei?</summary>
    string NextGoal()
    {
        var l = Data.Classes.Where(c => c.UnlockStage > S.BestStage).Select(c => (c.UnlockStage, "neuer Held")).Concat(Data.Features.Where(f => f.Stage > S.BestStage).Select(f => (f.Stage, $"„{f.Tab}“"))).OrderBy(x => x.Item1).ToList(); if (l.Count == 0) return ""; int at = l[0].Item1;
        return $"Auf Stufe {Data.StageName(at).Split(' ')[0]} wird frei: {string.Join(", ", l.Where(x => x.Item1 == at).Select(x => x.Item2))}";
    }
    void GoAim(Aim a) { if (a.Tab == 0) { _sub = a.Sub; if (a.Sub == 1) _node = -1; if (_todo.FirstOrDefault(t => t.Page == 0 && t.Sub == a.Sub) is { } t) { t.Go(); return; } } if (a.Tab == 1) { _filter = -1; _itemTab = 0; } ShowTab(a.Tab); }
    /// <summary>Der Wegweiser oben auf der Auftragsseite</summary>
    FrameworkElement GuideBox()
    {
        int got = S.Aims.Count(id => Guide.All.Any(a => a.Id == id)), all = Guide.All.Length; var p = V(T("Deine nächsten Ziele", 18, Txt, true), T(got == all ? "Alle Ziele geschafft. Du kennst jetzt wirklich jede Ecke." : $"Jedes geschaffte Ziel macht Platz für das nächste. {got} von {all} geschafft.", 13, Dim));
        foreach (bool aside in new[] { false, true })
        {
        var row = Guide.Row(S, aside).ToList(); if (row.Count == 0) continue; if (aside) p.Children.Add(T("Nebenbei, wenn es sich ergibt", 14, Txt, true, 14)); var g = new UniformGrid { Columns = 3, Margin = new Thickness(0, aside ? 5 : 10, 0, 0) }; foreach (var a in row)
        {
            var q = a; bool done = Guide.Done(S, q), open = q.Tab < 0 || Data.Open(S, Tabs[q.Tab]); var c = new ContentControl { Focusable = false }; void U() => c.Content = V(T($"{Fmt.N(Math.Min(q.Goal, Math.Floor(q.Value(S))))} von {Fmt.N(q.Goal)}", 12, Dim, false, 4), Progress(Math.Min(1, q.Value(S) / q.Goal), done ? Good : Accent)); U(); _live.Add(() => { U(); if (!done && Guide.Done(S, q)) { done = true; Dispatcher.BeginInvoke(Refresh); } });
            var b = done ? Btn("Belohnung abholen", () => Do(() => G.ClaimAim(q)), true) : Btn(q.Id is "truhe" or "kobold" or "event" or "fluch" ? "Achte auf die Leiste" : q.Tab < 0 ? "Läuft im Kampf" : "Hingehen  ›", () => GoAim(q), false, q.Tab >= 0 && open); AutomationProperties.SetName(b, "Ziel: " + q.Id); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Margin = new Thickness(0, 9, 0, 0);
            var pic = new Border { Child = Pic(q.Pay switch { Prize.Key => Sprites.Misc("key"), Prize.Gem => Sprites.GemIcon(q.Amount % 6), Prize.Dust => Sprites.Misc("dust"), Prize.Gold => Sprites.Misc("coin"), Prize.Fame => Sprites.Small(StarBig, 0xFFFFE27A), _ => Sprites.Misc("chest") }, q.Pay is Prize.Gold or Prize.Fame ? 5 : q.Pay == Prize.Item ? 2 : 3), Width = 58, Height = 58, VerticalAlignment = VerticalAlignment.Top, Background = B(Ui.Pit) };
            var name = T(q.Text, 15, Txt, true); var tx = V(name, T(G.AimReward(q), 13, B(0xFFFFE27A), false, 2)); tx.MinHeight = 62; var bx = Box(V(Cols(11, (Px(58), pic), (Star(), tx)), c, b), 10, done ? Good : null); bx.Margin = new Thickness(0, 0, 9, 0); g.Children.Add(bx);
        }
        p.Children.Add(g);
        }
        return p;
    }
    FrameworkElement TodoBar()
    {
        var p = H(); p.Children.Add(Lab(_todo.Count > 0 ? "Jetzt möglich:" : "Gerade nichts zu tun.", _todo.Count > 0 ? GoldText : Txt, true));
        TextBlock Lab(string s, Brush b, bool bold) { var t = T(s, 14, b, bold); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 10, 0); return t; }
        int max = 4; foreach (var q in _todo.Take(max)) { var b = Btn(q.Text + "  ›", () => q.Go()); AutomationProperties.SetName(b, "Tun: " + q.Text); b.Padding = new Thickness(11, 3, 11, 4); b.Margin = new Thickness(0, 0, 7, 0); b.BorderBrush = Accent; p.Children.Add(b); }
        if (_todo.Count > max) { var m = Lab($"+{_todo.Count - max} mehr", Dim, false); m.ToolTip = string.Join("\n", _todo.Skip(max).Select(q => q.Text)); p.Children.Add(m); }
        // Platz übrig: das nächste offene Ziel vom Wegweiser zeigen
        if (_todo.Count < 3 && Guide.Now(S).FirstOrDefault(a => !Guide.Done(S, a)) is { } aim) { var b = Btn($"Ziel: {aim.Text}" + (aim.Goal > 1 ? $" ({Fmt.N(Math.Min(aim.Goal, aim.Value(S)))}/{Fmt.N(aim.Goal)})" : "") + "  ›", () => ShowTab(4)); AutomationProperties.SetName(b, "Ziel"); b.Padding = new Thickness(11, 3, 11, 4); b.Margin = new Thickness(0, 0, 10, 0); p.Children.Add(b); }
        if (_todo.Count < 2) p.Children.Add(Lab(NextGoal(), Dim, false)); return new Border { Child = p, Background = B(Ui.Row), Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(3, 0, 3, 10), ClipToBounds = true };
    }
}
