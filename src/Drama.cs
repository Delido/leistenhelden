using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;

namespace Leistenhelden;

/// <summary>Eine große Meldung über der Leiste, etwa für einen neuen Helden</summary>
sealed record Herald(string Title, string Text, uint Color, Sprite Pic);

sealed partial class Game
{
    // ---------- Auftritt eines Bosses ----------
    /// <summary>Dieser Boss tritt gerade auf. So lange ruht der Kampf, auch die Zeit dafür.</summary>
    public Unit? Entrance; public double EntranceT, EntranceRoar, EntranceEnd; public bool EntranceFull; int _step; readonly Dictionary<string, double> _met = new();
    static readonly double[] Stomps = [.55, .92, 1.3];
    /// <summary>Den großen Auftritt gibt es beim ersten Treffen, danach zehn Minuten lang nur den kurzen</summary>
    void Enters(Unit m)
    {
        Entrance = null; if (!Visual || Run?.Trial != null) return; EntranceFull = m.Giant || !_met.TryGetValue(m.Name, out double seen) || Time - seen > 600; _met[m.Name] = Time;
        Entrance = m; EntranceT = 0; _step = 0; EntranceRoar = EntranceFull ? 1.75 : .5; EntranceEnd = EntranceFull ? 3.3 : 1.1; m.Spawn = 0;
    }
    /// <returns>true, solange der Auftritt läuft</returns>
    bool Entering(double dt)
    {
        if (Entrance is not { } m) return false; if (!Visual || !m.Alive) { Entrance = null; return false; } double was = EntranceT; EntranceT += dt;
        if (EntranceFull && _step < Stomps.Length && EntranceT >= Stomps[_step]) { _step++; Shake = Math.Max(Shake, .16 + .05 * _step); float x = m.X + (Stomps.Length - _step) * 16; for (int i = 0; i < 9; i++) Puff(x + R.Next(-14, 15), T.At(x) + 1, 0xFF8A7A90, 46); Add(Vfx.Ring, x, T.At(x) + 1, 0xFF9A3040, .5, 22); }
        if (was < EntranceRoar && EntranceT >= EntranceRoar)
        {
            Play(Sfx.Roar); Shake = Math.Max(Shake, EntranceFull ? .8 : .35); for (int i = 0; i < (EntranceFull ? 3 : 1); i++) { int k = i; _later.Add((Time + k * .16, () => Add(Vfx.Ring, m.X, m.Y + 2, k % 2 == 0 ? 0xFFFF4A40 : 0xFFFFD0A0, .8, 70 + k * 16))); }
            foreach (var h in Heroes) if (h.Alive) { h.Vy = EntranceFull ? 74 : 44; h.X = Math.Max(6, h.X - (EntranceFull ? 5 : 2)); Text(h, "!", 0xFFFFE27A, 2); }
        }
        if (EntranceT < EntranceEnd) return true; Entrance = null; return false;
    }

    // ---------- Freischaltungen ----------
    public event Action<Herald>? Heralded;
    /// <summary>Etwas Neues ist da: groß über der Leiste melden und fürs Menü merken, wo es beim nächsten Öffnen enthüllt wird</summary>
    void Unlock(string key, Sprite? pic = null, string? text = null)
    {
        if (Unveil.Of(S, key) is not { } h) return; S.Fresh.Remove(key); S.Fresh.Add(key); while (S.Fresh.Count > 6) S.Fresh.RemoveAt(0); if (!Visual) return; Heralded?.Invoke(pic == null ? h : h with { Pic = pic, Text = text! }); Play(Sfx.Unlock);
        foreach (var u in Heroes) if (u.Alive) Add(Vfx.Pillar, u.X, u.Y, h.Color, 1.2, 9);
    }
}

