using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Was an der Gruppe vorbeizieht, damit es nie lange gleich aussieht: je Dungeon eigenes Mauerwerk mit wechselnden Wandbildern, draußen Wahrzeichen zwischen Nähe und Ferne.</summary>
static class Scenery
{
    /// <summary>Breite eines Wandstücks, Platz je Wahrzeichen und Größe eines Bildes in Kunst-Pixeln</summary>
    public const int Wide = 72, Slot = 96, High = 66, Foot = 48, Kinds = 6, Marks = 5;
    /// <summary>Loch in der Wand, dahinter scheint der Hintergrund durch</summary>
    public const uint Open = 1;
    public sealed class Stamp { public uint[] Px = []; public int[] Top = new int[Wide]; public readonly List<(int X, int Up, uint C, int R)> Lamps = new(); }
    static readonly Dictionary<(bool, int, int), Stamp> Made = new();

    static uint Mix(uint a, uint b, double t) => Sprites.Mix(a, b, t);
    static double Fbm(double x, double y) => Sculpt.Noise(x, y) * .55 + Sculpt.Noise(x * 2.1, y * 2.1) * .3 + Sculpt.Noise(x * 4.3, y * 4.3) * .15;
    static uint Hash(int x) { uint h = (uint)x * 2654435761u; h ^= h >> 15; h *= 2246822519u; return h ^ h >> 13; }
    static int Div(int a, int b) => (int)Math.Floor(a / (double)b);
    /// <summary>Welches Bild an dieser Stelle hängt. In jeder Runde kommt jedes einmal, in wechselnder Reihenfolge</summary>
    static int Kind(int seg, int n, int salt) { int round = Div(seg, n), i = seg - round * n, half = (n + 1) / 2, from = i < half ? 0 : half, size = i < half ? half : n - half; uint h = Hash(round * 31 + salt + from); i -= from; return from + ((h % 2 == 0 ? i : size - 1 - i) + (int)(h / 2 % (uint)size)) % size; }
    static bool Stands(int slot, int act) => Hash(slot * 17 + act * 71) % 5 != 0;
    static int Shift(int slot, int act) => (int)(Hash(slot * 29 + act * 13) % (Slot - Wide));

    // ---------- Mauern ----------
    static readonly (uint Stone, uint Dark, uint Light)[] Wall =
    [
        (0xFF5E4230, 0xFF22140E, 0xFFA67C54), (0xFF345A78, 0xFF0C1A30, 0xFF9CD4EC), (0xFF4C4460, 0xFF120E1C, 0xFFA89CC4), (0xFF4A3634, 0xFF140A0C, 0xFFB07858),
        (0xFF2C5E5C, 0xFF081C22, 0xFF86C8B0), (0xFF8490B4, 0xFF2C3454, 0xFFF0F4FF), (0xFF5C4428, 0xFF1C120A, 0xFFAC8450), (0xFF3A2A60, 0xFF0C0620, 0xFF9C74D8),
    ];
    /// <summary>Boden zum Mauerwerk: hell, mittel, dunkel</summary>
    public static (uint Lit, uint Mid, uint Dark) Floor(int theme) { var (s, d, l) = Wall[theme]; return (Mix(l, 0xFFFFFFFF, .1), Mix(s, l, .4), Mix(s, d, .45)); }
    static double Tall(int th, int w) => th switch
    {
        0 => 23 + Sculpt.Noise(w / 19.0, 3) * 9, 1 => 19 + Sculpt.Noise(w / 9.0, 5) * 9 + Math.Abs(w % 11 - 5) * .7, 2 => 25 + (w % 12 < 7 ? 3 : 0) - Ruin(w, 2), 3 => 26 + (w % 24 < 3 ? 2 : 0),
        4 => 25 - Ruin(w, 4) * 1.3, 5 => 20 + (w % 9 < 5 ? 2 : 0), 6 => 23 + Hash(Div(w, 6)) % 5 - Math.Abs(w - Div(w, 6) * 6 - 2.5) * 1.1, _ => 29 + (w % 16 < 4 ? 3 : w % 16 is 4 or 15 ? 1 : 0),
    };
    /// <summary>Hier und da ist die Mauerkrone eingestürzt</summary>
    static double Ruin(int w, int s) => Math.Max(0, Sculpt.Noise(w / 31.0, s * 7 + .5) - .58) * 46 * (.8 + .4 * Sculpt.Noise(w / 2.5, s));
    static uint Shade(uint stone, uint dark, uint light, double l) { l = Math.Clamp(l, -1, 1); return l > 0 ? Mix(stone, light, Math.Min(.8, Math.Round(l * 8) / 8)) : Mix(stone, dark, Math.Min(1, Math.Round(-l * 8) / 8)); }
    static uint Bricks(int w, int up, int bw, int bh, (uint S, uint D, uint L) c, double rough)
    {
        int row = Div(up, bh), fy = up - row * bh, bx = w + (row & 1) * bw / 2, col = Div(bx, bw), fx = bx - col * bw; if (fx == 0 || fy == 0) return c.D;
        double l = (Sculpt.Hash(col, row) - .5) * .55 + (Fbm(w * .5, up * .5) - .5) * rough - .1; if (fy == bh - 1 || fx == 1) l += .35; if (fy == 1 || fx == bw - 1) l -= .22; if (Math.Abs(Fbm(w * .25 + 40, up * .25) - .5) < .01) l -= .6; return Shade(c.S, c.D, c.L, l);
    }
    static uint Base(int th, int w, int up, int dn)
    {
        var c = Wall[th]; double n = Fbm(w * .32, up * .32) - .5; bool edge = dn < 1;
        switch (th)
        {
            case 0: { double root = Math.Abs(Fbm(w * .09 + 7, up * .16) - .5); if (root < .012) return Mix(c.Light, 0xFF6E4A2C, .35); double peb = Sculpt.Noise(w * .45, up * .6 + 9); if (peb > .8) return Shade(0xFF6E6660, 0xFF2A2420, 0xFFB8AEA0, (peb - .86) * 6); return edge ? 0xFF6CA044 : dn < 3 && Hash(w) % 3 == 0 ? 0xFF456C30 : Shade(c.Stone, c.Dark, c.Light, n * 1.5 + Math.Sin(up * .9 + n * 9) * .13 - .12); }
            case 1: { double a = Sculpt.Noise(w * .16 + up * .11, up * .09), b = Sculpt.Noise(w * .16 + .5 + up * .11, up * .09 + .3); return Shade(c.Stone, c.Dark, c.Light, (a - b) * 4.2 + n * .7 + (edge ? .6 : 0) - .12); }
            case 3: { int px = w - Div(w, 18) * 18, row = Div(up, 11), py = up - row * 11; if (px == 0 || py == 0) return up < 2 && Hash(w) % 3 > 0 ? 0xFFD85020 : c.Dark; if (px is 2 or 16 && py is 2 or 9) return 0xFFC8A088; double rust = Fbm(w * .2 + 3, up * .3); uint q = Shade(c.Stone, c.Dark, c.Light, (py > 8 ? .25 : py < 2 ? -.25 : 0) + n * .6 - .08); return rust > .6 ? Mix(q, 0xFFA04C20, .45) : q; }
            case 6: { int log = Div(w, 6), x = w - log * 6; if (x == 5) return c.Dark; if (up is 6 or 7 or 17 or 18) return Shade(0xFF8A7048, 0xFF2C2010, 0xFFD0B078, (up is 7 or 18 ? .2 : -.2) + ((w + up) % 3 == 0 ? -.5 : .1)); double l = .4 - x * .22 + n * .7 + (edge ? .5 : 0); if (Fbm(w * .2 + 50, up * .25) > .62) return Mix(0xFF3C7A34, 0xFF8CD060, Sculpt.Hash(w, up) * .7); return Shade(c.Stone, c.Dark, c.Light, l); }
            case 4: { uint q = Bricks(w, up, 15, 7, c, 1.1); double al = Fbm(w * .18 + 20, up * .12); return al > .6 ? Mix(q, 0xFF3CA070, .5) : dn < 2 ? Mix(q, 0xFF5CC890, .35) : q; }
            case 5: { uint q = Bricks(w, up, 17, 8, c, .5); return dn is 2 or 3 ? Mix(c.Light, 0xFFFFD868, .5) : q; }
            case 7: { uint q = Bricks(w, up, 11, 5, c, .9); return dn == 4 ? 0xFFB88CE8 : dn == 5 ? c.Dark : q; }
            default: return Bricks(w, up, 10, 4, c, 1);
        }
    }
    /// <summary>Eine Spalte Dungeonwand von oben nach unten. Gibt die Höhe über dem Boden zurück</summary>
    public static int Column(int th, int w, uint[] o, int at, int rows, int deep)
    {
        int seg = Div(w, Wide), x = w - seg * Wide; var m = Get(true, th, Kind(seg, Kinds, th)); int wall = (int)Tall(th, w); bool post = th is 2 or 3 or 4 or 5 or 7 && (x < 4 || x >= Wide - 3); if (post) wall = Math.Max(wall, 27); int top = Math.Max(wall, m.Top[x]);
        for (int k = 0; k < Math.Min(rows, top + deep); k++)
        {
            int up = top - k, y = Foot - up; uint q = y >= 0 && y < High ? m.Px[y * Wide + x] : 0, c = 0; if (q == Open) { o[at + k] = 0; continue; }
            if (q == 0 && up <= wall) { c = Base(th, w, up, wall - up); if (post) { int p = x < 4 ? x + 3 : x - Wide + 3; var t = Wall[th]; c = Shade(t.Stone, t.Dark, t.Light, .45 - p * .17 + (up % 9 == 0 ? -.7 : 0) + (wall - up < 3 ? .3 : 0)); } }
            o[at + k] = Canvas.Premul(q != 0 ? q : c, q != 0 ? .96 : .92);
        }
        return top;
    }
    /// <summary>Eine Spalte Wahrzeichen vor der Ferne, 0 = hier steht nichts</summary>
    public static int Mark(int act, int w, uint[] o, int at, int rows)
    {
        int slot = Div(w, Slot), x = w - slot * Slot - Shift(slot, act); if (x < 0 || x >= Wide || !Stands(slot, act)) return 0; var m = Get(false, act, Kind(slot, Marks, act + 40)); int top = m.Top[x];
        for (int k = 0; k < rows; k++) { int y = Foot - top + k; o[at + k] = y < High ? Canvas.Premul(m.Px[y * Wide + x], .94) : 0; } return top;
    }
    /// <summary>Alles, was leuchtet: Stelle in der Welt, Höhe, Farbe und Größe</summary>
    public static IEnumerable<(int W, int Up, uint C, int R)> Lamps(bool dun, int th, int from, int to)
    {
        int step = dun ? Wide : Slot; for (int seg = Div(from, step) - 1; seg * step < to; seg++)
        {
            if (!dun && !Stands(seg, th)) continue; int x0 = seg * step + (dun ? 0 : Shift(seg, th)); foreach (var l in Get(dun, th, dun ? Kind(seg, Kinds, th) : Kind(seg, Marks, th + 40)).Lamps) yield return (x0 + l.X, l.Up, l.C, l.R);
        }
    }
    public static Stamp Get(bool dun, int th, int kind)
    {
        if (Made.TryGetValue((dun, th, kind), out var s)) return s; s = Made[(dun, th, kind)] = new Stamp(); var p = new Pen(s); if (dun) Inside(p, th, kind); else Outside(p, th, kind); s.Px = p.C.Px;
        for (int i = 0; i < s.Px.Length; i++) if (s.Px[i] == Pen.Gap) s.Px[i] = Open; else if (s.Px[i] != 0 && !dun) s.Px[i] = Mix(s.Px[i], Landscape.Haze(th), .2);
        for (int x = 0; x < Wide; x++) { int y = 0; while (y < High && s.Px[y * Wide + x] is 0) y++; s.Top[x] = Math.Max(0, Foot - y); } return s;
    }

