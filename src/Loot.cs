using System;
using static Leistenhelden.Bosses;

namespace Leistenhelden;

/// <summary>Ausrüstung, Edelsteine und Truhen, von Hand gesetzt. Jede Grundform hat ihr eigenes Bild, die Seltenheit bestimmt Steine, Zierrat und Leuchtrand.</summary>
static class Loot
{
    public const int N = 24; const uint K = Brush4.K, Wh = 0xFFFFFFFF;
    static uint[] Flat(uint c) => [c, c, c, c];
    static uint[] Tone(uint c) => [Sprites.Mix(c, Wh, .55), c, Sprites.Mix(c, 0xFF1A1030, .35), Sprites.Mix(c, 0xFF1A1030, .62)];
    static readonly uint[] Grip = [0xFFA8745A, 0xFF7A4A3C, 0xFF50302C, 0xFF301E20], Cloth = [0xFFC87A6A, 0xFF96484C, 0xFF642E3A, 0xFF401C2A];
    /// <summary>0 schlicht, 1 mit Stein (ab Selten), 2 vergoldet mit Leuchtrand (ab Legendär), 3 doppelter Leuchtrand mit Funken (ab Uralt)</summary>
    public static int Tier(int rarity) => rarity >= 6 ? 3 : rarity >= 4 ? 2 : rarity >= 2 ? 1 : 0;

    // Schräge Achse für Waffen: u entlang von links unten nach rechts oben, v quer dazu nach rechts unten
    static (double X, double Y) P(double u, double v) => (3 + (u + v) * .7071, 21 - (u - v) * .7071);
    static void Bar(Brush4 b, uint[] r, double u0, double u1, double w, double v = 0, double v1 = double.NaN) { var a = P(u0, v); var e = P(u1, double.IsNaN(v1) ? v : v1); b.Limb(a.X, a.Y, w, e.X, e.Y, w, r); }
    static void Shape(Brush4 b, uint[] r, double tilt, params double[] uv) { var p = new double[uv.Length]; for (int i = 0; i < uv.Length; i += 2) { var q = P(uv[i], uv[i + 1]); p[i] = q.X; p[i + 1] = q.Y; } b.Poly(r, tilt, p); }
    static void Arc(Brush4 b, uint[] r, params double[] uvr) { var p = new double[uvr.Length]; for (int i = 0; i < uvr.Length; i += 3) { var q = P(uvr[i], uvr[i + 1]); p[i] = q.X; p[i + 1] = q.Y; p[i + 2] = uvr[i + 2]; } b.Curve(r, p); }
    static void Orb(Brush4 b, uint[] r, double u, double v, double s) { var q = P(u, v); b.Ell(q.X, q.Y, s, s, r); if (s > 1.4) b.Dot(q.X - s * .5, q.Y - s * .6, Wh); }
    /// <summary>Gerade Klinge mit heller und dunkler Schneide</summary>
    static void Blade(Brush4 b, uint[] m, double u0, double u1, double tip, double w)
    {
        Shape(b, Flat(m[2]), 0, u0, -w, u1, -w, tip, 0, u1, w, u0, w); b.NoLine = true; Shape(b, Flat(m[0]), 0, u0, -w, u1, -w, tip, 0, u0, 0); Shape(b, Flat(m[1]), 0, u0, -.6, u1, -.6, u1 + .5, .5, u0, .5); b.NoLine = false;
    }