sealed unsafe partial class Canvas
{
    /// <summary>Zeichnet ein Bild Kunst-Pixel für Kunst-Pixel, jedes darf wandern, sich färben und verblassen</summary>
    public delegate void Bend(int x, int y, ref double dx, ref double dy, ref uint color, ref double alpha);
    static (uint[] Px, int W, int H) Grid(Sprite s) { if (s.Px.Length == s.W * s.H) return (s.Px, s.W, s.H); return s.Hi(1) is { } p ? (p, s.W, s.H) : (s.Px, s.GW, s.Px.Length / Math.Max(1, s.GW)); }
    public void Bent(Sprite s, int x, int y, int k, bool flip, Bend f)
    {
        if (s.Draw != null) { int fw = s.W * k, fh = s.H * k; var q = s.Hi(k)!; for (int i = 0; i < q.Length; i++) { uint c = q[i]; if (c == 0) continue; int sx = i % fw, sy = i / fw; double dx = (flip ? fw - 1 - sx : sx) / (double)k, dy = sy / (double)k, a = 1; f(sx / k, sy / k, ref dx, ref dy, ref c, ref a); if (a > .03) Rect(x + (int)Math.Round(dx * k), y + (int)Math.Round(dy * k), 1, 1, c, Math.Min(1, a)); } return; }
        var (p, w, h) = Grid(s); for (int sy = 0; sy < h; sy++) for (int sx = 0; sx < w; sx++) { uint c = p[sy * w + sx]; if (c == 0) continue; double dx = flip ? w - 1 - sx : sx, dy = sy, a = 1; f(sx, sy, ref dx, ref dy, ref c, ref a); if (a > .03) Rect(x + (int)Math.Round(dx) * k, y + (int)Math.Round(dy) * k, k, k, c, Math.Min(1, a)); }
    }
    /// <summary>Um den Fußpunkt gedrehtes Bild. deg = Grad im Uhrzeigersinn, tint = Farbe, in die es übergeht</summary>
    public void Spun(Sprite s, int fx, int fy, int k, bool flip, double deg, double alpha, uint tint = 0, double mix = 0)
    {
        bool own = s.Draw != null; int low = own ? k : 1; var (p, w, h) = own ? (s.Hi(k)!, s.W * k, s.H * k) : Grid(s); if (own) k = 1; double a = deg * Math.PI / 180, cs = Math.Cos(a), sn = Math.Sin(a); int r = (int)Math.Sqrt(w * w / 4.0 + h * h) + 1;
        for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) { double u = x * cs + y * sn, v = -x * sn + y * cs; int sx = (int)Math.Round((flip ? -u : u) + w / 2.0), sy = (int)Math.Round(v + h - low); if (sx < 0 || sy < 0 || sx >= w || sy >= h) continue; uint c = p[sy * w + sx]; if (c != 0) Rect(fx + x * k, fy + y * k, k, k, mix > 0 ? Sprites.Mix(c, tint, mix) : c, alpha); }
    }
    /// <summary>Fertiges Bild mit Deckkraft, gezeigt werden nur die Spalten von x0 bis x1</summary>
    public void Fade(uint[] premul, int bw, int bh, int x, int y, double alpha, int x0, int x1)
    {
        int a = (int)(Math.Clamp(alpha, 0, 1) * 256); if (a == 0) return;
        for (int yy = Math.Max(0, -y); yy < bh && y + yy < H; yy++) for (int xx = Math.Max(Math.Max(0, x0), -x); xx < Math.Min(bw, x1) && x + xx < W; xx++)
        { uint c = premul[yy * bw + xx]; if (c == 0) continue; if (a < 256) c = ((c & 0xFF00FF) * (uint)a >> 8 & 0xFF00FF) | ((c >> 8 & 0xFF00FF) * (uint)a & 0xFF00FF00); uint* d = _p + (y + yy) * W + x + xx; *d = Over(c, *d); }
    }
}

