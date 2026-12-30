using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Ein Bereich des Menüs mit eigener Farbwelt und Landschaft. Pages = Nummern in Panel.Tabs</summary>
sealed record Area(string Name, string Hint, uint Base, uint Accent, int Act, int[] Pages);

/// <summary>Farben des gerade gezeigten Bereichs</summary>
static class Ui
{
    /// <summary>Umschalt gedrückt? Die Tests setzen es fest, damit sie nicht die echte Tastatur mitlesen.</summary>
    public static bool? ShiftFixed; public static bool Shift => ShiftFixed ?? System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift);
    public static readonly Area[] Areas =
    [
        new("Helden", "Wer kämpft, und wie? Wähle einen Helden aus der Reihe.", 0xFF2E2A5C, 0xFFFFC94A, 2, [0]),
        new("Ausrüstung", "Zieh ein Teil aus dem Beutel auf einen Platz, oder klick es an.", 0xFF4D3020, 0xFFFFA04A, 3, [1]),
        new("Abenteuer", "Wohin soll die Reise gehen?", 0xFF1E4636, 0xFF92E062, 0, [2, 3, 13]),
        new("Aufträge", "Ziele, Aufträge und der Händler. Hol dir deine Belohnungen ab.", 0xFF55233A, 0xFFFF7F8C, 7, [4]),
        new("Lager", "Hier macht ihr euch dauerhaft stärker.", 0xFF173E58, 0xFF63D4F4, 4, [7, 12, 6, 5, 8, 9]),
        new("Optionen", "Stell das Spiel so ein, wie es dir passt.", 0xFF343742, 0xFFD0D6E4, 1, [10]),
        new("Sterne", "Ein Himmel für alle Helden. Was hier leuchtet, bleibt für immer.", 0xFF1C2058, 0xFF9FB4FF, 7, [11]),
    ];
    /// <summary>Seiten, die innerhalb ihres Bereichs eine eigene Stimmung haben</summary>
    static readonly Dictionary<int, (string Hint, uint Base, uint Accent, int Act)> Pages = new()
    {
        [3] = ("Jeder Besuch kostet einen Schlüssel.", 0xFF3A2C52, 0xFFC79BFF, 2), [7] = ("Gib Gold aus und werde dauerhaft stärker.", 0xFF173E58, 0xFF63D4F4, 4), [13] = ("Ein Riese pro Tag. Gemeinsam bringt ihr ihn zu Fall.", 0xFF4A1E2E, 0xFFFF8A60, 7), [12] = ("Aus Material wird Ausrüstung, und einen Wert bestimmst du selbst.", 0xFF4A2A22, 0xFFFFA850, 3), [6] = ("Ein Tier begleitet euch und hilft der ganzen Gruppe.", 0xFF1F4A44, 0xFF6FE8B8, 6),
        [5] = ("Tausche Ruhm gegen Freischaltungen, die für immer bleiben.", 0xFF54401C, 0xFFFFD75E, 3), [8] = ("Arbeite in Ruhe, deine Helden sind solange unterwegs.", 0xFF43265A, 0xFFE79BFF, 7), [9] = ("Jeder Erfolg gibt dauerhaft 1 % Angriff.", 0xFF4F2B2B, 0xFFFFA878, 3),
    };
    public static void Show(int page) { var a = Areas[Of(page)]; Cur = Pages.TryGetValue(page, out var p) ? a with { Hint = p.Hint, Base = p.Base, Accent = p.Accent, Act = p.Act } : a; }
    public static Area Cur = Areas[0]; public static int Of(int page) => Array.FindIndex(Areas, a => a.Pages.Contains(page));
    static uint M(uint c, double t) => Sprites.Mix(Cur.Base, c, t);
    public const uint Ink = 0xFF0C0A12;
    public static uint Card => Cur.Base; public static uint Row => M(Ink, .38); public static uint Deep => M(Ink, .5); public static uint Pit => M(Ink, .72); public static uint Edge => M(0xFFFFFFFF, .14); public static uint Edge2 => M(0xFFFFFFFF, .26); public static uint Back => M(Ink, .8);
    public static uint Accent => Cur.Accent; public static uint Dim => M(0xFFFFFFFF, .62);
}

