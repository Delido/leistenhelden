using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Stoffart einer Fläche: Metall spiegelt, Stoff streut, Glut leuchtet selbst.</summary>
enum Mat : byte { None, Cloth, Metal, Leather, Skin, Glow, Bone }

/// <summary>Beleuchtetes Relief für Monster und Gegenstände: Hauptlicht von links oben, farbiges Randlicht von rechts.</summary>
static class Sculpt
{
    // ---------- Beleuchtung ----------
    const double Lx = -.46, Ly = .72, Lz = .52;
    static double S01(double x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    public static uint Lit(uint col, double nx, double ny, double nz, Mat m, double shade, uint rim, double rimAmt, int steps = 9)
    {
        if (m == Mat.Glow) return Sprites.Mix(col, 0xFFFFFFFF, .35 + .4 * nz * nz);
        double d = Math.Max(0, nx * Lx + ny * Ly + nz * Lz), half = nx * -.27 + ny * .42 + nz * .87, l, sp;
        if (m == Mat.Metal) { double env = ny > .1 ? .55 + .45 * S01((ny - .1) * 1.6) : .28 + .3 * S01((-ny - .35) * 1.8); l = .42 * env + .62 * d; sp = Math.Pow(Math.Max(0, half), 26) * .95; }
        else { l = .24 + .82 * d; sp = m switch { Mat.Leather => Math.Pow(Math.Max(0, half), 14) * .22, Mat.Skin => Math.Pow(Math.Max(0, half), 8) * .1, Mat.Bone => Math.Pow(Math.Max(0, half), 16) * .4, _ => 0 }; }
        l = Math.Round(l * shade * steps) / steps; sp = Math.Round(sp * shade * 4) / 4;
        uint o = l < .62 ? Sprites.Mix(Dark(col), col, Math.Max(0, l / .62)) : Sprites.Mix(col, 0xFFFFF2CC, Math.Min(.55, (l - .62) * .95)); if (sp > 0) o = Sprites.Mix(o, 0xFFFFFFFF, Math.Min(.9, sp));
        double rr = Math.Pow(Math.Max(0, 1 - nz), 1.6) * Math.Max(0, nx * .9 + ny * .25) * rimAmt; if (rr > .16) o = Sprites.Mix(o, rim, Math.Min(.75, Math.Round(rr * 5) / 5));
        return o;
    }
    /// <summary>Schattenton: dunkler und ins Violette verschoben statt einfach schwarz</summary>
    static uint Dark(uint c) => Sprites.Mix((c >> 2 & 0x3F3F3F) | 0xFF000000, 0xFF1A1030, .5);
    public static uint[] Outline(uint[] o, int w, int h, int r, uint col)
    {
        var q = (uint[])o.Clone();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (o[y * w + x] != 0) continue; bool hit = false; for (int b = -r; b <= r && !hit; b++) for (int a = -r; a <= r; a++) { if (a * a + b * b > r * r + .5) continue; int xx = x + a, yy = y + b; if (xx >= 0 && yy >= 0 && xx < w && yy < h && o[yy * w + xx] >> 24 == 255) { hit = true; break; } }
                if (hit) q[y * w + x] = col;
            }
        return q;
    }