    // ---------- Werkzeug ----------
    /// <summary>Zeichnet mit Höhen über dem Boden statt von oben</summary>
    sealed class Pen(Stamp s)
    {
        public const uint Gap = 0xFF010203; public readonly Clay C = new(Wide, High, small: true);
        public static uint[] R(uint c) => Clay.Three(Mix(c, 0xFFFFFFFF, .35), c, Mix(c, 0xFF0A0614, .55));
        static double[] Y(double[] p) { for (int i = 1; i < p.Length; i += 2) p[i] = Foot - p[i]; return p; }
        static double[] Y3(double[] p) { for (int i = 1; i < p.Length; i += 3) p[i] = Foot - p[i]; return p; }
        public void Poly(uint c, double metal, params double[] p) => C.Put(C.Poly(Y(p)), R(c), 3, metal, shade: .4);
        public void Gem(uint c, params double[] p) => C.Put(C.Poly(Y(p)), Clay.Jewel(c), 4, .9, true, shade: .3);
        public void Soft(uint c, params double[] p) => C.Put(C.Curve([], Y(p)), R(c), 5, .05, shade: .4);
        public void Box(uint c, double x, double y, double w, double h, double metal = .05) => Poly(c, metal, x, y, x + w, y, x + w, y + h, x, y + h);
        public void Ball(uint c, double x, double y, double rx, double ry = 0, double metal = .1) => C.Put(C.Ball(x, Foot - y, rx, ry), R(c), Math.Max(2, rx * .8), metal, shade: .4);
        /// <summary>Stange oder Ast: x, y, Dicke …</summary>
        public void Bar(uint c, params double[] p) => C.Put(C.Chain(Y3(p)), R(c), 2, .1, shade: .3);
        public void Line(uint c, double w, params double[] p) => C.Line(c, w, Y(p));
        public void Flat(uint c, params double[] p) => C.Fill(C.Poly(Y(p)), c);
        public void Disc(uint c, double x, double y, double rx, double ry = 0) => C.Fill(C.Ball(x, Foot - y, rx, ry), c);
        static double[] Bow(double x, double y, double w, double h, bool point) { double r = w / 2, b = h - (point ? w * .8 : r); return point ? [x - r, y, x - r, y + b, x - r * .55, y + b + (h - b) * .55, x, y + h, x + r * .55, y + b + (h - b) * .55, x + r, y + b, x + r, y] : [x - r, y, x - r, y + b, x - r * .87, y + b + r * .5, x - r * .5, y + b + r * .87, x, y + h, x + r * .5, y + b + r * .87, x + r * .87, y + b + r * .5, x + r, y + b, x + r, y]; }
        /// <summary>Bogen mit Rahmen. Füllung Gap lässt den Hintergrund durch</summary>
        public void Arch(uint frame, uint fill, double x, double y, double w, double h, bool point = false, double rim = 2.2) { C.Put(C.Poly(Y(Bow(x, y, w + rim * 2, h + rim, point))), R(frame), 2, .1, shade: .4); C.Fill(C.Poly(Y(Bow(x, y, w, h, point))), fill); }
        public void Dot(uint c, double x, double y, int w = 1, int h = 1) { int a = (int)x, b = Foot - (int)y; for (int i = 0; i < h; i++) for (int k = 0; k < w; k++) if (a + k is >= 0 and < Wide && b + i is >= 0 and < High) C.Px[(b + i) * Wide + a + k] = c; }
        public void Glow(double x, double y, uint c, int r) => s.Lamps.Add(((int)x, (int)y, c, r));
        public void Flame(double x, double y, double k = 1) { Soft(0xFFE85820, x - 3 * k, y, x + 3 * k, y, x + 2.4 * k, y + 4 * k, x, y + 9 * k, x - 2.4 * k, y + 4 * k); Disc(0xFFFFC840, x, y + 2.6 * k, 1.7 * k, 2.4 * k); Disc(0xFFFFF4B0, x, y + 1.8 * k, .8 * k, 1.2 * k); Glow(x, y + 4, 0xFFFF8830, (int)(11 + 5 * k)); }
        public void Lantern(double x, double y, uint c) { Line(0xFF1C1414, .6, x, y + 9, x, y + 4); Box(0xFF5A4030, x - 2, y - 1, 4, 5); Dot(c, x - 1, y + 2, 2, 3); Glow(x, y + 1, c, 11); }
        public void Skull(double x, double y) { Ball(0xFFD8CCB0, x, y + 2.6, 3.2, 2.8); Box(0xFFC8BC9C, x - 1.6, y - 1, 3.2, 2); Dot(0xFF18101C, x - 2, y + 3, 1, 2); Dot(0xFF18101C, x + 1, y + 3, 1, 2); }
        public void Crystal(uint c, double x, double y, double w, double h, double lean) { Gem(c, x - w / 2, y, x + w / 2, y, x + w / 2 + lean * .7, y + h * .72, x + lean, y + h, x - w / 2 + lean * .7, y + h * .66); }
        public void Banner(uint c, double x, double y, double w, double h) { Bar(0xFF8A6A3C, x - w / 2 - 1.5, y, .9, x + w / 2 + 1.5, y, .9); Poly(c, .05, x - w / 2, y - 1, x + w / 2, y - 1, x + w / 2, y - h, x, y - h + 3, x - w / 2, y - h); }
        public void Pillar(uint c, double x, double h, double w = 6) { Box(c, x - w / 2, 0, w, h, .1); for (double k = -w / 2 + 1.6; k < w / 2 - .5; k += 2) Line(Mix(c, 0xFF0A0614, .45), .4, x + k, 2, x + k, h - 2); Box(Mix(c, 0xFFFFFFFF, .15), x - w / 2 - 1.5, h - 1, w + 3, 3); Box(Mix(c, 0xFFFFFFFF, .1), x - w / 2 - 1.5, 0, w + 3, 2.5); }
    }

