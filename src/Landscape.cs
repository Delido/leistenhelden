using System;
using System.Runtime.InteropServices;

namespace Leistenhelden;

/// <summary>Durchgehende Kulisse, Boden und Bewuchs. Zieht beim Laufen vorbei, die Ferne langsamer als der Boden. Steht die Gruppe, wird nur kopiert.</summary>
sealed class Landscape
{
    uint[]? _px; Terrain? _t; int _act = -1, _mode, _theme; double _veil = 1; long _off = -1; readonly Band _far = new(), _mid = new(), _near = new();
    /// <summary>So schnell ziehen Ferne, Nähe und Mauer vorbei, gemessen am Boden</summary>
    const double FarPace = .25, MarkPace = .42, NearPace = .55, WallPace = .75;
    /// <summary>Dunstfarbe für alles, was weiter hinten steht</summary>
    public static uint Haze(int act) => Sprites.Mix(Tone[act].Far, Tone[act].Near, .5);
    /// <summary>Gemerkte Spalten der Ferne, damit beim Laufen nur die neuen gerechnet werden</summary>
    sealed class Band
    {
        public const int Rows = 110; int[] _at = []; int _key; public int N; public uint[] Px = []; public int[] High = [];
        public void Fit(int n, int key) { if (n == N && key == _key) return; N = n; _key = key; _at = new int[n]; Array.Fill(_at, int.MinValue); Px = new uint[n * Rows]; High = new int[n]; }
        public int Col(int w, Func<int, uint[], int, int> paint) { int i = w % N; if (_at[i] != w) { _at[i] = w; High[i] = paint(w, Px, i * Rows); } return i; }
    }
    /// <summary>Alle sichtbaren Spalten: x auf der Leiste, w in der Welt. Liegt die Welt zwischen zwei Kunst-Pixeln, teilt sich eine Spalte in zwei Stücke.</summary>
    static void Each(int n, int s, long off, Action<int, int, int, int> put) { int w = (int)(off / s), r = (int)(off % s); for (int x = 0; x < n; x++) { put(x, w + x, x * s, s - r); if (r > 0) put(x, w + x + 1, x * s + s - r, r); } }
    static long Off(double roll, double pace, int s) => (long)Math.Round(Math.Max(0, roll) * pace * s);
    static readonly (uint Far, uint Near, uint Rim)[] Tone =
    [
        (0xFF2A5560, 0xFF1F4A34, 0xFF4E9A50), (0xFF4A6890, 0xFF2C4668, 0xFFD8ECFF), (0xFF40345C, 0xFF251C38, 0xFF7A62A8), (0xFF5C2420, 0xFF30141A, 0xFFE06030),
        (0xFF1F5A78, 0xFF12405A, 0xFF50C8D8), (0xFF6474A8, 0xFF8C9CC8, 0xFFFFFFFF), (0xFF14463C, 0xFF0C2C28, 0xFF30C080), (0xFF3A2468, 0xFF1C1038, 0xFFD060E8),
    ];
    static uint Hash(int x) { uint h = (uint)x * 2654435761u; h ^= h >> 15; h *= 2246822519u; return h ^ h >> 13; }
    static double R(int x) => (Hash(x) & 0xFFFF) / 65536.0;
    static double Noise(double x, int seed) { int i = (int)Math.Floor(x); double f = x - i; f = f * f * (3 - 2 * f); return R(i * 31 + seed) * (1 - f) + R((i + 1) * 31 + seed) * f; }

