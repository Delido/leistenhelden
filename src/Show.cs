using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

/// <summary>Bühne über dem ganzen Menü. Alles folgt allein aus der Zeit T, deshalb lässt sich jeder Moment auch als Standbild prüfen.</summary>
sealed class Stage : FrameworkElement
{
    Action<DrawingContext, double>? _paint; double _end, _last; bool _on; public double T { get; private set; } public bool Busy => _paint != null; public double End => _end; public event Action? Ended;
    public Stage() { IsHitTestVisible = false; }
    public void Run(double end, Action<DrawingContext, double> paint) { _paint = paint; _end = end; T = 0; _last = -1; if (!_on) { _on = true; CompositionTarget.Rendering += Step; } InvalidateVisual(); }
    void Step(object? s, EventArgs e) { double now = ((RenderingEventArgs)e).RenderingTime.TotalSeconds; if (_last >= 0) T += Math.Min(.05, now - _last); _last = now; if (T >= _end) { Stop(); Ended?.Invoke(); } else InvalidateVisual(); }
    public void Stop() { _paint = null; if (_on) { _on = false; CompositionTarget.Rendering -= Step; } InvalidateVisual(); }
    /// <summary>Ein Klick blendet gleich aus, ohne den Klick zu schlucken</summary>
    public void Skip() { if (Busy) T = Math.Max(T, _end - .25); }
    public void At(double t) { T = t; InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) { if (_paint == null) return; d.PushOpacity(Math.Clamp((_end - T) / .25, 0, 1)); _paint(d, T); d.Pop(); }
}

