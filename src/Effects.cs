using System;

namespace Leistenhelden;

/// <summary>Zeichnet die Fähigkeits- und Treffereffekte im Pixelraster.</summary>
static class Effects
{
    static double Rnd(int seed, int i) { uint h = (uint)(seed * 7919 + i) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xFFFF) / 65536.0; }
    static uint Hot(uint c, double t) => Sprites.Mix(0xFFFFFFFF, c, Math.Clamp(t * 1.8, 0, 1));

    public static void Draw(Canvas c, Effect e, Terrain t, int x, int y, int s)
    {
        double q = Math.Clamp(e.T, 0, 1), fade = 1 - q, r = e.Size;
        void Dot(double dx, double dy, uint col, double a, int w = 1, int h = 1) => c.Rect(x + (int)Math.Round(dx) * s, y + (int)Math.Round(dy) * s, w * s, h * s, col, a);
        switch (e.Kind)
        {
            case Vfx.Slash:   // Sichel, die von oben nach unten durchzieht
                c.Glow(x, y, r, r, s, e.Color, .3 * fade);
                for (int i = 0; i < 46; i++)
                {
                    double f = i / 45.0; if (f > q * 2.4) break; double an = -1.45 + 2.9 * f, tail = Math.Clamp(1 - (q * 2.4 - f) * .75, 0, 1), th = Math.Sin(f * Math.PI) * 4 * tail;
                    for (double k = 0; k <= th; k++) Dot(e.Dir * Math.Cos(an) * (r - k), Math.Sin(an) * (r - k), k < 1 ? 0xFFFFFFFF : Hot(e.Color, k / 3), tail * (k < 1 ? 1 : .75));
                }
                break;
            case Vfx.Claw:
                for (int k = -1; k <= 1; k++) for (int i = 0; i < 8; i++) { double f = i / 7.0; if (f > q * 2.5) break; Dot(k * 3 + e.Dir * (f * 5 - 2), -5 + f * 9, i % 7 == 0 ? e.Color : 0xFFFFD0D0, fade); }
                break;
            case Vfx.Impact:   // Stern
                c.Glow(x, y, r * 1.2, r * 1.2, s, e.Color, .28 * fade);
                for (int i = 0; i < 8; i++) { double an = i * Math.PI / 4 + e.Seed, len = r * (i % 2 == 0 ? 1 : .6); for (double k = len * q; k < len * Math.Min(1, q * 2 + .3); k++) Dot(Math.Cos(an) * k, Math.Sin(an) * k, Hot(e.Color, k / len), fade); }
                if (q < .35) Dot(-1, -1, 0xFFFFFFFF, 1, 3, 3);
                break;
            case Vfx.Ring:   // flache Druckwelle
                {
                    double rr = r * Math.Sqrt(q); int n = (int)(rr * 5) + 8; for (int i = 0; i < n; i++) { double an = i * 2 * Math.PI / n; double dx = Math.Cos(an) * rr, dy = Math.Sin(an) * rr * .28; Dot(dx, dy, Hot(e.Color, q * 1.5), fade * .8); if (dy > 0) Dot(dx, dy - 1, e.Color, fade * .35); }
                    c.Glow(x, y, rr + 3, rr * .3 + 3, s, e.Color, .25 * fade); break;
                }
            case Vfx.Explosion:   // weiß → gelb → Farbe → Rauch
                {
                    c.Glow(x, y, r * 1.7, r * 1.35, s, e.Color, .32 * fade * fade); double grow = Math.Sqrt(Math.Min(1, q * 1.8));
                    for (int i = 0; i < 13; i++)
                    {
                        double an = Rnd(e.Seed, i) * 6.28, d = Rnd(e.Seed, i + 50) * r * .75 * grow, br = (2.5 + Rnd(e.Seed, i + 90) * r * .24) * (q < .4 ? .5 + q * 1.4 : 1.06 - (q - .4) * 1.4); if (br < 1) continue; double heat = q + Rnd(e.Seed, i + 130) * .3;
                        uint col = heat < .25 ? 0xFFFFFFFF : heat < .45 ? 0xFFFFE88A : heat < .7 ? e.Color : heat < .9 ? Sprites.Mix(e.Color, 0xFF401820, .55) : 0xFF3A3040; int b = (int)br;
                        for (int yy = -b; yy <= b; yy++) { int ww = (int)Math.Sqrt(br * br - yy * yy); Dot(Math.Cos(an) * d - ww, Math.Sin(an) * d * .7 - q * 6 + yy, col, heat > .9 ? fade * 1.4 : .95, 2 * ww + 1); }
                    }
                    break;
                }
            case Vfx.Ice:   // Eiszapfen wachsen aus dem Boden
                c.Glow(x, y, r, 14, s, e.Color, .4 * fade);
                for (int i = 0; i < 13; i++)
                {
                    double dx = (i - 6) / 6.0 * r + (Rnd(e.Seed, i) - .5) * 5; double grow = Math.Clamp(q * 6 - Math.Abs(i - 6) * .22, 0, 1) * Math.Clamp(fade * 4, 0, 1); int hh = (int)((5 + Rnd(e.Seed, i + 20) * 11) * grow), lean = Rnd(e.Seed, i + 40) > .5 ? 1 : -1; int gy = SurfaceShift(e, t, dx, s);
                    for (int k = 0; k < hh; k++) { int ww = Math.Max(1, (hh - k) * 4 / Math.Max(4, hh)); double sx = dx + lean * k * .2 - ww / 2; Dot(sx, gy - k - 1, 0xFF4FA4F7, .85, ww); Dot(sx, gy - k - 1, k > hh * .6 ? 0xFFFFFFFF : 0xFFB8F0FF, .95); }
                }
                break;
            case Vfx.Bolt:   // gezackter Blitz mit Ast
                {
                    int jitter = e.Seed + (int)(q * 5) * 31; double dx = (e.X2 - e.X), dy = -(e.Y2 - e.Y); int n = Math.Max(3, (int)Math.Abs(dx) / 5); double px = 0, py = 0;
                    for (int i = 1; i <= n; i++)
                    {
                        double f = i / (double)n, nx = dx * f, ny = dy * f + (i == n ? 0 : (Rnd(jitter, i) - .5) * 11); int st = (int)Math.Max(2, Math.Max(Math.Abs(nx - px), Math.Abs(ny - py)));
                        for (int k = 0; k < st; k++) { double g = k / (double)st, lx = px + (nx - px) * g, ly = py + (ny - py) * g; Dot(lx, ly - 1, e.Color, .55 * fade, 1, 3); Dot(lx, ly, 0xFFFFFFFF, Math.Min(1, fade * 1.6)); }
                        c.Glow(x + (int)(nx * s), y + (int)(ny * s), 6, 6, s, e.Color, .35 * fade);
                        if (i % 3 == 1) for (int k = 0; k < 5; k++) Dot(nx + k * (Rnd(jitter, i + 9) - .3) * 1.6, ny + k, e.Color, .7 * fade);
                        px = nx; py = ny;
                    }
                    break;
                }
            case Vfx.Pillar:   // Lichtsäule
                {
                    double w = r * (q < .2 ? q * 5 : 1 - (q - .2) * 1.1); int hh = Math.Min(y / s, 46);
                    for (int k = -(int)w; k <= (int)w; k++) for (int j = 0; j < 6; j++) c.Light(x + k * s, y - hh * s * (j + 1) / 6, s, hh * s / 6, Math.Abs(k) < w * .35 ? 0xFFFFFFFF : e.Color, (1 - Math.Abs(k) / (w + 1)) * .75 * Math.Min(1, fade * 1.7) * (1 - j * .14));
                    c.Glow(x, y, r * 2.2, 6, s, e.Color, .5 * fade); for (int i = 0; i < 9; i++) Dot((Rnd(e.Seed, i) - .5) * r * 2.4, -(q * 1.2 + Rnd(e.Seed, i + 30)) % 1 * 32, 0xFFFFFFFF, fade); break;
                }
            case Vfx.Arrows:   // Pfeilregen
                for (int i = 0; i < 16; i++)
                {
                    double dx = (Rnd(e.Seed, i) - .5) * 2 * r, f = (q - Rnd(e.Seed, i + 30) * .5) / .3; if (f < 0) continue; int gy = SurfaceShift(e, t, dx, s); bool landed = f >= 1; double yy = landed ? gy : gy - (1 - f) * 48, xx = dx - (landed ? 0 : (1 - f) * 14); double a = landed ? Math.Clamp(fade * 3, 0, 1) : 1;
                    for (int k = 0; k < 7; k++) Dot(xx - k * .35, yy - k - 1, k == 0 ? 0xFFF8F5EE : k > 4 ? e.Color : 0xFFA0673C, a); if (!landed) c.Light(x + (int)(xx - 4) * s, y + (int)(yy - 16) * s, s, 9 * s, e.Color, .4); else if (f < 1.5) c.Glow(x + (int)xx * s, y + gy * s, 5, 3, s, e.Color, .4);
                }
                break;
            case Vfx.Crack:   // glühender Riss
                for (int d = -1; d <= 1; d += 2) for (int i = 0; i < r * Math.Min(1, q * 5); i++)
                    { int gy = SurfaceShift(e, t, d * i, s) + (int)(Rnd(e.Seed, i / 3 + (d > 0 ? 40 : 0)) * 3); Dot(d * i, gy, 0xFF1A0C10, fade * 1.3, 1, 2); c.Light(x + d * i * s, y + gy * s, s, s, e.Color, fade); if (i % 7 == 0) c.Glow(x + d * i * s, y + gy * s, 5, 5, s, e.Color, .3 * fade); }
                break;
            case Vfx.Whirl:   // rotierende Klingenspuren
                c.Glow(x, y, r, r * .5, s, e.Color, .3 * fade);
                for (int arm = 0; arm < 3; arm++) for (int i = 0; i < 26; i++) { double an = q * 17 * e.Dir + arm * 2.09 - i * .06 * e.Dir, tail = 1 - i / 26.0, rr = r * (.75 + .25 * Math.Sin(q * 3)); for (int k = 0; k < 2; k++) Dot(Math.Cos(an) * (rr - k * 2), Math.Sin(an) * (rr - k * 2) * .38 - 1, i < 5 ? 0xFFFFFFFF : e.Color, tail * Math.Min(1, fade * 2.5)); }
                break;
            case Vfx.Breath:   // Feuer- oder Giftkegel, der sich zu den Zielen hin öffnet
                {
                    double dx = e.X2 - e.X, dy = -(e.Y2 - e.Y); for (int i = 0; i < 90; i++)
                    {
                        double st = Rnd(e.Seed, i) * .55, f = (q - st) / .42; if (f is < 0 or > 1) continue; double sp = (Rnd(e.Seed, i + 200) - .5) * 2 * r * (.15 + f), rr = 1 + f * 3.4; double px = dx * f, py = dy * f + sp * .8 - Math.Sin(f * 3) * 2;
                        uint col = f < .25 ? 0xFFFFFFFF : f < .5 ? Sprites.Mix(e.Color, 0xFFFFFFC0, .6) : f < .85 ? e.Color : Sprites.Mix(e.Color, 0xFF401820, .5); int b = (int)rr; for (int yy = -b; yy <= b; yy++) { int ww = (int)Math.Sqrt(rr * rr - yy * yy); Dot(px - ww, py + yy, col, .85 * (1 - f * .5), 2 * ww + 1); } if (i % 9 == 0) c.Glow(x + (int)(px * s), y + (int)(py * s), 10, 9, s, e.Color, .3);
                    }
                    break;
                }
            case Vfx.Beam:   // Strahl mit weißem Kern
                {
                    double dx = e.X2 - e.X, dy = -(e.Y2 - e.Y), w = r * Math.Min(1, fade * 1.6); int n = Math.Max(1, (int)Math.Abs(dx)); for (int i = 0; i <= n; i++) { double f = i / (double)n; if (f > q * 6) break; int hh = (int)Math.Max(1, w + Math.Sin(i * .9 + q * 40)); Dot(dx * f, dy * f - hh / 2, e.Color, .8 * Math.Min(1, fade * 2), 1, hh); if (hh > 2) Dot(dx * f, dy * f - hh / 6, 0xFFFFFFFF, Math.Min(1, fade * 2), 1, Math.Max(1, hh / 3)); if (i % 12 == 0) c.Glow(x + (int)(dx * f * s), y + (int)(dy * f * s), 9, 7, s, e.Color, .35 * fade); }
                    break;
                }
            case Vfx.Meteor:   // Brocken mit Schweif, schlägt am Ende der Lebenszeit ein
                {
                    double f = q * q, px = (1 - f) * 26, py = -(1 - f) * 62 - r; for (int i = 0; i < 26; i++) { double k = i * 1.1, j = (Rnd(e.Seed + (int)(q * 12), i) - .5) * (r * 1.6 - i * .2); Dot(px + k * .42 + j, py - k + j * .3, i < 7 ? 0xFFFFF4C0 : i < 16 ? e.Color : Sprites.Mix(e.Color, 0xFF301828, .5), 1 - i / 28.0, 2, 2); }
                    for (int yy = -(int)r; yy <= r; yy++) { int ww = (int)Math.Sqrt(r * r - yy * yy); Dot(px - ww, py + yy, e.Color, 1, 2 * ww + 1); if (Math.Abs(yy) < r - 2) Dot(px - ww + 2, py + yy, Sprites.Mix(e.Color, 0xFFFFFFFF, .65), 1, Math.Max(1, ww)); }
                    c.Glow(x + (int)(px * s), y + (int)(py * s), r * 3.2, r * 3.2, s, e.Color, .7); c.Glow(x, y, 26 * f, 6 * f + 1, s, e.Color, .5 * f); break;
                }
            case Vfx.Wolf:   // Schattenwolf im Sprung, läuft von X nach X2
                {
                    double px = (e.X2 - e.X) * q; string[] g = (int)(q * 14) % 2 == 0 ? WolfA : WolfB; int hop = (int)(Math.Abs(Math.Sin(q * 22)) * 4), gy = SurfaceShift(e, t, px, s);
                    double wa = Math.Min(1, fade * 4); c.Glow(x + (int)(px * s), y + (gy - 6) * s, 16, 9, s, e.Color, .25 * wa); bool On(int xx, int yy) => yy >= 0 && yy < g.Length && xx >= 0 && xx < g[yy].Length && g[yy][xx] != '.';
                    for (int yy = -1; yy <= g.Length; yy++) for (int xx = -1; xx < 24; xx++)
                    {
                        double dx = px + xx - 11, dy = gy + yy - g.Length - hop; if (!On(xx, yy)) { if (On(xx - 1, yy) || On(xx + 1, yy) || On(xx, yy - 1) || On(xx, yy + 1)) Dot(dx, dy, 0xFF120818, wa); continue; }
                        char ch = g[yy][xx]; Dot(dx, dy, ch == 'w' ? 0xFFFFFFFF : ch == '1' ? 0xFFFF6A8A : !On(xx, yy - 1) ? Sprites.Mix(e.Color, 0xFFFFFFFF, .35) : yy > 7 ? Sprites.Mix(e.Color, 0xFF140A28, .6) : Sprites.Mix(e.Color, 0xFF2A1450, .35), wa);
                    }
                    for (int k = 0; k < 5; k++) Dot(px - 14 - k * 3 - Rnd(e.Seed, k) * 4, gy - 3 - k * 2 % 9, e.Color, wa * (.6 - k * .1), 3); break;
                }
            case Vfx.Dial:   // Zifferblatt, dessen Zeiger stehen bleibt
                {
                    double a = Math.Min(1, q * 8) * Math.Min(1, fade * 4); int cy = -20; double rr = r * .72; c.Glow(x, y + cy * s, r * 1.7, r, s, e.Color, .3 * a);
                    for (int i = 0; i < 180; i++) { double an = i * Math.Tau / 180; for (int k = 0; k < 2; k++) Dot(Math.Cos(an) * (rr - k) * 1.5, cy + Math.Sin(an) * (rr - k) * .9, k == 0 ? 0xFFFFE9A8 : e.Color, a * .9); if (i % 15 == 0) for (int k = 3; k < 6; k++) Dot(Math.Cos(an) * (rr - k) * 1.5, cy + Math.Sin(an) * (rr - k) * .9, 0xFFFFFFFF, a); }
                    double z = -1.57 + 7 * Math.Min(1, q * 3); for (int k = 0; k < rr - 5; k++) { Dot(Math.Cos(z) * k * 1.5, cy + Math.Sin(z) * k * .9, 0xFFFFFFFF, a, 2); if (k < rr * .5) Dot(Math.Cos(z * .3 + 2) * k * 1.5, cy + Math.Sin(z * .3 + 2) * k * .9, 0xFFFFE27A, a, 2, 2); } break;
                }
            case Vfx.Moon:   // großer Mond steigt auf und verdunkelt sich
                {
                    double a = Math.Min(1, q * 5) * Math.Min(1, fade * 3); int cy = -(int)(30 + 8 * Math.Min(1, q * 3)), cx = (int)((1 - Math.Min(1, q * 1.6)) * r * 2.2); c.Glow(x, y + cy * s, r * 2.6, r * 2.2, s, e.Color, .55 * a);
                    for (int yy = -(int)r; yy <= r; yy++) for (int xx = -(int)r; xx <= r; xx++) { double d = Math.Sqrt(xx * xx + yy * yy); if (d > r) continue; bool dark = Math.Sqrt((xx - cx) * (xx - cx) + yy * yy) < r - .5; Dot(xx, cy + yy, dark ? 0xFF1A1440 : d > r - 1.5 ? 0xFFFFFFFF : (xx * 7 + yy * 5) % 11 is 0 or 1 ? Sprites.Mix(e.Color, 0xFF7078B0, .4) : Sprites.Mix(e.Color, 0xFFFFFFFF, .45), a * (dark ? .85 : 1)); }
                    break;
                }
            case Vfx.Dome:   // Schutzkuppel aus Waben, die sich von unten schließt
                {
                    double a = Math.Min(1, fade * 2.5), up = Math.Min(1, q * 5); double top = Math.Min(46, r * 1.3); c.Glow(x, y - (int)(top * .4) * s, r * 1.1, top * .8, s, e.Color, .3 * a); for (int yy = 0; yy <= (int)(top * up); yy++) { double f = yy / top; int ww = (int)(r * Math.Sqrt(Math.Max(0, 1 - f * f))); for (int xx = -ww; xx <= ww; xx++) { bool rim = Math.Abs(xx) >= ww - 1 || f > .97, cell = (yy % 6 == 0) || (xx + 60 + (yy / 6 % 2) * 4) % 8 == 0; if (rim || cell) Dot(xx, -yy, rim ? Sprites.Mix(e.Color, 0xFFFFFFFF, .5) : e.Color, a * (rim ? .85 : .14 + .6 * Math.Max(0, 1 - Math.Abs(f - q * 1.6) * 5))); } } break;
                }
            case Vfx.Skull:   // Totenkopf steigt als Geist auf
                {
                    double a = Math.Min(1, q * 6) * Math.Min(1, fade * 2.2), z = Math.Max(1, r / 4.5); string[] g = [".11111.", "1111111", "1kk1kk1", "1kk1kk1", "111k111", ".11111.", ".1k1k1."]; double ox = Math.Sin(q * 8 + e.Seed) * 3, oy = -8 - q * 26; c.Glow(x + (int)ox * s, y + (int)oy * s, r * 2.2, r * 2.2, s, e.Color, .55 * a);
                    for (int yy = 0; yy < 7 * z; yy++) for (int xx = 0; xx < 7 * z; xx++) { char ch = g[(int)(yy / z)][(int)(xx / z)]; if (ch != '.') Dot(ox + xx - 3.5 * z, oy + yy - 3.5 * z, ch == 'k' ? 0xFF0C1410 : Sprites.Mix(e.Color, 0xFFFFFFFF, yy < 3 * z ? .7 : .4), a); } for (int i = 0; i < 12; i++) Dot(ox * (1 - i / 12.0) + (Rnd(e.Seed, i) - .5) * 5, oy + 4 * z + i, e.Color, a * (1 - i / 12.0) * .7, 2); break;
                }
            case Vfx.Spear:   // Speer fliegt von X nach X2 und zieht Licht hinter sich her
                {
                    double dx = e.X2 - e.X, dy = -(e.Y2 - e.Y), f = Math.Min(1, q * 1.15); for (int i = 0; i < 44; i++) { double k = f - i / Math.Max(20.0, Math.Abs(dx)); if (k < 0) break; bool head = i < r; double w = head ? Math.Min(2, i * .6) : Math.Max(0, 1.6 * (1 - i / 44.0)); Dot(dx * k, dy * k - w, i < 3 ? 0xFFFFFFFF : head ? e.Color : Sprites.Mix(e.Color, 0xFFFFFFFF, .3), head ? 1 : .6 * (1 - i / 44.0), 1, (int)(w * 2) + 1); } c.Glow(x + (int)(dx * f) * s, y + (int)(dy * f) * s, 13, 11, s, e.Color, .7); break;
                }
            case Vfx.Bomb:   // Bombe im hohen Bogen, die Lunte sprüht
                {
                    double dx = e.X2 - e.X, dy = -(e.Y2 - e.Y), px = dx * q, py = dy * q - Math.Sin(q * Math.PI) * 24; for (int yy = -3; yy <= 3; yy++) { int ww = (int)Math.Sqrt(10 - yy * yy); Dot(px - ww, py + yy, yy < -1 ? 0xFF5A6078 : 0xFF23202E, 1, 2 * ww + 1); } Dot(px - 1, py - 1, 0xFFB8C0D8, 1); double an = q * 14; Dot(px + Math.Cos(an) * 5, py + Math.Sin(an) * 5, 0xFFFFF0A0, 1, 2, 2); c.Glow(x + (int)(px + Math.Cos(an) * 5) * s, y + (int)(py + Math.Sin(an) * 5) * s, 7, 7, s, 0xFFFFB040, .8);
                    for (int i = 1; i < 9; i++) { double k = Math.Max(0, q - i * .035); Dot(dx * k, dy * k - Math.Sin(k * Math.PI) * 24, i % 2 == 0 ? 0xFFFFC860 : 0xFF8A8090, 1 - i / 9.0); } break;
                }
            case Vfx.Thorn:   // Ranken schießen aus dem Boden und krümmen sich über die Gegner
                for (int i = 0; i < 9; i++)
                {
                    double dx = (i - 4) / 4.0 * r + (Rnd(e.Seed, i) - .5) * 6, grow = Math.Clamp(q * 5 - Math.Abs(i - 4) * .2, 0, 1) * Math.Clamp(fade * 4, 0, 1); int gy = SurfaceShift(e, t, dx, s), len = (int)((20 + 14 * Rnd(e.Seed, i + 20)) * grow), side = i % 2 == 0 ? 1 : -1;
                    for (int k = 0; k < len; k++) { double f = k / 34.0, sx = dx + side * (Math.Sin(f * 4.2) * 7 + f * f * 5), sy = gy - k * (1 - f * .35); int ww = k < len * .5 ? 3 : 2; Dot(sx - 1, sy, 0xFF1C3A1C, 1, ww + 2); Dot(sx, sy, k % 5 < 3 ? 0xFF4E9A38 : e.Color, 1, ww); if (k % 6 == 3) { Dot(sx + (k % 12 == 3 ? 3 : -2), sy - 1, 0xFFF0F0C0, 1, 2); } } if (grow > .9) { Dot(dx + side * 9, gy - len * .72, 0xFFFF7AB0, 1, 3, 3); Dot(dx + side * 9 + 1, gy - len * .72 + 1, 0xFFFFE27A, 1); }
                }
                break;
            case Vfx.Cross:   // Lichtkreuz über dem Kopf
                {
                    double a = Math.Min(1, q * 6) * Math.Min(1, fade * 2.4), z = r * (q < .2 ? 1.5 - q * 2.5 : 1); int cy = -(int)(34 + 6 * Math.Sin(Math.Min(1, q * 2) * 1.57)); c.Glow(x, y + cy * s, z * 2, z * 2, s, e.Color, .7 * a); for (int k = -(int)z; k <= (int)(z * 1.4); k++) Dot(-1, cy + k, k % 2 == 0 ? 0xFFFFFFFF : 0xFFFFF8D8, a, 3); for (int k = -(int)(z * .8); k <= (int)(z * .8); k++) Dot(k, cy - z * .25 - 1, 0xFFFFFFFF, a, 1, 3);
                    for (int i = 0; i < 8; i++) { double an = i * Math.PI / 4 + q * 1.5; for (double k = z; k < z * 2.2; k++) c.Light(x + (int)(Math.Cos(an) * k) * s, y + (int)(cy + Math.Sin(an) * k) * s, s, s, e.Color, a * (1 - (k - z) / (z * 1.2))); } for (int i = 0; i < 10; i++) Dot((Rnd(e.Seed, i) - .5) * 22, -((q * 1.1 + Rnd(e.Seed, i + 9)) % 1) * 34, i % 2 == 0 ? 0xFFFFFFFF : e.Color, a); break;
                }
            case Vfx.Fireball:   // rollender Feuerball mit Schweif
                {
                    double dx = e.X2 - e.X, dy = -(e.Y2 - e.Y); for (int i = 22; i >= 0; i--) { double k = q - i * .022; if (k < 0) continue; double br = Math.Max(1, r * (1.25 - i / 20.0)), j = (Rnd(e.Seed + i, (int)(q * 30)) - .5) * i * .5; uint col = i < 3 ? 0xFFFFFFE8 : i < 7 ? 0xFFFFE070 : i < 14 ? e.Color : 0xFFB02A20; for (int yy = -(int)br; yy <= br; yy++) { int ww = (int)Math.Sqrt(br * br - yy * yy); Dot(dx * k - ww, dy * k - Math.Sin(k * Math.PI) * 9 + j + yy, col, 1 - i / 24.0, 2 * ww + 1); } } c.Glow(x + (int)(dx * q) * s, y + (int)(dy * q - Math.Sin(q * Math.PI) * 9) * s, 24, 22, s, e.Color, .8); break;
                }
            case Vfx.Fan:   // Messer fliegen im Fächer davon
                for (int i = 0; i < 11; i++) { double an = -2.6 + i * .2 + (i > 5 ? .2 : 0); an = i < 5 ? Math.PI + (i - 2) * .22 : (i - 8) * .2; double d = r * Math.Pow(q, .7), px = Math.Cos(an) * d, py = Math.Sin(an) * d * .8, a = Math.Min(1, fade * 3); for (int k = 0; k < 7; k++) Dot(px - Math.Cos(an) * k, py - Math.Sin(an) * k * .8, k < 5 ? k < 2 ? 0xFFFFFFFF : 0xFFC8D4E8 : 0xFF6A3A40, a, 1, k is 1 or 2 or 3 ? 2 : 1); for (int k = 8; k < 20; k++) c.Light(x + (int)(px - Math.Cos(an) * k) * s, y + (int)(py - Math.Sin(an) * k * .8) * s, s, s, e.Color, a * .6 * (1 - (k - 8) / 12.0)); }
                break;
            case Vfx.Gear:   // Zahnräder greifen ineinander, Funken sprühen
                {
                    double a = Math.Min(1, q * 6) * Math.Min(1, fade * 3); c.Glow(x, y, r * 2.4, r * 2, s, e.Color, .5 * a); void Wheel(double ox, double oy, double rr, double turn, uint col) { ox = Math.Floor(ox); oy = Math.Floor(oy); for (int yy = -(int)rr - 2; yy <= rr + 2; yy++) for (int xx = -(int)rr - 2; xx <= rr + 2; xx++) { double d = Math.Sqrt(xx * xx + yy * yy), w = Math.Atan2(yy, xx) + turn, edge = rr - 1 + (Math.Sin(w * 8) > 0 ? 2 : 0); if (d > edge || d < rr * .35) continue; Dot(ox + xx, oy + yy, d > edge - 1.2 ? 0xFF3A2A20 : d < rr * .6 ? Sprites.Mix(col, 0xFF000000, .35) : xx + yy < 0 ? Sprites.Mix(col, 0xFFFFFFFF, .4) : col, a); } }
                    Wheel(-r * .5, 0, r, q * 9, e.Color); Wheel(r * 1.05, -r * .35, r * .62, -q * 14, 0xFFC8D0E0); for (int i = 0; i < 7; i++) { double k = (q * 4 + Rnd(e.Seed, i)) % 1; Dot(r * .45 + (Rnd(e.Seed, i + 5) - .3) * 12 * k, -k * 5 + k * k * 14, 0xFFFFE27A, a * (1 - k)); } break;
                }
            case Vfx.Leaf:   // Blätter wirbeln um die Figur nach oben
                {
                    double a = Math.Min(1, q * 6) * Math.Min(1, fade * 2.5); for (int i = 0; i < 16; i++) { double f = (q * .9 + i / 16.0) % 1, an = f * 9 + i * 2.4, rr = r * (1.1 - f * .5); double px = Math.Cos(an) * rr, py = -f * 36 + Math.Sin(an) * rr * .25; uint col = i % 4 == 0 ? 0xFFFFFFFF : i % 2 == 0 ? e.Color : Sprites.Mix(e.Color, 0xFF1A3A18, .35); Dot(px, py, col, a * Math.Sin(f * Math.PI), Math.Cos(an) > 0 ? 3 : 2, 1); Dot(px + 1, py - 1, col, a * Math.Sin(f * Math.PI), 1); } c.Glow(x, y - 12 * s, r * 1.4, 17, s, e.Color, .22 * a); break;
                }
            case Vfx.Aura:   // Ring am Boden und aufsteigendes Licht
                {
                    double a = Math.Min(1, fade * 2) * Math.Min(1, q * 6); for (int i = 0; i < 40; i++) { double an = i * .157 + q * 3; if (i % 5 == 4) continue; Dot(Math.Cos(an) * r, Math.Sin(an) * r * .26, Hot(e.Color, .5), a * .55); }
                    for (int k = -(int)r; k <= (int)r; k += 2) { int hh = (int)((5 + Rnd(e.Seed, k + 40) * 12) * (1 - q * .4)); for (int j = 0; j < 3; j++) c.Light(x + k * s, y - hh * s * (j + 1) / 3, s, hh * s / 3, e.Color, a * .13 * (1 - j * .3)); } c.Glow(x, y - 4 * s, r + 3, 11, s, e.Color, .06 * a); break;
                }
        }
    }
    static readonly string[] WolfA = "................2.2...|................222...|2..............22222..|22.....22222222w2222..|.2222222222222222222222|..22222222222222222112.|..222222222222222222...|...2222222222222222...|..222222.....22222....|.222..22......2222...|222....22.......2.222.|2........2.......2...2".Split('|'), WolfB = "................2.2...|2...............222...|22.............22222..|.22....22222222w2222..|..222222222222222222222|..22222222222222222112.|..222222222222222222...|...2222222222222222...|....22222...222222....|.....2222..2222.2.....|......22.222...22.....|.....22..2......2.....".Split('|');
    /// <summary>Gefährlicher Boden aus dem Skillbaum: züngelt entlang der Oberfläche</summary>
    public static void Ground(Canvas c, Zone z, Terrain t, Func<double, int> px, Func<double, int> py, int s, double time)
    {
        double a = Math.Min(1, z.Left * 2) * Math.Min(1, (4 - z.Left) * 4); int st = (int)(time * 9);
        for (int i = -30; i <= 30; i++)
        {
            float wx = z.X + i; if (wx < 2 || wx > t.W - 2) continue; int x = px(wx), y = py(t.At(wx)); double edge = 1 - Math.Abs(i) / 31.0; int hh = (int)((3 + 11 * Rnd(z.Seed + st / 2 + i / 3, i)) * Math.Sqrt(edge));
            for (int k = 0; k < hh; k++) c.Rect(x, y - (k + 1) * s, s, s, k == 0 ? Sprites.Mix(z.Color, 0xFFFFFFFF, .5) : k > hh * .65 ? Sprites.Mix(z.Color, 0xFF201028, .3) : z.Color, a * Math.Min(1, 1.35 - k / (hh + 1.0)));
            if (i % 12 == 0) c.Glow(x, y - 2 * s, 13, 9, s, z.Color, .34 * a);
        }
    }
    /// <summary>Versatz zur Bodenhöhe an dieser Stelle, damit Effekte den Inseln folgen.</summary>
    static int SurfaceShift(Effect e, Terrain t, double dx, int s) => (int)Math.Round(e.Y - t.At(e.X + (float)dx));
}
