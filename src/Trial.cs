using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

enum Law { None = -1, Small, Poison, Glass, Horde, Melee, NoHeal, Magic, Bosses, Ranged, Luck }
/// <summary>Die Regel einer Woche. Theme = Landschaft</summary>
sealed record Rule(string Name, string Desc, string Tip, int Theme, uint Color);

/// <summary>Jede Woche gilt eine andere Regel. Wer weit kommt, bekommt Ruhm, Material und Siegel.</summary>
static class Trials
{
    public const int From = 22; public const double PerSeal = 1;
    public static readonly Rule[] All =
    [
        new("Kleine Gruppe", "Es darf ein Held weniger mit, höchstens drei. Dafür macht jeder 40 % mehr Schaden und steckt 20 % weniger ein.", "Jeder Platz zählt doppelt. Eine Verbindung ist hier Gold wert.", 0, 0xFFFFE27A),
        new("Giftige Luft", "Gift und Brand wirken fünffach. Alle direkten Treffer machen nur halben Schaden.", "Wer vergiftet oder verbrennt? Waldläufer, Schurke, Nekromant und alles, was brennt.", 6, 0xFF9CF050),
        new("Glaskanonen", "Alle machen doppelten Schaden, auch die Gegner.", "Schnell töten oder gut schützen. Halbe Sachen gehen schief.", 5, 0xFF7DE8F2),
        new("Die Horde", "Doppelt so viele Gegner, aber jeder hat nur gut die Hälfte an Leben und Angriff.", "Angriffe auf einzelne Ziele verpuffen hier. Nimm mit, was in die Fläche geht.", 2, 0xFFB57BF5),
        new("Nahkampfwoche", "Nahkämpfer machen 60 % mehr Schaden, Fernkämpfer 40 % weniger.", "Ritter, Schurke und Berserker haben ihren großen Auftritt.", 3, 0xFFFF7040),
        new("Keine Heilung", "Im Kampf heilt nichts und niemand. Dafür nehmt ihr 35 % weniger Schaden.", "Heiler helfen nicht. Schilde und geschwächte Gegner schon.", 2, 0xFFE84A5A),
        new("Zauberwoche", "Fähigkeiten laden doppelt so schnell. Normale Schläge machen nur ein Viertel.", "Starke Fähigkeiten schlagen schnelle Hände.", 7, 0xFFC890FF),
        new("Bossparade", "Es kommen nur Bosse, einer nach dem anderen, mit weniger Leben.", "Ein Ziel, viel Leben: Einzelziel-Schaden und Gift lohnen sich.", 3, 0xFFFFB84A),
        new("Fernkampfwoche", "Fernkämpfer machen 40 % mehr Schaden, Nahkämpfer 40 % weniger.", "Irgendwer muss trotzdem vorne stehen und einstecken.", 1, 0xFF6CB0FF),
        new("Glücksspiel", "Alle treffen 20 % öfter kritisch, und solche Treffer sind 50 % stärker. Alle anderen machen nur die Hälfte.", "Alles auf Krit-Chance. Der Schurke lacht.", 4, 0xFFFFD040),
    ];
    /// <summary>Bei diesen Etagen gibt es Beute, jede Woche einmal</summary>
    public static readonly int[] Steps = [3, 6, 9, 12, 15]; public static readonly int[] Fame = [1, 1, 2, 2, 3];
    public static Rule Of(Save s) => All[Index(s.TrialWeek)]; public static int Index(int week) => ((week % All.Length) + All.Length + 4) % All.Length;
    public static int Mats(Save s, int step) => 10 + s.TrialLvl / 4 + step * 5;
    public static string Prize(Save s, int step) => $"{Fame[step]} Ruhm, {Mats(s, step)} Material" + step switch { 0 => ", 1 Schlüssel", 1 => ", 2 Bossherzen", 2 => ", 1 Siegel", 3 => ", ein seltenes Teil", _ => ", 1 Siegel, 3 Edelsteine" };
}