    /// <summary>Macht aus einem kleinen Textraster eine runde, beleuchtete Figur in beliebiger Auflösung.</summary>
    public static uint[] Relief(uint[] px, int gw, int gh, int w, int h, uint[] ramp, bool metal, uint rim)
    {
        double kx = (double)w / gw, ky = (double)h / gh; int n = w * h; var col = new uint[n]; var inside = new bool[n]; var lum = new double[n]; var hard = new bool[n];
        uint k = 0xFF1A1423; const double Sg = 1 / (2 * .2);
        int Fam(uint c) => c == 0 ? 0 : c == ramp[0] || c == ramp[1] || c == ramp[2] ? 1 : (int)c;
        var fam = new int[9]; var wt = new double[9];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double gx = (x + .5) / kx, gy = (y + .5) / ky; int cx = (int)gx, cy = (int)gy, m = 0;
                for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
                    { int xx = cx + a, yy = cy + b; uint c = xx < 0 || yy < 0 || xx >= gw || yy >= gh ? 0 : px[yy * gw + xx]; double dx = gx - xx - .5, dy = gy - yy - .5, g = Math.Exp(-(dx * dx + dy * dy) * Sg); int f = Fam(c), j = 0; while (j < m && fam[j] != f) j++; if (j == m) { fam[m] = f; wt[m++] = g; } else wt[j] += g; }
                int best = 0; for (int j = 1; j < m; j++) if (wt[j] > wt[best]) best = j; int i = y * w + x; if (fam[best] == 0) continue; inside[i] = true;
                double r = 0, gg = 0, bb = 0, ws = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int xx = cx + a, yy = cy + b; if (xx < 0 || yy < 0 || xx >= gw || yy >= gh) continue; uint c = px[yy * gw + xx]; if (Fam(c) != fam[best]) continue; double dx = gx - xx - .5, dy = gy - yy - .5, g = Math.Exp(-(dx * dx + dy * dy) * 1.1); r += (c >> 16 & 255) * g; gg += (c >> 8 & 255) * g; bb += (c & 255) * g; ws += g; }
                col[i] = 0xFF000000 | (uint)(r / ws) << 16 | (uint)(gg / ws) << 8 | (uint)(bb / ws); hard[i] = (uint)fam[best] == k; lum[i] = (r * .3 + gg * .6 + bb * .1) / ws / 255;
            }
        // Abstand zum Rand ergibt die Wölbung
        var d = new double[n]; const double Dg = 1.414; for (int i = 0; i < n; i++) d[i] = inside[i] ? 1e6 : 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; if (d[i] == 0) continue; double q = Math.Min(x > 0 ? d[i - 1] + 1 : 1, y > 0 ? d[i - w] + 1 : 1); q = Math.Min(q, x > 0 && y > 0 ? d[i - w - 1] + Dg : 1); q = Math.Min(q, x < w - 1 && y > 0 ? d[i - w + 1] + Dg : 1); d[i] = Math.Min(d[i], q); }
        double max = 1; for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) { int i = y * w + x; if (d[i] == 0) continue; double q = Math.Min(x < w - 1 ? d[i + 1] + 1 : 1, y < h - 1 ? d[i + w] + 1 : 1); q = Math.Min(q, x < w - 1 && y < h - 1 ? d[i + w + 1] + Dg : 1); q = Math.Min(q, x > 0 && y < h - 1 ? d[i + w - 1] + Dg : 1); d[i] = Math.Min(d[i], q); max = Math.Max(max, d[i]); }
        double R = Math.Min(max, 4.2 * kx); var ht = new double[n]; for (int i = 0; i < n; i++) if (inside[i]) { double q = 1 - Math.Min(1, d[i] / R); ht[i] = Math.Sqrt(1 - q * q) * R + (lum[i] - .5) * kx * 1.1 - (hard[i] ? 0 : 0); }
        int bl = Math.Max(1, (int)Math.Round(kx * .45)); for (int pass = 0; pass < 2; pass++) ht = Blur(ht, inside, w, h, bl);
        var o = new uint[n];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; if (!inside[i]) continue; if (hard[i]) { o[i] = col[i]; continue; }
                double HH(int xx, int yy) => xx < 0 || yy < 0 || xx >= w || yy >= h || !inside[yy * w + xx] ? ht[i] - 1.2 : ht[yy * w + xx]; double nx = (HH(x - 1, y) - HH(x + 1, y)) * .5, ny = (HH(x, y + 1) - HH(x, y - 1)) * .5;
                double tex = metal || kx < 2 ? 0 : (Noise(x / kx * 2.1, y / ky * 2.1) - .5) * .5; nx += tex; ny += tex * .6; double l = Math.Sqrt(nx * nx + ny * ny + .5); bool ramped = Fam(Near(px, gw, gh, (x + .5) / kx, (y + .5) / ky)) == 1;
                o[i] = Lit(col[i], nx / l, ny / l, .707 / l, metal && ramped ? Mat.Metal : Mat.Leather, 1.06 - .2 * y / h, rim, .8, 6);
            }
        return Outline(o, w, h, Math.Max(1, (int)Math.Round(kx * .3)), 0xFF17101F);
    }
    static uint Near(uint[] px, int w, int h, double x, double y) => px[Math.Clamp((int)y, 0, h - 1) * w + Math.Clamp((int)x, 0, w - 1)];
    static double[] Blur(double[] s, bool[] inside, int w, int h, int r)
    {
        var o = new double[s.Length]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; if (!inside[i]) continue; double a = 0; int c = 0; for (int b = -r; b <= r; b++) for (int q = -r; q <= r; q++) { int xx = x + q, yy = y + b; if (xx < 0 || yy < 0 || xx >= w || yy >= h || !inside[yy * w + xx]) continue; a += s[yy * w + xx]; c++; } o[i] = a / c; }
        return o;
    }
    public static double Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFF) / 65536.0; }
    public static double Noise(double x, double y) { int i = (int)Math.Floor(x), j = (int)Math.Floor(y); double f = S01(x - i), g = S01(y - j); return (Hash(i, j) * (1 - f) + Hash(i + 1, j) * f) * (1 - g) + (Hash(i, j + 1) * (1 - f) + Hash(i + 1, j + 1) * f) * g; }
}