    // ---------- Wandbilder ----------
    static void Inside(Pen p, int th, int k)
    {
        if (k == 0) return; const uint Gap = Pen.Gap, Night = 0xFF0A0812, Gold = 0xFFD8A840, Iron = 0xFF54566C, Wood = 0xFF7A5230;
        switch (th * 10 + k)
        {
            // Kaninchenbau
            case 1: p.Ball(0xFF8A7460, 36, 12, 15, 14); p.Ball(0xFF4C8A3C, 36, 11.5, 12.5, 11.5); for (int i = -2; i <= 2; i++) p.Line(0xFF2C5824, .5, 36 + i * 4.4, 2, 36 + i * 4.4, 21); p.Ball(Gold, 43, 11, 1.8, 0, .8); p.Disc(0xFFFFD870, 36, 17, 3, 2.6); p.Line(0xFF2C5824, .5, 36, 14, 36, 20); p.Glow(36, 17, 0xFFFFC050, 10); p.Lantern(56, 15, 0xFFFFC860); break;
            case 2: foreach (var (x, h) in new[] { (14, 12), (24, 20), (40, 15), (52, 22), (60, 11) }) p.Bar(0xFF8A6440, x, 30, 2.2, x + 3, 30 - h * .5, 1.5, x - 1, 30 - h, .7); p.Lantern(32, 12, 0xFFFFC860); p.Lantern(47, 8, 0xFFFFC860); break;
            case 3: p.Arch(0xFF7A6450, Night, 24, 0, 17, 16); p.Dot(0xFFFFE060, 20, 8, 2, 2); p.Dot(0xFFFFE060, 26, 8, 2, 2); p.Arch(0xFF7A6450, Night, 52, 4, 11, 12); p.Dot(0xFFFF7060, 50, 10); p.Dot(0xFFFF7060, 54, 10); p.Bar(0xFFD8CCB0, 36, 2, 1, 43, 4, 1); break;
            case 4: foreach (double y in new[] { 6.0, 16 }) p.Box(Wood, 14, y, 44, 2); for (int i = 0; i < 5; i++) { p.Ball(new[] { 0xFFC86848, 0xFF6C88B0, 0xFFD8B060 }[i % 3], 19 + i * 8.5, 11, 3, 3.2, .4); p.Poly(0xFFF08A30, .1, 17 + i * 9, 21, 21 + i * 9, 21, 19 + i * 9, 27); p.Line(0xFF58B040, .7, 19 + i * 9, 21, 17 + i * 9, 18); } break;
            case 5: p.Soft(Gap & 0xFFFFFF | 0xFF4A3020, 12, 30, 20, 14, 36, 8, 54, 15, 60, 32, 36, 40); p.Flat(Gap, 16, 44, 23, 17, 36, 11, 51, 18, 57, 44); foreach (int x in new[] { 20, 28, 36, 44, 51 }) p.Line(0xFF6CB04C, .7, x, x == 36 ? 11 : 14, x + 2, x == 36 ? 16 : 19); p.Ball(0xFFE86058, 41, 15, 3.4, 2.2); p.Box(0xFFF0E0C8, 40, 11, 2, 3); break;
            // Kristallhöhle
            case 11: p.Crystal(0xFF40B8F0, 28, 0, 8, 24, -5); p.Crystal(0xFF70E0FF, 38, 0, 10, 34, 1); p.Crystal(0xFF5090F0, 48, 0, 7, 20, 6); p.Crystal(0xFF9CF0FF, 20, 0, 5, 11, -4); p.Crystal(0xFF9CF0FF, 55, 0, 5, 12, 4); p.Glow(38, 14, 0xFF50C8FF, 24); break;
            case 12: for (int i = 0; i < 8; i++) { double h = 9 + i * 7 % 12; p.Poly(0xFF6C9CC0, .4, 9 + i * 7, 31, 15 + i * 7, 31, 12 + i * 7, 31 - h); } p.Soft(0xFF50D0F0, 16, 2, 36, 5, 57, 2, 36, 0); p.Line(0xFFD0FCFF, .6, 26, 3, 40, 3); p.Glow(36, 3, 0xFF50C8FF, 18); break;
            case 13: p.Soft(Night, 16, -6, 20, 15, 36, 24, 52, 14, 56, -6); p.Crystal(0xFFB070FF, 22, -2, 5, 14, 3); p.Crystal(0xFFD0A0FF, 29, -2, 4, 8, 1); p.Crystal(0xFF60D0FF, 50, -2, 5, 12, -3); p.Glow(24, 6, 0xFFB070FF, 13); p.Glow(50, 5, 0xFF60D0FF, 12); break;
            case 14: p.Ball(0xFFA8DCF0, 36, 13, 21, 14, .7); p.Bar(0xFFE8E0C8, 20, 11, 1.4, 34, 17, 1.4, 48, 14, 1.2); for (int i = 0; i < 5; i++) p.Bar(0xFFE8E0C8, 25 + i * 5, 14 + (i < 3 ? i : 4 - i), .9, 24 + i * 5, 6, .7); p.Skull(51, 12); p.Line(0xFFFFFFFF, .7, 22, 21, 29, 25); break;
            case 15: p.Flat(Gap, 14, 50, 19, 18, 25, 10, 36, 13, 44, 7, 53, 16, 59, 50); p.Crystal(0xFF70E0FF, 31, 7, 4, 12, -2); p.Crystal(0xFF50A0F0, 44, 5, 4, 9, 2); p.Glow(36, 10, 0xFF50C8FF, 14); break;
            // Verlies der Archive
            case 21: p.Box(0xFF4C3020, 12, 0, 48, 30); for (int r = 0; r < 3; r++) { p.Flat(0xFF160E12, 14, 2 + r * 9.4, 58, 2 + r * 9.4, 58, 9.4 + r * 9.4, 14, 9.4 + r * 9.4); for (int i = 0; i < 14; i++) { uint h = Hash(i * 7 + r * 31); if (h % 7 == 0) continue; p.Dot(new[] { 0xFFA84848, 0xFF4870A8, 0xFF58904C, 0xFFB89448, 0xFF8454A0 }[h / 7 % 5], 15 + i * 3, 8 + r * 9.4 - h / 50 % 2, 2, 6); } } break;
            case 22: p.Arch(0xFF6C6484, Night, 36, 0, 30, 23); p.Skull(30, 2); p.Bar(0xFFD8CCB0, 36, 1, .9, 44, 2, .9); for (int i = 0; i < 6; i++) p.Bar(Iron, 23.5 + i * 5, 0, .9, 23.5 + i * 5, i is 0 or 5 ? 16 : 21, .9); p.Bar(Iron, 22, 10, .9, 50, 10, .9); break;
            case 23: p.Banner(0xFF7A3898, 19, 27, 13, 22); p.Banner(0xFF7A3898, 53, 27, 13, 22); foreach (int x in new[] { 19, 53 }) { p.Ball(Gold, x, 17, 3, 0, .8); p.Dot(0xFF7A3898, x - 1, 17, 2, 2); } p.Arch(0xFF6C6484, Night, 36, 4, 9, 18, true); p.Flame(36, 6, .8); break;
            case 24: p.Arch(0xFF7C7494, 0xFF2A1810, 36, 0, 22, 25); for (int i = 0; i < 4; i++) p.Box(0xFF7A4C2C, 26 + i * 5, 0, 4.4, 18); p.Bar(Iron, 26, 5, 1, 46, 5, 1); p.Bar(Iron, 26, 14, 1, 46, 14, 1); p.Ball(Gold, 42, 10, 1.6, 0, .9); p.Lantern(15, 14, 0xFFC890FF); p.Lantern(57, 14, 0xFFC890FF); break;
            case 25: p.Arch(0xFF6C6484, 0xFF181222, 36, 2, 20, 25); p.Box(0xFF7C7494, 27, 0, 18, 3); p.Soft(0xFF8890A8, 30, 3, 42, 3, 43, 15, 36, 18, 29, 15); p.Ball(0xFFA0A8C0, 36, 20, 3.4, 3.8, .7); p.Line(0xFF100C18, .7, 33.5, 20, 38.5, 20); p.Bar(0xFFC0C8E0, 45, 3, .9, 45, 23, .9); p.Box(Gold, 43, 8, 4.5, 1.5); break;
            // Schmelzofen
            case 31: p.Box(0xFF6A5048, 15, 0, 42, 29); p.Arch(0xFF8C6C5C, 0xFF380C08, 36, 2, 24, 18); p.Flame(28, 2, 1.1); p.Flame(43, 2, 1.1); p.Flame(36, 2, 1.5); p.Box(0xFF8C6C5C, 13, 28, 46, 3, .5); p.Box(0xFF5A4440, 29, 30, 14, 12); p.Glow(36, 39, 0xFFFF6020, 12); break;
            case 32: p.Box(0xFF5A4640, 24, 21, 24, 7, .5); p.Flat(0xFFFF7A20, 28, 22, 44, 22, 42, -2, 30, -2); p.Flat(0xFFFFC848, 32, 22, 38, 22, 37, 0, 33, 0); p.Flat(0xFFFFF0A0, 34, 20, 35.5, 20, 35.5, 5, 34, 5); p.Soft(0xFFE85010, 18, 0, 36, 5, 55, 0, 36, -4); p.Glow(36, 12, 0xFFFF6820, 24); p.Glow(36, 1, 0xFFFF6820, 22); break;
            case 33: foreach (var (x, y, r, c) in new[] { (26.0, 13.0, 11.0, 0xFF8C6848), (46.0, 20.0, 8.0, 0xFF7C7888), (50.0, 5.0, 6.0, 0xFFB08850) }) { for (int i = 0; i < 10; i++) { double a = i * Math.Tau / 10; p.Ball(c, x + Math.Cos(a) * r, y + Math.Sin(a) * r, 2, 0, .6); } p.Ball(c, x, y, r, 0, .6); p.Disc(0xFF241414, x, y, r * .5); p.Ball(c, x, y, r * .3, 0, .6); } break;
            case 34: foreach (int x in new[] { 18, 32, 50 }) { double h = x == 32 ? 42 : 34; p.Box(0xFF6C5A5C, x - 4, 0, 8, h, .7); p.Box(0xFF9C7C6C, x - 5, h - 3, 10, 3, .7); p.Box(0xFF9C7C6C, x - 5, 13, 10, 2, .7); p.Dot(0xFFFF7A28, x - 1, 9, 3, 3); p.Glow(x, h + 2, 0xFFFF6020, 8); } p.Bar(0xFF6C5A5C, 18, 20, 2, 50, 20, 2); break;
            case 35: for (int i = 0; i < 9; i++) p.Ball(Iron, 36, 30 - i * 2, 1.1, 1.3, .6); p.Poly(0xFF4C4448, .6, 25, 14, 47, 14, 43, 3, 29, 3); p.Soft(0xFFFF9030, 26, 14, 36, 16, 46, 14, 36, 12.5); p.Glow(36, 15, 0xFFFF8030, 17); p.Poly(0xFF5C5C70, .7, 8, 7, 22, 7, 19, 4, 17, 0, 11, 0, 12, 4); p.Box(0xFF6C4830, 55, 0, 10, 8); break;
            // Versunkener Tempel
            case 41: p.Flat(Gap, 11, 50, 14, 8, 60, 8, 62, 50); p.Pillar(0xFF88B0A0, 18, 25); p.Pillar(0xFF88B0A0, 36, 14); p.Pillar(0xFF88B0A0, 54, 25); p.Box(0xFF9CC0AC, 11, 27, 16, 4); p.Box(0xFF9CC0AC, 47, 27, 16, 4); p.Poly(0xFF88B0A0, .1, 40, 0, 48, 3, 46, 8, 38, 6); break;
            case 42: p.Ball(0xFF98A888, 36, 14, 13.5, 13, .3); p.Disc(0xFF0C4868, 36, 14, 10.5, 10); p.Disc(0xFF1878A0, 34, 16, 7, 5); p.Soft(0xFFFFA048, 31, 13, 37, 16, 41, 13, 37, 10.5); p.Poly(0xFFFFA048, .1, 31, 13, 27.5, 16, 27.5, 10); p.Dot(0xFF101018, 38, 14); p.Dot(0xFFC0F0FF, 42, 18); p.Dot(0xFFC0F0FF, 41, 21); p.Glow(36, 14, 0xFF30B0E0, 16); break;
            case 43: foreach (var (x, c, h) in new[] { (18, 0xFFE8586C, 21), (34, 0xFFF09048, 15), (52, 0xFFB868D8, 24) }) { p.Bar(c, x, -2, 2.2, x, h * .5, 1.8, x - 5, h, 1.1); p.Bar(c, x, h * .4, 1.6, x + 6, h * .85, 1); p.Bar(c, x, h * .6, 1.4, x + 1, h * 1.05, .9); } p.Soft(0xFFF0C8B8, 39, 0, 46, 0, 47, 4, 42.5, 7, 38, 4); break;
            case 44: p.Bar(0xFF8C7860, 36, 4, 1.8, 36, 27, 1.5); p.Bar(0xFF8C7860, 29, 22, 1.3, 43, 22, 1.3); p.Bar(0xFF8C7860, 24, 10, 1.1, 28, 4, 1.7, 36, 1, 2, 44, 4, 1.7, 48, 10, 1.1); p.Ball(0xFF8C7860, 36, 29, 3, 0, .5); p.Dot(0xFF0C2428, 35, 30, 2, 2); p.Bar(0xFF6C9860, 37, 27, .8, 42, 18, .8, 39, 9, .8); break;
            case 45: p.Arch(0xFF88B0A0, Gap, 36, -4, 32, 31); p.Ball(0xFFB0CCB0, 36, 29, 4, 3.4); p.Bar(0xFF48A060, 25, 26, 1, 27, 14, .7); p.Bar(0xFF48A060, 45, 27, 1, 43, 17, .7); p.Bar(0xFF48A060, 49, 22, .9, 47, 9, .7); break;
            // Wolkenpalast
            case 51: foreach (int x in new[] { 16, 36, 56 }) p.Arch(0xFFE0E6F8, Gap, x, 1, 12, 25); foreach (int x in new[] { 26, 46 }) p.Ball(Gold, x, 27, 2, 0, .9); break;
            case 52: p.Box(0xFFB8C0DC, 27, 0, 18, 5); p.Poly(0xFFE8ECFC, .2, 34, 24, 12, 31, 16, 20, 21, 14, 33, 14); p.Poly(0xFFE8ECFC, .2, 38, 24, 60, 31, 56, 20, 51, 14, 39, 14); p.Soft(0xFFD0D6EC, 30, 5, 42, 5, 41, 22, 36, 25, 31, 22); p.Ball(0xFFE8ECFC, 36, 27.5, 3.3); p.Line(Gold, .7, 32, 33, 36, 34, 40, 33); p.Glow(36, 31, 0xFFFFE080, 12); break;
            case 53: p.Flat(Gap, 20, 50, 20, 8, 52, 8, 52, 50); p.Box(0xFFD0D6EC, 18, 0, 5, 33); p.Box(0xFFD0D6EC, 49, 0, 5, 33); p.Poly(0xFF5878B8, .1, 13, 33, 59, 33, 36, 46); p.Soft(Gold, 27, 12, 45, 12, 41, 19, 40, 27, 36, 29, 32, 27, 31, 19); p.Ball(0xFF8C6828, 36, 11, 2); break;
            case 54: p.Arch(0xFFE0E6F8, 0xFF203058, 36, 2, 18, 30, true); uint[] glas = [0xFF58A0F0, 0xFFF0C850, 0xFFE06888, 0xFF70D0A0]; for (int r = 0; r < 5; r++) for (int i = 0; i < 3; i++) p.Dot(glas[(r * 2 + i) % 4], 29 + i * 5, 7 + r * 4.6, 4, 4); p.Ball(0xFFF0C850, 36, 28, 2.6, 0, .9); p.Glow(36, 16, 0xFFC0D8FF, 18); break;
            case 55: p.Box(0xFFD0D6EC, 25, 0, 22, 33); p.Poly(0xFF5878B8, .2, 22, 33, 50, 33, 36, 46); p.Arch(0xFFF0F2FF, 0xFFFFE090, 36, 14, 6, 11, true, 1.5); p.Glow(36, 19, 0xFFFFE080, 12); p.Banner(0xFF4870C0, 14, 20, 9, 16); p.Banner(0xFF4870C0, 58, 20, 9, 16); break;
            // Gehege
            case 61: p.Box(0xFF6C4C2C, 17, 0, 38, 25); p.Flat(0xFF0C0A08, 20, 2, 52, 2, 52, 22, 20, 22); p.Ball(0xFF2C2420, 36, 7, 10, 7); p.Dot(0xFFFFD040, 31, 10, 2, 2); p.Dot(0xFFFFD040, 39, 10, 2, 2); for (int i = 0; i < 6; i++) p.Bar(0xFF98A0A8, 21.5 + i * 5.8, 2, .8, 21.5 + i * 5.8, 22, .8); break;
            case 62: p.Arch(0xFF8A6438, Gap, 36, -4, 28, 29); p.Bar(0xFFA07844, 20, 0, 2.6, 20, 31, 2.6); p.Bar(0xFFA07844, 52, 0, 2.6, 52, 31, 2.6); p.Bar(0xFFA07844, 16, 31, 2.2, 56, 31, 2.2); p.Skull(36, 29); p.Flame(20, 33, .7); p.Flame(52, 33, .7); break;
            case 63: for (int i = 0; i < 7; i++) { double a = (i - 3) * .38, x = 36 + Math.Sin(a) * 27, y = 6 + Math.Cos(a) * 27; p.Soft(i % 2 == 0 ? 0xFF3C8C3C : 0xFF56A848, 34, 0, 36 + Math.Sin(a - .15) * 15, 3 + Math.Cos(a - .15) * 15, x, y, 36 + Math.Sin(a + .2) * 15, 3 + Math.Cos(a + .2) * 15, 38, 0); } p.Ball(0xFFF070B0, 27, 9, 4.5); p.Ball(0xFFFFE070, 27, 9, 1.6); p.Ball(0xFFF0A040, 47, 7, 4); p.Ball(0xFFFFF0B0, 47, 7, 1.4); break;
            case 64: p.Ball(0xFF8A5C34, 36, 14, 14, 13); p.Ball(0xFFC89858, 36, 14, 11, 10); p.Ball(0xFF4C2C1C, 36, 11, 4.4, 3.6); foreach (var (x, y) in new[] { (29, 16), (33, 20), (39, 20), (43, 16) }) p.Ball(0xFF4C2C1C, x, y, 1.9, 2.2); p.Bar(0xFFB0B8C0, 14, 2, .8, 22, 26, .8); p.Bar(0xFFB0B8C0, 58, 2, .8, 50, 26, .8); break;
            case 65: foreach (int x in new[] { 22, 50 }) p.Bar(0xFF7A5830, x, 0, 2, x, 38, 1.8); p.Line(0xFF6C4C2C, 1, 23, 4, 49, 24, 23, 24, 49, 4); p.Box(0xFF8A6438, 16, 27, 40, 3); p.Box(0xFF7A5830, 18, 30, 36, 5); p.Poly(0xFF6C8C3C, .05, 12, 39, 60, 39, 36, 47); p.Lantern(36, 31, 0xFFFFC860); break;
            // Turm der Ewigkeit
            case 71: p.Arch(0xFF8C6CC0, 0xFF0C0828, 36, 2, 21, 34, true); foreach (var (x, y) in new[] { (29, 10), (33, 17), (41, 8), (43, 21), (30, 24), (38, 13), (36, 31) }) p.Dot(0xFFE8E0FF, x, y); p.Ball(0xFFF0E8C8, 38, 24, 4.2); p.Disc(0xFF0C0828, 40, 25.4, 3.6); p.Line(0xFF8C6CC0, .7, 36, 2, 36, 15); p.Glow(37, 24, 0xFFC0A8FF, 15); break;
            case 72: p.Ball(Gold, 36, 16, 15, 0, .9); p.Disc(0xFF140C2C, 36, 16, 12.4); p.Ball(Gold, 36, 16, 12.4, 4.6, .9); p.Disc(0xFF140C2C, 36, 16, 10.6, 3); p.Ball(Gold, 36, 16, 4.6, 12.4, .9); p.Disc(0xFF140C2C, 36, 16, 3, 10.8); p.Ball(0xFFE070F0, 36, 16, 4, 0, .8); p.Glow(36, 16, 0xFFE070F0, 15); p.Box(0xFF6A4CA0, 30, -2, 12, 4); break;
            case 73: p.Box(0xFF6A4CA0, 16, 0, 40, 7); p.Box(0xFF8C6CC0, 14, 7, 44, 2); foreach (var (x, h) in new[] { (20, 6), (27, 10), (45, 9), (52, 5) }) { p.Box(0xFFE8DCC0, x - 1, 9, 3, h); p.Dot(0xFFFFE880, x, 9 + h + 3, 1, 3); p.Glow(x, h + 12, 0xFFFFC060, 8); } p.Ball(0xFF5C3C94, 36, 15, 5, 0, .5); p.Skull(36, 11); break;
            case 74: foreach (int x in new[] { 20, 52 }) { p.Pillar(0xFF7C5CB4, x, 35, 8); p.Flame(x, 38, .8); } p.Banner(0xFF9C2C6C, 36, 27, 15, 24); p.Line(0xFFF0C850, .9, 36, 8, 36, 22); p.Line(0xFFF0C850, .9, 31, 17, 41, 17); break;
            case 75: p.Flat(Gap, 15, 50, 20, 17, 27, 6, 46, 4, 54, 16, 58, 50); p.Gem(0xFF9C60F0, 30, 12, 42, 12, 45, 24, 36, 37, 27, 24); p.Line(0xFFF0D8FF, .8, 33, 18, 39, 18, 36, 27, 33, 18); p.Poly(0xFF5C4490, .2, 20, 9, 26, 8, 24, 13); p.Poly(0xFF5C4490, .2, 47, 30, 53, 29, 50, 35); p.Glow(36, 22, 0xFFB070FF, 20); break;
        }
    }

