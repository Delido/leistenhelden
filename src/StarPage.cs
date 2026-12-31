using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shapes = System.Windows.Shapes;

namespace Leistenhelden;

/// <summary>Die Sternenkarte: zwölf Sternbilder am Nachthimmel, für die ganze Gruppe</summary>
sealed partial class Panel
{
    static ImageBrush? _sky; const int SkyW = 896, SkyH = 730;
    const string StarBig = "...11...|...11...|.111111.|11wwww11|11wwww11|.111111.|...11...|...11...", StarSmall = "........|...1....|...1....|.11w11..|...1....|...1....|........|........";
    static ImageBrush Sky()
    {
        if (_sky != null) return _sky; int w = SkyW / 4, h = SkyH / 4; var px = new uint[w * h]; var r = new Random(11);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            double band = Math.Exp(-Math.Pow((y - h * .62 + (x - w * .5) * .42 + Math.Sin(x * .09) * 7) / 26, 2)), f = (double)y / h; int q = (x + y) % 2; double n = r.NextDouble();
            uint c = Sprites.Mix(0xFF0A0C26, 0xFF1C1A4E, Math.Round(f * 9 + q * .5) / 9); c = Sprites.Mix(c, 0xFF5A3A8E, Math.Round(band * 5 + q * .5) / 5 * .42); if (n < .006 + band * .02) c = Sprites.Mix(c, n < .003 ? 0xFFFFFFFF : 0xFFB8C8FF, .35 + r.NextDouble() * .4); px[y * w + x] = c;
        }
        var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, px, w * 4); b.Freeze(); _sky = new ImageBrush(b) { Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(_sky, BitmapScalingMode.NearestNeighbor); return _sky;
    }
    static readonly string[] SkyNames = ["Unterer Himmel", "Mittlerer Himmel", "Hoher Himmel"]; int _skyPage;
    static Point CellAt(int sign) => new(sign % 2 * 448, 56 + sign % 4 / 2 * 336);
    static Point StarAt(int n)
    {
        if (n == Stars.Pole) return new(SkyW / 2, 326); var c = CellAt(n / Stars.Per); var p = Stars.Signs[n / Stars.Per].Points.Split(' ')[n % Stars.Per].Split(','); return new(c.X + 66 + double.Parse(p[0]) * 3.3, c.Y + 22 + double.Parse(p[1]) * 2.7);
    }
    /// <summary>Erklärung direkt am Mauszeiger</summary>
    static ToolTip Hint(string name, string kind, uint col, string rank, params (string Text, Brush? Color)[] lines)
    {
        using var _ = new Ui.Mode(false, true); var p = V(T(name, 18, B(Sprites.Mix(col, 0xFFFFFFFF, .35)), true), T(kind, 12, B(0xFFA8A4BC))); foreach (var (s, c) in lines) if (s != "") p.Children.Add(T(s, 14, c ?? Txt, false, 7)); if (rank != "") p.Children.Add(T(rank, 13, B(0xFFFFE27A), true, 7)); p.MaxWidth = 440;
        return new ToolTip { Content = p, BorderBrush = B(col), Placement = System.Windows.Controls.Primitives.PlacementMode.Right, HorizontalOffset = 10, HasDropShadow = false };
    }
    static void SetHint(Button b, ToolTip t) { b.ToolTip = t; ToolTipService.SetInitialShowDelay(b, 0); ToolTipService.SetBetweenShowDelay(b, 0); ToolTipService.SetShowDuration(b, 60000); }
    public void Turn(int page) { _skyPage = Math.Clamp(page, 0, 2); }
    FrameworkElement StarPage()
    {
        var cv = new System.Windows.Controls.Canvas { Width = SkyW, Height = SkyH, ClipToBounds = true, Background = Brushes.Transparent }; var t = S.Stars; int row = _skyPage; bool open = Stars.RowOpen(t, row); int below = t.Take(row * 36).Sum();
        void Put(FrameworkElement e, double x, double y) { System.Windows.Controls.Canvas.SetLeft(e, x); System.Windows.Controls.Canvas.SetTop(e, y); cv.Children.Add(e); }
        void Seg(int q, int z, uint col) { var u = StarAt(q); var v = StarAt(z); bool on = t[q] > 0 && t[z] > 0; cv.Children.Add(new Shapes.Line { X1 = u.X, Y1 = u.Y, X2 = v.X, Y2 = v.Y, Stroke = B(on ? 0xE0000000u | Sprites.Mix(col, 0xFFFFFFFF, .3) & 0xFFFFFFu : open ? 0x70B8C8FFu : 0x38B8C8FFu), StrokeThickness = on ? 4 : 3, StrokeDashArray = on ? null : new DoubleCollection([2, 2]), IsHitTestVisible = false }); }
        for (int s = row * 4; s < row * 4 + 4; s++)
        {
            var g = Stars.Signs[s]; int at = s * Stars.Per, done = Stars.Done(S, s); bool full = t[at + 8] > 0; var c = CellAt(s);
            if (done > 0) Put(new Shapes.Ellipse { Width = 420, Height = 420, Fill = new RadialGradientBrush(C((uint)(full ? 110 : 20 + done * 2) << 24 | g.Color & 0xFFFFFF), Colors.Transparent), IsHitTestVisible = false }, c.X + 14, c.Y - 60);
            for (int i = 1; i < 8; i++) Seg(Stars.Parent(at + i), at + i, g.Color); if (s != 6) Seg(at + 7, at + 8, g.Color);
            var (q1, q2) = s switch { 1 or 2 or 4 => (6, 7), 3 or 5 or 6 or 7 or 9 => (6, 8), 8 => (3, 8), _ => (7, 8) }; Seg(at + q1, at + q2, g.Color); if (s == 6) Seg(at + 5, at + 6, g.Color);
            var name = T(g.Name, 18, full ? B(0xFFFFE27A) : B(Sprites.Mix(g.Color, 0xFFFFFFFF, .4)), true); name.IsHitTestVisible = false; Put(name, c.X, c.Y + 2); var cnt = T(full ? "vollendet" : $"{done} von 25", 13, B(0xFFB8C0F0)); cnt.IsHitTestVisible = false; Put(cnt, c.X + 1, c.Y + 28);
        }
        foreach (int n in Enumerable.Range(row * 36, 36).Concat(row == 2 ? [Stars.Pole] : []))
        {
            bool pole = n == Stars.Pole, fin = Stars.Final(n), has = t[n] > 0, full = t[n] >= Stars.Max(n), can = Stars.Can(S, n), free = Stars.Open(t, n); var g = pole ? null : Stars.Signs[n / Stars.Per]; uint col = g?.Color ?? 0xFFFFFFFF, gold = fin ? 0xFFFFE27A : col; var at = StarAt(n); double z = fin || pole ? 72 : 48; Stat st = pole || fin ? Stat.Atk : Stars.StatOf(n);
            if (has || can) { double r = z * (has ? 2 : 1.7); var halo = new Shapes.Ellipse { Width = r, Height = r, Fill = new RadialGradientBrush(C(0xC0000000 | gold & 0xFFFFFF), Colors.Transparent), IsHitTestVisible = false, Opacity = has ? .35 + .5 * Math.Min(1, t[n] / 3.0) : .5 }; Put(halo, at.X - r / 2, at.Y - r / 2); if (can && !has) { double ph = n; _anim.Add(f => halo.Opacity = .5 + .4 * Math.Sin(f * .7 + ph)); } }
            FrameworkElement face;
            if (fin || pole) face = Pic(Sprites.Small(StarBig, has || pole ? gold : can ? 0xFFD8B85A : 0xFF7E82B8), 8, has || can ? 1 : .8);
            else { var plate = new Border { Width = 42, Height = 42, Background = B(has ? Sprites.Mix(0xFF14123A, col, .2 + .13 * t[n]) : 0xFF14123A), BorderBrush = B(has ? Sprites.Mix(col, 0xFFFFFFFF, full ? .5 : .15) : can ? col : 0xFF4A4E88), BorderThickness = new Thickness(full ? 4 : 3), Child = Pic(Tree.StatIcon(st, has || can ? Sprites.Mix(col, 0xFFFFFFFF, has ? .35 : 0) : 0xFF8E94C8), 3) }; face = plate; }
            var b = new Button { Style = (Style)Resources["star"], Width = z, Height = z, Content = face }; AutomationProperties.SetName(b, $"Stern {n}: {(pole ? "Polarstern" : g!.Name)}");
            int many() => Ui.Shift ? 10 : 1;
            b.Click += (_, _) => Do(() => { int k = many(); bool any = false; while (k-- > 0 && Stars.Learn(S, n)) any = true; if (any) G.Changed(); }); b.MouseRightButtonUp += (_, e) => { e.Handled = true; Do(() => { int k = many(); bool any = false; while (k-- > 0 && Stars.Undo(S, n)) any = true; if (any) G.Changed(); }); };
            double per = Stars.PerRank(st); string P(double v) => v.ToString("0.##", Fmt.De); string stat = Data.Stats[(int)st].Name; string now = pole ? has ? $"Jetzt: +{t[n]} % Angriff und Leben" : "" : fin || !has ? "" : $"Jetzt: +{P(per * t[n])} % {stat}" + (full ? "" : $", danach +{P(per * (t[n] + 1))} %");
            string what = pole ? "+1 % Angriff und Leben für alle Helden je Stern, ohne Ende." : fin ? g!.Desc : $"+{P(per)} % {stat} für alle Helden je Rang.";
            string how = can ? "Klick: 1 Stern einsetzen" + (has ? "  ·  Rechtsklick: zurücknehmen" : "") : full ? "Leuchtet voll  ·  Rechtsklick: zurücknehmen" : pole && !free ? $"Braucht {Stars.PoleNeeds} verteilte Sterne." : !open ? $"Dieser Himmel öffnet sich mit {Stars.RowNeeds[row]} Sternen in den Himmeln darunter ({below})." : fin && !free ? "Braucht alle acht Sterne dieses Bildes in voller Stärke." : !free ? "Braucht zuerst den Stern davor." : "Gerade kein Stern frei.";
            SetHint(b, Hint(pole ? "Polarstern" : fin ? g!.Power : stat, pole ? "Über allen Bildern" : fin ? $"Kraft des Sternbilds {g!.Name}" : $"Sternbild {g!.Name}", gold, pole ? "" : fin ? has ? "Geweckt" : "" : $"Rang {t[n]} von 3", (what, null), (now, Good), (how, can ? B(0xFFFFE27A) : B(0xFFA8A4BC)))); Put(b, at.X - z / 2, at.Y - z / 2);
            if (!fin) { var lab = T(pole ? has ? $"Polarstern {t[n]}" : "Polarstern" : $"{t[n]}/3", 12, has ? Txt : B(0xFF9AA0D0), has); lab.Width = 120; lab.TextAlignment = TextAlignment.Center; lab.IsHitTestVisible = false; Put(lab, at.X - 60, at.Y + z / 2 - (pole ? 4 : 2)); }
        }
        // Blättern: Pfeile, Mausrad oder direkt auf den Namen
        var bar = H(); void Page(int p, string s, bool on) { var b = Btn(s, () => Do(() => _skyPage = p), on, p is >= 0 and < 3); b.Margin = new Thickness(0, 0, 6, 0); b.Padding = new Thickness(14, 5, 14, 6); b.ToolTip = p is >= 0 and < 3 && !Stars.RowOpen(t, p) ? $"Öffnet sich mit {Stars.RowNeeds[p]} Sternen in den Himmeln darunter" : null; AutomationProperties.SetName(b, s is "‹" or "›" ? s == "‹" ? "Zurückblättern" : "Weiterblättern" : s); bar.Children.Add(b); }
        Page(row - 1, "‹", false); for (int p = 0; p < 3; p++) Page(p, SkyNames[p], p == row); Page(row + 1, "›", false); bar.Measure(new Size(SkyW, 60)); Put(bar, SkyW / 2 - bar.DesiredSize.Width / 2 + 3, 4);
        cv.MouseWheel += (_, e) => { int to = Math.Clamp(_skyPage + (e.Delta > 0 ? 1 : -1), 0, 2); e.Handled = true; if (to != _skyPage) Do(() => _skyPage = to); };

        // Rechts: freie Sterne und die vier Kräfte dieses Himmels
        int pts = S.StarPoints, signs = Enumerable.Range(0, 12).Count(s => t[s * 9 + 8] > 0); var cards = V(); if (!open) cards.Children.Add(new Border { Background = B(Ui.Pit), Padding = new Thickness(10, 7, 10, 9), Margin = new Thickness(0, 0, 0, 10), Child = V(T($"Noch dunkel: {below} von {Stars.RowNeeds[row]} Sternen", 13, Accent, true), T("Setze mehr Sterne in die Himmel darunter.", 12, Dim), Progress((double)below / Stars.RowNeeds[row], Accent)) });
        for (int s = row * 4; s < row * 4 + 4; s++) { var g = Stars.Signs[s]; int done = Stars.Done(S, s); bool full = done == 25; var ci = new Border { Width = 42, Height = 42, Background = B(Sprites.Mix(Ui.Ink, g.Color, full ? .4 : .15)), Child = Pic(Sprites.Small(StarBig, full ? 0xFFFFE27A : g.Color), 4, full ? 1 : .7), VerticalAlignment = VerticalAlignment.Top }; var tx = V(T(g.Power, 14, full ? B(0xFFFFE27A) : B(Sprites.Mix(g.Color, 0xFFFFFFFF, .35)), true), T(g.Desc, 12, full ? Txt : Dim), Progress(done / 25.0, B(g.Color))); cards.Children.Add(Pad(Cols(10, (Px(42), ci), (Star(), tx)), 0, 0, 14)); }
        var top = V(H(T(pts.ToString(), 32, null, true), Pad(T(pts == 1 ? "Stern frei" : "Sterne frei", 14, pts > 0 ? Accent : Dim), 9, 0, 17)), T($"{t.Sum()} verteilt · {signs} von 12 Bildern vollendet", 12, Dim), T("Du bekommst sie für neue Stufen, Bosse, Erfolge und Turmetagen.", 12, Dim, false, 4)); var reset = Btn("Alle zurücknehmen", () => Do(() => { S.Stars = new int[Stars.Count]; G.Changed(); }), false, t.Sum() > 0); reset.HorizontalAlignment = HorizontalAlignment.Left;
        var side = new DockPanel(); DockPanel.SetDock(top, Dock.Top); side.Children.Add(top); DockPanel.SetDock(reset, Dock.Bottom); side.Children.Add(reset); cards.Margin = new Thickness(0, 16, 0, 8); side.Children.Add(cards);
        return Cols(10, (Px(SkyW + 14), new Plate { Child = new Viewbox { Child = cv, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly }, Padding = new Thickness(7), Fill = Sky() }), (Star(), Box(side)));
    }
}
