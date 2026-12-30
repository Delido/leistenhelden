using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Was die Helden geschafft haben, während das Spiel aus war</summary>
sealed record Welcome(TimeSpan Away, double Gold, double Dust, int Keys, List<Item> Loot, List<(int Cls, int From, int To)> Levels, bool Full);

sealed partial class Game
{
    /// <summary>Anteil von Gold und Erfahrung, der ohne das Spiel weiterläuft, und wie viele Level das je Pause höchstens bringt</summary>
    public const double AwayShare = .25; public const int AwayLevels = 2;
    public Welcome? Offline()
    {
        double max = (S.Has("offline") ? 24 : 12) * 3600, gone = (DateTime.UtcNow - S.LastSeen).TotalSeconds, sec = Math.Min(max, gone); if (sec < 120 || S.GoldRate <= 0) return null;
        double g = S.GoldRate * sec * AwayShare, x = S.XpRate * sec * AwayShare, dust = sec / 60 * (1 + S.Stage * .1) * .3; AddGold(g); _goldAcc = 0; var levels = new List<(int, int, int)>();
        foreach (int c in S.Party) { var h = S.Heroes[c]; int from = h.Level; double cap = -h.Xp - 1; for (int i = 0; i <= AwayLevels; i++) cap += XpNeed(from + i); GiveXp(h, Math.Min(x, cap)); levels.Add((c, from, h.Level)); }
        var loot = new List<Item>(); int n = (int)Math.Min(20, sec / 900), keys = S.Keys; for (int i = 0; i < n; i++) { var it = RollItem(S.Stage, 1.2, 0); loot.Add(it); Receive(it); } if (S.FocusLeft > 0) { S.FocusLeft = 0; S.FocusMinutes = 0; }
        if (Data.Open(S, "Dungeons")) S.Keys = Math.Max(S.Keys, Math.Min(S.KeyMax, S.Keys + (int)(sec / 1800)));
        S.Dust += dust; Changed(); return new(TimeSpan.FromSeconds(gone), g, dust, S.Keys - keys, loot, levels, gone > max);
    }
}

sealed partial class Panel
{
    static string Span(TimeSpan t) => t.TotalMinutes < 60 ? $"{t.TotalMinutes:0} Minuten" : t.TotalHours < 48 ? $"{(int)t.TotalHours} Std. {t.Minutes} Min." : $"{(int)t.TotalDays} Tage";
    /// <summary>Die Karte, die beim Wiederkommen über der Leiste erscheint</summary>
    public FrameworkElement WelcomeCard(Welcome w, Action close, Action look)
    {
        Ui.Paper = false; Ui.Show(Ui.Camp); var p = new StackPanel { Width = 440 }; p.Children.Add(new TextBlock { Text = "Willkommen zurück!", FontFamily = Head, FontSize = 38, Foreground = GoldText });
        p.Children.Add(T($"Du warst {Span(w.Away)} weg. Deine Helden haben weitergekämpft.", 14, Txt)); if (w.Full) p.Children.Add(T($"Gezählt haben die ersten {(S.Has("offline") ? 24 : 12)} Stunden.", 12, Dim));
        var team = new UniformRow(); foreach (var (c, from, to) in w.Levels) { var t = V(Center(T(Data.Classes[c].Name, 12, Txt, true)), Center(T(to > from ? $"Level {from} → {to}" : $"Level {to}", 13, to > from ? Good : Dim, to > from))); var f = Face(c, 3, 54, 15); f.HorizontalAlignment = HorizontalAlignment.Center; team.Children.Add(V(f, t)); } team.Margin = new Thickness(0, 14, 0, 12); p.Children.Add(team);
        var got = new WrapPanel(); void Got(Sprite s, double k, string val, string name) { var t = V(T(val, 17, Txt, true), T(name, 12, Dim)); t.Margin = new Thickness(8, 0, 0, 0); var b = new Border { Child = H(Pic(s, k), t), Background = B(Ui.Row), Padding = new Thickness(10, 6, 14, 7), Margin = new Thickness(0, 0, 7, 7) }; got.Children.Add(b); }
        Got(Sprites.Misc("coin"), 3, "+" + Fmt.N(w.Gold), "Gold"); Got(Sprites.Misc("dust"), 1.5, "+" + Fmt.N(w.Dust), "Staub"); if (w.Keys > 0) Got(Sprites.Misc("key"), 2, "+" + w.Keys, "Schlüssel"); p.Children.Add(got);
        if (w.Loot.Count > 0) { p.Children.Add(T(w.Loot.Count == 1 ? "1 Teil gefunden" : $"{w.Loot.Count} Teile gefunden", 14, Txt, true, 5)); var bag = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) }; foreach (var i in w.Loot.OrderByDescending(i => i.Rarity).ThenByDescending(i => i.Level).Take(6)) { var t = Tile(i, i.Slot, i.Cls, look, false, 56); t.ToolTip = $"{Data.ItemName(i)} ({Data.Rarities[i.Rarity]})"; t.Margin = new Thickness(0, 0, 6, 0); bag.Children.Add(t); } p.Children.Add(bag); }
        var ok = Btn("Weiter", close, true); ok.Height = 42; ok.FontSize = Pt(16); ok.MinWidth = 150; AutomationProperties.SetName(ok, "Weiter"); var see = Btn("Beute ansehen", look); see.Height = 42; see.Margin = new Thickness(10, 0, 0, 0); var row = w.Loot.Count > 0 ? H(ok, see) : H(ok); row.Margin = new Thickness(0, 16, 0, 0); p.Children.Add(row);
        var plate = new Plate { Child = p, Padding = new Thickness(28, 20, 28, 26) }; TextElement.SetForeground(plate, Txt); TextElement.SetFontFamily(plate, Body); plate.Resources = Resources; return plate;
    }
    /// <summary>Gleich breite Spalten nebeneinander</summary>
    sealed class UniformRow : System.Windows.Controls.Primitives.UniformGrid { public UniformRow() => Rows = 1; }
    Window? _greeting;
    /// <summary>Zeigt die Karte über der Leiste, ohne dem Nutzer den Fokus zu nehmen</summary>
    public void Greet(Welcome w)
    {
        _greeting?.Close(); var win = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, SizeToContent = SizeToContent.WidthAndHeight, Background = B(Ui.Ink), Title = "Leistenhelden: Willkommen zurück", UseLayoutRounding = true, WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000 }; TextOptions.SetTextFormattingMode(win, TextFormattingMode.Display);
        win.Content = WelcomeCard(w, win.Close, () => { win.Close(); _filter = -1; _tab = 1; Open(); }); win.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) win.Close(); }; win.Closed += (_, _) => _greeting = null; _greeting = win; win.Show();
        var h = new WindowInteropHelper(win).Handle; var t = G.T; Native.GetWindowRect(h, out var r); int x = Math.Clamp(t.HudX + t.HudW / 2 - r.W / 2, 12, Math.Max(12, t.Width - r.W - 12));
        Native.SetWindowPos(h, IntPtr.Zero, t.Left + x, t.Top + t.BarTop - 24 * t.Scale - r.H, 0, 0, Native.NOSIZE | Native.NOACTIVATE | 4);
    }
}