/// <summary>Auftritte, Tode und große Meldungen auf der Leiste. Alles folgt aus der Zeit, damit sich jeder Moment als Bild prüfen lässt.</summary>
sealed partial class Renderer
{
    static double Rnd(int a, int b) => Sculpt.Hash(a * 31 + 7, b * 17 + 3); static double Soft(double x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    // ---------- Helden fallen ----------
    readonly Dictionary<Unit, double> _fell = new();
    /// <summary>Der Held kippt nach hinten, bleibt liegen, und seine Seele steigt auf</summary>
    void Fallen(Canvas c, Unit h, int fx, int fy, int s)
    {
        if (!_fell.TryGetValue(h, out double at)) { _fell[h] = at = G.Time; } double u = G.Time - at; var sp = Wear.Hero(h.Cls, 0, h.Save!.Look, Kit.Of(G.S, h.Save)); if (u < .12) { c.Sprite(sp, fx - sp.W * s / 2, fy - (sp.H - 1) * s, s, false, 1, .85); return; }
        double q = Math.Clamp((u - .12) / .42, 0, 1), deg = -86 * q * q; if (u > .54) { double b = (u - .54) / .24; if (b < 1) deg += Math.Sin(b * Math.PI) * 9; } double dim = Soft((u - .5) / 1.2);
        if (u is > .5 and < 1.05) { double p = (u - .5) / .55; for (int i = 0; i < 14; i++) { double d = (Rnd(i, 1) - .5) * 44 - 10; c.Rect(fx + (int)(d * (1 + p * .5)) * s, fy - (int)(p * (3 + 7 * Rnd(i, 2))) * s, (Rnd(i, 3) > .5 ? 2 : 1) * s, s, 0xFFB8A8A8, .7 * (1 - p)); } }
        c.Rect(fx - (int)(28 * q) * s, fy, (int)(30 * q + 8) * s, s, 0xFF000000, .3); c.Spun(sp, fx, fy - (int)(8 * q) * s, s, false, deg, 1 - .35 * dim, 0xFF2A2840, .45 * dim);
        double g = (u - .75) / 2; if (g is <= 0 or >= 1) return; double a = Math.Sin(g * Math.PI) * .75, sway = Math.Sin(u * 4) * 2.5; int x = fx - (int)(12 - sway) * s - sp.W * s / 2, y = fy - (int)(6 + g * 30) * s - (sp.H - 1) * s;
        c.Glow(x + sp.W * s / 2, y + sp.H * s * 2 / 3, 15, 19, s, 0xFFA8D8FF, .35 * a); c.Bent(sp, x, y, s, false, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) => { double low = Math.Max(0, (py - 26) / 16.0); dx += Math.Sin(u * 5 + py * .35) * low * 2.4; col = Sprites.Mix(col, 0xFFC8ECFF, .72); al = a * (1 - low * .85); });
        for (int i = -4; i <= 4; i++) { double ang = i / 4.0 * Math.PI / 2; foreach (int d in new[] { -1, 1 }) c.Rect(x + (sp.W / 2 + (int)Math.Round(Math.Sin(ang) * 5)) * s, y + (6 + (int)Math.Round(d * Math.Cos(ang) * 1.4)) * s, s, s, 0xFFFFF0A0, a); }
    }

    readonly Dictionary<Unit, double> _rose = new();
    /// <summary>Wieder auf den Beinen: ein kurzer Lichtstrahl von oben</summary>
    void Risen(Canvas c, Unit h, int fx, int fy, int s, double u)
    {
        if (u > .8) { _rose.Remove(h); return; } double a = 1 - u / .8, w = 12 * Math.Min(1, u * 8); for (int x = -(int)w; x <= w; x++) c.Light(fx + x * s, fy - 60 * s, s, 60 * s, 0xFFBFEFFF, .55 * a * (1 - Math.Abs(x) / (w + 1))); c.Glow(fx, fy - 18 * s, 22, 24, s, 0xFFBFEFFF, .6 * a);
        for (int i = 0; i < 12; i++) c.Rect(fx + (int)((Rnd(i, 8) - .5) * 24) * s, fy - (int)((u * 1.2 + Rnd(i, 9)) % 1 * 50) * s, s, s, 0xFFFFFFFF, a);
    }

