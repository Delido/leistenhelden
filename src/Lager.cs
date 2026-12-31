using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

/// <summary>Das Heldenlager: Nachthimmel, See und Berge, davor das Lager mit seinen Orten. Es wächst mit: Orte erwachen beim Freischalten, je geschafftem Akt hängt ein Wimpel mehr.</summary>
static unsafe partial class Scene
{
    /// <summary>Wo jeder Held am Feuer steht (Fußpunkt)</summary>
    public static readonly (int X, int Y, bool Flip)[] Seats = [(118, 180, false), (230, 180, true), (146, 201, false), (214, 201, true), (180, 164, false)];
    static readonly uint[] Pine = [0xFF5C9A78, 0xFF356A5C, 0xFF224A48, 0xFF152E34], Far = [0xFF4A6A88, 0xFF34507A, 0xFF283C64, 0xFF1E2C50], Teal = [0xFF8CE0D0, 0xFF3C9C98, 0xFF246470, 0xFF163C4C], Rose = [0xFFFFB0A0, 0xFFD85860, 0xFF943450, 0xFF581C38], Hay = [0xFFFFE8A0, 0xFFE0B858, 0xFFA87C38, 0xFF6C4A24], Hole = [0xFF2A1620, 0xFF2A1620, 0xFF1A0E18, 0xFF1A0E18];
    const int Hor = 106;
    static double N(double x, double y) => Sculpt.Noise(x + 500, y + 500);

    /// <summary>Nadelbaum aus gestuften Zweigen, das Mondlicht kommt von rechts oben</summary>
    static void Fir(int x, int foot, int h, uint[] r, int seed = 0)
    {
        for (int k = 0; k < h / 7 + 1; k++) { P(x, foot - k, DWood[2]); P(x + 1, foot - k, DWood[3]); if (h > 40) { P(x - 1, foot - k, DWood[1]); P(x + 2, foot - k, DWood[3]); } }
        int top = foot - h, tiers = Math.Max(3, h / 9); double full = h * .27;
        for (int y = 0; y < h - h / 8; y++)
        {
            double f = y / (double)(h - h / 8), t = f * tiers, inTier = t - Math.Floor(t), hw = full * (Math.Floor(t) + .35 + inTier * .9) / tiers + .4; int w = (int)Math.Round(hw + (R(y, seed + x) - .5) * 1.4);
            for (int d = -w; d <= w; d++) { double lit = d / (hw + .5) * .55 - inTier * .75 + .35 + (R(x + d, top + y) - .5) * .5; bool edge = Math.Abs(d) == w && inTier > .72; P(x + d, top + y, edge ? r[3] : lit > .42 ? r[0] : lit > .02 ? r[1] : lit > -.4 ? r[2] : r[3]); }
        }
    }
    static void Bush(int x, int y, int w, int h, uint[] r, int berries = 0)
    {
        for (int k = 0; k < 5; k++) { double cx = x + (k - 2) * w * .22, cy = y - h * (.45 + .25 * R(k, x)), q = w * (.2 + .08 * R(k, x + 5)), v = h * .5; for (int b = (int)-v; b <= v; b++) for (int a = (int)-q; a <= q; a++) if (a * a / (q * q) + b * b / (v * v) < 1 && cy + b <= y) { double l = -b / v * .6 + a / q * .3 + (R((int)cx + a, (int)cy + b) - .5) * .7; P((int)cx + a, (int)cy + b, l > .45 ? r[0] : l > 0 ? r[1] : l > -.4 ? r[2] : r[3]); } }
        for (int i = 0; i < berries; i++) P(x + (int)((R(i, x + 7) - .5) * w * .9), y - 1 - (int)(R(i, x + 8) * h * .7), i % 3 == 0 ? 0xFFFFB0C0 : 0xFFE84A60);
    }
    static void Rock(Brush4 b, double x, double y, double z) { b.Poly(Stone, .1, x - 4 * z, y, x - 3 * z, y - 2.6 * z, x - .6 * z, y - 3.8 * z, x + 2.6 * z, y - 2.8 * z, x + 4 * z, y); }
    static void Barrel(Brush4 b, double x, double y, uint[] fill)
    {
        b.Poly(Wood, .1, x - 5, y - 13, x + 5, y - 13, x + 6.4, y - 6.5, x + 5, y, x - 5, y, x - 6.4, y - 6.5); foreach (double h in new[] { -10.0, -3 }) b.Dot(x - 6, y + h, Iron[2], 12); b.Dot(x - 6, y - 10, Iron[0], 3); b.Dot(x - 6, y - 3, Iron[0], 3); foreach (double q in new[] { -2.0, 2 }) b.Dot(x + q, y - 8, Wood[3], 1, 4); b.Ell(x, y - 13, 5, 1.8, fill);
    }
    static void Crate(Brush4 b, double x, double y, double z)
    {
        b.Poly(Wood, 0, x - z, y - z * 1.7, x + z, y - z * 1.7, x + z, y, x - z, y); b.Limb(x - z + 2, y - 2, .5, x + z - 2, y - z * 1.7 + 2, .5, DWood, false); b.Dot(x - z + 1, y - z * 1.7 + 1, Wood[0], (int)(z * 2 - 2)); b.Dot(x - z + 1, y - 2, Wood[3], (int)(z * 2 - 2)); foreach (double q in new[] { x - z + 1, x + z - 2 }) { b.Dot(q, y - z * 1.7 + 1, Iron[0]); b.Dot(q, y - 2, Iron[1]); }
    }
    static void Tent(Brush4 b, double x, double y, double w, double h, uint[] a, uint[] c)
    {
        b.Limb(x, y - h + 2, 1, x, y - h - 7, .8, DWood); b.Poly(a, .15, x - w, y, x - w * .72, y - h * .42, x, y - h, x + w * .72, y - h * .42, x + w, y);
        for (int i = -2; i <= 2; i += 2) { double u = i * w * .3; if (i == 0) continue; b.Poly(c, i < 0 ? .1 : -.25, x + u - w * .13, y - 1, x + u * .62 - w * .06, y - h * .45, x + u * .1, y - h + 2, x + u * .62 + w * .1, y - h * .45, x + u + w * .13, y - 1); }
        b.Poly([0xFFFFC868, 0xFFD88A40, 0xFF8A4A38, 0xFF4A2430], -.1, x - w * .24, y, x, y - h * .74, x + w * .24, y); b.Poly(a, .35, x - w * .24, y, x - .5, y - h * .74, x - w * .44, y); b.Poly(c, 0, x - w * .74, y - h * .42, x - w * .72, y - h * .3, x - w * .36, y - h * .62, x, y - h + 6, x + w * .36, y - h * .62, x + w * .72, y - h * .3, x + w * .74, y - h * .42, x, y - h);
        foreach (int s in new[] { -1, 1 }) { b.Limb(x + s * w * .96, y - 1, .4, x + s * (w + 6), y + 3, .4, Hay, false); b.Limb(x + s * (w + 6), y + 1, .7, x + s * (w + 6.5), y + 4, .7, DWood); }
    }
    static void Lamp(Brush4 b, double x, double y) { b.Dot(x - 1, y - 2, 0xFF17101F, 4, 7); b.Dot(x, y - 1, 0xFFFFE8A0, 2, 4); b.Dot(x, y + 1, 0xFFFFB040, 2, 2); b.Dot(x, y - 3, Iron[1], 2); }
    /// <summary>Durchhängende Schnur zwischen zwei Punkten, f = 0 bis 1</summary>
    static (double X, double Y) Rope(double x1, double y1, double x2, double y2, double sag, double f) => (x1 + (x2 - x1) * f, y1 + (y2 - y1) * f + sag * 4 * f * (1 - f));

