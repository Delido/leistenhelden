using System;
using System.Collections.Generic;
using static Leistenhelden.Bosses;

namespace Leistenhelden;

/// <summary>Fertiges Bild eines großen Helden, dazu der Schein von Waffe und Zauber als eigene Ebene</summary>
sealed class Figure
{
    public const int W = Clay.W, H = Clay.H, Idle = 24, Act = 32; public uint[] Px = []; public byte[] Glow = []; public List<int> Blade = new(); public uint Aura; public double Power;
    static readonly Dictionary<(int, int, int, Kit), Figure> Made = new();
    /// <summary>Welches Bild gehört zu diesem Augenblick? 0-23 Atmen, ab 24 hebt der Held die Waffe</summary>
    public static int Frame(double time, int cls, bool smooth) { double round = 11 + cls * .6, at = (time + 4 + cls * 1.7) % round - (round - 2.6); int n = at < 0 ? (int)(time / 3 * Idle) % Idle : Idle + Math.Min(Act - 1, (int)(at / 2.6 * Act)); return smooth ? n : n & ~1; }
    static Stance Pose(int n)
    {
        if (n < Idle) { double t = n / (double)Idle; return new(-Math.Sin(t * Math.Tau), t * Math.Tau, 0, n is 15 or 16, 0); }
        double u = (n - Idle) / (double)Act, e = Math.Clamp(Math.Min(u / .3, (1 - u) / .3), 0, 1); e = e * e * (3 - 2 * e); return new(-e * 1.4, u * Math.Tau * 2, e, false, e * .8);
    }
    public static Figure Of(Save s, int cls, int frame)
    {
        var h = s.Heroes[cls]; var key = (cls, frame, h.Look, Kit.Of(s, h)); if (Made.TryGetValue(key, out var f)) return f; if (Made.Count > 120) Made.Clear(); var pose = Pose(frame); var c = Statue.Draw(cls, h.Look, key.Item4, pose);
        f = Made[key] = new Figure { Aura = key.Item4.Aura, Px = c.Px, Power = pose.Power, Glow = new byte[W * H] }; for (int i = 0; i < c.Glow.Length; i++) if (c.Glow[i] > .9f && c.Px[i] != 0) f.Blade.Add(i);
        var v = c.Glow; for (int k = 0; k < 2; k++) v = Blur(Blur(v, 1, W, 5), W, H, 5); for (int i = 0; i < v.Length; i++) f.Glow[i] = (byte)Math.Min(255, v[i] * 400); return f;
    }
    /// <summary>Gleitender Mittelwert. step = 1 waagerecht, W senkrecht</summary>
    static float[] Blur(float[] a, int step, int len, int r)
    {
        var o = new float[a.Length]; int rows = a.Length / len, next = step == 1 ? W : 1;
        for (int q = 0; q < rows; q++) { int at = q * next; float sum = 0; for (int i = -r; i < len; i++) { if (i + r < len) sum += a[at + (i + r) * step]; if (i - r - 1 >= 0) sum -= a[at + (i - r - 1) * step]; if (i >= 0) o[at + i * step] = sum / (2 * r + 1); } }
        return o;
    }
}

