using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Ein getragenes Teil, wie man es am Helden sieht: Farben des Materials, Form und Seltenheit</summary>
sealed record Part(uint[] R, int Shape, int Rarity)
{
    /// <summary>Farben der Seltenheit für Steine und Zierrat</summary>
    public readonly uint[] Gem = [Sprites.Mix(Data.RarityColor[Rarity], 0xFFFFFFFF, .6), Data.RarityColor[Rarity], Sprites.Mix(Data.RarityColor[Rarity], 0xFF140C20, .35), Sprites.Mix(Data.RarityColor[Rarity], 0xFF140C20, .65)];
}

/// <summary>Alles, was ein Held sichtbar trägt, als kleiner Schlüssel. Gleiche Schlüssel ergeben gleiche Bilder.</summary>
/// <param name="Mat">Material der Waffe</param>
/// <param name="Aura">Leuchtfarbe seltener Waffen oder 0</param>
/// <param name="Form">Form der Waffe</param>
/// <param name="Worn">Die übrigen sechs Teile, je neun Bit</param>
readonly record struct Kit(int Mat, uint Aura, int Form, ulong Worn)
{
    public static Kit Of(Save s, HeroSave h)
    {
        var w = h.Gear[0]; ulong u = 0; if (s.Set.ShowGear) for (int i = 1; i < 7; i++) if (h.Gear[i] is { } g) u |= (ulong)(1 + (Math.Clamp(g.Mat, 0, 11) * 4 + g.Shape % 4) * 10 + Math.Clamp(g.Rarity, 0, 9)) << (i - 1) * 9;
        return new(w?.Mat ?? 1, w is { Rarity: >= 3 } ? Data.RarityColor[w.Rarity] : 0, w?.Shape % 3 ?? 0, u);
    }
    public Part? this[Slot s] { get { int v = (int)(Worn >> ((int)s - 1) * 9 & 511); if (v == 0) return null; v--; var m = Data.MatRamp(v / 40); return new([m[0], Sprites.Mix(m[0], m[1], .55), Sprites.Mix(m[1], m[2], .35), m[2]], v / 10 % 4, v % 10); } }
}

static class Wear
{
    static readonly Dictionary<(int, int, int, Kit), Sprite> Made = new(); static readonly Dictionary<(Sprite, int, int, int, int), Sprite> Cuts = new();
    public static int Count => Made.Count;
    /// <summary>Figur mit ihrer Ausrüstung. Alte Bilder werden vergessen, sonst wächst der Speicher mit jedem neuen Teil.</summary>
    public static Sprite Hero(int cls, int frame, int skin, Kit kit)
    {
        if (Made.TryGetValue((cls, frame, skin, kit), out var s)) return s; if (Made.Count > 1500) { Made.Clear(); Cuts.Clear(); }
        return Made[(cls, frame, skin, kit)] = new Sprite { W = Chibi.W, H = Chibi.H, GW = Chibi.W, Flat = true, Make = k => Sprites.Zoom(Chibi.Draw(cls, frame, skin, kit), Chibi.W, Chibi.H, k) };
    }
    public static Sprite Hero(Save s, int cls, int frame, int? skin = null) { var h = s.Heroes[cls]; return Hero(cls, frame, skin ?? h.Look, Kit.Of(s, h)); }
    public static Sprite Cut(Sprite s, int x, int y, int w, int h) => Cuts.TryGetValue((s, x, y, w, h), out var c) ? c : Cuts[(s, x, y, w, h)] = Sprites.Cut(s, x, y, w, h);
    /// <summary>Kopf eines Helden mit seinem Helm</summary>
    public static Sprite Face(Save s, int cls, int? skin = null) => Cut(Hero(s, cls, 0, skin), Chibi.FaceX, Chibi.FaceTop(cls, skin ?? s.Heroes[cls].Look), 17, 15);

