using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

/// <summary>Die Orte des Menüs: 360×225 Kunst-Pixel, auf dem Schirm vierfach vergrößert. Dazu Rahmen, Pergament und Holz für Tafeln.</summary>
static unsafe class Scene
{
    public const int W = 360, H = 225, Z = 4;
    static readonly uint[] L = GC.AllocateArray<uint>(W * H, true); static readonly Canvas C = new((IntPtr)System.Runtime.CompilerServices.Unsafe.AsPointer(ref L[0]), W, H); static double T;
    static readonly uint[] Wood = [0xFFD09858, 0xFF9A6236, 0xFF6A4024, 0xFF402418], DWood = [0xFF8A5A3A, 0xFF643C28, 0xFF46281E, 0xFF2C1816], Stone = [0xFFC4C0D0, 0xFF8C88A0, 0xFF5E5A76, 0xFF3A364E], Roof = [0xFFD0705A, 0xFF9C4240, 0xFF6C2A34, 0xFF441A28], Paper = [0xFFFFF2CC, 0xFFEAD3A0, 0xFFC8A870, 0xFF94744A], Iron = [0xFFD8DCE8, 0xFF8890A4, 0xFF545A70, 0xFF30344A], Gold = [0xFFFFF0A8, 0xFFFFC94A, 0xFFC88428, 0xFF7C4A1C], Leaf = [0xFF6AA85A, 0xFF3C7848, 0xFF24523E, 0xFF163634], Blue = [0xFFA8D0FF, 0xFF5888D0, 0xFF344E90, 0xFF202C5C], Cloth = [0xFFE8B070, 0xFFC07848, 0xFF8A4A38, 0xFF54282C];
    static uint Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; }
    static double R(int x, int y) => (Hash(x, y) & 0xFFFF) / 65536.0;
    static readonly int[] Bayer = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
    static double By(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + .5) / 16;
    static void P(int x, int y, uint c, double a = 1) { if (x < 0 || y < 0 || x >= W || y >= H) return; L[y * W + x] = a >= 1 ? c : Sprites.Mix(L[y * W + x], c, a); }
    static void Put(Brush4 b) { for (int i = 0; i < L.Length; i++) if (b.Px[i] >> 24 != 0) L[i] = b.Px[i]; }
    static void Shadow(double x, double y, double rx, double ry, double a = .45) { for (int yy = (int)(y - ry); yy <= y + ry; yy++) for (int xx = (int)(x - rx); xx <= x + rx; xx++) { double u = (xx - x) / rx, v = (yy - y) / ry; if (u * u + v * v < 1) P(xx, yy, 0xFF0A0814, a); } }
    static void Spr(Sprite s, int cx, int foot, int z = 1, bool flip = false) => C.Sprite(s, cx - s.W * z / 2, foot - (s.H - 1) * z, z, flip);

    static void Planks(int x, int y, int w, int h, uint[] r, int row = 8, int seed = 0)
    {
        for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++)
        { bool e = xx == 0 || yy == 0 || xx == w - 1 || yy == h - 1; if (e && (xx == 0 || xx == w - 1) && (yy == 0 || yy == h - 1)) continue; int k = yy / row, o = yy % row; uint c = r[1]; double n = R((xx + k * 37 + seed) / 7, yy * 3 + seed); if (n > .8) c = Sprites.Mix(r[1], r[0], .35); else if (n < .25) c = Sprites.Mix(r[1], r[2], .55); if (o == row - 1) c = r[3]; else if (o == 0) c = Sprites.Mix(c, r[0], .5); if (e) c = 0xFF17101F; P(x + xx, y + yy, c); }
        foreach (int q in new[] { x + 3, x + w - 4 }) for (int k = 0; k * row + row / 2 < h - 2; k++) { P(q, y + k * row + row / 2, Iron[0]); P(q, y + k * row + row / 2 + 1, r[3]); }
    }
    static void Sheet(int x, int y, int w, int h, int seed = 3)
    {
        for (int yy = 0; yy < h; yy++) { int l = (int)(R(yy / 3, seed) * 2.4), q = (int)(R(yy / 3, seed + 9) * 2.4); for (int xx = l; xx < w - q; xx++) { double e = Math.Min(Math.Min(xx - l, w - q - 1 - xx), Math.Min(yy, h - 1 - yy)); double n = R(xx / 3, yy / 2 + seed); uint c = e < 1 ? Paper[3] : e < 3 ? Paper[2] : n > .93 ? Sprites.Mix(Paper[1], Paper[2], .4) : e < 8 && By(xx, yy) > e / 8 ? Sprites.Mix(Paper[1], Paper[2], .45) : Paper[1]; P(x + xx, y + yy, c); } }
        for (int xx = 2; xx < w - 1; xx++) P(x + xx, y + h, 0xFF0A0814, .45);
    }
    static void Sky(uint a, uint b, int hor, bool moon)
    {
        for (int y = 0; y < hor; y++) for (int x = 0; x < W; x++) { double t = (double)y / hor * 7; int k = (int)t; if (t - k > By(x, y)) k++; L[y * W + x] = Sprites.Mix(a, b, k / 7.0); }
        for (int i = 0; i < 90; i++) { int x = (int)(R(i, 1) * W), y = (int)(R(i, 2) * (hor - 26)); double tw = .45 + .55 * Math.Abs(Math.Sin(T * 1.4 + i)); P(x, y, 0xFFFFFFFF, tw * (.3 + R(i, 3) * .7)); if (i % 15 == 0) { foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) P(x + dx, y + dy, 0xFFB8C8FF, tw * .5); } }
    }
    static void Moon() { for (int y = -15; y <= 15; y++) for (int x = -15; x <= 15; x++) { double d = Math.Sqrt(x * x + y * y); if (d < 11) P(196 + x, 30 + y, x * .5 + y * .7 > 4 ? 0xFFC8C4E0 : 0xFFF4F0E0); else if (d < 15 && By(x + 20, y + 20) > .6) P(196 + x, 30 + y, 0xFFB0B0E0, .35); } foreach (var (x, y, r) in new[] { (-4, -3, 2), (3, 2, 3), (-2, 5, 1) }) for (int yy = -r; yy <= r; yy++) for (int xx = -r; xx <= r; xx++) if (xx * xx + yy * yy <= r * r) P(196 + x + xx, 30 + y + yy, 0xFFD0CCDC); }
    static void Hills(int hor)
    {
        double N(double x, int s) { int i = (int)Math.Floor(x); double f = x - i; f = f * f * (3 - 2 * f); return R(i, s) * (1 - f) + R(i + 1, s) * f; }
        for (int x = 0; x < W; x++) { double p = 0; for (int i = -1; i < 9; i++) { double c = (i + .3 + R(i, 71) * .5) * 48, h = 28 + R(i, 72) * 26; p = Math.Max(p, h - Math.Abs(x - c) * 1.05); } for (int y = (int)(hor - p); y < hor; y++) P(x, y, y - (hor - p) < 6 + R(x / 2, 5) * 5 ? 0xFF8890C8 : 0xFF3C4080);
            double q = 9 + N(x / 40.0, 8) * 14; for (int y = (int)(hor - q); y < hor; y++) P(x, y, 0xFF2A3264); }
        for (int i = 0; i < 46; i++) { int x = (int)(i * 8.2 + R(i, 40) * 6), h = 17 + (int)(R(i, 41) * 17), b = hor + 3; for (int k = 0; k < h; k++) { int hw = (int)((k % 6 + k * .55) * .55); for (int d = -hw; d <= hw; d++) P(x + d, b - h + k, d < -hw / 3 ? 0xFF2C5058 : 0xFF1C3444); } }
    }
    static void Ground(int hor)
    {
        for (int y = hor; y < H; y++) for (int x = 0; x < W; x++)
        {
            double n = R(x / 3, y / 2) * .6 + R(x / 11, y / 5) * .5, d = (y - hor) / (double)(H - hor); uint c = n + By(x, y) * .3 > .82 ? 0xFF5C9A58 : n < .3 ? 0xFF2E6448 : 0xFF40804E; c = Sprites.Mix(c, 0xFF244A48, .4 * (1 - d));
            double px = (x - 180) / (66 + d * 50.0), py = (y - 182) / 27.0, e = Math.Sqrt(px * px + py * py) + (R(x / 4, y / 3) - .5) * .16; double way = Math.Abs(x - 262 - Math.Sin(y * .05) * 10) / (6 + d * 13) + (R(x / 3, y / 3) - .5) * .4; if (e < 1 || way < 1 && y < 170) c = R(x, y) > .94 ? 0xFFC8A078 : R(x / 2, y) > .7 ? 0xFFA87C58 : 0xFF96694C; else if (e < 1.06) c = 0xFF6A5A44; P(x, y, c);
        }
        for (int i = 0; i < 150; i++) { int x = (int)(R(i, 60) * W), y = hor + 4 + (int)(R(i, 61) * (H - hor - 6)); if (Math.Abs(x - 180) < 118 && Math.Abs(y - 182) < 29) continue; P(x, y, 0xFF8CC870); P(x, y - 1, 0xFF8CC870); P(x + 2, y, 0xFF6CAA5C); P(x + 2, y - 1, 0xFF8CC870); if (i % 7 == 0) { P(x, y - 2, i % 2 == 0 ? 0xFFFFE27A : 0xFFFFA0C8); } }
    }
    static void Flame(int x, int y, double sz)
    {
        for (int i = -(int)(6 * sz); i <= 6 * sz; i++) { double u = i / (6 * sz), n = Math.Sin(T * 9 + i * 1.9) * .5 + Math.Sin(T * 14.7 + i * 3.1) * .5; int h = (int)((1 - u * u) * 24 * sz + n * 3.4 * sz); for (int k = 0; k < h; k++) { double q = (double)k / h + Math.Abs(u) * .4; P(x + i + (int)(Math.Sin(T * 6 + k * .3) * k * .07), y - k, q < .3 ? 0xFFFFF6C0 : q < .55 ? 0xFFFFCC50 : q < .85 ? 0xFFFF9030 : 0xFFE84A2A); } }
        for (int i = 0; i < 9; i++) { double f = (T * .5 + R(i, 90)) % 1; P(x + (int)((R(i, 91) - .5) * 22 * sz + Math.Sin(T * 3 + i) * 3), y - (int)(20 * sz + f * 40 * sz), f < .5 ? 0xFFFFD070 : 0xFFFF8030, 1 - f); }
    }
    static void Chest(int cx, int y)
    {
        var b = new Brush4(W, H); b.Poly(DWood, .1, cx - 24, y - 22, cx - 20, y - 40, cx + 20, y - 40, cx + 24, y - 22); for (int i = -1; i <= 1; i += 2) b.Poly(Gold, 0, cx + i * 15 - 2, y - 22, cx + i * 13 - 2, y - 40, cx + i * 13 + 2, y - 40, cx + i * 15 + 2, y - 22); b.Poly([0xFF2A1620, 0xFF2A1620, 0xFF1A0E18, 0xFF1A0E18], 0, cx - 20, y - 24, cx - 17, y - 36, cx + 17, y - 36, cx + 20, y - 24);
        b.Limb(cx - 12, y - 24, 1.4, cx - 17, y - 44, 1.2, Iron); b.Limb(cx - 15, y - 29, 1, cx - 9, y - 27, 1, Gold); for (int i = 0; i < 26; i++) { double q = R(i, 30) * 2 - 1; b.Ell(cx + q * 19, y - 22 - (1 - q * q) * 9 * R(i, 31), 2.6, 2, Gold); } b.Ell(cx + 6, y - 31, 3, 3, [0xFFFFC0D8, 0xFFE0407A, 0xFF901850, 0xFF500C34]); b.Ell(cx - 4, y - 32, 2.6, 2.8, [0xFFC0F0FF, 0xFF40A8E8, 0xFF205C98, 0xFF103058]);
        b.Poly(Wood, .1, cx - 25, y - 22, cx + 25, y - 22, cx + 23, y, cx - 23, y); Put(b); for (int k = 0; k < 3; k++) for (int x = cx - 22; x < cx + 22; x++) P(x, y - 16 + k * 6, DWood[2]); var g = new Brush4(W, H); foreach (int i in new[] { -16, 16 }) g.Poly(Gold, 0, cx + i - 2, y - 22, cx + i + 2, y - 22, cx + i + 2, y, cx + i - 2, y); g.Poly(Gold, 0, cx - 5, y - 24, cx + 5, y - 24, cx + 5, y - 13, cx - 5, y - 13); g.Dot(cx - 1, y - 20, 0xFF17101F, 2, 4); Put(g);
    }


    static readonly Dictionary<string, uint[]> Kept = new(); static readonly Dictionary<string, byte[]> Lights = new();
    /// <summary>Feste Teile einmal malen und danach nur kopieren</summary>
    static void Once(string key, Action paint) { if (!Kept.TryGetValue(key, out var p)) { paint(); Kept[key] = p = (uint[])L.Clone(); } else p.CopyTo(L, 0); }
    /// <summary>Nacht mit Lichtquellen, in Stufen gerastert. Die Helligkeiten werden je Lichtstimmung einmal berechnet.</summary>
    static void Night(string key, uint amb, params (double X, double Y, double R, uint C, double A)[] li)
    {
        if (!Lights.TryGetValue(key, out var m))
        {
            Lights[key] = m = new byte[W * H * 3]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                double r = (amb >> 16 & 255) / 255.0, g = (amb >> 8 & 255) / 255.0, b = (amb & 255) / 255.0; foreach (var l in li) { double dx = (x - l.X) / l.R, dy = (y - l.Y) / l.R * 1.5, d = Math.Sqrt(dx * dx + dy * dy); if (d >= 1) continue; double t = (1 - d) * 6; int k = (int)t; if (t - k > By(x, y)) k++; t = k / 6.0 * l.A; r += (l.C >> 16 & 255) / 255.0 * t; g += (l.C >> 8 & 255) / 255.0 * t; b += (l.C & 255) / 255.0 * t; }
                int i = (y * W + x) * 3; m[i] = (byte)Math.Min(255, r * 100); m[i + 1] = (byte)Math.Min(255, g * 100); m[i + 2] = (byte)Math.Min(255, b * 100);
            }
        }
        for (int i = 0, k = 0; i < L.Length; i++, k += 3) { uint c = L[i]; L[i] = 0xFF000000 | Math.Min(255, (c >> 16 & 255) * m[k] / 100) << 16 | Math.Min(255, (c >> 8 & 255) * m[k + 1] / 100) << 8 | Math.Min(255, (c & 255) * m[k + 2] / 100); }
    }
    static void Show(WriteableBitmap to) => to.WritePixels(new System.Windows.Int32Rect(0, 0, W, H), L, W * 4, 0);
    static Sprite Hero(Save s, int c, int fr) { var h = s.Heroes[c]; var g = h.Gear[0]; return Sprites.Hero(c, fr, h.Look, g?.Mat ?? 1, g is { Rarity: >= 3 } ? Data.RarityColor[g.Rarity] : 0); }

    /// <summary>Wo jeder Held am Feuer steht (Fußpunkt)</summary>
    public static readonly (int X, int Y, bool Flip)[] Seats = [(118, 180, false), (230, 180, true), (146, 201, false), (214, 201, true), (180, 164, false)];
    /// <summary>Das Heldenlager. hot = Ort unter der Maus oder ""</summary>
    public static void Camp(WriteableBitmap to, Save S, double time, string hot)
    {
        T = time; int fr = (int)(T * 5) % 8;
        Once("lager", () =>
        {
        const int hor = 104; Sky(0xFF141238, 0xFF5A4488, hor, false); Hills(hor); Ground(hor);
            var b = new Brush4(W, H);
            // Sternwarte auf dem Hügel, rechts hinten
            b.Poly(Leaf, -.3, 278, 126, 288, 108, 304, 100, 336, 100, 352, 110, 372, 128); b.Poly(Stone, .1, 302, 66, 336, 66, 339, 114, 299, 114); for (int i = 0; i < 26; i++) { int x = 303 + (int)(R(i, 11) * 32), y = 70 + (int)(R(i, 12) * 42); b.Dot(x, y, Stone[2], 4, 1); }
            b.Poly(DWood, 0, 315, 98, 325, 98, 325, 114, 315, 114); b.Dot(322, 106, Gold[1], 1, 2); b.Ell(319, 64, 19, 17, Blue); for (int x = 299; x <= 339; x++) b.Dot(x, 65, x % 4 == 0 ? Gold[0] : Gold[1], 1, 3); b.Poly([0xFF17101F, 0xFF17101F, 0xFF17101F, 0xFF17101F], 0, 311, 50, 318, 47, 324, 62, 317, 63); b.Limb(318, 58, 3.2, 303, 36, 4.2, Gold); b.Limb(303, 36, 4.4, 301, 33, 4.6, Iron);
            foreach (int x in new[] { 308, 330 }) { b.Dot(x - 2, 78, 0xFF17101F, 6, 9); b.Dot(x - 1, 79, 0xFFFFD070, 4, 7); b.Dot(x + 1, 79, 0xFF17101F, 1, 7); }
            // Schmiede links hinten
            foreach (int x in new[] { 14, 88 }) b.Limb(x, 90, 2.4, x, 136, 2.4, DWood); b.Poly(Stone, 0, 20, 92, 46, 92, 46, 132, 20, 132); b.Poly([0xFF17101F, 0xFF17101F, 0xFF17101F, 0xFF17101F], 0, 26, 112, 41, 112, 41, 130, 26, 130); for (int i = 0; i < 12; i++) b.Dot(21 + (int)(R(i, 21) * 22), 95 + (int)(R(i, 22) * 16), Stone[2], 4, 1);
            b.Poly(Stone, .1, 26, 48, 40, 48, 41, 76, 25, 76); b.Poly(Roof, .15, 4, 94, 22, 68, 82, 68, 100, 94); for (int k = 0; k < 4; k++) for (int x = 10 - k * 0; x < 96; x += 7) { int y = 74 + k * 5; double l = 4 + (94 - y) * .69 + 2, r = 100 - (94 - y) * .69 - 3; int xx = x + k % 2 * 3; if (xx > l && xx + 4 < r) { b.Dot(xx, y, Roof[3], 5, 1); b.Dot(xx, y + 1, Roof[0], 3, 1); } }
            // Brett mit Zetteln, rechts vorne
            b.Limb(300, 138, 2, 300, 182, 2.2, DWood); b.Limb(344, 138, 2, 344, 182, 2.2, DWood); b.Poly(Roof, .1, 290, 140, 300, 130, 344, 130, 354, 140);
            // Wegweiser
            b.Limb(262, 100, 1.8, 262, 146, 2, DWood); b.Poly(Wood, 0, 246, 103, 274, 103, 280, 107.5, 274, 112, 246, 112); b.Poly(Wood, 0, 278, 116, 250, 116, 244, 120.5, 250, 125, 278, 125); for (int i = 0; i < 5; i++) { b.Dot(250 + i * 5, 107, DWood[2], 3, 1); b.Dot(254 + i * 5, 120, DWood[2], 3, 1); }
            // Übungspuppe
            b.Limb(148, 104, 1.6, 148, 138, 1.8, DWood); b.Limb(137, 112, 1.7, 159, 112, 1.7, Wood); b.Ell(148, 116, 7, 8.5, Cloth); b.Ell(148, 100, 5.5, 5.5, Cloth); b.Dot(144, 116, 0xFFE04A55, 8, 1); b.Dot(146, 113, 0xFFE04A55, 4, 7); b.Dot(146, 99, 0xFF17101F, 1, 2); b.Dot(150, 99, 0xFF17101F, 1, 2);
            // Sitzstämme und Feuerstelle
            b.Limb(118, 184, 4, 142, 192, 4, DWood); b.Limb(218, 192, 4, 242, 184, 4, DWood);
            Shadow(180, 189, 20, 6); Shadow(56, 137, 50, 6); Shadow(322, 184, 32, 5); Shadow(148, 139, 11, 3); Shadow(262, 147, 9, 3); Shadow(52, 195, 34, 7); Put(b);
            // Zettel
            Planks(302, 143, 41, 30, Wood, 10, 9); (int, int, int, int)[] zt = [(306, 146, 11, 13), (320, 145, 10, 11), (332, 148, 8, 12), (308, 161, 10, 9), (321, 158, 9, 12)]; foreach (var (x, y, w, h) in zt) { for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) P(x + xx, y + yy, yy == h - 1 || xx == w - 1 ? Paper[2] : yy > 2 && yy % 2 == 1 && xx > 1 && xx < w - 2 ? Paper[3] : Paper[0]); P(x + w / 2, y, 0xFFE04A55); P(x + w / 2, y + 1, 0xFFE04A55); }
    });
        // Schmied, Händler, Tier und Kiste
        Spr(Sprites.Mob("schmied", 0, .6, .5, fr), 72, 140); for (int y = 0; y < 15; y++) for (int x = 0; x < 12; x++) if (y > 7 + R(x, (int)(T * 8)) * 5) P(28 + x, 114 + y, y > 11 ? 0xFFFFE080 : 0xFFFF8A30);
        if (S.ShopLeft > 0) { Shadow(208, 141, 15, 3); Spr(Sprites.Mob("haendler", 0, .6, .5, fr), 208, 142); }
        int[] pt = S.Party.ToArray(); void Sit(int i) { var (x, y, f) = Seats[i]; Shadow(x, y, 14, 3); Spr(Hero(S, pt[i], (int)(T * 5 + i * 3) % 8), x, y, 1, f); } if (pt.Length > 4) Sit(4); for (int i = 0; i < pt.Length && i < 2; i++) Sit(i);
        var fb = new Brush4(W, H); for (int i = 0; i < 7; i++) { double a = Math.PI * (i + .5) / 7; fb.Ell(180 + Math.Cos(a) * 15, 186 + Math.Sin(a) * 5, 3, 2.4, Stone); } fb.Limb(170, 187, 2, 189, 181, 2, DWood); fb.Limb(171, 181, 2, 190, 187, 2, Wood); Put(fb); Flame(180, 184, 1.15);
        for (int i = 2; i < pt.Length && i < 4; i++) Sit(i); if (S.Pet >= 0) { var q = Data.Pets[S.Pet]; Shadow(270, 200, 12, 3); Spr(Sprites.Mob(q.Sprite, q.Hue, q.Sat, q.Light, fr), 268, 200, 1, true); } Chest(52, 196);
        (double, double, double, uint, double)? spot = hot switch { "Schmiede" => (56, 118, 62, 0xFFFFC880, .8), "Beute" => (52, 180, 46, 0xFFFFE090, .7), "Sternwarte" => (319, 80, 56, 0xFFA8C8FF, .9), "Aufträge" => (322, 158, 48, 0xFFFFE0A0, .8), "Abenteuer" => (262, 122, 40, 0xFFFFE0A0, .9), "Training" => (148, 118, 40, 0xFFFFE0A0, .9), "Tier" => (268, 186, 30, 0xFFFFE0A0, .5), "Händler" => (208, 126, 34, 0xFFFFE0A0, .8), _ => null };
        if (hot.StartsWith("Held") && int.TryParse(hot[4..], out int hi) && hi < Seats.Length) spot = (Seats[hi].X, Seats[hi].Y - 18, 30, 0xFFFFF0C0, .55); var li = new List<(double, double, double, uint, double)> { (180, 178, 130, 0xFFFFA860, .95), (34, 122, 52, 0xFFFF7A30, .8), (52, 180, 46, 0xFFFFD050, .5), (319, 84, 34, 0xFFFFC870, .45), (322, 158, 34, 0xFFFFD890, .3) }; if (spot is { } s) li.Add(s); Night("lager" + hot, 0xFF8088B8, li.ToArray()); Moon(); for (int i = 0; i < 90; i += 3) { int x = (int)(R(i, 1) * W), y = (int)(R(i, 2) * 78); if (x is > 105 and < 290 && Math.Abs(x - 196) > 17 && Math.Sin(T * 1.6 + i) > .5) P(x, y, 0xFFFFFFFF, .8); }
        for (int k = 0; k < 60; k++) for (int d = -k / 6 - 1; d <= k / 6 + 1; d++) { int x = 300 - (int)(k * .68) + d, y = 31 - (int)(k * .75); if (By(x, y) > .35 + k / 80.0) P(x, y, 0xFFC8DCFF, .5); }
        for (int i = 0; i < 6; i++) { double f = (T * .25 + i / 6.0) % 1; int x = 33 + (int)(Math.Sin(f * 5 + i) * 4 + f * 10), y = 46 - (int)(f * 40); for (int yy = -2; yy <= 2; yy++) for (int xx = -2; xx <= 2; xx++) if (xx * xx + yy * yy < 3 + f * 3) P(x + xx, y + yy, 0xFFB0A8C8, .35 * (1 - f)); }
        if (hot == "Beute" || S.Bag.Any(i => i.New)) for (int i = 0; i < 9; i++) { double f = (T * .6 + R(i, 55)) % 1; int x = 32 + (int)(R(i, 56) * 40), y = 176 - (int)(f * 26); P(x, y, 0xFFFFF0A0, 1 - f); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) P(x + dx, y + dy, 0xFFFFD050, 1 - f); }
        Show(to);
    }
    /// <summary>Ein Held groß auf seinem Podest vor dem Zelt. open = schon freigeschaltet</summary>
    public static void Stand(WriteableBitmap to, Save S, int cls, double time, bool open)
    {
        T = time; const int cx = 112, foot = 163; Once("podest", () =>
        {
            const int hor = 112; Sky(0xFF141238, 0xFF5A4488, hor, false); Hills(hor); Ground(hor); var b = new Brush4(W, H);
            b.Poly(Cloth, .1, -34, 146, 24, 52, 34, 52, 92, 146); b.Poly([0xFF2A1620, 0xFF2A1620, 0xFF1A0E18, 0xFF1A0E18], 0, 8, 146, 29, 74, 50, 146); b.Limb(29, 56, 1.2, 29, 42, 1, DWood); b.Poly(Roof, .2, 30, 41, 44, 45, 30, 50);
            b.Ell(cx, foot, 54, 11, Stone); b.Poly(Stone, -.5, cx - 53, foot, cx + 53, foot, cx + 53, foot + 6, cx + 40, foot + 12, cx - 40, foot + 12, cx - 53, foot + 6); b.Ell(cx, foot - 2, 52, 10, Stone); Put(b); for (int i = 0; i < 40; i++) { double a = R(i, 80) * 6.28, q = Math.Sqrt(R(i, 81)); P(cx + (int)(Math.Cos(a) * q * 46), foot - 2 + (int)(Math.Sin(a) * q * 7), Stone[2]); }
            Night("podest", 0xFF6068A0, (cx, 112, 110, 0xFFFFC080, 1.05), (20, 180, 80, 0xFFFFC080, .4), (330, 190, 90, 0xFFFFC080, .4));
        });
        for (int i = 0; i < 14; i++) { double f = (T * .18 + R(i, 90)) % 1; int x = 40 + (int)(R(i, 91) * 150 + Math.Sin(T + i) * 4), y = foot - (int)(f * 120); P(x, y, 0xFFFFD070, .8 * (1 - f)); }
        var sp = Hero(S, cls, (int)(T * 5) % 8); Shadow(cx, foot - 1, 36, 6); C.Sprite(sp, cx - sp.W * 3 / 2, foot + 1 - (sp.H - 1) * 3, 3, false, open ? 1 : .25); Show(to);
    }
    static readonly Dictionary<string, BitmapSource> Rooms = new();
    /// <summary>Hintergrund der übrigen Seiten: holz, stein, zelt, himmel, wiese</summary>
    public static BitmapSource Room(string kind)
    {
        if (Rooms.TryGetValue(kind, out var r)) return r; T = 2;
        switch (kind)
        {
            case "stein": for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int row = y / 9, o = x + row % 2 * 9, k = o / 18; double n = R(k, row + 7); uint c = Sprites.Mix(Stone[2], n > .7 ? Stone[1] : Stone[3], n > .7 ? .35 : n * .6); if (R(x / 2, y) > .93) c = Sprites.Mix(c, Stone[3], .5); if (y % 9 == 0) c = Sprites.Mix(c, Stone[1], .5); if (y % 9 == 8 || o % 18 == 17) c = 0xFF1C1826; P(x, y, c); } Night("stein", 0xFF50506C, (0, 225, 150, 0xFFFF7A30, 1.1), (360, 225, 150, 0xFFFF7A30, 1.1), (180, 0, 120, 0xFFFFA050, .4)); break;
            case "zelt": for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { double u = (x - 180) / (90 + y * .9); int k = (int)Math.Floor(u * 7 + 100); uint c = k % 2 == 0 ? Cloth[2] : 0xFF6E3438; double f = u * 7 + 100 - k; if (f < .1) c = Sprites.Mix(c, 0xFF17101F, .4); else if (f > .86) c = Sprites.Mix(c, Cloth[0], .25); if (R(x / 5, y / 9) > .8) c = Sprites.Mix(c, 0xFF17101F, .1); P(x, y, c); } Night("zelt", 0xFF605878, (30, 10, 120, 0xFFFFC070, .9), (330, 10, 120, 0xFFFFC070, .9), (180, 230, 150, 0xFFFFA050, .5)); break;
            case "himmel": Sky(0xFF0A0C26, 0xFF2A2460, H, false); for (int i = 0; i < 60; i++) P((int)(R(i, 61) * W), (int)(R(i, 62) * H), 0xFFFFFFFF, .3 + R(i, 63) * .6); Hills(H); break;
            case "wiese": Sky(0xFF141238, 0xFF5A4488, 60, false); Hills(60); for (int y = 60; y < H; y++) for (int x = 0; x < W; x++) { double n = R(x / 3, y / 2) * .6 + R(x / 11, y / 5) * .5; P(x, y, n + By(x, y) * .3 > .82 ? 0xFF5C9A58 : n < .3 ? 0xFF2E6448 : 0xFF40804E); } for (int i = 0; i < 160; i++) { int x = (int)(R(i, 60) * W), y = 64 + (int)(R(i, 61) * 155); P(x, y, 0xFF8CC870); P(x, y - 1, 0xFF8CC870); P(x + 2, y, 0xFF6CAA5C); if (i % 6 == 0) P(x, y - 2, i % 2 == 0 ? 0xFFFFE27A : 0xFFFFA0C8); } Night("wiese", 0xFF6870A8, (20, 200, 120, 0xFFFFB060, .8), (340, 200, 120, 0xFFFFB060, .8)); break;
            default: Planks(-6, -6, W + 12, H + 12, DWood, 19, 11); for (int i = 0; i < 26; i++) { int x = (int)(R(i, 31) * W), y = (int)(R(i, 32) * H); for (int k = 0; k < 5; k++) P(x + k, y, DWood[3]); P(x + 2, y + 1, DWood[3]); } Night("holz", 0xFF706880, (20, 6, 130, 0xFFFFC070, .9), (340, 6, 130, 0xFFFFC070, .9), (180, 235, 160, 0xFFFFA050, .5)); break;
        }
        var b = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgr32, null, L, W * 4); b.Freeze(); return Rooms[kind] = b;
    }

    // ---------- Tafeln ----------
    static readonly Dictionary<(string, int, int, uint, uint), BitmapSource> Frames = new();
    static BitmapSource Made((string, int, int, uint, uint) key, int w, int h, Action<uint[]> paint) { if (Frames.TryGetValue(key, out var f)) return f; if (Frames.Count > 700) Frames.Clear(); var p = new uint[w * h]; paint(p); f = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, p, w * 4); f.Freeze(); return Frames[key] = f; }
    /// <summary>Tafel mit Holzrahmen und Nieten. card = Farbe der Füllung (0 = offen), metal = Farbe der Zierkante (0 = keine)</summary>
    public static BitmapSource Board(int w, int h, uint card, uint metal) => Made(("holz", w, h, card, metal), w, h, p =>
    {
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int e = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y)); bool cor = Math.Min(x, w - 1 - x) + Math.Min(y, h - 1 - y) < 1, lit = Math.Min(x, y) <= Math.Min(w - 1 - x, h - 1 - y); if (cor) continue; uint c; bool hor = Math.Min(y, h - 1 - y) <= Math.Min(x, w - 1 - x);
            if (e == 0) c = 0xFF17101F; else if (e <= 2) { double n = hor ? R(x / 6, y) : R(x + 50, y / 6); c = e == 1 ? lit ? Wood[0] : Wood[1] : lit ? Wood[1] : Wood[2]; c = Sprites.Mix(c, Wood[2], n > .7 ? .45 : 0); } else if (e == 3) c = metal != 0 ? Sprites.Mix(metal, lit ? 0xFF17101F : 0xFFFFFFFF, lit ? .2 : .12) : 0xFF17101F;
            else if (card == 0) continue; else { c = card; double n = R(x / 9, y); if (n > .82) c = Sprites.Mix(card, 0xFFFFFFFF, .03); else if (n < .16) c = Sprites.Mix(card, 0xFF0C0A12, .1); if (e == 4 && lit) c = Sprites.Mix(card, 0xFF0C0A12, .35); } p[y * w + x] = c;
        }
        if (w > 24 && h > 14) foreach (var (x, y) in new[] { (1, 1), (w - 4, 1), (1, h - 4), (w - 4, h - 4) }) for (int b = 0; b < 3; b++) for (int a = 0; a < 3; a++) p[(y + b) * w + x + a] = a + b == 0 ? 0xFFFFF0A8 : a + b < 3 ? 0xFFD8A040 : 0xFF7C4A1C;
    });
    /// <summary>Pergament mit gerissenem Rand. pin = mit Nadel angepinnt, spine = Buchfalz an dieser Stelle</summary>
    public static BitmapSource Sheet(int w, int h, bool pin, int spine = 0) => Made(("papier" + pin, w, h, (uint)spine, 0), w, h, p =>
    {
        int s0 = w + h * 3; for (int y = 0; y < h; y++)
        {
            int l = (int)(R(y / 3, s0) * 2.4), q = (int)(R(y / 3, s0 + 9) * 2.4); for (int x = l; x < w - q; x++)
            {
                int t = (int)(R(x / 4, s0 + 5) * 1.8), u = (int)(R(x / 4, s0 + 7) * 1.8); if (y < t || y >= h - 1 - u) continue; double e = Math.Min(Math.Min(x - l, w - q - 1 - x), Math.Min(y - t, h - 2 - u - y)), n = R(x / 3, y / 2 + s0); uint c = e < 1 ? Paper[3] : e < 2 ? Paper[2] : n > .95 ? Sprites.Mix(Paper[1], Paper[2], .3) : e < 7 && By(x, y) > e / 7 ? Sprites.Mix(Paper[1], Paper[2], .4) : Paper[1];
                if (spine > 0) { int d = Math.Abs(x - spine); if (d < 1) c = 0xFF6A4630; else if (d < 12 && By(x, y) > d / 12.0) c = Sprites.Mix(c, Paper[3], .55); } p[y * w + x] = c;
            }
        }
        for (int x = 2; x < w - 2; x++) if (p[(h - 1) * w + x] == 0) p[(h - 1) * w + x] = 0x70100A14; if (pin) { int m = w / 2; foreach (var (x, y, c) in new (int, int, uint)[] { (0, 0, 0xFFFF9A90), (1, 0, 0xFFE04A55), (0, 1, 0xFFE04A55), (1, 1, 0xFFE04A55), (2, 1, 0xFFA02838), (1, 2, 0xFFA02838), (2, 0, 0xFFE04A55), (0, 2, 0xFFA02838), (2, 2, 0xFF6A1828), (3, 3, 0x70100A14) }) if (y < h && m + x < w) p[y * w + m + x] = c; }
    });
    /// <summary>Holzbrett für Schilder</summary>
    public static BitmapSource Plank(int w, int h, bool hot = false) => Made((hot ? "gold" : "brett", w, h, 0, 0), w, h, p =>
    {
        uint[] r = hot ? Gold : DWood; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { bool e = x == 0 || y == 0 || x == w - 1 || y == h - 1; if (e && (x == 0 || x == w - 1) && (y == 0 || y == h - 1)) continue; double n = R(x / 7 + w, y * 3); p[y * w + x] = e ? 0xFF17101F : y == 1 ? r[0] : y == h - 2 ? r[2] : n > .8 ? Sprites.Mix(r[1], r[0], .35) : n < .22 && !hot ? Sprites.Mix(r[1], r[2], .5) : r[1]; }
        if (w > 12) foreach (int x in new[] { 3, w - 4 }) p[h / 2 * w + x] = hot ? r[3] : Iron[0];
    });
    /// <summary>Lederfassung für einen Gegenstand, 32×32, die Farbe zeigt die Seltenheit</summary>
    public static BitmapSource Socket(uint c, bool on) => Made(("platz" + on, 32, 32, c, 0), 32, 32, p =>
    {
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { int e = Math.Min(Math.Min(x, 31 - x), Math.Min(y, 31 - y)), k = Math.Min(x, 31 - x) + Math.Min(y, 31 - y); if (k < 3) continue; double d = Math.Sqrt((x - 15.5) * (x - 15.5) + (y - 15.5) * (y - 15.5)); p[y * 32 + x] = e == 0 || k == 3 ? 0xFF17101F : e <= 2 || k <= 5 ? on ? x + y < 31 ? 0xFFFFFFFF : 0xFFD8D4E8 : x + y < 31 ? Sprites.Mix(c, 0xFFFFFFFF, .3) : Sprites.Mix(c, 0xFF17101F, .3) : e == 3 || k == 6 ? 0xFF17101F : Sprites.Mix(0xFF2A1A24, c, By(x, y) < .5 - d / 34 ? .5 : .2); }
    });
    /// <summary>Runde Fassung für eine Fähigkeit, 26×26</summary>
    public static BitmapSource Round(uint c, bool lit) => Made(("rund" + lit, 26, 26, c, 0), 26, 26, p => { for (int y = 0; y < 26; y++) for (int x = 0; x < 26; x++) { double d = Math.Sqrt((x - 12.5) * (x - 12.5) + (y - 12.5) * (y - 12.5)); if (d < 13) p[y * 26 + x] = d > 12 ? 0xFF17101F : d > 10 ? lit ? x + y < 25 ? Gold[0] : Gold[2] : x + y < 25 ? Iron[1] : Iron[2] : Sprites.Mix(0xFF20162C, c, By(x, y) > d / 11 ? .45 : .2); } });
    /// <summary>Wachssiegel, 26×26</summary>
    public static BitmapSource Seal(uint c) => Made(("siegel", 26, 26, c, 0), 26, 26, p => { var b = new Brush4(26, 27); b.Ell(13, 13, 11.5, 11.5, [Sprites.Mix(c, 0xFFFFFFFF, .35), c, Sprites.Mix(c, 0xFF200818, .35), Sprites.Mix(c, 0xFF200818, .6)]); uint m = Sprites.Mix(c, 0xFF200818, .22); b.Ell(13, 13, 8.5, 8.5, [m, m, Sprites.Mix(m, 0xFF200818, .15), Sprites.Mix(m, 0xFF200818, .3)], false); Array.Copy(b.Px, p, p.Length); });
}
