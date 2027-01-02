using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Pixelpinsel im Stil der Helden: vier harte Farbstufen, Licht von links oben, schwarze Kontur um jedes Teil.</summary>
sealed class Brush4
{
    public readonly int W, H; readonly uint[] _own; public uint[] Px => Soft?.Px ?? _own; readonly bool[] _m; public const uint K = 0xFF17101F; public int Floor, Ox, Oy; public bool NoLine;
    /// <summary>Bildpunkte je Kunst-Pixel. Ab 2 mit feiner Kontur, weicheren Farbstufen und runden Tupfern. Square = Tupfer bleiben eckig, wenn viele aneinander liegen</summary>
    public readonly int Fine; public bool Square;
    /// <summary>Gesetzt: alle Formen werden gewölbt, glänzend und mit Schatten gezeichnet wie die Helden</summary>
    public Clay? Soft;
    public void Mold() { Soft = new Clay(W, H, Fine, Ox * Fine, Oy * Fine, true); }
    static double Shine(uint[] r) => ReferenceEquals(r, Bosses.Steel) || ReferenceEquals(r, Bosses.Gold) ? .6 : ReferenceEquals(r, Bosses.Iron) ? .45 : ReferenceEquals(r, Bosses.Bone) ? .2 : ReferenceEquals(r, Bosses.Wood) || ReferenceEquals(r, Bosses.Snow) ? .05 : .22;
    /// <summary>Diese Farbe lassen Tupfer aus: den Glanz macht hier schon die Wölbung</summary>
    public uint Mute;
    void Mould(Mask m, uint[] r, double wide, double tint, bool line)
    {
        for (int i = Math.Max(0, Floor * Fine - m.Y) * m.W; i < m.B.Length; i++) m.B[i] = false;
        if (r[0] == r[3]) { if (line && !NoLine) Soft!.Put(m, [r[0], r[0], r[0], r[0]], 1, 0, shade: 0); else Soft!.Fill(m, r[0]); return; }
        Soft!.Put(m, Clay.Four(r[0], r[1], r[2], r[3]), Math.Max(.8, wide * Now.Z), Shine(r), line: line && !NoLine, shade: line ? .4 : 0, tint: tint);
    }
    double[] Moved(double[] p, int step) { var o = (double[])p.Clone(); for (int i = 0; i < p.Length; i += step) { o[i] = Zx(p[i]); o[i + 1] = Zy(p[i + 1]); if (step == 3) o[i + 2] = p[i + 2] * Now.Z; } return o; }
    uint Tone(uint[] r, double l) { if (Fine == 1) return r[l > .52 ? 0 : l > -.08 ? 1 : l > -.6 ? 2 : 3]; double t = Math.Clamp(l > .22 ? (.78 - l) / .56 : 1 + (.22 - l) / .56, 0, 3), q = Math.Round(t * 3) / 3; int i = Math.Min(2, (int)q); return Sprites.Mix(r[i], r[i + 1], q - i); }
    /// <summary>Kleinere Figur bei gleich dicker Kontur, verkleinert auf den Fußpunkt (18, 28)</summary>
    public double Zoom { get => Now.Z; set => Now = (value, 18 * (1 - value), 28 * (1 - value)); }
    /// <summary>Aktuelle Vergrößerung und Verschiebung. Around vergrößert alles Folgende um einen Punkt, danach Now zurücksetzen.</summary>
    public (double Z, double X, double Y) Now = (1, 0, 0); public void Around(double s, double x, double y) => Now = (Now.Z * s, Now.X + Now.Z * x * (1 - s), Now.Y + Now.Z * y * (1 - s));
    public double Zx(double x) => x * Now.Z + Now.X; public double Zy(double y) => y * Now.Z + Now.Y;
    public Brush4(int w, int h, int fine = 1) { Fine = fine; Floor = h - 1; W = w *= fine; H = h *= fine; _own = new uint[w * h]; _m = new bool[w * h]; }
    void Paint(double x0, double y0, double x1, double y1, Func<double, double, double> light, uint[] r, bool line)
    {
        x0 = Zx(x0); x1 = Zx(x1); y0 = Zy(y0); y1 = Zy(y1); x0 += Ox; x1 += Ox; y0 += Oy; y1 += Oy; int z = Fine, a = Math.Max(0, (int)Math.Floor(x0 * z) - 1), b = Math.Min(W - 1, (int)(x1 * z) + 2), t = Math.Max(0, (int)(y0 * z) - 1), u = Math.Min(Floor * z - 1, (int)(y1 * z) + 2); Array.Clear(_m); uint edge = z == 1 ? K : Sprites.Mix(r[3], K, .72);
        for (int y = t; y <= u; y++) for (int x = a; x <= b; x++) { double l = light(((x + .5) / z - Ox - Now.X) / Now.Z, ((y + .5) / z - Oy - Now.Y) / Now.Z); if (l < -90) continue; _m[y * W + x] = true; Px[y * W + x] = Tone(r, l); }
        if (!line || NoLine) return;
        for (int y = t; y <= Math.Min(H - 1, u + 1); y++) for (int x = a; x <= b; x++) { int i = y * W + x; if (!_m[i] && (x > 0 && _m[i - 1] || x < W - 1 && _m[i + 1] || y > 0 && _m[i - W] || y < H - 1 && _m[i + W])) Px[i] = edge; }
    }
    public void Ell(double cx, double cy, double rx, double ry, uint[] r, bool line = true) { if (Soft != null) { Mould(Soft.Ball(Zx(cx), Zy(cy), rx * Now.Z, ry * Now.Z), r, Math.Min(rx, ry) * .95, 0, line); return; } Paint(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) => { double u = (x - cx) / rx, v = (y - cy) / ry; return u * u + v * v > 1 ? -99 : -.62 * u - .85 * v + .05; }, r, line); }
    public void Limb(double x1, double y1, double r1, double x2, double y2, double r2, uint[] r, bool line = true)
    {
        if (Soft != null) { Mould(Soft.Chain(Moved([x1, y1, r1, x2, y2, r2], 3)), r, Math.Max(r1, r2), 0, line); return; }
        double m = Math.Max(r1, r2), dx = x2 - x1, dy = y2 - y1, ll = dx * dx + dy * dy + 1e-9;
        Paint(Math.Min(x1, x2) - m, Math.Min(y1, y2) - m, Math.Max(x1, x2) + m, Math.Max(y1, y2) + m, (x, y) => { double t = Math.Clamp(((x - x1) * dx + (y - y1) * dy) / ll, 0, 1), q = r1 + (r2 - r1) * t, u = (x - x1 - dx * t) / q, v = (y - y1 - dy * t) / q; return u * u + v * v > 1 ? -99 : -.62 * u - .85 * v + .05; }, r, line);
    }
    /// <summary>Gebogenes Teil aus mehreren Punkten x, y, Radius; ohne Kanten zwischen den Gliedern</summary>
    public void Curve(uint[] r, params double[] p)
    {
        if (Soft != null) { double big = 0; for (int i = 2; i < p.Length; i += 3) big = Math.Max(big, p[i]); Mould(Soft.Chain(Moved(p, 3)), r, big, 0, true); return; }
        Paint2(p, r);
    }
    void Paint2(double[] p, uint[] r)
    {
        double x0 = 999, y0 = 999, x1 = -999, y1 = -999; for (int i = 0; i < p.Length; i += 3) { x0 = Math.Min(x0, p[i] - p[i + 2]); x1 = Math.Max(x1, p[i] + p[i + 2]); y0 = Math.Min(y0, p[i + 1] - p[i + 2]); y1 = Math.Max(y1, p[i + 1] + p[i + 2]); }
        Paint(x0, y0, x1, y1, (x, y) =>
        {
            double best = 1, l = -99; for (int i = 0; i + 5 < p.Length; i += 3) { double dx = p[i + 3] - p[i], dy = p[i + 4] - p[i + 1], t = Math.Clamp(((x - p[i]) * dx + (y - p[i + 1]) * dy) / (dx * dx + dy * dy + 1e-9), 0, 1), q = p[i + 2] + (p[i + 5] - p[i + 2]) * t, u = (x - p[i] - dx * t) / q, v = (y - p[i + 1] - dy * t) / q, d = u * u + v * v; if (d < best) { best = d; l = -.62 * u - .85 * v + .05; } } return l;
        }, r, true);
    }
    /// <param name="tilt">0 = von links oben beleuchtet, sonst feste Helligkeit verschoben</param>
    public void Poly(uint[] r, double tilt, params double[] p)
    {
        double x0 = 999, y0 = 999, x1 = -999, y1 = -999; for (int i = 0; i < p.Length; i += 2) { x0 = Math.Min(x0, p[i]); x1 = Math.Max(x1, p[i]); y0 = Math.Min(y0, p[i + 1]); y1 = Math.Max(y1, p[i + 1]); }
        if (Soft != null) { Mould(Soft.Poly(Moved(p, 2)), r, Math.Clamp(Math.Min(x1 - x0, y1 - y0) * .4, .9, 5), tilt * .22, true); return; }
        Paint(x0, y0, x1, y1, (x, y) => { bool ins = false; for (int a = 0, b = p.Length - 2; a < p.Length; b = a, a += 2) if (p[a + 1] > y != p[b + 1] > y && x < (p[b] - p[a]) * (y - p[a + 1]) / (p[b + 1] - p[a + 1]) + p[a]) ins = !ins; if (!ins) return -99; double u = (x - x0) / (x1 - x0) * 2 - 1, v = (y - y0) / (y1 - y0) * 2 - 1; return tilt - .5 * u - .55 * v; }, r, true);
    }
    /// <summary>Glatte Fläche ohne Kontur und Schatten, nur für gewölbte Figuren</summary>
    public void Poly2(uint[] r, params double[] p) => Soft!.Fill(Soft.Poly(Moved(p, 2)), r[0]);
    public void Dot(double x, double y, uint c, int w = 1, int h = 1) { if (Soft != null && c == Mute) return; double w0 = w * Zoom, h0 = h * Zoom; if (Zoom != 1) { x = Zx(x); y = Zy(y); w = Math.Max(1, (int)Math.Round(w * Zoom)); h = Math.Max(1, (int)Math.Round(h * Zoom)); }
        if (Fine > 1)
        {
            int z = Fine, x0 = (int)Math.Round((x + Ox - .4) * z), y0 = (int)Math.Round((y + Oy - .4) * z); w = Math.Max(1, (int)Math.Round(w0 * z)); h = Math.Max(1, (int)Math.Round(h0 * z)); bool round = !Square && Math.Min(w, h) >= 5;
            for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) { if (round && (a == 0 || a == w - 1) && (b == 0 || b == h - 1)) continue; int xx = x0 + a, yy = y0 + b; if (xx >= 0 && yy >= 0 && xx < W && yy < H) Px[yy * W + xx] = c; } return;
        }
        for (int b = 0; b < h; b++) for (int a = 0; a < w; a++) { int xx = (int)Math.Floor(x) + a + Ox, yy = (int)Math.Floor(y) + b + Oy; if (xx >= 0 && yy >= 0 && xx < W && yy < H) Px[yy * W + xx] = c; } }
    static readonly Dictionary<char, uint> Pal = new() { ['k'] = K, ['w'] = 0xFFFFFFFF, ['e'] = 0xFFE9DDC0, ['E'] = 0xFFB59E78, ['r'] = 0xFFEC4B56, ['R'] = 0xFF8E2038, ['y'] = 0xFFFFD55A, ['Y'] = 0xFFC98526, ['b'] = 0xFF7DE8FF, ['B'] = 0xFF2E86D8, ['v'] = 0xFF8CFF5A, ['m'] = 0xFFFF6FC8, ['o'] = 0xFFFF9A3C, ['d'] = 0xFF2A1A30 };
    public uint Get(double x, double y) { int xx = (int)Math.Floor((x + Ox) * Fine), yy = (int)Math.Floor((y + Oy) * Fine); return xx >= 0 && yy >= 0 && xx < W && yy < H ? Px[yy * W + xx] : 0; }
    /// <summary>Kreisrund herausbeißen, Bissrand bekommt Kontur</summary>
    public void Cut(double cx, double cy, double r)
    {
        bool In(int x, int y) { double u = (x + .5) / Fine - Ox - cx, v = (y + .5) / Fine - Oy - cy; return u * u + v * v < r * r; }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (In(x, y)) Px[y * W + x] = 0; else if (Px[y * W + x] != 0 && (In(x - 1, y) || In(x + 1, y) || In(x, y - 1) || In(x, y + 1))) Px[y * W + x] = K;
    }
    /// <summary>Bildstörung: Zeilen seitlich versetzen, mit farbigem Nachbild</summary>
    public void Shift(int row, int n, int d, uint ghost)
    {
        row *= Fine; n *= Fine; d *= Fine; for (int y = Math.Max(0, row); y < Math.Min(H, row + n); y++) { var o = Px.AsSpan(y * W, W).ToArray(); for (int x = 0; x < W; x++) { uint c = x - d >= 0 && x - d < W ? o[x - d] : 0; Px[y * W + x] = c != 0 ? c : o[x] != 0 ? ghost : 0; } }
    }
    public void Stamp(double x, double y, string g, uint[]? ramp = null) { var r = g.Split('|'); bool was = Square; Square = true; for (int b = 0; b < r.Length; b++) for (int a = 0; a < r[b].Length; a++) if (r[b][a] != '.') Dot(x + a, y + b, ramp != null && r[b][a] is >= '1' and <= '4' ? ramp[r[b][a] - '1'] : Pal[r[b][a]]); Square = was; }
}