static unsafe partial class Scene
{
    static readonly (float An, float R)[] Polar = new (float, float)[W * H];
    /// <summary>Ein Held groß auf seinem Podest: riesiger Mond, Feuerschalen, Strahlen und Runen in der Farbe seiner Waffe</summary>
    public static void Stand(System.Windows.Media.Imaging.WriteableBitmap to, Save S, int cls, double time, bool open)
    {
        T = time; const int cx = 108, foot = 161, my = 82; if (Polar[0].R == 0) for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Polar[y * W + x] = ((float)(Math.Atan2(y - my, x - cx) / Math.Tau + .5), (float)Math.Sqrt((x - cx) * (x - cx) + (y - my) * (y - my) + .01));
        Once("podest", () => Hall(cx, foot, my)); var f = Figure.Of(S, cls, Figure.Frame(T, cls, S.Set.Smooth)); int rank = 0; foreach (var g in S.Heroes[cls].Gear) rank += g?.Rarity ?? 0; double pomp = open ? Math.Clamp(rank / 35.0, .12, 1) : 0; uint col = f.Aura != 0 ? f.Aura : 0xFFFFD890;
        // Strahlen hinter dem Helden, langsam kreisend
        for (int y = 0; y < 158; y++) for (int x = 0; x < 232; x++)
        {
            var (an, r) = Polar[y * W + x]; if (r > 118) continue; double q = (an * 14 + T * .05) % 1, s = (an * 9 + 20 - T * .035) % 1, v = Math.Max(0, 1 - Math.Abs(q - .5) * 3.4) * .6 + Math.Max(0, 1 - Math.Abs(s - .5) * 4) * .45; v *= (1 - r / 118) * (r < 62 ? .4 : 1) * pomp * (1 + f.Power * .9); int k = (int)(v * 6 + By(x, y)); if (k > 0) P(x, y, Sprites.Mix(col, 0xFFFFFFFF, .35), Math.Min(.6, k * .11));
        }
        // Runenkreis auf dem Stein
        for (int i = 0; i < 300; i++) { double a = i / 300.0 * Math.Tau, t = (i / 300.0 * 16 + T * .25) % 1; double beat = .55 + .3 * Math.Sin(T * 2 + a * 2); if (pomp > 0) { P(cx + (int)Math.Round(Math.Cos(a) * 47), foot + (int)Math.Round(Math.Sin(a) * 8.5), col, beat * (.3 + pomp * .6)); if (t < .5) P(cx + (int)Math.Round(Math.Cos(a) * (41 + (i % 5 == 0 ? 2 : 0))), foot + (int)Math.Round(Math.Sin(a) * 6.6), Sprites.Mix(col, 0xFFFFFFFF, .4), beat * pomp); } }
        foreach (int x in new[] { cx - 56, cx + 56 }) { Flame(x, foot - 25, .8); for (int i = 0; i < 5; i++) { double u = (T * .5 + R(i, x)) % 1; P(x + (int)(Math.Sin(T * 2 + i * 2) * 4), foot - 34 - (int)(u * 40), 0xFFFFC050, 1 - u); } }
        Shadow(cx, foot + 1, 44, 7, .55); int ox = cx - Statue.Cx, oy = foot + 2 - Statue.Foot; double al = open ? 1 : .25;
        if (open && f.Glow.Length > 0) { double puls = .6 + .14 * Math.Sin(T * 2.6) + f.Power * .5; for (int y = 0; y < Figure.H; y++) for (int x = 0; x < Figure.W; x++) { int g = f.Glow[y * Figure.W + x]; if (g < 8) continue; int k = (int)(g / 255.0 * puls * 7 + By(x, y)); if (k > 0) P(ox + x, oy + y, col, Math.Min(.85, k / 7.0)); } }
        for (int y = 0; y < Figure.H; y++) for (int x = 0; x < Figure.W; x++) { uint c = f.Px[y * Figure.W + x]; if (c != 0) P(ox + x, oy + y, c, al); }
        if (!open) { Show(to); return; }
        // Funkeln auf der Waffe, aufsteigender Glanz
        if (f.Blade.Count > 0) for (int i = 0; i < 3; i++) { double u = T * 1.1 + i / 3.0; int n = (int)u; double v = Math.Sin((u - n) * Math.PI); int at = f.Blade[(int)(R(n, 300 + i) * f.Blade.Count)], x = ox + at % Figure.W, y = oy + at / Figure.W, l = (int)(v * 4); for (int k = -l; k <= l; k++) { double d = 1 - Math.Abs(k) / (l + 1.0); P(x + k, y, 0xFFFFFFFF, d); P(x, y + k, 0xFFFFFFFF, d); } }
        int count = (int)(8 + pomp * 26); for (int i = 0; i < count; i++) { double u = (T * (.12 + R(i, 91) * .14) + R(i, 90)) % 1, a = R(i, 92) * Math.Tau; int x = cx + (int)(Math.Cos(a) * (44 - u * 12) + Math.Sin(T * 1.3 + i) * 3), y = foot + (int)(Math.Sin(a) * 8 - u * 118); uint c = i % 3 == 0 ? 0xFFFFE0A0 : col; P(x, y, c, 1 - u); if (i % 4 == 0) { P(x + 1, y, c, (1 - u) * .5); P(x, y - 1, c, (1 - u) * .5); } }
        Show(to);
    }
    static void Hall(int cx, int foot, int my)
    {
        const int hor = 118; Sky(0xFF100E34, 0xFF7A4A90, hor, false);
        // Mond: riesig hinter dem Helden, mit Hof und Kratern
        for (int y = 0; y < hor; y++) for (int x = 0; x < 250; x++) { double d = Math.Sqrt((x - cx) * (x - cx) + (y - my) * (y - my)); if (d < 62) { double n = 0; foreach (var (a, b_, r) in new[] { (-28, -24, 11.0), (20, -36, 8.0), (34, -8, 13.0), (-40, 4, 7.0), (-8, -44, 6.0), (4, -18, 9.0) }) { double e = Math.Sqrt((x - cx - a) * (x - cx - a) + (y - my - b_) * (y - my - b_)); if (e < r) n += e > r - 2 && y - my - b_ < 0 ? .5 : .32; } double side = (x - cx) * .35 - (y - my) * .6; P(x, y, Sprites.Mix(Sprites.Mix(0xFFFFE8B0, 0xFFF0A888, Math.Clamp(.35 - side / 90 + (By(x, y) - .5) * .2, 0, 1)), 0xFFB87890, Math.Min(.7, n))); } else if (d < 104) { int k = (int)((1 - (d - 62) / 42) * 5 + By(x, y)); if (k > 0) P(x, y, 0xFFFF9C90, k * .08); } }
        foreach (var (x0, y0, w, h) in new[] { (64, 92, 46, 7), (154, 84, 40, 6), (30, 60, 34, 5), (196, 56, 38, 5), (112, 104, 70, 6), (262, 40, 50, 6), (320, 70, 40, 5) }) for (int y = -h; y <= h; y++) for (int x = -w; x <= w; x++) { double e = (double)x / w * x / w + (double)y / h * y / h + (R((x0 + x) / 7, y0 + y) - .5) * .5; if (e < .9) P(x0 + x, y0 + y, y < -h / 3 ? 0xFFFFC8D0 : y < h / 3 ? 0xFFB888B8 : 0xFF74589C, .82); }
        // Ferne Burg auf ihrem Fels, dann Berge und Wald
        Hills(hor); Ground(hor); var b = new Brush4(W, H);
        b.Poly(Cloth, .1, -44, 148, 14, 58, 24, 58, 78, 148); b.Poly([0xFF2A1620, 0xFF2A1620, 0xFF1A0E18, 0xFF1A0E18], 0, 0, 148, 19, 78, 38, 148); b.Limb(19, 62, 1.2, 19, 46, 1, DWood); b.Poly(Roof, .2, 20, 45, 34, 49, 20, 54);
        // Podest in drei Stufen mit Goldrand
        foreach (var (r, y, h) in new[] { (64, foot + 8, 7), (57, foot + 2, 7) }) { b.Ell(cx, y + h, r, r * .19, Stone); b.Poly(Stone, -.45, cx - r, y, cx + r, y, cx + r, y + h, cx - r, y + h); b.Ell(cx, y, r, r * .19, Stone); }
        foreach (int s in new[] { -1, 1 }) { double x = cx + s * 56; b.Poly(Stone, .05, x - 5, foot + 4, x + 5, foot + 4, x + 4, foot - 2, x - 4, foot - 2); b.Limb(x, foot - 3, 1.6, x, foot - 18, 1.6, Gold); b.Ell(x, foot - 11, 2.4, 2.4, Gold); b.Poly(Gold, .2, x - 8, foot - 25, x + 8, foot - 25, x + 5, foot - 18, x - 5, foot - 18); } Put(b);
        for (int i = 0; i < 420; i++) { double a = i / 420.0 * Math.Tau; int x = cx + (int)Math.Round(Math.Cos(a) * 54), y = foot + 2 + (int)Math.Round(Math.Sin(a) * 10); P(x, y, Math.Sin(a) > 0 ? 0xFFFFD060 : 0xFFB07828); if (Math.Sin(a) > 0) { P(x, y + 1, 0xFF8A5A20); int x2 = cx + (int)Math.Round(Math.Cos(a) * 61), y2 = foot + 9 + (int)Math.Round(Math.Sin(a) * 11.2); P(x2, y2, 0xFFE0A840); } }
        for (int i = 0; i < 50; i++) { double a = R(i, 80) * 6.28, q = Math.Sqrt(R(i, 81)); P(cx + (int)(Math.Cos(a) * q * 46), foot + 1 + (int)(Math.Sin(a) * q * 7), Stone[2]); }
        Night("podest", 0xFF545494, (cx, my, 118, 0xFFFFDCC0, .78), (cx - 56, foot - 28, 62, 0xFFFFA040, .95), (cx + 56, foot - 28, 62, 0xFFFFA040, .95), (cx, foot, 90, 0xFFFFC080, .5), (330, 190, 90, 0xFFFFC080, .4));
    }
}