sealed partial class Game
{
    /// <summary>Nummer der laufenden Woche, sie beginnt am Montag. Die Tests setzen ihre eigene ein.</summary>
    public Func<int> Week = () => (int)((DateTime.Today - new DateTime(2024, 1, 1)).TotalDays / 7);
    public Law Law => Run?.Law ?? Law.None; public bool TrialOpen => Data.Open(S, "Prüfung");
    public int TrialSlots => Math.Min(Data.PartySlots(S.BestStage), Trials.Index(S.TrialWeek) == (int)Law.Small ? Math.Min(3, Data.PartySlots(S.BestStage) - 1) : 5);
    void TrialWeek()
    {
        if (!TrialOpen || Run?.Trial != null) return; int w = Week(); if (S.TrialWeek == w) return;
        S.TrialWeek = w; S.TrialLvl = Math.Max(4, S.MaxStage - 8); S.TrialBest = S.TrialPaid = 0; S.TrialTeam.Clear(); Rev++; Say($"Neue Wochenprüfung: {Trials.Of(S).Name}", Trials.Of(S).Color);
    }
    /// <summary>Wer zur Prüfung antritt. Ohne eigene Auswahl geht die normale Gruppe.</summary>
    public List<int> TrialTeam()
    {
        bool Ok(int c) => Data.Classes[c].UnlockStage <= S.BestStage; S.TrialTeam.RemoveAll(c => !Ok(c)); var l = S.TrialTeam.Count > 0 ? S.TrialTeam : S.Party; return l.Where(Ok).Distinct().Take(TrialSlots).ToList();
    }
    /// <summary>Held in die Prüfungsgruppe nehmen oder herausnehmen. Vorne steht, wer am meisten aushält.</summary>
    public bool PickTrial(int cls)
    {
        if (Run?.Trial != null || Data.Classes[cls].UnlockStage > S.BestStage) return false; var l = TrialTeam(); if (l.Contains(cls)) { if (l.Count < 2) return false; l.Remove(cls); } else { if (l.Count >= TrialSlots) return false; l.Add(cls); }
        S.TrialTeam = [.. l.OrderBy(c => Data.Guard(c)).ThenBy(c => Data.Classes[c].Range)]; Rev++; return true;
    }
    /// <summary>In der Prüfung sind alle gleich weit: Jeder bekommt das höchste Level der Gruppe und leiht sich je Platz das beste Teil, das irgendwer trägt.</summary>
    HeroSave Lend(int cls)
    {
        var own = S.Heroes[cls]; int top = S.Heroes.Where(x => Data.Classes[x.Cls].UnlockStage <= S.BestStage).Max(x => x.Level);
        var h = new HeroSave { Cls = cls, Level = Math.Max(own.Level, top), Skin = own.Skin, Path = own.Path == 0 && top >= Ways.From ? 1 : own.Path, Gems = own.Gems, Skills = [.. own.Skills], Tree = [.. own.Tree], Gear = [.. own.Gear] };
        if (h.Level > own.Level) { SpendPoints(h); Tree.Auto(h, 0, cls % 2 == 1); }
        for (int s = 0; s < 7; s++)
        {
            double best = HeroStats.Of(S, h).Score; var had = h.Gear[s];
            foreach (var o in S.Heroes) if (o.Cls != cls && o.Gear[s] is { } it) { var try_ = it; if (s == 0) try_ = new Item { Slot = it.Slot, Cls = cls, Shape = it.Shape, Mat = it.Mat, Level = it.Level, Rarity = it.Rarity, Power = it.Power, Set = it.Set, Affixes = it.Affixes, Gems = it.Gems }; h.Gear[s] = try_; double q = HeroStats.Of(S, h).Score; if (q > best) { best = q; had = try_; } }
            h.Gear[s] = had;
        }
        // Auch Edelsteine darf er leihen
        h.Gems = [.. own.Gems]; foreach (var o in S.Heroes) for (int i = 0; i < h.Gems.Length; i++) if (i < h.GemSlots && o.Cls != cls && o.Gems[i] > 0 && !Clash(h.Gems.Where((_, q) => q != i), o.Gems[i])) { double was = HeroStats.Of(S, h).Score; int had = h.Gems[i]; h.Gems[i] = o.Gems[i]; if (HeroStats.Of(S, h).Score <= was) h.Gems[i] = had; }
        return h;
    }
    public bool EnterTrial()
    {
        TrialWeek(); if (!TrialOpen || Run != null || S.TrialWeek == 0) return false; var r = Trials.Of(S); var team = TrialTeam(); if (team.Count == 0) return false;
        Run = new Run { Id = -1, Trial = r, Law = (Law)Trials.Index(S.TrialWeek), Level = S.TrialLvl, Floor = Math.Max(1, S.TrialBest - 1), Floors = int.MaxValue, Team = team.Select(Lend).ToList() };
        TrialRooms(); Drops.RemoveAll(d => d.Chest); StartStage(); Say($"{r.Name}, Etage {Run.Floor}", r.Color); return true;
    }
    void TrialRooms() => Run!.Rooms = [Room.Kampf, Room.Kampf, Run.Floor % 3 == 0 || Run.Law == Law.Bosses ? Room.Boss : Room.Elite];
    void TrialFloor()
    {
        var r = Run!; if (r.Floor > S.TrialBest) { S.TrialBest = r.Floor; S.TrialRecord = Math.Max(S.TrialRecord, r.Floor); TrialPay(); Rev++; } r.Floor++; TrialRooms(); StartStage(); Say($"Etage {r.Floor}", r.Trial!.Color);
    }
    void TrialPay()
    {
        while (S.TrialPaid < Trials.Steps.Length && S.TrialBest >= Trials.Steps[S.TrialPaid])
        {
            int k = S.TrialPaid++, n = Trials.Mats(S, k), lv = S.TrialLvl + Trials.Steps[k]; string got = Trials.Prize(S, k); S.Fame += Trials.Fame[k]; S.Mats[Math.Min(7, lv % 80 / 10)] += n;
            if (k == 0) S.Keys++; if (k == 1) S.Mats[Smithy.Heart] += 2; if (k is 2 or 4) S.Seals++; if (k == 4) for (int i = 0; i < 3; i++) GainGem(1 + lv / 30); if (k == 3) { var it = RollItem(S.MaxStage, 2, 60, Lim(3)); it.New = true; Receive(it); }
            Say($"Etage {Trials.Steps[k]} geschafft: {got}", 0xFFFFE27A); if (Visual) Play(Sfx.Rare); Changed();
        }
    }
    /// <summary>Was die Regel am Schaden der Helden ändert</summary>
    double LawHit(Unit h, bool crit) => Law switch { Law.Small => 1.4, Law.Poison => .5, Law.Glass => 2, Law.Melee => h.Range < 40 ? 1.6 : .6, Law.Ranged => h.Range < 40 ? .6 : 1.4, Law.Luck => crit ? 1.5 : .5, _ => 1 };
    double LawHurt => Law switch { Law.Small => .8, Law.Glass => 2, Law.NoHeal => .65, _ => 1 };
    void LawMob(Unit m)
    {
        double hp = 1, atk = 1; switch (Law) { case Law.Horde: if (!m.Boss) { hp = .55; atk = .55; } break; case Law.Bosses: if (m.Boss && Encounter < Encounters - 1) { hp = .45; atk = .75; } else if (m.Boss) hp = .7; break; case Law.Poison: m.Taint = 5; break; }
        m.MaxHp *= hp; m.Hp *= hp; m.Atk *= atk;
    }
    /// <summary>„Keine Heilung“: Niemand hat nach einem Schritt mehr Leben als vorher. Wer zurückgeholt wird, darf leben.</summary>
    void LawHeal() { if (Law != Law.NoHeal) return; foreach (var h in Heroes) { if (h.Alive && h.Cap > 0 && h.Hp > h.Cap) h.Hp = h.Cap; h.Cap = h.Alive ? h.Hp : 0; } }
}

