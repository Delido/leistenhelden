using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Fläche einer Form, nur so groß wie nötig, mit einem Rand von zwei Bildpunkten</summary>
sealed class Mask(int x, int y, int w, int h) { public readonly int X = x, Y = y, W = w, H = h; public readonly bool[] B = new bool[Math.Max(0, w * h)]; }

/// <summary>
/// Zeichnet große Figuren aus gewölbten Platten. Jede Form bekommt ihre Wölbung aus dem Abstand zum Rand, daraus Licht, Glanz und einen Schatten auf alles darunter.
/// Farbreihen haben sieben Stufen von dunkel nach hell.
/// </summary>
sealed class Clay
{
    public const int W = 180, H = 162; public readonly int Wd, Hd; public readonly uint[] Px; public readonly float[] Glow; public double Dx, Dy;   // Dx, Dy verschieben alles Folgende
    /// <summary>Bildpunkte je Einheit und Lage des Nullpunkts. Unter 1 wird vereinfacht: keine haarfeinen Linien, ruhigere Flächen, Kontur nur außen kräftig</summary>
    public readonly double Z, Sx, Sy; public readonly bool Small;
    /// <summary>Tilt neigt alles über dem Boden, Flow weht alles unterhalb der Schultern nach hinten, Dark dunkelt ab, Ink ist eine eigene Farbe für die Kontur, Fat streckt in die Breite, Bulk macht Arme und Beine dicker, Low staucht die Höhe über Floor und lässt alles, was mit Grow vergrößert ist, in Form</summary>
    public double Tilt, Flow, Dark, Fat = 1, Bulk = 1, Low = 1, Floor, Waft, Wave; public uint Ink; double _g = 1, _gx, _gy;
    public Clay(int w = W, int h = H, double z = 1, double sx = 0, double sy = 0, bool small = false) { Wd = w; Hd = h; Z = z; Sx = sx; Sy = sy; Small = small || z < 1; Px = new uint[w * h]; Glow = new float[w * h]; }
    /// <summary>Alles Folgende um einen Punkt vergrößern</summary>
    public void Grow(double g, double x = 0, double y = 0) { _g = g; _gx = x; _gy = y; }
    double S => Z * _g;
    /// <summary>Waft hebt alles unterhalb der Schultern wie im Fahrtwind an, Wave lässt es dabei flattern</summary>
    (double X, double Y) At(double x, double y) { double y0 = y; if (Waft != 0 && y > 55) y -= Waft * (y - 55) * (1 + .4 * Math.Sin(Wave + (y0 - 55) * .045)); x = _gx + (x - _gx) * _g; y = _gy + (y - _gy) * _g; if (Fat != 1) x = 81 + (x - 81) * Fat; return ((x + Dx + Tilt * (143 - y) - Flow * Math.Max(0, y0 - 55)) * Z + Sx, (Low == 1 ? y + Dy : _g == 1 ? Floor + (y + Dy - Floor) * Low : Floor + (_gy + Dy - Floor) * Low + y - _gy) * Z + Sy); }
    /// <summary>Einzelne Bildpunkte, für Augen und Glanz in kleinen Figuren</summary>
    public void Dot(double x, double y, uint c, int w = 1, int h = 1, int ox = 0, int oy = 0) { var (a, b) = At(x, y); int x0 = (int)Math.Floor(a) + ox, y0 = (int)Math.Floor(b) + oy; for (int i = 0; i < h; i++) for (int k = 0; k < w; k++) if (x0 + k >= 0 && y0 + i >= 0 && x0 + k < Wd && y0 + i < Hd) Px[(y0 + i) * Wd + x0 + k] = c | 0xFF000000; }
    static readonly double[] Bay = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5]; static double By(int x, int y) => Bay[(y & 3) * 4 + (x & 3)] / 16 - .47;

    // ---------- Farben ----------
    public static uint[] R(params uint[] c) { var o = new uint[c.Length]; for (int i = 0; i < c.Length; i++) o[i] = c[i] | 0xFF000000; return o; }
    /// <summary>Sieben Stufen aus vier Farben, hell nach dunkel</summary>
    public static uint[] Four(uint a, uint b, uint c, uint d, double deep = 0) { if (deep > 0) (a, b, c, d) = (Rich(a, deep), Rich(b, deep), Rich(c, deep), Rich(d, deep)); return [Sprites.Mix(d, 0xFF08050E, .6), Sprites.Mix(d, 0xFF08050E, .15), c, Sprites.Mix(b, c, .45), b, a, Sprites.Mix(a, 0xFFFFFFFF, .6)]; }
    public static uint[] Three(uint a, uint b, uint c) => [Sprites.Mix(c, 0xFF0C0818, .7), Sprites.Mix(c, 0xFF0C0818, .35), c, Sprites.Mix(b, c, .45), b, a, 0xFFFFFFFF];
    public static uint[] Jewel(uint c) => [Sprites.Mix(c, 0xFF08050E, .8), Sprites.Mix(c, 0xFF08050E, .55), Sprites.Mix(c, 0xFF08050E, .25), c, Sprites.Mix(c, 0xFFFFFFFF, .35), Sprites.Mix(c, 0xFFFFFFFF, .7), 0xFFFFFFFF];
    /// <summary>Kräftiger und dunkler, damit helle Stoffe nicht wie Bonbons wirken</summary>
    static uint Rich(uint c, double g) { uint Q(int s) => (uint)(Math.Pow((c >> s & 255) / 255.0, 1 + g) * 255) << s; return 0xFF000000 | Q(16) | Q(8) | Q(0); }

    // ---------- Formen ----------
    public Mask Poly(params double[] p)
    {
        p = (double[])p.Clone(); for (int i = 0; i < p.Length; i += 2) (p[i], p[i + 1]) = At(p[i], p[i + 1]);
        double x0 = 9999, y0 = 9999, x1 = -9999, y1 = -9999; for (int i = 0; i < p.Length; i += 2) { x0 = Math.Min(x0, p[i]); x1 = Math.Max(x1, p[i]); y0 = Math.Min(y0, p[i + 1]); y1 = Math.Max(y1, p[i + 1]); }
        var m = Box(x0, y0, x1, y1); int all = m.W * m.H; var n = Borrow<byte>(all); var cut = new List<double>();
        for (int s = 0; s < m.H * 4; s++)
        {
            double yy = m.Y + (s + .5) / 4; cut.Clear(); for (int a = 0, b = p.Length - 2; a < p.Length; b = a, a += 2) if (p[a + 1] > yy != p[b + 1] > yy) cut.Add((p[b] - p[a]) * (yy - p[a + 1]) / (p[b + 1] - p[a + 1]) + p[a] - m.X);
            cut.Sort(); for (int i = 0; i + 1 < cut.Count; i += 2) { int f = Math.Max(0, (int)Math.Ceiling(cut[i] * 4 - .5)), t = Math.Min(m.W * 4 - 1, (int)Math.Ceiling(cut[i + 1] * 4 - .5) - 1); for (int q = f; q <= t; q++) n[s / 4 * m.W + q / 4]++; }
        }
        for (int i = 0; i < all; i++) m.B[i] = n[i] > 7; Back(n); return m;
    }
    /// <summary>Runde Form durch alle Punkte. sharp = Nummern der Ecken, die spitz bleiben</summary>
    public Mask Curve(int[] sharp, params double[] p)
    {
        int n = p.Length / 2; var o = new List<double>(n * 20); bool Hard(int i) => Array.IndexOf(sharp, i) >= 0;
        for (int i = 0; i < n; i++)
        {
            int a = (i + n - 1) % n, c = (i + 1) % n, d = (i + 2) % n; double hb = Hard(i) ? 0 : .5, hc = Hard(c) ? 0 : .5;
            for (int k = 0; k < 10; k++) { double t = k / 10.0, t2 = t * t, t3 = t2 * t, e = 2 * t3 - 3 * t2 + 1, f = t3 - 2 * t2 + t, g = -2 * t3 + 3 * t2, h = t3 - t2; for (int q = 0; q < 2; q++) o.Add(e * p[i * 2 + q] + f * (p[c * 2 + q] - p[a * 2 + q]) * hb + g * p[c * 2 + q] + h * (p[d * 2 + q] - p[i * 2 + q]) * hc); }
        }
        return Poly(o.ToArray());
    }
    /// <summary>Kette aus Punkten x, y, Radius</summary>
    public Mask Chain(params double[] p)
    {
        p = (double[])p.Clone(); for (int i = 0; i < p.Length; i += 3) { (p[i], p[i + 1]) = At(p[i], p[i + 1]); p[i + 2] *= S * Bulk; }
        double x0 = 9999, y0 = 9999, x1 = -9999, y1 = -9999; for (int i = 0; i < p.Length; i += 3) { x0 = Math.Min(x0, p[i] - p[i + 2]); x1 = Math.Max(x1, p[i] + p[i + 2]); y0 = Math.Min(y0, p[i + 1] - p[i + 2]); y1 = Math.Max(y1, p[i + 1] + p[i + 2]); }
        var m = Box(x0, y0, x1, y1); if (p.Length == 3) p = [p[0], p[1], p[2], p[0], p[1] + .01, p[2]];
        for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
        {
            double a = m.X + x + .5, b = m.Y + y + .5; for (int i = 0; i + 5 < p.Length; i += 3) { double dx = p[i + 3] - p[i], dy = p[i + 4] - p[i + 1], t = Math.Clamp(((a - p[i]) * dx + (b - p[i + 1]) * dy) / (dx * dx + dy * dy + 1e-9), 0, 1), r = p[i + 2] + (p[i + 5] - p[i + 2]) * t, u = a - p[i] - dx * t, v = b - p[i + 1] - dy * t; if (u * u + v * v < r * r) { m.B[y * m.W + x] = true; break; } }
        }
        return m;
    }
    public Mask Ball(double x, double y, double rx, double ry = 0) { if (ry == 0) ry = rx; var p = new double[40]; for (int i = 0; i < 20; i++) { p[i * 2] = x + Math.Cos(i * Math.Tau / 20) * rx; p[i * 2 + 1] = y + Math.Sin(i * Math.Tau / 20) * ry; } return Poly(p); }
    Mask Box(double x0, double y0, double x1, double y1) { int a = Math.Max(0, (int)Math.Floor(x0) - 2), b = Math.Max(0, (int)Math.Floor(y0) - 2), c = Math.Min(Wd, (int)Math.Ceiling(x1) + 2), d = Math.Min(Hd, (int)Math.Ceiling(y1) + 2); return c <= a || d <= b ? new(0, 0, 0, 0) : new(a, b, c - a, d - b); }

    // ---------- Auftragen ----------
    /// <param name="wide">So weit vom Rand wölbt sich die Form, dann ist sie flach</param>
    /// <param name="metal">0 = Stoff, ab .5 = glänzendes Metall</param>
    /// <param name="flat">Kanten wie bei einem geschliffenen Stein</param>
    /// <param name="shade">Stärke des Schattens auf alles darunter</param>
    public void Put(Mask m, uint[] r, double wide = 6, double metal = .5, bool flat = false, bool line = true, double shade = .5, double tint = 0, double k = 1)
    {
        int w = m.W, h = m.H; if (w == 0) return; wide *= S; if (shade > 0) Drop(m, shade);
        var d = Far(m); var g = Borrow<float>(w * h); for (int i = 0; i < w * h; i++) { double u = Math.Min(1, d[i] / wide); g[i] = (float)((flat ? d[i] : Math.Sqrt(1 - (1 - u) * (1 - u)) * wide) * k); } Back(d); g = Soft(g, w, h, Small ? flat ? .55 : Math.Clamp(wide * .16, .55, 2.6) : flat ? .6 : 1);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int i = y * w + x; if (!m.B[i]) continue; double gx = (g[x < w - 1 ? i + 1 : i] - g[x > 0 ? i - 1 : i]) / 2, gy = (g[y < h - 1 ? i + w : i] - g[y > 0 ? i - w : i]) / 2, n = Math.Sqrt(gx * gx + gy * gy + 1), nx = -gx / n, ny = -gy / n, nz = 1 / n;
            double l = Math.Clamp(nx * -.52 + ny * -.62 + nz * .59, 0, 1), sp = metal > 0 ? Math.Pow(Math.Clamp(nx * -.33 + ny * -.42 + nz * .84, 0, 1), metal > .3 ? 26 : 8) * metal : 0, rim = Math.Clamp(nx * .8 + ny * .1 - .35, 0, 1) * (metal > .3 ? .75 : .3), v = Math.Clamp(.1 + l * .62 + sp * .5 + rim * .55 + tint - Dark, 0, 1) * (r.Length - 1);
            int X = m.X + x, Y = m.Y + y; Px[Y * Wd + X] = r[Math.Clamp((int)Math.Floor(v + By(X, Y) * (Small ? .2 : .55) + .5), 0, r.Length - 1)];
        }
        Back(g); if (!line) return; uint ink = Ink != 0 ? Ink : Sprites.Mix(r[0], 0xFF0C0816, .45);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; if (!m.B[i] && (x > 0 && m.B[i - 1] || x < w - 1 && m.B[i + 1] || y > 0 && m.B[i - w] || y < h - 1 && m.B[i + w])) { ref uint q = ref Px[(m.Y + y) * Wd + m.X + x]; q = Small && q != 0 && Ink == 0 ? Sprites.Mix(q, ink, .6) : ink; } }
    }
    /// <summary>Schatten der Form, nach rechts unten versetzt und weich</summary>
    void Drop(Mask m, double a)
    {
        int x0 = Math.Max(0, m.X - 2), y0 = Math.Max(0, m.Y - 1), x1 = Math.Min(Wd, m.X + m.W + 7), y1 = Math.Min(Hd, m.Y + m.H + 8), w = x1 - x0, h = y1 - y0; var s = Borrow<float>(w * h);
        for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) if (m.B[y * m.W + x]) { int X = m.X + x + (Small ? 1 : 2) - x0, Y = m.Y + y + (Small ? 1 : 3) - y0; if (X < w && Y < h) s[Y * w + X] = 1; }
        s = Soft(s, w, h, Small ? .6 : 1.5); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = s[y * w + x]; if (v < .03f) continue; int X = x0 + x, Y = y0 + y, i = Y * Wd + X, mx = X - m.X, my = Y - m.Y; if (Px[i] == 0 || mx >= 0 && my >= 0 && mx < m.W && my < m.H && m.B[my * m.W + mx]) continue; Px[i] = Sprites.Mix(Px[i], 0xFF000000, v * a); }
        Back(s);
    }
    /// <summary>Arbeitsfelder werden wiederverwendet, sonst entstünden je Figur fast 2 MB Abfall. Sie sind mindestens so groß wie verlangt und leer.</summary>
    static T[] Borrow<T>(int n) { var a = System.Buffers.ArrayPool<T>.Shared.Rent(n); Array.Clear(a, 0, n); return a; }
    static void Back<T>(T[] a) => System.Buffers.ArrayPool<T>.Shared.Return(a);
    /// <summary>Weichzeichnen. Das übergebene Feld ist danach verbraucht</summary>
    static float[] Soft(float[] g, int w, int h, double sig)
    {
        int r = (int)Math.Ceiling(sig * 2.5); var k = new float[2 * r + 1]; float sum = 0; for (int i = -r; i <= r; i++) sum += k[i + r] = (float)Math.Exp(-i * i / (2 * sig * sig)); for (int i = 0; i < k.Length; i++) k[i] /= sum; var t = Borrow<float>(w * h); var o = Borrow<float>(w * h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float s = 0; for (int i = -r; i <= r; i++) s += k[i + r] * g[y * w + Math.Clamp(x + i, 0, w - 1)]; t[y * w + x] = s; }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float s = 0; for (int i = -r; i <= r; i++) s += k[i + r] * t[Math.Clamp(y + i, 0, h - 1) * w + x]; o[y * w + x] = s; } Back(t); Back(g); return o;
    }
    /// <summary>Genauer Abstand jedes Punktes zum Rand der Form (Felzenszwalb)</summary>
    static float[] Far(Mask m)
    {
        int w = m.W, h = m.H, n = Math.Max(w, h) + 2; var f = Borrow<double>(w * h); for (int i = 0; i < w * h; i++) f[i] = m.B[i] ? 1e9 : 0; var line = new double[n]; var v = new int[n]; var z = new double[n + 1];
        void Pass(int at, int step, int len)
        {
            for (int i = 0; i < len; i++) line[i] = f[at + i * step]; int k = 0; v[0] = 0; z[0] = -1e20; z[1] = 1e20;
            for (int q = 1; q < len; q++) { double s; while (true) { s = (line[q] + q * q - line[v[k]] - v[k] * v[k]) / (2.0 * q - 2 * v[k]); if (s <= z[k] && k > 0) k--; else break; } if (s <= z[k]) { v[k] = q; z[k] = -1e20; z[k + 1] = 1e20; continue; } k++; v[k] = q; z[k] = s; z[k + 1] = 1e20; }
            k = 0; for (int q = 0; q < len; q++) { while (z[k + 1] < q) k++; f[at + q * step] = (q - v[k]) * (q - v[k]) + line[v[k]]; }
        }
        for (int x = 0; x < w; x++) Pass(x, w, h); for (int y = 0; y < h; y++) Pass(y * w, 1, w); var o = Borrow<float>(w * h); for (int i = 0; i < w * h; i++) o[i] = (float)Math.Min(99, Math.Sqrt(f[i])); Back(f); return o;
    }
    void Each(Mask m, Func<int, uint> f) { for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) if (m.B[y * m.W + x]) { int i = (m.Y + y) * Wd + m.X + x; Px[i] = f(i); } }
    public void Fill(Mask m, uint c) => Each(m, _ => c | 0xFF000000);
    /// <summary>Nur über Gezeichnetes lasieren</summary>
    public void Wash(Mask m, uint c, double a) => Each(m, i => Px[i] == 0 ? 0 : Sprites.Mix(Px[i], c, a));
    public void Line(uint c, double w, params double[] p) { if (Small) { if (w * S < .36) return; w = Math.Max(w, .55 / S); } var q = new double[p.Length / 2 * 3]; for (int i = 0; i < p.Length / 2; i++) { q[i * 3] = p[i * 2]; q[i * 3 + 1] = p[i * 2 + 1]; q[i * 3 + 2] = w; } Fill(Chain(q), c); }
    /// <summary>Schmale Borte oder Kante entlang der Punkte</summary>
    public void Trim(uint[] r, double w, params double[] p) { if (Small) { Line(r[w * S > .45 ? 5 : 4], w, p); return; } var q = new double[p.Length / 2 * 3]; for (int i = 0; i < p.Length / 2; i++) { q[i * 3] = p[i * 2]; q[i * 3 + 1] = p[i * 2 + 1]; q[i * 3 + 2] = w; } Put(Chain(q), r, 1.4, .6, shade: .35); }
    public void Lit(Mask m, float v = 1) { for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++) if (m.B[y * m.W + x]) Glow[(m.Y + y) * Wd + m.X + x] = v; }
}