sealed partial class Panel
{
    readonly Stage _stage = new(); readonly Dictionary<Item, FrameworkElement> _tiles = new(); public Stage Show_ => _stage;
    static readonly Dictionary<uint, SolidColorBrush> Inks = new();
    static SolidColorBrush Ink(uint c, double a) { uint q = (uint)(Math.Clamp(a, 0, 1) * 31 + .5) * 255 / 31; uint k = q << 24 | c & 0xFFFFFF; if (!Inks.TryGetValue(k, out var b)) { if (Inks.Count > 9000) Inks.Clear(); b = new SolidColorBrush(C(k)); b.Freeze(); Inks[k] = b; } return b; }
    static double Ease(double x) { x = Math.Clamp(x, 0, 1); return 1 - Math.Pow(1 - x, 3); }
    static double Hash(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFF) / 65536.0; }
    static readonly Dictionary<Sprite, BitmapSource> Whites = new();
    /// <summary>Umriss eines Bildes ganz in Weiß, für Blitz und Glut</summary>
    static BitmapSource White(Sprite s) { if (Whites.TryGetValue(s, out var b)) return b; bool low = s.Px.Length > 0; int w = low ? s.GW : s.W; var p = (low ? s.Px : s.Hi(1)!).Select(c => c >> 24 > 60 ? 0xFFFFFFFF : 0).ToArray(); b = BitmapSource.Create(w, p.Length / w, 96, 96, PixelFormats.Pbgra32, null, p, w * 4); b.Freeze(); return Whites[s] = b; }
    static void Icn(DrawingContext d, Sprite s, double cx, double cy, double k, double white = 0, uint tint = 0xFFFFFFFF, double opacity = 1)
    {
        double w = s.W * k, h = s.H * k; if (w < 1) return; var r = new Rect(cx - w / 2, cy - h / 2, w, h); d.PushOpacity(opacity); d.DrawImage(Bmp(s, Math.Clamp((int)Math.Ceiling(k), 2, 8)), r);
        if (white > 0) { var m = new ImageBrush(White(s)); RenderOptions.SetBitmapScalingMode(m, BitmapScalingMode.NearestNeighbor); d.PushOpacityMask(m); d.DrawRectangle(Ink(tint, white), null, r); d.Pop(); } d.Pop();
    }
    static void Glow(DrawingContext d, double x, double y, double r, uint c, double a) { if (a <= 0 || r <= 0) return; var b = new RadialGradientBrush(C((uint)(Math.Clamp(a, 0, 1) * 255) << 24 | c & 0xFFFFFF), C(c & 0xFFFFFF)); b.Freeze(); d.DrawEllipse(b, null, new Point(x, y), r, r); }
    static void Dot(DrawingContext d, double x, double y, double z, uint c, double a) { if (a > .02) d.DrawRectangle(Ink(c, a), null, new Rect(Math.Round(x / 2) * 2, Math.Round(y / 2) * 2, z, z)); }
    /// <summary>Schockwelle aus Pixeln</summary>
    static void Wave(DrawingContext d, double x, double y, double r, uint c, double a) { int n = Math.Clamp((int)(r / 5), 12, 90); for (int i = 0; i < n; i++) { double w = i * Math.Tau / n; Dot(d, x + Math.Cos(w) * r, y + Math.Sin(w) * r, 7, c, a); } }
    static void Rays(DrawingContext d, double x, double y, double r, uint c, double a, double turn)
    {
        for (int i = 0; i < 14; i++) { double w = turn + i * Math.Tau / 14, z = .09 + (i % 2) * .05, l = r * (i % 2 == 0 ? 1 : .72); var g = new StreamGeometry(); using (var q = g.Open()) { q.BeginFigure(new Point(x, y), true, true); q.LineTo(new Point(x + Math.Cos(w - z) * l, y + Math.Sin(w - z) * l), false, false); q.LineTo(new Point(x + Math.Cos(w + z) * l, y + Math.Sin(w + z) * l), false, false); } g.Freeze(); var b = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = new Point(x, y), GradientOrigin = new Point(x, y), RadiusX = l, RadiusY = l, GradientStops = { new(C((uint)(a * 200) << 24 | c & 0xFFFFFF), 0), new(C(c & 0xFFFFFF), 1) } }; b.Freeze(); d.DrawGeometry(b, null, g); }
    }
    void Words(DrawingContext d, string s, double cx, double y, double size, uint c, double a, double zoom = 1)
    {
        if (a <= 0) return; FormattedText F(uint q) => new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Head, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size * 1.35, Ink(q, a), 1.0); var dark = F(0xFF08060C); var t = F(c); double x = cx - t.Width / 2; d.PushTransform(new ScaleTransform(zoom, zoom, cx, y + size / 2)); foreach (var (ox, oy) in new[] { (-3, 0), (3, 0), (0, -3), (0, 3), (2, 5) }) d.DrawText(dark, new Point(x + ox, y + oy)); d.DrawText(t, new Point(x, y)); d.Pop();
    }
    /// <summary>Wo liegen die Teile gerade im Beutel? Nur, was im Ausschnitt zu sehen ist</summary>
    Dictionary<Item, Point> Places(IEnumerable<Item> items)
    {
        var r = new Dictionary<Item, Point>(); if (_tab is not (0 or 1) || _scroll is not { } sv || !sv.IsDescendantOf(_stage.Parent as Visual ?? sv)) return r; var view = new Rect(sv.TranslatePoint(new Point(), _stage), sv.RenderSize);
        foreach (var i in items) if (_tiles.TryGetValue(i, out var t) && t.IsDescendantOf(sv)) { var p = t.TranslatePoint(new Point(t.ActualWidth / 2, t.ActualHeight / 2), _stage); if (view.Contains(p)) r[i] = p; } return r;
    }
    Point Mid => new(Math.Max(700, _stage.ActualWidth) / 2 + 92, Math.Max(500, _stage.ActualHeight) / 2);
    bool Fancy => S.Set.FullFx;

    /// <summary>Zerlegen: die Teile glühen auf, zerspringen in ihre eigenen Pixel, und der Staub fliegt in die Kasse</summary>
    void Smash(List<Item> items)
    {
        items = items.Where(i => !i.Locked && S.Bag.Contains(i)).ToList(); if (items.Count == 0) { _note = "Dafür liegt gerade nichts im Beutel."; return; }
        var at = Places(items); var mats = (int[])S.Mats.Clone(); double dust = items.Sum(i => i.Dust); int top = items.Max(i => i.Rarity); foreach (var i in items) G.Salvage(i); var got = Enumerable.Range(0, 8).Where(m => S.Mats[m] > mats[m]).Select(m => (m, n: S.Mats[m] - mats[m])).ToList();
        _note = $"{(items.Count == 1 ? "1 Teil" : items.Count + " Teile")} zerlegt: {Fmt.N(dust)} Staub" + string.Concat(got.Select(g => $", {g.n} {Smithy.All[g.m].Name}")) + "."; if (!Fancy) return;
        var mid = Mid; var seen = at.OrderBy(x => x.Value.Y).ThenBy(x => x.Value.X).Take(45).Select(x => (it: x.Key, p: x.Value)).ToList(); if (seen.Count == 0) seen = items.OrderByDescending(i => i.Rarity).Take(9).Select((i, n) => (i, new Point(mid.X + (n - Math.Min(9, items.Count) / 2.0) * 66, mid.Y - 150))).ToList();
        double step = Math.Min(.07, .9 / seen.Count), last = .25 + step * seen.Count; int per = Math.Clamp(1100 / seen.Count, 18, 110); var home = _purse[1] is { } pu && pu.IsDescendantOf((Visual)_stage.Parent) ? pu.TranslatePoint(new Point(-16, 12), _stage) : new Point(mid.X, 40);
        var parts = seen.Select(x => { var s = Sprites.Icon(x.it); int gh = s.Px.Length / s.GW; double z = s.W * 2.0 / s.GW; var full = Enumerable.Range(0, s.Px.Length).Where(i => s.Px[i] >> 24 > 100).ToArray(); return (x.it, x.p, s, sh: Enumerable.Range(0, Math.Min(per, full.Length)).Select(i => { int q = full[(int)((long)i * full.Length / Math.Min(per, full.Length))]; return (dx: (q % s.GW - s.GW / 2.0) * z, dy: (q / s.GW - gh / 2.0) * z, c: s.Px[q]); }).ToArray()); }).ToList();
        _stage.Run(last + 2.7, (d, t) =>
        {
            for (int n = 0; n < parts.Count; n++)
            {
                var (it, p, s, sh) = parts[n]; double b = .25 + step * n, u = t - b; uint rc = Data.RarityColor[it.Rarity];
                if (u < 0) { double heat = Math.Clamp(1 + u / .25, 0, 1); d.DrawRectangle(Ink(Ui.Ink, .8), null, new Rect(p.X - 29, p.Y - 29, 58, 58)); Glow(d, p.X, p.Y, 46, rc, heat * .8); Icn(d, s, p.X + (Hash((int)(t * 40), n) - .5) * 7 * heat, p.Y + (Hash((int)(t * 40), n + 99) - .5) * 7 * heat, 2, heat * .85); continue; }
                if (u < .3) { Glow(d, p.X, p.Y, 60 + 160 * u, 0xFFFFFFFF, 1 - u / .3); Wave(d, p.X, p.Y, 20 + 260 * u, rc, 1 - u / .3); }
                for (int i = 0; i < sh.Length; i++)
                {
                    var q = sh[i]; double r1 = Hash(i, n), r2 = Hash(i, n + 50), w = Math.Atan2(q.dy, q.dx) + (r1 - .5), v = 45 + 120 * r2, o = Ease(u / .5), x = p.X + q.dx + Math.Cos(w) * v * o, y = p.Y + q.dy + Math.Sin(w) * v * o + 60 * u * u, f = Math.Clamp((u - .4 - r1 * .25) / .55, 0, 1); if (f >= 1) continue; f = f * f * (3 - 2 * f); double bend = Math.Sin(f * Math.PI) * (r2 - .5) * 160;
                    x += (home.X - x) * f + bend * .5; y += (home.Y - y) * f + bend; Dot(d, x, y, 4 + (f > 0 ? 0 : 2) * r2, Sprites.Mix(q.c, 0xFFD8A0FF, Math.Min(1, f * 2.2 + u * .5)), 1); if (f > .05 && i % 3 == 0) Dot(d, x - (home.X - x) * .03, y - (home.Y - y) * .03, 4, 0xFFB070FF, .45);
                }
            }
            double inn = t - .95; if (inn > 0 && t < last + 1.3) { double pulse = .5 + .5 * Math.Sin(t * 26); Glow(d, home.X, home.Y, 44 + 18 * pulse, 0xFFC78BFF, .8); Wave(d, home.X, home.Y, 14 + 30 * (t * 3 % 1), 0xFFE8CCFF, 1 - t * 3 % 1); }
            double bt = t - last + .1; if (bt <= 0) return; double a = Math.Clamp(bt * 5, 0, 1), zoom = 1 + .5 * Math.Pow(1 - Ease(bt * 3), 2), y0 = mid.Y - 80; Band(d, mid, y0 - 22, 172 + (got.Count > 0 ? 34 : 0), a, Data.RarityColor[top]); Words(d, items.Count == 1 ? "ZERLEGT" : $"{Math.Round(items.Count * Ease(bt / .45))} TEILE ZERLEGT", mid.X, y0, 46, 0xFFFFE8B0, a, zoom); Words(d, $"+{Fmt.N(Math.Round(dust * Ease((bt - .25) / .9)))} Staub", mid.X, y0 + 64, 34, 0xFFD8A0FF, Math.Clamp((bt - .2) * 5, 0, 1));
            for (int i = 0; i < got.Count; i++) { double x = mid.X + (i - (got.Count - 1) / 2.0) * 210, z = Math.Clamp((bt - .8 - i * .12) * 5, 0, 1); if (z > 0) { Icn(d, Smithy.Pic(got[i].m), x - 74, y0 + 132, 3); Words(d, $"+{got[i].n} {Smithy.All[got[i].m].Name}", x + 14, y0 + 120, 18, Smithy.All[got[i].m].Color, z); } }
        });
    }
    void Band(DrawingContext d, Point mid, double y, double h, double a, uint c)
    {
        var b = new LinearGradientBrush(new GradientStopCollection { new(C(0x00080610), 0), new(C((uint)(a * 225) << 24 | 0x080610), .25), new(C((uint)(a * 225) << 24 | 0x080610), .75), new(C(0x00080610), 1) }, 0); b.Freeze(); double w = 1150 * Ease(a); d.DrawRectangle(b, null, new Rect(mid.X - w / 2, y, w, h));
        var l = new LinearGradientBrush(new GradientStopCollection { new(C(c & 0xFFFFFF), 0), new(C(c), .5), new(C(c & 0xFFFFFF), 1) }, 0); l.Freeze(); d.DrawRectangle(l, null, new Rect(mid.X - w / 2, y, w, 3)); d.DrawRectangle(l, null, new Rect(mid.X - w / 2, y + h - 3, w, 3));
    }
    void Dark(DrawingContext d, double a) => d.DrawRectangle(Ink(0xFF05040A, a), null, new Rect(0, 0, Math.Max(1432, _stage.ActualWidth), Math.Max(892, _stage.ActualHeight)));
    /// <summary>Das fertige Teil: Blitz, Strahlen in seiner Farbe, Name</summary>
    void Reveal(DrawingContext d, double u, Item it, string word, Point m)
    {
        if (u < 0) return; uint c = Data.RarityColor[it.Rarity]; double a = Math.Clamp(u * 4, 0, 1); int rank = Loot.Tier(it.Rarity); Rays(d, m.X, m.Y, (230 + 60 * rank) * Ease(u * 2), c, .75 * a, u * .5); if (rank > 0) Rays(d, m.X, m.Y, 170 * Ease(u * 2), 0xFFFFFFFF, .4 * a, -u * .7); Glow(d, m.X, m.Y, 150, c, .75 * a);
        for (int i = 0; i < 3 + rank; i++) { double w = u * 1.3 - i * .13; if (w is > 0 and < 1) Wave(d, m.X, m.Y, 420 * Ease(w), i % 2 == 0 ? c : 0xFFFFFFFF, 1 - w); }
        for (int i = 0; i < 70 + 30 * rank; i++) { double w = Hash(i, 3) * Math.Tau, v = 90 + 330 * Hash(i, 4), o = Ease(u / 1.1), l = 1.1 + Hash(i, 5); Dot(d, m.X + Math.Cos(w) * v * o, m.Y + Math.Sin(w) * v * o + 70 * u * u, 4 + 4 * Hash(i, 6), i % 3 == 0 ? 0xFFFFFFFF : c, 1 - u / l); }
        Icn(d, Sprites.Icon(it), m.X, m.Y + Math.Sin(u * 3) * 4, 5 * (1 + .7 * Math.Pow(1 - Ease(u * 3), 2)), Math.Max(0, 1 - u * 3)); if (u < .22) Dark2(d, 1 - u / .22);
        Words(d, word, m.X, m.Y - 196, 40, 0xFFFFE8B0, a, 1 + .4 * Math.Pow(1 - Ease(u * 3), 2)); Words(d, Data.ItemName(it), m.X, m.Y + 108, 32, c, Math.Clamp((u - .25) * 5, 0, 1)); Words(d, $"{Data.Rarities[it.Rarity]} · Stufe {it.Level}", m.X, m.Y + 156, 17, 0xFFF0EAF8, Math.Clamp((u - .4) * 5, 0, 1));
    }
    void Dark2(DrawingContext d, double a) => d.DrawRectangle(Ink(0xFFFFFFFF, a * .85), null, new Rect(0, 0, Math.Max(1432, _stage.ActualWidth), Math.Max(892, _stage.ActualHeight)));

    /// <summary>Verschmelzen: alles wirbelt in die Mitte, dann erscheint das beste neue Teil</summary>
    void Melt(List<Item> from, List<Item> into, string word, Dictionary<Item, Point> at)
    {
        if (into.Count == 0 || !Fancy) return; var m = Mid; var src = from.OrderByDescending(i => at.ContainsKey(i)).Take(36).Select((i, n) => (s: Sprites.Icon(i), p: at.TryGetValue(i, out var p) ? p : new Point(m.X + Math.Cos(n * 2.4) * 420, m.Y + Math.Sin(n * 2.4) * 320), c: Data.RarityColor[i.Rarity])).ToList(); var best = into.MaxBy(i => i.Rarity * 1000 + i.Level)!; var rest = into.Where(i => i != best).OrderByDescending(i => i.Rarity).Take(10).ToList(); const double boom = 1.15;
        _stage.Run(boom + 2.6, (d, t) =>
        {
            Dark(d, Math.Min(.82, t * 3)); double g = Math.Clamp(t / boom, 0, 1); if (t < boom + .1) { Glow(d, m.X, m.Y, 40 + 150 * g * g, 0xFFFFE8C0, g); for (int i = 0; i < 60; i++) { double w = i * 2.4 + t * 5, r = 330 * (1 - (t * .9 + Hash(i, 1)) % 1); Dot(d, m.X + Math.Cos(w) * r, m.Y + Math.Sin(w) * r, 5, Sprites.Mix(Data.RarityColor[best.Rarity], 0xFFFFFFFF, Hash(i, 2)), g); } }
            if (t < boom) for (int n = 0; n < src.Count; n++) { var (s, p, c) = src[n]; double f = Math.Clamp((t - .1 - .25 * n / src.Count) / .75, 0, 1); f *= f; double dx = p.X - m.X, dy = p.Y - m.Y, w = Math.Atan2(dy, dx) + f * 4.5, r = Math.Sqrt(dx * dx + dy * dy) * (1 - f); for (int k = 1; k < 4 && f > 0; k++) Dot(d, m.X + Math.Cos(w - k * .09) * r * (1 + k * .03), m.Y + Math.Sin(w - k * .09) * r * (1 + k * .03), 6, c, .7 - k * .15); Icn(d, s, m.X + Math.Cos(w) * r, m.Y + Math.Sin(w) * r, 2.4 - 1.4 * f, f); }
            else { double u = t - boom; Reveal(d, u, best, word, m); for (int i = 0; i < rest.Count; i++) { double z = Math.Clamp((u - .5 - i * .07) * 5, 0, 1); if (z <= 0) continue; double x = m.X + (i - (rest.Count - 1) / 2.0) * 74, y = m.Y + 236; uint c = Data.RarityColor[rest[i].Rarity]; d.DrawRectangle(Ink(Ui.Ink, .9), new Pen(Ink(c, 1), 2), new Rect(x - 31, y - 31, 62, 62)); Glow(d, x, y, 34, c, .6); Icn(d, Sprites.Icon(rest[i]), x, y, 2 + (1 - z), 1 - z); } }
        });
    }
    /// <summary>Schmieden: drei Hammerschläge auf das glühende Teil, dann das Ergebnis</summary>
    void Strike(Item it, string word)
    {
        if (!Fancy) return; var m = Mid; var s = Sprites.Icon(it); double[] hit = [.38, .72, 1.06]; const double boom = 1.3;
        _stage.Run(boom + 2.6, (d, t) =>
        {
            Dark(d, Math.Min(.86, t * 4)); if (t >= boom) { Reveal(d, t - boom, it, word, m); return; }
            int done = hit.Count(h => t >= h); double since = done > 0 ? t - hit[done - 1] : 9, shake = Math.Max(0, 1 - since / .16) * 10, sx = (Hash((int)(t * 60), 1) - .5) * shake, sy = (Hash((int)(t * 60), 2) - .5) * shake; d.PushTransform(new TranslateTransform(sx, sy));
            Glow(d, m.X, m.Y + 20, 210 + 40 * done, 0xFFFF7020, .35 + .18 * done); foreach (var (x, y, w, h, c) in new[] { (-120, 66, 240, 30, 0xFF7A8296u), (-120, 66, 240, 7, 0xFFC4CCDCu), (-150, 74, 34, 14, 0xFF7A8296u), (-52, 96, 104, 34, 0xFF565E70u), (-92, 130, 184, 26, 0xFF6A7286u), (-92, 130, 184, 6, 0xFF9AA4B8u) }) { d.DrawRectangle(Ink(0xFF0A0810, 1), null, new Rect(m.X + x - 5, m.Y + y - 5, w + 10, h + 10)); } foreach (var (x, y, w, h, c) in new[] { (-120, 66, 240, 30, 0xFF7A8296u), (-120, 66, 240, 7, 0xFFC4CCDCu), (-150, 74, 34, 14, 0xFF7A8296u), (-52, 96, 104, 34, 0xFF565E70u), (-92, 130, 184, 26, 0xFF6A7286u), (-92, 130, 184, 6, 0xFF9AA4B8u) }) d.DrawRectangle(Ink(c, 1), null, new Rect(m.X + x, m.Y + y, w, h));
            Icn(d, s, m.X, m.Y + 24, 4, 1, Sprites.Mix(0xFFFF6A18, 0xFFFFF0B0, done / 3.0)); Glow(d, m.X, m.Y + 10, 90, 0xFFFFB040, .5);
            for (int n = 0; n < done; n++) { double u = t - hit[n]; if (u > .7) continue; if (u < .1) Glow(d, m.X, m.Y, 170, 0xFFFFFFFF, 1 - u / .1); Wave(d, m.X, m.Y + 20, 40 + 420 * Ease(u * 1.6), 0xFFFFB050, 1 - u / .5); for (int i = 0; i < 60 + 25 * n; i++) { double w = -Math.PI * Hash(i, n + 7), v = 160 + 520 * Hash(i, n + 8); Dot(d, m.X + Math.Cos(w) * v * u, m.Y + Math.Sin(w) * v * u + 700 * u * u, 4 + 3 * Hash(i, 9), i % 4 == 0 ? 0xFFFFFFFF : i % 2 == 0 ? 0xFFFFD060 : 0xFFFF7A20, 1 - u / .7); } }
            double nxt = done < 3 ? hit[done] : 9, up = done < 3 ? Math.Clamp((nxt - t) / .1, 0, 1) : Ease(since / .2); up = Math.Min(up, done == 0 ? 1 : done < 3 ? Math.Max(Math.Min(1, since / .14), 0) : 1); d.PushTransform(new RotateTransform(up * 62, m.X + 190, m.Y - 10)); void R(double x, double y, double w, double h, uint c) => d.DrawRectangle(Ink(c, 1), null, new Rect(m.X + x, m.Y + y, w, h)); R(24, -36, 178, 30, 0xFF0A0810); R(30, -30, 166, 18, 0xFF8A5430); R(30, -30, 166, 6, 0xFFC08048); R(160, -30, 36, 18, 0xFF5A3040); R(-42, -82, 84, 110, 0xFF0A0810); R(-36, -76, 72, 98, 0xFF8892A8); R(-36, -76, 18, 98, 0xFFD8E0F0); R(18, -76, 18, 98, 0xFF5A6278); R(-36, 4, 72, 18, 0xFFB8C2D4); R(-36, -58, 72, 6, 0xFF5A6278); d.Pop(); d.Pop();
        });
    }
}