/// <summary>Die sechzehn Bosse. Blick nach links zu den Helden, Boden bei y = 46.</summary>
static class Bosses
{
    public const int W = 88, H = 56, Ox = 12, Oy = 6, Idle = 8, Attack = 4;
    internal static uint[] R(double h, double s, double l) => [Sprites.Hsl((h + 15) % 360, s, Math.Min(.92, l + .2)), Sprites.Hsl(h, s, l), Sprites.Hsl((h + 345) % 360, s, l * .64), Sprites.Hsl((h + 330) % 360, s, l * .38)];
    internal static readonly uint[] Steel = [0xFFE6ECF8, 0xFFA3AEC6, 0xFF68718E, 0xFF3C4058], Gold = [0xFFFFF0A0, 0xFFF6BE44, 0xFFB87822, 0xFF6E4018], Bone = [0xFFFFFFF0, 0xFFE9DDC0, 0xFFB59E78, 0xFF75604C], Wood = [0xFFE0A468, 0xFFB0703C, 0xFF744428, 0xFF44281E], Dark = [0xFF5A5070, 0xFF3A3250, 0xFF241E36, 0xFF17101F],
        Red = [0xFFFF7A6E, 0xFFDC3A48, 0xFF962238, 0xFF561428], Snow = [0xFFFFFFFF, 0xFFE4F2FF, 0xFFA8C8E8, 0xFF7098C4], Fire = [0xFFFFF8B0, 0xFFFFC040, 0xFFFF7828, 0xFFC83028], Leaf = [0xFFB0F060, 0xFF5CB83C, 0xFF2E7A38, 0xFF1A4A2C], Iron = [0xFF9A94AC, 0xFF646078, 0xFF403C54, 0xFF262236];

    /// <param name="frame">0-7 Ruhe, 8-11 Angriff</param>
    public static uint[] Draw(string id, double hue, double sat, double light, int frame, int fein = 1)
    {
        var b = new Brush4(W, H, fein) { Floor = 54, Ox = Ox, Oy = Oy }; if (fein > 1) b.Mold(); (frame, double part, bool fine) = Fluent.Read(frame); double Rd(double v) => fine ? v : Math.Round(v); bool hit = frame >= 8; double t = hit ? .25 : (frame + part) / 8.0, s = Rd(Math.Sin(t * Math.Tau) * 1.4), c = Rd(Math.Cos(t * Math.Tau) * 1.4), A = hit ? Fluent.Strike(frame - 8, part, fine) : 0; var m = R(hue, sat, light);
        switch (id) { case "horse": Horse(b, s, A); break; case "slime": Slime(b, m, s, A); break; case "ghost": Weaver(b, m, s, c, A); break; case "golem": Freeze(b, m, s, A); break; case "mimic": Mimic(b, m, s, A); break; case "lich": Lich(b, m, s, c, A); break; case "imp": Demon(b, m, s, c, A); break; case "dragon": Dragon(b, m, s, c, A); break;
            case "krabbe": Crab(b, m, s, A); break; case "kraken": Kraken(b, m, s, c, A); break; case "drohne": Drone(b, m, s, frame, A); break; case "ritter": Knight(b, m, s, c, A); break; case "pflanze": Plant(b, m, s, c, A); break; case "spinne": Spider(b, m, s, c, A); break; case "kristall": Heart(b, m, s, c, frame, A); break; default: Titan(b, m, s, A); break; }
        return b.Px;
    }
    /// <summary>Böser Blick in beliebiger Größe. false = alte Zeichenart, dann gilt das grobe Muster</summary>
    static bool Scowl(Brush4 b, double x, double y, double gap, uint c, double z) { if (b.Soft == null) return false; var was = b.Now; b.Around(z, x, y); Mobs.Glare(b, x, y, c, gap / z); b.Now = was; return true; }
    static bool Jaw(Brush4 b, double x, double y, int w, int h) { if (b.Soft == null) return false; Mobs.Maw(b, x, y, w, h); return true; }
    static uint[] One(uint c) => [c, c, c, c];
    static void Crown(Brush4 b, double x, double y, int w) { b.Poly(Gold, .15, x, y, x, y - 6, x + w * .22, y - 3, x + w * .5, y - 8, x + w * .78, y - 3, x + w, y - 6, x + w, y); b.Dot(x + w * .5 - 1, y - 3, 0xFFEC4B56, 2, 2); b.Dot(x + 1, y - 2, 0xFF7DE8FF); b.Dot(x + w - 2, y - 2, 0xFF7DE8FF); b.Dot(x + w * .5 - 1, y - 8, 0xFFFFFFFF); }