    /// <param name="kind">0-8 Waffe je Klasse, 9 Kopf, 10 Rumpf, 11 Hände, 12 Füße, 13 Ring, 14 Amulett</param>
    /// <param name="frame">0 ruhig, 1-7 wandernder Glanz</param>
    public static uint[] Draw(int kind, int shape, uint[] mat, int rarity, int frame)
    {
        var b = new Brush4(N, N); int t = Tier(rarity); uint rc = Data.RarityColor[rarity]; uint[] m = [mat[0], mat[1], mat[2], Sprites.Mix(mat[2], 0xFF1A1030, .5)], g = t > 0 ? Tone(rc) : kind >= 13 ? Tone(0xFF7DE8F2) : m, z = t >= 2 ? Gold : t == 1 ? Steel : [m[1], m[2], m[2], m[3]];
        switch (kind)
        {
            case 0: Sword(b, m, g, z, shape, t); break; case 1: Bow(b, m, g, z, shape, t); break; case 2: Staff(b, m, g, z, shape, t, rc); break; case 3: Mace(b, m, g, z, shape, t); break; case 4: Dagger(b, m, g, z, shape, t); break;
            case 5: Axe(b, m, g, z, shape, t); break; case 6: Scythe(b, m, g, z, shape, t); break; case 7: Tool(b, m, g, z, shape, t); break; case 8: Root(b, m, g, z, shape, t); break; case 9: Head(b, m, g, z, shape, t); break;
            case 10: Chest(b, m, g, z, shape, t); break; case 11: Hands(b, m, g, z, shape, t); break; case 12: Feet(b, m, g, z, shape, t); break; case 13: Ring(b, m, g, z, shape, t); break; default: Neck(b, m, g, z, shape, t); break;
        }
        var o = b.Px; if (frame > 0) for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int d = x + y - frame * 7 + 6; if (d is >= 0 and < 5 && o[y * N + x] != 0 && o[y * N + x] != K) o[y * N + x] = Sprites.Mix(o[y * N + x], Wh, d is 1 or 2 ? .85 : d == 3 ? .5 : .3); }
        if (rarity == 3) Halo(o, Sprites.Mix(rc, 0xFF17101F, .35)); if (t >= 2) Halo(o, Sprites.Mix(rc, 0xFF17101F, .12)); if (t == 3) { Halo(o, Sprites.Mix(rc, 0xFF17101F, .6)); foreach (var (x, y, k) in new[] { (3, 4, 0), (20, 19, 3), (20, 9, 5), (4, 13, 6) }) if ((frame + k) % 8 < 3) { int i = y * N + x; if (o[i] != 0 && o[i] != K && (o[i - 1] != 0 && o[i + 1] != 0)) continue; o[i] = Wh; o[i - 1] = o[i + 1] = o[i - N] = o[i + N] = rc; } }
        return o;
    }
    static void Halo(uint[] o, uint c) { var s = (uint[])o.Clone(); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int i = y * N + x; if (s[i] == 0 && (x > 0 && s[i - 1] != 0 || x < N - 1 && s[i + 1] != 0 || y > 0 && s[i - N] != 0 || y < N - 1 && s[i + N] != 0)) o[i] = c; } }

    static void Sword(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        Bar(b, Grip, 1.5, 6, 1.2);
        if (s == 2) { Arc(b, m, 7, 0, 1.9, 12, 1.6, 2.2, 17, 1.6, 2.2, 21, -.6, 1.5, 23, -2.6, .6); b.NoLine = true; Arc(b, Flat(m[0]), 8, -.9, .6, 12, .4, .7, 17, .2, .7, 20.5, -1.6, .5); b.NoLine = false; } else if (s == 1) Blade(b, m, 7, 21.5, 24.8, 1.5); else Blade(b, m, 7, 19.5, 23.4, 2.3);
        if (t >= 2) { Arc(b, z, 6.4, 0, 1.2, 6, -3.6, 1, 8.4, -5.8, .6); Arc(b, z, 6.4, 0, 1.2, 6, 3.6, 1, 8.4, 5.8, .6); } else Arc(b, z, s == 1 ? 8 : 7, -4.6, 1, 6.8, 0, 1.3, s == 1 ? 8 : 7, 4.6, 1); Orb(b, t > 0 ? g : z, 7, 0, t > 0 ? 1.9 : 1.3); Orb(b, z, 1.3, 0, 1.4);
        if (t >= 3) for (int i = 0; i < 3; i++) { var q = P(11 + i * 3, 0); b.Dot(q.X, q.Y, g[0]); }
    }
    static void Bow(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        double e = s == 1 ? 10.5 : 9, q = s == 1 ? 17 : 16, u0 = s == 1 ? 8 : 9; var a = P(u0, -e); var c = P(u0, e); int n = 24; for (int i = 0; i <= n; i++) b.Dot(a.X + (c.X - a.X) * i / n, a.Y + (c.Y - a.Y) * i / n, 0xFFD8D4E4);
        Bar(b, Wood, 5, 20, .4); Shape(b, Steel, .3, 19.5, -1.6, 23.5, 0, 19.5, 1.6); Shape(b, t > 0 ? g : Red, .3, 4, 0, 2.5, -1.6, 5.5, -1.4, 7, 0, 5.5, 1.4, 2.5, 1.6);
        if (s == 2) Arc(b, m, u0 + 3.4, -e - 1.4, .7, u0, -e + .4, 1, u0 + 3.5, -5.5, 1.3, q, -1.5, 1.4, q, 1.5, 1.4, u0 + 3.5, 5.5, 1.3, u0, e - .4, 1, u0 + 3.4, e + 1.4, .7); else Arc(b, m, u0, -e, .7, u0 + 4.6, -e * .66, 1.1, q - .4, -2, 1.4, q - .4, 2, 1.4, u0 + 4.6, e * .66, 1.1, u0, e, .7);
        Arc(b, t > 0 ? z : Grip, q - .2, -1.6, 1.5, q - .2, 1.6, 1.5); if (t > 0) Orb(b, g, q, 0, 1.6); if (t >= 2) { Orb(b, g, u0 + .3, -e + .2, 1.2); Orb(b, g, u0 + .3, e - .2, 1.2); Shape(b, z, .3, 14.5, -4.4, 18.5, -6, 15.6, -2.6); Shape(b, z, 0, 14.5, 4.4, 18.5, 6, 15.6, 2.6); }
    }
    static void Staff(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t, uint rc)
    {
        uint[] o = t > 0 ? g : Tone(0xFF7DE8F2); if (s == 1) { Bar(b, z, 3, 13, 1.3); Orb(b, z, 3, 0, 1.8); Orb(b, z, 9, 0, 1.6); Shape(b, m, .2, 13, -2, 19, -5.5, 17, -1.5, 22, 0, 17, 1.5, 19, 5.5, 13, 2); Orb(b, o, 16.5, 0, 2.4); }
        else if (s == 2) { Bar(b, m, 1, 15, 1.2); Arc(b, z, 14, 0, 1.2, 16, -4, 1.1, 20.5, -3.8, .8); Arc(b, z, 14, 0, 1.2, 16, 4, 1.1, 20.5, 3.8, .8); Shape(b, o, .2, 15.5, 0, 19, -2.4, 24, 0, 19, 2.4); for (int i = 0; i < 4; i++) { var q = P(3 + i * 3, 0); b.Dot(q.X, q.Y, o[0]); } }
        else { Bar(b, Wood, 1, 15, 1.3); Arc(b, m, 14, 1, 1.4, 16, 4.6, 1.3, 20, 4.4, 1.2, 22.5, 1.5, .8); Arc(b, m, 14, -1, 1.4, 16, -4.4, 1.2, 19, -4.4, .9); Orb(b, o, 18.6, 0, 3); }
        if (t >= 2 && s != 1) { Shape(b, z, .3, 11, -1, 16, -6.5, 14, -1); Shape(b, z, 0, 11, 1, 16, 6.5, 14, 1); } if (t >= 1) Bar(b, z, 11, 12.5, 1.6);
    }
    static void Mace(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        Bar(b, s == 2 ? z : Wood, 1.5, 14, 1.3); Orb(b, z, 1.5, 0, 1.6); if (s == 0) { for (int i = 0; i < 8; i++) { double a = i * Math.Tau / 8; Shape(b, t >= 2 ? Gold : Steel, .2, 17 + Math.Cos(a + .5) * 4, Math.Sin(a + .5) * 4, 17 + Math.Cos(a) * 7, Math.Sin(a) * 7, 17 + Math.Cos(a - .5) * 4, Math.Sin(a - .5) * 4); } Orb(b, m, 17, 0, 4.4); if (t > 0) Orb(b, g, 17, 0, 2); }
        else if (s == 1) { Shape(b, m, .1, 13, -7, 20.5, -7, 20.5, 7, 13, 7); Shape(b, z, .2, 12.5, -7.5, 21, -7.5, 21, -5.2, 12.5, -5.2); Shape(b, z, -.1, 12.5, 5.2, 21, 5.2, 21, 7.5, 12.5, 7.5); Orb(b, t > 0 ? g : z, 16.8, 0, 2.1); if (t >= 2) Shape(b, z, .3, 20.5, -2.5, 24, 0, 20.5, 2.5); }
        else { Shape(b, m, .1, 13, -1.5, 13, 1.5, 24, 1.5, 24, -1.5); Shape(b, m, .1, 16, -5.5, 19.5, -5.5, 19.5, 5.5, 16, 5.5); Orb(b, t > 0 ? g : Tone(0xFFFFE27A), 17.8, 0, 2.5); if (t >= 2) { Arc(b, z, 13, 0, .8, 14, -5, .8, 17.5, -7.4, .7); Arc(b, z, 13, 0, .8, 14, 5, .8, 17.5, 7.4, .7); } }
        Bar(b, Cloth, 4, 7, 1.5);
    }
    static void Dagger(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        Bar(b, Grip, 3, 9, 1.4); if (s == 0) Blade(b, m, 9.5, 16.5, 21, 2.9); else if (s == 1) Blade(b, m, 9.5, 19, 24, 1.4); else { Arc(b, m, 9.5, 0, 2.2, 13, 2, 2.2, 17, 1.4, 1.9, 20, -2, 1.3, 20.5, -4.6, .6); b.NoLine = true; Arc(b, Flat(m[0]), 10, -.8, .6, 13, .8, .7, 16.5, .2, .6, 19, -2.4, .4); b.NoLine = false; }
        if (t >= 2) { Arc(b, z, 9.5, 0, 1.2, 9, -4, 1.1, 12, -5.4, .7); Arc(b, z, 9.5, 0, 1.2, 9, 4, 1.1, 12, 5.4, .7); } else Arc(b, z, 9.3, -3.4, 1.1, 9.3, 3.4, 1.1); if (t > 0) Orb(b, g, 9.3, 0, 1.8); Orb(b, t >= 2 ? g : z, 2.8, 0, 1.7); if (s == 0) { var q = P(14, 0); b.Dot(q.X, q.Y, m[3]); }
    }
    static void Axe(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        Bar(b, Wood, 1.5, 21, 1.3); Bar(b, Grip, 3, 7, 1.5); Orb(b, z, 1.5, 0, 1.5); void Side(double d, double w) { Shape(b, m, d < 0 ? .35 : -.05, 14, d, 11, d * w * .8, 15, d * w * 1.08, 19.5, d * w, 22, d * w * .72, 19, d); b.NoLine = true; Shape(b, Flat(Sprites.Mix(m[0], Wh, .4)), 0, 11.2, d * w * .82, 15, d * w * 1.06, 19.5, d * w * .98, 21.6, d * w * .72, 19.3, d * w * .84, 15, d * w * .9); b.NoLine = false; }
        if (s == 1) { Side(-1.2, 6); Side(1.2, 6); } else if (s == 0) { Side(-1.2, 7); Shape(b, z, .1, 15, 1, 18, 1, 17, 4.5); } else { Side(-1.2, 7.6); Shape(b, m, .2, 13, 1, 19, 1, 18.5, 3, 12.5, 7); Shape(b, z, .3, 20, -1.4, 25, 0, 20, 1.4); }
        Bar(b, z, 15, 18.5, 1.8); if (t > 0) Orb(b, g, 16.8, 0, 1.9); if (t >= 2 && s != 2) Shape(b, z, .3, 21, -1.4, 24.6, 0, 21, 1.4);
    }
    static void Scythe(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        if (s == 1) { Bar(b, Grip, 1.5, 8, 1.4); Arc(b, m, 8, 0, 1.6, 12, 4.5, 2, 17.5, 4.6, 2.2, 21, .5, 1.8, 19.5, -4.5, 1.2, 16, -6.4, .5); b.NoLine = true; Arc(b, Flat(m[0]), 12.4, 3, .6, 17, 3, .6, 19, .3, .6, 18, -3.8, .5); b.NoLine = false; Bar(b, z, 7.5, 8.5, 1.9); }
        else { b.Limb(5, 21, 1.2, s == 2 ? 15 : 17, 4, 1.2, Wood); if (s == 0) b.Limb(9, 14, 1, 12.5, 15.5, 1, Wood); double x = s == 2 ? 15 : 17; b.Curve(m, x + 2, 4, 1.9, x - 4, 3.4, 2, x - 9, 6, 1.6, x - 12.5, 11, .6); b.NoLine = true; b.Curve(Flat(m[0]), x, 5.2, .6, x - 4.5, 4.8, .6, x - 9, 7.2, .5); b.NoLine = false; if (s == 2) { b.Poly(m, .1, x + 1, 2, x + 6, 5, x + 1.5, 7); b.Limb(6.5, 18.5, 1.6, 8, 16, 1.6, Cloth); } b.Limb(x - .6, 6, 1.7, x, 3.6, 1.7, z); }
        var q = s == 1 ? P(8, 0) : (s == 2 ? 15 : 17, 4); if (t > 0) b.Ell(q.X, q.Y, 1.9, 1.9, g); if (t >= 2) { if (s == 1) { Shape(b, z, .2, 7, -1.5, 11, -4.5, 9, -1); Orb(b, g, 1.5, 0, 1.6); } else { b.Poly(z, .3, q.X - 1, q.Y - 2, q.X + 1, 0.5, q.X + 2, q.Y - 1); b.Ell(5, 21, 1.6, 1.6, g); } }
    }
    static void Tool(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        if (s == 0) { Bar(b, m, 4, 17, 1.7); Orb(b, m, 18.5, 0, 4.6); var q = P(22, 0); b.Cut(q.X, q.Y, 2.9); Orb(b, m, 3.5, 0, 2.8); Orb(b, Dark, 3.5, 0, 1.2); b.NoLine = true; Bar(b, Flat(m[3]), 7, 14, .5); b.NoLine = false; if (t > 0) Orb(b, g, 15.5, 0, 1.7); if (t >= 2) { Bar(b, z, 7, 8.2, 2.2); Bar(b, z, 11.4, 12.6, 2.2); } }
        else if (s == 1) { Bar(b, Red, 1.5, 8, 1.8); Bar(b, m, 8.5, 16, 1.3); Orb(b, m, 18.5, 0, 4); Orb(b, t > 0 ? g : Steel, 18.5, 0, 2.2); Bar(b, z, 8, 9, 2); Orb(b, Snow, 12.5, 0, 2.4); var q = P(12.5, 0); b.Dot(q.X, q.Y - 1, Red[1], 1, 2); if (t >= 2) for (int i = 0; i < 5; i++) { double a = -1.6 + i * .8; Orb(b, z, 18.5 + Math.Cos(a) * 4.6, Math.Sin(a) * 4.6, .9); } }
        else { Arc(b, Red, 1.5, -5, 1.4, 6, -4.4, 1.7, 12, 0, 1.7); Arc(b, Red, 1.5, 5, 1.4, 6, 4.4, 1.7, 12, 0, 1.7); Arc(b, m, 12, 0, 2, 16, -3.4, 2, 22, -1.6, 1.1); Arc(b, m, 12, 0, 2, 16, 3.4, 2, 22, 1.6, 1.1); Orb(b, t > 0 ? g : z, 12.5, 0, 2.1); if (t >= 2) { Bar(b, z, 6.5, 7.5, 1.9, -4, -3.4); Bar(b, z, 6.5, 7.5, 1.9, 4, 3.4); } }
    }
    static void Root(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        uint[] wd = [m[0], m[1], m[2], m[3]], o = t > 0 ? g : Leaf; if (s == 0) { Arc(b, wd, 1.5, 0, 1.3, 6, 1, 1.4, 11, -.8, 1.5, 15, 0, 1.6); Arc(b, wd, 14, 0, 1.5, 17, -4.5, 1.3, 22, -3.5, .8); Arc(b, wd, 14, 0, 1.5, 17, 4.5, 1.3, 22, 3.5, .8); Arc(b, wd, 9, 0, .9, 10.5, -4, .7); Orb(b, o, 18.5, 0, 2.5); }
        else if (s == 1) { Bar(b, wd, 1.5, 16, 1.3); for (int i = 0; i < 3; i++) Arc(b, Leaf, 3 + i * 4.4, -1.8, .7, 5 + i * 4.4, 1.8, .7); Arc(b, wd, 15, 0, 1.5, 18, 4, 1.4, 22, 1.5, 1.2, 20.5, -2.5, 1, 18, -1, .8); Arc(b, Leaf, 15, 0, .8, 15, -5, .7); Orb(b, t > 0 ? g : Tone(0xFFFF6FC8), 15.5, -5.5, 2); }
        else { Bar(b, wd, 1.5, 17, 1.7); foreach (var (u, v) in new[] { (15.0, -4.0), (15, 4), (20, -3.5), (20, 3.5), (22, 0) }) Orb(b, Leaf, u, v, 2.7); Orb(b, Leaf, 18, 0, 3.4); Orb(b, t > 0 ? g : Wood, 18, 0, 1.9); Orb(b, t > 0 ? g : Wood, 14, 5, 1.3); }
        if (t >= 1) Bar(b, z, 11, 12.3, 1.8); if (t >= 2) { Bar(b, z, 5, 6, 1.8); Shape(b, z, .3, 11, -1, 14, -6.5, 13, -1); Shape(b, z, 0, 11, 1, 14, 6.5, 13, 1); }
    }

    static void Head(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        if (t >= 2 && s != 2) { b.Poly(z, .3, 5, 10, 1.5, 2, 9, 7); b.Poly(z, 0, 19, 10, 22.5, 2, 15, 7); }
        if (s == 0) { b.Ell(12, 11, 8, 8, m); b.Poly(m, 0, 4, 11, 20, 11, 19, 20, 14.5, 20, 14, 15, 10, 15, 9.5, 20, 5, 20); b.Dot(6, 13, K, 12, 2); b.Limb(5, 11, 1, 19, 11, 1, z); b.Limb(12, 12, 1, 12, 17, 1, z); }
        else if (s == 1) { b.Ell(12, 12, 8.5, 9, m); b.Poly(m, 0, 3.5, 12, 20.5, 12, 21, 21, 3, 21); b.Ell(12, 14, 5, 6, Dark); b.Poly(Dark, 0, 7, 14, 17, 14, 17, 21, 7, 21); b.Curve(z, 6.6, 19, .8, 7, 12, .9, 12, 7.6, .9, 17, 12, .9, 17.4, 19, .8); for (int i = 0; i < 3; i++) { b.Dot(4, 15 + i * 2, m[3], 2); b.Dot(19, 15 + i * 2, m[3], 2); } }
        else if (s == 2) { b.Ell(12, 17, 9, 3.4, Dark); b.Poly(m, .1, 3, 18, 2, 5, 7, 11, 12, 2.5, 17, 11, 22, 5, 21, 18); b.Limb(3.5, 18, 1.6, 20.5, 18, 1.6, m); b.Dot(5, 17, m[3], 14); foreach (var (x, y) in new[] { (2.5, 5.0), (12, 3), (21.5, 5) }) b.Ell(x, y, 1.4, 1.4, t > 0 ? g : z); b.Ell(6.5, 17.5, 1.1, 1.1, t > 1 ? Red : z); b.Ell(17.5, 17.5, 1.1, 1.1, t > 1 ? Red : z); }
        else { b.Curve(t > 0 ? g : Red, 12, 4, 1.8, 7, 2.6, 1.6, 3.5, 6, 1); b.Ell(12, 11.5, 8, 8.5, m); b.Poly(m, .05, 5, 11, 20, 11, 21, 16, 14, 21, 6, 20); b.Poly(Dark, -.4, 7, 11, 20, 11, 20, 13.5, 7, 13.5); for (int i = 0; i < 4; i++) b.Dot(10 + i * 2, 16, K, 1, 2); b.Limb(6, 9.5, .9, 19, 9.5, .9, z); b.Ell(6.5, 12, 1.4, 1.4, z); }
        if (s != 1) b.Dot(8, 5 + (s == 2 ? 4 : 0), m[0], 3); if (t > 0) { double y = s == 2 ? 13 : s == 1 ? 7 : s == 0 ? 9.5 : 8; b.Ell(12, y, 2.2, 2.4, g); b.Dot(11, y - 1, Wh); }
    }
    static void Chest(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        if (s == 2) { b.Poly(m, .1, 7, 4, 17, 4, 21, 13, 18, 14.5, 16, 11, 19, 21.5, 5, 21.5, 8, 11, 6, 14.5, 3, 13); b.Poly(z, 0, 10.5, 4, 13.5, 4, 14, 21.5, 10, 21.5); b.Curve(z, 7, 4, 1.2, 12, 7, 1.2, 17, 4, 1.2); b.Limb(8, 13, .9, 16, 13, .9, Grip); for (int i = 0; i < 3; i++) { b.Dot(8 - i, 16 + i * 2, m[3], 1, 2); b.Dot(16 + i, 16 + i * 2, m[3], 1, 2); } }
        else
        {
            b.Poly(m, .05, 6, 5, 18, 5, 19, 12, 17, 20.5, 7, 20.5, 5, 12); b.Ell(12, 4, 4, 2.2, Dark); if (s == 1) { for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) { b.Dot(7 + x * 2 + y % 2, 8 + y * 2, m[3]); b.Dot(7 + x * 2 + y % 2, 7 + y * 2, m[0]); } b.Limb(4.5, 7, 2.4, 3.5, 11, 2, m); b.Limb(19.5, 7, 2.4, 20.5, 11, 2, m); b.Limb(6.5, 17.5, 1, 17.5, 17.5, 1, Grip); b.Ell(12, 17.5, 1.5, 1.5, z); }
            else { b.Dot(12, 7, m[3], 1, 8); b.Dot(8, 13, m[3], 3); b.Dot(14, 13, m[3], 3); b.Dot(8, 16, m[3], 8); b.Dot(7, 8, m[0], 3, 2); b.Dot(14, 8, m[0], 2); double r = s == 3 ? 4 : 3.2; b.Ell(4.8, 7, r, r - .4, m); b.Ell(19.2, 7, r, r - .4, m); if (s == 3) { b.Curve(z, 2, 9, .8, 5, 6.5, .8, 8, 7, .8); b.Curve(z, 16, 7, .8, 19, 6.5, .8, 22, 9, .8); } b.Limb(7, 18.5, 1.2, 17, 18.5, 1.2, z); }
        }
        if (t >= 2) { b.Poly(z, .3, 7, 6, 2, 0.8, 3, 7); b.Poly(z, 0, 17, 6, 22, 0.8, 21, 7); b.Curve(z, 8, 7, .8, 12, 11, .8, 16, 7, .8); } if (t > 0) { b.Ell(12, 10.5, 2.4, 2.6, g); b.Dot(11, 9, Wh); }
    }
    static void Hands(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        if (s == 3) { b.Poly(m, .1, 5, 4, 18, 3, 16.5, 20, 7.5, 21); b.Limb(5, 5, 1.4, 18, 4, 1.4, z); b.Limb(7.5, 19.5, 1.3, 16.5, 19, 1.3, z); b.Limb(7, 12, .8, 17, 11.5, .8, Grip); b.Dot(10, 7, m[0], 1, 4); b.Dot(9, 14, m[0], 1, 4); if (t >= 2) b.Poly(z, .1, 17, 8, 23, 4, 17.5, 13); }
        else
        {
            if (s == 1) { b.Ell(12.5, 8.5, 6.5, 6.5, m); b.Limb(6, 13, 2.4, 3.8, 9, 2.1, m); b.Poly(m, 0, 7, 10, 18, 10, 17, 17, 8, 17); b.Dot(10, 4, m[0], 4); }
            else { for (int i = 3; i >= 0; i--) b.Limb(8 + i * 3, 11, 1.7, 8 + i * 3.2, 4.6 + (i == 0 ? 1.5 : i == 3 ? 1 : 0), 1.5, m); b.Limb(7, 14, 2, 3.5, 10.5, 1.6, m); b.Poly(m, .05, 6.5, 9.5, 19, 9.5, 18, 17, 7.5, 17); if (s == 2) for (int i = 0; i < 4; i++) b.Dot(8 + i * 3, 9, z[0], 2, 2); else for (int i = 0; i < 4; i++) b.Dot(8 + i * 3, 7, m[3], 2); }
            if (s == 2) { b.Poly(m, .1, 7, 16, 18, 16, 21, 22.5, 4, 22.5); b.Limb(5, 21, 1.2, 20, 21, 1.2, z); } else b.Limb(7, 18.5, 2.2, 18, 18.5, 2.2, s == 1 ? Snow : z); if (t >= 2) { b.Poly(z, .2, 18, 16, 23, 11, 20, 19); b.Poly(z, .3, 7, 17, 2, 14, 5, 20); }
        }
        if (t > 0) { b.Ell(12.3, s == 3 ? 8 : 13, 2.3, 2.3, g); b.Dot(11, s == 3 ? 7 : 12, Wh); }
    }
    static void Feet(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        if (t >= 2) { b.Poly(Snow, .2, 7, 13, .8, 5, 1.5, 11, 1.5, 15, 7, 17); b.Dot(3, 10, 0xFFA8C8E8, 1, 3); }
        if (s == 1) { b.Poly(Grip, 0, 3.5, 18.5, 21.5, 18.5, 21, 21.5, 4, 21.5); b.Curve(m, 6, 18, 1.1, 9, 12, 1.1, 8, 6, 1.1); b.Curve(m, 9, 18, 1.1, 14, 13, 1.1, 18, 17.5, 1.1); b.Curve(m, 14, 18, 1, 11, 10, 1, 8, 6, 1); b.Limb(6, 8, 1, 12, 7.5, 1, z); b.Limb(5.5, 12, 1, 12.5, 11, 1, z); }
        else if (s == 2) { b.Poly(m, .1, 6, 5, 17, 4, 15, 21, 8, 21); b.Ell(11.8, 6, 5.4, 4.6, m); b.Limb(7.5, 19.5, 1.3, 15.5, 19.5, 1.3, z); b.Dot(11, 11, m[0], 1, 8); b.Dot(13, 11, m[3], 1, 8); b.Limb(6.8, 11, .8, 16.2, 11, .8, Grip); }
        else { b.Curve(m, 10, 6, 4, 10, 12, 3.9, 10, 16.5, 4); b.Curve(m, 11, 17, 4, 16, 18, 3.4, 18.5, 18.4, 2.8); if (s == 3) { b.Poly(t > 0 ? g : Snow, .2, 7, 17, 12, 13, 17, 16, 12, 17.5); b.Poly(Snow, .2, 4, 20, 22, 20, 21, 22.5, 5, 22.5); for (int i = 0; i < 3; i++) b.Dot(12 + i * 2, 13 + i, Wh, 2); } else { b.Poly(Dark, .2, 5.5, 20, 21.5, 20, 21.5, 22.5, 5.5, 22.5); b.Limb(6.5, 13, .9, 13.6, 13, .9, Grip); b.Ell(19, 18.5, 1.9, 2.2, z); } b.Limb(6.4, 4, 1.7, 13.6, 4, 1.7, s == 3 ? Cloth : z); b.Dot(8, 8, m[0], 1, 4); }
        if (t > 0) { double y = s == 1 ? 7.5 : s == 2 ? 6 : 9; b.Ell(s == 2 ? 11.8 : 10, y, 2.1, 2.1, g); b.Dot(s == 2 ? 11 : 9, y - 1, Wh); }
    }
    static void Ring(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        double cy = 14.5; var c = new double[(s == 2 ? 15 : 17) * 3]; int n = c.Length / 3; for (int i = 0; i < n; i++) { double a = -Math.PI / 2 + i * Math.Tau / 16; c[i * 3] = 12 + Math.Cos(a) * 6; c[i * 3 + 1] = cy + Math.Sin(a) * 6; c[i * 3 + 2] = s == 3 ? 2.1 : s == 2 ? 1.2 : 1.5; } b.Curve(m, c);
        if (s == 1) { b.Poly(m, .2, 6.5, 5, 17.5, 5, 16, 11, 8, 11); b.Poly(g, .2, 8.5, 3.5, 15.5, 3.5, 15.5, 8.5, 8.5, 8.5); b.Stamp(10, 5, "k..k|.kk.|.kk."); } else if (s == 2) { b.Ell(8.5, 8, 2.2, 2.2, g); b.Ell(15.5, 8, 2.2, 2.2, t > 1 ? Red : g); b.Ell(12, 6, 2.6, 2.6, g); b.Dot(11, 4, Wh); }
        else if (s == 3) { for (int i = 0; i < 8; i++) { double a = i * Math.Tau / 8 + .2; b.Dot(12 + Math.Cos(a) * 6 - .5, cy + Math.Sin(a) * 6 - .5, g[i % 2]); } if (t > 0) { b.Ell(12, 8.5, 2.6, 2.2, g); b.Dot(11, 7, Wh); } } else { b.Poly(z, .1, 8, 9, 16, 9, 14.5, 11.5, 9.5, 11.5); b.Poly(g, .25, 8, 5, 10, 2.5, 14, 2.5, 16, 5, 12, 10.5); b.Dot(10, 3, Wh, 2); }
        if (t >= 2) { b.Poly(z, .3, 7.5, 9.5, 2, 4, 6.5, 5.5); b.Poly(z, 0, 16.5, 9.5, 22, 4, 17.5, 5.5); }
    }
    static void Neck(Brush4 b, uint[] m, uint[] g, uint[] z, int s, int t)
    {
        for (int d = -1; d <= 1; d += 2) for (int i = 0; i < 7; i++) { double x = 12 + d * (9 - i * i * .16 - i * .35), y = 2 + i * 1.7; b.Dot(x - 1, y, m[i % 2 == 0 ? 0 : 2], 2, 2); } if (t >= 2) { b.Poly(z, .3, 9, 14, 2.5, 11, 5, 18); b.Poly(z, 0, 15, 14, 21.5, 11, 19, 18); }
        if (s == 0) { b.Ell(12, 15.5, 5.4, 5.6, m); b.Poly(g, .25, 12, 11, 15.5, 15.5, 12, 20.5, 8.5, 15.5); } else if (s == 1) { b.Curve(m, 7, 11, 1, 12, 13, 1.4, 17, 11, 1); b.Curve(Bone, 10, 13, 2, 11, 17, 1.8, 14.5, 21, .7); b.Ell(8, 14.5, 1.4, 1.4, g); b.Ell(16, 14.5, 1.4, 1.4, g); if (t > 0) b.Ell(11, 14, 1.8, 1.8, g); }
        else if (s == 2) { b.Ell(12, 15.5, 6.4, 6.2, m); b.Ell(12, 15.5, 4.2, 4, z); if (t > 0) b.Ell(12, 15.5, 2.6, 2.6, g); else b.Stamp(10, 13, "..k..|.kkk.|kkkkk|.kkk.|.k.k."); } else { b.Limb(12, 11, 1.4, 12, 12, 1.4, m); b.Poly(g, .2, 12, 12, 16, 17, 14.5, 20.5, 12, 22, 9.5, 20.5, 8, 17); b.Curve(m, 8, 16, .8, 12, 13.5, .9, 16, 16, .8); } b.Dot(10, 15, Wh, 1, 2);
    }

    public const int GemN = 14;
    /// <summary>Jeder Edelstein hat seinen eigenen Schliff</summary>
    public static uint[] Gem(int type, uint col)
    {
        var b = new Brush4(GemN, GemN); var r = Tone(col); double[] p = type switch { 0 => [7, 1.5, 12, 5, 12, 9, 7, 12.5, 2, 9, 2, 5], 1 => [4, 2, 10, 2, 12.5, 5.5, 7, 12.5, 1.5, 5.5], 2 => [4, 1.5, 10, 1.5, 11.5, 3, 11.5, 11, 10, 12.5, 4, 12.5, 2.5, 11, 2.5, 3], 3 => [7, 1, 10, 5, 12, 11, 9, 12.5, 4, 12.5, 2, 9, 4, 6], >= 6 => [7, .8, 9.2, 4.8, 13.2, 7, 9.2, 9.2, 7, 13.2, 4.8, 9.2, .8, 7, 4.8, 4.8], 4 => [7, 1, 11, 7, 10.5, 10.5, 7, 12.5, 3.5, 10.5, 3, 7], _ => [2, 2.5, 12, 2.5, 12, 11.5, 2, 11.5] };
        b.Poly(r, .1, p); double cx = 7, cy = type == 1 ? 5.5 : 7; b.NoLine = true; var q = new double[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = cx + (p[i] - cx) * .5; q[i + 1] = cy + (p[i + 1] - cy) * .5; } b.Poly(Flat(r[0]), 0, q); b.NoLine = false; b.Dot(4, 4, Wh, 2); b.Dot(4, 5, Wh); b.Dot(9, 9, r[3]); return b.Px;
    }
    public const int ChestW = 26, ChestH = 21;
    public static uint[] Box()
    {
        var b = new Brush4(ChestW, ChestH); b.Poly(Wood, .1, 3, 9, 23, 9, 22, 20, 4, 20); b.Dot(5, 14, Wood[3], 16); b.Dot(5, 17, Wood[3], 16); b.Poly(Wood, .2, 2, 9, 3, 4.5, 6, 2, 20, 2, 23, 4.5, 24, 9); b.Dot(6, 5, Wood[2], 14); foreach (double x in new[] { 5.0, 21 }) { b.Limb(x, 3.5, 1.1, x, 18.5, 1.1, Gold); } b.Limb(3, 9, 1.1, 23, 9, 1.1, Gold); b.Limb(5, 19, .8, 21, 19, .8, Gold);
        b.Ell(13, 10.5, 3.2, 3.4, Gold); b.Dot(12, 9, K, 2, 2); b.Dot(12, 11, K, 1); b.Dot(12, 12, K, 2); b.Ell(13, 4.5, 1.4, 1.3, Red); b.Dot(8, 3, Wh, 3); return b.Px;
    }
}