    /// <summary>Höhe der Silhouette über der Leiste in Kunst-Pixeln</summary>
    static double Far(int a, double x)
    {
        double Peaks(int gap, double lo, double hi, double slope) { double m = 0; int k = (int)Math.Floor(x / gap); for (int i = k - 2; i <= k + 2; i++) { double c = (i + .2 + R(i * 7 + a) * .6) * gap, h = lo + R(i * 13 + a) * (hi - lo); m = Math.Max(m, h - Math.Abs(x - c) * slope * (.8 + R(i * 3) * .4)); } return m; }
        double Blocks(int gap, double lo, double hi) { int i = (int)Math.Floor(x / gap); double o = x - i * gap; int w = gap / 2 + (int)(R(i + a * 9) * gap * .4); if (o >= w) return 0; double h = lo + R(i * 5 + a) * (hi - lo); return h + (o % 4 < 2 ? 2 : 0); }
        return a switch
        {
            0 => 8 + Noise(x / 46.0, 1) * 15, 1 => Math.Max(6, Peaks(44, 14, 30, .8)), 2 => Math.Max(5 + Noise(x / 30.0, 2) * 5, Blocks(38, 9, 22)), 3 => Math.Max(6 + Noise(x / 12.0, 3) * 5, Math.Min(25, Peaks(74, 26, 32, 1.15))),
            4 => 8 + Noise(x / 34.0, 4) * 12, 5 => Math.Max(6 + Noise(x / 26.0, 5) * 8, Blocks(52, 14, 28)), 6 => 12 + Noise(x / 17.0, 6) * 13 + Noise(x / 5.0, 7) * 3, _ => Math.Max(4 + Noise(x / 24.0, 8) * 5, Peaks(30, 8, 30, 2.6)),
        };
    }
    static double Near(int a, double x)
    {
        double Stamp(int gap, Func<int, double, double> shape) { double m = 0; int k = (int)Math.Floor(x / gap); for (int i = k - 1; i <= k + 1; i++) if (R(i * 11 + a * 3) > .22) m = Math.Max(m, shape(i, x - (i + .2 + R(i * 17 + a) * .6) * gap)); return m; }
        double ground = 2 + Noise(x / 20.0, a + 20) * 4;
        double top = a switch
        {
            0 => Stamp(24, (i, d) => { double r = 4 + R(i) * 4; return Math.Abs(d) < r ? 5 + R(i * 3) * 4 + Math.Sqrt(r * r - d * d) : 0; }),
            1 => Stamp(15, (i, d) => { double h = 9 + R(i) * 8, y = h - Math.Abs(d) * 2.6; return y > 0 ? y + ((int)Math.Abs(d) % 2 == 0 ? 0 : -1) : 0; }),
            2 => Stamp(22, (i, d) => R(i) < .55 ? Math.Abs(d) < 3 ? 7 + R(i * 2) * 3 - (Math.Abs(d) > 2 ? 1.5 : 0) : 0 : Math.Abs(d) < .6 ? 15 : Math.Abs(d) is > 2 and < 3 ? 12 : Math.Abs(d) is > 3 and < 4.4 ? 9 : 0),
            3 => Stamp(17, (i, d) => 6 + R(i) * 9 - Math.Abs(d + 1) * 1.7),
            4 => Stamp(14, (i, d) => (int)Math.Abs(d) is 0 or 2 or 4 ? 6 + R(i + (int)d) * 7 - Math.Abs(d) * .5 : 0),
            5 => Stamp(20, (i, d) => { double r = 6 + R(i) * 6; return Math.Abs(d) < r ? 2 + Math.Sqrt(r * r - d * d) * .8 : 0; }),
            6 => Stamp(16, (i, d) => { double r = 3 + R(i) * 4; return Math.Abs(d) < r ? 6 + R(i * 3) * 6 + Math.Sqrt(r * r - d * d) * .6 : Math.Abs(d) < r + 2 ? 5 : 0; }),
            _ => Stamp(19, (i, d) => Math.Abs(d) < 2.5 ? 5 + R(i) * 10 - (d + 2.5) * 1.6 : 0),
        };
        return Math.Max(ground, top);
    }