    static void Horse(Brush4 b, double s, double A)
    {
        double k = -A * 3, n = s * .6 - Math.Max(0, A) * 3; b.Curve(Red, 49, 24, 2.5, 54, 27 + s, 3, 55 + s, 35, 2, 53 + s, 40, 1);
        b.Limb(24 + k, 30, 3, 25, 41, 2.4, Wood); b.Limb(46, 30, 3, 47, 41, 2.4, Wood); b.Ell(36 + k * .5, 27, 14.5, 8.5, Wood); b.Limb(28 + k, 32, 3.2, 28, 41, 2.6, Wood); b.Limb(42, 32, 3.2, 42, 41, 2.6, Wood);
        b.Curve(Red, 32 + k, 19, 3, 29 + k, 11 + n, 3, 24 + k, 5 + n, 2.4, 19 + k, 4 + n, 1.6); b.Curve(Wood, 28 + k, 25, 6.5, 22 + k, 15 + n, 5, 19 + k, 10 + n, 4.6); b.Limb(18 + k, 10 + n, 4.8, 9 + k, 15 + n, 3.2, Wood); b.Poly(Wood, .3, 19 + k, 6 + n, 21 + k, 0 + n, 24 + k, 6 + n);
        b.Dot(12 + k, 7 + n, Brush4.K, 6, 4); b.Dot(13 + k, 8 + n, Mobs.GlowR, 3, 2); b.Dot(4 + k, 16 + n, Brush4.K, 8, 3); for (int i = 0; i < 4; i++) b.Dot(4 + k + i * 2, 16 + n, 0xFFFFF8E0, 1, 2); b.Dot(6 + k, 14 + n, Brush4.K, 1, 2); b.Dot(6 + k, 17 + n, Brush4.K, 5); b.Curve(Gold, 14 + k, 6 + n, .8, 13 + k, 17 + n, .8);
        b.Poly(Red, .2, 31 + k * .5, 19, 43 + k * .5, 19, 44 + k * .5, 28, 30 + k * .5, 28); for (int i = 0; i < 7; i++) b.Dot(30 + k * .5 + i * 2, 28, 0xFFFFD55A, 1, 2); b.Stamp(34 + k * .5, 21, ".yy.|yYYy|yYYy|.yy.");
        b.Stamp(26 + k, 27, "kkkkkk|kdddk.|"); for (int i = 0; i < 4; i++) b.Dot(24 + i * 7 + k * .5, 32 + i % 2, 0xFF44281E, 4); b.Stamp(33 + k * .5, 30, "kkkkkkk|kdyddyk|kkkkkkk");
        b.Poly(Wood, .1, 14, 41, 58, 41, 58, 44, 14, 44); foreach (int x in new[] { 20, 36, 52 }) { b.Ell(x, 44, 4, 4, Iron); b.Ell(x, 44, 1.6, 1.6, Gold); }
    }
    static void Slime(Brush4 b, uint[] m, double s, double A)
    {
        double q = s * .7 + A * 3, top = 34 - 17 + q; b.Ell(33 - A * 3, 36, 24 + q, 19 - q, m); b.Ell(14, 45, 6, 4, m); b.Ell(53, 45, 7, 4, m); b.Ell(35, 36, 16, 11, [m[0], m[0], m[1], m[1]], false);
        b.Stamp(42, 33, ".eeee.|eeeeee|ekeeke|eeEEee|.e.e.."); b.Curve(Steel, 47, 27, 1, 52, 32, 1); b.Stamp(45, 24, "yy.|.yy"); b.Ell(20, 26 + q, 4, 2.4, Snow, false); b.Dot(15, 30 + q, 0xFFFFFFFF, 2, 3); foreach (var (x, y) in new[] { (27, 42), (38, 26), (50, 40), (16, 40) }) { b.Dot(x, y - s, m[0], 2, 2); b.Dot(x, y - s, 0xFFFFFFFF); }
        double f = -A * 3; if (!Scowl(b, 17 + f, 27.5 + q, 9, Mobs.GlowR, 1.7)) b.Stamp(15 + f, 27 + q, "kk...........kk|kkkk.......kkkk|.kwwkk...kkwwk.|.kwrkk...kkwrk.|.kkkkk...kkkkk."); if (!Jaw(b, 15 + f, 35.5 + q * .5, 18, 6 + (int)(Math.Max(0, A) * 2))) { b.Poly(Dark, -.6, 15 + f, 36 + q * .5, 33 + f, 36 + q * .5, 30 + f, 42 + Math.Max(0, A) * 2, 18 + f, 42 + Math.Max(0, A) * 2); for (int i = 0; i < 5; i++) b.Stamp(16 + f + i * 3, 36 + q * .5, "ww|.w"); b.Dot(21 + f, 40, 0xFFEC4B56, 6, 2); } Crown(b, 24 - A * 3, top + 4, 19);
    }
    static void Weaver(Brush4 b, uint[] m, double s, double c, double A)
    {
        double y = s, f = -A * 4; foreach (int i in new[] { 0, 1, 2, 3 }) { double x = 24 + i * 7; b.Poly(Snow, .2, x - 2.5, 14 + y, x + (i - 1.5) * 3, 1 + y + Math.Abs(i - 1.5) * 3, x + 3, 14 + y); }
        b.Curve(m, 46, 22 + y, 4, 54, 18 + y + c, 3, 58, 25 + y + c, 2); b.Poly(m, .15, 20, 18 + y, 48, 18 + y, 52, 32 + y, 55, 44 + c, 49, 39 + y, 45, 47 + s, 40, 40 + y, 34, 48, 29, 40 + y, 23, 46 - s, 20, 39 + y, 13, 43 + c, 17, 31 + y); b.Ell(33, 17 + y, 14, 12, m);
        foreach (int x in new[] { 24, 32, 40 }) b.Curve([m[2], m[2], m[3], m[3]], x, 32 + y, .7, x - 1, 38 + y, .7); b.Ell(29, 19 + y, 9.5, 9, [0xFF3A3250, 0xFF241E36, 0xFF17101F, 0xFF17101F]); if (!Scowl(b, 22.5, 14.5 + y, 7, Mobs.GlowC, 1.5)) b.Stamp(21, 14 + y, "kbbb..bbbk|.bwb..bwb.|..bb..bb.."); b.Ell(27, 24 + y, 2.6, 2.6 + Math.Max(0, A) * 1.5, [0xFF7DE8FF, 0xFF2E86D8, 0xFF1C4C90, 0xFF1C4C90]);
        b.Curve(m, 20, 28 + y, 4, 11 + f, 27 + y - c, 3, 8 + f, 21 + y - c, 2); foreach (int i in new[] { -1, 0, 1 }) b.Curve(Snow, 8 + f + i * 2, 20 + y - c, 1, 5 + f + i * 3.4, 12 + y - c, .5); b.Ell(6 + f, 8 + y - c, 3.4, 3.4, [0xFFFFFFFF, 0xFFB8F0FF, 0xFF7DE8FF, 0xFF2E86D8]); for (int i = 0; i < 6; i++) b.Dot(10 + i * 9, 45 + i % 2 * 2, 0xFFE4F2FF, 2);
    }
    static void Freeze(Brush4 b, uint[] m, double s, double A)
    {
        double y = s * .5, f = Math.Max(0, A) * 6, u = A < 0 ? -10 : 0; foreach (var (x, h, w) in new[] { (30, 3, 4), (39, 0, 5), (47, 5, 4) }) b.Poly(Snow, .1, x - w, 18 + y, x + 1, h + y, x + w, 18 + y);
        b.Limb(27, 36, 5, 25, 44, 4.5, m); b.Limb(42, 36, 5, 44, 44, 4.5, m); b.Curve(m, 48, 20 + y, 6, 55, 28 + y, 4.5, 55, 36 + y, 6); b.Poly(m, .1, 19, 16 + y, 28, 11 + y, 44, 12 + y, 51, 20 + y, 46, 34 + y, 38, 39, 28, 39, 21, 31 + y);
        b.Stamp(35, 22 + y, "...b...|..bwb..|.bw....|bwwwwb.|...wb..|..wb...|..b...."); b.Curve([m[3], m[3], m[3], m[3]], 44, 26 + y, .5, 41, 32 + y, .5); b.Poly(m, .25, 18, 13 + y, 23, 8 + y, 33, 9 + y, 36, 16 + y, 32, 23 + y, 21, 23 + y); b.Poly(Snow, .4, 18, 12 + y, 23, 6 + y, 33, 7 + y, 36, 13 + y, 30, 11 + y, 27, 13 + y, 23, 11 + y);
        if (!Scowl(b, 21, 14 + y, 6, Mobs.GlowC, 1.4)) b.Stamp(20, 14 + y, "kkkk..kkkk|kbwk..kbwk|kkkk..kkkk"); if (!Jaw(b, 21, 20 + y, 10, 2)) b.Stamp(21, 20 + y, "kwkwkwkw|kkkkkkkk"); b.Ell(47, 17 + y, 7, 5.5, m); b.Poly(Snow, .4, 40, 17 + y, 43, 10 + y, 51, 10 + y, 55, 16 + y, 50, 15 + y, 47, 18 + y, 44, 15 + y);
        b.Curve(m, 17, 26 + y, 5.4, 11 - f, 28 + y + u, 4.5, 10 - f, 36 + y + u * 1.4, 7); b.Poly(Snow, .4, 10, 25 + y, 12, 19 + y, 18, 18 + y, 22, 23 + y, 18, 23 + y, 14, 26 + y); foreach (int i in new[] { 0, 1, 2 }) b.Dot(6 - f + i * 3, 38 + y + u * 1.4, m[3], 1, 4); b.Poly(Snow, .3, 4 - f, 33 + y + u * 1.4, 7 - f, 27 + y + u * 1.4, 10 - f, 32 + y + u * 1.4);
    }
    static void Mimic(Brush4 b, uint[] m, double s, double A)
    {
        double o = 3 + s + Math.Max(0, A) * 5, f = -Math.Max(0, A) * 4, y = 20 - o; b.Ell(33 + f, 26, 22, 12, [0xFF3A1230, 0xFF2A0C24, 0xFF17101F, 0xFF17101F]);
        b.Poly(m, .15, 10 + f, y, 12 + f, y - 9, 20 + f, y - 14, 47 + f, y - 14, 55 + f, y - 9, 56 + f, y); foreach (int x in new[] { 13, 30, 48 }) b.Poly(Gold, .1, x + f, y, x + f + (x == 48 ? -2 : 1), y - (x == 30 ? 14 : 10), x + f + (x == 48 ? 3 : 5), y - (x == 30 ? 14 : 11), x + f + 5, y); b.Poly(Gold, .2, 9 + f, y - 1, 57 + f, y - 1, 57 + f, y + 2, 9 + f, y + 2);
        for (int i = 0; i < 9; i++) b.Poly(Bone, .2, 11 + f + i * 5, y + 3, 15 + f + i * 5, y + 3, 13 + f + i * 5, y + 8 - i % 2 * 2); b.Stamp(18 + f, y + 8, "kk......|kyykk...|kyrryk..|.kyyyk..|..kkk..."); b.Stamp(36 + f, y + 8, "......kk|...kkyyk|..kyrryk|..kyyyk.|...kkk..");
        b.Poly(m, 0, 10, 31, 56, 31, 54, 46, 12, 46); foreach (int yy in new[] { 36, 41 }) b.Dot(13, yy, m[3], 41); foreach (int x in new[] { 14, 47 }) b.Poly(Gold, .1, x, 31, x + 5, 31, x + 5, 46, x, 46); b.Poly(Gold, .2, 9, 30, 57, 30, 57, 33, 9, 33); for (int i = 0; i < 8; i++) b.Poly(Bone, .3, 13 + i * 5.2, 29, 17 + i * 5.2, 29, 15 + i * 5.2, 23 + i % 2 * 2);
        b.Curve(Red, 32, 28, 4, 23 + f, 29, 4.4, 15 + f, 35 + s, 4, 10 + f * 1.6, 41 + s, 2.6); b.Dot(20 + f, 29, 0xFF962238, 7); b.Poly(Gold, .3, 30, 33, 38, 33, 38, 40, 34, 43, 30, 40); b.Stamp(33, 35, "kk|kk|kk"); foreach (int x in new[] { 6, 50, 58 }) { b.Ell(x, 46, 3, 1.6, Gold); b.Ell(x + 1, 44, 3, 1.6, Gold); }
    }
    static void Lich(Brush4 b, uint[] m, double s, double c, double A)
    {
        double y = s * .6, f = -Math.Max(0, A) * 5; b.Poly([m[2], m[2], m[3], m[3]], .1, 26, 16 + y, 50, 14 + y, 57, 30 + c, 60, 45, 52, 42, 44, 47, 30, 44); b.Poly(m, .1, 24, 20 + y, 44, 20 + y, 48, 34, 52, 46, 17, 46, 21, 33); b.Poly(Gold, .1, 17, 44, 52, 44, 53, 47, 16, 47); b.Poly([0xFFF0D8A0, 0xFFC8A060, 0xFF8A6838, 0xFF503818], .1, 28, 22 + y, 35, 22 + y, 36, 44, 26, 44);
        b.Stamp(29, 27 + y, "..vv..|.vwwv.|.vwwv.|..vv.."); for (int i = 0; i < 3; i++) b.Stamp(29, 34 + i * 3, "Y.YY.Y"); foreach (int x in new[] { 21, 40, 46 }) b.Curve([m[3], m[3], m[3], m[3]], x, 34, .5, x + (x - 33) * .15, 43, .5);
        b.Ell(24, 20 + y, 6, 4, Gold); b.Ell(45, 20 + y, 6.5, 4.4, Gold); b.Stamp(42, 16 + y, ".eeee.|eeeeee|ekkekk|.eeee.|.e.ee."); b.Ell(33, 13 + y, 9, 8.4, Bone); b.Poly(Bone, 0, 27, 18 + y, 37, 18 + y, 36, 24 + y + Math.Max(0, A) * 2, 28, 24 + y + Math.Max(0, A) * 2); if (b.Soft != null) { foreach (double x in new[] { 28.6, 34.4 }) { b.Ell(x, 13 + y, 2.9, 2.6, One(0xFF0C0712), false); b.Ell(x, 13.2 + y, 1.5, 1.3, One(Mobs.GlowG), false); b.Ell(x - .3, 13 + y, .6, .6, One(0xFFF0FFE0), false); } } else b.Stamp(26, 11 + y, "kkkk.kkkk|kkvk.kkvk|kvwk.kvwk|.kk...kk."); b.Dot(30, 16 + y, Brush4.K, 1, 2); b.Stamp(28, 20 + y, "ekekekek|kkkkkkkk"); Crown(b, 25, 8 + y, 17);
        b.Curve(m, 24, 25 + y, 4, 17, 29 + y, 4, 13 + f, 27 + y, 4.6); b.Curve(Wood, 9 + f * 1.4, 46, 1, 10 + f, 12 + y, 1); b.Ell(12 + f, 26 + y, 2.4, 2.2, Bone); b.Poly(Gold, .2, 5 + f, 12 + y, 3 + f, 5 + y, 8 + f, 9 + y, 12 + f, 9 + y, 17 + f, 5 + y, 15 + f, 12 + y, 10 + f, 15 + y); b.Ell(10 + f, 6 + y, 4.4, 4.4, [0xFFFFFFFF, 0xFFC8FF90, 0xFF6CE048, 0xFF2E8A3C]); b.Curve(m, 46, 25 + y, 4, 53, 31 + y, 4); b.Stamp(53, 32 + y, "e.e.e|eeeee|.eee.");
    }
    static void Demon(Brush4 b, uint[] m, double s, double c, double A)
    {
        double y = s * .5, w = c * 2, f = -Math.Max(0, A) * 5, u = A < 0 ? -9 : Math.Max(0, A) * 7; var wing = new[] { m[1], m[2], m[3], m[3] };
        b.Poly(wing, .1, 36, 22 + y, 44, 8 - w, 52, 2 - w, 63, 8 - w, 62, 24 - w, 57, 20 - w, 55, 30, 50, 25, 46, 33); b.Curve(m, 38, 22 + y, 2, 45, 8 - w, 1.4, 52, 2 - w, 1); b.Curve(m, 45, 9 - w, 1, 55, 29, .6); b.Poly(wing, 0, 26, 21 + y, 20, 8 - w, 12, 3 - w, 5, 9 - w, 9, 13 - w, 12, 22, 17, 20, 20, 27);
        b.Curve(m, 42, 38, 2.4, 50, 42, 1.8, 57, 37 + s, 1.2); b.Poly(m, .2, 54, 38 + s, 59, 31 + s, 62, 38 + s); foreach (var (x, x2) in new[] { (27, 25), (39, 42) }) { b.Curve(m, x, 34, 5, x2 - 2, 39, 3.6, x2, 44, 2.6); b.Poly(Dark, .2, x2 - 4, 47, x2 - 3, 43, x2 + 2, 43, x2 + 3, 47); }
        b.Poly(m, .15, 21, 19 + y, 27, 15 + y, 40, 15 + y, 46, 19 + y, 42, 31, 39, 37, 27, 37, 24, 31); b.Dot(33, 21 + y, m[3], 1, 9); b.Dot(26, 24 + y, m[2], 6); b.Dot(35, 24 + y, m[2], 7); b.Dot(28, 28 + y, m[2], 4); b.Dot(35, 28 + y, m[2], 4); b.Poly(Gold, .1, 25, 33, 41, 33, 41, 36, 25, 36); b.Stamp(31, 32, ".rr.|rwrr|rrrR|.rR."); b.Poly(Dark, .2, 28, 37, 38, 37, 36, 43, 33, 40, 30, 43);
        b.Curve(m, 45, 20 + y, 4.6, 50, 27 + y, 3.6, 47, 33 + y, 3); b.Curve(Bone, 27, 8 + y, 2.4, 21, 5 + y, 2, 20, -2 + y, .8); b.Curve(Bone, 39, 8 + y, 2.4, 45, 5 + y, 2, 46, -2 + y, .8); b.Ell(33, 11 + y, 7.6, 7, m); foreach (int i in new[] { 0, 1, 2 }) b.Poly(Fire, .2, 29 + i * 3, 6 + y, 30 + i * 3, 0 + y + (i + (int)c) % 2 * 2, 33 + i * 3, 6 + y);
        if (!Scowl(b, 26.5, 9 + y, 6, Mobs.GlowY, 1.4)) b.Stamp(26, 9 + y, "kk.....kk|kykk.kkyk|.kyk.kyk.|..k...k.."); if (!Jaw(b, 27.5, 14.5 + y, 10, 3)) b.Stamp(28, 14 + y, "kkkkkkkkk|wkwkkkwkw|kkrrrrrkk"); b.Curve(m, 21, 21 + y, 4.8, 15 + f, 27 + y + u * .4, 3.6, 13 + f, 28 + y + u, 3);
        // Flammenschwert
        double hx = 12 + f, hy = 28 + y + u; double tx = A > 0 ? hx - 12 : hx - 5, ty = A > 0 ? hy + 6 : hy - 24; b.Curve(Fire, hx, hy, 2.6, (hx + tx) / 2 - 1, (hy + ty) / 2, 3, tx, ty, .8); b.Curve([0xFFFFFFFF, 0xFFFFF8B0, 0xFFFFC040, 0xFFFFC040], hx, hy, .8, (hx * .4 + tx * .6), hy * .4 + ty * .6, .7); b.Ell(hx, hy, 2.8, 2.6, m); b.Limb(hx - 3, hy - 3, 1, hx + 4, hy - 3, 1, Gold);
    }
    static void Dragon(Brush4 b, uint[] m, double s, double c, double A)
    {
        double w = c * 3, y = s * .5, n = s, f = -Math.Max(0, A) * 4; var belly = Bone; var wing = new[] { m[1], m[2], m[3], m[3] };
        b.Curve(m, 47, 38, 5, 56, 43, 3.4, 62, 38 + s, 1.6); b.Poly(m, .3, 59, 38 + s, 61, 31 + s, 64, 37 + s); b.Poly(wing, .15, 38, 24, 40, 8 + w, 50, 0 + w, 63, 4 + w, 61, 14 + w, 56, 13 + w, 55, 23 + w * .5, 50, 20 + w * .5, 48, 29); foreach (var (x, yy) in new[] { (55.0, 23 + w * .5), (61, 14 + w) }) b.Curve(m, 42, 9 + w, 1, x, yy, .5); b.Curve(m, 40, 25, 2.4, 41, 9 + w, 1.6, 50, 1 + w, 1.2, 63, 4 + w, .6);
        b.Limb(47, 36, 6, 48, 44, 3.4, m); b.Ell(38, 34, 13, 9.5, m); b.Poly(belly, 0, 26, 32, 31, 31, 38, 42, 30, 43); for (int i = 0; i < 4; i++) b.Dot(28 + i * 2, 33 + i * 3, 0xFFB59E78, 5); for (int i = 0; i < 4; i++) b.Poly(Fire, .1, 34 + i * 4, 25.5 + i * .7, 36 + i * 4, 20 + i, 38 + i * 4, 26 + i);
        b.Curve(m, 31, 32, 7, 25, 23 + n * .4, 5.4, 25 + f * .5, 14 + n, 4.6, 21 + f, 9 + n, 4.4); foreach (var (x, yy) in new[] { (32.0, 20.0), (30.5, 14), (28, 8) }) b.Poly(Fire, .1, x + f * .4 - 1, yy + n - 2, x + 5 + f * .4, yy + n - 2, x + f * .4, yy + n + 3); b.Curve([belly[1], belly[1], belly[2], belly[2]], 22, 27, 2, 20 + f * .4, 19 + n, 1.8);
        double j = 1 + Math.Max(0, A) * 4; b.Curve(Bone, 24 + f, 6 + n, 2, 31 + f, 2 + n, 1.4, 36 + f, 3 + n, .6); b.Limb(18 + f, 13 + n + j, 3, 8 + f, 15 + n + j, 1.8, m); b.Curve(m, 22 + f, 9 + n, 5, 14 + f, 10 + n, 4, 7 + f, 11 + n, 2.6); if (b.Soft != null) for (int i = 0; i < 6; i++) b.Poly2(One(0xFFFFF6DC), 5.6 + f + i * 1.9, 12.6 + n, 7.2 + f + i * 1.9, 12.6 + n, 6.4 + f + i * 1.9, 14.8 + n + i % 2); else b.Stamp(6 + f, 13 + n, "w.w.w.w.w"); if (A > 0) { b.Dot(8 + f, 15 + n, 0xFFEC4B56, 9, (int)j - 1); b.Poly(Fire, .2, 9 + f, 14 + n, -8, 10 + n, -5, 15 + n, -11, 18 + n, -5, 20 + n, -8, 25 + n, 10 + f, 17 + n); }
        if (b.Soft != null) { b.Poly2(One(0xFF0C0712), 14.6 + f, 9.6 + n, 17 + f, 7.6 + n, 21 + f, 6 + n, 20 + f, 9.4 + n, 17 + f, 10.8 + n); b.Poly2(One(Mobs.GlowY), 15.8 + f, 9.5 + n, 19.6 + f, 7.4 + n, 19 + f, 9 + n, 17 + f, 10 + n); b.Poly2(One(0xFF2A0810), 17.6 + f, 8.2 + n, 18.3 + f, 8 + n, 18 + f, 9.6 + n); } else b.Stamp(16 + f, 7 + n, "kkkk|kyok|.kkk"); b.Dot(6 + f, 9 + n, Brush4.K, 2); b.Curve(Bone, 21 + f, 5 + n, 1.8, 26 + f, 0 + n, 1.2, 31 + f, -1 + n, .5); b.Limb(31, 38, 5, 29, 44, 3.4, m); foreach (int x in new[] { 24, 43 }) b.Stamp(x, 45, ".w.w.w.|ww.ww.w"); b.Curve(m, 27, 30, 3, 20 + f * .6, 34 + y, 2.2); b.Stamp(16 + f * .6, 33 + y, "w..|.ww|w..|.w.");
    }
    static void Crab(Brush4 b, uint[] m, double s, double A)
    {
        double y = s * .6, f = Math.Max(0, A) * 6, u = A < 0 ? -5 : 0; foreach (int i in new[] { 0, 1, 2 }) { b.Curve(m, 22 + i * 2, 36, 2, 13 + i * 5, 35 + i, 1.8, 11 + i * 6 + (i % 2 * 2 - 1) * s * .6, 46, .8); b.Curve(m, 46 - i * 2, 36, 2, 55 - i * 5, 35 + i, 1.8, 57 - i * 6 - (i % 2 * 2 - 1) * s * .6, 46, .8); }
        void Claw(double x, double yy, int d, double open) { b.Curve(m, x - d * 1, yy + 2, 6, x - d * -2, yy - 5, 4.6); b.Poly(m, .2, x - d * 4, yy - 3, x - d * 6 - d * open, yy - 13, x + d * 1, yy - 9, x + d * 2, yy - 3); b.Poly(m, .2, x + d * 1, yy - 3, x + d * 2, yy - 10, x + d * 6 + d * open, yy - 13, x + d * 7, yy - 1); b.Dot(x - d * 3, yy - 9, 0xFFFFFFFF); }
        b.Curve(m, 47, 30 + y, 2.6, 54, 27 - y, 2.4); Claw(55, 21 - y, 1, 1 + s * .5); b.Ell(34, 33 + y, 17, 10.5, m); b.Poly(Bone, -.1, 21, 38 + y, 47, 38 + y, 41, 43 + y, 27, 43 + y); foreach (var (x, yy) in new[] { (24, 30), (43, 29), (38, 33), (47, 34) }) b.Dot(x, yy + y, m[0], 2, 2); for (int i = 0; i < 5; i++) b.Poly(m, .4, 22 + i * 5, 26 + y - (i is 1 or 2 or 3 ? 2 : 0), 24 + i * 5, 20 + y, 26 + i * 5, 26 + y - (i is 1 or 2 or 3 ? 2 : 0));
        foreach (int x in new[] { 27, 38 }) { b.Limb(x, 27 + y, 1.5, x - 1, 20 + y, 1.5, m); b.Ell(x - 1, 18 + y, 3.6, 3.6, Dark); b.Dot(x - 4, 17 + y, Brush4.K, 3, 3); b.Dot(x - 4, 17 + y, Mobs.GlowR, 4, 3); b.Dot(x - 3, 18 + y, 0xFFFFE8A0, 1, 1); b.Stamp(x - 5, 14 + y, x == 27 ? "kk.....|..kkkkk" : ".....kk|kkkkk.."); } if (!Jaw(b, 26, 32.5 + y, 12, 4)) b.Stamp(26, 32 + y, "kkkkkkkkkkkk|kekekekekeek|kekekekekekk|kkekekekekk.|.kkkkkkkkk..");
        b.Poly([0xFF5A78D8, 0xFF2C48A0, 0xFF1C2C6C, 0xFF121A44], .2, 15, 14 + y, 21, 5 + y, 31, 1 + y, 42, 4 + y, 50, 13 + y, 40, 11 + y, 32, 14 + y, 24, 11 + y); b.Curve(Gold, 16, 14 + y, .8, 24, 11 + y, .8, 32, 14 + y, .8, 40, 11 + y, .8, 49, 13 + y, .8); b.Stamp(29, 5 + y, ".eee.|ekeke|eeeee|.eke."); b.Curve(m, 21, 31 + y, 2.6, 14 - f, 29 + u, 2.4); Claw(12 - f, 23 + u, -1, 1 + Math.Max(0, -A) * 4);
    }
    static void Kraken(Brush4 b, uint[] m, double s, double c, double A)
    {
        double f = Math.Max(0, A) * 6; var suck = new[] { 0xFFFFD8E8u, 0xFFE8A0C0u };
        void Arm(double x, double x2, double x3, double y3, double v) { b.Curve(m, x, 36, 4, x2, 42, 3.4, x3 + v * .5, (42 + y3) / 2, 2.6, x3 + v, y3, 1.8, x3 + v + Math.Sign(x3 - x) * 3, y3 - 3, 1); for (int i = 0; i < 4; i++) { double q = i / 4.0; b.Dot(x2 + (x3 + v - x2) * q, 42 + (y3 - 42) * q, suck[i % 2]); } }
        Arm(44, 52, 59, 16, c); Arm(40, 48, 53, 31, -s); b.Poly(m, .2, 42, 24, 48, 8 + s * .5, 54, 20, 48, 28); b.Poly(m, .2, 25, 23, 17, 9 + s * .5, 14, 21, 20, 28); b.Curve(m, 34, 32, 12, 35, 20 + s * .5, 13.5, 38, 10 + s * .5, 9, 41, 3 + s * .5, 3); b.Ell(27, 12 + s * .5, 3, 5, [m[0], m[0], m[0], m[0]], false); foreach (var (x, y) in new[] { (43, 14), (46, 21), (39, 9), (41, 27) }) { b.Dot(x, y + s * .5, m[2], 3, 2); }
        b.Ell(27, 26, 5, 4.6, Gold); b.Ell(39, 26, 4.6, 4.2, Gold); b.Dot(25, 23, Brush4.K, 2, 7); b.Dot(37, 23, Brush4.K, 2, 6); b.Dot(26, 24, 0xFFFFFFFF); b.Dot(38, 24, 0xFFFFFFFF); b.Curve(m, 21, 20, 1.6, 31, 24, 1.6); b.Curve(m, 45, 20, 1.6, 36, 24, 1.6); b.Poly(Dark, .2, 28, 34, 37, 34, 34, 39, 30, 39); b.Stamp(28, 34, "w.w.w.w.w");
        Arm(38, 44, 50, 44, s); Arm(34, 36, 33, 45, -c); Arm(26, 18, 12, 33, s); b.Curve(m, 25, 35, 4.4, 16, 43, 3.6, 8 - f * .5, 36 + A * 4, 3, 6 - f, 22 + Math.Max(0, A) * 14 + c, 2.4, 9 - f, 15 + Math.Max(0, A) * 16 + c, 1.6, 13 - f, 14 + Math.Max(0, A) * 18 + c, 1); for (int i = 0; i < 5; i++) b.Dot(9 - f * i * .22, 37 + A * 3 - i * 3 * (1 - Math.Max(0, A) * .7), suck[i % 2], 2); b.Curve(m, 30, 37, 4, 24, 44, 3.4, 15, 46, 1.6);
    }
    static void Drone(Brush4 b, uint[] m, double s, int frame, double A)
    {
        double y = s * 1.4, f = -Math.Max(0, A) * 3; int spin = frame % 2; b.Curve(Iron, 18 + f, 17 + y, 1.6, 12 + f, 10 + y, 1.6); b.Curve(Iron, 50 + f, 17 + y, 1.6, 55 + f, 10 + y, 1.6); foreach (double x in new[] { 11.0, 56 }) { b.Limb(x + f, 11 + y, 2.2, x + f, 7 + y, 2, Steel); int w = spin == 0 ? 10 : 6; b.Curve([0xFFE6ECF8, 0xFFC0CCE4, 0xFFA3AEC6, 0xFF68718E], x - w + f, 5 + y, .9, x + w + f, 5 + y, .9); b.Ell(x + f, 5 + y, 1.8, 1.8, Red); }
        b.Curve(Iron, 24 + f, 36 + y, 2, 19 + f, 42 + y, 1.8, 14 + f, 42 + y, 1.6); b.Limb(17 + f, 41 + y, 3, 10 + f, 41 + y, 2.4, Steel); b.Curve(Iron, 44 + f, 36 + y, 2, 49 + f, 42 + y, 1.8); b.Limb(50 + f, 41 + y, 3, 44 + f, 42 + y, 2.2, Steel); b.Ell(34 + f, 24 + y, 17, 15, m); b.Poly([m[0], m[0], m[1], m[2]], .1, 22 + f, 12 + y, 34 + f, 8 + y, 46 + f, 12 + y, 43 + f, 15 + y, 25 + f, 15 + y);
        b.Curve([m[3], m[3], m[3], m[3]], 48 + f, 15 + y, .5, 49 + f, 33 + y, .5); foreach (var (x, yy) in new[] { (46, 17), (47, 31), (22, 34) }) b.Dot(x + f, yy + y, m[0], 2, 2); b.Ell(29 + f, 25 + y, 11, 10.5, Iron); b.Ell(28 + f, 25 + y, 8.4, 8, [0xFF5A3030, 0xFF3A1420, 0xFF240C18, 0xFF17101F]); double r = 4.6 + Math.Max(0, A) * 2; b.Ell(26 + f, 25 + y, r, r, Red); b.Ell(25.5 + f, 24.5 + y, 2.2, 2.2, [0xFFFFFFFF, 0xFFFFF0B0, 0xFFFFC040, 0xFFFFC040], false); b.Stamp(22 + f, 18 + y, "ww|w."); b.Poly(m, .3, 17 + f, 15 + y, 40 + f, 19 + y, 39 + f, 15 + y, 20 + f, 11 + y);
        for (int i = 0; i < 5; i++) b.Dot(28 + i * 3 + f, 37 + y, i <= frame % 5 ? 0xFF8CFF5A : 0xFF2E5A30, 2, 1); b.Limb(38 + f, 9 + y, .8, 41 + f, 1 + y, .8, Steel); b.Ell(41 + f, 1.5 + y, 1.6, 1.6, frame % 4 < 2 ? Red : Dark); if (A > 0) for (int x = -11; x < 9 + f; x++) { b.Dot(x, 41 + y, 0xFFFF9A3C); b.Dot(x, 40 + y, 0xFFFFF8B0); }
    }
    static void Knight(Brush4 b, uint[] m, double s, double c, double A)
    {
        double y = s * .5, f = -Math.Max(0, A) * 5; b.Poly(m, .1, 30, 14 + y, 46, 15 + y, 55, 28 + c, 60, 45 + c * .5, 54, 41, 50, 47, 44, 42, 38, 46, 34, 40); b.Curve(Dark, 30, 34, 4.4, 27, 40, 3.6, 26, 45, 3); b.Curve(Dark, 42, 34, 4.4, 43, 40, 3.6, 44, 45, 3); b.Ell(27, 39, 3, 2.6, Gold); b.Ell(43, 39, 3, 2.6, Gold); b.Poly(Dark, .3, 19, 47, 23, 43, 30, 43, 30, 47); b.Poly(Dark, .3, 38, 47, 40, 43, 47, 43, 48, 47);
        b.Poly(Dark, .25, 23, 18 + y, 47, 18 + y, 46, 28 + y, 42, 36, 29, 36, 25, 28 + y); b.Poly(m, .1, 28, 34, 43, 34, 45, 42, 40, 40, 35, 44, 31, 40, 27, 42); b.Poly(Gold, .1, 27, 32, 44, 32, 44, 35, 27, 35); b.Ell(35, 25 + y, 5.6, 5.6, Gold); b.Ell(35, 25 + y, 4, 4, Snow); int h = (int)(c + s + 2); b.Dot(35, 22 + y, Brush4.K, 1, 4); b.Dot(35 + (h % 2 == 0 ? 0 : -2), 25 + y, Brush4.K, 3); b.Dot(31, 25 + y, 0xFFEC4B56); b.Dot(38, 25 + y, 0xFFEC4B56);
        b.Curve(Dark, 48, 21 + y, 4, 53, 28 + y, 3.2, 50, 33 + y, 3); b.Ell(47, 18 + y, 6.4, 5, Dark); b.Poly(Gold, .2, 45, 14 + y, 53, 7 + y, 52, 16 + y); b.Curve(Bone, 29, 7 + y, 2.4, 22, 5 + y, 2, 19, -1 + y, .8); b.Curve(Bone, 41, 7 + y, 2.4, 48, 5 + y, 2, 51, -1 + y, .8); b.Poly(Dark, .3, 26, 8 + y, 30, 2 + y, 40, 2 + y, 44, 8 + y, 43, 17 + y, 36, 21 + y, 27, 18 + y); b.Poly(Gold, .2, 26, 7 + y, 44, 7 + y, 44, 9 + y, 26, 9 + y); b.Curve(Gold, 33, 8 + y, .9, 33, 19 + y, .9);
        if (!Scowl(b, 27, 10.8 + y, 7, Mobs.GlowR, 1.35)) b.Stamp(26, 11 + y, "kkkkkk.kkkkkkk|krrwkk.kkrrwkk|kkkkkk.kkkkkkk"); for (int i = 0; i < 3; i++) { b.Dot(29, 15 + y + i * 2 - 1, Brush4.K, 3); b.Dot(35, 15 + y + i * 2 - 1, Brush4.K, 4); } for (int i = 0; i < 4; i++) b.Curve(m, 35 + i, 2 + y, 1.6, 41 + i * 2, -1 + y + i, 1.6, 48 + i * 2, 5 + y + i * 2 + c, .8);
        double a = A < 0 ? 1.25 : A > 0 ? 3.05 : 1.95, hx = 15 + f * .6, hy = 27 + y + Math.Max(0, A) * 2 + Math.Min(0, A) * 6, dx = Math.Cos(a), dy = -Math.Sin(a), L = A > 0 ? 17 : 25; b.Curve(Dark, 23, 21 + y, 4.4, 18 + f * .3, 26 + y, 3.4, hx, hy, 3); b.Curve(Steel, hx + dx * 3, hy + dy * 3, 2.6, hx + dx * (L - 5), hy + dy * (L - 5), 2.6, hx + dx * L, hy + dy * L, .5); b.Curve([m[0], m[0], m[1], m[1]], hx + dx * 5, hy + dy * 5, .5, hx + dx * (L - 6), hy + dy * (L - 6), .5); b.Limb(hx + dx * 3 - dy * 5, hy + dy * 3 + dx * 5, 1.2, hx + dx * 3 + dy * 5, hy + dy * 3 - dx * 5, 1.2, Gold); b.Ell(hx, hy, 2.8, 2.6, Dark); b.Ell(hx - dx * 4, hy - dy * 4, 1.6, 1.6, Gold); b.Ell(23, 18 + y, 6.4, 5, Dark); b.Poly(Gold, .2, 24, 14 + y, 16, 7 + y, 17, 17 + y);
    }
    static void Plant(Brush4 b, uint[] m, double s, double c, double A)
    {
        double f = -Math.Max(0, A) * 6, o = 3 + s * .5 + Math.Max(0, A) * 3; b.Curve(Leaf, 46, 42, 2, 55, 34, 1.8, 55 + c, 22, 1.5); b.Curve(Leaf, 36, 42, 5, 41, 34, 4, 37, 26 + s, 3.6); foreach (var (x, d) in new[] { (28, -1), (44, 1) }) { b.Poly(Leaf, .2, x, 44, x + d * 6, 35, x + d * 16, 33 + s * .5, x + d * 19, 39, x + d * 10, 45); b.Curve([Leaf[3], Leaf[3], Leaf[3], Leaf[3]], x + d * 3, 42, .4, x + d * 16, 37, .4); }
        void Maw(double x, double y, int d) { b.Ell(x, y, 5, 4.6, m); b.Poly(Dark, 0, x + d * 5, y - 3, x - d * 1, y, x + d * 5, y + 3); b.Dot(x + d * 3 - (d < 0 ? 0 : 1), y - 2, 0xFFFFFFFF); b.Dot(x + d * 3 - (d < 0 ? 0 : 1), y + 1, 0xFFFFFFFF); b.Dot(x, y - 3, 0xFFFFD55A, 2, 2); }
        Maw(55 + c, 18, 1); for (int i = 0; i < 7; i++) { double an = -2.9 + i * .72 + s * .03, x = 33 + f + Math.Cos(an) * 16, y = 19 + s + Math.Sin(an) * 14; b.Limb(33 + f + Math.Cos(an) * 8, 19 + s + Math.Sin(an) * 7, 5, x, y, 4, i % 2 == 0 ? m : [m[0], m[0], m[1], m[2]]); }
        b.Ell(33 + f, 19 + s, 14, 13, m); b.Ell(29 + f, 20 + s, 9.4, 6 + o, [0xFF7A1C48, 0xFF4A1030, 0xFF2A0C20, 0xFF17101F]); b.Curve(Red, 32 + f, 26 + s, 3, 24 + f, 25 + s + o * .5, 2.6, 17 + f * 1.5, 30 + s + o * .5, 1.8); for (int i = 0; i < 6; i++) { double q = i / 5.0 * 2 - 1, e = (6 + o) * Math.Sqrt(1 - q * q * .8); b.Poly(Bone, .3, 27.4 + f + q * 8, 20 + s - e, 31 + f + q * 8, 20 + s - e, 29 + f + q * 8, 24.5 + s - e); b.Poly(Bone, 0, 27.4 + f + q * 8, 20 + s + e, 31 + f + q * 8, 20 + s + e, 29 + f + q * 8, 15.5 + s + e); }
        foreach (var (x, y, r) in new[] { (22, 9, 3.0), (31, 6, 3.6), (40, 9, 3.0) }) { b.Ell(x + f, y + s, r, r, Gold); b.Dot(x + f - 1, y + s - 1, Brush4.K, 2, 2); } foreach (var (x, y) in new[] { (43, 20), (41, 27), (44, 14) }) b.Dot(x + f, y + s, m[0], 2, 2);
        b.Curve(Leaf, 27, 43, 2.2, 13, 44, 2, 7, 36, 1.8, 10 + f, 27 - c, 1.5); foreach (var (x, y) in new[] { (19, 42), (11, 41), (6, 34) }) b.Poly(Leaf, .4, x - 1, y, x, y - 4, x + 2, y); Maw(9 + f, 25 - c, -1); b.Ell(36, 46, 12, 2.6, Wood);
    }
    static void Spider(Brush4 b, uint[] m, double s, double c, double A)
    {
        double y = s * .6, f = -Math.Max(0, A) * 5; foreach (int i in new[] { 0, 1, 2, 3 }) { double v = i % 2 == 0 ? s : c; b.Curve(m, 31 + i * 2, 32 + y, 2, 38 + i * 5, 17 - i + v * .5, 1.7, 45 + i * 5.4, 46, .8); }
        b.Ell(45, 24 + y, 15, 13, m); b.Stamp(41, 16 + y, "rr...rr|rrr.rrr|.rrrrr.|..rrr..|..rrr..|.rrrrr.|rrr.rrr|rr...rr"); b.Dot(36, 14 + y, m[0], 3, 2); b.Dot(34, 17 + y, 0xFFFFFFFF, 1, 2); for (int i = 0; i < 6; i++) b.Dot(50 + i % 3 * 3, 30 + y + i / 3 * 3, m[0]);
        foreach (int i in new[] { 0, 1, 2 }) { double v = i % 2 == 0 ? c : s, up = i == 0 ? Math.Max(0, A) * 12 + (A < 0 ? 8 : 0) : 0; b.Curve(m, 27 - i, 34 + y, 2.2, 20 - i * 7, 15 + i * 5 + v * .5 - up * .6, 1.9, 10 - i * 6 + (i == 0 ? f * 1.4 : 0) + 3, 46 - up, .8); } b.Curve(m, 33, 35 + y, 2.2, 35, 24 - s, 1.9, 33, 46, .8);
        b.Ell(29, 31 + y, 8, 7, m); b.Ell(20 + f * .5, 30 + y, 10.5, 9, m); Crown(b, 12 + f * .5, 23 + y, 17); if (Scowl(b, 13.5 + f * .5, 27 + y, 6, Mobs.GlowR, 1.4)) foreach (double x in new[] { 12.2, 17.6, 23.2 }) b.Ell(x + f * .5, 25.6 + y, .9, .9, One(Mobs.GlowR), false); else b.Stamp(13 + f * .5, 26 + y, ".rr..rr.|rwrrrwrr|rrrrrrrr|.rr..rr.|r..rr..r"); b.Poly(Bone, .2, 14 + f, 36 + y, 18 + f, 36 + y, 15 + f, 44 + y + A); b.Poly(Bone, .2, 20 + f, 36 + y, 24 + f, 36 + y, 21 + f, 44 + y + A); b.Dot(15 + f, 43 + y, 0xFF8CFF5A, 1, 2); b.Dot(21 + f, 43 + y, 0xFF8CFF5A, 1, 2);
    }
    static void Heart(Brush4 b, uint[] m, double s, double c, int frame, double A)
    {
        double y = s, p = frame is 2 or 3 ? 1 : 0, f = -Math.Max(0, A) * 4; var glow = new[] { 0xFFFFFFFFu, 0xFFFFD0FFu, 0xFFFF80F0u, 0xFFC040D0u }; foreach (var (x, yy, r, v) in new[] { (8.0, 14.0, 4.0, c), (57, 12, 4.6, -s), (6, 34, 3.4, s), (59, 33, 3.8, -c), (50, 43, 3, s) }) b.Poly(m, .2, x + f, yy - r * 1.6 + v, x + r + f, yy + v, x + f, yy + r * 1.6 + v, x - r + f, yy + v);
        b.Poly(m, .1, 33 + f, 46 + y, 15 + f - p, 25 + y, 14 + f - p, 13 + y, 21 + f, 6 + y - p, 29 + f, 7 + y, 34 + f, 13 + y, 40 + f, 5 + y, 48 + f, 6 + y - p, 53 + f + p, 14 + y, 51 + f + p, 26 + y); var hi = new[] { m[0], m[0], m[1], m[1] }; b.Poly(hi, .2, 17 + f, 13 + y, 22 + f, 8 + y, 28 + f, 10 + y, 23 + f, 20 + y); b.Poly([m[1], m[1], m[2], m[2]], 0, 40 + f, 8 + y, 47 + f, 9 + y, 50 + f, 15 + y, 43 + f, 21 + y); b.Poly([m[2], m[2], m[3], m[3]], 0, 36 + f, 43 + y, 48 + f, 27 + y, 41 + f, 32 + y); b.Poly(hi, 0, 18 + f, 24 + y, 24 + f, 24 + y, 31 + f, 41 + y);
        b.Poly(Dark, -.2, 19 + f, 24 + y, 26 + f, 17 + y, 38 + f, 17 + y, 46 + f, 24 + y, 38 + f, 31 + y, 26 + f, 31 + y); b.Ell(31 + f, 24 + y, 6.4 + p * .5, 6 + p * .5, glow); b.Dot(29 + f, 19 + y, Brush4.K, 2, 11); b.Dot(27 + f, 21 + y, 0xFFFFFFFF, 1, 2); foreach (var (x, yy, x2, y2) in new[] { (22, 32, 28, 38), (44, 14, 39, 11), (47, 24, 50, 19), (19, 21, 17, 16) }) b.Curve(glow, x + f, yy + y, .4, x2 + f, y2 + y, .4); if (A > 0) b.Curve(glow, 22 + f, 24 + y, 2, -10, 26, 1.4); if (p > 0) foreach (var (x, yy) in new[] { (12, 6), (54, 24), (24, 47), (34, 2) }) b.Stamp(x + f, yy, ".m.|mwm|.m.");
    }
    static void Titan(Brush4 b, uint[] m, double s, double A)
    {
        double y = s * .5, f = -Math.Max(0, A) * 6; b.Poly(Red, 0, 26, 14 + y, 47, 14 + y, 56, 32, 59, 46, 50, 43, 42, 47, 32, 42); b.Curve(m, 29, 34, 5.4, 27, 40, 4.4, 26, 44, 4); b.Curve(m, 43, 34, 5.4, 45, 40, 4.4, 46, 44, 4); b.Poly(Gold, .2, 20, 47, 22, 41, 31, 41, 31, 47); b.Poly(Gold, .2, 40, 47, 41, 41, 50, 41, 51, 47); b.Curve(m, 49, 20 + y, 5.4, 55, 29 + y, 4.6, 53, 36 + y, 4.6); b.Poly(Gold, .1, 49, 29 + y, 60, 29 + y, 59, 34 + y, 50, 34 + y);
        b.Poly(m, .15, 20, 17 + y, 28, 13 + y, 44, 13 + y, 52, 18 + y, 48, 30 + y, 45, 38, 27, 38, 23, 30 + y); b.Poly(Gold, .1, 26, 33, 46, 33, 46, 37, 26, 37); b.Stamp(33, 32, ".bbb.|bwwbB|bwbbB|.bBB."); b.Poly(m, 0, 28, 37, 45, 37, 43, 44, 37, 41, 31, 44); b.Stamp(28, 23 + y, "b..........b|.b..b..b..b.|..bbbwwbbb..|...bwwwwb...|..bbbwwbbb..|.b..b..b..b.|b..........b"); b.Ell(49, 17 + y, 7, 5.6, Gold); b.Ell(49, 17 + y, 3, 2.4, Red);
        b.Ell(33, 10 + y, 8.6, 8, m); b.Poly(Snow, .2, 25, 12 + y, 41, 12 + y, 41, 19 + y, 36, 27 + y, 33, 23 + y, 30, 28 + y, 26, 20 + y); b.Curve([Snow[2], Snow[2], Snow[2], Snow[2]], 31, 17 + y, .4, 31, 23 + y, .4); b.Curve([Snow[2], Snow[2], Snow[2], Snow[2]], 36, 17 + y, .4, 35, 22 + y, .4); if (!Scowl(b, 27, 8 + y, 6.5, Mobs.GlowC, 1.35)) b.Stamp(26, 8 + y, "wwww..wwww.|kbbk..kbbk.|kbwk..kbwk."); if (A > 0) b.Dot(29, 15 + y, Brush4.K, 7, 3); else b.Dot(29, 15 + y, Brush4.K, 7); Crown(b, 24, 7 + y, 19);
        // Kriegshammer
        double a = A < 0 ? 1.1 : A > 0 ? 3.0 : 1.75, hx = 13 + f * .5, hy = 28 + y + Math.Min(0, A) * 6, dx = Math.Cos(a), dy = -Math.Sin(a), L = A > 0 ? 11 : 20; b.Curve(m, 22, 20 + y, 5.6, 16 + f * .3, 26 + y, 4.8, hx, hy, 4.2); b.Limb(hx - dx * 9, hy - dy * 9, 1.4, hx + dx * L, hy + dy * L, 1.4, Wood); double px = -dy, py = dx, qx = hx + dx * L, qy = hy + dy * L; b.Poly(Iron, .2, qx + px * 8 - dx * 4.5, qy + py * 8 - dy * 4.5, qx + px * 8 + dx * 4.5, qy + py * 8 + dy * 4.5, qx - px * 8 + dx * 4.5, qy - py * 8 + dy * 4.5, qx - px * 8 - dx * 4.5, qy - py * 8 - dy * 4.5);
        foreach (int d in new[] { -1, 1 }) b.Limb(qx + px * 7 * d - dx * 4.5, qy + py * 7 * d - dy * 4.5, 1, qx + px * 7 * d + dx * 4.5, qy + py * 7 * d + dy * 4.5, 1, Gold); b.Ell(qx, qy, 2.6, 2.6, [0xFFFFFFFF, 0xFFC0F6FF, 0xFF7DE8FF, 0xFF2E86D8]); b.Ell(hx, hy, 4, 3.6, m); b.Poly(Gold, .1, 14 + f * .3, 20 + y, 21 + f * .3, 25 + y, 18 + f * .3, 29 + y, 11 + f * .3, 24 + y); b.Ell(21, 17 + y, 7, 5.6, Gold); b.Ell(21, 17 + y, 3, 2.4, Red);
    }
}