    static bool Wet(int x, int y) => L[y * W + x] is 0xFF6A7AA8 or 0xFF5868B0 or 0xFF2A3478 or 0xFF3A4890;
    static void Backdrop()
    {
        // Himmel in weichen Stufen, zum Horizont hin wärmer
        uint[] sky = [0xFF0C0C2C, 0xFF151540, 0xFF232058, 0xFF3A2C70, 0xFF5C3E84, 0xFF8A5490, 0xFFB87090];
        for (int y = 0; y < Hor; y++) for (int x = 0; x < W; x++)
        {
            double t = Math.Pow((double)y / Hor, 1.25) * (sky.Length - 1); int k = (int)t; if (t - k > By(x, y)) k++; uint c = sky[Math.Min(k, sky.Length - 1)];
            double mw = y - (72 - x * .22) + (N(x / 30.0, y / 18.0) - .5) * 30, m = Math.Max(0, 1 - Math.Abs(mw) / 17) * (.35 + N(x / 9.0, y / 7.0)); if (y < 80 && m > .45 + By(x, y) * .55) c = Sprites.Mix(c, 0xFF9A8CE8, .3); if (y < 80 && m > .9 && R(x, y) > .8) c = Sprites.Mix(c, 0xFFE8E0FF, .6);
            double md = Math.Sqrt((x - 196) * (x - 196) + (y - 30) * (y - 30)); if (md < 62 && 1 - md / 62 > By(x, y) * 1.1) c = Sprites.Mix(c, 0xFF8C88D8, .22); if (md < 30 && 1 - md / 30 > By(x, y)) c = Sprites.Mix(c, 0xFFB8B0F0, .22); L[y * W + x] = c;
        }
        for (int i = 0; i < 150; i++) { int x = (int)(R(i, 1) * W), y = (int)(R(i, 2) * 76); if (Math.Abs(x - 196) < 17 && Math.Abs(y - 30) < 17) continue; double a = .3 + R(i, 3) * .7; P(x, y, i % 9 == 0 ? 0xFFFFD8B0 : i % 7 == 0 ? 0xFFA8C8FF : 0xFFFFFFFF, a); if (i % 17 == 0) foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) P(x + dx, y + dy, 0xFFB8C8FF, a * .5); }
        // Wolkenbänke, vom Mond angestrahlt
        foreach (var (cx, cy, w) in new[] { (128, 58, 40), (262, 52, 34), (28, 74, 46), (212, 70, 52), (330, 76, 40) }) for (int x = -w; x <= w; x++) { double f = 1 - Math.Abs(x) / (double)w, up = f * 6 * (.4 + N((cx + x) / 6.0, cy)), dn = f * 2.4; for (int y = (int)-up; y <= dn; y++) P(cx + x, cy + y, y < -up + 1.6 ? 0xFFA898D8 : y < 0 ? 0xFF6C5CA0 : 0xFF4C4080, .75); }
        // Berge: hinten blass, vorne mit Schneekappen
        for (int layer = 0; layer < 2; layer++) for (int x = 0; x < W; x++)
        {
            double top = 0, peak = 0; int sd = layer * 40; for (int i = -1; i < 10; i++) { double c = (i + .2 + R(i, 71 + sd) * .6) * (layer == 0 ? 42 : 58) + layer * 14, h = (layer == 0 ? 34 : 26) + R(i, 72 + sd) * (layer == 0 ? 20 : 24), v = h - Math.Abs(x - c) * (.95 + R(i, 73 + sd) * .35); if (v > top) { top = v; peak = c; } }
            int y0 = (int)(Hor - top - (N(x / 3.0, layer * 9) - .5) * 3); for (int y = y0; y < Hor; y++)
            { double d = y - y0, side = x - peak + (N(x / 5.0, y / 5.0) - .5) * 9; bool lit = side > 0; uint c = layer == 0 ? lit ? 0xFF6A5C9C : 0xFF524A88 : lit ? 0xFF565C9C : 0xFF363C74; double snow = (layer == 0 ? 8 : 11) + (N(x / 2.5, 3) - .5) * 12 - Math.Max(0, 38 - top) * .5; if (d < snow) c = lit ? 0xFFD8D8F8 : 0xFF9498D0; double fog = (y - Hor + 22) / 22.0; if (fog > By(x, y)) c = Sprites.Mix(c, 0xFF7C6CA8, .35); P(x, y, c); }
        }
        // Ferne Burg mit Licht in den Fenstern
        { var b = new Brush4(W, H); uint[] st = [0xFF8078B0, 0xFF565090, 0xFF3C3870, 0xFF2A2854]; b.NoLine = true; b.Poly(st, -.3, 98, 98, 106, 86, 118, 82, 134, 83, 146, 92, 150, 99); foreach (var (x, h, w) in new[] { (110, 14, 5), (118, 21, 6), (127, 17, 5), (135, 11, 5) }) { b.Dot(x, 84 - h, st[1], w, h + 3); b.Dot(x + w - 1, 84 - h, st[0], 1, h + 3); b.Dot(x, 84 - h, st[2], 1, h + 3); b.Poly([0xFF8A4A78, 0xFF6A3868, 0xFF4A2850, 0xFF4A2850], 0, x - 1, 84 - h, x + w / 2.0, 77 - h, x + w + 1, 84 - h); b.Dot(x + 2, 87 - h, 0xFFFFD070, 1, 2); } b.Dot(114, 76, st[1], 24, 10); for (int x = 114; x < 138; x += 3) b.Dot(x, 74, st[1], 2, 2); b.Dot(123, 80, 0xFFFFB050, 3, 6); Put(b); }
        for (int layer = 0; layer < 3; layer++) for (int i = 0; i < 64; i++) { int x = (int)(i * 5.8 + R(i, 40 + layer) * 6); if (layer == 2 && x is > 150 and < 254 || layer == 1 && x is > 168 and < 238) continue; int h = (layer == 0 ? 10 : layer == 1 ? 15 : 22) + (int)(R(i, 44 + layer) * (6 + layer * 5)); Fir(x, Hor - 3 + layer * 2, h, layer == 0 ? Far : layer == 1 ? [Sprites.Mix(Far[0], Pine[0], .5), Sprites.Mix(Far[1], Pine[1], .5), Sprites.Mix(Far[2], Pine[2], .5), Pine[3]] : Pine, i); }
        // See mit Ufer
        for (int y = 97; y < 113; y++) { double half = Math.Sqrt(Math.Max(0, 1 - Math.Pow((y - 105) / 8.5, 2))) * 58 + (N(y / 2.0, 5) - .5) * 8; for (int x = (int)(204 - half); x <= 204 + half; x++) { bool rim = Math.Abs(x - 204) > half - 2; double n = N(x / 9.0, y * 1.1); P(x, y, rim ? 0xFF6A7AA8 : n > .68 ? 0xFF5868B0 : n < .3 ? 0xFF2A3478 : 0xFF3A4890); } }
    }
    static readonly (double X, double Y)[][] Ways_ =
    [
        [(180, 176), (120, 160), (72, 150), (56, 140)], [(180, 178), (150, 158), (146, 142)], [(180, 176), (236, 162), (262, 148), (270, 128), (254, 114), (232, 110)], [(180, 184), (110, 194), (56, 196)], [(180, 182), (262, 190), (322, 188)], [(262, 150), (292, 134), (318, 118)],
    ];
    static double ToWay(double x, double y)
    {
        double best = 99; foreach (var w in Ways_) for (int i = 0; i + 1 < w.Length; i++) { double dx = w[i + 1].X - w[i].X, dy = (w[i + 1].Y - w[i].Y) * 1.7, t = Math.Clamp(((x - w[i].X) * dx + (y - w[i].Y) * 1.7 * dy) / (dx * dx + dy * dy), 0, 1), u = x - w[i].X - dx * t, v = (y - w[i].Y) * 1.7 - dy * t, near = .45 + (y - Hor) / 130.0; best = Math.Min(best, Math.Sqrt(u * u + v * v) / near); } return best;
    }
    static void Meadow()
    {
        for (int y = Hor - 1; y < H; y++) for (int x = 0; x < W; x++)
        {
            if (y < 113 && Math.Pow((x - 204) / 60.0, 2) + Math.Pow((y - 105) / 8.8, 2) < 1) continue; double d = (y - Hor) / (double)(H - Hor), z = 1 + d * 1.4, n = N(x / (15 * z), y / (6 * z)) * .65 + N(x / (4.5 * z), y / (2.4 * z)) * .35 + (By(x, y) - .5) * .16; uint c = n > .64 ? 0xFF6CA85C : n > .5 ? 0xFF4C8C52 : n > .36 ? 0xFF38744C : 0xFF285C46; c = Sprites.Mix(c, 0xFF2C4A5C, .45 * (1 - Math.Min(1, d * 2.6)));
            double px = (x - 180) / 104.0, py = (y - 186) / 29.0, e = Math.Sqrt(px * px + py * py) + (N(x / 7.0, y / 4.0) - .5) * .22, way = ToWay(x, y) + (N(x / 4.0, y / 3.0) - .5) * 6;
            if (e < 1 || way < 9) { double q = N(x / 6.0, y / 3.0) * .6 + N(x / 2.0, y / 1.5) * .4 + (By(x, y) - .5) * .14; c = q > .64 ? 0xFFA08068 : q > .42 ? 0xFF866650 : q > .28 ? 0xFF705240 : 0xFF5C4236; if (e is > .9 and < 1 || e >= 1 && way > 7) c = Sprites.Mix(c, 0xFF48583C, .5); } else if (e < 1.05 || way < 10.4) c = 0xFF2C4A38; P(x, y, c);
        }
        // Steine im Weg, Grasbüschel und Blumen
        for (int i = 0; i < 90; i++) { int x = (int)(R(i, 200) * W), y = Hor + 12 + (int)(R(i, 201) * (H - Hor - 14)); double e = Math.Sqrt(Math.Pow((x - 180) / 104.0, 2) + Math.Pow((y - 186) / 29.0, 2)); if (e > .95 && ToWay(x, y) > 7) continue; if (e < .24) continue; int w = 2 + (int)(R(i, 202) * 3); for (int a = 0; a < w; a++) { P(x + a, y, 0xFFB4A498); P(x + a, y + 1, 0xFF6A5C5C); } P(x, y, 0xFFD0C4B4); P(x, y + 2, 0xFF4A3630, .5); P(x + 1, y + 2, 0xFF4A3630, .5); }
        for (int i = 0; i < 420; i++) { int x = (int)(R(i, 60) * W), y = Hor + 6 + (int)(Math.Pow(R(i, 61), .8) * (H - Hor - 7)); if (Math.Sqrt(Math.Pow((x - 180) / 104.0, 2) + Math.Pow((y - 186) / 29.0, 2)) < 1.04 || ToWay(x, y) < 10 || y < 116 && x is > 140 and < 268) continue; int h = 1 + (y - Hor) / 32; for (int k = 0; k <= h; k++) { P(x, y - k, k == h ? 0xFFA8DC80 : 0xFF5C9C54); if (k < h) { P(x + 2, y - k, 0xFF4A8A50); P(x - 2, y - k, 0xFF427E4C); } } P(x + 2, y - h, 0xFF88C46C); if (i % 6 == 0) { uint f = (i / 6 % 4) switch { 0 => 0xFFFFE27A, 1 => 0xFFFFA8D0, 2 => 0xFFB8C8FF, _ => 0xFFFFFFFF }; P(x, y - h - 1, f); P(x + 1, y - h, f, .8); P(x - 1, y - h, f, .8); } }
        for (int i = 0; i < 9; i++) { int x = new[] { 106, 112, 284, 8, 14, 352, 278, 96, 230 }[i], y = new[] { 206, 209, 206, 160, 163, 204, 210, 210, 152 }[i]; P(x, y, 0xFFE8DCC8); P(x, y - 1, 0xFFE8DCC8); for (int a = -1; a <= 1; a++) P(x + a, y - 2, 0xFFE84A50); P(x, y - 3, 0xFFFF8078); }
    }
    static void Smithy_(Brush4 b, bool open)
    {
        // Rückwand aus Brettern, Esse mit Schlot, Vordach mit Schindeln
        b.Poly(DWood, -.35, 16, 92, 88, 92, 88, 132, 16, 132); for (int x = 22; x < 88; x += 7) b.Dot(x, 94, DWood[3], 1, 38); b.Dot(52, 100, 0xFF17101F, 32, 1); foreach (var (x, k) in new[] { (55, 0), (62, 1), (69, 2), (77, 0) }) { b.Dot(x, 101, DWood[0], 1, 7); if (k == 0) b.Dot(x - 2, 107, Iron[0], 5, 3); else if (k == 1) { b.Dot(x - 1, 107, Iron[1], 3, 8); b.Dot(x - 1, 107, Iron[0], 1, 8); } else b.Ell(x + .5, 110, 2.6, 3, Iron); }
        b.Poly(Stone, .1, 25, 44, 41, 44, 42, 76, 24, 76); b.Limb(23, 44, 1.6, 43, 44, 1.6, Stone); for (int r = 0; r < 7; r++) for (int k = 0; k < 3; k++) b.Dot(26 + k * 6 + r % 2 * 3 - (r % 2 == 1 && k == 2 ? 2 : 0), 48 + r * 4, r % 3 == 0 ? Stone[0] : Stone[2], 4, 1);
        b.Poly(Stone, 0, 18, 92, 48, 92, 50, 134, 16, 134); for (int r = 0; r < 9; r++) for (int k = 0; k < 5; k++) { int x = 18 + k * 7 + r % 2 * 3, y = 94 + r * 4; if (x < 45) { b.Dot(x, y + 3, Stone[3], 6); b.Dot(x, y, (r + k) % 4 == 0 ? Stone[0] : Stone[1], 5, 3); b.Dot(x + 5, y, Stone[2], 1, 3); } }
        b.Poly(Hole, 0, 23, 131, 23, 116, 27, 109, 33, 106.5, 39, 109, 43, 116, 43, 131); for (int k = 0; k < 7; k++) { double a = Math.PI * k / 6; b.Ell(33 - Math.Cos(a) * 11.4, 117 - Math.Sin(a) * 11.4, 2, 2, Stone); }
        foreach (int x in new[] { 10, 92 }) { b.Limb(x, 90, 2.4, x, 137, 2.6, Wood); b.Limb(x, 98, 1.2, x + (x < 50 ? 9 : -9), 91, 1.2, Wood); Rock(b, x, 139, 1); }
        b.Poly(Roof, .1, 1, 95, 20, 66, 84, 66, 103, 95); for (int r = 0; r < 5; r++) { int y = 68 + r * 5; double l = 1 + (95 - y - 4) * .655 + 1, q = 103 - (95 - y - 4) * .655 - 1; for (int x = (int)l + r % 2 * 3; x < q - 2; x += 6) { b.Dot(x, y + 4, Roof[3], 6); b.Dot(x + 5, y, Roof[3], 1, 4); double n = R(x, r + 90); uint c = n > .75 ? Roof[0] : n < .25 ? Roof[2] : Roof[1]; b.Dot(x, y, c, (int)Math.Min(5, q - x), 4); b.Dot(x, y, Roof[0], (int)Math.Min(4, q - x), 1); } } b.Limb(19, 66, 1.4, 85, 66, 1.4, DWood);
        b.Limb(98, 95, .5, 98, 99, .5, Iron, false); b.Curve(Iron, 95, 100, 1, 95, 105, 1.1, 98, 107, 1.1, 101, 105, 1.1, 101, 100, 1);
        Barrel(b, 98, 141, open ? Iron : Hole); if (open) { b.Limb(96, 128, 1, 93, 114, .9, Iron); b.Dot(92, 122, Gold[1], 5); b.Limb(101, 128, .8, 104, 116, .8, DWood); b.Poly(Iron, .2, 101, 118, 104, 111, 107, 118); }
        for (int i = 0; i < 9; i++) b.Ell(14 + R(i, 301) * 14, 140 - R(i, 302) * 5, 2.4, 1.9, [0xFF6A6478, 0xFF3C3848, 0xFF24202E, 0xFF17101F]);
    }
    static void Tower(Brush4 b, bool open)
    {
        b.Poly(Leaf, -.25, 276, 130, 286, 113, 302, 103, 338, 102, 354, 112, 376, 132); for (int i = 0; i < 40; i++) { double x = 284 + R(i, 310) * 76, y = 112 + R(i, 311) * 16; b.Dot(x, y, Leaf[0]); b.Dot(x, y - 1, 0xFF8CC870); }
        b.Poly(Stone, .1, 303, 66, 335, 66, 339, 116, 299, 116); for (int r = 0; r < 12; r++) for (int k = 0; k < 6; k++) { double l = 303 - r * .33, x = l + 1 + k * 7 + r % 2 * 3, y = 68 + r * 4; if (x > 335 + r * .3 - 6) continue; double n = R(k, r + 320); b.Dot(x, y + 3, Stone[3], 6); b.Dot(x + 5, y, Stone[2], 1, 3); b.Dot(x, y, k > 3 ? Stone[2] : n > .72 ? Stone[0] : Stone[1], 5, 3); } b.Limb(300, 90, 1.2, 338, 90, 1.2, Stone); b.Limb(301, 67, 1.6, 337, 67, 1.6, Gold);
        int fl = b.Floor; b.Floor = 66; b.Ell(319, 64, 19, 20, Blue); b.Floor = fl; foreach (double q in new[] { -.75, -.4, .4, .75 }) b.Curve([Blue[2], Blue[2], Blue[3], Blue[3]], 319 + q * 19, 65, .4, 319 + q * 16, 52, .4, 319 + q * 5, 45, .4); for (int x = 300; x <= 338; x++) b.Dot(x, 63, x % 5 == 0 ? 0xFF17101F : x % 5 == 1 ? Gold[0] : Gold[1], 1, 3); b.Dot(300, 66, Gold[3], 39);
        b.Poly(Hole, 0, 307, 60, 306, 50, 311, 46, 318, 45, 321, 60); b.Limb(316, 57, 3.4, 304, 40, 4, Gold); b.Limb(310, 48.5, 4.4, 309, 47, 4.4, DWood); b.Limb(303, 38.5, 5, 301.5, 36.4, 5.2, Gold); b.Ell(300.6, 35, 3.6, 2.8, open ? [0xFFFFFFFF, 0xFFA8E8FF, 0xFF58A8E8, 0xFF3468A8] : Iron); b.Limb(319, 44, .8, 319, 38, .6, Gold); b.Ell(319, 37, 1.6, 1.6, Gold);
        foreach (int x in new[] { 308, 329 }) { b.Poly(Hole, 0, x - 3.6, 87, x - 3.6, 79, x, 75.5, x + 3.6, 79, x + 3.6, 87); if (open) { b.Dot(x - 2, 79, 0xFFFFE090, 5, 7); b.Dot(x - 2, 83, 0xFFFFB850, 5, 3); b.Dot(x, 77, 0xFF17101F, 1, 10); b.Dot(x - 2, 81, 0xFF17101F, 5); } }
        b.Poly(DWood, .1, 312, 116, 312, 102, 315, 97.5, 319, 96, 323, 97.5, 326, 102, 326, 116); foreach (int x in new[] { 315, 319, 323 }) b.Dot(x, 99, DWood[3], 1, 17); b.Dot(313, 103, Iron[1], 5); b.Dot(313, 111, Iron[1], 5); b.Dot(323, 108, Gold[0], 2, 2); for (int k = 0; k < 3; k++) b.Limb(311 - k * 1.5, 117 + k * 2.2, 1.1, 327 + k * 1.5, 117 + k * 2.2, 1.1, Stone);
        b.Curve(Leaf, 336, 115, 2, 334, 104, 1.8, 337, 94, 1.4, 334, 84, 1); for (int i = 0; i < 16; i++) b.Dot(332 + R(i, 330) * 7, 84 + R(i, 331) * 30, i % 2 == 0 ? Leaf[0] : 0xFF8CC870, 2); if (open) Lamp(b, 306, 101);
    }
    static void Yard(Brush4 b, bool open)
    {
        // Zaun, Zielscheibe, Waffenständer und Übungspuppe
        for (int i = 0; i < 4; i++) { double x = 122 + i * 14; b.Limb(x, 121, 1.3, x, 133, 1.5, DWood); } b.Limb(120, 124, .9, 168, 124, .9, Wood); b.Limb(120, 129, .9, 168, 129.4, .9, Wood);
        b.Limb(160, 138, 1.2, 166, 118, 1, DWood); b.Limb(172, 138, 1.2, 167, 118, 1, DWood); b.Ell(166, 124, 8, 8.6, Hay); b.Ell(166, 124, 5.6, 6, Rose, false); b.Ell(166, 124, 3.2, 3.5, [0xFFFFFFFF, 0xFFF0E8E0, 0xFFC8B8B8, 0xFFC8B8B8], false); b.Dot(165, 123, 0xFFE04A55, 2, 2); b.Limb(168, 121, .5, 175, 116, .5, Wood); b.Dot(174, 114, 0xFFFFFFFF, 3, 2);
        b.Limb(145, 104, 1.8, 145, 139, 2, DWood); b.Limb(133, 113, 1.8, 157, 113, 1.8, Wood); b.Ell(145, 118, 7.4, 9, Cloth); b.Limb(139, 114, .8, 151, 122, .8, DWood, false); b.Limb(139, 123, 1, 151, 123, 1, Hay, false); b.Ell(145, 100, 6, 6, Cloth); b.Poly(Iron, .1, 138.4, 99, 139, 95, 142.5, 92.4, 147.5, 92.4, 151, 95, 151.6, 99); b.Dot(142, 100, 0xFF17101F, 2, 2); b.Dot(147, 100, 0xFF17101F, 2, 2); b.Dot(143, 104, 0xFF17101F, 5); foreach (int x in new[] { 143, 145, 147 }) b.Dot(x, 103, Cloth[3], 1, 3); foreach (int s in new[] { 132, 156 }) for (int i = 0; i < 4; i++) b.Dot(s + i % 2, 111 + i, Hay[i % 2], 2);
        if (open) { b.Dot(142, 116, 0xFFB04048, 5, 1); b.Dot(147, 119, 0xFF5A2A30, 3, 1); }
    }
    static void Notice(Brush4 b)
    {
        foreach (int x in new[] { 300, 344 }) { b.Limb(x, 136, 2.2, x, 184, 2.4, Wood); Rock(b, x, 186, .9); } b.Poly(Roof, .1, 286, 142, 298, 128, 346, 128, 358, 142); for (int r = 0; r < 3; r++) for (int x = 290 + r % 2 * 3 + (2 - r) * 4; x < 354 - (2 - r) * 4; x += 6) { b.Dot(x, 129 + r * 4, R(x, r + 60) > .6 ? Roof[0] : Roof[1], 5, 3); b.Dot(x, 132 + r * 4, Roof[3], 6); } b.Limb(297, 128, 1.2, 347, 128, 1.2, DWood);
    }
    static void Pile(Brush4 b)
    {
        b.Poly(Rose, -.2, 8, 199, 22, 187, 86, 187, 98, 199); b.Limb(12, 197, .6, 94, 197, .6, Gold, false); b.Limb(24, 189, .5, 84, 189, .5, Gold, false); for (int x = 10; x < 98; x += 3) b.Dot(x, 199, Gold[1], 1, 2);
        Crate(b, 16, 184, 8); Crate(b, 20, 170, 6); Barrel(b, 90, 190, Hay); b.Poly(Hay, .1, 74, 199, 72, 192, 76, 187, 83, 187, 87, 192, 85, 199); b.Limb(76, 187, 1, 83, 187, 1, DWood); b.Dot(78, 192, Gold[0], 3, 3);
    }

    /// <summary>Das Heldenlager. hot = Ort unter der Maus oder ""</summary>
    public static void Camp(WriteableBitmap to, Save S, double time, string hot)
    {
        T = time; int fr = (int)(T * 5) % 8, acts = Math.Min(8, S.BestStage / 10); bool forge = Data.Open(S, "Schmiede"), stars = Data.Open(S, "Sterne"), train = Data.Open(S, "Training"); string st = $"{(forge ? 1 : 0)}{(stars ? 1 : 0)}{(train ? 1 : 0)}{acts}";
        if (Kept.Count > 40) Kept.Clear(); if (Lights.Count > 60) Lights.Clear();
        Once("lager" + st, () =>
        {
            Backdrop(); Meadow(); var b = new Brush4(W, H);
            Fir(-3, 150, 74, Pine, 3); Fir(116, 122, 34, Pine, 8); Fir(276, 124, 40, Pine, 4); Fir(362, 142, 66, Pine, 6); Fir(284, 128, 28, Pine, 9);
            Shadow(56, 139, 52, 6); Shadow(322, 186, 36, 5); Shadow(145, 140, 14, 3); Shadow(166, 139, 9, 3); Shadow(262, 148, 12, 4); Shadow(52, 199, 46, 7); Shadow(112, 151, 26, 5); Shadow(198, 145, 30, 5);
            Tower(b, stars); Smithy_(b, forge); Yard(b, train); Tent(b, 198, 144, 25, 34, Teal, [0xFFF0E8D0, 0xFFD0C4A8, 0xFF9C8C80, 0xFF6A5C60]); Tent(b, 112, 151, 19, 28, Rose, [0xFFF0E8D0, 0xFFD0C4A8, 0xFF9C8C80, 0xFF6A5C60]);
            // Wegweiser
            b.Limb(262, 98, 2, 262, 148, 2.3, Wood); b.Poly(Wood, .1, 244, 102, 274, 102, 281, 107.5, 274, 113, 244, 113); b.Poly(Wood, .1, 280, 116, 250, 116, 243, 121.5, 250, 127, 280, 127); b.Poly(DWood, .1, 249, 130, 272, 130, 277, 134, 272, 138, 249, 138); for (int i = 0; i < 6; i++) { b.Dot(247 + i * 4, 106 + i % 2, DWood[3], 3); b.Dot(253 + i * 4, 121 + i % 2, DWood[3], 3); if (i < 5) b.Dot(252 + i * 4, 134, DWood[3], 2); } foreach (var (x, y) in new[] { (262, 104), (262, 118), (262, 132) }) b.Dot(x, y, Iron[0], 2); Rock(b, 256, 150, 1.2); Rock(b, 268, 151, .8); b.Limb(262, 98, .8, 254, 95, .8, Iron); Lamp(b, 252, 97);
            Notice(b); Pile(b);
            // Sitzstämme mit Jahresringen
            foreach (var (x1, y1, x2, y2) in new[] { (112, 185, 140, 195), (220, 195, 248, 185) }) { b.Limb(x1, y1, 4.4, x2, y2, 4.4, Wood); b.Limb(x1 + 3, y1 - 1, .5, x2 - 3, y2 - 1, .5, DWood, false); double ex = x1 < 180 ? x2 : x1, ey = x1 < 180 ? y2 : y1; b.Ell(ex, ey, 3.2, 3.8, Hay); b.Ell(ex, ey, 1.6, 2, Wood, false); }
            // Pfosten der Lichterkette
            foreach (var (x, y) in new[] { (172, 84), (240, 88) }) b.Limb(x, y, 1.2, x, x == 172 ? 142 : 146, 1.4, DWood);
            Put(b); Planks(302, 143, 41, 31, Wood, 8, 9);
            (int, int, int, int, uint)[] zt = [(305, 146, 11, 13, Paper[0]), (319, 145, 10, 11, 0xFFFFE0B0), (332, 147, 9, 12, Paper[0]), (308, 161, 10, 10, 0xFFE8E0FF), (321, 158, 10, 13, Paper[0]), (334, 162, 7, 9, 0xFFFFE0B0)]; foreach (var (x, y, w, h, c) in zt) { for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) if (xx + yy < w + h - 3) P(x + xx, y + yy, yy == h - 1 || xx == w - 1 ? Paper[2] : yy > 2 && yy % 2 == 1 && xx > 1 && xx < w - 2 - yy % 3 ? 0xFF8A6A58 : c); for (int xx = 1; xx < w; xx++) P(x + xx, y + h, 0xFF17101F, .4); P(x + w / 2, y, 0xFFFF7078); P(x + w / 2, y + 1, 0xFFC83048); }
            // Büsche an den Rändern und dunkles Laub ganz vorne
            Bush(278, 206, 22, 10, Leaf, 5); Bush(104, 126, 16, 8, Leaf); Bush(236, 128, 16, 7, Leaf, 3); Bush(8, 158, 24, 12, Leaf, 6); Bush(352, 200, 22, 11, Leaf); Bush(292, 124, 14, 7, Leaf); uint[] dark = [0xFF2C5A4C, 0xFF1C3E3C, 0xFF142C30, 0xFF0E1E26]; Bush(4, 226, 60, 20, dark); Bush(54, 228, 46, 12, dark); Bush(94, 229, 30, 10, dark); Bush(356, 226, 64, 22, dark); Bush(304, 228, 48, 13, dark); Bush(268, 229, 28, 9, dark);
            for (int i = 0; i < 26; i++) { int x = (int)(R(i, 340) * W); if (x is > 106 and < 254) continue; for (int k = 0; k < 7 + R(i, 341) * 6; k++) P(x + (int)(k * k * .03 * (i % 2 == 0 ? 1 : -1)), H - 1 - k, 0xFF1C4038); }
        });
        // Bewegtes: See, Esse, Leute, Tiere
        for (int y = 98; y < 112; y++) { double w = 3 + (y - 98) * .55 + Math.Sin(T * 2 + y * 1.7) * 2; for (int x = (int)(197 - w); x <= 197 + w; x++) if (Wet(x, y) && R(x / 2, y + (int)(T * 3) * 7) > .42) P(x, y, 0xFFF0ECD8, .34); if (R(y, (int)(T * 2)) > .5) { int x = 156 + (int)(R(y, (int)(T * 1.3)) * 92); if (Math.Pow((x - 204) / 52.0, 2) + Math.Pow((y - 105) / 7.5, 2) < 1) for (int k = 0; k < 4; k++) if (Wet(x + k, y)) P(x + k, y, 0xFF8C9CE0, .7); } }
        if (forge) { for (int x = 0; x < 18; x++) { double u = (x - 8.5) / 9, h = (1 - u * u) * (10 + 3 * Math.Sin(T * 9 + x * 1.7) + 2 * Math.Sin(T * 15 + x)); for (int y = 0; y < h; y++) P(24 + x, 130 - y, y < h * .35 ? 0xFFFFF0A0 : y < h * .65 ? 0xFFFFB840 : 0xFFF06028); } Shadow(72, 140, 20, 4); Spr(Sprites.Mob("schmied", 0, .6, .5, fr), 72, 141); if (fr is 5 or 6) for (int i = 0; i < 7; i++) { double a = -Math.PI * R(i, (int)(T * 5)); P(60 + (int)(Math.Cos(a) * 8), 126 + (int)(Math.Sin(a) * 7), i % 2 == 0 ? 0xFFFFF0A0 : 0xFFFFA040); } }
        // Banner am Turm, Fahnen auf den Zelten
        void Flag(double x, double y, int w, int h, uint[] c) { for (int i = 0; i < w; i++) { int dy = (int)Math.Round(Math.Sin(T * 5 - i * .7) * i / (double)w * 2); for (int j = 0; j < h - i * h / (w + 3); j++) P((int)x + i, (int)y + j + dy + i * h / (w + 3) / 2, j == 0 ? c[0] : j < h / 2 ? c[1] : c[2]); } }
        Flag(199, 104, 9, 6, Rose); Flag(113, 117, 7, 5, Gold); if (stars) Flag(320, 38, 8, 5, Teal);
        if (S.ShopLeft > 0) { Shadow(232, 147, 16, 3); Spr(Sprites.Mob("haendler", 0, .6, .5, fr), 230, 148); }
        int[] pt = S.Party.ToArray(); void Sit(int i) { var (x, y, f) = Seats[i]; Shadow(x, y, 14, 3); Spr(Hero(S, pt[i], Fluent.Loop(T * 5 + i * 3, 8, S.Set.Smooth, 2)), x, y, 1, f); } if (pt.Length > 4) Sit(4); for (int i = 0; i < pt.Length && i < 2; i++) Sit(i);
        for (int y = 178; y < 196; y++) for (int x = 158; x < 203; x++) { double u = (x - 180) / 21.0, v = (y - 187) / 8.0, q = u * u + v * v; if (q < 1 && By(x, y) > q * .8) P(x, y, q < .4 ? 0xFF3A2830 : 0xFF4E3838); }
        var fb = new Brush4(W, H); for (int i = 0; i < 12; i++) { double a = Math.PI * 2 * i / 12; if (Math.Sin(a) < 0) fb.Ell(180 + Math.Cos(a) * 17, 187 + Math.Sin(a) * 6, 3, 2.4, Stone); } fb.Limb(168, 188, 2, 190, 181, 2.2, DWood); fb.Limb(170, 181, 2.2, 192, 188, 2, Wood); fb.Limb(180, 190, 2, 180, 180, 1.8, DWood); Put(fb); Flame(180, 185, 1.25); fb = new Brush4(W, H); for (int i = 0; i < 12; i++) { double a = Math.PI * 2 * i / 12; if (Math.Sin(a) >= 0) fb.Ell(180 + Math.Cos(a) * 17, 188 + Math.Sin(a) * 6, 3.2, 2.6, Stone); } Put(fb);
        for (int i = 2; i < pt.Length && i < 4; i++) Sit(i); if (S.Pet >= 0) { var q = Data.Pets[S.Pet]; Shadow(270, 200, 12, 3); Spr(Sprites.Mob(q.Sprite, q.Hue, q.Sat, q.Light, fr), 268, 200, 1, true); } Chest(52, 197);
        for (int i = 0; i < 12; i++) { int x = 30 + (int)(R(i, 350) * 46), y = 197 + (int)(R(i, 351) * 4); P(x, y, 0xFFFFE070); P(x + 1, y, 0xFFC88428); }
        // Licht: Lagerfeuer, Esse, Laternen und der Ort unter der Maus
        (double, double, double, uint, double)? spot = hot switch { "Schmiede" => (56, 118, 62, 0xFFFFC880, .8), "Beute" => (52, 180, 46, 0xFFFFE090, .7), "Sternwarte" => (319, 80, 56, 0xFFA8C8FF, .9), "Aufträge" => (322, 158, 48, 0xFFFFE0A0, .8), "Abenteuer" => (262, 122, 40, 0xFFFFE0A0, .9), "Training" => (150, 118, 40, 0xFFFFE0A0, .9), "Tier" => (268, 186, 30, 0xFFFFE0A0, .5), "Händler" => (230, 130, 34, 0xFFFFE0A0, .8), _ => null };
        if (hot.StartsWith("Held") && int.TryParse(hot[4..], out int hi) && hi < Seats.Length) spot = (Seats[hi].X, Seats[hi].Y - 18, 30, 0xFFFFF0C0, .55); int beat = (int)(T * 4) % 3; var li = new List<(double, double, double, uint, double)> { (180, 180, 132 + beat * 3, 0xFFFFA050, .92), (180, 184, 54 + beat * 2, 0xFFFFC070, .4), (52, 182, 46, 0xFFFFD050, .42), (252, 100, 26, 0xFFFFC060, .6), (198, 136, 26, 0xFFFFB050, .55), (112, 143, 22, 0xFFFFB050, .5), (322, 158, 36, 0xFFFFD890, .32), (172, 94, 60, 0xFFFFC880, .22) };
        if (forge) li.Add((34, 122, 56, 0xFFFF7A30, .95)); if (stars) { li.Add((319, 84, 36, 0xFFFFC870, .5)); li.Add((306, 102, 20, 0xFFFFC060, .6)); } if (spot is { } s) li.Add(s); Night("lager" + st + hot + beat, 0xFF7C84B4, li.ToArray()); Moon();
        for (int i = 0; i < 150; i += 4) { int x = (int)(R(i, 1) * W), y = (int)(R(i, 2) * 40); if (x is > 105 and < 262 && Math.Abs(x - 196) > 17 && Math.Sin(T * 1.6 + i) > .5) P(x, y, 0xFFFFFFFF, .9); }
        { double f = T % 11 / .7; if (f < 1) { double r = Math.Floor(T / 11), x = 110 + R((int)r, 5) * 80, y = 8 + R((int)r, 6) * 16; for (int k = 0; k < 16; k++) P((int)(x + f * 60 - k), (int)(y + f * 22 - k * .37), 0xFFE8F0FF, (1 - k / 16.0) * Math.Sin(f * Math.PI)); } }
        if (stars) for (int k = 0; k < 60; k++) for (int d = -k / 6 - 1; d <= k / 6 + 1; d++) { int x = 299 - (int)(k * .68) + d, y = 32 - (int)(k * .75); if (By(x, y) > .4 + k / 80.0) P(x, y, 0xFFC8DCFF, .45); }
        if (forge) for (int i = 0; i < 9; i++) { double f = (T * .2 + i / 9.0) % 1; int x = 33 + (int)(Math.Sin(f * 5 + i) * 3 + f * 13), y = 42 - (int)(f * 40), z = 1 + (int)(f * 3); for (int yy = -z; yy <= z; yy++) for (int xx = -z; xx <= z; xx++) if (xx * xx + yy * yy <= z * z + 1) P(x + xx, y + yy, yy < 0 ? 0xFFC8C0E0 : 0xFF9088B0, .42 * (1 - f)); }
        // Lichterkette mit einem Wimpel je geschafftem Akt
        (double, double, double, double, double)[] ropes = [(101, 95, 172, 86, 9), (172, 86, 240, 90, 9), (240, 90, 301, 100, 7)]; int bulb = 0; foreach (var (x1, y1, x2, y2, sag) in ropes) { for (double f = 0; f <= 1; f += .012) { var (x, y) = Rope(x1, y1, x2, y2, sag, f); P((int)x, (int)y, 0xFF241A2C); } for (int i = 1; i < 8; i++, bulb++) { var (x, y) = Rope(x1, y1, x2, y2, sag, i / 8.0); if (bulb % 2 == 0 || bulb / 2 >= acts) { double on = .75 + .25 * Math.Sin(T * 2 + bulb * 1.9); P((int)x, (int)y + 1, Sprites.Mix(0xFFC87830, 0xFFFFF0B0, on)); P((int)x, (int)y + 2, 0xFFFFC860); foreach (var (dx, dy) in new[] { (-1, 1), (1, 1), (-1, 2), (1, 2), (0, 3), (0, 0) }) P((int)x + dx, (int)y + dy, 0xFFFFB050, .4 * on); } else { uint c = Data.Dungeons.Length > 0 ? new[] { 0xFF7ED957, 0xFF9CE0FF, 0xFFB890FF, 0xFFFF8040, 0xFF50D8E8, 0xFFE8ECFF, 0xFF60F0A8, 0xFFFF80F0 }[bulb / 2 % 8] : 0; for (int k = 0; k < 6; k++) for (int d = -(5 - k) / 2; d <= (5 - k) / 2; d++) P((int)x + d + (int)(Math.Sin(T * 3 + bulb) * k * .25), (int)y + 1 + k, d < 0 ? c : Sprites.Mix(c, 0xFF17101F, .25)); } } }
        for (int i = 0; i < 16; i++) { double a = T * (.3 + R(i, 360) * .3) + i * 2.1, x = 30 + R(i, 361) * 300 + Math.Sin(a) * 12, y = 120 + R(i, 362) * 84 + Math.Cos(a * 1.3) * 6, on = Math.Sin(T * 2.2 + i * 1.7); if (on < 0) continue; P((int)x, (int)y, 0xFFF0FF90, on); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) P((int)x + dx, (int)y + dy, 0xFFB8E060, on * .35); }
        if (hot == "Beute" || S.Bag.Any(i => i.New)) for (int i = 0; i < 11; i++) { double f = (T * .6 + R(i, 55)) % 1; int x = 32 + (int)(R(i, 56) * 40), y = 177 - (int)(f * 28); P(x, y, 0xFFFFF0A0, 1 - f); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) P(x + dx, y + dy, 0xFFFFD050, 1 - f); }
        Show(to);
    }
}
