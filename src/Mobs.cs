using System;
using System.Collections.Generic;
using static Leistenhelden.Bosses;

namespace Leistenhelden;

/// <summary>Die normalen Monster und die Haustiere, von Hand gesetzt wie Helden und Bosse. Mitte bei x = 18, Boden bei y = 28. Monster blicken nach links, Haustiere nach rechts.</summary>
static class Mobs
{
    public const int W = 54, H = 40, Ox = 9, Oy = 11;
    /// <summary>Arten, die über dem Boden schweben</summary>
    public static bool Flies(string id) => id is "bat" or "ghost" or "eye" or "flame" or "qualle" or "fisch" or "wolke" or "drohne" or "kristall";
    const uint K = Brush4.K, Wh = 0xFFFFFFFF, Ye = 0xFFFFD55A, Re = 0xFFEC4B56, Cy = 0xFF7DE8FF, Gr = 0xFF8CFF5A;
    /// <summary>Glühende Augenfarben. Die Leiste legt um genau diese Bildpunkte einen Lichtschein.</summary>
    public const uint GlowR = 0xFFFF3E2A, GlowY = 0xFFFFE83E, GlowG = 0xFF6CFF5C, GlowC = 0xFF70F4FF, GlowM = 0xFFFF5CE0;
    static uint Eyes(int v) => v switch { 1 => GlowY, 4 => GlowG, _ => GlowR };
    /// <summary>Böse Augen mit tief gezogenen Brauen; x, y = linke obere Ecke</summary>
    internal static void Glare(Brush4 b, double x, double y, uint c, double gap = 5)
    {
        if (b.Soft != null)
        {   // schräg gestellte Augen in dunklen Höhlen, hell in der Mitte
            uint[] hot = [c, c, c, c], core = [Sprites.Mix(c, Wh, .75), 0, 0, 0]; core[1] = core[2] = core[3] = core[0]; uint[] pit = [0xFF0C0712, 0xFF0C0712, 0xFF0C0712, 0xFF0C0712];
            foreach (int d in new[] { 1, -1 }) { double o = d > 0 ? x : x + gap + 2.6; b.Poly2(pit, o - d * 1.5, y - 1.7, o + d * 3.9, y + 1.1, o + d * 3.4, y + 3.3, o + d * .8, y + 3.4, o - d * 1.2, y + 1.5); b.Poly2(hot, o - d * .5, y - .1, o + d * 3.1, y + 1.7, o + d * 2.4, y + 2.6, o + d * .6, y + 2.3); b.Poly2(core, o + d * .5, y + .9, o + d * 2.2, y + 1.7, o + d * 1.2, y + 2); } return;
        }
        uint[] g = [c, c, c, c]; b.Stamp(x - 1, y - 1, "kkk..|k1kk.|k11kk|kk11k|.kkkk", g); b.Stamp(x + gap - 1, y - 1, "..kkk|.kk1k|kk11k|k11kk|kkkk.", g);
    }
    /// <summary>Aufgerissenes Maul mit spitzen Zähnen</summary>
    internal static void Maw(Brush4 b, double x, double y, int w, int h)
    {
        if (b.Soft != null)
        {   // Rachen mit Zunge, oben und unten unterschiedlich lange Reißzähne
            uint[] F(uint c) => [c, c, c, c]; double cx = x + w / 2.0, hh = h + 1.2; b.Poly2(F(0xFF12060E), x - 1.3, y - 1.2, x + 1, y - .5, x + w - 1, y - .5, x + w + 1.3, y - 1.4, x + w + .6, y + hh * .55, x + w - 1.4, y + hh, x + 1.4, y + hh, x - .6, y + hh * .55);
            if (h > 2) b.Poly2(F(0xFF6A1024), x + .8, y + 1, x + w - .8, y + 1, x + w - 2, y + hh - .6, x + 2, y + hh - .6); if (h > 3) b.Poly2(F(0xFFC8405A), cx - w * .28, y + hh - .7, cx - w * .1, y + hh - 1.9, cx + w * .15, y + hh - 1.9, cx + w * .3, y + hh - .7);
            int n = Math.Max(3, (int)Math.Round(w / 2.2)); double g = w / (double)n; for (int i = 0; i < n; i++) { double tx = x + g * (i + .5), len = (i == 0 || i == n - 1 ? 1.25 : i % 2 == 0 ? .95 : .7) * Math.Min(3, h * .62 + .5); b.Poly2(F(0xFFFFF6DC), tx - g * .46, y - .7, tx + g * .46, y - .7, tx, y - .7 + len); b.Poly2(F(0xFFD0BC94), tx + g * .08, y - .7, tx + g * .46, y - .7, tx, y - .7 + len); }
            if (h > 2) for (int i = 0; i < n - 1; i++) { double tx = x + g * (i + 1), len = (i % 2 == 0 ? 1 : .7) * Math.Min(2.4, h * .45); b.Poly2(F(0xFFF2E4C2), tx - g * .4, y + hh, tx + g * .4, y + hh, tx, y + hh - len); } return;
        }
        b.Dot(x, y - 1, K, w, h + 2); b.Dot(x - 1, y - 1, K, w + 2, h); if (h > 2) b.Dot(x + 1, y + 1, 0xFF6A1024, w - 2, h - 2); if (h > 4) b.Dot(x + 2, y + h - 2, 0xFFC03048, w - 5, 1);
        for (int i = 0; i < w; i++) { if (i % 3 == 0) { b.Dot(x + i, y, 0xFFFFF8E0, 1, h > 3 ? 3 : 2); if (i + 1 < w) b.Dot(x + i + 1, y, 0xFFD8C8A0); } else if (i % 3 == 2 && h > 2) { b.Dot(x + i, y + h - 2, 0xFFFFF8E0, 1, 2); } }
    }
    /// <summary>Reihe von Stacheln, jeweils Fußpunkt x, y und Spitze</summary>
    static void Spikes(Brush4 b, uint[] r, double w, params double[] p) { for (int i = 0; i < p.Length; i += 4) b.Poly(r, .15, p[i] - w, p[i + 1], p[i + 2], p[i + 3], p[i] + w, p[i + 1]); }
    static void Claw(Brush4 b, double x, double y, int d) { if (b.Soft != null) { for (int i = -1; i < 2; i++) b.Poly(Bone, .1, x + d * .6, y + i * 1.9 - 1, x + d * (i == 0 ? 4.4 : 3.6), y + i * 2.5 + .5, x + d * .6, y + i * 1.9 + .9); return; } for (int i = 0; i < 3; i++) { b.Dot(x + d * (i == 1 ? 3 : 2), y - 2 + i * 2, 0xFFFFF8E0); b.Dot(x + d * (i == 1 ? 2 : 1), y - 2 + i * 2, 0xFFD8C8A0); } }
    /// <summary>Düstere Farbstufen: satte Mitte, tiefe Schatten</summary>
    internal static uint[] Grim(double h, double s, double l) => [Sprites.Hsl((h + 12) % 360, s, Math.Min(.78, l * 1.3 + .04)), Sprites.Hsl(h, s, l * .86), Sprites.Hsl((h + 342) % 360, s * .95, l * .5), Sprites.Hsl((h + 325) % 360, s * .9, l * .27)];
    public static bool Tame(string id) => id is "pinguin" or "katze" or "fuchs" or "eule" or "roboter" or "drache" or "kobold" or "haendler" or "schrein" or "schmied";