    // ---------- Zeichnen, aufgerufen von Chibi ----------
    /// <summary>Rüstung über dem Rumpf. plate = der Held trägt ohnehin Metall</summary>
    public static void Vest(Brush4 b, Part p, bool plate, bool robe, double cx, double sy, double wx, double hip)
    {
        var r = p.R; uint k = Brush4.K; int rar = p.Rarity;
        switch (p.Shape)
        {
            case 0: b.Poly(r, .15, cx - 4.6, sy, cx + 4.6, sy, cx + 4.2, sy + 4.4, wx + 3, hip - .6, wx - 3, hip - .6, cx - 4.2, sy + 4.4); b.Dot(cx, sy + 1, r[3], 1, 6); b.Dot(cx - 3, sy + 1, r[0], 2); b.Dot(cx - 3, sy + 5, r[3], 7); break;
            case 1: for (int y = 0; y < 8; y++) for (int x = -4; x <= 4; x++) if (Math.Abs(x) < 5 - y / 4) b.Dot(cx + x + (wx - cx) * y / 8, sy + y, (x + y & 1) == 0 ? r[1] : r[3]); b.Dot(cx - 4, sy, r[0], 9); break;
            case 2: b.Poly(r, .1, cx - 5, sy - .6, cx + 5, sy - .6, cx + 2.6, sy + 2.4, cx, sy + 7, cx - 2.6, sy + 2.4); b.Dot(cx - 3, sy, r[0], 6); if (robe) { b.Dot(wx - 2, hip + 2, r[1], 4, 6); b.Dot(wx - 2, hip + 2, r[0], 1, 6); b.Dot(wx + 2, hip + 2, r[3], 1, 6); } break;
            default: b.Poly(r, .25, cx - 5, sy + .2, cx - 1, sy - .4, cx, sy + .6, cx + 1, sy - .4, cx + 5, sy + .2, cx + 4, sy + 4.4, cx, sy + 5.6, cx - 4, sy + 4.4); b.Dot(cx - 3, sy + 1, r[0], 2); b.Dot(cx + 2, sy + 1, r[0], 2); b.Dot(cx - 2, sy + 6, r[2], 5); break;
        }
        if (rar > 0) { b.Dot(cx - 1, sy + 2, k, 4, 4); b.Dot(cx, sy + 2, p.Gem[1], 2, 3); b.Dot(cx, sy + 2, p.Gem[0]); }
        if (rar >= 2) { b.Dot(cx - 4, sy + 7, p.Gem[2], 9); }
    }
    /// <summary>Schulterstücke: mit der Seltenheit größer, später mit Dornen und Steinen</summary>
    public static void Pads(Brush4 b, Part p, double cx, double sy)
    {
        var r = p.R; double z = 3 + Math.Min(p.Rarity, 5) * .18; if (p.Rarity >= 4) { b.Poly(r, .3, cx - 9, sy, cx - 11, sy - 5 - p.Rarity * .2, cx - 5.6, sy - 1.6); b.Poly(r, .1, cx + 5.6, sy - 1.6, cx + 11, sy - 4.6 - p.Rarity * .2, cx + 9, sy); }
        b.Ell(cx - 6.6, sy + .5, z + .3, z - .3, r); b.Ell(cx + 6.4, sy + .5, z, z - .3, r); uint t = p.Rarity > 0 ? p.Gem[1] : r[0]; b.Dot(cx - 9, sy + 2, t, 5); b.Dot(cx + 4, sy + 2, t, 5); if (p.Rarity >= 3) { b.Dot(cx - 7, sy - 1, p.Gem[0], 2, 2); b.Dot(cx + 6, sy - 1, p.Gem[0], 2, 2); }
    }
    /// <summary>Kopfschmuck über Hut, Kapuze oder Haar. metal = der Kopf ist schon ein Helm in der Farbe des Teils, hat = breite Krempe</summary>
    public static void Hat(Brush4 b, Part p, bool metal, bool hat, double x, double y)
    {
        var r = p.R; if (!metal)
        {
            if (p.Shape == 2) b.Poly(r, .2, x - 4.8, y - 2.4, x - 5.6, y - 7.4, x - 2.8, y - 5, x + .2, y - 8.4, x + 2.8, y - 5, x + 5.6, y - 7.4, x + 5.2, y - 2.4);
            else if (!hat && p.Shape == 0) { b.Poly(r, .15, x - 5.6, y - 1.6, x - 5.2, y - 4.6, x - 2.6, y - 6.8, x + 2.4, y - 6.8, x + 5, y - 4.4, x + 5.4, y - 1.8); b.Dot(x + 2, y - 7, r[0], 1, 5); b.Dot(x + 3, y - 2, r[2], 1, 3); }
            else if (!hat && p.Shape == 3) { b.Poly(r, .15, x - 5.4, y - 1.4, x - 4.8, y - 4.8, x + 4.8, y - 4.8, x + 6.4, y - 1.4); b.Ell(x - 4, y - .6, 1.9, 1.9, r); }
            else if (!hat) b.Curve(r, x + 4.6, y - 3.2, 1.2, x - 2, y - 3.6, 1.4, x - 5.4, y - .4, 1.4, x - 5, y + 3.6, 1.1);
            b.Limb(x - 4.6, y - 2.8, .9, x + 5, y - 2.8, .9, r, hat); 
        }
        if (p.Rarity >= 5) { b.Poly(r, .3, x - 4.6, y - 2, x - 10, y - 8, x - 8, y - 3.6, x - 9.4, y - 3.2, x - 5, y + .4); b.Dot(x - 8, y - 6, p.Gem[0], 1, 2); }
        if (p.Rarity > 0) { double gy = y - 4; b.Dot(x + 1, gy - 1, Brush4.K, 4, 4); b.Dot(x + 2, gy, p.Gem[1], 2, 2); b.Dot(x + 2, gy, p.Gem[0]); }
    }
    /// <summary>Stulpe am Unterarm und Handschuh</summary>
    public static void Glove(Brush4 b, Part p, double ex, double ey, double hx, double hy, bool front)
    {
        double q = .62, x = ex + (hx - ex) * q, y = ey + (hy - ey) * q; var r = front ? p.R : [p.R[1], p.R[2], p.R[3], p.R[3]]; b.Limb(x, y, p.Shape >= 2 ? 2.5 : 2.1, hx, hy, 1.9, r); if (p.Rarity > 0 && front) b.Dot(x - 1, y - 1, p.Gem[1], 2, 1); if (p.Rarity >= 4 && front) b.Dot(hx, hy - 1, p.Gem[0]);
    }
    /// <summary>Stiefel mit Schaft. Beinschienen reichen bis zum Knie</summary>
    public static void Boot(Brush4 b, Part p, double kx, double ky, double fx, double fy, bool rear)
    {
        var r = rear ? [p.R[2], p.R[2], p.R[3], p.R[3]] : p.R; double q = p.Shape == 2 ? .1 : p.Shape == 1 ? .75 : .42; if (p.Shape != 1) b.Limb(kx + (fx - kx) * q, ky + (fy - 1 - ky) * q, 2.2, fx, fy - 1, 1.9, r);
        b.Limb(fx - .4, fy, 1.7, fx + 2.3, fy + .3, 1.5, r); if (!rear && p.Rarity > 0) b.Dot(fx - 1, fy - 3, p.Gem[1], 3); if (!rear && p.Rarity >= 5) b.Poly(r, .3, fx - 2, fy - 2, fx - 5, fy - 5, fx - 1, fy - 4);
    }
    public static void Chain(Brush4 b, Part p, double cx, double sy)
    {
        uint g = p.R[1]; b.Dot(cx - 3, sy, g); b.Dot(cx - 2, sy + 1, g); b.Dot(cx + 3, sy, g); b.Dot(cx + 2, sy + 1, g); b.Dot(cx - 1, sy + 2, Brush4.K, 4, 4); b.Dot(cx, sy + 2, p.Gem[0], 2, 1); b.Dot(cx, sy + 3, p.Gem[1], 2, 2);
    }
}
