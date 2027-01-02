using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Die Startseite: das Heldenlager. Man klickt auf die Dinge selbst, nicht auf Menüpunkte.</summary>
sealed partial class Panel
{
    string _hot = "";
    static void Place(System.Windows.Controls.Canvas c, FrameworkElement e, double x, double y) { System.Windows.Controls.Canvas.SetLeft(e, x); System.Windows.Controls.Canvas.SetTop(e, y); c.Children.Add(e); }
    /// <summary>Unsichtbare Klickfläche über einem Ding in der Szene, Angaben in Kunst-Pixeln. Fährt man darüber, wird es dort heller.</summary>
    Button Hot(string key, string name, int x, int y, int w, int h, Action go, bool open, object? tip)
    {
        var b = new Button { Style = (Style)Resources["spot"], Width = w * 4, Height = h * 4, IsEnabled = open, ToolTip = tip }; ToolTipService.SetShowOnDisabled(b, true); ToolTipService.SetInitialShowDelay(b, 150); AutomationProperties.SetName(b, "Lager: " + name); b.Click += (_, _) => go(); void To(string k) { if (_hot == k) return; _hot = k; if (_tab == Ui.Camp) Scene.Camp(_wb, S, _clock, _hot); }
        b.MouseEnter += (_, _) => To(key); b.MouseLeave += (_, _) => To(""); b.GotKeyboardFocus += (_, _) => To(key); b.LostKeyboardFocus += (_, _) => To(""); Place(_field, b, x * 4, y * 4); return b;
    }
    /// <summary>Ein Ort mit Holzschild. lx, ly = Mitte und Oberkante des Schilds</summary>
    void Site(string name, int x, int y, int w, int h, int lx, int ly, params int[] pages)
    {
        bool open = pages.Any(p => Data.Open(S, Tabs[p])); int first = pages.FirstOrDefault(p => Data.Open(S, Tabs[p]), pages[0]); var here = _todo.Where(q => pages.Contains(q.Page)).ToList(); int n = here.Sum(q => q.N); var (sign, set) = Sign(name);
        string? tip = !open ? LockTip(pages) : string.Join("\n", (here.Count > 0 ? here.Select(q => "•  " + q.Text) : pages.Select(Ui.Hint)).Distinct()); var b = Hot(name, name, x, y, w, h, () => { if (first == 1) Sack(); else ShowTab(first); }, open, tip); b.MouseEnter += (_, _) => set(true); b.MouseLeave += (_, _) => set(false); b.GotKeyboardFocus += (_, _) => set(true); b.LostKeyboardFocus += (_, _) => set(false);
        sign.IsHitTestVisible = false; sign.Opacity = open ? 1 : .55; if (_hot == name) set(true); var e = Badge(sign, n); e.IsHitTestVisible = false; Place(_field, e, lx * 4 - sign.Width / 2, ly * 4);
    }
    FrameworkElement? CampPage()
    {
        Site("Schmiede", 4, 46, 94, 108, 52, 143, 12); Site("Sternwarte", 292, 32, 60, 96, 319, 117, 11); Site("Training", 128, 90, 48, 52, 148, 141, 7); Site("Abenteuer", 244, 94, 40, 66, 266, 150, 2, 3, 13, 14, 16); Site("Aufträge", 288, 129, 68, 68, 322, 186, 4, 17); Site("Beute", 24, 154, 58, 56, 42, 196, 1);
        if (S.ShopLeft > 0) Hot("Händler", "Händler", 214, 112, 30, 37, () => ShowTab(4), true, $"Fahrender Händler\nZieht in {Math.Max(1, (int)Math.Ceiling(S.ShopLeft / 60))} Minuten weiter. Klick zeigt seine Waren."); if (S.Pet >= 0) Hot("Tier", "Tier", 252, 172, 32, 32, () => ShowTab(6), true, $"{Data.Pets[S.Pet].Name}, Stufe {S.Pets[S.Pet]}\nKlick zeigt alle Tiere.");
        for (int i = S.Party.Count - 1; i >= 0; i--)
        {
            if (i >= Scene.Seats.Length) continue; int c = S.Party[i], n = TodoN(c); var (x, y, _) = Scene.Seats[i]; var h = S.Heroes[c]; string name = h.Path > 0 ? $"{Ways.Name(c, h.Path)} ({Data.Classes[c].Name})" : Data.Classes[c].Name; var mine = _todo.Where(t => t.Cls == c).Select(t => "•  " + t.Text[(t.Text.IndexOf(':') + 2)..]);
            Hot("Held" + i, Data.Classes[c].Name, x - 20, y - 54, 40, 56, () => { _hero = c; _sub = 6; _node = -1; ShowTab(0); }, true, $"{name}\nLevel {h.Level}" + string.Concat(mine.Select(t => "\n" + t))); if (n > 0) { var m = Badge(new Border { Width = 12, Height = 12 }, n); m.IsHitTestVisible = false; Place(_field, m, x * 4 + 8, (y - 50) * 4); }
        }
        Place(_field, Note(), 24, 82); return null;
    }
    /// <summary>Angepinnter Zettel: was gerade zu tun ist, sonst das nächste Ziel</summary>
    FrameworkElement Note()
    {
        using var _ = new Ui.Mode(true); var p = new StackPanel { Width = 312 }; p.Children.Add(T(_todo.Count > 0 ? "Jetzt möglich" : "Alles erledigt", 15, null, true)); const int max = 3;
        void Go(string text, string name, Action go) { var t = T(text, 14, Txt, true); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; var a = T("›", 14, Accent, true); DockPanel.SetDock(a, Dock.Right); var d = new DockPanel(); d.Children.Add(a); d.Children.Add(t); var b = new Button { Style = (Style)Resources["spot"], Content = d, ToolTip = text }; b.MouseEnter += (_, _) => t.Foreground = B(0xFFA8382E); b.MouseLeave += (_, _) => t.Foreground = B(0xFF3A2418); b.Click += (_, _) => go(); AutomationProperties.SetName(b, name); p.Children.Add(b); }
        foreach (var q in _todo.Take(max)) Go(q.Text, "Tun: " + q.Text, q.Go); if (_todo.Count > max) { var m = T($"und {_todo.Count - max} weitere", 12, Dim); m.ToolTip = string.Join("\n", _todo.Skip(max).Select(q => q.Text)); p.Children.Add(m); }
        if (_todo.Count < 3 && Guide.Now(S).FirstOrDefault(a => !Guide.Done(S, a)) is { } aim) Go($"Ziel: {aim.Text}" + (aim.Goal > 1 ? $" ({Fmt.N(Math.Min(aim.Goal, aim.Value(S)))}/{Fmt.N(aim.Goal)})" : ""), "Ziel", () => ShowTab(4)); if (_todo.Count < 2 && NextGoal() is { Length: > 0 } next) p.Children.Add(T(next, 12, Dim)); return new Plate { Child = p, Padding = new Thickness(16, 8, 14, 12), Unit = 4 };
    }
}