    /// <param name="v">laufende Nummer der Variante innerhalb der Art, bestimmt Beiwerk</param>
    /// <param name="frame">0-7 Ruhe, 8-11 Angriff, 12-19 Laufen</param>
    public static uint[] Draw(string id, double hue, double sat, double light, int v, int frame, int zart = 1, bool soft = false)
    {
        var b = new Brush4(W, H, zart) { Ox = Ox, Oy = Oy, Zoom = id is "drache" or "eule" or "roboter" ? .76 : id is "pinguin" or "katze" or "fuchs" ? .88 : 1 }; if (soft) b.Mold(); (frame, double part, bool fine) = Fluent.Read(frame); bool hit = frame is >= 8 and < 12, walk = frame >= 12; double t = hit ? .25 : ((walk ? frame - 12 : frame) + part) / 8.0;
        double Rd(double v) => fine ? v : Math.Round(v); double s = Rd(Math.Sin(t * Math.Tau) * 1.2), c = Rd(Math.Cos(t * Math.Tau) * 1.2), A = hit ? Fluent.Strike(frame - 8, part, fine) : 0, l = walk ? Math.Sin(t * Math.Tau) * 2.4 : 0; var m = Tame(id) ? R(hue, sat, light) : Grim(hue, sat, light); if (hit) s = 0; if (soft && !Tame(id)) b.Mute = m[0];
        switch (id)
        {
            case "slime": Slime(b, m, s, A, v); break; case "bug": Bug(b, m, s, l, A, v); break; case "bat": Bat(b, m, c, A, v); break; case "cookie": Cookie(b, m, s, l, A, v); break;
            case "worm": Worm(b, m, s, l, A, v); break; case "ghost": Ghost(b, m, s, c, A, v); break; case "rat": Rat(b, m, s, l, A, v); break; case "golem": Golem(b, m, s, l, A, v); break;
            case "skeleton": Skeleton(b, m, s, l, A, v); break; case "mimic": Mimic(b, m, s, A, v); break; case "eye": Eye(b, m, s, c, A, v); break; case "imp": Imp(b, m, s, c, l, A, v); break;
            case "flame": Flame(b, hue, sat, light, s, c, A, v); break; case "qualle": Jelly(b, m, s, c, A, v); break; case "krabbe": Crab(b, m, s, l, A, v); break; case "fisch": Fish(b, m, s, c, A, v); break;
            case "wolke": Cloud(b, m, s, c, A, v); break; case "drohne": Drone(b, m, s, frame, A, v); break; case "ritter": Knight(b, m, s, l, A, v); break; case "spinne": Spider(b, m, s, l, A, v); break;
            case "pilz": Shroom(b, m, s, l, A, v); break; case "schlange": Snake(b, m, s, c, A, v); break; case "pflanze": Plant(b, m, s, c, A, v); break; case "kristall": Crystal(b, m, s, c, A, v); break; case "glitch": Glitch(b, m, s, l, frame, A, v); break;
            case "pinguin": Penguin(b, m, s, l); break; case "katze": Cat(b, m, s, l, false); break; case "fuchs": Cat(b, m, s, l, true); break; case "eule": Owl(b, m, s, l); break; case "roboter": Robot(b, m, s, l, frame); break; case "drache": Dragonet(b, m, s, c, l); break;
            case "kobold": Kobold(b, m, s, l, v); break; case "haendler": Merchant(b, s, c); break; case "schrein": Shrine(b, s, c, walk); break; case "schmied": Smith(b, frame, part); break;
            default: throw new ArgumentException(id);
        }
        return b.Px;
    }
    static void Slime(Brush4 b, uint[] m, double s, double A, int v)
    {
        double z = Math.Max(0, A), h = 11 - s * .9 + A * 2, w = 13 + s * .8 - A, y = 28 - h * .8, x = 18 - z * 2, t = y - h;
        if (v == 0) Spikes(b, m, 2, x - 6, t + 4, x - 9, t - 4, x, t + 2, x - 1, t - 7, x + 6, t + 4, x + 9, t - 3); if (v == 1) { b.Limb(x + 4, t + 4, 1.1, x + 9, t - 7, 1, Steel); b.Limb(x + 5, t - 2, .9, x + 9.6, t - .4, .9, Gold); b.Limb(x + 9, t - 7, 1, x + 10, t - 9.5, 1, Wood); Spikes(b, m, 2, x - 5, t + 3, x - 8, t - 4); }
        if (v == 2) { b.Curve(Bone, x - 6, t + 3, 2.2, x - 10, t - 1, 1.7, x - 8, t - 6, .6); b.Curve(Bone, x + 6, t + 3, 2.2, x + 10, t - 1, 1.7, x + 8, t - 6, .6); }
        b.Ell(x, y, w, h, m); for (int i = 0; i < 4; i++) b.Limb(x - 10 + i * 6.4, 26, 1.6, x - 11 + i * 7, 27.2, 1.5, m); b.Dot(x - 7, y - h * .7, m[0], 4); b.Dot(x - 9, y - h * .7 + 1, m[0], 2, 2);
        b.Stamp(x + 5, y + 1, ".3333.|343433|333333|.3434.|......", [m[0], m[0], m[2], m[3]]); b.Dot(x + 8, y - 5, m[0], 2, 2); b.Dot(x + 10, y - 1, m[0]); Glare(b, x - 8, y - 5, Eyes(v)); Maw(b, x - 9, y + 1 - z * .5, 13, z > 0 ? 6 : 4); if (z == 0) b.Dot(x - 5, y + 6, m[0], 1, 2 + (s > 0 ? 1 : 0));
    }
    static void Bug(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, z = Math.Max(0, A), f = -z * 3; foreach (int i in new[] { 0, 1, 2 }) { double q = i % 2 == 0 ? l : -l; b.Curve(Dark, 15 + i * 6, 20, 1.6, 10 + i * 8 + q, 16 + i, 1.4, 8 + i * 9 + q, 27.5, .7); }
        b.Ell(22, 15 + y, 12.5, 10, m); Spikes(b, Bone, 1.8, 16, 7 + y, 14, 0 + y, 22, 5.5 + y, 23, -2.5 + y, 28, 7.5 + y, 32, 1 + y); b.Curve(Dark, 12, 9 + y, .6, 20, 12 + y, .6, 33, 18 + y, .6); b.Dot(17, 8 + y, m[0], 4); b.Dot(15, 9 + y, m[0], 2);
        b.Curve(Bone, 7 + f, 22 + y, 2, 0 + f, 23 + y - z * 2, 1.7, -2 + f + (z > 0 ? 0 : 1), 18 + y - z, .6); b.Ell(9 + f, 17 + y, 7.5, 7, Dark); b.Curve(Bone, 7 + f, 24 + y, 1.9, 1 + f, 27 + y, 1.5, -2 + f, 23 + y + z * 3, .6); b.Curve(Iron, 8 + f, 11 + y, 1.8, 5 + f, 5 + y, 1.4, 1 + f, 2 + y, .6);
        Glare(b, 4 + f, 13 + y, Eyes(v)); Maw(b, 4 + f, 20 + y, 8, z > 0 ? 5 : 3); if (v == 0) { b.Ell(18, 18 + y, 1.8, 1.8, Dark, false); b.Ell(25, 19 + y, 2.2, 2.2, Dark, false); b.Ell(25, 11 + y, 1.8, 1.8, Dark, false); } else b.Stamp(21, 13 + y, v == 1 ? ".ww.|w..w|..w.|....|..w." : ".yy|.yy|.yy|...|.yy");
    }
    static void Bat(Brush4 b, uint[] m, double c, double A, int v)
    {
        double w = A != 0 ? -6 : c * 6, y = 14 - c, x = 18; for (int d = -1; d <= 1; d += 2) b.Poly(m, -.35, x + d * 3, y - 2, x + d * 10, y - 9 + w * .6, x + d * 22, y - 5 + w * 1.2, x + d * 19, y + 6 + w * .9, x + d * 15.5, y + 2 + w * .5, x + d * 13, y + 9 + w * .4, x + d * 10, y + 4 + w * .3, x + d * 7, y + 10, x + d * 3, y + 5);
        b.Poly(m, .2, x - 7, y - 3, x - 9, y - 13, x - 1, y - 6); b.Poly(m, 0, x + 7, y - 3, x + 9, y - 13, x + 1, y - 6); b.Limb(x - 3, y + 5, 1, x - 3, y + 8, .8, Dark); b.Limb(x + 3, y + 5, 1, x + 3, y + 8, .8, Dark);
        b.Ell(x, y, 7.6, 7.2, m); Glare(b, x - 5, y - 4, Eyes(v == 1 ? 0 : v == 4 ? 1 : v)); if (A > 0) Maw(b, x - 4, y + 1, 8, 5); else { b.Dot(x - 4, y + 2, K, 8, 2); b.Dot(x - 3, y + 2, 0xFFFFF8E0, 1, 4); b.Dot(x + 2, y + 2, 0xFFFFF8E0, 1, 4); } b.Dot(x - 3, y - 5, m[0], 2);
        string? g = v switch { 0 => "kkkkkkkk|kwwwwwwk|kwRwwRwk|kwwRRwwk|kkkkkkkk", 1 => "kkkkkkkk|krrwrwrk|krrrwrrk|krrwrwrk|kkkkkkkk", 2 => "kkkkkkkk|keeeEEek|keeeEEek|keEEEEek|kkkkkkkk", 3 => ".kkkkkk.|kwkwwkwk|.kwwwwk.|.kwkkwk.|..kkkk..", 4 => "...yk...|...yk...|.k.yk...|.yk.yk..|..yyk...", _ => null }; if (g != null) b.Stamp(x - 4, y + 8, g);
    }
    static void Cookie(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double z = Math.Max(0, A), y = 12 + s * .5, x = 18 - z * 2; b.Limb(x - 5, 21, 2.2, x - 5 - l, 26, 2.2, m); b.Limb(x + 5, 21, 2.2, x + 5 + l, 26, 2.2, m); b.Curve(m, x + 11, y + 1, 2.2, x + 16, y + 5, 2, x + 15, y + 11 - s, 2.4); Claw(b, x + 14, y + 13 - s, -1);
        b.Ell(x, y, 13, 12, m); b.Cut(x + 12, y - 10, 5.5); b.Cut(x + 3, y - 14, 3.2); uint d = v == 1 ? 0xFFD8C8A0 : 0xFF241018; foreach (var (a, q) in new[] { (-3, -9), (5, -4), (8, 2), (-11, 3), (5, 8), (9, 6) }) { b.Dot(x + a, y + q, d, 2, 2); b.Dot(x + a, y + q + 1, K); }
        b.Stamp(x + 4, y - 7, "k....|kk...|.kk..|..kk.|...k.|...kk"); b.Stamp(x - 12, y - 4, "k..|.k.|kk.|..k"); if (v == 2) foreach (var (a, q, k) in new[] { (-6, -8, Re), (8, -2, Cy), (-11, 0, Gr), (10, 4, Ye) }) b.Dot(x + a, y + q, k, 2);
        Glare(b, x - 8, y - 5, Eyes(v)); Maw(b, x - 9, y + 2, 14, z > 0 ? 7 : 5); double hx = x - 14 - z * 5, hy = y + 6 - A * 6 + s; b.Curve(m, x - 11, y + 2, 2.2, x - 15, y + 1 - A * 2, 2, hx, hy, 2.6); Claw(b, hx - 1, hy, -1);
        if (v == 1) b.Stamp(hx - 5, hy - 9, ".kkkk..|kbbwbk.|kbwbbk.|kbbbbk.|.kkkkk.|....kYk|.....kk");
    }
    static void Worm(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double z = Math.Max(0, A), h = s * 1.2 + l * .8, f = -A * 4, y = 8 - s * .6 + z * 3; bool eel = v > 2; b.Curve(m, 38, 19 - s, .8, 35, 25, 2.6, 29, 23 - h, 4.2, 22, 23.5, 5.2, 15 + f * .4, 19, 5.6, 12 + f, y + 1, 6);
        Spikes(b, eel ? R(v * 70, .7, .5) : Bone, 1.7, 18, 14, 21, 8, 23, 18.5 - h * .6, 26, 12 - h, 29, 19.5 - h, 33, 13 - h, 15.5 + f, y - 1, 21 + f, y - 6); foreach (var (px, py) in new[] { (31.0, 22.0 - h), (25, 21 - h * .5), (19, 21), (14 + f * .4, 15) }) { b.Dot(px, py, m[3], 1, 5); b.Dot(px - 1, py, m[0], 1, 2); }
        b.Ell(11 + f, y, 8, 7.6, m); b.Ell(8 + f, y + 2.6, 5.6 + z, 5 + z * 1.2, [K, K, K, K]); b.Ell(8 + f, y + 2.6, 3 + z, 2.6 + z * 1.2, [0xFF8E2038, 0xFF6A1024, 0xFF4A0818, 0xFF4A0818], false); for (int i = 0; i < 9; i++) { double a = i * Math.Tau / 9 + .2, q = 4.2 + z; b.Dot(8 + f + Math.Cos(a) * q, y + 2.2 + Math.Sin(a) * q * .9, 0xFFFFF8E0, 1, 2); }
        Glare(b, 7 + f, y - 6, Eyes(v)); b.Dot(16 + f, y - 2, Eyes(v)); b.Dot(17 + f, y + 1, Eyes(v));
        if (v == 0) { b.Limb(38, 18 - s, 1.8, 38, 15 - s, 2, Iron); b.Dot(37, 11 - s, Ye, 1, 2); b.Dot(39, 11 - s, Ye, 1, 2); } if (v == 2) b.Stamp(23, 9 - h, "kkkkkkkkk|kwwwwwwwk|kwRwwwRwk|kwwRwRwwk|kwwwRwwwk|kkkkkkkkk"); if (v == 4) { b.Stamp(28, 6 + s, ".y.|yy.|.yy|.y."); b.Stamp(22, 3 - s, ".y|yy|y."); }
    }
    static void Ghost(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), y = 9 + s * .5, x = 18 - A * 2; b.Curve(m, x + 8, y + 3, 2.6, x + 14, y + 2 + c, 2, x + 16, y + 8 + c, 1.2); b.Stamp(x + 14, y + 8 + c, "e.e.e|E.e.E|..E..");
        b.Poly(m, .05, x - 9, y - 2, x + 9, y - 2, x + 11, y + 8, x + 14, y + 17 + c, x + 9, y + 13, x + 7, y + 19 - c, x + 3, y + 13, x, y + 20 + c, x - 3, y + 13, x - 7, y + 18 - c, x - 8, y + 12, x - 12, y + 15 + c, x - 10, y + 6); b.Poly(m, .1, x - 9, y + 6, x - 10, y - 3, x - 5, y - 9, x + 3, y - 13, x + 8, y - 8, x + 10, y, x + 9, y + 6, x, y + 9);
        b.Ell(x - 2, y, 6.4, 7, [K, K, K, K], false); b.Dot(x + 4, y + 10, m[3], 1, 6); b.Dot(x - 1, y + 11, m[3], 1, 5); Glare(b, x - 6, y - 3, v == 3 ? GlowM : v == 1 ? GlowG : v == 2 ? GlowR : GlowC); if (z > 0) Maw(b, x - 6, y + 3, 8, 4); else for (int i = 0; i < 3; i++) b.Dot(x - 5 + i * 3, y + 4, 0xFFD8C8A0, 1, 2);
        double hx = x - 14 - z * 5, hy = y + 4 - A * 5 - c; b.Curve(m, x - 7, y + 5, 2.8, x - 12, y + 7 - A * 2, 2.2, hx, hy, 1.6); b.Stamp(hx - 4, hy - 2, "eee..|...EE|eeeE.|...EE|eee..");
        switch (v)
        {
            case 0: b.Stamp(x + 1, y + 8, "kkkkkkkk|kwwwwwwk|kwRwwRwk|kwwRRwwk|kwRwwRwk|kkkkkkkk"); break;
            case 1: for (int i = 0; i < 4; i++) b.Stamp(x - 8 + i * 5, y + 7 + i % 2, ".kk.|kEEk|k..k|.EE."); break;
            case 2: b.Curve(Bone, x - 6, y - 7, 1.8, x - 10, y - 11, 1.4, x - 8, y - 15, .6); b.Curve(Bone, x + 5, y - 9, 1.8, x + 10, y - 12, 1.4, x + 9, y - 16, .6); break;
            case 4: b.Stamp(x + 1, y + 8 + c, "kkkkkkkk|kBwwwBBk|kBwwwBBk|kBBBBBBk|kBwwwwBk|kkkkkkkk"); break;
            case 5: b.Stamp(x + 1, y - 17, "..y...|.yyyy.|..y..y|y..y..|.yyyy.|...y.."); break;
        }
    }
    static void Rat(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double z = Math.Max(0, A), y = s * .5, f = -z * 4; uint[] pink = Grim(345, .45, .62); b.Curve(pink, 30, 23, 1.7, 37, 24, 1.4, 39, 16 + s, 1.1, 35, 11 + s, .7); b.Curve(m, 27, 20, 3, 30 + l, 24, 2, 27 + l, 27, 1.7); b.Curve(m, 16, 21, 2.4, 14 - l, 25, 1.8, 11 - l, 27, 1.5);
        Spikes(b, m, 2.2, 14, 9 + y, 17, 1 + y, 19, 6.5 + y, 23, -1.5 + y, 25, 7.5 + y, 30, 1 + y, 30, 12 + y, 36, 7 + y); b.Ell(22, 16 + y, 11.5, 9.5, m); b.Dot(17, 9 + y, m[0], 5); b.Dot(24, 12 + y, m[0], 3); b.Dot(22, 21 + y, m[3], 6); b.Dot(26, 18 + y, m[3], 3);
        b.Poly(pink, .1, 14 + f, 11 + y, 15 + f, 1 + y, 20 + f, 6 + y, 18 + f, 12 + y); b.Curve(m, 14 + f, 15 + y, 6.4, 8 + f, 17 + y, 4.8, 1 + f, 19 + y, 2.4); b.Poly(pink, .1, 8 + f, 11 + y, 7 + f, 2 + y, 13 + f, 6 + y, 12 + f, 12 + y);
        b.Dot(-2 + f, 17 + y, 0xFFFF6FA0, 2, 2); Glare(b, 5 + f, 11 + y, v == 1 ? GlowY : GlowR, 5); if (z > 0) { b.Poly(m, 0, 1 + f, 24 + y, 11 + f, 21 + y, 9 + f, 27 + y, 3 + f, 28 + y); Maw(b, 0 + f, 20 + y, 9, 5); } else { Maw(b, 0 + f, 20 + y, 9, 2); b.Dot(1 + f, 22 + y, 0xFFFFF8E0, 1, 3); b.Dot(3 + f, 22 + y, 0xFFFFF8E0, 1, 2); }
        b.Limb(13, 24, 1.8, 10 + l, 27, 1.6, pink); b.Dot(7 + l, 27, 0xFFFFF8E0, 2); if (v == 0) { b.Curve(Iron, 6 + f, 24 + y, .8, 1 + f, 26, .8, -3 + f, 23 + s, .8); b.Dot(-5 + f, 21 + s, Ye, 1, 2); b.Dot(-3 + f, 21 + s, Ye, 1, 2); }
        if (v == 1) { b.Curve(Red, 15 + f, 23 + y, 1.6, 20 + f, 19 + y, 2, 20 + f, 11 + y, 1.5); b.Curve(Red, 20 + f, 18 + y, 1.6, 26 + f, 21 + y, 1.4, 30 + f, 18 + s, .8); } if (v == 2) b.Stamp(21, 13 + y, "kkkkkkk|kyyyyyk|kykykyk|kyyyyyk|kkkkkkk");
    }
    static void Golem(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, f = -Math.Max(0, A) * 4, up = A < 0 ? 9 : 0; b.Limb(23, 21, 3.2, 23 + l, 26, 3, m); b.Limb(13, 21, 3.2, 13 - l, 26, 3, m); b.Curve(m, 27, 11 + y, 3.8, 31, 16 + y, 3, 31 + l * .5, 21 + s, 3.8);
        b.Poly(m, .05, 8, 7 + y, 26, 6 + y, 29, 13 + y, 24, 23 + y, 12, 23 + y, 7, 14 + y); b.Ell(14, 6 + y, 6, 5.5, m); Spikes(b, m, 2.4, 20, 7 + y, 21, -2 + y, 26, 8 + y, 31, 0 + y); Glare(b, 9, 2 + y, v == 3 ? GlowG : v is 1 or 4 ? GlowC : GlowY); Maw(b, 9, 8 + y, 9, A > 0 ? 4 : 2); b.Dot(12, 1 + y, m[0], 3); b.Dot(22, 9 + y, m[0], 3); b.Dot(24, 18 + y, m[3], 2); b.Dot(17, 21 + y, m[3], 3);
        switch (v)
        {
            case 0: b.Curve(Snow, 10, 1.5 + y, 1.4, 14, 0 + y, 2, 18, 1.5 + y, 1.4); b.Curve(Snow, 24, 6.5 + y, 1.6, 28, 8 + y, 1.6); break; case 1: b.Stamp(15, 13 + y, "bbb.b|b...b|b.bbb|b....|bbbbb"); break;
            case 2: b.Poly(Snow, .2, 20, 7 + y, 23, -2 + y, 25, 7 + y); b.Poly(Snow, 0, 25, 8 + y, 30, 1 + y, 29, 10 + y); break;
            case 3: b.Stamp(13, 12 + y, "E.E.E.E|kkkkkkk|kdvddvk|kddvddk|kdvddvk|kkkkkkk|E.E.E.E"); break; case 4: for (int i = 0; i < 4; i++) { b.Dot(13 + i * 3, 12 + y, K, 1, 9); b.Dot(14 + i * 3, 12 + y, Wh, 1, 8); } break;
            default: b.Stamp(12, 11 + y, "y......o..|oo...yo...|.oy.oo....|..ooy.....|...oo.....|..y..oo...|.oo...yo..|.o......o."); b.Dot(26, 12 + y, Ye, 2); break;
        }
        b.Curve(m, 8, 15 + y, 3, 4 + f * .5, 17.5 + y - up, 2.8, 3 + f, 21 - s - up * 1.6 - Math.Max(0, A) * 3, 4.2, 3 + f, 21.5 - s - up * 1.6 - Math.Max(0, A) * 3, 4.2);
    }
    static void Skeleton(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, sw = A < 0 ? -8 : Math.Max(0, A) * 6; if (v == 2) b.Poly(Red, -.3, 14, 14 + y, 23, 14 + y, 29, 26 + s, 24, 24, 20, 27);
        b.Limb(20, 21, 1.3, 21 + l, 27, 1.3, m); b.Limb(15, 21, 1.3, 14 - l, 27, 1.3, m); b.Limb(22, 15 + y, 1.4, 26, 20 + y - s, 1.4, m); b.Poly(Dark, 0, 13, 14 + y, 23, 14 + y, 21, 22, 14, 22); for (int i = 0; i < 3; i++) b.Dot(13 + i / 2, 15 + y + i * 2, m[i == 0 ? 0 : 1], 8 - i); b.Dot(17, 14 + y, m[1], 2, 8);
        b.Ell(17, 6 + y, 8, 7.2, m); b.Poly(m, .1, 11, 10 + y, 20, 10 + y, 19, 15 + y + Math.Max(0, A), 12, 15 + y + Math.Max(0, A)); b.Stamp(10, 3 + y, "kkkk.kkkk|kkkk.kkkk|kkkk.kkkk|.kk...kk."); b.Dot(11, 4 + y, v == 1 ? GlowG : GlowR, 2, 2); b.Dot(16, 4 + y, v == 1 ? GlowG : GlowR, 2, 2); b.Dot(13, 9 + y, K, 2); if (v == 2) { b.Curve(Bone, 11, 1 + y, 1.8, 7, -3 + y, 1.4, 9, -8 + y, .6); b.Curve(Bone, 23, 1 + y, 1.8, 28, -3 + y, 1.4, 26, -8 + y, .6); } b.Stamp(11, 11 + y, "kwkwkwkwk|kkkkkkkkk|.w.w.w.w."); b.Dot(12, 0 + y, m[0], 5); b.Stamp(20, 0 + y, "k.|.k|k.|.k");
        if (v == 1) { b.Poly(R(45, .75, .55), .2, 21, 13 + y, 26, 13 + y, 27, 15 + y, 33, 15 + y, 33, 25 + y, 21, 25 + y); b.Dot(23, 18 + y, 0xFFC98526, 9); }
        if (v == 0) { b.Poly(Snow, .2, 10, 1 + y, 20, -2.5 + y, 25, 0 + y, 24, 4 + y); b.Dot(15, 0 + y, 0xFF7098C4, 6); }
        if (sw >= 0) b.Limb(6 - sw * .4, 16 + y, 1.2, 1 - sw * .3, 6 + y + sw * 1.8, 1.1, Steel); else b.Limb(9, 7, 1.2, 5, -2, 1.1, Steel); double hy = sw < 0 ? 9 : 17; b.Limb(13, 16 + y, 1.4, 7 - Math.Max(0, sw) * .4, hy + y, 1.5, m); b.Dot(4 - Math.Max(0, sw) * .4, hy - 2 + y, 0xFFC98526, 5);
    }
    static void Mimic(Brush4 b, uint[] m, double s, double A, int v)
    {
        double o = A > 0 ? 8 : A < 0 ? 0 : 5 + s, y = 14, x = 18 - Math.Max(0, A) * 2; b.Poly(Dark, -.4, x - 11, y - o, x + 11, y - o, x + 11, y + 5, x - 11, y + 5); if (o > 1) for (int i = 0; i < 5; i++) { b.Stamp(x - 10 + i * 4, y - o, "eee|eee|.e.|.e."); b.Stamp(x - 9 + i * 4, y - 1, ".e.|.e.|eee|eee"); }
        b.Poly(m, .15, x - 12, y - o, x - 11, y - 6 - o, x - 7, y - 9 - o, x + 8, y - 9 - o, x + 12, y - 5 - o, x + 12, y - o); b.Poly(m, .1, x - 12, y + 3, x + 12, y + 3, x + 11, 28, x - 11, 28); b.Dot(x - 10, y + 8, m[2], 20); b.Dot(x - 5, y - 5 - o, m[2], 10);
        b.Limb(x - 11, y - o, .9, x + 11, y - o, .9, Gold); b.Limb(x - 11, y + 3, .9, x + 11, y + 3, .9, Gold); foreach (int i in new[] { -9, 9 }) { b.Limb(x + i, y - 7 - o, 1, x + i, y - 1 - o, 1, Gold); b.Limb(x + i, y + 4, 1, x + i, 27, 1, Gold); }
        Glare(b, x - 5, y - 7 - o, v == 2 ? GlowM : GlowR, 6); foreach (int d in new[] { -1, 1 }) b.Curve(m, x + d * 11, 18, 2, x + d * 15, 22 + s * d, 1.8, x + d * 15, 27, 1.5); b.Curve(Red, x + 1, y + 2, 1.8, x - 4, y + 4 - s, 2, x - 7 - Math.Max(0, A) * 7, y + 8 - s - Math.Max(0, A) * 4, 1.6);
        if (v == 0) for (int i = 0; i < 7; i++) b.Dot(x + 3 + i % 2, y + 5 + i, i % 2 == 0 ? Wh : 0xFF68718E, 2); else if (v == 1) { b.Limb(x + 4, y - 8 - o, .9, x + 4, y - 1 - o, .9, Wood); b.Limb(x + 4, y + 4, .9, x + 4, 27, .9, Wood); b.Stamp(x + 2, y + 6, "yyyyy|y...y|yyyyy"); } else b.Stamp(x + 1, y + 5, ".kkkkk.|kwwwwwk|kwkwkwk|kwwwwwk|.kwkwk.|..kkk..");
    }
    static void Eye(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 13 + s * .5, x = 18, z = Math.Max(0, A); foreach (int i in new[] { -2, -1, 0, 1, 2 }) b.Curve(m, x + i * 3.2, y + 7, 1.7, x + i * 4 + (i % 2 == 0 ? s : c), y + 11, 1.4, x + i * 4.4 - (i % 2 == 0 ? c : s), y + 14 - Math.Abs(i), .8);
        if (v == 3) { b.Curve(Bone, x - 7, y - 7, 2, x - 11, y - 11, 1.4, x - 9, y - 14, .7); b.Curve(Bone, x + 7, y - 7, 2, x + 11, y - 11, 1.4, x + 9, y - 14, .7); } if (v == 5) { b.Poly(m, .2, x - 9, y - 4, x - 11, y - 14, x - 2, y - 8); b.Poly(m, 0, x + 9, y - 4, x + 11, y - 14, x + 2, y - 8); }
        b.Ell(x, y, 10.5, 10, m); b.Ell(x - 1.5, y + .5, 8.4, 7.4, Snow); double q = x - 4 - z; b.Ell(q, y + .5, 4.6, 5, v % 3 == 0 ? Red : v % 3 == 1 ? Steel == null ? m : R(210, .8, .5) : R(130, .7, .42)); b.Dot(q, y - 4, K, 2, 9); b.Dot(q - 1, y - 2, K, 4, 5); b.Dot(q - 2, y - 3, v == 1 || v == 4 ? GlowC : v == 2 || v == 5 ? GlowG : GlowR, 2, 2); b.Dot(x + 3, y - 3, Re, 3); b.Dot(x + 5, y - 2, Re, 2); b.Dot(x + 3, y + 3, Re, 3); b.Dot(x + 5, y + 2, Re, 2); b.Dot(x + 2, y + 5, Re, 2); Maw(b, x - 6, y + 8, 12, A > 0 ? 4 : 2); if (v is 1 or 4) Spikes(b, m, 1.8, x - 8, y - 5, x - 13, y - 11, x + 8, y - 5, x + 13, y - 11);
        double lid = A < 0 ? 5 : 2.5; b.Poly(m, .1, x - 10, y - 2, x - 7, y - 8, x, y - 10.5, x + 7, y - 8, x + 10, y - 1, x + 5, y - 7 + lid, x - 6, y - 6 + lid + 1);
        switch (v)
        {
            case 0: b.Limb(x - 10, y - 8, 1.3, x + 9, y - 8, 1.3, Dark); b.Poly(Dark, .2, x - 6, y - 8, x - 5, y - 14, x, y - 13, x + 5, y - 14, x + 6, y - 8); b.Dot(x - 5, y - 10, Re, 10); break; case 1: b.Limb(x, y - 9, 1.4, x, y - 12, 1.6, Iron); b.Dot(x - 1, y - 13, s > 0 ? 0xFFFF9A9A : Re, 2, 2); break;
            case 2: b.Curve(Iron, x + 2, y - 9, 1, x + 5, y - 13, .8); b.Ell(x + 5, y - 13, 1.6, 1.6, Red); break; case 4: b.Stamp(x - 8, y - 14, "kkkkkkkkkkkkkkkk|kwwkwwkwwkwwkwwk|kwwkwwkwwkwwkwwk|kEEkEEkEEkEEkEEk|kkkkkkkkkkkkkkkk"); break; case 5: b.Limb(x - 7, y + 9, 1.1, x + 7, y + 9, 1.1, Red); b.Ell(x - 1, y + 11, 1.8, 1.8, Gold); break;
        }
        if (z > 0) { b.Dot(-3, y, 0xFFFFB0B0, (int)(q - 1)); b.Dot(-3, y + 1, Re, (int)(q - 1)); }
    }
    static void Imp(Brush4 b, uint[] m, double s, double c, double l, double A, int v)
    {
        double y = s * .5, z = Math.Max(0, A); b.Poly(Dark, .3, 21, 15 + y, 27, 7 + c, 35, 6 + c * 2, 33, 13 + c, 30, 14 + c, 29, 19, 24, 19); b.Curve(m, 22, 23, 1.3, 28, 26, 1.2, 32, 22 + s, 1); b.Poly(m, .2, 30, 22 + s, 33, 17 + s, 35, 22 + s);
        b.Limb(21, 23, 2.2, 21 + l, 27, 1.8, m); b.Limb(15, 23, 2.2, 15 - l, 27, 1.8, m); b.Ell(18, 19 + y, 5.8, 5.5, m); b.Dot(15, 19 + y, m[0], 3, 3); b.Limb(23, 17 + y, 1.6, 26, 21 + y - s, 1.7, m);
        b.Curve(Bone, 11, 3 + y, 2.3, 5, -1 + y, 1.8, 7, -8 + y, .6); b.Curve(Bone, 22, 3 + y, 2.3, 28, -1 + y, 1.8, 26, -8 + y, .6); b.Poly(m, .2, 9, 9 + y, 3, 5 + y, 10, 4 + y); b.Poly(m, 0, 24, 9 + y, 30, 5 + y, 23, 4 + y); b.Ell(16.5, 8 + y, 8.5, 7.2, m); Glare(b, 10, 4 + y, v is 2 or 5 ? GlowR : GlowY, 6); Maw(b, 10, 10 + y, 10, A > 0 ? 4 : 2); b.Dot(12, 2 + y, m[0], 4);
        double hx = 8 - z * 5, hy = 17 + y - (A < 0 ? 5 : 0); if (v == 1 || v == 5) { b.Ell(hx - 3, hy - 2, 4.5, 4.5, v == 1 ? Snow : Gold); b.Dot(hx - 4, hy - 5, K, 1, 4); b.Dot(hx - 4, hy - 2, K, 3); } else { b.Limb(hx + (z > 0 ? 6 : 0), hy + (z > 0 ? 1 : 9), .8, hx - (z > 0 ? 5 : 0), hy - (z > 0 ? 0 : 7), .8, Wood); if (z > 0) b.Stamp(hx - 11, hy - 3, "hhhhk.".Replace('h', 'e') + "|....ek|eeeeek|....ek|eeeek."); else b.Stamp(hx - 3, hy - 12, "e.e.e|e.e.e|e.e.e|eeeee|.kek."); }
        b.Limb(13, 17 + y, 1.6, hx + 1, hy, 1.8, m); if (v == 2) { b.Stamp(18, 1 + y, "k.k.k|kkkkk|k.k.k"); b.Dot(20, 14 + y, Gr, 2, 2); } if (v == 3) b.Ell(16.5, 2.5 + y, 1.5, 1.5, R(300, .9, .6)); if (v == 4) b.Stamp(15, 17 + y, "r...r|.r.r.|..r..|.r.r.|r...r");
    }
    static void Flame(Brush4 b, double hue, double sat, double light, double s, double c, double A, int v)
    {
        uint[] o = [Sprites.Hsl(hue + 20, sat, .66), Sprites.Hsl(hue, sat, light), Sprites.Hsl((hue + 345) % 360, sat, light * .72), Sprites.Hsl((hue + 335) % 360, sat, light * .45)], n = [Sprites.Hsl(hue + 34, 1, .84), Sprites.Hsl(hue + 26, 1, .7), Sprites.Hsl(hue + 16, 1, .58), Sprites.Hsl(hue + 6, 1, .5)]; double z = Math.Max(0, A), x = 18 - z * 2;
        b.Poly(o, .1, x - 12, 17, x - 14, 7 + c, x - 9, 10, x - 9, 0 - s, x - 3, 4, x + c, -8 - z * 2 + s, x + 5, 3, x + 9, -3 + c, x + 10, 8, x + 14, 5 - s, x + 12, 17, x + 8, 25, x, 27.5, x - 8, 25); b.Poly(n, .15, x - 9, 17, x - 9, 9 + s, x - 5, 11, x - 3, 2 + c, x + 1, 8, x + 4, 1 - s, x + 7, 10, x + 9, 8 + c, x + 9, 18, x + 5, 24, x - 5, 24);
        b.Poly([0xFF5A2A30, 0xFF34161E, 0xFF1E0C14, K], .1, x - 7, 10, x - 3, 7.5, x + 4, 7.5, x + 7, 10, x + 7, 17, x + 4, 23, x - 4, 23, x - 7, 17); b.Curve([0xFF5A2A30, 0xFF34161E, 0xFF1E0C14, K], x - 5, 9, 1.8, x - 10, 6, 1.4, x - 9, 1, .6); b.Curve([0xFF5A2A30, 0xFF34161E, 0xFF1E0C14, K], x + 5, 9, 1.8, x + 10, 6, 1.4, x + 9, 1, .6);
        Glare(b, x - 5, 11, v == 1 ? GlowC : GlowY); Maw(b, x - 5, 17, 10, z > 0 ? 6 : 4); b.Dot(x - 3, 20, n[1], 6); b.Curve(o, x - 10, 18, 2, x - 14 - z * 4, 17 - s - z * 4, 2.6, x - 16 - z * 5, 12 - s - z * 3, .8); b.Curve(o, x + 10, 18, 2, x + 14, 18 + s, 2.4, x + 16, 13 + s, .8);
        if (v == 2) { b.Ell(x, 26, 7, 2.4, Iron); b.Limb(x - 4 * (s == 0 ? .4 : 1), 25.5, .7, x + 4 * (s == 0 ? .4 : 1), 25.5, .7, Steel, false); } b.Dot(x - 15 + c, 1 - s, o[0]); b.Dot(x + 14, -1 + s, o[1]); b.Dot(x + 5 + s, -7 - c, o[0]);
    }
    static void Jelly(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 8 - s * .7, w = 13 + s * .7 + A, z = Math.Max(0, A); for (int i = -3; i <= 3; i++) { double q = i % 2 == 0 ? s : c; b.Curve(m, 18 + i * 3.2, y + 4, 1.9, 18 + i * 3.8 + q * 1.6 - z * 3, y + 11, 1.5, 18 + i * 4.2 - q * 1.8 - z * 7, y + 19 - Math.Abs(i) - z * 3, .7); b.Dot(18 + i * 4.2 - q * 1.8 - z * 7, y + 18 - Math.Abs(i) - z * 3, 0xFFFFF8E0, 1, 2); }
        int fl = b.Floor; b.Floor = (int)(y + 7) + Oy; b.Ell(18, y + 2, w, 13, m); b.Floor = fl; for (int i = -5; i <= 5; i++) b.Dot(18 + i * 2.3 - 1, y + 6, i % 2 == 0 ? m[0] : m[3], 2); b.Dot(10, y - 8, m[0], 5); b.Dot(8, y - 6, m[0], 2, 3); b.Dot(23, y - 7, m[0], 2, 2); b.Dot(27, y - 3, m[0], 2, 2); b.Dot(25, y + 2, m[3], 3, 2);
        Glare(b, 9, y - 4, v == 1 ? GlowY : v == 2 ? GlowR : GlowC, 6); Maw(b, 10, y + 3, 11, z > 0 ? 6 : 4); if (v == 1) Spikes(b, m, 1.8, 11, y - 7, 8, y - 14, 18, y - 10, 18, y - 17, 25, y - 7, 28, y - 14); if (v == 2) { b.Curve(m, 17, y - 10, 1.2, 12, y - 15, 1, 4, y - 12 + s, .8); b.Ell(3, y - 9 + s, 2.6, 2.6, Fire); }
        if (z > 0) b.Stamp(-2, y + 10, ".y..|yyy.|..yy|.y..");
    }
    static void Crab(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, z = Math.Max(0, A); for (int i = 0; i < 3; i++) { double q = i % 2 == 0 ? l : -l; b.Curve(m, 11 - i, 20, 1.8, 4 - i * 3, 17 + i * 2, 1.5, 3 - i * 3.4 + q * .6, 27.5, .7); b.Curve(m, 25 + i, 20, 1.8, 32 + i * 3, 17 + i * 2, 1.5, 32 + i * 3.4 + q * .6, 27.5, .7); }
        Spikes(b, Bone, 1.8, 11, 13 + y, 8, 6 + y, 18, 10 + y, 18, 3 + y, 25, 13 + y, 28, 6 + y); b.Ell(18, 18 + y, 13, 8.5, m); b.Dot(12, 11 + y, m[0], 6); b.Dot(9, 13 + y, m[0], 3); b.Dot(25, 20 + y, m[3], 4); b.Dot(26, 16 + y, m[3], 2, 2); Glare(b, 13, 12 + y, v == 1 ? GlowY : GlowR); Maw(b, 11, 19 + y, 13, z > 0 ? 6 : 4);
        void Pincer(double x, double py, double o) { b.Curve(m, x + 1, py + 5, 3, x + 4, py - 1, 2.6, x + 2.5 + o, py - 7, .8); b.Curve(m, x, py + 5, 3.4, x - 5, py, 3, x - 2.5 - o, py - 7, .8); b.Dot(x - 2, py - 1, 0xFFFFF8E0); b.Dot(x + 1, py - 3, 0xFFFFF8E0); b.Dot(x - 2, py - 4, 0xFFFFF8E0); }
        b.Limb(28, 16 + y, 2, 33, 11 - s, 2, m); Pincer(34, 4 - s, 1); double cx = 2 - z * 5, cy = 5 + s - (A < 0 ? 4 : 0) + z * 5; b.Limb(8, 16 + y, 2, cx + 1, cy + 6, 2, m); Pincer(cx, cy, z > 0 ? 0 : 2); if (v == 1) { b.Ell(27, 19 + y, 3.3, 3.3, Steel); b.Dot(26, 17 + y, K, 1, 3); b.Dot(26, 19 + y, K, 3); } if (v == 2) { b.Curve(m, 18, 11 + y, 1, 18, 0 + s, .8, 13, -3 + s, .8); b.Ell(13, -2 + s, 2.2, 2.2, [Wh, Cy, 0xFF2E86D8, 0xFF2E86D8]); }
    }
    static void Fish(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), y = 12 + s * .5, x = -z * 3, o = z > 0 ? 9 : 6; b.Poly(m, .1, 27 + x, y, 40 + x, y - 11 + c * 2, 35 + x, y, 40 + x, y + 10 + c * 2); Spikes(b, m, 3, 14 + x, y - 7, 15 + x, y - 17, 20 + x, y - 7, 24 + x, y - 15, 26 + x, y - 4, 31 + x, y - 9); b.Poly(m, -.2, 19 + x, y + 7, 26 + x, y + 15 - s, 26 + x, y + 4);
        b.Ell(18 + x, y, 14, 10, m); b.Poly(m, -.1, 3 + x, y + o + 1, 17 + x, y + 3, 22 + x, y + 9, 12 + x, y + o + 5, 5 + x, y + o + 4); b.Poly([K, K, K, K], 0, 2 + x, y - 1, 17 + x, y + 2, 6 + x, y + o + 2, 3 + x, y + o); b.Dot(8 + x, y + 3, 0xFF6A1024, 5, 2); for (int i = 0; i < 5; i++) { b.Dot(4 + x + i * 2.6, y - 1 + i * .5, 0xFFFFF8E0, 1, 4 - i / 2); if (i < 4) b.Dot(5 + x + i * 2.6, y + o - 1 - i * 1.4, 0xFFFFF8E0, 1, 3); }
        Glare(b, 7 + x, y - 7, v == 2 ? GlowM : v == 1 ? GlowR : GlowY, 6); for (int i = 0; i < 3; i++) b.Stamp(22 + x + i * 3, y - 3 + i % 2 * 3, "4.|.4|4.", m); b.Dot(19 + x, y + 1, m[3], 1, 4); if (v == 2) b.Dot(20 + x, y + 5, Cy, 10); if (v != 1) { b.Curve(Iron, 12 + x, y - 9, .9, 6 + x, y - 15, .8, 0 + x, y - 12 + s, .7); b.Ell(-1 + x, y - 10 + s, 2.2, 2.2, v == 2 ? [Wh, Cy, 0xFF2E86D8, 0xFF2E86D8] : Fire); } else b.Stamp(28 + x, y - 6, "k.k|.k.|k.k");
    }
    static void Cloud(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), y = 9 + s * .4; if (v != 2 || z > 0) { b.Poly(Gold, .3, 13 - z * 5, y + 7, 19 - z * 3, y + 7, 15 - z * 4, y + 12, 19 - z * 5, y + 12, 8 - z * 6, y + 19 + (c > 0 ? 0 : -2), 12 - z * 5, y + 13, 9 - z * 5, y + 13); if (c > 0) b.Poly(Gold, .3, 26, y + 7, 30, y + 7, 28, y + 11, 31, y + 11, 25, y + 17, 26.5, y + 12, 24.5, y + 12); } if (v == 1) for (int i = 0; i < 6; i++) b.Dot(7 + i * 5, y + 11 + (i * 3 + (int)(c + s) + 3) % 6, 0xFF7DE8FF, 1, 3);
        b.Curve(m, 27, y, 4, 35, y - 3 + c, 3, 38, y - 10 + c, .8); b.Curve(m, 8, y, 4, 0 - z * 4, y - 2 - c - z * 2, 3, -3 - z * 5, y - 9 - c + z * 8, .8); b.Ell(29, y + 3, 7, 6, m); b.Ell(7, y + 3, 7, 6, m); b.Ell(25, y - 4 - s * .5, 7.5, 7, m); b.Ell(14, y - 5 + s * .5, 9.5, 9, m); b.Ell(18, y + 3, 13, 6.8, m, false); b.Ell(15, y - 1, 11, 7, m, false); for (int i = 0; i < 26; i++) if (b.Get(5 + i, y + 9) == 0) b.Dot(5 + i, y + 9, K);
        b.Dot(9, y - 11 + s * .5, m[0], 5); b.Dot(23, y - 9, m[0], 4); b.Dot(26, y + 4, m[3], 5, 2); Glare(b, 9, y - 5, v == 1 ? GlowC : v == 2 ? GlowM : GlowY, 6); Maw(b, 9, y + 2, 13, z > 0 ? 6 : 4); if (v == 2) foreach (var (a, q, k) in new[] { (27, -4, Ye), (31, 2, Re), (21, -9, Gr), (28, 5, Cy) }) b.Dot(a, y + q, k, 2);
    }
    static void Drone(Brush4 b, uint[] m, double s, int frame, double A, int v)
    {
        double y = 13 + s * .5; int r = frame % 2 == 0 ? 7 : 4; foreach (int x in new[] { 5, 31 }) { b.Limb(18, y, 1.2, x, y - 5, 1.2, Iron); b.Limb(x, y - 5, 1.6, x, y - 8, 1.2, Steel); b.Limb(x - r, y - 10, .7, x + r, y - 10, .7, Steel); }
        if (v == 0) { b.Poly(Wood, .1, 12, y + 7, 25, y + 7, 25, y + 15, 12, y + 15); b.Dot(18, y + 7, 0xFFE9DDC0, 2, 8); b.Limb(13, y + 5, .8, 13, y + 8, .8, Iron); b.Limb(24, y + 5, .8, 24, y + 8, .8, Iron); } else { b.Limb(12, y + 5, 1, 9, y + 11, 1, Iron); b.Limb(24, y + 5, 1, 27, y + 11, 1, Iron); b.Limb(6, y + 11, .9, 12, y + 11, .9, Steel); b.Limb(24, y + 11, .9, 30, y + 11, .9, Steel); }
        if (v == 2) { b.Limb(12, y + 6, 1.8, 2 + (A > 0 ? 2 : 0), y + 6, 1.4, Iron); if (A > 0) b.Stamp(-4, y + 4, "..y.|yyww|yyww|..y."); } b.Ell(18, y, 9.5, 7.2, m); b.Dot(13, y - 5, m[0], 6); b.Dot(20, y + 3, m[3], 6); b.Dot(22, y - 2, frame % 4 < 2 ? Gr : 0xFF2E7A38, 2, 2);
        Spikes(b, Steel, 1.8, 10, y + 6, 6, y + 13, 25, y + 6, 29, y + 13); b.Ell(13, y + 1, 5.4, 5.4, Dark); b.Ell(12.5, y + 1, 3.4, 3.4, v == 1 ? R(190, .8, .5) : Red); b.Dot(11, y, v == 1 ? GlowC : GlowR, 3, 2); if (v == 1) { b.Limb(20, y - 6, .8, 22, y - 10, .8, Iron); b.Ell(22, y - 11, 3, 1.8, Steel); } if (A > 0 && v != 2) { b.Dot(-4, y, 0xFFFFB0B0, 13); b.Dot(-4, y + 1, Re, 13); }
    }
    static void Knight(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, z = Math.Max(0, A), hx = 8 - z * 3, hy = 17 + y - (A < 0 ? 6 : 0) + z; uint gl = v switch { 0 => GlowC, 1 => GlowY, 2 => GlowG, 3 => GlowM, _ => GlowR }; if (v >= 3) b.Poly(v == 4 ? Red : Dark, -.2, 14, 13 + y, 25, 13 + y, 31, 27 + s, 27, 24, 24, 27, 20, 25);
        b.Limb(22, 22, 2.2, 22 + l, 27, 2, Iron); b.Limb(14, 22, 2.2, 14 - l, 27, 2, Iron); b.Ell(18, 18 + y, 7, 6, m); b.Dot(12, 21 + y, 0xFF44281E, 12); b.Dot(17, 21 + y, Ye, 2); if (v == 1) { b.Curve(Fire, 16, 2 + y, 2, 20, -1 + y + s, 2, 27, 1 + y - s, 1.2); }
        b.Ell(17, 7.5 + y, 8.5, 8, v == 5 ? Dark : v >= 3 ? m : Steel); b.Poly(Dark, -.5, 8, 6 + y, 20, 6 + y, 20, 9.5 + y, 9, 9.5 + y); b.Dot(11, 7 + y, gl, 2, 2); b.Dot(16, 7 + y, gl, 2, 2); if (v < 5) { b.Dot(13, 7 + y, m[1], 2, 8); b.Dot(9, 4 + y, m[1], 15); b.Dot(9, 3 + y, m[0], 14); } b.Dot(12, 0 + y, Wh, 4); if (v != 1) { b.Curve(Bone, 10, 2 + y, 2.1, 5, -1 + y, 1.6, 6, -7 + y, .6); b.Curve(Bone, 24, 2 + y, 2.1, 29, -1 + y, 1.6, 28, -7 + y, .6); } Spikes(b, v >= 3 ? m : Steel, 2, 11, 14 + y, 8, 9 + y, 25, 14 + y, 29, 9 + y); if (v == 2) b.Stamp(18, 11 + y, "k.k.|.k.k|k.k.");
        if (z > 0) b.Limb(hx, hy, 1.3, hx - 9, hy + 1, 1, Steel); else b.Limb(hx, hy, 1.5, hx - 4, hy - 16, 1.2, Steel); if (v == 5) { if (z > 0) b.Ell(hx - 8, hy + 2, 3, 4.5, Steel); else b.Ell(hx - 5, hy - 10, 4.5, 3.4, Steel); }
        b.Limb(12, 16 + y, 2, hx + 1, hy, 2, m); b.Dot(hx - 2, hy - 2, Ye, z > 0 ? 1 : 5, z > 0 ? 5 : 1); if (v == 0) { b.Ell(26, 18 + y, 5, 5.5, Gold); b.Stamp(24, 16 + y, ".YY.|Y..Y|Y..Y|.YY."); } else if (v < 5) { b.Poly(m, .2, 21, 13 + y, 30, 13 + y, 30, 20 + y, 25.5, 25 + y, 21, 20 + y); b.Stamp(23, 15 + y, v == 1 ? "..o..|.oo..|.oyo.|oyyyo|.ooo." : v == 2 ? "w.w.w|.....|wwwww|.....|w.w.w" : "k...k|.k.k.|..k..|.k.k.|k...k"); } else b.Limb(24, 16 + y, 1.8, 26, 21 + y, 1.8, m);
    }
    static void Spider(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .6, f = -Math.Max(0, A) * 3, up = A < 0 ? 6 : 0; if (m[1] == Sprites.Hsl(0, 0, .35)) m = Iron; for (int i = 0; i < 4; i++) { double q = i % 2 == 0 ? l : -l; b.Curve(m, 17 + i, 20 + y, 1.4, 22 + i * 3.4, 11 + y + i, 1.2, 25 + i * 3.2 + q, 27.5, .7); }
        b.Ell(24, 15 + y, 8.5, 7.8, m); b.Dot(19, 9 + y, m[0], 4); if (v == 0) b.Stamp(22, 12 + y, "w..w..w|.w.w.w.|..www..|wwwwwww|..www..|.w.w.w.|w..w..w"); else if (v == 1) b.Stamp(22, 12 + y, ".vvvv.|vkvvkv|vvvvvv|.vkkv."); else b.Stamp(23, 11 + y, "yyyy|.yy.|yyyy|.yy.|..y.|..y.");
        for (int i = 0; i < 3; i++) { double q = i % 2 == 0 ? -l : l, u = i == 0 ? up + Math.Max(0, A) * 3 : 0; b.Curve(m, 14 - i, 21 + y, 1.5, 9 - i * 3.6, 13 + i * 2 + y - u, 1.3, 6 - i * 3 + 3 + q + (i == 0 ? f : 0), 27.5 - u, .7); } b.Ell(12 + f, 20 + y, 7, 6, m); Glare(b, 6 + f, 15 + y, v == 1 ? GlowY : GlowR); foreach (int i in new[] { 5, 10, 15 }) b.Dot(i + f, 13 + y + (i == 10 ? -1 : 0), v == 1 ? GlowY : GlowR, 1, 2); b.Curve(Bone, 8 + f, 23 + y, 1.4, 5 + f, 25 + y, 1.1, 7 + f, 28 + y, .5); b.Curve(Bone, 14 + f, 23 + y, 1.4, 16 + f, 25 + y, 1.1, 14 + f, 28 + y, .5); Spikes(b, m, 1.8, 21, 9 + y, 20, 2 + y, 27, 8.5 + y, 30, 2 + y); if (v == 1) b.Dot(7 + f, 26 + y, Gr, 1, 2); b.Dot(9 + f, 15 + y, m[0], 4);
    }
    static void Shroom(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .7, z = Math.Max(0, A), x = 18 - z * 2, q = A < 0 ? 2 : 0; uint[] rot = [0xFFD8CFA8, 0xFFA89A78, 0xFF6A5C4C, 0xFF3A3030]; foreach (int d in new[] { -1, 1 }) { b.Curve(rot, x + d * 4, 23, 2.6, x + d * 6 + d * l * .7, 26, 2, x + d * 10 + d * l * .7, 27.3, .8); } b.Limb(x, 13, 6.5, x, 21, 7, rot);
        double hx = x - 13 - z * 5, hy = 21 - z * 5 - s; b.Curve(rot, x + 6, 17, 2, x + 12, 18, 1.7, x + 14, 23 + s, 1.8); Claw(b, x + 13, 25 + s, -1); int fl = b.Floor; b.Floor = (int)(11 + y + q) + Oy; b.Ell(x, 10 + y + q, 16, 14.5, m); b.Floor = fl; b.Limb(x - 13, 11 + y + q, 1, x + 13, 11 + y + q, 1, [m[2], m[2], m[3], m[3]], false);
        foreach (var (a, d, r2) in new[] { (-8, 3, 2.6), (2, -1, 3.0), (10, 5, 2.4), (-1, 7, 1.6) }) { b.Ell(x + a, d + y + q, r2, r2 * .9, [0xFFF0F0C0, 0xFFC8D070, 0xFF7C8C38, 0xFF4C5820], false); b.Dot(x + a - 1, d + y + q, K, 1, 1); } b.Dot(x - 8, -1 + y + q, m[0], 4); for (int i = 0; i < 3; i++) b.Dot(x - 10 + i * 9, 12 + y + q, m[2], 1, 2 + (i + (int)(s + 1)) % 3);
        Glare(b, x - 6, 14 + q, v == 1 ? GlowM : v == 2 ? GlowC : GlowG); Maw(b, x - 5, 20, 10, z > 0 ? 5 : 3); b.Curve(rot, x - 6, 17, 2.1, x - 11, 18 - z * 3, 1.8, hx, hy, 2); Claw(b, hx - 1, hy, -1); if (z > 0) foreach (var (a, d) in new[] { (-6, 10), (-3, 15), (-1, 7), (-5, 19), (0, 12) }) b.Dot(a, d, 0xFFC8D070, 2, 2);
    }
    static void Snake(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), hx = 11 - z * 5 + (A < 0 ? 4 : 0), hy = 7 + s * .7 + z * 4; uint[] be = R(50, .5, .72); b.Curve(m, 27, 25, 2, 32, 23, 1.6, 34, 18 + s, .8); b.Ell(20, 24, 11, 4.2, m); b.Ell(20, 20, 8.5, 3.8, m); for (int i = 0; i < 4; i++) { b.Dot(12 + i * 5, 23, v == 0 ? Ye : m[3], 2, 2); b.Dot(15 + i * 4, 19, v == 0 ? Ye : m[3], 2); }
        b.Poly(m, -.1, hx - 3, hy - 5, hx + 8, hy - 6, hx + 14, hy + 3, hx + 11, hy + 12, hx + 5, hy + 14, hx - 2, hy + 9); b.Dot(hx + 8, hy + 2, m[3], 3, 2); b.Dot(hx + 9, hy + 6, m[3], 2, 2); b.Curve(m, 22, 18, 3.2, 20, 13, 3.4, hx + 5, hy + 7, 3.4, hx + 2, hy + 2, 3.4); for (int i = 0; i < 4; i++) b.Dot(hx + 1 + i * 1.5, hy + 6 + i * 2.4, be[1 + i % 2], 3); b.Curve(m, hx + 3, hy, 5.4, hx - 3, hy + 1.5, 3.8); b.Dot(hx, hy - 4, m[0], 4); Glare(b, hx - 3, hy - 4, v == 0 ? GlowR : v == 1 ? GlowG : GlowY); 
        if (A > 0) { b.Poly(Dark, 0, hx - 7, hy + 2, hx + 2, hy + 3, hx - 4, hy + 8); b.Stamp(hx - 6, hy + 2, "e...e|e...e|e...e"); } else { b.Dot(hx - 6, hy + 3, K, 6); b.Dot(hx - 5, hy + 3, 0xFFFFF8E0, 1, 3); b.Dot(hx - 2, hy + 3, 0xFFFFF8E0, 1, 3); if (c > 0) b.Stamp(hx - 11, hy + 3, "r...|.rrr|r..."); } if (v == 1) b.Stamp(hx - 4, hy + 5 + c, "v..v|v..|...v".Replace("|v..|", "|v...|")); if (v == 0) b.Dot(hx + 5, hy - 3, Ye, 2, 2);
    }
    static void Plant(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), hx = 16 - z * 5 + (A < 0 ? 3 : 0), hy = 9 + s * .6 + z * 2, o = A > 0 ? 3 : 1 + (s > 0 ? 1 : 0); b.Curve(Leaf, 20, 25, 1.8, 23, 19, 1.7, hx + 5, hy + 4, 1.8); b.Ell(9, 25 + s * .4, 7, 2.6, Leaf); b.Ell(28, 25 - s * .4, 7, 2.6, Leaf); b.Ell(19, 27, 7, 2.2, Wood); b.Dot(5, 25 + s * .4, Leaf[2], 8); b.Dot(25, 25 - s * .4, Leaf[2], 8); b.Curve(Leaf, 22, 20, 1, 28, 17 + c, 1, 31, 12 + c, .9); b.Ell(31, 11 + c, 2.4, 2.2, m);
        if (v == 1) for (int i = 0; i < 8; i++) { double a = i * Math.Tau / 8 + .3; b.Ell(hx + 1 + Math.Cos(a) * 8.5, hy + Math.Sin(a) * 7, 3.6, 3.4, R(330, .7, .7)); } if (v == 2) for (int i = 0; i < 5; i++) { double a = -2.4 + i * .65; b.Poly(Bone, .1, hx + Math.Cos(a) * 7 - 1.5, hy + Math.Sin(a) * 6, hx + Math.Cos(a) * 12, hy + Math.Sin(a) * 11, hx + Math.Cos(a) * 7 + 2, hy + Math.Sin(a) * 6 + 1); }
        if (v == 0) Spikes(b, m, 2, hx + 2, hy - 6, hx + 4, hy - 14, hx + 7, hy - 4, hx + 13, hy - 10); b.Ell(hx, hy, 9.6, 8.6, m); b.Poly(Dark, -.3, hx - 10, hy - o, hx + 4, hy + 1.5, hx - 9, hy + 3 + o); for (int i = 0; i < 4; i++) { b.Dot(hx - 9 + i * 3, hy - o + i * .4, Wh, 2); b.Dot(hx - 9 + i * 3, hy - o + 1 + i * .4, Wh); b.Dot(hx - 8 + i * 3, hy + 2 + o - i * .9, Wh, 2); } Glare(b, hx - 5, hy - 8, v == 1 ? GlowY : GlowR); b.Dot(hx + 4, hy - 4, m[0], 2, 2); b.Dot(hx + 5, hy + 2, m[0], 2); b.Dot(hx + 2, hy + 5, m[0], 2); if (A > 0) b.Dot(hx - 13, hy + 2, Gr, 2, 2);
    }
    static void Crystal(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = s * .6, x = 18; for (int i = 0; i < 3; i++) { double a = i * 2.1 + (s + c * 2) * .16, px = x + Math.Cos(a) * 14, py = 14 + Math.Sin(a) * 9; b.Poly(m, .2, px, py - 4, px + 2.4, py, px, py + 4, px - 2.4, py); }
        b.Poly(m, 0, x - 1, 0 + y, x + 6, 4 + y, x + 8, 13 + y, x + 5, 22 + y, x, 26 + y, x - 6, 21 + y, x - 9, 12 + y, x - 6, 4 + y); b.Poly([Wh, m[0], m[0], m[1]], .1, x - 1, 1 + y, x - 5, 5 + y, x - 8, 12 + y, x - 2, 9 + y); b.Poly([m[1], m[2], m[2], m[3]], -.1, x + 1, 18 + y, x + 7, 13 + y, x + 4, 21 + y, x, 25 + y);
        b.Ell(x - 1, 13.5 + y, 6, A < 0 ? 2 : 4.5, Dark); b.Ell(x - 2, 13.5 + y, 3, A < 0 ? 1.4 : 3.6, v == 1 ? Red : v == 2 ? [Wh, Wh, Cy, Cy] : Fire); b.Dot(x - 3, 10 + y, K, 1, 7); b.Dot(x - 4, 11 + y, v == 1 ? GlowR : v == 2 ? GlowC : GlowY, 1, 3); Spikes(b, m, 1.8, x + 5, 5 + y, x + 11, -1 + y, x - 5, 5 + y, x - 11, -1 + y); if (v == 1) b.Stamp(x + 2, 3 + y, "k..|.k.|kk.|..k|.k."); if (v == 2) b.Stamp(x - 3, 20 + y, ".w.|w.w|w.w|.w."); if (A > 0) { b.Dot(-4, 13 + y, Wh, 16); b.Dot(-4, 14 + y, m[0], 16); }
    }
    static void Glitch(Brush4 b, uint[] m, double s, double l, int frame, double A, int v)
    {
        double z = Math.Max(0, A), y = s * .5; b.Limb(13, 21, 1.7, 13 - l, 27, 1.8, Dark); b.Limb(23, 21, 1.7, 23 + l, 27, 1.8, Dark); b.Limb(27, 14 + y, 1.5, 31, 19 - s, 1.8, m); b.Poly(m, .1, 7, 3 + y, 28, 3 + y, 28, 22 + y, 7, 22 + y); b.Poly(Dark, -.3, 9, 6 + y, 24, 6 + y, 24, 18 + y, 9, 18 + y); uint q = v == 0 ? Cy : v == 1 ? 0xFFFF6FC8 : Ye; for (int i = 0; i < 4; i++) b.Dot(9, 7 + i * 3 + y, 0xFF3A3250, 15);
        q = v == 0 ? GlowC : v == 1 ? GlowM : GlowY; Glare(b, 11, 8 + y, q, 6); if (A > 0) { b.Dot(11, 14 + y, q, 10, 3); b.Dot(12, 15 + y, K, 8); } else for (int i = 0; i < 5; i++) b.Dot(11 + i * 2, 14 + i % 2 + y, q, 2); b.Dot(25, 8 + y, Re, 2, 2); b.Dot(25, 12 + y, Gr, 2, 2); if (v == 1) b.Stamp(20, -2 + y, "m.m.|.m.m|m.m."); if (v == 2) { b.Curve([Wh, Ye, 0xFFC98526, 0xFFC98526], 25, 18 + y, 1.2, 29, 22, 1.4, 28, 27, 1.4); } else { b.Limb(12, 2 + y, .8, 9, -2 + y, .8, Iron); b.Limb(16, 2 + y, .8, 20, -2 + y, .8, Iron); } b.Limb(7, 15 + y, 1.5, 2 - z * 4, 17 - z * 3 + s, 1.9, m);
        for (int i = 0; i < 3; i++) { int r = (frame * 7 + i * 11 + v * 3) % 26, d = i % 2 == 0 ? 3 : -3; if (frame % 4 != 3) b.Shift(r, 2 + i % 2, d, i % 2 == 0 ? 0xFF50F0FF : 0xFFFF50D0); }
    }

    // ---------- Begegnungen ----------
    static void Kobold(Brush4 b, uint[] m, double s, double l, int v)
    {
        double y = s * .4; b.Ell(27, 13 + y, 8.5, 9, Wood); b.Limb(22, 5 + y, 1.6, 26, 3 + y, 1.6, Wood); b.Stamp(25, 10 + y, ".yyy.|yy..y|y....|yy..y|.yyy."); b.Dot(29, 3 + y, Ye, 2, 2); b.Dot(26, 1 + y, Ye, 2, 2); b.Dot(31, 5 + y, Cy, 2, 2);
        b.Limb(19, 22, 1.9, 19 + l, 27, 1.7, m); b.Limb(14, 22, 1.9, 14 - l, 27, 1.7, m); b.Ell(17, 20 + y, 5.4, 5, Cloth_); b.Limb(20, 18 + y, 1.5, 24, 12 + y, 1.6, m); b.Poly(m, .3, 7, 10 + y, -1, 5 + y, 8, 5 + y); b.Poly(m, 0, 21, 10 + y, 28, 4 + y, 20, 5 + y); b.Ell(14, 10 + y, 7.6, 6.6, m); b.Limb(8, 11 + y, 1.8, 4.5, 12.5 + y, 1.3, m); b.Stamp(8, 7 + y, "kk...kk|yyk.kyy|kyy.kyy"); b.Stamp(9, 13 + y, "kwkwkwk|.kkkkk."); b.Limb(12, 19 + y, 1.4, 8, 22 + y - s, 1.5, m);
    }
    static readonly uint[] Cloth_ = [0xFFC87A6A, 0xFF96484C, 0xFF642E3A, 0xFF401C2A], Robe = [0xFF9AD0C0, 0xFF3E8C88, 0xFF28586A, 0xFF1C3448], Stone = [0xFFB8B4C8, 0xFF7E7894, 0xFF504A68, 0xFF302A44], Hex = [0xFFFFE0FF, 0xFFD080FF, 0xFF9038E0, 0xFF501890];
    static void Merchant(Brush4 b, double s, double c)
    {
        double y = s * .4; b.Poly(Wood, .1, 17, 3 + y, 33, 3 + y, 34, 23 + y, 18, 23 + y); b.Limb(18, 9 + y, 1, 33, 9 + y, 1, Red); b.Limb(18, 16 + y, 1, 33, 16 + y, 1, Red); b.Limb(17, 1 + y, 2.4, 33, 1 + y, 2.4, Leaf); b.Ell(30, 12.5 + y, 2, 2, Fire); b.Ell(26, 19.5 + y, 2, 2, [Wh, Cy, 0xFF2E86D8, 0xFF2E86D8]); b.Limb(35, 5 + y, .8, 35, 11 + c * .5, .8, Iron); b.Ell(35, 13 + c * .5, 2, 2.6, Fire);
        b.Poly(Robe, .1, 9, 15 + y, 20, 15 + y, 23, 28, 6, 28); b.Dot(13, 18, Robe[3], 1, 10); b.Limb(8, 21 + y, 1, 21, 21 + y, 1, Gold); b.Poly(Robe, .2, 5, 12 + y, 8, 3 + y, 16, -1 + y, 22, 5 + y, 22, 15 + y, 6, 15 + y); b.Ell(12, 10 + y, 5.4, 5, Dark); b.Dot(9, 8 + y, Ye, 2, 3); b.Dot(13, 8 + y, Ye, 2, 3); b.Dot(9, 14 + y, 0xFFE9DDC0, 6); b.Limb(16, 18 + y, 1.8, 6, 19 - s, 1.7, Robe); b.Ell(3, 18 - s, 2.6, 2.6, Gold); b.Dot(2, 17 - s, Wh);
    }
    static void Shrine(Brush4 b, double s, double c, bool used)
    {
        b.Poly(Stone, .1, 4, 23, 32, 23, 34, 28.5, 2, 28.5); b.Poly(Stone, .1, 9, 8, 27, 8, 28, 23, 8, 23); b.Poly(Stone, .3, 6, 5, 30, 5, 28, 9, 8, 9); b.Dot(11, 25, Stone[3], 5); b.Dot(22, 26, Stone[3], 6); b.Curve(Leaf, 7, 27, .8, 9, 20, .8, 7, 14, .7);
        b.Ell(18, 14, 5.4, 4.8, Bone); b.Poly(Bone, .1, 14, 17, 22, 17, 21, 21, 15, 21); b.Dot(14, 13, K, 3, 3); b.Dot(19, 13, K, 3, 3); b.Dot(16, 19, K, 1, 2); b.Dot(18, 19, K, 1, 2); b.Dot(20, 19, K, 1, 2); if (used) return; b.Dot(15, 14, 0xFFFF6FC8, 1, 1); b.Dot(20, 14, 0xFFFF6FC8, 1, 1);
        b.Poly(Hex, .2, 13, 5, 11 + s * .5, -1, 15, 1, 17 + c, -3, 20, 1, 24 + s, -2, 24, 5); foreach (int x in new[] { 7, 29 }) { b.Limb(x, 5, 1, x, 2, 1, Bone); b.Dot(x - 1, -1 + (x == 7 ? s : c) * .5, Hex[1], 2, 2); b.Dot(x - 1, -2 + (x == 7 ? s : c) * .5, Hex[0]); }
    }
    /// <summary>Der Schmied hämmert in vier Runden zu je acht Bildern: ausholen, kurz halten, zuschlagen, abprallen. In der vierten wischt er sich die Stirn.</summary>
    public const int SmithRound = 32;
    static void Smith(Brush4 b, int frame, double part)
    {
        int round = frame / 8 % 4; double t = (frame % 8 + part) / 8, u = Math.Max(0, (t - .6) / .4), a = 0, lean = 0, dip = 0, wipe = 0; double Ease(double x) => x * x * (3 - 2 * x); bool rest = round == 3;
        if (rest) { wipe = Ease(Math.Clamp(Math.Min(t / .28, (1 - t) / .25), 0, 1)); lean = wipe * .9; dip = Math.Sin(t * Math.Tau) * .3; }
        else if (t < .6) { a = t < .36 ? Ease(t / .36) : t < .48 ? 1 + Math.Sin((t - .36) / .12 * Math.PI) * .06 : 1 - 1.12 * Math.Pow((t - .48) / .12, 2); lean = a > 0 ? a * 1.3 : 0; if (t > .48) lean -= 1.5 * (t - .48) / .12; dip = -a * .5; }
        else { a = -.12 * (1 - u) + .2 * Math.Sin(u * Math.PI) * (1 - u); lean = -1.5 * (1 - u) * (1 - u); dip = 1.1 * (1 - u) * (1 - u) * Math.Cos(u * 7); }
        bool struck = !rest && t >= .6; double hot = struck ? Math.Max(0, 1 - u * 1.6) : 0, turn = round == 1 ? Math.Sin(t * Math.PI) * .6 : 0;
        // Amboss mit glühendem Werkstück
        b.Poly(Iron, .2, -2, 18, 13, 18, 11, 21.5, 8, 22, 8, 25, 11, 28, 0, 28, 3, 25, 3, 22); b.Limb(1, 17 - turn, .9, 9, 17 + turn * .3, .9, [Sprites.Mix(Fire[0], Wh, hot), Sprites.Mix(Fire[1], Wh, hot * .8), Sprites.Mix(Fire[2], Ye, hot), Fire[3]]);
        // hintere Hand hält die Zange
        b.Limb(18 + lean * .6, 18.5 + dip, 2, 12.6, 19.4 + dip * .4, 1.7, Cloth_); b.Limb(12, 18.8 + dip * .4, .6, 8.4, 17, .6, Iron); b.Ell(12.2, 19 + dip * .4, 1.5, 1.4, Flesh);
        // Beine, Bauch, Schürze
        b.Limb(18, 25, 2.2, 17, 27, 1.8, Dark); b.Limb(25, 25, 2.2, 25, 27, 1.8, Dark); double bx = lean * .5, by = dip * .7; b.Ell(21.5 + bx, 20 + by, 7, 6.6, Cloth_); b.Poly(Wood, .1, 16 + bx, 17 + by, 24 + bx, 17 + by, 25 + bx * .3, 26, 16 + bx * .3, 26); b.Dot(18 + bx, 21 + by, Wood[2], 4, 1);
        // Kopf, Bart schwingt nach
        double hx = lean * 1.15, hy = dip + (struck ? .5 * (1 - u) : 0) - wipe * .4, sway = rest ? Math.Sin(t * 9) * .4 : struck ? -1.6 * (1 - u) * Math.Cos(u * 6) : -a * .7; b.Ell(20 + hx, 9 + hy, 7, 6.4, Flesh); b.Poly([0xFFFFB070, 0xFFE07030, 0xFFA84420, 0xFF6E2A1A], .1, 12 + hx, 11 + hy, 27 + hx, 10 + hy, 26 + hx + sway * .3, 18 + hy, 19 + hx + sway, 23 + hy, 13 + hx + sway * .6, 18 + hy); b.Dot(18 + hx + sway * .5, 17 + hy, 0xFFA84420, 1, 3); b.Dot(21 + hx + sway * .5, 16 + hy, 0xFFA84420, 1, 3);
        bool shut = rest ? t is > .2 and < .8 : hot > .45; foreach (int e in new[] { 15, 20 }) { if (shut) b.Dot(e + hx, 9 + hy, Flesh[3], 2); else { b.Dot(e + hx, 8 + hy, K, 2, 2); b.Dot(e + hx, 8 + hy, Wh); } b.Dot(e - .4 + hx, 6.6 + hy - (rest ? .6 : a * .6), 0xFFA84420, 3); }
        b.Ell(16.5 + hx, 11.5 + hy, 1.8, 1.5, [0xFFFFD0A0, 0xFFF0A880, 0xFFC08058, 0xFF805038]); b.Poly(Iron, .2, 12 + hx, 6 + hy, 14 + hx, hy, 25 + hx, -1 + hy, 28 + hx, 7 + hy); b.Limb(12 + hx, 6 + hy, 1, 28 + hx, 6.5 + hy, 1, Gold);
        // Hammer: Stiel dreht sich um die Hand, der Kopf steht quer dazu
        double gx = 13 - a * 1.6 + lean * .5, gy = 15.4 - a * 8.1 + (rest ? 0 : dip * .5), an = (6 + 76 * a) * Math.PI / 180, c = Math.Cos(an), s = Math.Sin(an), tx = gx - c * 8, ty = gy - s * 8; if (rest) { gx = 13; gy = 15.4; tx = 5; ty = 14.6; c = 1; s = 0; }
        void Hammer() { b.Limb(gx + c * 1.4, gy + s * 1.4, .9, tx, ty, .9, Wood); b.Limb(tx + s * 1.5, ty - c * 1.5, 2.1, tx - s * 1.1, ty + c * 1.1, 2.1, Steel); } double ax = 19 + lean * .7, ay = 17.6 + dip * .8;
        if (rest) { Hammer(); double wx = gx + (15.5 + hx + Math.Sin(t * 20) * 2.2 - gx) * wipe, wy = gy + (6.4 + hy - gy) * wipe; b.Curve(Cloth_, ax, ay, 2, (ax + wx) / 2 + 1.5 * wipe, (ay + wy) / 2 + 1.5, 1.9, wx, wy, 1.7); b.Ell(wx, wy, 1.8, 1.7, Flesh); if (t > .55) for (int i = 0; i < 2; i++) { double d = (t - .55) * (i == 0 ? 1 : .8); b.Dot(12 - d * 14 - i * 2, 7 - d * 8 + d * d * 50 + i, 0xFF9FE0FF); } return; }
        b.Curve(Cloth_, ax, ay, 2, (ax + gx) / 2 + 1, (ay + gy) / 2 + 1.4, 2, gx, gy, 1.7); if (struck && u < .22) { double r = 3.6 * (1 - u * 3); b.Ell(4.4, 16, r * 1.7, r * .6, [Wh, Wh, Ye, Ye], false); } Hammer(); b.Ell(gx, gy, 1.8, 1.7, Flesh);
        // Funken: fliegen im Bogen weg und verglühen
        if (!struck) return;
        for (int i = 0; i < 11; i++) { double r1 = (i * 37 + round * 53) % 100 / 100.0, r2 = (i * 61 + round * 29) % 100 / 100.0, life = .45 + r2 * .55; if (u > life) continue; double dx = (i % 2 == 0 ? -1 : 1) * (4 + r1 * 9), dy = -10 - r2 * 12; b.Dot(4.4 + dx * u, 15 + dy * u + 20 * u * u, u < life * .3 ? Wh : u < life * .6 ? Ye : u < life * .85 ? 0xFFFF9A3C : 0xFFD04A28); }
    }
    static readonly uint[] Flesh = [0xFFFFE0B8, 0xFFF0B888, 0xFFC08058, 0xFF805038];

    // ---------- Haustiere ----------
    static void Penguin(Brush4 b, uint[] m, double s, double l)
    {
        double y = s * .4; b.Ell(15 - l * .6, 27, 3, 1.6, Fire); b.Ell(21 + l * .6, 27, 3, 1.6, Fire); b.Limb(11, 18 + y, 1.8, 8, 23 - s, 1.4, m); b.Ell(18, 20 + y, 7, 7, m); b.Ell(20, 21 + y, 4.8, 5.4, Snow, false); b.Ell(18, 11 + y, 7.5, 7, m); uint[] fc = [Wh, Wh, Snow[1], Snow[1]]; b.Ell(16.5, 11 + y, 3.4, 4, fc, false); b.Ell(21.5, 11 + y, 3.4, 4, fc, false); b.Ell(19, 13.5 + y, 5, 3, fc, false); b.Dot(16, 9 + y, K, 2, 3); b.Dot(21, 9 + y, K, 2, 3); b.Dot(16, 9 + y, Wh); b.Dot(21, 9 + y, Wh); b.Poly(Fire, .2, 18, 12 + y, 27, 13.5 + y, 18, 16 + y); b.Curve(Red, 12, 17 + y, 1.5, 18, 18.5 + y, 1.5, 24, 17 + y, 1.5); b.Limb(13, 18 + y, 1.4, 12, 23 + s, 1.4, Red); b.Limb(25, 19 + y, 1.4, 27, 22 + s, 1.2, m); b.Dot(14, 6 + y, m[0], 3);
    }
    static void Cat(Brush4 b, uint[] m, double s, double l, bool fox)
    {
        double y = s * .4; if (fox) { b.Curve(m, 10, 22, 2.4, 5, 19, 3.8, 3, 13 + s, 2.6); b.Ell(3, 11 + s, 2, 2.2, Snow); } else b.Curve(m, 10, 22, 1.5, 5, 20, 1.5, 4, 14 + s, 1.4, 7, 11 + s, 1.2);
        b.Limb(12, 23, 1.8, 12 - l, 27, 1.5, m); b.Limb(20, 23, 1.8, 20 + l, 27, 1.5, m); b.Ell(15.5, 21 + y, 7.5, 5, m); b.Limb(14, 24, 1.8, 14 + l, 27, 1.5, fox ? Dark : m); b.Limb(22, 24, 1.8, 22 - l, 27, 1.5, fox ? Dark : m); if (!fox) for (int i = 0; i < 3; i++) b.Dot(11 + i * 3, 17 + y, m[3], 1, 3);
        b.Poly(m, .2, 16, 10 + y, 16, 2 + y, 21, 7 + y); b.Poly(m, .1, 23, 7 + y, 29, 2 + y, 29, 10 + y); b.Dot(18, 6 + y, 0xFFFF9AB0, 1, 2); b.Dot(27, 6 + y, 0xFFFF9AB0, 1, 2); b.Ell(22.5, 13 + y, 7.8, 6.6, m); if (fox) { b.Ell(25, 16.5 + y, 4.8, 2.6, Snow, false); b.Dot(28, 14 + y, K, 2, 2); } else { b.Dot(22, 7 + y, m[3], 1, 2); b.Dot(24, 7 + y, m[3], 1, 2); b.Dot(25, 15 + y, 0xFFFF7A9A, 2); b.Dot(24, 17 + y, K); b.Dot(26, 17 + y, K); b.Dot(25, 16 + y, K, 2); } b.Dot(20, 11 + y, K, 2, 3); b.Dot(26, 11 + y, K, 2, 3); b.Dot(20, 11 + y, Wh); b.Dot(26, 11 + y, Wh); b.Limb(18, 19.5 + y, .9, 25, 20 + y, .9, fox ? Leaf : Red); b.Ell(22, 21.5 + y, 1.4, 1.4, Gold);
    }
    static void Owl(Brush4 b, uint[] m, double s, double l)
    {
        double y = s * .4, w = Math.Abs(l) * 1.6; b.Ell(15, 27, 2.4, 1.3, Gold); b.Ell(21, 27, 2.4, 1.3, Gold); b.Poly(m, .2, 10, 8 + y, 9, 1 + y, 16, 5 + y); b.Poly(m, 0, 26, 8 + y, 27, 1 + y, 20, 5 + y); b.Ell(18, 16 + y, 9, 11, m); b.Ell(19, 20 + y, 5.4, 6, Bone, false); for (int i = 0; i < 6; i++) b.Dot(16 + i % 3 * 3, 18 + i / 3 * 3 + y, 0xFFB59E78, 1, 2); b.Curve(m, 10, 14 + y, 2.6, 8 - w, 22 + y - w * 2, 2); b.Curve(m, 27, 14 + y, 2, 28 + w, 21 + y - w * 2, 1.6);
        b.Ell(14.5, 10 + y, 4, 4, Snow); b.Ell(22.5, 10 + y, 4, 4, Snow); b.Dot(14, 9 + y, K, 3, 3); b.Dot(22, 9 + y, K, 3, 3); b.Dot(14, 9 + y, Wh); b.Dot(22, 9 + y, Wh); b.Poly(Fire, .1, 17, 12 + y, 21, 12 + y, 19, 16 + y);
    }
    static void Robot(Brush4 b, uint[] m, double s, double l, int frame)
    {
        double y = s * .4; b.Limb(15, 23, 1.5, 15 - l, 26.5, 2, Iron); b.Limb(21, 23, 1.5, 21 + l, 26.5, 2, Iron); b.Limb(11, 18 + y, 1.4, 8, 22 - s, 1.8, Iron); b.Poly(m, .1, 11, 16 + y, 25, 16 + y, 24, 24, 12, 24); b.Dot(15, 19 + y, Re, 2, 2); b.Dot(18, 19 + y, Ye, 2, 2); b.Dot(21, 19 + y, Gr, 2, 2); b.Limb(18, 3 + y, .8, 18, 0 + y, .8, Iron); b.Ell(18, -.5 + y, 1.9, 1.9, frame % 4 < 2 ? Fire : Red); b.Poly(m, .15, 9, 4 + y, 28, 4 + y, 28, 15 + y, 9, 15 + y); b.Poly(Dark, -.2, 13, 6 + y, 27, 6 + y, 27, 13 + y, 13, 13 + y); b.Dot(16, 8 + y, Cy, 2, 3); b.Dot(22, 8 + y, Cy, 2, 3); b.Dot(18, 11 + y, Cy, 4); b.Limb(26, 18 + y, 1.4, 29, 21 + s, 1.8, Iron);
    }
    static void Dragonet(Brush4 b, uint[] m, double s, double c, double l)
    {
        double y = s * .4; b.Curve(m, 11, 23, 2.4, 6, 25, 1.8, 2, 21 + s, 1); b.Poly(Fire, .1, 0, 21 + s, 1, 16 + s, 5, 20 + s); b.Poly(R(20, .8, .55), 0, 14, 17 + y, 5, 7 + c * 2, 3, 13 + c * 2, 7, 14 + c, 8, 19); b.Limb(12, 24, 2, 12 - l, 27, 1.6, m); b.Limb(20, 24, 2, 20 + l, 27, 1.6, m); b.Ell(16, 21 + y, 7, 6, m); b.Ell(19, 22 + y, 3.8, 4.4, Bone, false); b.Curve(Bone, 18, 6 + y, 1.7, 14, 2 + y, 1.2, 13, -1 + y, .6); b.Curve(Bone, 24, 5 + y, 1.6, 23, 1 + y, 1.1, 24, -2 + y, .6); b.Ell(21, 11 + y, 7.8, 7, m); b.Limb(25, 13 + y, 3.8, 29, 14 + y, 3, m); b.Dot(18, 6 + y, m[0], 4); b.Dot(20, 9 + y, K, 2, 4); b.Dot(26, 8 + y, K, 2, 3); b.Dot(20, 9 + y, Wh); b.Dot(26, 8 + y, Wh); b.Dot(30, 12 + y, K); b.Dot(25, 16 + y, K, 6); b.Dot(27, 17 + y, Wh);
    }
}