    // ---------- Gegner vergehen ----------
    /// <summary>q läuft von 0 bis 1. Je nach Art kippt der Gegner, wird gespalten oder löst sich auf</summary>
    void Perish(Canvas c, Unit m, Sprite sp, int x, int y, int fx, int fy, int s, bool flip, double q, int own)
    {
        if (m.Boss) { Collapse(c, m, sp, x, y, fx, fy, s, flip, q); return; } if (q < .14) { c.Sprite(sp, x, y, s, flip, 1, .9); return; }
        double p = (q - .14) / .86; bool air = Mobs.Flies(m.Mob!.Sprite); int way = air ? 3 : m.Mob.Sprite is "slime" or "flame" or "ghost" or "wisp" ? 2 : (own + m.Name.Length) % 3; int dir = flip ? -1 : 1;
        switch (way)
        {
            case 0: { double f = Math.Min(1, p / .45), a = 1 - Soft((p - .6) / .4); c.Spun(sp, fx, fy - (int)(3 * f) * s, s, flip, dir * 84 * f * f, a, 0xFF3A2040, .5 * p); break; }
            case 1:
                {
                    double cut = sp.H * .55, a = 1 - Soft((p - .35) / .65); c.Bent(sp, x, y, s, flip, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) => { bool top = py + (px - sp.W / 2.0) * .45 < cut; if (top) { dx += dir * p * 9; dy += p * p * 15 - p * 5; } else dx -= dir * p * 2; double e = Math.Abs(py + (px - sp.W / 2.0) * .45 - cut); if (e < 1.2) col = Sprites.Mix(0xFFFFFFFF, 0xFFFF5060, p); al = a; });
                    if (p < .3) for (int i = -16; i <= 16; i++) c.Rect(fx + i * s, y + (int)(cut - i * .45 * dir) * s, s, s, 0xFFFFFFFF, 1 - p / .3); break;
                }
            case 2: Dust(c, sp, x, y, s, flip, p, 0xFFFFFFFF); break;
            default: { double drop = p * p * Math.Max(0, m.Y - G.T.At(m.X) + 14); c.Spun(sp, fx, fy - 6 * s + (int)drop * s, s, flip, dir * 300 * p, 1 - Soft((p - .55) / .45), 0xFF3A2040, .5 * p); break; }
        }
        if (p > .4) for (int i = 0; i < 7; i++) { double r = Math.Clamp((p - .4) / .6, 0, 1); c.Rect(fx + (int)((Rnd(own, i) - .5) * 20) * s, fy - (int)(r * 16 * (.4 + Rnd(i, own))) * s, s, s, 0xFFD8B8FF, .8 * (1 - r)); }
    }
    /// <summary>Zerfällt von oben nach unten in aufsteigende Pixel</summary>
    static void Dust(Canvas c, Sprite sp, int x, int y, int s, bool flip, double p, uint hot) => c.Bent(sp, x, y, s, flip, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) =>
    {
        double go = p * 1.7 - (py - sp.Top) / (double)Math.Max(1, sp.H - sp.Top) * .6 - Rnd(px, py) * .35; if (go <= 0) return; dy -= go * go * 26; dx += Math.Sin(py * .5 + go * 5) * go * 7 + go * 5 * (Rnd(py, px) - .3); col = Sprites.Mix(col, hot, Math.Min(.8, go * 1.6)); al = 1 - go * 1.35;
    });
    /// <summary>Tod eines Bosses: Er wankt, Licht bricht aus ihm heraus, dann zerreißt es ihn</summary>
    void Collapse(Canvas c, Unit m, Sprite sp, int x, int y, int fx, int fy, int s, bool flip, double q)
    {
        const double burst = .56; uint hot = G.Run?.World?.Color ?? 0xFFFFC060; int cy = fy - sp.H * s * 4 / 10; int seed = m.Name.Length;
        if (q < burst)
        {
            double p = q / burst, wob = Math.Sin(q * 90) * (1 + 2.5 * p); c.Glow(fx, cy, 24 + 26 * p, 22 + 22 * p, s, hot, .2 + .5 * p); for (int i = 0; i < 9; i++) { double go = p * 1.5 - i * .11; if (go <= 0) continue; double an = Rnd(i, seed) * Math.Tau, l = 14 + 42 * Math.Min(1, go); for (double k = 4; k < l; k++) c.Light(fx + (int)(Math.Cos(an + p * .5) * k) * s, cy + (int)(Math.Sin(an + p * .5) * k * .8) * s, s * 2, s * 2, k < l * .5 ? 0xFFFFFFFF : hot, .55 * (1 - k / l)); }
            c.Bent(sp, x + (int)wob * s, y + (int)(p * 3) * s, s, flip, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) => { double crack = Rnd((px + py) / 3, (px - py) / 4 + seed); col = crack < p * .55 ? Sprites.Mix(0xFFFFFFFF, hot, .3) : Sprites.Mix(col, 0xFF1A0C18, p * .5); }); return;
        }
        double u = (q - burst) / (1 - burst), fl = 1 - u; if (u < .16) { double r = (60 + 300 * u); c.Glow(fx, cy, r * .5, r * .42, s, 0xFFFFFFFF, .95 * (1 - u / .16)); }
        for (int ring = 0; ring < 3; ring++) { double r = (u * 1.5 - ring * .13); if (r is <= 0 or >= 1) continue; double rr = 74 * Math.Sqrt(r); int n = (int)rr * 4 + 10; for (int i = 0; i < n; i++) { double an = i * Math.Tau / n; c.Rect(fx + (int)(Math.Cos(an) * rr) * s, cy + (int)(Math.Sin(an) * rr * .55) * s, s, s, ring % 2 == 0 ? 0xFFFFF0C8 : hot, (1 - r) * .9); } }
        c.Bent(sp, x, y, s, flip, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) =>
        {
            double r1 = Rnd(px, py), r2 = Rnd(py + 9, px), an = Math.Atan2(py - sp.H * .6, dx - sp.W / 2.0) + (r1 - .5) * .9, v = 18 + 62 * r2, o = 1 - Math.Pow(1 - u, 2.4); dx += Math.Cos(an) * v * o; dy = Math.Min(sp.H - 1, dy + Math.Sin(an) * v * o * .8 + 46 * u * u); if (r1 > .62) { al = 0; return; } col = Sprites.Mix(col, u < .3 ? 0xFFFFFFFF : hot, Math.Max(0, .7 - u * 1.1)); al = Math.Min(1, fl * 2.2 * (.5 + r2));
        });
        for (int i = 0; i < 26; i++) { double r = Math.Clamp(u * 1.4 - Rnd(i, 5) * .4, 0, 1); if (r > 0) c.Rect(fx + (int)((Rnd(i, 6) - .5) * 60) * s, cy + (int)(20 - r * 58 * (.5 + Rnd(i, 7))) * s, s, s, i % 3 == 0 ? 0xFFFFFFFF : hot, 1 - r); }
    }

    // ---------- Ein Boss tritt auf ----------
    static readonly Dictionary<string, (float, float)[]> Stare = new() { ["slime"] = [(32, 36), (39.5f, 36)], ["ghost"] = [(35, 21), (40, 21)], ["golem"] = [(34, 21), (40.5f, 21)], ["mimic"] = [(33, 30), (46, 30)], ["lich"] = [(43, 18), (49, 18)], ["imp"] = [(39.5f, 17), (47.5f, 17)], ["dragon"] = [(35, 14.5f)], ["krabbe"] = [(37, 24), (44, 24)], ["kraken"] = [(40, 32), (51, 32)], ["drohne"] = [(37.5f, 30)], ["ritter"] = [(41, 18), (48, 18)], ["pflanze"] = [(34, 15), (43, 12), (52, 14)], ["spinne"] = [(26, 34), (31, 34)], ["kristall"] = [(42.5f, 30)], ["titan"] = [(39, 15.5f), (46, 15.5f)] };
    static (float X, float Y, uint C)[] EyesOf(Sprite sp, string id) => sp.Eyes.Length > 0 ? sp.Eyes : Stare.TryGetValue(id == "" || !Stare.ContainsKey(id) ? "titan" : id, out var l) ? l.Select(e => (e.Item1, e.Item2, 0xFFFF4040u)).ToArray() : [];
    /// <summary>Dunkelheit zieht auf, und hinter dem Boss ragt sein Schatten in den Himmel</summary>
    void Loom(Canvas c, Unit m, Terrain t, int s, int fx, int fy)
    {
        double u = G.EntranceT, roar = G.EntranceRoar, end = G.EntranceEnd, dark = Soft(u / .4) * (1 - Soft((u - end + .6) / .6)) * (G.EntranceFull ? .72 : .35) * (G.S.Set.FullFx ? 1 : .5); int bw = 4 * s, bh = 3 * s, top = fy - 72 * s;
        for (int y = Math.Max(0, top); y < fy + 3 * s; y += bh) { double v = Math.Clamp((y - top) / (26.0 * s), 0, 1); for (int x = fx - 190 * s; x < fx + 130 * s; x += bw) { double h = Math.Clamp(Math.Min(x - (fx - 190 * s), fx + 130 * s - x) / (60.0 * s), 0, 1), a = dark * Math.Round(v * h * 8) / 8; if (a > .02) c.Rect(x, y, bw, Math.Min(bh, fy + 3 * s - y), 0xFF0A0410, a); } }
        if (!G.EntranceFull || u > roar + .25) return; var d = m.Mob!; var sp = Sprites.Boss(d.Sprite, d.Hue, d.Sat, d.Light, 0); double sh = Soft((u - .15) / .7) * (1 - Soft((u - roar) / .25)); int k = s * 2; bool flip = false; int gx = fx - sp.W * k / 2, gy = fy - (sp.H - 1) * k + (int)((1 - Soft((u - .1) / 1.1)) * 30) * s;
        c.Glow(fx, fy - 34 * s, 58, 44, s, 0xFFB01828, .4 * sh); c.Bent(sp, gx, gy, k, flip, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) => { col = 0xFF14060F; al = .62 * sh * Math.Clamp(1.25 - py / (double)sp.H * .5, 0, 1); });
        double blink = u % .9 < .07 ? 0 : 1; foreach (var (ex, ey, _) in EyesOf(sp, d.Sprite)) { int ax = gx + (int)(ex * k), ay = gy + (int)(ey * k); c.Glow(ax, ay, 8, 6, s, 0xFFFF2020, .8 * sh * blink); c.Rect(ax - s, ay - s, 2 * s, 2 * s, 0xFFFFE0C0, sh * blink); }
    }
    /// <summary>Der Boss selbst: erst nur ein Umriss mit glühenden Augen, der näher stampft, dann das Brüllen</summary>
    void Arrive(Canvas c, Unit m, int fx, int fy, int s, int ms)
    {
        double u = G.EntranceT, roar = G.EntranceRoar; var d = m.Mob!; bool fine = G.S.Set.Smooth; int f = u < roar ? Fluent.Loop(G.Time * 5, 8, fine) : u < roar + .75 ? fine ? u < roar + .08 ? Fluent.Code(8, (u - roar) / .08) : u < roar + .18 ? Fluent.Code(9, (u - roar - .08) / .1) : 10 : 8 + (u < roar + .08 ? 0 : u < roar + .18 ? 1 : 2) : Fluent.Loop(G.Time * 7, 8, fine); var sp = Sprites.Boss(d.Sprite, d.Hue, d.Sat, d.Light, f); double off = 0, hop = 0;
        if (G.EntranceFull && u < roar) { double[] at = [.18, .55, .92, 1.3]; off = 48; for (int i = 0; i < 3; i++) { double p = Math.Clamp((u - at[i]) / (at[i + 1] - at[i]), 0, 1); off -= 16 * Soft(p); if (p is > 0 and < 1) hop = Math.Sin(p * Math.PI) * 5; } } else if (!G.EntranceFull && u < roar) off = 30 * (1 - Soft(u / roar));
        double seen = G.EntranceFull ? Soft(u / .5) : Soft(u / .25), jitter = u > roar && u < roar + .7 ? Math.Sin(u * 95) * 1.4 : 0; int x = fx + (int)(off + jitter) * s - sp.W * ms / 2, y = fy - (int)hop * s - (sp.H - 1) * ms; Shadow(c, fx + (int)off * s, fy, m.Giant ? 36 : 22, s, hop); int cy = y + sp.H * ms * 55 / 100;
        double lit = Soft((u - roar) / .14); if (lit > 0) c.Glow(fx, cy, 40, 32, s, 0xFFFF3A30, .5 * (1 - Soft((u - roar) / 1.3)) + .14);
        if (lit < 1) c.Bent(sp, x, y, ms, false, (int px, int py, ref double dx, ref double dy, ref uint col, ref double al) => { col = Sprites.Mix(0xFF0E0610, col, lit); al = seen; }); else c.Sprite(sp, x, y, ms, false, 1, Math.Max(0, .85 - (u - roar - .14) * 4));
        double eye = u < roar ? Soft((u - .1) / .3) * (u % 1.1 < .07 ? 0 : 1) : 1; foreach (var (ex, ey, ec) in EyesOf(sp, d.Sprite)) { int ax = x + (int)(ex * ms), ay = y + (int)(ey * ms); c.Glow(ax, ay, u < roar ? 7 : 10, u < roar ? 5 : 7, s, u < roar ? 0xFFFF2828 : ec, .8 * eye); if (u < roar) c.Rect(ax - s / 2, ay - s / 2, s, s, 0xFFFFD8C0, eye); }
        // Schallwellen des Brüllens
        double r = u - roar; if (r is > 0 and < .95) for (int w = 0; w < 5; w++) { double q = r * 1.7 - w * .16; if (q is <= 0 or >= 1) continue; double rad = 16 + q * 66; for (double an = 2.35; an < 3.95; an += .9 / rad) c.Rect(fx - 8 * s + (int)(Math.Cos(an) * rad) * s, cy - 6 * s + (int)(Math.Sin(an) * rad * .8) * s, s * (w % 2 + 1), s, w % 2 == 0 ? 0xFFFFE8D0 : 0xFFFF6048, .85 * (1 - q)); }
        if (r is > 0 and < .5) for (int i = 0; i < 22; i++) { double an = Math.PI + (Rnd(i, 3) - .5) * 1.6, l = 18 + r * 190 * (.4 + Rnd(i, 4)); c.Rect(fx + (int)(Math.Cos(an) * l) * s, cy + (int)(Math.Sin(an) * l * .7 + r * r * 60) * s, s * 2, s, 0xFFFFB080, 1 - r * 2); }
    }
    readonly Dictionary<string, (uint[] Px, int W, int H)> _plaques = new();
    static readonly PrivateFontCollection Fonts = LoadFont(); static PrivateFontCollection LoadFont()
    {
        var f = new PrivateFontCollection(); try { using var s = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Leistenhelden;component/schrift/Jersey10-Regular.ttf"))!.Stream; var b = new byte[s.Length]; s.ReadExactly(b); var p = System.Runtime.InteropServices.Marshal.AllocCoTaskMem(b.Length); System.Runtime.InteropServices.Marshal.Copy(b, 0, p, b.Length); f.AddMemoryFont(p, b.Length); } catch (Exception e) { Program.Log("Schrift: " + e.Message); } return f;
    }
    static Font Pixel(int px) => Fonts.Families.Length > 0 ? new Font(Fonts.Families[0], px, FontStyle.Regular, GraphicsUnit.Pixel) : new Font("Segoe UI", px * .7f, FontStyle.Bold, GraphicsUnit.Pixel);
    /// <summary>Dunkles Band mit großer Zeile, Zierlinien in der Farbe des Anlasses</summary>
    (uint[] Px, int W, int H) Plaque(string big, string small, uint col, int left)
    {
        string key = big + "|" + small + col + left; if (_plaques.TryGetValue(key, out var done)) return done; if (_plaques.Count > 12) _plaques.Clear(); using var f1 = Pixel(40); using var f2 = Pixel(20); int w1, w2; using (var tmp = new Bitmap(1, 1)) using (var g0 = Graphics.FromImage(tmp)) { g0.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; w1 = (int)g0.MeasureString(big, f1).Width; w2 = (int)g0.MeasureString(small, f2).Width; }
        int w = Math.Max(w1, w2) + 150 + left, h = small.Length > 0 ? 76 : 54; var px = Paint(w, h, g =>
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None; g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; for (int x = 0; x < w; x += 3) { double e = Math.Clamp(Math.Min(x, w - x) / 70.0, 0, 1); e = Math.Round(e * 8) / 8; using var bg = new SolidBrush(Color.FromArgb((int)(222 * e), 12, 7, 16)); g.FillRectangle(bg, x, 0, 3, h); using var ln = new SolidBrush(Color.FromArgb((int)(255 * e), Color.FromArgb((int)col))); g.FillRectangle(ln, x, 2, 3, 3); g.FillRectangle(ln, x, h - 5, 3, 3); }
            void Line(string s, Font f, float y, uint c) { float x = left + (w - left - g.MeasureString(s, f).Width) / 2; using var k = new SolidBrush(Color.FromArgb(255, 10, 5, 12)); foreach (var (dx, dy) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2), (2, 4), (0, 4) }) g.DrawString(s, f, k, x + dx, y + dy); using var b = new SolidBrush(Color.FromArgb((int)c)); g.DrawString(s, f, b, x, y); }
            Line(big, f1, 4, Sprites.Mix(col, 0xFFFFF4D8, .45)); if (small.Length > 0) Line(small, f2, 46, 0xFFF0E6DA);
        }); return _plaques[key] = (px, w, h);
    }
    void BossName(Canvas c, Unit m, Terrain t, int s, int fx, int fy)
    {
        double u = G.EntranceT - G.EntranceRoar - .12, left = G.EntranceEnd - G.EntranceT; if (!G.EntranceFull || u <= 0) return; string what = G.Run?.World != null ? "Weltboss" : G.Run != null ? "Herrscher des Dungeons" : G.S.Stage % 10 == 9 ? $"Herrscher von Akt {G.Act + 1}" : $"Wächter von Akt {G.Act + 1}"; var (px, w, h) = Plaque(m.Name, what, 0xFFE8404C, 0);
        int half = (int)(w / 2 * (1 - Math.Pow(1 - Math.Clamp(u / .35, 0, 1), 3))), x = Math.Clamp(fx - 74 * s - w / 2, 4, Math.Max(4, t.Width - w - 4)), y = Math.Max(2, fy - 70 * s); c.Fade(px, w, h, x, y, Math.Clamp(left / .35, 0, 1), w / 2 - half, w / 2 + half);
    }

    // ---------- Große Meldungen ----------
    readonly Queue<Herald> _heralds = new(); Herald? _herald; double _heraldT; public const double HeraldTime = 4.2; public double HeraldAt { get => _heraldT; set => _heraldT = value; }
    public void Announce(Herald h, double at) { _herald = h; _heraldT = at; }
    void Proclaim(Canvas c, Terrain t, int s)
    {
        if (_herald is not { } h) return; double u = _heraldT, a = Math.Clamp((HeraldTime - u) / .4, 0, 1); var (gp, gw, gh) = (h.Pic, h.Pic.W, h.Pic.H); int k = gh > 34 ? s : Math.Clamp(Math.Min(34 * s / Math.Max(1, gh), 38 * s / Math.Max(1, gw)), 1, 9 * s), pad = Math.Min(gw * k + 10, 150); var (px, w, bh) = Plaque(h.Title, h.Text, h.Color, pad); int x = Math.Clamp(t.Width / 2 - w / 2, 4, Math.Max(4, t.Width - w - 4)), y = Math.Max(6, t.GroundY - 60 * s), ix = x + 40 + pad / 2, iy = y + bh / 2;
        double open = 1 - Math.Pow(1 - Math.Clamp((u - .15) / .4, 0, 1), 3); double ray = Math.Clamp(u / .3, 0, 1) * a; for (int yy = -33; yy <= 33; yy++) for (int xx = -33; xx <= 33; xx++) { double r = Math.Sqrt(xx * xx + yy * yy); if (r is > 33 or < 3) continue; double v = Math.Sin(Math.Atan2(yy, xx) * 7 + u * 1.6); if (v > .15) c.Light(ix + xx * s, iy + yy * s, s, s, h.Color, .55 * ray * (1 - r / 33) * (v > .7 ? 1 : .6)); }
        c.Fade(px, w, bh, x, y, a, 0, (int)(w * open)); c.Glow(ix, iy, 24, 20, s, h.Color, .5 * ray); double zoom = u < .28 ? 1 + 1.4 * (1 - u / .28) : 1; int kk = Math.Max(1, (int)Math.Round(k * zoom)), bob = (int)Math.Round(Math.Sin(u * 3.2) * 1.5) * s; int top = Array.FindIndex(gp.Hi(1) ?? gp.Px, q => q != 0) / Math.Max(1, gp.GW); c.Sprite(gp, ix - gw * kk / 2, iy - gh * kk / 2 + bob, kk, false, a, Math.Max(0, 1 - u / .45));
        if (u is > .2 and < .7) { double q = (u - .2) / .5; int n = 90; for (int i = 0; i < n; i++) { double an = i * Math.Tau / n; c.Rect(ix + (int)(Math.Cos(an) * 46 * Math.Sqrt(q)) * s, iy + (int)(Math.Sin(an) * 34 * Math.Sqrt(q)) * s, s, s, 0xFFFFFFFF, 1 - q); } }
        uint[] conf = [h.Color, 0xFFFFE27A, 0xFFFFFFFF, 0xFFFF8AC0, 0xFF8CE0FF]; if (G.S.Set.FullFx) for (int i = 0; i < 64; i++) { double q = u - .25 - Rnd(i, 1) * .25; if (q is <= 0 or > 2.4) continue; double an = -Math.PI * (.08 + .84 * Rnd(i, 2)), v = 34 + 74 * Rnd(i, 3), dx = Math.Cos(an) * v * (1 - Math.Exp(-q * 2)) * 1.3, dy = Math.Sin(an) * v * (1 - Math.Exp(-q * 2.4)) * .62 + 17 * q * q; bool side = Math.Sin(q * 9 + i) > 0; c.Rect(ix + (int)dx * s, iy + (int)dy * s, side ? 2 * s : s, side ? s : 2 * s, conf[i % 5], Math.Clamp(2.4 - q, 0, 1) * a); }
    }
}
