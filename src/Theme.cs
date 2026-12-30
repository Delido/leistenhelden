using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Ein Bereich des Menüs mit eigener Landschaft. Pages = Nummern in Panel.Tabs</summary>
sealed record Area(string Name, string Hint, int Act, int[] Pages);

/// <summary>Farben des gerade gezeigten Bereichs</summary>
static class Ui
{
    /// <summary>Umschalt gedrückt? Die Tests setzen es fest, damit sie nicht die echte Tastatur mitlesen.</summary>
    public static bool? ShiftFixed; public static bool Shift => ShiftFixed ?? System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift);
    /// <summary>Ein Farbton für das ganze Menü. Bunt sind nur Dinge, bei denen Farbe etwas bedeutet: Seltenheit, Werte, Material.</summary>
    const uint Base = 0xFF2C2B4E, Gold = 0xFFFFC94A;
    public static readonly Area[] Areas =
    [
        new("Gruppe", "", 2, [0, 1]), new("Abenteuer", "", 0, [2, 3, 14, 13, 8]), new("Stärker werden", "", 3, [7, 11, 12, 6, 5]), new("Aufträge", "", 7, [4, 9]), new("Optionen", "", 1, [10]),
    ];
    /// <summary>Name und ein Satz je Seite, in der Reihenfolge von Panel.Tabs</summary>
    static readonly (string Name, string Hint)[] Pages =
    [
        ("Helden", "Wer kämpft, und wie? Wähle einen Helden aus der Reihe."), ("Ausrüstung", "Zieh ein Teil aus dem Beutel auf einen Platz, oder klick es an."), ("Weltkarte", "Wohin soll die Reise gehen?"), ("Dungeons", "Jeder Besuch kostet einen Schlüssel."),
        ("Ziele und Händler", "Hol dir Belohnungen ab und sieh nach, was der Händler dabeihat."), ("Ruhm", "Tausche Ruhm gegen Freischaltungen, die für immer bleiben."), ("Tiere", "Ein Tier begleitet euch und hilft der ganzen Gruppe."), ("Training", "Gib Gold aus und werde dauerhaft stärker."),
        ("Fokus", "Arbeite in Ruhe, deine Helden sind solange unterwegs."), ("Erfolge", "Jeder Erfolg gibt dauerhaft 1 % Angriff."), ("Optionen", "Stell das Spiel so ein, wie es dir passt."), ("Sterne", "Ein Himmel für alle Helden. Was hier leuchtet, bleibt für immer."),
        ("Schmiede", "Aus Material wird Ausrüstung, und einen Wert bestimmst du selbst."), ("Weltboss", "Ein Riese pro Tag. Gemeinsam bringt ihr ihn zu Fall."), ("Wochenprüfung", "Jede Woche eine neue Regel. Wer passt diesmal in die Gruppe?"),
    ];
    public static string Name(int page) => Pages[page].Name;
    public static void Show(int page) => Cur = Areas[Of(page)] with { Name = Pages[page].Name, Hint = Pages[page].Hint };
    public static Area Cur = Areas[0]; public static int Of(int page) => Array.FindIndex(Areas, a => a.Pages.Contains(page));
    static uint M(uint c, double t) => Sprites.Mix(Base, c, t);
    public const uint Ink = 0xFF0C0A12;
    public static uint Card => Base; public static uint Row => M(Ink, .38); public static uint Deep => M(Ink, .5); public static uint Pit => M(Ink, .72); public static uint Edge => M(0xFFFFFFFF, .14); public static uint Edge2 => M(0xFFFFFFFF, .26); public static uint Back => M(Ink, .8);
    public static uint Accent => Gold; public static uint Dim => M(0xFFFFFFFF, .62);
}