sealed partial class Panel
{
    /// <summary>Kleines Schild für eine Verbindung: beide Köpfe, Name, Wirkung</summary>
    FrameworkElement BondRow(int i, bool on, int? from = null)
    {
        var b = Bonds.All[i]; UIElement F(int c) => Bust(c, S.Heroes[c].Look, 1); bool Known(int c) => Data.Classes[c].UnlockStage <= S.BestStage; int o = from is { } f ? Bonds.Other(i, f) : -1;
        var pics = from != null ? H(F(o)) : H(F(b.A), F(b.B)); pics.VerticalAlignment = VerticalAlignment.Center; pics.Opacity = on ? 1 : .45;
        var name = T((from != null ? $"Mit {(Known(o) ? Data.Classes[o].Name : "???")}: " : "") + b.Name, 13, on ? B(Ui.Lit(b.Color, .3)) : Dim, true); var t = V(name, T(b.Desc, 12, on ? Txt : Dim));
        return new Border { Background = B(Ui.Paper ? Sprites.Mix(Ui.Row, b.Color, on ? .3 : 0) : on ? Sprites.Mix(Ui.Ink, b.Color, .22) : 0x90120E1A), BorderBrush = B(on ? b.Color : Ui.Edge), BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(8, 4, 8, 5), Margin = new Thickness(0, 5, 0, 0), Child = Cols(8, (GridLength.Auto, pics), (Star(), t)) };
    }
    /// <summary>Alle Helden in einer Reihe zum An- und Abwählen. best: wer hier besonders hilft, bekommt einen Stern</summary>
    UniformGrid Picker(List<int> team, int slots, bool inside, uint color, string what, Action<int> choose, int[]? best = null)
    {
        var pick = new UniformGrid { Rows = 1 }; var col = B(color); for (int i = 0; i < Data.Classes.Length; i++)
        {
            int k = i; var d = Data.Classes[i]; bool un = d.UnlockStage <= S.BestStage, on = team.Contains(i), star = best?.Contains(i) == true; var t = T(un ? d.Name : Data.StageName(d.UnlockStage).Split(' ')[0], d.Name.Length > 8 ? 10 : 11, on ? B(0xFFFFFFFF) : Dim); t.HorizontalAlignment = HorizontalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap;
            var face = new Grid(); face.Children.Add(Bust(i, S.Heroes[i].Look, 2, un ? on ? 1 : .8 : .15)); if (star) { var st = Pic(Sprites.Small(StarBig, 0xFFFFE27A), 2); st.HorizontalAlignment = HorizontalAlignment.Right; st.VerticalAlignment = VerticalAlignment.Top; face.Children.Add(st); }
            var b = Btn(V(face, t), () => Do(() => choose(k)), false, un && !inside && (on ? team.Count > 1 : team.Count < slots), 11); b.Padding = new Thickness(2, 4, 2, 3); b.Margin = new Thickness(0, 0, i < 8 ? 5 : 0, 0); b.BorderBrush = on ? col : B(Ui.Edge); b.BorderThickness = new Thickness(on ? 3 : 1); if (on) b.Opacity = 1; else if (un) b.Opacity = .8; AutomationProperties.SetName(b, what + ": " + d.Name);
            if (!un) b.ToolTip = $"{d.Name} kommt auf Stufe {Data.StageName(d.UnlockStage)} dazu"; else if (!on && team.Count >= slots) { b.ToolTip = (star ? $"{d.Name} passt hier besonders gut. " : "") + "Die Gruppe ist voll. Nimm erst jemanden heraus."; ToolTipService.SetShowOnDisabled(b, true); } else if (star) b.ToolTip = $"{d.Name} passt hier besonders gut"; pick.Children.Add(b);
        }
        return pick;
    }
    FrameworkElement TrialPage()
    {
        if (!G.TrialOpen || S.TrialWeek == 0) return Box(T($"Ab Stufe {Data.StageName(Trials.From)} wartet hier jede Woche eine neue Prüfung.", 15, Txt, true));
        var r = Trials.Of(S); var col = B(r.Color); bool inside = G.Run?.Trial != null; var team = G.TrialTeam(); int slots = G.TrialSlots;
        var until = T("", 14, Dim); void U() { var now = DateTime.Now; var d = DateTime.Today.AddDays(7 - ((int)now.DayOfWeek + 6) % 7) - now; until.Text = d.TotalDays >= 1 ? $"Neue Regel in {(int)d.TotalDays} {((int)d.TotalDays == 1 ? "Tag" : "Tagen")} und {d.Hours} h" : $"Neue Regel in {d.Hours} h {d.Minutes:00} min"; } U(); _live.Add(U);
        var head = new Border { Background = B(0xC00C0A12), Padding = new Thickness(16, 8, 16, 12), Child = V(T(r.Name, 28, col, true), T(r.Desc, 16, B(0xFFFFFFFF), false, 2), T("Tipp: " + r.Tip, 14, Txt, false, 6), until) }; until.Margin = new Thickness(0, 6, 0, 0);
        // Die Gruppe in groß, vorne steht rechts
        var show = H(); show.HorizontalAlignment = HorizontalAlignment.Center; show.VerticalAlignment = VerticalAlignment.Bottom; foreach (int c in team.AsEnumerable().Reverse()) { int k = c; Sprite F(int f) => Wear.Hero(S, k, f); int off = show.Children.Count * 3, z = team.Count > 4 ? 3 : team.Count > 3 ? 4 : 5; var p = Pic(F(0), z); p.VerticalAlignment = VerticalAlignment.Bottom; p.Margin = new Thickness(-13 * z, 0, -13 * z, 0); _soft.Add(n => p.Source = Bmp(F(Fluent.Loop(n + off, 8, S.Set.Smooth, 2)), z)); show.Children.Add(p); }
        var pick = Picker(team, slots, inside, r.Color, "Prüfung", c => G.PickTrial(c));
        var go = Btn(inside ? "Prüfung verlassen" : G.Run != null ? "Erst den Dungeon beenden" : S.TrialBest > 0 ? "Weiter prüfen!" : "Prüfung beginnen!", () => { if (inside) Do(G.LeaveRun); else if (G.EnterTrial()) { Refresh(); Hide(); } }, !inside, inside || G.Run == null); go.FontSize = Pt(20); go.Height = 50; go.MinWidth = 260; AutomationProperties.SetName(go, "Prüfung beginnen");
        var info = V(T(S.TrialBest > 0 ? $"Diese Woche: Etage {S.TrialBest}" : "Diese Woche noch kein Versuch", 15, Txt, true), T($"Rekord: Etage {S.TrialRecord}. Versuche kosten nichts.", 13, Dim)); info.VerticalAlignment = VerticalAlignment.Center; info.Margin = new Thickness(18, 0, 0, 0);
        var foot = new Border { Background = B(0xD00C0A12), Padding = new Thickness(12, 9, 12, 11), Child = V(T(inside ? "Diese Gruppe ist gerade unterwegs" : $"Wer tritt an? {team.Count} von {slots}", 14, Txt, true), Pad(pick, 0, 0, 6), Pad(H(go, info), 0, 0, 11)) };
        var g = new DockPanel(); DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); g.Children.Add(head); g.Children.Add(foot); var mid = new Grid { ClipToBounds = true }; mid.Children.Add(Embers(700, 260, r.Color, 18)); show.Margin = new Thickness(0, 0, 0, 14); mid.Children.Add(show); g.Children.Add(mid);
        var left = new Plate { Child = g, Padding = new Thickness(7), Metal = C(r.Color), Fill = Vista(740, 690, r.Theme, null, 51 + Trials.Index(S.TrialWeek), .32) };
        var loot = V(T("Beute", 18, null, true), T("Jede Stufe gibt es einmal pro Woche. Unterwegs fällt keine Beute, hier zählt nur, wie weit ihr kommt.", 13, Dim, false, 1)); for (int i = 0; i < Trials.Steps.Length; i++) { bool got = S.TrialPaid > i; var q = Cols(9, (Px(66), T($"Etage {Trials.Steps[i]}", 14, got ? Good : Txt, true)), (Star(), T(Trials.Prize(S, i) + (got ? "  (erhalten)" : ""), 13, got ? Dim : Txt))); q.Margin = new Thickness(0, 6, 0, 0); loot.Children.Add(q); }
        loot.Children.Add(Pad(T($"Siegel: {S.Seals}. Jedes gibt allen für immer {Num(Trials.PerSeal)} % Angriff und Leben.", 13, Shine, true), 0, 0, 9));
        var act = Bonds.In(team).ToList(); var bd = V(T("Verbindungen", 18, null, true), T(act.Count == 0 ? "In dieser Gruppe passt niemand zusammen." : "Diese Paare helfen sich in deiner Gruppe:", 13, Dim, false, 1)); foreach (int i in act) bd.Children.Add(BondRow(i, true));
        var near = Enumerable.Range(0, Bonds.All.Length).Where(i => !act.Contains(i) && new[] { Bonds.All[i].A, Bonds.All[i].B }.All(c => Data.Classes[c].UnlockStage <= S.BestStage)).ToList(); if (near.Count > 0) { bd.Children.Add(T("Außerdem möglich:", 13, Dim, false, 9)); foreach (int i in near) bd.Children.Add(BondRow(i, false)); }
        var fair = V(T("Alle gleich stark", 18, null, true), T("Hier bekommt jeder Held das höchste Level der Gruppe und leiht sich die beste Ausrüstung. Auch von der Ersatzbank darf also jeder mit.", 13, Txt, false, 1));
        var side = V(Box(loot, 11), Pad(Box(fair, 11), 0, 0, 10), Pad(Box(bd, 11), 0, 0, 10)); return Cols(10, (Px(740), left), (Star(), Scroll(side)));
    }
}