sealed partial class Panel
{
    static Brush Accent => B(Ui.Accent); static Brush Dim => B(Ui.Dim); static Brush Line => B(Ui.Edge2); static Brush OnLine => B(Ui.Accent); static Brush GoldText => B(Sprites.Mix(Ui.Accent, 0xFFFFFFFF, .35));
    static Brush OnFill => Grad(Sprites.Mix(Ui.Cur.Base, Ui.Accent, .5), Sprites.Mix(Ui.Cur.Base, Ui.Accent, .3));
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
    void Shell()
    {
        int at = Ui.Of(_tab); var dock = new DockPanel { LastChildFill = false };
        foreach (int i in new[] { 0, 1, 6, 2, 3, 4, 5 })
        {
            var a = Ui.Areas[i]; bool on = i == at, open = a.Pages.Any(p => Data.Open(S, Tabs[p])), small = i == 5; int first = a.Pages.FirstOrDefault(p => Data.Open(S, Tabs[p]), a.Pages[0]), n = _todo.Where(q => q.Area == i).Sum(q => q.N);
            FrameworkElement pic = i switch { 0 => Bust(S.Party[0], S.Heroes[S.Party[0]].Look, 3), 1 => Pic(Sprites.Icon(10, 2, 0, 3), 2), 2 => Pic(Sprites.Misc("sign"), 3), 3 => Pic(Sprites.Misc("board"), 2), 4 => Pic(Sprites.Misc("tent"), 2), 6 => Pic(Sprites.Small(StarBig, 0xFFFFE27A), 5), _ => Pic(Sprites.Misc("gear"), 2) };
            var box = new Border { Width = small ? 34 : 54, Child = pic }; var t = new TextBlock { Text = a.Name, FontFamily = Body, FontSize = small ? 14 : 15, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), Foreground = on ? B(0xFF1A1208) : Txt };
            var b = Btn(H(box, t), () => ShowTab(first), false, open); b.Height = small ? 44 : 78; b.Width = 168; b.Padding = new Thickness(4, 0, 2, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Background = on ? Grad(Sprites.Mix(a.Accent, 0xFFFFFFFF, .2), a.Accent, Sprites.Mix(a.Accent, a.Base, .3)) : Grad(Sprites.Mix(a.Base, a.Accent, .22), Sprites.Mix(a.Base, a.Accent, .05)); AutomationProperties.SetName(b, a.Name);
            if (!open && Data.Features.Where(f => a.Pages.Any(p => Tabs[p] == f.Tab)).OrderBy(f => f.Stage).FirstOrDefault() is { Tab: not null } lf) { b.ToolTip = $"Ab Stufe {Data.StageName(lf.Stage)}: {lf.Hint}"; ToolTipService.SetShowOnDisabled(b, true); }
            var cell = new Grid { Margin = new Thickness(0, 0, 0, 9) }; cell.Children.Add(open ? Badge(b, n) : b); if (n > 0 && open) b.ToolTip = "Hier wartet:\n" + string.Join("\n", _todo.Where(q => q.Area == i && q.N > 0).Select(q => "•  " + q.Text));
            DockPanel.SetDock(cell, small ? Dock.Bottom : Dock.Top); dock.Children.Add(cell);
        }
        var pb = PartyBox(); DockPanel.SetDock(pb, Dock.Top); dock.Children.Add(pb); _nav.Child = dock; var cur = Ui.Cur;
        // Kopfbild mit Name, einem Satz und lebenden Figuren
        var figs = H(); figs.VerticalAlignment = VerticalAlignment.Bottom; figs.HorizontalAlignment = HorizontalAlignment.Left; figs.Margin = new Thickness(520, 0, 0, 7); void Fig(Func<int, Sprite> f, double k) { var p = Pic(f(0), k); p.VerticalAlignment = VerticalAlignment.Bottom; p.Margin = new Thickness(0, 0, 6, 0); int off = figs.Children.Count * 3; _anim.Add(n => p.Source = Bmp(f((n + off) % 8), (int)k)); figs.Children.Add(p); }
        switch (at) { case 0 or 5: foreach (int c in S.Party.AsEnumerable().Reverse()) { int k = c; Fig(f => Sprites.Hero(k, f, S.Heroes[k].Look, S.Heroes[k].Gear[0]?.Mat ?? 1), 2); } break; case 1: Fig(_ => Sprites.Misc("chest"), 2); Fig(f => Sprites.Mob("schmied", 0, .6, .5, f), 2); break; case 2: var act = Data.Acts[S.Stage % 80 / 10]; foreach (var m in new[] { act.Mobs[0], act.Mobs[4], act.Mobs[8] }) Fig(f => Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, f), 2); break; case 3: Fig(_ => Sprites.Misc("board"), 3); Fig(f => Sprites.Mob("haendler", 0, .6, .5, f), 2); break; case 4: Fig(_ => Sprites.Misc("tent"), 2); if (S.Pet >= 0) { var q = Data.Pets[S.Pet]; Fig(f => Sprites.Mob(q.Sprite, q.Hue, q.Sat, q.Light, f), 2); } Fig(f => Sprites.Mob("schrein", 275, .6, .5, f), 2); break; case 6: foreach (uint sc in new[] { 0xFFFF9AC0u, 0xFFFFE27Au, 0xFF7DE8F2u }) { int o = figs.Children.Count; Fig(f => Sprites.Small(StarBig, Sprites.Mix(sc, 0xFFFFFFFF, (f + o * 3) % 8 < 2 ? .7 : 0)), 5); } break; }
        var title = V(new TextBlock { Text = cur.Name, FontFamily = Head, FontSize = 30, Foreground = GoldText, Margin = new Thickness(0, -4, 0, 0) }, new TextBlock { Text = cur.Hint, FontFamily = Body, FontSize = 15, Foreground = Txt }); title.Margin = new Thickness(18, 0, 0, 0); title.VerticalAlignment = VerticalAlignment.Center;
        var purse = H(); (Sprite s, double k)[] ic = [(Sprites.Misc("coin"), 3), (Sprites.Misc("dust"), 1.5), (Sprites.Small("...1....|...1....|..111...|1111111.|.11111..|..111...|.11.11..|.1...1..", 0xFFFFE27A), 2), (Sprites.GemIcon(3), 1.5)]; string[] tip = ["Gold: für Training und Händler", "Staub: zum Würfeln und Veredeln", "Ruhm: für dauerhafte Freischaltungen", "Kerne aus Neustarts"];
        for (int i = 0; i < 4; i++) { if (i == 2 && !Data.Open(S, "Ruhm") || i == 3 && S.Kernels <= 0) { _purse[i] = new TextBlock(); continue; } var x = _purse[i] = new TextBlock { FontFamily = Body, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = Txt, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) }; var c = H(Pic(ic[i].s, ic[i].k), x); c.Margin = new Thickness(i > 0 ? 16 : 0, 0, 0, 0); c.ToolTip = tip[i]; c.Background = Brushes.Transparent; purse.Children.Add(c); }
        var close = Btn("✕", Hide); close.Width = close.Height = 40; close.Padding = new Thickness(0); close.Margin = new Thickness(12, 0, 0, 0); AutomationProperties.SetName(close, "Schließen"); var right = H(new Border { Child = purse, Background = B(0xD00C0A12), Padding = new Thickness(14, 0, 14, 0), Height = 40 }, close); right.HorizontalAlignment = HorizontalAlignment.Right; right.VerticalAlignment = VerticalAlignment.Top; right.Margin = new Thickness(0, 5, 6, 0);
        var gr = new Grid { Background = new LinearGradientBrush(C(0xD0000000 | Ui.Card & 0xFFFFFF), C(0x10000000 | Ui.Card & 0xFFFFFF), 0) }; gr.Children.Add(figs); gr.Children.Add(title); gr.Children.Add(right); var ban = new Plate { Child = gr, Height = 100, Padding = new Thickness(7), Fill = Vista(1208, 100, cur.Act, null, 5 + at, .18) }; ban.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) Drag(); };
        var head = V(ban); if (cur.Pages.Length > 1)
        {
            var subs = H(); subs.Margin = new Thickness(0, 10, 0, 0); foreach (int p in cur.Pages) { int k = p; bool op = Data.Open(S, Tabs[p]); var b = Btn(p == 2 ? "Weltkarte" : p == 9 ? "Erfolge" : Tabs[p], () => ShowTab(k), _tab == p, op); b.FontSize = 15; b.FontWeight = FontWeights.SemiBold; b.Padding = new Thickness(18, 6, 18, 7); b.Margin = new Thickness(0, 0, 8, 0); if (!op && Array.Find(Data.Features, f => f.Tab == Tabs[k]) is { Tab: not null } lf) { b.ToolTip = $"Ab Stufe {Data.StageName(lf.Stage)}: {lf.Hint}"; ToolTipService.SetShowOnDisabled(b, true); } subs.Children.Add(Badge(b, _todo.Where(q => q.Page == p).Sum(q => q.N))); }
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
