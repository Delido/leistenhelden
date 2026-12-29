using System;
using System.Collections.Generic;
using static Leistenhelden.Bosses;

namespace Leistenhelden;

/// <summary>Die normalen Monster und die Haustiere, von Hand gesetzt wie Helden und Bosse. Mitte bei x = 18, Boden bei y = 28. Monster blicken nach links, Haustiere nach rechts.</summary>
static class Mobs
{
    public const int W = 44, H = 32, Ox = 4, Oy = 3;
    /// <summary>Arten, die über dem Boden schweben</summary>
    public static bool Flies(string id) => id is "bat" or "ghost" or "eye" or "flame" or "qualle" or "fisch" or "wolke" or "drohne" or "kristall";
    const uint K = Brush4.K, Wh = 0xFFFFFFFF, Ye = 0xFFFFD55A, Re = 0xFFEC4B56, Cy = 0xFF7DE8FF, Gr = 0xFF8CFF5A;
    const string Mean = "kk....kk|wwk..kww|kww..kww";

    /// <param name="v">laufende Nummer der Variante innerhalb der Art, bestimmt Beiwerk</param>
    /// <param name="frame">0-7 Ruhe, 8-11 Angriff, 12-19 Laufen</param>
    public static uint[] Draw(string id, double hue, double sat, double light, int v, int frame)
    {
        var b = new Brush4(W, H) { Ox = Ox, Oy = Oy, Zoom = id is "drache" or "eule" or "roboter" ? .76 : id is "pinguin" or "katze" or "fuchs" ? .88 : 1 }; bool hit = frame is >= 8 and < 12, walk = frame >= 12; double t = hit ? .25 : (walk ? frame - 12 : frame) / 8.0;
        double s = Math.Round(Math.Sin(t * Math.Tau) * 1.2), c = Math.Round(Math.Cos(t * Math.Tau) * 1.2), A = hit ? new[] { -.6, 1, 1, .4 }[frame - 8] : 0, l = walk ? Math.Sin(t * Math.Tau) * 2.4 : 0; var m = R(hue, sat, light); if (hit) s = 0;
        switch (id)
        {
            case "slime": Slime(b, m, s, A, v); break; case "bug": Bug(b, m, s, l, A, v); break; case "bat": Bat(b, m, c, A, v); break; case "cookie": Cookie(b, m, s, l, A, v); break;
            case "worm": Worm(b, m, s, l, A, v); break; case "ghost": Ghost(b, m, s, c, A, v); break; case "rat": Rat(b, m, s, l, A, v); break; case "golem": Golem(b, m, s, l, A, v); break;
            case "skeleton": Skeleton(b, m, s, l, A, v); break; case "mimic": Mimic(b, m, s, A, v); break; case "eye": Eye(b, m, s, c, A, v); break; case "imp": Imp(b, m, s, c, l, A, v); break;
            case "flame": Flame(b, hue, sat, light, s, c, A, v); break; case "qualle": Jelly(b, m, s, c, A, v); break; case "krabbe": Crab(b, m, s, l, A, v); break; case "fisch": Fish(b, m, s, c, A, v); break;
            case "wolke": Cloud(b, m, s, c, A, v); break; case "drohne": Drone(b, m, s, frame, A, v); break; case "ritter": Knight(b, m, s, l, A, v); break; case "spinne": Spider(b, m, s, l, A, v); break;
            case "pilz": Shroom(b, m, s, l, A, v); break; case "schlange": Snake(b, m, s, c, A, v); break; case "pflanze": Plant(b, m, s, c, A, v); break; case "kristall": Crystal(b, m, s, c, A, v); break; case "glitch": Glitch(b, m, s, l, frame, A, v); break;
            case "pinguin": Penguin(b, m, s, l); break; case "katze": Cat(b, m, s, l, false); break; case "fuchs": Cat(b, m, s, l, true); break; case "eule": Owl(b, m, s, l); break; case "roboter": Robot(b, m, s, l, frame); break; case "drache": Dragonet(b, m, s, c, l); break;
            case "kobold": Kobold(b, m, s, l, v); break; case "haendler": Merchant(b, s, c); break; case "schrein": Shrine(b, s, c, walk); break; case "schmied": Smith(b, frame); break;
            default: throw new ArgumentException(id);
        }
        return b.Px;
    }
    static void Slime(Brush4 b, uint[] m, double s, double A, int v)
    {
        double h = 9 - s * .9 + A * 2, w = 11 + s * .8 - A, y = 28 - h * .75, x = 18 - Math.Max(0, A) * 2, t = y - h;
        if (v == 0) { b.Limb(x + 1, t + 2, 1, x + 2, t - 2, .8, Leaf); b.Ell(x + 5, t - 2, 3.2, 1.8, Leaf); }
        if (v == 2) b.Poly(Red, .3, x - 1, t + 2, x - 6, t - 3, x - 6, t + 3, x, t + 1, x + 6, t + 3, x + 6, t - 3);
        b.Ell(x, y, w, h, m); b.Dot(x - 6, y - h * .62, Wh, 3); b.Dot(x - 7, y - h * .62 + 1, Wh, 2); b.Dot(x + 6, y + 2, m[0], 2, 2); b.Dot(x + 3, y - 5, m[0]);
        b.Stamp(x - 7, y - 3, Mean); if (A > 0) b.Stamp(x - 6, y + 1, "kkkkkk|kwRRwk|kRrrRk|.kkkk."); else b.Stamp(x - 5, y + 2, "kwkkw|.kkk.");
        if (v == 1) { b.Limb(x + 5, y - 4, 1.2, x + 7, t - 3, 1.2, Snow); b.Dot(x + 5, y - 5, Re, 1, 3); }
    }
    static void Bug(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, f = -Math.Max(0, A) * 3; foreach (int i in new[] { 0, 1, 2 }) { double q = i % 2 == 0 ? l : -l; b.Curve(Dark, 14 + i * 6, 22, 1.4, 12.5 + i * 7 + q, 24, 1.2, 11 + i * 7.5 + q, 27.5, 1); }
        b.Curve(Dark, 8 + f, 15 + y, .9, 6 + f, 11 + y, .9, 2 + f, 9 + y + s, .9); b.Curve(Dark, 12 + f, 14 + y, .9, 11 + f, 10 + y, .9, 8 + f, 7 + y - s, .9);
        b.Ell(21, 17 + y, 11, 9, m); b.Curve(Dark, 13, 12 + y, .5, 20, 14 + y, .5, 31, 18 + y, .5); b.Ell(9 + f, 19 + y, 6, 5.5, Dark); b.Stamp(4 + f, 16 + y, "ww..ww|kw..kw|ww..ww");
        b.Stamp(3 + f, 22 + y, A > 0 ? "e....e|.e..e." : ".e..e.|..ee.."); if (v == 0) { b.Ell(17, 19.5 + y, 1.6, 1.6, Dark, false); b.Ell(23, 21 + y, 1.8, 1.8, Dark, false); b.Ell(24, 12 + y, 1.6, 1.6, Dark, false); } else b.Stamp(19, 16 + y, v == 1 ? ".ww.|w..w|..w.|....|..w." : ".yy|.yy|.yy|...|.yy"); b.Dot(17, 10 + y, Wh, 3);
    }
    static void Bat(Brush4 b, uint[] m, double c, double A, int v)
    {
        double w = A != 0 ? -6 : c * 6, y = 14 - c, x = 18; for (int d = -1; d <= 1; d += 2) b.Poly(m, -.35, x + d * 3, y - 2, x + d * 9, y - 5 + w * .6, x + d * 17, y - 3 + w, x + d * 14.5, y + 5 + w * .7, x + d * 11, y + 2 + w * .4, x + d * 8, y + 7 + w * .2, x + d * 3, y + 4);
        b.Poly(m, .2, x - 6, y - 3, x - 6.5, y - 10, x - 1, y - 5); b.Poly(m, 0, x + 6, y - 3, x + 6.5, y - 10, x + 1, y - 5); b.Limb(x - 3, y + 5, 1, x - 3, y + 8, .8, Dark); b.Limb(x + 3, y + 5, 1, x + 3, y + 8, .8, Dark);
        b.Ell(x, y, 6.6, 6.2, m); b.Stamp(x - 5, y - 2, "kk....kk|yyk..kyy|kyy..kyy"); b.Stamp(x - 3, y + 2, A > 0 ? "kkkkkk|kwRRwk|.kRRk." : "kkkkkk|.w..w."); b.Dot(x - 3, y - 5, m[0], 2);
        string? g = v switch { 0 => "kkkkkkkk|kwwwwwwk|kwRwwRwk|kwwRRwwk|kkkkkkkk", 1 => "kkkkkkkk|krrwrwrk|krrrwrrk|krrwrwrk|kkkkkkkk", 2 => "kkkkkkkk|keeeEEek|keeeEEek|keEEEEek|kkkkkkkk", 3 => ".kkkkkk.|kwkwwkwk|.kwwwwk.|.kwkkwk.|..kkkk..", 4 => "...yk...|...yk...|.k.yk...|.yk.yk..|..yyk...", _ => null }; if (g != null) b.Stamp(x - 4, y + 8, g);
    }
    static void Cookie(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = 14 + s * .5, x = 18 - Math.Max(0, A) * 2; b.Limb(x - 4, 22, 1.6, x - 4 - l, 26.5, 1.8, m); b.Limb(x + 4, 22, 1.6, x + 4 + l, 26.5, 1.8, m); b.Limb(x + 9, y + 2, 1.5, x + 13, y + 6 - s, 1.8, m);
        b.Ell(x, y, 11, 10.5, m); b.Cut(x + 10, y - 9, 5); uint d = v == 1 ? 0xFFF4E4C0 : 0xFF3A2018; foreach (var (a, q) in new[] { (-5, -8), (1, -7), (5, 0), (6, 5), (-8, 3), (0, 7) }) { b.Dot(x + a, y + q, d, 2, 2); b.Dot(x + a, y + q + 1, K); }
        if (v == 2) foreach (var (a, q, k) in new[] { (-2, -9, Re), (3, -4, Cy), (-9, -1, Gr), (8, 2, Ye), (3, 8, Re), (-5, 7, Cy) }) b.Dot(x + a, y + q, k, 2);
        b.Stamp(x - 7, y - 3, Mean); b.Stamp(x - 5, y + 2, A > 0 ? "kkkkkk|kwwwwk|kRRRRk|.kkkk." : "kkkkkk|kwkwkk"); b.Limb(x - 9, y + 3, 1.5, x - 13 - A * 2, y + 5 - A * 5 + s, 1.9, m);
        if (v == 1) b.Stamp(x - 18 - A * 2, y - 3 - A * 5 + s, ".kkkk..|kbbwbk.|kbwbbk.|kbbbbk.|.kkkkk.|....kYk|.....kk");
    }
    static void Worm(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double h = s * 1.2 + l * .8, f = -A * 3, y = 14 - s * .6 - A; bool eel = v > 2; b.Curve(m, 33, 21 - s, 1.4, 29, 26, 2.6, 24, 23 - h, 3.8, 18, 24.5, 4.4, 12 + f * .5, 21, 4.6, 10 + f, y + 1, 5);
        foreach (var (px, py) in new[] { (28.0, 24.0), (23, 21 - h), (17, 22) }) { b.Dot(px, py, m[2], 1, 4); b.Dot(px - 1, py, m[0], 1, 2); }
        if (eel) { b.Poly(R(v * 70, .7, .55), .2, 15, 21, 19, 14 - h, 23, 20 - h, 27, 16 - h, 29, 23); b.Poly(R(v * 70, .7, .55), .3, 10 + f, y - 3, 17 + f, y - 9, 15 + f, y + 2); }
        b.Ell(10 + f, y, 7, 6.5, m); b.Dot(6 + f, y - 5, Wh, 3); b.Stamp(4 + f, y - 2, Mean); b.Stamp(4 + f, y + 3, A > 0 ? "kkkkkk|kwRRwk|.kkkk." : "kkkkk|.w.w.");
        if (v == 0) { b.Limb(33, 20 - s, 1.8, 33, 17 - s, 2, Iron); b.Dot(32, 13 - s, Ye, 1, 2); b.Dot(34, 13 - s, Ye, 1, 2); } if (v == 1) foreach (int i in new[] { 0, 1, 2 }) b.Poly(Snow, .1, 16 + i * 5, 21 - (i == 1 ? h : 0), 19 + i * 5, 13 - (i == 1 ? h : 0), 20 + i * 5, 22 - (i == 1 ? h : 0));
        if (v == 2) b.Stamp(19, 12 - h, "kkkkkkkkk|kwwwwwwwk|kwRwwwRwk|kwwRwRwwk|kwwwRwwwk|kkkkkkkkk"); if (v == 4) { b.Stamp(26, 9 + s, ".y.|yy.|.yy|.y."); b.Stamp(18, 6 - s, ".y|yy|y."); }
    }
    static void Ghost(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 11 + s * .5, x = 18 - A; b.Poly(m, .05, x - 9, y, x + 9, y, x + 11, y + 15 + c, x + 7, y + 11, x + 4, y + 16 - c, x, y + 11, x - 4, y + 16 + c, x - 6, y + 11, x - 10, y + 14 - c); b.Ell(x, y, 9.3, 9.5, m); for (int i = 0; i < 6; i++) b.Dot(x - 8, y + i, m[i < 3 ? 0 : 1], 16 - (i > 3 ? 1 : 0)); for (int i = 0; i < 4; i++) b.Dot(x + 5 - i / 2, y + i, m[2], 4 + i / 2);
        b.Dot(x - 5, y - 7, Wh, 4); b.Dot(x - 6, y - 6, Wh, 2); b.Stamp(x - 7, y - 3, ".kk...kk.|kkkk.kkkk|kbkk.kbkk|kkkk.kkkk|.kk...kk."); b.Stamp(x - 4, y + 4, A > 0 ? ".kkk.|kkRkk|kRrRk|.kkk." : ".kk.|kkkk|.kk.");
        b.Limb(x + 8, y + 5, 2.2, x + 12, y + 3 + c, 1.6, m); b.Limb(x - 8, y + 6, 2.2, x - 13 - A * 2, y + 5 - A * 5 - c, 1.8, m);
        switch (v)
        {
            case 0: b.Stamp(x - 17 - A * 2, y + 6 - A * 5 - c, "kkkkkkkkkk|kBBBBBBrrk|kwwwwwwwwk|kwkkkkkwwk|kwwwwwwwwk|kwwwBBBwwk|kkkkkkkkkk"); break;
            case 1: for (int i = 0; i < 4; i++) b.Stamp(x - 8 + i * 4, y + 8 + i % 2, ".kk.|kEEk|k..k|.EE."); break;
            case 2: b.Poly(Dark, .2, x - 10, y - 1, x - 7, y - 9, x + 2, y - 13, x + 9, y - 7, x + 10, y + 4, x + 6, y - 4, x - 5, y - 5); break;
            case 3: b.Stamp(x - 8, y - 2, "kkkkkkkkkkk|kwdddkwdddk|kddddkddddk|.kkk...kkk."); break;
            case 4: b.Stamp(x + 6, y + 4 + c, "kkkkkkkk|kBwwwBBk|kBwwwBBk|kBBBBBBk|kBwwwwBk|kBwwwwBk|kkkkkkkk"); break;
            default: b.Stamp(x + 1, y - 12, "..y...|.yyyy.|..y..y|y..y..|.yyyy.|...y.."); break;
        }
    }
    static void Rat(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, f = -Math.Max(0, A) * 3; uint[] pink = R(345, .6, .7); b.Curve(pink, 28, 23, 1.4, 33, 23, 1.2, 35, 17 + s, 1, 32, 13 + s, .8); b.Limb(25, 24, 2.2, 25 + l, 27, 1.4, m); b.Limb(15, 24, 2, 15 - l, 27, 1.4, m); b.Ell(21, 20 + y, 9.5, 7, m); b.Limb(21, 25, 1.8, 22 - l, 27, 1.4, pink); b.Limb(12, 25, 1.8, 11 + l, 27, 1.4, pink);
        b.Dot(17, 15 + y, m[0], 5); b.Dot(24, 17 + y, m[0], 3); b.Ell(15 + f, 11 + y, 3.6, 3.8, m); b.Ell(15 + f, 11.5 + y, 1.8, 2, pink, false); b.Curve(m, 12 + f, 19 + y, 5.6, 5 + f, 21 + y, 2.6); b.Ell(9 + f, 12 + y, 3, 3.4, m); b.Ell(9 + f, 12.5 + y, 1.5, 1.8, pink, false);
        b.Dot(2 + f, 19 + y, 0xFFFF6FC8, 2, 2); b.Stamp(8 + f, 16 + y, "kk.|rrk|krr"); b.Stamp(5 + f, 23 + y, A > 0 ? "kkkk|wwRk|wwRk" : "kkk|ww.|ww."); b.Dot(6 + f, 20 + y, K, 1); b.Dot(8 + f, 21 + y, K, 1);
        if (v == 0) { b.Curve(Iron, 4 + f, 24 + y, .8, 0 + f, 26, .8, -2 + f, 22 + s, .8); b.Dot(-3 + f, 20 + s, Ye, 1, 2); b.Dot(-1 + f, 20 + s, Ye, 1, 2); } if (v == 1) { b.Curve(Red, 13 + f, 25 + y, 1.4, 17 + f, 21 + y, 1.8, 17 + f, 15 + y, 1.4); b.Limb(18 + f, 21 + y, 1.5, 22 + f, 25 + s, 1.6, Red); } if (v == 2) b.Stamp(19, 17 + y, "kkkkkkk|kyyyyyk|kykykyk|kyyyyyk|kkkkkkk");
    }
    static void Golem(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, f = -Math.Max(0, A) * 4, up = A < 0 ? 9 : 0; b.Limb(23, 21, 3.2, 23 + l, 26, 3, m); b.Limb(13, 21, 3.2, 13 - l, 26, 3, m); b.Curve(m, 27, 11 + y, 3.8, 31, 16 + y, 3, 31 + l * .5, 21 + s, 3.8);
        b.Poly(m, .05, 8, 7 + y, 26, 6 + y, 29, 13 + y, 24, 23 + y, 12, 23 + y, 7, 14 + y); b.Ell(14, 6 + y, 6, 5.5, m); b.Stamp(9, 4 + y, "kkkkkkkk|kyyk.yyk|.kk...kk"); b.Stamp(11, 9 + y, "kwkwk"); b.Dot(12, 1 + y, m[0], 3); b.Dot(22, 9 + y, m[0], 3); b.Dot(24, 18 + y, m[3], 2); b.Dot(17, 21 + y, m[3], 3);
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
        b.Ell(17, 6 + y, 8, 7.2, m); b.Poly(m, .1, 11, 10 + y, 20, 10 + y, 19, 15 + y + Math.Max(0, A), 12, 15 + y + Math.Max(0, A)); b.Stamp(10, 4 + y, "kkkk.kkkk|kkkk.kkkk|krkk.krkk|.kk...kk."); b.Dot(13, 9 + y, K, 2); b.Stamp(11, 11 + y, "kwkwkwkwk|kkkkkkkkk|.w.w.w.w."); b.Dot(12, 0 + y, m[0], 5); b.Stamp(20, 0 + y, "k.|.k|k.|.k");
        if (v == 1) { b.Poly(R(45, .75, .55), .2, 21, 13 + y, 26, 13 + y, 27, 15 + y, 33, 15 + y, 33, 25 + y, 21, 25 + y); b.Dot(23, 18 + y, 0xFFC98526, 9); }
        if (v == 0) { b.Poly(Snow, .2, 10, 1 + y, 20, -2.5 + y, 25, 0 + y, 24, 4 + y); b.Dot(15, 0 + y, 0xFF7098C4, 6); }
        if (sw >= 0) b.Limb(6 - sw * .4, 16 + y, 1.2, 1 - sw * .3, 6 + y + sw * 1.8, 1.1, Steel); else b.Limb(9, 7, 1.2, 5, -2, 1.1, Steel); double hy = sw < 0 ? 9 : 17; b.Limb(13, 16 + y, 1.4, 7 - Math.Max(0, sw) * .4, hy + y, 1.5, m); b.Dot(4 - Math.Max(0, sw) * .4, hy - 2 + y, 0xFFC98526, 5);
    }
    static void Mimic(Brush4 b, uint[] m, double s, double A, int v)
    {
        double o = A > 0 ? 6 : A < 0 ? 0 : 3 + s, y = 14, x = 18 - Math.Max(0, A) * 2; b.Poly(Dark, -.4, x - 11, y - o, x + 11, y - o, x + 11, y + 5, x - 11, y + 5); if (o > 1) for (int i = 0; i < 5; i++) { b.Stamp(x - 10 + i * 4, y - o, "www|.w."); b.Stamp(x - 9 + i * 4, y + 1, ".w.|www"); }
        b.Poly(m, .15, x - 12, y - o, x - 11, y - 6 - o, x - 7, y - 9 - o, x + 8, y - 9 - o, x + 12, y - 5 - o, x + 12, y - o); b.Poly(m, .1, x - 12, y + 3, x + 12, y + 3, x + 11, 28, x - 11, 28); b.Dot(x - 10, y + 8, m[2], 20); b.Dot(x - 5, y - 5 - o, m[2], 10);
        b.Limb(x - 11, y - o, .9, x + 11, y - o, .9, Gold); b.Limb(x - 11, y + 3, .9, x + 11, y + 3, .9, Gold); foreach (int i in new[] { -9, 9 }) { b.Limb(x + i, y - 7 - o, 1, x + i, y - 1 - o, 1, Gold); b.Limb(x + i, y + 4, 1, x + i, 27, 1, Gold); }
        b.Stamp(x - 7, y - 7 - o, "kkkk..kkkk|krrk..krrk|kyrk..kyrk|.kk....kk."); b.Curve(Red, x + 1, y + 2, 1.8, x - 4, y + 4 - s, 2, x - 7 - Math.Max(0, A) * 7, y + 8 - s - Math.Max(0, A) * 4, 1.6);
        if (v == 0) for (int i = 0; i < 7; i++) b.Dot(x + 3 + i % 2, y + 5 + i, i % 2 == 0 ? Wh : 0xFF68718E, 2); else if (v == 1) { b.Limb(x + 4, y - 8 - o, .9, x + 4, y - 1 - o, .9, Wood); b.Limb(x + 4, y + 4, .9, x + 4, 27, .9, Wood); b.Stamp(x + 2, y + 6, "yyyyy|y...y|yyyyy"); } else b.Stamp(x + 1, y + 5, ".kkkkk.|kwwwwwk|kwkwkwk|kwwwwwk|.kwkwk.|..kkk..");
    }
    static void Eye(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 13 + s * .5, x = 18, z = Math.Max(0, A); foreach (int i in new[] { -2, -1, 0, 1, 2 }) b.Curve(m, x + i * 3.2, y + 7, 1.7, x + i * 4 + (i % 2 == 0 ? s : c), y + 11, 1.4, x + i * 4.4 - (i % 2 == 0 ? c : s), y + 14 - Math.Abs(i), .8);
        if (v == 3) { b.Curve(Bone, x - 7, y - 7, 2, x - 11, y - 11, 1.4, x - 9, y - 14, .7); b.Curve(Bone, x + 7, y - 7, 2, x + 11, y - 11, 1.4, x + 9, y - 14, .7); } if (v == 5) { b.Poly(m, .2, x - 9, y - 4, x - 11, y - 14, x - 2, y - 8); b.Poly(m, 0, x + 9, y - 4, x + 11, y - 14, x + 2, y - 8); }
        b.Ell(x, y, 10.5, 10, m); b.Ell(x - 1.5, y + .5, 8.4, 7.4, Snow); double q = x - 4 - z; b.Ell(q, y + .5, 4.6, 5, v % 3 == 0 ? Red : v % 3 == 1 ? Steel == null ? m : R(210, .8, .5) : R(130, .7, .42)); b.Dot(q - 1, y - 2, K, 3, 5); b.Dot(q - 2, y - 3, Wh, 2, 2); b.Dot(x + 4, y - 2, Re, 2); b.Dot(x + 3, y + 3, Re, 3); b.Dot(x + 5, y + 2, Re);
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
        b.Curve(Bone, 11, 3 + y, 1.9, 8, -1 + y, 1.3, 10, -3 + y, .6); b.Curve(Bone, 22, 3 + y, 1.9, 25, -1 + y, 1.3, 23, -3 + y, .6); b.Poly(m, .2, 9, 9 + y, 3, 5 + y, 10, 4 + y); b.Poly(m, 0, 24, 9 + y, 30, 5 + y, 23, 4 + y); b.Ell(16.5, 8 + y, 8.5, 7.2, m); b.Stamp(10, 6 + y, "kk.....kk|yyk...kyy|kyy...kyy"); b.Stamp(11, 11 + y, A > 0 ? "kkkkkkkk|kwRRRRwk|.kkkkkk." : "kkkkkkkk|.w.w.w.."); b.Dot(12, 2 + y, m[0], 4);
        double hx = 8 - z * 5, hy = 17 + y - (A < 0 ? 5 : 0); if (v == 1 || v == 5) { b.Ell(hx - 3, hy - 2, 4.5, 4.5, v == 1 ? Snow : Gold); b.Dot(hx - 4, hy - 5, K, 1, 4); b.Dot(hx - 4, hy - 2, K, 3); } else { b.Limb(hx + (z > 0 ? 6 : 0), hy + (z > 0 ? 1 : 9), .8, hx - (z > 0 ? 5 : 0), hy - (z > 0 ? 0 : 7), .8, Wood); if (z > 0) b.Stamp(hx - 11, hy - 3, "hhhhk.".Replace('h', 'e') + "|....ek|eeeeek|....ek|eeeek."); else b.Stamp(hx - 3, hy - 12, "e.e.e|e.e.e|e.e.e|eeeee|.kek."); }
        b.Limb(13, 17 + y, 1.6, hx + 1, hy, 1.8, m); if (v == 2) { b.Stamp(18, 1 + y, "k.k.k|kkkkk|k.k.k"); b.Dot(20, 14 + y, Gr, 2, 2); } if (v == 3) b.Ell(16.5, 2.5 + y, 1.5, 1.5, R(300, .9, .6)); if (v == 4) b.Stamp(15, 17 + y, "r...r|.r.r.|..r..|.r.r.|r...r");
    }
    static void Flame(Brush4 b, double hue, double sat, double light, double s, double c, double A, int v)
    {
        uint[] o = [Sprites.Hsl(hue + 12, sat, .68), Sprites.Hsl(hue, sat, light), Sprites.Hsl((hue + 345) % 360, sat, light * .8), Sprites.Hsl((hue + 335) % 360, sat, light * .6)], n = [Wh, Sprites.Hsl(hue + 30, 1, .86), Sprites.Hsl(hue + 22, 1, .74), Sprites.Hsl(hue + 14, 1, .66)]; double z = Math.Max(0, A), x = 18 - z * 2;
        b.Poly(o, .1, x - 10, 17, x - 11, 9 + c, x - 7, 11, x - 7, 3 - s, x - 2, 6, x + 1 + c, -3 - z * 2 + s, x + 5, 5, x + 8, 1 + c, x + 8, 10, x + 11, 8 - s, x + 10, 17, x + 7, 24, x, 26.5, x - 7, 24); b.Ell(x - .5, 17, 7.5, 7.5, n, false); b.Poly(n, .3, x - 5, 12, x - 3, 8 + s, x, 11, x + 2, 5 + c, x + 5, 12);
        b.Dot(x - 5, 12, n[1], 10, 3); b.Stamp(x - 6, 14, "kk.....kk|.kk...kk.|.kk...kk."); b.Stamp(x - 4, 19, A > 0 ? ".kkkk.|kRrrRk|kRrrRk|.kkkk." : "k....k|.kkkk."); b.Ell(x - 12 - z * 3, 17 - s - z * 3, 2.4, 2.6, o); b.Ell(x + 12, 18 + s, 2.2, 2.4, o);
        if (v == 0) b.Stamp(x - 5, 24, "E.E.E.E.E.|kkkkkkkkkk|kdvdddvddk|kkkkkkkkkk"); if (v == 1) b.Stamp(x - 4, 9, "b..w..b|bb.b.bb|bbbbbbb"); if (v == 2) { b.Ell(x, 25.5, 6, 2.3, Iron); b.Limb(x - 4 * (s == 0 ? .4 : 1), 25.5, .7, x + 4 * (s == 0 ? .4 : 1), 25.5, .7, Steel, false); } b.Dot(x - 13 + c, 4 - s, o[0]); b.Dot(x + 12, 2 + s, o[1]);
    }
    static void Jelly(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 11 - s * .7, w = 11 + s * .7 + A, z = Math.Max(0, A); for (int i = -3; i <= 3; i++) { double q = i % 2 == 0 ? s : c; b.Curve(m, 18 + i * 2.8, y + 3, 1.5, 18 + i * 3 + q * 1.4 - z * 2, y + 9, 1.2, 18 + i * 3.1 - q * 1.4 - z * 5, y + 15 - Math.Abs(i), .8); }
        int fl = b.Floor; b.Floor = (int)(y + 5) + Oy; b.Ell(18, y + 1, w, 11, m); b.Floor = fl; for (int i = -4; i <= 4; i++) b.Dot(18 + i * 2.4 - 1, y + 4, i % 2 == 0 ? m[0] : m[2], 2); b.Dot(11, y - 7, Wh, 4); b.Dot(9, y - 5, Wh, 2, 2); b.Dot(22, y - 6, m[0], 2, 2); b.Dot(25, y - 2, m[0], 2, 2); b.Stamp(11, y - 2, "kk....kk|wkk..wkk|kkk..kkk|kkk..kkk"); b.Dot(15, y + 2, K, 2 + (A > 0 ? 1 : 0), A > 0 ? 2 : 1);
        if (v == 0) { for (int i = 0; i < 8; i++) { double a = i * Math.Tau / 8; b.Dot(20.5 + Math.Cos(a) * 3, y - 6 + Math.Sin(a) * 2.4, i == (int)(s + 3) ? Wh : m[3]); } } if (v == 1) b.Stamp(18, y - 9, "w..|www|www|w..".Replace("|www|www|", "|ww.|www|ww.|")); if (v == 2) { b.Curve(m, 17, y - 9, 1, 13, y - 13, .8, 7, y - 11 + s, .8); b.Ell(6, y - 9 + s, 2.4, 2.4, Fire); }
        if (z > 0) b.Stamp(1, y + 9, ".y..|yyy.|..yy|.y..");
    }
    static void Crab(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, z = Math.Max(0, A); for (int i = 0; i < 3; i++) { double q = i % 2 == 0 ? l : -l; b.Curve(m, 11 - i, 21, 1.5, 7 - i * 2.4, 21 + i, 1.3, 5 - i * 2.4 + 3 + q * .6, 27.5, .8); b.Curve(m, 25 + i, 21, 1.5, 29 + i * 2.4, 21 + i, 1.3, 28 + i * 2.4 + q * .6, 27.5, .8); }
        b.Limb(14, 14 + y, 1.1, 13, 7 + y + s, 1.1, m); b.Limb(21, 14 + y, 1.1, 22, 7 + y - s, 1.1, m); b.Ell(18, 19 + y, 11, 7, m); b.Ell(12.5, 6 + y + s, 3, 3.2, Snow); b.Ell(22, 6 + y - s, 3, 3.2, Snow); b.Dot(10, 5 + y + s, K, 2, 3); b.Dot(20, 5 + y - s, K, 2, 3); b.Dot(12, 14 + y, m[0], 5); b.Dot(10, 16 + y, m[0], 2); b.Stamp(13, 20 + y, A > 0 ? "kkkkkkkk|kwRRRRwk|.kkkkkk." : "kkkkkkkk|.w.ww.w.");
        b.Limb(27, 17 + y, 1.6, 31, 12 - s, 1.7, m); b.Ell(31, 8 - s, 4, 4.4, m); b.Poly(Dark, 0, 29, 3 - s, 31, 8 - s, 33, 3 - s); double cx = 4 - z * 4, cy = 9 + s - (A < 0 ? 4 : 0) + z * 3; b.Limb(9, 17 + y, 1.6, cx + 1, cy + 4, 1.7, m); b.Ell(cx, cy, 4.6, 5, m); if (A <= 0) b.Poly(Dark, 0, cx - 3, cy - 6, cx, cy, cx + 2, cy - 6); else b.Dot(cx - 5, cy, K, 6);
        if (v == 1) { b.Ell(25, 18 + y, 3.3, 3.3, Steel); b.Dot(24, 16 + y, K, 1, 3); b.Dot(24, 18 + y, K, 3); } if (v == 0) { b.Dot(24, 17 + y, K, 2, 2); b.Dot(24, 21 + y, K, 2, 2); b.Dot(27, 19 + y, K, 2, 2); } if (v == 2) { b.Curve(m, 18, 13 + y, 1, 18, 2 + s, .8, 14, 0 + s, .8); b.Ell(14, 1 + s, 2, 2, [Wh, Cy, 0xFF2E86D8, 0xFF2E86D8]); }
    }
    static void Fish(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 14 + s * .5, z = Math.Max(0, A); b.Poly(m, .1, 25, y, 34, y - 8 + c * 2, 32, y, 34, y + 8 + c * 2); if (v == 1) b.Poly(m, .2, 14, y - 6, 21, y - 15, 24, y - 4); else b.Poly(m, .2, 10, y - 6, 15, y - 11 - s, 19, y - 9, 22, y - 11, 25, y - 3); b.Poly(m, -.2, 16, y + 5, 22, y + 11 - s, 23, y + 4);
        b.Ell(16, y, 12, 8, m); b.Curve(v == 1 ? Snow : Bone, 7, y + 5, 1.3, 14, y + 6.4, 1.2, 22, y + 5, .8); b.Dot(11, y - 6, m[0], 6); if (v == 2) { b.Dot(12, y - 1, Cy, 14); b.Dot(13, y, 0xFFFF6FC8, 13); } else for (int i = 0; i < 3; i++) b.Stamp(18 + i * 3, y - 2 + i % 2 * 2, v == 0 ? "3.|.3|3." : ".k|k.|.k", m); b.Dot(14, y + 1, m[3], 1, 4);
        b.Ell(9, y - 3, 3, 3, Snow); b.Dot(7, y - 3, K, 2, 2); b.Dot(6, y - 6, K, 4); b.Dot(10, y - 5, K, 2); if (A > 0) { b.Poly(Dark, 0, 1, y - 1, 11, y + 2, 3, y + 7); b.Stamp(3, y, "ww.w..w|.w.w..."); b.Stamp(4, y + 4, "w.w.w"); } else { b.Dot(4, y + 2, K, 8); b.Stamp(5, y + 3, "w.w.w"); b.Stamp(5, y + 1, ".w.w."); }
        b.Poly(m, 0, 16, y + 2, 22, y + 5 + s, 17, y + 7); if (v == 0) b.Stamp(-1, y + 3, "...E|...E|E..E|EE.E|.EE."); if (v == 1) b.Stamp(25, y - 5, "k.k|.k.|k.k");
    }
    static void Cloud(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = 12 + s * .4, z = Math.Max(0, A); if (v == 0 || z > 0) b.Poly(Gold, .3, 16 - z * 5, y + 5, 21 - z * 3, y + 5, 18 - z * 4, y + 10, 21 - z * 5, y + 10, 12 - z * 6, y + 16 + (c > 0 ? 0 : -2), 15 - z * 5, y + 11, 12 - z * 5, y + 11); if (v == 1) for (int i = 0; i < 6; i++) b.Dot(9 + i * 4, y + 9 + (i * 3 + (int)(c + s) + 3) % 6, 0xFF7DE8FF, 1, 3); if (v == 2) { b.Limb(20, y + 6, .9, 20, y + 15, .9, Snow); }
        b.Ell(28, y + 2, 6, 5.5, m); b.Ell(7, y + 2, 6.2, 5.5, m); b.Ell(24, y - 4 - s * .5, 6.5, 6, m); b.Ell(14, y - 4 + s * .5, 8, 7.5, m); b.Ell(18, y + 3, 12, 5.8, m, false); b.Ell(15, y - 1, 9, 6, m, false); for (int i = 0; i < 24; i++) if (b.Get(6 + i, y + 8) == 0) b.Dot(6 + i, y + 8, K); b.Dot(9, y - 9 + s * .5, Wh, 5); b.Dot(8, y - 8 + s * .5, Wh, 3); b.Dot(22, y - 8, m[0], 4);
        b.Stamp(9, y - 2, "kkk....kkk|.kkk..kkk.|.wwk..kww.|.kww..kww."); b.Stamp(11, y + 4, A > 0 ? ".kkkk.|kRRRRk|.kkkk." : ".kkkk.|k....k"); if (v == 2) foreach (var (a, q, k) in new[] { (5, 1, Cy), (22, -4, Ye), (28, 2, Re), (18, -8, Gr), (25, 4, Cy) }) b.Dot(a, y + q, k, 2);
    }
    static void Drone(Brush4 b, uint[] m, double s, int frame, double A, int v)
    {
        double y = 13 + s * .5; int r = frame % 2 == 0 ? 7 : 4; foreach (int x in new[] { 5, 31 }) { b.Limb(18, y, 1.2, x, y - 5, 1.2, Iron); b.Limb(x, y - 5, 1.6, x, y - 8, 1.2, Steel); b.Limb(x - r, y - 10, .7, x + r, y - 10, .7, Steel); }
        if (v == 0) { b.Poly(Wood, .1, 12, y + 7, 25, y + 7, 25, y + 15, 12, y + 15); b.Dot(18, y + 7, 0xFFE9DDC0, 2, 8); b.Limb(13, y + 5, .8, 13, y + 8, .8, Iron); b.Limb(24, y + 5, .8, 24, y + 8, .8, Iron); } else { b.Limb(12, y + 5, 1, 9, y + 11, 1, Iron); b.Limb(24, y + 5, 1, 27, y + 11, 1, Iron); b.Limb(6, y + 11, .9, 12, y + 11, .9, Steel); b.Limb(24, y + 11, .9, 30, y + 11, .9, Steel); }
        if (v == 2) { b.Limb(12, y + 6, 1.8, 2 + (A > 0 ? 2 : 0), y + 6, 1.4, Iron); if (A > 0) b.Stamp(-4, y + 4, "..y.|yyww|yyww|..y."); } b.Ell(18, y, 9.5, 7.2, m); b.Dot(13, y - 5, m[0], 6); b.Dot(20, y + 3, m[3], 6); b.Dot(22, y - 2, frame % 4 < 2 ? Gr : 0xFF2E7A38, 2, 2);
        b.Ell(13, y + 1, 5, 5, Dark); b.Ell(12.5, y + 1, 3, 3, v == 1 ? R(190, .8, .5) : Red); b.Dot(11, y - 1, Wh, 2, 2); if (v == 1) { b.Limb(20, y - 6, .8, 22, y - 10, .8, Iron); b.Ell(22, y - 11, 3, 1.8, Steel); } if (A > 0 && v != 2) { b.Dot(-4, y, 0xFFFFB0B0, 13); b.Dot(-4, y + 1, Re, 13); }
    }
    static void Knight(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .5, z = Math.Max(0, A), hx = 8 - z * 3, hy = 17 + y - (A < 0 ? 6 : 0) + z; uint gl = v switch { 0 => Cy, 1 => Ye, 2 => Gr, 3 => 0xFFFF6FC8, _ => Re }; if (v >= 3) b.Poly(v == 4 ? Red : Dark, -.2, 14, 13 + y, 25, 13 + y, 31, 27 + s, 27, 24, 24, 27, 20, 25);
        b.Limb(22, 22, 2.2, 22 + l, 27, 2, Iron); b.Limb(14, 22, 2.2, 14 - l, 27, 2, Iron); b.Ell(18, 18 + y, 7, 6, m); b.Dot(12, 21 + y, 0xFF44281E, 12); b.Dot(17, 21 + y, Ye, 2); if (v == 1) { b.Curve(Fire, 16, 2 + y, 2, 20, -1 + y + s, 2, 27, 1 + y - s, 1.2); }
        b.Ell(17, 7.5 + y, 8.5, 8, v == 5 ? Dark : v >= 3 ? m : Steel); b.Poly(Dark, -.5, 8, 6 + y, 20, 6 + y, 20, 9.5 + y, 9, 9.5 + y); b.Dot(11, 7 + y, gl, 2, 2); b.Dot(16, 7 + y, gl, 2, 2); if (v < 5) { b.Dot(13, 7 + y, m[1], 2, 8); b.Dot(9, 4 + y, m[1], 15); b.Dot(9, 3 + y, m[0], 14); } b.Dot(12, 0 + y, Wh, 4); if (v == 3 || v == 4) { b.Curve(Bone, 10, 2 + y, 1.8, 7, -2 + y, .8); b.Curve(Bone, 24, 2 + y, 1.8, 27, -2 + y, .8); } if (v == 2) b.Stamp(18, 11 + y, "k.k.|.k.k|k.k.");
        if (z > 0) b.Limb(hx, hy, 1.3, hx - 9, hy + 1, 1, Steel); else b.Limb(hx, hy, 1.3, hx - 3, hy - 11, 1, Steel); if (v == 5) { if (z > 0) b.Ell(hx - 8, hy + 2, 3, 4.5, Steel); else b.Ell(hx - 5, hy - 10, 4.5, 3.4, Steel); }
        b.Limb(12, 16 + y, 2, hx + 1, hy, 2, m); b.Dot(hx - 2, hy - 2, Ye, z > 0 ? 1 : 5, z > 0 ? 5 : 1); if (v == 0) { b.Ell(26, 18 + y, 5, 5.5, Gold); b.Stamp(24, 16 + y, ".YY.|Y..Y|Y..Y|.YY."); } else if (v < 5) { b.Poly(m, .2, 21, 13 + y, 30, 13 + y, 30, 20 + y, 25.5, 25 + y, 21, 20 + y); b.Stamp(23, 15 + y, v == 1 ? "..o..|.oo..|.oyo.|oyyyo|.ooo." : v == 2 ? "w.w.w|.....|wwwww|.....|w.w.w" : "k...k|.k.k.|..k..|.k.k.|k...k"); } else b.Limb(24, 16 + y, 1.8, 26, 21 + y, 1.8, m);
    }
    static void Spider(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .6, f = -Math.Max(0, A) * 3, up = A < 0 ? 6 : 0; if (m[1] == Sprites.Hsl(0, 0, .35)) m = Iron; for (int i = 0; i < 4; i++) { double q = i % 2 == 0 ? l : -l; b.Curve(m, 17 + i, 20 + y, 1.4, 22 + i * 3.4, 11 + y + i, 1.2, 25 + i * 3.2 + q, 27.5, .7); }
        b.Ell(24, 15 + y, 8.5, 7.8, m); b.Dot(19, 9 + y, m[0], 4); if (v == 0) b.Stamp(22, 12 + y, "w..w..w|.w.w.w.|..www..|wwwwwww|..www..|.w.w.w.|w..w..w"); else if (v == 1) b.Stamp(22, 12 + y, ".vvvv.|vkvvkv|vvvvvv|.vkkv."); else b.Stamp(23, 11 + y, "yyyy|.yy.|yyyy|.yy.|..y.|..y.");
        for (int i = 0; i < 3; i++) { double q = i % 2 == 0 ? -l : l, u = i == 0 ? up + Math.Max(0, A) * 3 : 0; b.Curve(m, 14 - i, 21 + y, 1.5, 9 - i * 3.6, 13 + i * 2 + y - u, 1.3, 6 - i * 3 + 3 + q + (i == 0 ? f : 0), 27.5 - u, .7); } b.Ell(12 + f, 20 + y, 7, 6, m); b.Stamp(6 + f, 17 + y, ".rr..rr.|rwrrrwrr|rrr..rrr|.r.rr.r.".Replace("rwrrrwrr", "rwr..rwr")); b.Stamp(7 + f, 23 + y, "ww..ww|w...w.|w...w."); if (v == 1) b.Dot(7 + f, 26 + y, Gr, 1, 2); b.Dot(9 + f, 15 + y, m[0], 4);
    }
    static void Shroom(Brush4 b, uint[] m, double s, double l, double A, int v)
    {
        double y = s * .7, z = Math.Max(0, A), x = 18 - z * 2, q = A < 0 ? 2 : 0; b.Ell(x - 4 - l * .7, 26.5, 3, 2, Bone); b.Ell(x + 4 + l * .7, 26.5, 3, 2, Bone); b.Limb(x, 15, 5.5, x, 21, 6.2, Bone); if (v == 2) { b.Limb(x + 5, 18, 1.8, x + 11, 14, 1.8, Bone); int g = b.Floor; b.Floor = 15 + Oy; b.Ell(x + 12, 14 + y, 5.5, 5.5, m); b.Floor = g; b.Dot(x + 11, 10 + y, Wh, 2, 2); }
        int fl = b.Floor; b.Floor = (int)(13 + y + q) + Oy; b.Ell(x, 12 + y + q, 13, 12.5, m); b.Floor = fl; foreach (var (a, d, r) in new[] { (-7, 7, 2.2), (1, 3, 2.6), (8, 8, 2.0), (-1, 10, 1.3) }) b.Ell(x + a, d + y + q, r, r * .9, Snow, false); b.Dot(x - 6, 2 + y + q, m[0], 4);
        if (v == 1) { b.Stamp(x - 5, 17, "kkk..kkk"); b.Dot(x - 2, 20, K, 2, 2); b.Stamp(x + 10, 0 - s, "www|..w|.w.|w..|www"); } else { b.Stamp(x - 5, 15, "kk....kk|.kk..kk.|.kk..kk."); b.Stamp(x - 3, 20, A > 0 ? "kkkkk|kRrRk|.kkk." : ".kkk.|k...k"); } b.Limb(x - 6, 19, 1.4, x - 10 - z * 3, 21 - z * 3 - s, 1.7, Bone); if (v != 2) b.Limb(x + 6, 19, 1.4, x + 10, 21 + s, 1.7, Bone);
        if (z > 0) foreach (var (a, d) in new[] { (-3, 12), (-1, 16), (1, 9), (-2, 20), (3, 14) }) b.Dot(a, d, m[0], 2, 2);
    }
    static void Snake(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), hx = 11 - z * 5 + (A < 0 ? 4 : 0), hy = 7 + s * .7 + z * 4; uint[] be = R(50, .5, .72); b.Curve(m, 27, 25, 2, 32, 23, 1.6, 34, 18 + s, .8); b.Ell(20, 24, 11, 4.2, m); b.Ell(20, 20, 8.5, 3.8, m); for (int i = 0; i < 4; i++) { b.Dot(12 + i * 5, 23, v == 0 ? Ye : m[3], 2, 2); b.Dot(15 + i * 4, 19, v == 0 ? Ye : m[3], 2); }
        if (v == 2) b.Ell(hx + 3, hy + 4, 8, 7, m); b.Curve(m, 22, 18, 3.2, 20, 13, 3.4, hx + 5, hy + 7, 3.4, hx + 2, hy + 2, 3.4); for (int i = 0; i < 4; i++) b.Dot(hx + 1 + i * 1.5, hy + 6 + i * 2.4, be[1 + i % 2], 3); b.Curve(m, hx + 3, hy, 5.4, hx - 3, hy + 1.5, 3.8); b.Dot(hx, hy - 4, m[0], 4); b.Stamp(hx - 3, hy - 2, "kk...kk|yyk.kyy|kyy.kyy"); 
        if (A > 0) { b.Poly(Dark, 0, hx - 7, hy + 2, hx + 2, hy + 3, hx - 4, hy + 8); b.Stamp(hx - 6, hy + 3, "w...w|w...w"); } else { b.Dot(hx - 6, hy + 3, K, 6); if (c > 0) b.Stamp(hx - 11, hy + 3, "r...|.rrr|r..."); } if (v == 1) b.Stamp(hx - 4, hy + 5 + c, "v..v|v..|...v".Replace("|v..|", "|v...|")); if (v == 0) b.Dot(hx + 5, hy - 3, Ye, 2, 2);
    }
    static void Plant(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double z = Math.Max(0, A), hx = 16 - z * 5 + (A < 0 ? 3 : 0), hy = 9 + s * .6 + z * 2, o = A > 0 ? 3 : 1 + (s > 0 ? 1 : 0); b.Curve(Leaf, 20, 25, 1.8, 23, 19, 1.7, hx + 5, hy + 4, 1.8); b.Ell(9, 25 + s * .4, 7, 2.6, Leaf); b.Ell(28, 25 - s * .4, 7, 2.6, Leaf); b.Ell(19, 27, 7, 2.2, Wood); b.Dot(5, 25 + s * .4, Leaf[2], 8); b.Dot(25, 25 - s * .4, Leaf[2], 8); b.Curve(Leaf, 22, 20, 1, 28, 17 + c, 1, 31, 12 + c, .9); b.Ell(31, 11 + c, 2.4, 2.2, m);
        if (v == 1) for (int i = 0; i < 8; i++) { double a = i * Math.Tau / 8 + .3; b.Ell(hx + 1 + Math.Cos(a) * 8.5, hy + Math.Sin(a) * 7, 3.6, 3.4, R(330, .7, .7)); } if (v == 2) for (int i = 0; i < 5; i++) { double a = -2.4 + i * .65; b.Poly(Bone, .1, hx + Math.Cos(a) * 7 - 1.5, hy + Math.Sin(a) * 6, hx + Math.Cos(a) * 12, hy + Math.Sin(a) * 11, hx + Math.Cos(a) * 7 + 2, hy + Math.Sin(a) * 6 + 1); }
        b.Ell(hx, hy, 9, 8, m); b.Poly(Dark, -.3, hx - 10, hy - o, hx + 4, hy + 1.5, hx - 9, hy + 3 + o); for (int i = 0; i < 4; i++) { b.Dot(hx - 9 + i * 3, hy - o + i * .4, Wh, 2); b.Dot(hx - 9 + i * 3, hy - o + 1 + i * .4, Wh); b.Dot(hx - 8 + i * 3, hy + 2 + o - i * .9, Wh, 2); } b.Stamp(hx - 5, hy - 6, "kkk..|yyk..|kyy..".Replace("..", "")); b.Stamp(hx, hy - 6, "kkk|kyy|kyy"); b.Dot(hx + 4, hy - 4, m[0], 2, 2); b.Dot(hx + 5, hy + 2, m[0], 2); b.Dot(hx + 2, hy + 5, m[0], 2); if (A > 0) b.Dot(hx - 13, hy + 2, Gr, 2, 2);
    }
    static void Crystal(Brush4 b, uint[] m, double s, double c, double A, int v)
    {
        double y = s * .6, x = 18; for (int i = 0; i < 3; i++) { double a = i * 2.1 + (s + c * 2) * .16, px = x + Math.Cos(a) * 14, py = 14 + Math.Sin(a) * 9; b.Poly(m, .2, px, py - 4, px + 2.4, py, px, py + 4, px - 2.4, py); }
        b.Poly(m, 0, x - 1, 0 + y, x + 6, 4 + y, x + 8, 13 + y, x + 5, 22 + y, x, 26 + y, x - 6, 21 + y, x - 9, 12 + y, x - 6, 4 + y); b.Poly([Wh, m[0], m[0], m[1]], .1, x - 1, 1 + y, x - 5, 5 + y, x - 8, 12 + y, x - 2, 9 + y); b.Poly([m[1], m[2], m[2], m[3]], -.1, x + 1, 18 + y, x + 7, 13 + y, x + 4, 21 + y, x, 25 + y);
        b.Ell(x - 1, 13.5 + y, 6, A < 0 ? 2 : 4.5, Dark); b.Ell(x - 2, 13.5 + y, 3, A < 0 ? 1.4 : 3.6, v == 1 ? Red : v == 2 ? [Wh, Wh, Cy, Cy] : Fire); b.Dot(x - 3, 11 + y, K, 1, 5); b.Dot(x - 4, 11 + y, Wh); if (v == 1) b.Stamp(x + 2, 3 + y, "k..|.k.|kk.|..k|.k."); if (v == 2) b.Stamp(x - 3, 20 + y, ".w.|w.w|w.w|.w."); if (A > 0) { b.Dot(-4, 13 + y, Wh, 16); b.Dot(-4, 14 + y, m[0], 16); }
    }
    static void Glitch(Brush4 b, uint[] m, double s, double l, int frame, double A, int v)
    {
        double z = Math.Max(0, A), y = s * .5; b.Limb(13, 21, 1.7, 13 - l, 27, 1.8, Dark); b.Limb(23, 21, 1.7, 23 + l, 27, 1.8, Dark); b.Limb(27, 14 + y, 1.5, 31, 19 - s, 1.8, m); b.Poly(m, .1, 7, 3 + y, 28, 3 + y, 28, 22 + y, 7, 22 + y); b.Poly(Dark, -.3, 9, 6 + y, 24, 6 + y, 24, 18 + y, 9, 18 + y); uint q = v == 0 ? Cy : v == 1 ? 0xFFFF6FC8 : Ye; for (int i = 0; i < 4; i++) b.Dot(9, 7 + i * 3 + y, 0xFF3A3250, 15);
        b.Dot(11, 8 + y, q, 3, 4); b.Dot(18, 8 + y, q, 3, 4); b.Dot(11, 10 + y, Wh); b.Dot(18, 10 + y, Wh); if (A > 0) { b.Dot(11, 14 + y, q, 10, 3); b.Dot(12, 15 + y, K, 8); } else for (int i = 0; i < 5; i++) b.Dot(11 + i * 2, 14 + i % 2 + y, q, 2); b.Dot(25, 8 + y, Re, 2, 2); b.Dot(25, 12 + y, Gr, 2, 2); if (v == 1) b.Stamp(20, -2 + y, "m.m.|.m.m|m.m."); if (v == 2) { b.Curve([Wh, Ye, 0xFFC98526, 0xFFC98526], 25, 18 + y, 1.2, 29, 22, 1.4, 28, 27, 1.4); } else { b.Limb(12, 2 + y, .8, 9, -2 + y, .8, Iron); b.Limb(16, 2 + y, .8, 20, -2 + y, .8, Iron); } b.Limb(7, 15 + y, 1.5, 2 - z * 4, 17 - z * 3 + s, 1.9, m);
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
    static void Smith(Brush4 b, int frame)
    {
        int q = frame % 8; double a = new[] { 0, .5, 1, 1, .4, -.15, 0, 0 }[q]; b.Poly(Iron, .2, -2, 18, 13, 18, 11, 21.5, 8, 22, 8, 25, 11, 28, 0, 28, 3, 25, 3, 22); b.Limb(1, 17, .8, 9, 17, .8, Fire); if (q == 5) { b.Dot(3, 13, Ye, 2, 2); b.Dot(8, 11, Wh); b.Dot(0, 12, Ye); b.Dot(10, 14, 0xFFFF9A3C, 2); }
        b.Limb(18, 25, 2.2, 17, 27, 1.8, Dark); b.Limb(25, 25, 2.2, 25, 27, 1.8, Dark); b.Ell(21.5, 20, 7, 6.6, Cloth_); b.Poly(Wood, .1, 16, 17, 24, 17, 25, 26, 16, 26); b.Ell(20, 9, 7, 6.4, [0xFFFFE0B8, 0xFFF0B888, 0xFFC08058, 0xFF805038]); b.Poly([0xFFFFB070, 0xFFE07030, 0xFFA84420, 0xFF6E2A1A], .1, 12, 11, 27, 10, 26, 18, 19, 23, 13, 18); b.Dot(15, 8, K, 2, 2); b.Dot(20, 8, K, 2, 2); b.Ell(16.5, 11.5, 1.8, 1.5, [0xFFFFD0A0, 0xFFF0A880, 0xFFC08058, 0xFF805038]); b.Poly(Iron, .2, 12, 6, 14, 0, 25, -1, 28, 7); b.Limb(12, 6, 1, 28, 6.5, 1, Gold);
        double hx = 13 - a * 1, hy = 16 - a * 11, tx = 5 + a * 3, ty = 15 - a * 16; b.Limb(19, 18, 2, hx, hy, 1.9, Cloth_); b.Limb(hx, hy, .9, tx, ty, .9, Wood); b.Limb(tx - 2, ty + (a > .3 ? 2 : -1), 2, tx + 1, ty + (a > .3 ? -1 : -1), 2, Steel);
    }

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