sealed partial class Panel
{
    static Brush Accent => B(Ui.Accent); static Brush Dim => B(Ui.Dim); static Brush Line => B(Ui.Edge2); static Brush OnLine => B(Ui.Accent); static Brush GoldText => B(Sprites.Mix(Ui.Accent, 0xFFFFFFFF, .35));
    static Brush OnFill => Grad(Sprites.Mix(Ui.Card, Ui.Accent, .5), Sprites.Mix(Ui.Card, Ui.Accent, .3));
    static readonly FontFamily Head = new("Segoe UI Black, Segoe UI");

    /// <summary>Tafel im Pixelstil: Stufenecken, helle Kante oben links, dunkle unten rechts. Metal färbt den Rahmen.</summary>
    sealed class Plate : Border
    {
        public Color? Metal; public bool Big; public Brush? Fill;
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 16 || h < 16) return; var ink = B(Ui.Ink); if (Big) { d.DrawRectangle(ink, null, new Rect(0, 0, w, h)); d.DrawRectangle(B(Ui.Back), null, new Rect(4, 4, w - 8, h - 8)); return; }
            const double q = 4; d.DrawRectangle(ink, null, new Rect(q, 0, w - 2 * q, h)); d.DrawRectangle(ink, null, new Rect(0, q, w, h - 2 * q)); d.DrawRectangle(Fill ?? Grad(Sprites.Mix(Ui.Card, 0xFFFFFFFF, .05), Ui.Card, Sprites.Mix(Ui.Card, Ui.Ink, .22)), null, new Rect(q, q, w - 2 * q, h - 2 * q));
            var hi = Metal is { } m ? new SolidColorBrush(m) : B(Fill != null ? 0x60FFFFFF : Ui.Edge2); var lo = Metal is { } n ? new SolidColorBrush(Color.FromArgb(255, (byte)(n.R * .5), (byte)(n.G * .5), (byte)(n.B * .5))) : B(Fill != null ? 0x70000000 : Sprites.Mix(Ui.Card, Ui.Ink, .5)); const double e = 3;
            d.DrawRectangle(lo, null, new Rect(q, h - q - e, w - 2 * q, e)); d.DrawRectangle(lo, null, new Rect(w - q - e, q, e, h - 2 * q)); d.DrawRectangle(hi, null, new Rect(q, q, w - 2 * q - e, e)); d.DrawRectangle(hi, null, new Rect(q, q, e, h - 2 * q - e));
        }
    }

    // ---------- Rahmen: Bereiche links, Kopfbild oben ----------
    readonly Border _nav = new() { Width = 188, Background = B(Ui.Ink), Padding = new Thickness(10, 14, 10, 10) }; readonly ContentControl _head = new() { Focusable = false }; readonly TextBlock[] _purse = new TextBlock[4];
    readonly int[] _last = new int[5];   // zuletzt offene Seite je Bereich
    void Shell()
    {
        int at = Ui.Of(_tab); _last[at] = _tab; var dock = new DockPanel { LastChildFill = false };
        for (int i = 0; i < Ui.Areas.Length; i++)
        {
            var a = Ui.Areas[i]; bool on = i == at, open = a.Pages.Any(p => Data.Open(S, Tabs[p])), small = i == 4; var here = _todo.Where(q => q.N > 0 && a.Pages.Contains(q.Page)).ToList(); int first = a.Pages.FirstOrDefault(p => Data.Open(S, Tabs[p]), a.Pages[0]); if (_last[i] > 0 && Data.Open(S, Tabs[_last[i]])) first = _last[i];
            FrameworkElement pic = i switch { 0 => Bust(S.Party[0], S.Heroes[S.Party[0]].Look, 3), 1 => Pic(Sprites.Misc("sign"), 3), 2 => Pic(Sprites.Small(StarBig, 0xFFFFE27A), 5), 3 => Pic(Sprites.Misc("board"), 2), _ => Pic(Sprites.Misc("gear"), 2) };
            var box = new Border { Width = small ? 34 : 54, Child = pic }; var t = new TextBlock { Text = a.Name, FontFamily = Body, FontSize = small ? 14 : 16, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, MaxWidth = 96, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), Foreground = on ? B(0xFF1A1208) : Txt };
            var b = Btn(H(box, t), () => ShowTab(first), false, open); b.Height = small ? 44 : 92; b.Width = 168; b.Padding = new Thickness(4, 0, 2, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Background = on ? Grad(Sprites.Mix(Ui.Accent, 0xFFFFFFFF, .2), Ui.Accent, Sprites.Mix(Ui.Accent, Ui.Card, .3)) : Grad(Sprites.Mix(Ui.Card, 0xFFFFFFFF, .06), Sprites.Mix(Ui.Card, Ui.Ink, .25)); AutomationProperties.SetName(b, a.Name);
            if (!open && Data.Features.Where(f => a.Pages.Any(p => Tabs[p] == f.Tab)).OrderBy(f => f.Stage).FirstOrDefault() is { Tab: not null } lf) { b.ToolTip = $"Ab Stufe {Data.StageName(lf.Stage)}: {lf.Hint}"; ToolTipService.SetShowOnDisabled(b, true); }
            var cell = new Grid { Margin = new Thickness(0, 0, 0, 10) }; cell.Children.Add(open ? Badge(b, here.Sum(q => q.N)) : b); if (open) b.ToolTip = here.Count > 0 ? "Hier wartet:\n" + string.Join("\n", here.Select(q => "•  " + q.Text)) : small ? null : string.Join(", ", a.Pages.Select(Ui.Name));
            DockPanel.SetDock(cell, small ? Dock.Bottom : Dock.Top); dock.Children.Add(cell);
        }
        _nav.Child = dock; var cur = Ui.Cur;
        // Kopfbild mit Name, einem Satz und lebenden Figuren
        var figs = H(); figs.VerticalAlignment = VerticalAlignment.Bottom; figs.HorizontalAlignment = HorizontalAlignment.Left; figs.Margin = new Thickness(560, 0, 0, 3); void Fig(Func<int, Sprite> f, double k) { var p = Pic(f(0), k); p.VerticalAlignment = VerticalAlignment.Bottom; p.Margin = new Thickness(0, 0, at is 0 or 4 ? -36 : 6, 0); int off = figs.Children.Count * 3; _anim.Add(n => p.Source = Bmp(f((n + off) % 8), (int)k)); figs.Children.Add(p); }
        void Beast(string n, double hue) => Fig(f => Sprites.Mob(n, hue, .6, .5, f), 2);
        switch (at)
        {
            case 1: var act = Data.Acts[S.Stage % 80 / 10]; foreach (var m in new[] { act.Mobs[0], act.Mobs[4], act.Mobs[8] }) Fig(f => Sprites.Low(Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, f), 29, 7), 2); break;
            case 2: if (S.Pet >= 0) { var q = Data.Pets[S.Pet]; Fig(f => Sprites.Mob(q.Sprite, q.Hue, q.Sat, q.Light, f), 2); } Beast("schmied", 0); Beast("schrein", 275); break;
            case 3: Beast("haendler", 0); break;
            default: foreach (int c in S.Party.AsEnumerable().Reverse()) { int k = c; Fig(f => Sprites.Low(Sprites.Hero(k, f, S.Heroes[k].Look, S.Heroes[k].Gear[0]?.Mat ?? 1), 29, 5), 2); } break;
        }
        var title = V(new TextBlock { Text = cur.Name, FontFamily = Head, FontSize = 25, Foreground = GoldText, Margin = new Thickness(0, -4, 0, 0) }, new TextBlock { Text = cur.Hint, FontFamily = Body, FontSize = 14, Foreground = Txt }); title.Margin = new Thickness(18, 0, 0, 0); title.VerticalAlignment = VerticalAlignment.Center;
        var purse = H(); (Sprite s, double k)[] ic = [(Sprites.Misc("coin"), 3), (Sprites.Misc("dust"), 1.5), (Sprites.Small("...1....|...1....|..111...|1111111.|.11111..|..111...|.11.11..|.1...1..", 0xFFFFE27A), 2), (Sprites.GemIcon(3), 1.5)]; string[] tip = ["Gold: für Training und Händler", "Staub: zum Würfeln und Veredeln", "Ruhm: für dauerhafte Freischaltungen", "Kerne aus Neustarts"];
        for (int i = 0; i < 4; i++) { if (i == 2 && !Data.Open(S, "Ruhm") || i == 3 && S.Kernels <= 0) { _purse[i] = new TextBlock(); continue; } var x = _purse[i] = new TextBlock { FontFamily = Body, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = Txt, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) }; var c = H(Pic(ic[i].s, ic[i].k), x); c.Margin = new Thickness(i > 0 ? 16 : 0, 0, 0, 0); c.ToolTip = tip[i]; c.Background = Brushes.Transparent; purse.Children.Add(c); }
        var close = Btn("✕", Hide); close.Width = close.Height = 40; close.Padding = new Thickness(0); close.Margin = new Thickness(12, 0, 0, 0); AutomationProperties.SetName(close, "Schließen"); var right = H(new Border { Child = purse, Background = B(0xD00C0A12), Padding = new Thickness(14, 0, 14, 0), Height = 40 }, close); right.HorizontalAlignment = HorizontalAlignment.Right; right.VerticalAlignment = VerticalAlignment.Top; right.Margin = new Thickness(0, 5, 6, 0);
        var gr = new Grid { Background = new LinearGradientBrush(C(0xD0000000 | Ui.Card & 0xFFFFFF), C(0x10000000 | Ui.Card & 0xFFFFFF), 0) }; gr.Children.Add(figs); gr.Children.Add(title); gr.Children.Add(right); var ban = new Plate { Child = gr, Height = 72, Padding = new Thickness(7), Fill = Vista(1208, 72, cur.Act, null, 5 + at, .18) }; ban.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) Drag(); };
        var head = V(ban); if (cur.Pages.Length > 1)
        {
            var subs = H(); subs.Margin = new Thickness(0, 8, 0, 0); foreach (int p in cur.Pages) { int k = p; bool op = Data.Open(S, Tabs[p]); var b = Btn(Ui.Name(p), () => ShowTab(k), _tab == p, op); b.FontSize = 15; b.FontWeight = FontWeights.SemiBold; b.Padding = new Thickness(18, 4, 18, 5); b.Margin = new Thickness(0, 0, 8, 0); AutomationProperties.SetName(b, "Seite: " + Ui.Name(p)); if (!op && Array.Find(Data.Features, f => f.Tab == Tabs[k]) is { Tab: not null } lf) { b.ToolTip = $"Ab Stufe {Data.StageName(lf.Stage)}: {lf.Hint}"; ToolTipService.SetShowOnDisabled(b, true); } subs.Children.Add(Badge(b, _todo.Where(q => q.Page == p).Sum(q => q.N))); }
            head.Children.Add(subs);
        }
        _head.Content = head; Money();
    }
    void Money() { if (_purse[0] == null) return; _purse[0].Text = Fmt.N(S.Gold); _purse[1].Text = Fmt.N(S.Dust); _purse[2].Text = Fmt.N(S.Fame); _purse[3].Text = Fmt.N(S.Kernels); }

    /// <summary>Ein Wert mit farbigem Symbol</summary>
    static FrameworkElement StatBit(Stat st, uint col, string val, string name)
    {
        var tx = V(new TextBlock { Text = val, FontFamily = Body, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = Txt }, new TextBlock { Text = name, FontFamily = Body, FontSize = 12.5, Foreground = Dim, Margin = new Thickness(0, -2, 0, 0) }); tx.Margin = new Thickness(9, 0, 0, 0); tx.VerticalAlignment = VerticalAlignment.Center;
        var p = H(new Border { Child = Pic(Tree.StatIcon(st, col), 3), Width = 38, Height = 38, Background = B(Sprites.Mix(Ui.Ink, col, .22)) }, tx); p.Margin = new Thickness(0, 0, 0, 7); return p;
    }
}