    public unsafe void Load(Canvas c, Terrain t, int act, DungeonDef? dun, int mode, double veil = 1, double roll = 0)
    {
        int theme = dun == null ? -1 : dun.Theme; long off = mode == 0 ? 0 : Off(roll, 1, t.Scale);
        if (_px == null || !ReferenceEquals(_t, t) || _act != act || _mode != mode || _theme != theme || _veil != veil || _off != off || _px.Length != c.W * c.H)
        {
            _t = t; _act = act; _mode = mode; _theme = theme; _veil = veil; _off = off; if (_px?.Length != c.W * c.H) _px = new uint[c.W * c.H]; else Array.Clear(_px); fixed (uint* p = _px) Paint(new Canvas((IntPtr)p, c.W, c.H), t, act, dun, mode, roll);
        }
        _px.AsSpan().CopyTo(new Span<uint>(c._p, c.W * c.H));
    }
    unsafe void Paint(Canvas c, Terrain t, int act, DungeonDef? dun, int mode, double roll)
    {
        if (mode == 0) return; int s = t.Scale, n = t.H.Length; var a = Data.Acts[act]; var tone = Tone[act]; int baseY = t.BarTop + 4;
        if (mode == 2)
        {
            int deep = Math.Min(Band.Rows - 1, (t.GroundY - baseY) / s + 40), key = (act * 16 + (dun?.Theme ?? 9)) * 1000 + deep; void Layer(Band b, double pace, Func<int, uint[], int, int> paint)
            {
                b.Fit(n + 2, key); Each(n, s, Off(roll, pace, s), (x, w, px, pw) =>
                {
                    int floor = t.GroundY - (int)(t.H[x] * s); if (t.H[x] > 0 && !float.IsNaN(t.DropAt(x))) floor += (int)t.DropAt(x); int i = b.Col(w, paint), top = baseY - b.High[i] * s;
                    int end = Math.Min(c.H, Math.Min(floor, top + Band.Rows * s)), to = Math.Min(c.W, px + pw); uint faint = (uint)(_veil * 256);
                    for (int y = Math.Max(0, top); y < end; y++) { uint q = b.Px[i * Band.Rows + (y - top) / s]; if (q == 0) continue; uint* line = c._p + y * c.W; if (y < t.BarTop && faint < 256) q = Canvas.Dim(q, faint); for (int xx = px; xx < to; xx++) line[xx] = line[xx] == 0 ? q : Canvas.Over(q, line[xx]); }
                });
            }
            if (dun != null) Layer(_far, WallPace, (w, o, at) => Scenery.Column(dun.Theme, w, o, at, Band.Rows, deep - 38));
            else { Layer(_far, FarPace, (w, o, at) => Ridge(act, false, w, o, at, deep - 38)); Layer(_mid, MarkPace, (w, o, at) => Scenery.Mark(act, w, o, at, Band.Rows)); Layer(_near, NearPace, (w, o, at) => Ridge(act, true, w, o, at, deep - 38)); }
        }
        var floorC = dun != null ? Scenery.Floor(dun.Theme) : default; Each(n, s, Off(roll, 1, s), (x, w, px, pw) =>
        {
            uint h = Hash(w + act * 977); uint lit = dun != null ? floorC.Lit : Sprites.Mix(a.Grass, 0xFFFFFFFF, .28), mid = dun != null ? floorC.Mid : a.Grass, dark = dun != null ? floorC.Dark : Sprites.Mix(a.Grass, 0xFF10182A, .48);
            if (t.H[x] <= .01f)
            {
                uint g = dun != null ? floorC.Mid : a.Ground, gd = dun != null ? floorC.Dark : a.GroundDark;
                int bump = dun != null ? 0 : (int)(Noise(w / 7.0, act + 50) * 2.4); c.Rect(px, t.GroundY - bump * s, pw, s, h % 4 == 0 ? mid : lit); c.Rect(px, t.GroundY + (1 - bump) * s, pw, (bump + 1) * s, h % 3 == 0 ? dark : mid);
                c.Rect(px, t.GroundY + s, pw, s, h % 6 == 0 ? Sprites.Mix(g, 0xFFFFFFFF, .2) : g); c.Rect(px, t.GroundY + 2 * s, pw, s, h % 5 == 0 ? g : gd); if (dun == null && h % 9 == 0) c.Rect(px, t.GroundY - (bump + 1 + (int)(h / 9 % 2)) * s, pw, 2 * s, mid);
                return;
            }
            float drop = t.DropAt(x); if (float.IsNaN(drop) || drop > 9 * s / 3f) return; int y = t.GroundY - (int)(t.H[x] * s) + (int)drop;
            if (dun != null) { c.Rect(px, y, pw, s, w % 7 == 0 ? dark : h % 5 == 0 ? lit : mid); if (w % 7 != 0) c.Rect(px, y + s, pw, s, dark, .7); return; }
            // Bewuchs: läuft an den Rändern dünn aus, Halme stehen einzeln und hängen über die Kante
            double thick = Noise(w / 11.0, act + 70) * 4.6 + Noise(w / 3.0, act + 90) * 1.6 - 1.7; if (thick < .35) return; int down = Math.Min(4, (int)Math.Ceiling(thick * (.6 + (h & 255) / 255.0 * .6))), up = thick > 1 && h % 3 == 0 ? act is 0 or 6 ? 1 + (int)(h / 3 % 2) : 1 : 0;
            for (int k = -up; k < down; k++) c.Rect(px, y + k * s, pw, s, k < 0 || k == 0 && up == 0 ? lit : k == down - 1 && down > 1 ? dark : mid, k == down - 1 && down > 2 ? .85 : 1);
        });
        if (dun != null) return;
        foreach (var (w, px, i, gy) in Props(t, act, roll)) { var sp = Sprites.Prop(act, i); c.Sprite(sp, px - sp.W * s / 2, gy - (sp.H - 1) * s, s, Hash(w) % 5 < 2); }
    }
    /// <summary>Was am Wegrand steht: Stelle in der Welt, Pixel auf der Leiste, Sorte und Höhe. In tiefen Lücken steht mehr. Über schmale Fugen gleitet es hinweg.</summary>
    static System.Collections.Generic.IEnumerable<(int W, int Px, int Kind, int Y)> Props(Terrain t, int act, double roll)
    {
        int s = t.Scale, n = t.H.Length, off = (int)Off(roll, 1, s);
        for (int w = 12 + Math.Max(0, off / s / 11 - 3) * 11; w * s - off < (n + 14) * s; w += 11)
        {
            uint h = Hash(w * 7 + act * 131); int px = w * s - off, x = px / s; if (x < -14) continue; float top = 0; for (int k = -3; k <= 3; k++) top = Math.Max(top, t.At(x + k)); if (h % (top <= .01f ? 2u : 6u) == 0) yield return (w, px, (int)(h / 16 % 3), t.GroundY - (int)(top * s));
        }
    }
    static double Fbm(double x, double y) => Sculpt.Noise(x, y) * .55 + Sculpt.Noise(x * 2.1, y * 2.1) * .3 + Sculpt.Noise(x * 4.3, y * 4.3) * .15;
    /// <summary>Farbe eines Berg-, Wald- oder Ruinenpunkts: Hänge zum Licht sind hell, nach unten liegt Dunst.</summary>
    static uint RidgeColor(int act, bool near, double u, double k, double h, double slope, double joint = .4)
    {
        var t = Tone[act]; uint body = near ? t.Near : t.Far; double rock = Fbm(u * .5 + k * (slope > 0 ? .3 : -.3), k * .42) - .5, l = Math.Clamp(slope * .55 + rock * 1.5, -1, 1);
        uint c = l > 0 ? Sprites.Mix(body, t.Rim, Math.Round(l * 6) / 6 * (near ? .42 : .5)) : Sprites.Mix(body, 0xFF0A0816, Math.Round(-l * 6) / 6 * .55);
        if (!near && act is 2 or 5 && h > 9)
        {
            int row = (int)(k / 3); double fx = u + row % 2 * 3, bx = fx - Math.Floor(fx / 6) * 6, by = k - row * 3; c = Sprites.Mix(body, bx < joint || by < joint ? 0xFF0A0816 : t.Rim, bx < joint || by < joint ? .55 : Math.Clamp(.12 + rock * .9 + (by < .9 ? .14 : 0) + (Sculpt.Hash((int)Math.Floor(fx / 6), row) - .5) * .2, 0, .6));   // Mauerwerk
        }
        if (k < .7) c = Sprites.Mix(c, t.Rim, .6); if (!near) { if (act == 1 && k < h - 15 - rock * 9) c = Sprites.Mix(c, 0xFFF4FAFF, l > -.1 ? .88 : .5); if (act == 3 && h >= 25 && k < 2) c = 0xFFFF8A30; if (act == 3 && h > 18 && Math.Abs(rock) < .018) c = 0xFFFF6A20; if (act == 5 && h > 14 && (int)u % 5 is 2 && (int)k % 6 is 4 or 5 && k < h - 3 && Hash((int)u * 3 + (int)k / 6) % 3 == 0) c = 0xFFFFE08A; }
        return Sprites.Mix(c, Sprites.Mix(t.Far, t.Rim, .22), Math.Clamp((k - h * .45) / Math.Max(6, h), 0, 1) * (near ? .3 : .5));
    }
    static int Ridge(int act, bool near, int u, uint[] o, int at, int deep)
    {
        double Zone(double x) => .45 + Noise(x / (near ? 70.0 : 110.0), act + (near ? 300 : 320)) * .85; double F(double x) => near ? Near(act, x) * Zone(x) + Sculpt.Noise(x * 1.7, 3) * .9 : Far(act, x) * Zone(x) + (Sculpt.Noise(x * .9, 9) - .5) * 1.6; double h = F(u), slope = Math.Clamp(F(u + .8) - F(u - .8), -1.6, 1.6);
        for (int k = 0; k < Math.Min(Band.Rows, (int)h + deep); k++) o[at + k] = Canvas.Premul(RidgeColor(act, near, u, k, h, slope, 1), (near ? .9 : .62) * (.75 + .25 * Math.Min(1, k / 6.0))); return (int)h;
    }
    /// <summary>Behauene Mauer mit Fasen, Rissen, Pfeilern und dunklen Nischen. up = Höhe über dem Boden, dn = Abstand von oben</summary>
    static uint Stone(DungeonDef d, double u, double up, double dn, double joint = .3)
    {
        uint stone = Sprites.Mix(0xFF4A4458, d.Color, .13), dark = Sprites.Mix(0xFF100C18, d.Color, .05), light = Sprites.Mix(0xFFB8B0C8, d.Color, .2); double n = Fbm(u * .7, up * .7) - .5, pu = ((u % 58) + 58) % 58;
        double ax = Math.Abs(pu - 33), arch = 16 - (ax < 9.4 ? (9.4 - Math.Sqrt(Math.Max(0, 88.4 - ax * ax))) * .9 : 99);
        if (ax < 8.4 && up < arch - 1.6) return Sprites.Mix(0xFF07050C, d.Color, Math.Max(0, .10 - up * .008)); if (ax < 10 && up < arch + .6) { double a = Math.Atan2(up - 6, pu - 33) * 5; bool j = Math.Abs(a - Math.Round(a)) < .08; return j ? dark : Sprites.Mix(stone, light, .3 + n * .8); }
        if (pu < 7) { double q = (pu - 3.5) / 3.5, l = -q * .55 + .25 + n * .7; if (up % 9 < .35) l = -1; if (dn < 3) l += .3; return l > 0 ? Sprites.Mix(stone, light, Math.Min(.8, l)) : Sprites.Mix(stone, dark, Math.Min(1, -l)); }
        int row = (int)Math.Floor(up / 4); double bx = u + (row % 2 == 0 ? 0 : 5), fx = bx - Math.Floor(bx / 10) * 10, fy = up - row * 4; if (fx < joint || fy < joint) return dark;
        double lum = (Sculpt.Hash((int)Math.Floor(bx / 10), row) - .5) * .5 + n * .9 - .12; if (fy >= 4 - Math.Max(.4, joint) || fx < joint * 2) lum += .4; if (fy < joint * 2 || fx >= 10 - Math.Max(.4, joint)) lum -= .3; if (dn < .5) lum += .5; if (Math.Abs(Fbm(u * .35 + 40, up * .35) - .5) < .012) lum -= .6;
        return lum > 0 ? Sprites.Mix(stone, light, Math.Min(.8, Math.Round(lum * 8) / 8)) : Sprites.Mix(stone, dark, Math.Min(1, Math.Round(-lum * 8) / 8));
    }
    /// <summary>Gemalte Bühne für das Menü: Himmel, Mond, Lichtstrahlen, Bergketten, Steinboden</summary>
    public static uint[] Vista(int w, int h, int act, DungeonDef? dun, int seed, double ground = .2)
    {
        var o = new uint[w * h]; var t = Tone[act]; uint glow = dun?.Color ?? t.Rim; int gy = (int)(h * (1 - ground)); double mx = w * (.28 + R(seed) * .44), my = h * .3, mr = h * .15;
        for (int x = 0; x < w; x++)
        {
            double u = x + seed * 311, f = Far(act, u * .8) * h / 62.0, m = Near(act, u * .8 + 90) * h / 60.0, sf = Far(act, u * .8 + .8) - Far(act, u * .8 - .8), sm = Near(act, u * .8 + 90.8) - Near(act, u * .8 + 89.2);
            for (int y = 0; y < h; y++)
            {
                uint c; double v = (double)y / h, dx = x - mx, dy = y - my, d = Math.Sqrt(dx * dx + dy * dy), n = Fbm(u * .035 + v * 2, y * .07);
                if (y >= gy)
                {
                    double p = (y - gy + 1.0) / (h - gy), z = 1 / (p + .25), wx = (x - w / 2.0) * z * .16, wy = z * 9; double fx = wx + ((int)Math.Floor(wy) % 2) * .5 - Math.Floor(wx + ((int)Math.Floor(wy) % 2) * .5), fy = wy - Math.Floor(wy); double l = .3 + n * .5 - (fx < .05 || fy < .1 ? .4 : 0) + (y == gy ? .5 : 0);
                    l += Math.Exp(-dx * dx / (w * h * .22)) * .3; c = Sprites.Mix(0xFF0A0710, Sprites.Mix(0xFF6A6070, glow, .3), Math.Clamp(l, 0, 1)); o[y * w + x] = c; continue;
                }
                if (dun != null) { c = Stone(dun, u * .55 + 4, (gy - y) * 30.0 / h, 9); double tx = (u * .55 + 4) % 58 - 3.5, ty = (gy - y) * 30.0 / h - 15, g = Math.Exp(-(tx * tx + ty * ty) / 60); c = Sprites.Mix(Sprites.Mix(c, 0xFF08060E, .45), Sprites.Mix(0xFFFFB050, dun.Color, .4), g * .75); o[y * w + x] = c; continue; }
                c = Sprites.Mix(Sprites.Mix(0xFF0A0818, t.Near, .35), Sprites.Mix(t.Far, t.Rim, .5), Math.Pow(v / (1 - ground), 1.5) * .95); c = Sprites.Mix(c, Sprites.Mix(t.Rim, 0xFFFFFFFF, .3), Math.Max(0, n - .5) * .7); if (Hash(x * 7919 + y * 104729) % 420 == 0 && v < .45) c = Sprites.Mix(c, 0xFFFFFFFF, .7);
                c = Sprites.Mix(c, Sprites.Mix(t.Rim, 0xFFFFF4D8, .6), Math.Min(.8, Math.Exp(-Math.Max(0, d - mr) / (h * .16)) * .6)); if (d < mr) c = Sprites.Mix(0xFFFFF6E0, t.Rim, .1 + Math.Max(0, Fbm(dx * .13 + 9, dy * .13) - .45) * 1.6);
                double ray = Math.Atan2(dx, dy + h * .5) * 9 + seed; c = Sprites.Mix(c, t.Rim, Math.Pow(.5 + .5 * Math.Sin(ray * 2), 5) * .16 * v);
                double kf = y - (gy - f), km = y - (gy - m); if (kf >= 0) c = Sprites.Mix(RidgeColor(act, false, u * .8, kf * 62.0 / h, f * 62.0 / h, sf), Sprites.Mix(t.Far, t.Rim, .4), .28); if (km >= 0) c = RidgeColor(act, true, u * .8 + 90, km * 60.0 / h, m * 60.0 / h, sm); o[y * w + x] = c;
            }
        }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double a = Math.Abs(x * 2.0 / w - 1), b = Math.Abs(y * 2.0 / h - 1), q = Math.Pow(a, 6) * .75 + Math.Pow(b, 5) * .45; o[y * w + x] = Sprites.Mix(o[y * w + x], 0xFF070508, Math.Min(.85, q)); }
        return o;
    }
    static void Shine(Canvas c, System.Collections.Generic.IEnumerable<(int W, int Up, uint C, int R)> lamps, long off, int s, int n, int baseY, double time, double a)
    {
        foreach (var (w, up, col, r) in lamps) { long px = (long)w * s - off; if (px < -r * s || px > (n + r) * s) continue; double f = Math.Sin(time * 9 + w) * .5 + Math.Sin(time * 5.3 + w * 2) * .5; c.Glow((int)px, baseY - up * s, r, r, s, col, (.34 + .05 * f) * a); }
    }
    /// <summary>Bewegtes Licht: Fackeln, Kristalle, Lava, Fenster</summary>
    public static void Lights(Canvas c, Terrain t, int act, DungeonDef? dun, int mode, double time, double roll = 0)
    {
        if (mode == 0) return; int s = t.Scale, n = t.H.Length, baseY = t.BarTop + 4;
        if (dun != null)
        {
            if (mode == 2) Shine(c, Scenery.Lamps(true, dun.Theme, (int)(Off(roll, WallPace, s) / s), (int)(Off(roll, WallPace, s) / s) + n), Off(roll, WallPace, s), s, n, baseY, time, 1);
            return;
        }
        if (mode == 2) Shine(c, Scenery.Lamps(false, act, (int)(Off(roll, MarkPace, s) / s), (int)(Off(roll, MarkPace, s) / s) + n), Off(roll, MarkPace, s), s, n, baseY, time, .7);
        foreach (var (x, px, i, gy) in Props(t, act, roll))
        {
            var (col, r) = (act, i) switch { (1, 0) => (0xFF50C8FFu, 7), (2, 1) => (0xFFFFA040u, 9), (3, 1) => (0xFFFF6020u, 9), (5, 1) => (0xFFFF4050u, 5), (5, 2) => (0xFF60F0C0u, 5), (6, 0) => (0xFF50F0E0u, 8), (7, 0) => (0xFFFF70D0u, 7), (7, 1) => (0xFFB060FFu, 8), _ => (0u, 0) };
            if (r > 0) c.Glow(px, gy - 4 * s, r, r, s, col, .28 + .08 * Math.Sin(time * (act == 2 ? 9 : 2.5) + x));
        }
    }
}