    // ---------- Wahrzeichen ----------
    static void Outside(Pen p, int act, int k)
    {
        const uint Gap = 0xFF10101C, Lit = 0xFFFFD870, Wood = 0xFF7A5230; void Win(double x, double y, int w = 2, int h = 3) { p.Dot(Lit, x, y, w, h); p.Glow(x + 1, y - 1, 0xFFFFC050, 7); }
        void Tree(uint leaf, double x, double h, double r) { p.Bar(Wood, x, 0, 2, x, h, 1.5); p.Ball(leaf, x - r * .6, h, r * .75); p.Ball(leaf, x + r * .6, h, r * .75); p.Ball(leaf, x, h + r * .5, r); }
        void Fir(double x, double h, double w) { p.Box(Wood, x - 1, 0, 2, 5); for (int i = 0; i < 3; i++) { double y = 4 + i * h * .25, q = w * (1 - i * .24); p.Poly(0xFF5C8C98, .05, x - q, y, x + q, y, x, y + h * .46); p.Poly(0xFFEAF6FF, .05, x - q * .5, y + h * .23, x + q * .5, y + h * .23, x, y + h * .47); } }
        void Dead(double x, double h) { p.Bar(0xFF4C3C54, x, 0, 2.4, x + 1, h * .55, 1.6, x - 3, h, .7); p.Bar(0xFF4C3C54, x, h * .4, 1.3, x + 9, h * .8, .7); p.Bar(0xFF4C3C54, x, h * .55, 1.1, x - 9, h * .78, .6); p.Bar(0xFF4C3C54, x + 5, h * .6, .8, x + 5, h * .95, .5); }
        void Shroom(uint c, double x, double h, double r) { p.Bar(0xFFD8CCB0, x, 0, r * .28, x + 1, h, r * .2); p.Soft(c, x - r, h - 1, x - r * .7, h + r * .55, x, h + r * .85, x + r * .7, h + r * .55, x + r, h - 1, x, h - 2.5); foreach (var (a, b) in new[] { (-.45, .3), (.05, .55), (.5, .25) }) p.Ball(0xFFF0FFE0, x + a * r, h + b * r, r * .13); p.Glow(x, h + 1, c, (int)(r * 1.3)); }
        switch (act * 10 + k)
        {
            case 0: p.Poly(0xFFC8B490, .05, 28, 0, 46, 0, 42, 25, 32, 25); p.Poly(0xFFA04838, .1, 29, 25, 45, 25, 37, 34); p.Arch(Wood, 0xFF3C2418, 37, 0, 5, 9, false, 1); Win(36, 17); for (int i = 0; i < 4; i++) { double a = .5 + i * Math.PI / 2, x = Math.Cos(a), y = Math.Sin(a); p.Bar(Wood, 37, 26, .8, 37 + x * 18, 26 + y * 18, .6); p.Poly(0xFFE8DCC0, .05, 37 + x * 5, 26 + y * 5, 37 + x * 18, 26 + y * 18, 37 + x * 18 - y * 5, 26 + y * 18 + x * 5, 37 + x * 5 - y * 5, 26 + y * 5 + x * 5); } p.Ball(0xFF8A6438, 37, 26, 2); break;
            case 1: p.Box(0xFFD0BC94, 12, 0, 24, 14); p.Poly(0xFFB05840, .05, 8, 14, 40, 14, 33, 25, 15, 25); p.Box(0xFF8A7868, 28, 20, 5, 10); Win(17, 10, 3, 4); p.Box(Wood, 26, 0, 6, 9); p.Box(0xFFC0AC88, 44, 0, 17, 10); p.Poly(0xFF8C7048, .05, 41, 10, 64, 10, 52, 21); Win(51, 7, 3, 3); break;
            case 2: Tree(0xFF4C9040, 36, 22, 13); Tree(0xFF68A848, 15, 13, 7); p.Ball(0xFFD84840, 31, 21, 1.4); p.Ball(0xFFD84840, 42, 25, 1.4); p.Ball(0xFFD84840, 37, 32, 1.4); break;
            case 3: p.Box(0xFFB0A898, 26, 0, 17, 31); p.Poly(0xFF5870A0, .1, 23, 31, 46, 31, 34.5, 47); Win(33, 24, 3, 5); p.Arch(0xFF8C8478, 0xFF3C2418, 34.5, 0, 7, 10, false, 1.4); p.Box(0xFFB0A898, 43, 0, 20, 13); p.Poly(0xFF5870A0, .1, 41, 13, 65, 13, 60, 22, 46, 22); Win(50, 9); Win(57, 9); break;
            case 4: p.Poly(0xFF9C9488, .05, 4, 0, 4, 12, 20, 19, 52, 19, 68, 12, 68, 0); p.Flat(0xFF2C5868, 15, -1, 15, 5, 21, 12, 30, 12, 34, 5, 34, -1); p.Flat(0xFF2C5868, 39, -1, 39, 5, 43, 12, 52, 12, 57, 5, 57, -1); p.Bar(0xFFB4AC9C, 4, 15, 1.2, 20, 22, 1.2, 52, 22, 1.2, 68, 15, 1.2); break;
            case 10: p.Box(0xFF88A8CC, 14, 0, 44, 15); foreach (var (x, h) in new[] { (16, 24), (36, 34), (56, 24) }) { p.Box(0xFFA0C0E0, x - 5, 0, 10, h); p.Poly(0xFF4C78B8, .4, x - 7, h, x + 7, h, x, h + 13); Win(x - 1, h - 5); } p.Arch(0xFFC0DCF4, 0xFF20345C, 36, 0, 8, 11, true, 1.4); break;
            case 11: Fir(16, 25, 10); Fir(56, 22, 9); Fir(36, 37, 14); break;
            case 12: p.Poly(0xFF6C88AC, .2, 8, 0, 14, 24, 28, 36, 46, 34, 60, 20, 64, 0); p.Poly(0xFFA8E4FC, .8, 28, 0, 29, 33, 43, 32, 46, 0); for (int i = 0; i < 4; i++) p.Line(0xFFF4FFFF, .6, 31 + i * 4, 30, 30 + i * 4.4, 4 + i * 3); p.Poly(0xFFF4FAFF, .1, 14, 24, 28, 36, 46, 34, 60, 20, 46, 29, 28, 31); p.Glow(37, 14, 0xFF70D0FF, 14); break;
            case 13: p.Soft(0xFFD0E8F8, 12, -3, 14, 14, 32, 23, 50, 14, 52, -3); for (int i = 0; i < 3; i++) p.Line(0xFF88A8C8, .6, 14 + i * 2, 4 + i * 6, 50 - i * 2, 4 + i * 6); p.Arch(0xFFE8F6FF, Gap, 32, 0, 10, 11); p.Glow(32, 4, 0xFFFFA040, 10); p.Dot(0xFFFFA040, 31, 3, 3, 3); p.Bar(Wood, 60, 0, .9, 60, 20, .8); p.Poly(0xFFC84848, .05, 60, 20, 69, 17, 60, 13); break;
            case 14: foreach (int x in new[] { 26, 46 }) p.Bar(0xFF6C5848, x, 0, 1.5, 36 + (x - 36) * .7, 27, 1.2); p.Line(0xFF6C5848, .9, 27, 8, 44, 20, 28, 20, 45, 8); p.Box(0xFF7C6450, 24, 26, 24, 9); p.Poly(0xFFF0F8FF, .1, 20, 35, 52, 35, 36, 46); Win(33, 32, 5, 4); break;
            case 20: p.Box(0xFF6C6080, 16, 0, 32, 19); p.Poly(0xFF3C3450, .1, 13, 19, 51, 19, 44, 31, 20, 31); p.Box(0xFF6C6080, 44, 0, 13, 29); p.Poly(0xFF3C3450, .1, 42, 29, 59, 29, 50.5, 47); p.Ball(0xFF9088A8, 31, 12, 5); p.Disc(0xFFC080F0, 31, 12, 3.4); p.Line(0xFF3C3450, .6, 31, 8, 31, 16); p.Line(0xFF3C3450, .6, 27, 12, 35, 12); p.Glow(31, 12, 0xFFC080FF, 12); Win(50, 22, 2, 4); break;
            case 21: Dead(34, 38); p.Box(0xFF8880A0, 52, 0, 9, 9); p.Ball(0xFF8880A0, 56.5, 9, 4.5); p.Bar(0xFF7C7494, 13, 0, 1.3, 13, 14, 1.3); p.Bar(0xFF7C7494, 9, 10, 1.2, 17, 10, 1.2); break;
            case 22: p.Box(0xFF7C7494, 14, 0, 44, 5); for (int i = 0; i < 4; i++) p.Pillar(0xFF8C84A4, 19 + i * 11.3, 20, 5); p.Flat(0xFF14101E, 31, 5, 41, 5, 41, 17, 31, 17); p.Box(0xFF7C7494, 13, 22, 46, 4); p.Poly(0xFF7C7494, .1, 11, 26, 61, 26, 36, 38); p.Skull(36, 27); p.Glow(36, 10, 0xFF70E0A0, 12); p.Dot(0xFF70E0A0, 35, 10, 2, 2); break;
            case 23: p.Arch(0xFF7C7494, 0xFF241C34, 36, 0, 26, 28, true, 5); p.Arch(0xFF7C7494, 0xFF3C3050, 36, 0, 20, 24, true, 1); p.Ball(0xFFE8E0C0, 39, 17, 4.5); p.Box(0xFF7C7494, 6, 0, 10, 15); p.Box(0xFF7C7494, 56, 0, 9, 9); p.Glow(39, 17, 0xFFC8B8F0, 13); break;
            case 24: for (int i = 0; i < 12; i++) { p.Bar(0xFF4C4860, 5 + i * 5.6, 0, .8, 5 + i * 5.6, 15 + i % 2 * 2, .8); p.Poly(0xFF605C78, .5, 3.6 + i * 5.6, 16 + i % 2 * 2, 6.4 + i * 5.6, 16 + i % 2 * 2, 5 + i * 5.6, 20 + i % 2 * 2); } p.Bar(0xFF4C4860, 3, 5, .8, 69, 5, .8); p.Bar(0xFF4C4860, 3, 13, .8, 69, 13, .8); foreach (int x in new[] { 24, 47 }) { p.Box(0xFF7C7494, x - 3, 0, 7, 22); p.Lantern(x + .5, 24, 0xFFFFA040); } break;
            case 30: p.Poly(0xFF4C2C2C, .2, 12, 0, 18, 22, 27, 35, 45, 35, 54, 20, 60, 0); p.Flat(0xFFFF6A18, 33, 35, 39, 35, 42, 18, 39, 9, 43, 0, 29, 0, 33, 10, 31, 20); p.Flat(0xFFFFC040, 35, 34, 37, 34, 38, 18, 36, 9, 38, 0, 33, 0, 35, 10, 34, 20); p.Glow(36, 30, 0xFFFF6820, 16); p.Glow(36, 8, 0xFFFF6820, 15); break;
            case 31: p.Box(0xFF5C4444, 20, 0, 30, 22); p.Box(0xFF7C5C54, 18, 22, 34, 3, .4); p.Box(0xFF5C4444, 23, 25, 8, 17); p.Box(0xFF5C4444, 39, 25, 7, 11); p.Box(0xFF7C5C54, 22, 41, 10, 2, .4); p.Arch(0xFF7C5C54, 0xFF401008, 35, 0, 12, 14); p.Flame(35, 0, 1.2); p.Glow(27, 45, 0xFFFF6020, 9); p.Dot(0xFFFFA040, 23, 16, 3, 3); p.Dot(0xFFFFA040, 45, 16, 3, 3); break;
            case 32: p.Gem(0xFF584058, 10, 0, 20, 0, 17, 22); p.Gem(0xFF6C4C64, 20, 0, 34, 0, 29, 38); p.Gem(0xFF584058, 34, 0, 46, 0, 43, 28); p.Gem(0xFF6C4C64, 45, 0, 57, 0, 57, 20); p.Line(0xFFFF7020, .8, 27, 4, 29, 14, 27, 24); p.Line(0xFFFF7020, .7, 41, 3, 42, 15); p.Glow(28, 12, 0xFFFF6020, 11); break;
            case 33: p.Soft(0xFF6C5048, 12, 0, 13, 22, 26, 35, 46, 35, 59, 22, 60, 0); p.Ball(0xFF240C0C, 26, 19, 6, 5); p.Ball(0xFF240C0C, 46, 19, 6, 5); p.Disc(0xFFFF7020, 26, 18, 2.8); p.Disc(0xFFFF7020, 46, 18, 2.8); p.Poly(0xFF240C0C, .1, 33, 9, 39, 9, 36, 15); for (int i = 0; i < 6; i++) p.Poly(0xFFD8C0A0, .1, 20 + i * 5.6, 6, 25 + i * 5.6, 6, 22.5 + i * 5.6, 0); p.Glow(26, 18, 0xFFFF6020, 11); p.Glow(46, 18, 0xFFFF6020, 11); break;
            case 34: p.Box(0xFF5C4444, 8, 0, 9, 24); p.Box(0xFF5C4444, 55, 0, 9, 24); p.Poly(0xFF6C5450, .3, 5, 24, 67, 24, 62, 29, 10, 29); for (int i = 0; i < 7; i++) p.Ball(0xFF8C7C7C, 36, 23 - i * 1.8, 1, 1.2, .6); p.Poly(0xFF4C4044, .6, 25, 12, 47, 12, 42, 2, 30, 2); p.Soft(0xFFFFA030, 26, 12, 36, 14, 46, 12, 36, 10.5); p.Glow(36, 13, 0xFFFF7020, 15); break;
            case 40: p.Poly(0xFF7A5438, .1, 10, 3, 17, 16, 48, 11, 61, 15, 55, -2, 20, -3); for (int i = 0; i < 3; i++) p.Line(0xFF4C3020, .6, 16, 3 + i * 4, 56, 1 + i * 4); p.Bar(0xFF8A6040, 29, 12, 1.5, 23, 42, 1); p.Bar(0xFF8A6040, 17, 33, .9, 35, 37, .9); p.Poly(0xFFC8BC9C, .05, 18, 32, 34, 36, 36, 22, 30, 25, 27, 19, 20, 22); p.Bar(0xFF8A6040, 47, 11, 1.3, 51, 25, .9); p.Disc(0xFF18242C, 42, 6, 2); break;
            case 41: foreach (var (x, c, h) in new[] { (16, 0xFFF06880, 25), (36, 0xFFF0A050, 36), (55, 0xFFC070E0, 27) }) { p.Bar(c, x, 0, 3, x, h * .5, 2.4, x - 7, h * .9, 1.4); p.Bar(c, x, h * .35, 2, x + 8, h * .75, 1.2); p.Bar(c, x, h * .5, 2, x + 2, h, 1.2); p.Bar(c, x - 4, h * .7, 1.2, x - 9, h * .65, .9); } break;
            case 42: p.Box(0xFF88B0B8, 10, 0, 52, 5); p.Pillar(0xFFA0C8C8, 17, 25); p.Pillar(0xFFA0C8C8, 30, 25); p.Pillar(0xFFA0C8C8, 43, 13); p.Pillar(0xFFA0C8C8, 56, 20); p.Poly(0xFF88B0B8, .1, 12, 27, 36, 27, 34, 31, 24, 36, 12, 31); p.Glow(36, 9, 0xFF50E0E0, 14); p.Ball(0xFF70F0F0, 36, 8, 2.4, 0, .8); break;
            case 43: p.Soft(0xFFF0C8B0, 20, 0, 13, 18, 24, 30, 36, 33, 48, 30, 59, 18, 52, 0); for (int i = -3; i <= 3; i++) p.Line(0xFFB88070, .6, 36 + i * 2, 1, 36 + i * 6.5, 30 - Math.Abs(i) * 3.4); p.Ball(0xFFF8F0FF, 36, 5, 5, 0, .8); p.Glow(36, 6, 0xFFE8D8FF, 11); break;
            case 44: p.Box(0xFFE8E0D0, 30, 4, 13, 30); foreach (int y in new[] { 9, 20 }) p.Box(0xFFD05048, 29.5, y, 14, 5); p.Box(0xFF48586C, 27, 34, 19, 2, .5); p.Box(0xFFFFE890, 32, 36, 9, 5); p.Poly(0xFFD05048, .1, 29, 41, 44, 41, 36.5, 47); p.Soft(0xFF6C7468, 16, -3, 24, 6, 40, 8, 54, 5, 60, -3); p.Glow(36, 38, 0xFFFFE880, 20); break;
            case 50: p.Poly(0xFF8C7C90, .1, 16, 17, 56, 17, 46, 7, 37, -2, 28, 5); p.Soft(0xFF68B870, 13, 17, 36, 22, 59, 17, 36, 15); p.Box(0xFFE0E6F8, 30, 20, 9, 14); p.Poly(0xFF5878C0, .2, 28, 34, 41, 34, 34.5, 43); Win(34, 29); Tree(0xFF60A860, 49, 27, 4.5); p.Flat(0xFFB0E8FF, 22, 17, 24.5, 17, 25, 0, 22.5, 0); break;
            case 51: foreach (int x in new[] { 15, 36, 57 }) p.Box(0xFFD8DEF4, x - 4, 0, 8, 29); foreach (int x in new[] { 25, 47 }) p.Arch(0xFFD8DEF4, 0xFF6C7CB0, x + .5, 0, 12, 23, false, 3); p.Box(0xFFF0F3FF, 9, 28, 54, 4); p.Box(0xFF70C8F0, 9, 32, 54, 1.6); break;
            case 52: p.Box(0xFFD0D8F0, 29, 0, 15, 30); p.Poly(0xFF5878C0, .3, 26, 30, 47, 30, 36.5, 44); p.Bar(Wood, 36.5, 43, .7, 36.5, 48, .6); p.Arch(0xFFF0F3FF, Lit, 36.5, 17, 5, 9, true, 1.4); p.Glow(36, 21, 0xFFFFE080, 10); p.Box(0xFFC0C8E4, 12, 0, 17, 15); p.Box(0xFFC0C8E4, 44, 0, 17, 15); for (int i = 0; i < 4; i++) { p.Box(0xFFD8DEF4, 12 + i * 4.6, 15, 2.6, 3); p.Box(0xFFD8DEF4, 44 + i * 4.6, 15, 2.6, 3); } break;
            case 53: p.Ball(0xFFE06060, 36, 33, 13, 13, .2); p.Soft(0xFFF4E8D0, 32, 21, 31, 33, 33, 45, 39, 45, 41, 33, 40, 21); p.Line(0xFF6C4C30, .5, 29, 21, 33, 13); p.Line(0xFF6C4C30, .5, 43, 21, 39, 13); p.Box(0xFF9C6C3C, 32, 7, 8, 6); break;
            case 54: p.Soft(0xFFF0F4FF, 8, 0, 11, 11, 23, 12, 32, 21, 44, 13, 58, 12, 65, 0); p.Arch(Gold54, 0xFF90B8F0, 36, 8, 11, 21); p.Ball(0xFFF0C850, 36, 31, 3, 0, .9); p.Glow(36, 18, 0xFFC0E0FF, 15); break;
            case 60: Shroom(0xFF40C8B0, 36, 24, 16); Shroom(0xFF9860D8, 14, 12, 9); Shroom(0xFF58D878, 59, 14, 8); break;
            case 61: p.Bar(0xFF5C4430, 36, 0, 5, 35, 26, 3.6); p.Ball(0xFF2C7844, 22, 33, 9); p.Ball(0xFF2C7844, 50, 33, 9); p.Ball(0xFF389054, 36, 37, 11); p.Box(0xFF8A6438, 25, 16, 22, 11); p.Poly(0xFFA88850, .05, 22, 27, 50, 27, 36, 36); Win(34, 24, 4, 4); p.Line(0xFFB08850, .6, 28, 16, 28, 0); p.Line(0xFFB08850, .6, 32, 16, 32, 0); for (int i = 0; i < 4; i++) p.Line(0xFFB08850, .5, 28, 3 + i * 3.6, 32, 3 + i * 3.6); break;
            case 62: p.Box(0xFF7C8060, 27, 0, 18, 13); p.Box(0xFF8C9070, 25, 13, 22, 14); p.Box(0xFF7C8060, 29, 27, 14, 9); p.Poly(0xFF58C890, .1, 25, 24, 10, 31, 12, 21, 25, 16); p.Poly(0xFF58C890, .1, 47, 24, 62, 31, 60, 21, 47, 16); foreach (int x in new[] { 30, 39 }) { p.Dot(0xFFFFE050, x, 22, 3, 3); p.Dot(0xFF40F0B0, x, 9, 3, 2); } p.Dot(0xFF2C2C20, 31, 17, 10, 2); p.Glow(36, 21, 0xFFFFE050, 12); p.Glow(36, 8, 0xFF40F0B0, 9); break;
            case 63: for (int i = 0; i < 3; i++) p.Box(0xFF6C7C5C, 10 + i * 8, i * 9, 52 - i * 16, 9); p.Box(0xFF7C8C68, 30, 27, 12, 9); p.Flat(0xFF101C14, 33, 27, 39, 27, 39, 33, 33, 33); p.Poly(0xFF98A880, .05, 31, 0, 41, 0, 39, 27, 33, 27); for (int i = 0; i < 8; i++) p.Line(0xFF50604C, .4, 32, 2 + i * 3.2, 40, 2 + i * 3.2); p.Bar(0xFF3CA058, 13, 9, 1, 15, 1, .7); p.Bar(0xFF3CA058, 52, 18, 1, 54, 8, .7); p.Glow(36, 30, 0xFF40F0B0, 9); break;
            case 64: p.Bar(0xFF4C3C2C, 20, 0, 3.4, 23, 22, 2.4, 36, 33, 2, 49, 22, 2.4, 52, 0, 3.4); for (int i = 0; i < 6; i++) { double x = 24 + i * 5, y = 31 - Math.Abs(i - 2.5) * 3.2; p.Line(0xFF3CA058, .7, x, y, x, y - 7 - i * 5 % 8); } p.Ball(0xFF2C7844, 22, 25, 7); p.Ball(0xFF389054, 36, 36, 8); p.Ball(0xFF2C7844, 50, 25, 7); p.Ball(0xFF60F0C0, 36, 14, 1.6); p.Glow(36, 14, 0xFF60F0C0, 11); break;
            case 70: for (int i = 0; i < 12; i++) { if (i is 2 or 3) continue; double a = i * Math.Tau / 12; p.Poly(0xFF6C50A8, .3, 36 + Math.Cos(a) * 13, 20 + Math.Sin(a) * 13, 36 + Math.Cos(a) * 19, 20 + Math.Sin(a) * 19, 36 + Math.Cos(a + .47) * 19, 20 + Math.Sin(a + .47) * 19, 36 + Math.Cos(a + .47) * 13, 20 + Math.Sin(a + .47) * 13); } p.Disc(0xFF2C1458, 36, 20, 12.5); p.Disc(0xFF7030C0, 36, 20, 8.5); p.Disc(0xFFD070F0, 36, 20, 4.4); p.Glow(36, 20, 0xFFB050FF, 20); break;
            case 71: p.Poly(0xFF4C3880, .5, 27, 0, 45, 0, 42, 33, 36, 42, 30, 33); foreach (int y in new[] { 8, 16, 24 }) { p.Line(0xFFE890FF, .7, 33, y, 36, y + 4, 39, y); p.Glow(36, y + 2, 0xFFE070F0, 7); } p.Gem(0xFF6C50A8, 11, 0, 19, 0, 15, 16); p.Gem(0xFF6C50A8, 53, 0, 62, 0, 57, 19); break;
            case 72: p.Gem(0xFF5C4494, 12, 22, 28, 21, 23, 9, 17, 8); p.Gem(0xFF5C4494, 27, 36, 47, 35, 41, 20, 33, 18); p.Gem(0xFF5C4494, 48, 20, 62, 21, 56, 8); p.Crystal(0xFFE070F0, 36, 35, 4, 9, 0); p.Crystal(0xFF9060F0, 20, 21, 3, 7, -1); p.Glow(36, 39, 0xFFE070F0, 11); break;
            case 73: p.Box(0xFF4C3880, 26, 0, 20, 6); p.Poly(0xFF5C4494, .3, 30, 6, 42, 6, 40, 17, 32, 17); p.Ball(0xFF6C50A8, 36, 27, 16, 11, .3); p.Ball(0xFFE8E0FF, 36, 27, 11, 7); p.Disc(0xFFC040E0, 36, 27, 5, 6); p.Disc(0xFF180828, 36, 27, 1.8, 5); p.Dot(0xFFFFFFFF, 33, 31, 2, 2); p.Glow(36, 27, 0xFFD060F0, 17); break;
            case 74: foreach (var (x, y) in new[] { (8, 0), (20, 8), (32, 16), (44, 24), (56, 32) }) { p.Box(0xFF5C4494, x - 1, y, 12, 4, .4); p.Poly(0xFF3C2C6C, .2, x + 1, y, x + 9, y, x + 5, y - 5); } p.Arch(0xFF8C70C8, 0xFFF0C8FF, 62, 36, 6, 9, false, 1.2); p.Glow(62, 41, 0xFFF0B0FF, 11); break;
        }
    }
    const uint Gold54 = 0xFFD8A840;
}
