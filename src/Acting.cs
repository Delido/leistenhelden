using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Bewegungsarten für Angriffe und Fertigkeiten. Jede hat sechs Bilder.</summary>
enum Motion { Hieb, Stich, Aufwärts, Rundum, Erheben, Stampfen, Zaubern, Wurf, Spalten, Doppelstich, Zielen, Bogen, Bogenregen, Schildstoß, Wall }

/// <summary>Wer kämpft wie? Reine Anzeige, das Spiel rechnet damit nicht.</summary>
static class Acting
{
    /// <summary>Winkel der Waffe, Hand zur Schulter, Neigung, hintere Hand zum Rumpf (NaN = bleibt)</summary>
    public readonly record struct Pose(double Deg, double X, double Y, double Lean, double Bx = double.NaN, double By = 0);
    const double N = double.NaN;
    static readonly Pose[][] Poses =
    [
        [new(35, 1, -7, -1), new(75, -1, -8, -1.6), new(20, 5, -2, 1.5), new(-45, 7, 4, 3), new(-70, 5, 7, 2.4), new(-30, 5, 5, 1)],
        [new(-42, -3, 4, -2), new(-45, -5, 4, -3), new(-45, 6, 1, 3), new(-45, 10, 1, 5), new(-45, 9, 2, 4), new(-30, 4, 5, 1)],
        [new(-95, 2, 8, 1), new(-115, 0, 9, 2), new(-60, 7, 5, 2.5), new(5, 8, -2, 0), new(55, 4, -7, -1.4), new(20, 3, 0, -.6)],
        [new(-40, 8, 3, 1), new(-50, 10, 3, 1.5), new(-45, 10, 3, 1.5), new(-50, 10, 2, 1.5), new(-45, 10, 3, 1.5), new(-30, 7, 5, .5)],
        [new(20, 3, 1, -.5), new(45, 3, -5, -1, -8, -2), new(45, 3, -9, -1.2, -9, -7), new(45, 3, -10, -1.2, -9, -8), new(45, 3, -9, -1, -9, -7), new(20, 4, 0, 0)],
        [new(45, 4, -7, -.6), new(45, 4, -9, -1.2), new(45, 6, -1, 2), new(45, 6, 3, 3), new(42, 6, 3, 2.6), new(15, 5, 4, 1)],
        [new(15, 6, -2, -.6), new(28, 5, -3, -1.4), new(0, 7, 1, 1.4), new(-28, 9, 1, 2.6, -2, 3), new(-26, 8, 2, 2, -2, 4), new(-10, 6, 3, .8)],
        [new(80, -3, -5, -2.4), new(115, -5, -4, -3.4), new(40, 3, -8, 1), new(-25, 9, -2, 4), new(-60, 9, 4, 3.4), new(-30, 5, 5, 1)],
        [new(80, 0, -8, -2.4, 0, -4), new(120, -2, -9, -3.4, -1, -5), new(50, 4, -8, 1, 4, -4), new(-60, 8, 5, 5, 7, 6), new(-82, 7, 8, 5.4, 6, 8), new(-60, 6, 7, 3, 4, 7)],
        [new(-45, -5, 4, -2), new(-45, 10, 0, 4), new(-40, -2, 4, 1, 9, 3), new(-45, 11, 2, 5), new(-60, 6, 4, 3, 10, 2), new(-30, 4, 5, 1)],
        [new(-40, 5, 2, 0), new(-45, 6, 1, .4), new(-38, 3, -1, -3), new(-32, 3, -1, -2.6), new(-42, 5, 1, -1), new(-40, 5, 3, 0)],
        [new(0, 3.5, 3.2, 0, -5, 5), new(0, 3.5, 3.2, -.8, -7, 5), new(0, 4, 3.2, .8, -1, 5), new(0, 4, 3.4, .6, -2, 5), new(-4, 3.5, 4, .4, -1, 6), new(0, 3.5, 3.4, 0, -1, 5)],
        [new(30, 3, 0, -.6, -3, 5), new(58, 1, -4, -2.4, -5, 6), new(55, 2, -5, -1.4, 0, 0), new(52, 2, -5, -1.2, -3, 3), new(35, 3, -2, -.6, -2, 4), new(10, 3.5, 2, 0, -1, 5)],
        [new(70, -2, 3, -2, -2, 4), new(80, -3, 2, -2.6, -3, 4), new(85, -3, 3, 3.4, 8, 3), new(85, -3, 3, 5, 11, 2), new(70, -2, 3, 4, 9, 3), new(20, 3, 5, 1, 0, 6)],
        [new(70, -1, 3, 0, 4, 4), new(60, -1, 3, -1, 6, 3), new(55, -1, 3, -1, 7, 2), new(55, -1, 3, -1, 7, 2), new(55, -1, 4, -1, 6, 3), new(10, 4, 5, 0, 0, 6)],
    ];
    public static Pose At(Motion m, int q) { var p = Poses[(int)m][q]; return p with { Lean = p.Lean * 1.35 }; }
    /// <summary>Schläge aus der Nähe: mit Ausfallschritt und viel Gewicht</summary>
    public static bool Melee(Motion m) => m is Motion.Hieb or Motion.Stich or Motion.Aufwärts or Motion.Rundum or Motion.Spalten or Motion.Doppelstich or Motion.Schildstoß or Motion.Wurf;
    static readonly double[] Hard = [-.5, -1.3, .8, 2.4, 2, .6], Calm = [.3, -.5, .4, .8, .5, .1], Lift = [1.2, -.4, -1.3, -1.4, -1, 0];
    /// <summary>Wie tief der Oberkörper geht: erst strecken, dann in den Schlag hinein</summary>
    public static double Drop(Motion m, int q, double part, bool fine)
    {
        var t = m == Motion.Erheben ? Lift : Melee(m) || m is Motion.Stampfen or Motion.Wall ? Hard : Calm; if (!fine) return t[q]; if (q == 0) return part < .5 ? t[0] * part * 2 : t[0] + (t[1] - t[0]) * (part * 2 - 1); double b = q < 5 ? t[q + 1] : 0; return t[q] + (b - t[q]) * part;
    }
    /// <summary>Haltung zwischen zwei Bildern. Der Anfang kommt aus der Ruhe, das Ende geht dorthin zurück.</summary>
    public static Pose At(Motion m, int q, double part, bool fine, int cls)
    {
        if (!fine) return At(m, q); Pose rest = cls == 1 ? new(0, 3.5, 3.2, 0) : new(cls is 2 or 3 or 6 or 8 ? -14 : -6, 3, 6.2, 0); if (q == 0) return part < .5 ? Mix(rest, At(m, 0), part * 2) : Mix(At(m, 0), At(m, 1), part * 2 - 1); return Mix(At(m, q), q < 5 ? At(m, q + 1) : rest, part);
        Pose Mix(Pose a, Pose b, double f)
        {
            double L(double x, double y) => x + (y - x) * f; double bx = N, by = 0; if (!double.IsNaN(a.Bx) || !double.IsNaN(b.Bx)) { double rx = cls == 1 ? -1 : -7.7, ry = cls == 1 ? 5 : 6.7; bx = L(double.IsNaN(a.Bx) ? rx : a.Bx, double.IsNaN(b.Bx) ? rx : b.Bx); by = L(double.IsNaN(a.Bx) ? ry : a.By, double.IsNaN(b.Bx) ? ry : b.By); }
            return new(L(a.Deg, b.Deg), L(a.X, b.X), L(a.Y, b.Y), L(a.Lean, b.Lean), bx, by);
        }
    }
    static readonly double[] Fast = [0, .1, .24, .34, .5, .76, 1], Slow = [0, .06, .2, .28, .5, .82, 1];
    /// <summary>Wie weit ist es vom Bild q zum nächsten? Nach dem Treffer bleibt die Haltung kurz stehen, damit der Schlag Wucht behält.</summary>
    public static double Part(double u, int q, bool skill) { var t = skill ? Slow : Fast; double f = Math.Clamp((u - t[q]) / (t[q + 1] - t[q]), 0, .999); return q is 3 or 4 ? Math.Max(0, (f - .3) / .7) : f; }
    static readonly Motion[] Basic = [Motion.Hieb, Motion.Bogen, Motion.Zaubern, Motion.Wurf, Motion.Stich, Motion.Spalten, Motion.Aufwärts, Motion.Zielen, Motion.Stampfen];
    // je Klasse: drei Fertigkeiten, dann die Superfähigkeit beider Wege
    static readonly Motion[][] Skills =
    [
        [Motion.Schildstoß, Motion.Rundum, Motion.Wall, Motion.Erheben, Motion.Aufwärts], [Motion.Bogenregen, Motion.Bogen, Motion.Bogenregen, Motion.Bogen, Motion.Bogenregen], [Motion.Wurf, Motion.Stich, Motion.Stampfen, Motion.Erheben, Motion.Erheben],
        [Motion.Erheben, Motion.Stampfen, Motion.Erheben, Motion.Erheben, Motion.Stampfen], [Motion.Doppelstich, Motion.Rundum, Motion.Aufwärts, Motion.Doppelstich, Motion.Stich], [Motion.Rundum, Motion.Spalten, Motion.Erheben, Motion.Erheben, Motion.Spalten],
        [Motion.Erheben, Motion.Zielen, Motion.Wurf, Motion.Stampfen, Motion.Rundum], [Motion.Wurf, Motion.Stampfen, Motion.Erheben, Motion.Zielen, Motion.Wurf], [Motion.Erheben, Motion.Stampfen, Motion.Wall, Motion.Stampfen, Motion.Erheben],
    ];
    /// <param name="k">-1 normaler Angriff, 0 bis 2 Fertigkeit, 3 Superfähigkeit</param>
    public static Motion Of(int cls, int k, int path) => k < 0 ? Basic[cls] : Skills[cls][k < 3 ? k : 2 + Math.Max(1, path)];
    /// <summary>Bildnummer 16 bis 21 ist der normale Angriff, danach kommen alle Bewegungen der Reihe nach</summary>
    public static int Frame(Motion m, int q) => 22 + (int)m * 6 + q;
    public static (Motion M, int Q) Read(int cls, int frame) => frame < 22 ? (Basic[cls], frame - 16) : ((Motion)((frame - 22) / 6), (frame - 22) % 6);
    public static int Step(double u, bool skill) => skill ? u switch { < .06 => 0, < .2 => 1, < .28 => 2, < .5 => 3, < .82 => 4, _ => 5 } : u switch { < .1 => 0, < .24 => 1, < .34 => 2, < .5 => 3, < .76 => 4, _ => 5 };
    /// <summary>Hand und Richtung der Waffe im Bild der Figur</summary>
    public static (double X, double Y, double An) Grip(Motion m, int q, double part = 0, bool fine = false, int cls = 0) { var p = At(m, q, part, fine, cls); return (18 + p.Lean + 6 + p.X + Chibi.Ox, 11.8 + Drop(m, q, part, fine) + p.Y + Chibi.Oy, (m is Motion.Bogen or Motion.Bogenregen ? p.Deg : 45 + p.Deg) * Math.PI / 180); }
}

sealed partial class Game
{
    /// <summary>Startet die Bewegung zu einer Fertigkeit. Eine Superfähigkeit lässt sich nicht stören.</summary>
    void Perform(Unit h, int k, float x) { if (!Visual || h.Act == 3 && h.ActT < 1.1 && k != 3) return; h.Act = k; h.ActT = 0; h.ActX = x; h.ActMax = k < 3 ? .8 : h.Cls == 4 && h.Save!.Path == 1 ? 2.5 : 1.35; }
    void After(double t, Action a) => _later.Add((Time + t, a));
}

sealed partial class Renderer
{
    int PX(double x) => (int)Math.Round(x * G.T.Scale); int PY(double y) => G.T.GroundY - (int)Math.Round(y * G.T.Scale);
    readonly record struct Stance(int Frame, double Dx, double Dy, bool Turn, double Alpha, int Echo, Motion M, double U, int Q, double Part, bool Fine);
    /// <summary>Haltung und Bewegung eines Helden, der gerade angreift oder eine Fertigkeit wirkt</summary>
    Stance? Playing(Unit h, int dir)
    {
        bool skill = h.Act >= 0; if (!skill && h.Swing <= 0) return null; int path = h.Save!.Path; double u = skill ? Math.Clamp(h.ActT / h.ActMax, 0, 1) : h.SwingAt; var m = Acting.Of(h.Cls, h.Act, path); int q = Acting.Step(u, skill); bool fine = G.S.Set.Smooth; double part = fine ? Math.Floor(Acting.Part(u, q, skill) * 4) / 4 : 0; double dx = 0, dy = 0, a = 1; bool turn = false; int echo = 0; float gap = (h.ActX - h.X) * dir; double to = Math.Clamp(gap - 14, 0, 90);
        double Dash(double go, double hold, double back) => u < go ? Soft(u / go) : u < hold ? 1 : 1 - Soft((u - hold) / (back - hold));
        if (!skill) switch (m)
            {
                case Motion.Stich: dx = Math.Sin(Math.Pow(u, .7) * Math.PI) * 8; break; case Motion.Spalten: dy = u < .34 ? Math.Sin(u / .34 * Math.PI) * 7 : 0; dx = Math.Sin(Math.Pow(u, .6) * Math.PI) * 5; break; case Motion.Hieb: dx = Math.Sin(Math.Pow(u, .6) * Math.PI) * 4; break;
                case Motion.Zielen: dx = u is > .24 and < .8 ? -3 * (1 - (u - .24) / .56) : 0; break; case Motion.Zaubern: dy = Math.Sin(u * Math.PI) * 2; break;
            }
        else if (h.Cls == 4 && h.Act == 3 && path == 1)
        {   // Geisterstunde: springt von Gegner zu Gegner
            var foes = G.Mobs.Where(x => x.Alive).ToList(); int n = (int)(h.ActT / .22); double w = h.ActT / .22 - n; if (u < .9 && foes.Count > 0) { var f = foes[n * 7 % foes.Count]; turn = n % 2 == 1; dx = (f.X - h.X) * dir + (turn ? 13 : -13); dy = n % 3 * 4; a = w < .15 ? .3 : 1; q = w < .5 ? 1 : 3; part = fine ? w < .5 ? Math.Floor(w * 8) / 4 : 0 : 0; echo = 2; }
        }
        else switch (m)
            {
                case Motion.Doppelstich or Motion.Stich when h.Cls == 4: if (u is > .1 and < .74) { dx = gap + 13; turn = true; a = u < .16 ? .35 : 1; } else a = u < .1 ? 1 - u * 6 : u < .82 ? .4 : 1; break;   // steht plötzlich hinter dem Ziel
                case Motion.Schildstoß: dx = Dash(.24, .4, .9) * Math.Min(26, to + 6); echo = u < .45 ? 2 : 0; break;
                case Motion.Rundum: turn = u < .84 && (int)(u * (h.Cls == 5 ? 14 : 10)) % 2 == 1; dx = h.Cls == 5 ? Math.Sin(u * Math.PI) * Math.Min(34, to + 12) : Math.Sin(u * Math.PI) * 9; dy = Math.Sin(u * Math.PI) * 3; echo = 1; break;
                case Motion.Spalten: dy = u < .3 ? Math.Sin(u / .3 * Math.PI) * 24 : 0; dx = Dash(.3, .6, 1) * Math.Min(40, to + 4); echo = u < .3 ? 2 : 0; break;
                case Motion.Erheben: dy = Math.Sin(Math.Min(1, u * 1.15) * Math.PI) * (h.Cls is 2 or 3 or 6 or 8 ? 7 : 3); break;
                case Motion.Stampfen: dy = u < .28 ? Math.Sin(u / .28 * Math.PI) * 6 : 0; break;
                case Motion.Aufwärts: dy = u is > .2 and < .7 ? Math.Sin((u - .2) / .5 * Math.PI) * 11 : 0; dx = Dash(.25, .5, .95) * Math.Min(22, to + 4); echo = 1; break;
                case Motion.Zielen: dx = u is > .2 and < .8 ? -4 * (1 - (u - .2) / .6) : 0; break; case Motion.Bogenregen: dy = Math.Sin(u * Math.PI) * 5; break; case Motion.Stich: dx = Dash(.24, .45, .95) * 6; break;
            }
        int f0 = Acting.Frame(m, q); return new(fine ? Fluent.Code(f0, part) : f0, dx, dy, turn, a, echo, m, u, q, part, fine);
    }
    /// <summary>Was zur Bewegung gehört: Waffenspur, Licht an der Spitze, Kreis am Boden. fx, fy = Fußpunkt der gezeichneten Figur</summary>
    void Flourish(Canvas c, Unit h, Stance p, int fx, int fy, int s, int face)
    {
        bool skill = h.Act >= 0; var way = h.Save!.Path > 0 ? Ways.Of(h.Cls, h.Save.Path).Color : 0; uint col = !skill ? Game.ShotColor(h) : h.Act == 3 ? way : Data.Classes[h.Cls].Skills[h.Act].Color; double u = p.U;
        (int X, int Y) To(double x, double y) => (fx + (int)Math.Round((x - Chibi.W / 2.0) * face) * s, fy + (int)Math.Round(y - Chibi.H + 1) * s); var (gx, gy, an) = Acting.Grip(p.M, p.Q, p.Part, p.Fine, h.Cls); var tip = To(gx + Math.Cos(an) * 17, gy - Math.Sin(an) * 17);
        // Spur der Klinge zwischen dem letzten und diesem Bild
        if (p.Q is 2 or 3 or 4 && p.M is Motion.Hieb or Motion.Aufwärts or Motion.Wurf or Motion.Spalten)
        {
            var (ox, oy, oa) = Acting.Grip(p.M, p.Q - 1); int n = 26; double part = skill ? 1 : .75; for (int i = 0; i <= n; i++) { double f = i / (double)n, w = oa + (an - oa) * f, bx = ox + (gx - ox) * f, by = oy + (gy - oy) * f; for (int k = 0; k < 6; k++) { double l = 19 - k * 1.3; var t = To(bx + Math.Cos(w) * l, by - Math.Sin(w) * l); c.Light(t.X, t.Y, s, s, k < 2 ? 0xFFFFFFFF : col, part * f * (1 - k / 6.0) * (p.Q == 4 ? .4 : 1)); } }
        }
        if (!skill) { if (p.M is Motion.Zaubern or Motion.Stampfen && u < .5) c.Glow(tip.X, tip.Y, 5 + 6 * u, 5 + 6 * u, s, col, .7); if (p.M == Motion.Zielen && p.Q is 2 or 3) { c.Glow(tip.X, tip.Y, 9, 8, s, 0xFFFFC860, .8); for (int i = 0; i < 6; i++) c.Rect(tip.X + face * (int)(Rnd(i, 1) * 9) * s, tip.Y + (int)((Rnd(i, 2) - .5) * 7) * s, s, s, i % 2 == 0 ? 0xFFFFFFFF : 0xFFFFC860); } return; }
        double on = Math.Sin(Math.Min(1, u * 1.1) * Math.PI); double big = h.Act == 3 ? 1.6 : 1;
        switch (p.M)
        {
            case Motion.Erheben:   // Runenkreis am Boden, Kugel an der Spitze, Funken steigen hinein
                for (int i = 0; i < 56; i++) { double w = i * Math.Tau / 56 + u * 3; if (i % 7 is 5 or 6) continue; double r = 17 * big * Math.Min(1, u * 5); c.Rect(fx + (int)(Math.Cos(w) * r) * s, fy + (int)(p.Dy + Math.Sin(w) * r * .28) * s, s, s, i % 7 == 0 ? 0xFFFFFFFF : col, on); if (i % 14 == 0) c.Light(fx + (int)(Math.Cos(w) * r) * s, fy + (int)(p.Dy + Math.Sin(w) * r * .28 - 14) * s, s, 14 * s, col, .5 * on); }
                c.Glow(tip.X, tip.Y, 15 * big * on, 14 * big * on, s, col, .85); int o = (int)(4 * big * on); for (int y = -o; y <= o; y++) { int ww = (int)Math.Sqrt(o * o - y * y); c.Rect(tip.X - ww * s, tip.Y + y * s, (2 * ww + 1) * s, s, Math.Abs(y) < o / 2 ? 0xFFFFFFFF : Sprites.Mix(col, 0xFFFFFFFF, .5), .95); }
                for (int i = 0; i < 8; i++) { double w = i * Math.PI / 4 + u * 4, l = (9 + 7 * Math.Sin(u * 20 + i)) * big * on; for (double k = o + 1; k < l; k++) c.Light(tip.X + (int)(Math.Cos(w) * k) * s, tip.Y + (int)(Math.Sin(w) * k) * s, s, s, col, .9 * (1 - k / l)); }
                for (int i = 0; i < 14; i++) { double f = (u * 2.4 + Rnd(i, 4)) % 1, r = (1 - f) * 26; double w = Rnd(i, 5) * 6.28 + f * 3; c.Rect(tip.X + (int)(Math.Cos(w) * r) * s, tip.Y + (int)(Math.Sin(w) * r) * s, s, s, i % 3 == 0 ? 0xFFFFFFFF : col, f * on); } break;
            case Motion.Stampfen: if (u > .26) { double q = (u - .26) / .74; for (int i = -30; i <= 30; i++) { double hh = (7 * big + 6 * Rnd(i, h.Cls)) * Math.Max(0, 1 - Math.Abs(Math.Abs(i) - q * 30) / 7); c.Light(fx + (10 * face + i) * s, fy - (int)hh * s, s, (int)hh * s, col, 1 - q); } c.Glow(fx + 10 * face * s, fy, 20 * big, 7, s, col, .8 * (1 - q)); } else c.Glow(tip.X, tip.Y, 13 * big, 13 * big, s, col, u * 3); break;
            case Motion.Rundum: for (int arm = 0; arm < 2; arm++) for (int i = 0; i < 34; i++) { double w = u * 26 + arm * Math.PI - i * .06, r = 21 + 3 * Math.Sin(u * 30); c.Rect(fx + (int)(Math.Cos(w) * r) * s, fy - (int)(13 - Math.Sin(w) * r * .34) * s, s, 2 * s, i < 6 ? 0xFFFFFFFF : col, on * (1 - i / 34.0)); } if (h.Cls == 5) for (int i = 0; i < 40; i++) { double y = i * .85, w = u * 34 + i * .7, r = 6 + y * .5; c.Rect(fx + (int)(Math.Cos(w) * r) * s, fy - (int)y * s, 2 * s, s, i % 3 == 0 ? 0xFFFFE8D0 : col, .7 * on); } break;
            case Motion.Schildstoß: if (u is > .1 and < .5) { int bx = fx + face * 15 * s; for (int i = -9; i <= 9; i++) c.Rect(bx + face * (int)(6 - i * i * .07) * s, fy - (14 + i) * s, 2 * s, s, Math.Abs(i) < 5 ? 0xFFFFFFFF : col, 1 - Math.Abs(u - .3) * 4); c.Glow(bx, fy - 14 * s, 12, 13, s, col, .7); } break;
            case Motion.Zielen: if (u is > .18 and < .55) { double q = (u - .18) / .37; c.Glow(tip.X, tip.Y, 14 * (1 - q) + 3, 12 * (1 - q) + 3, s, col, .9); for (int i = 0; i < 12; i++) { double w = (Rnd(i, 6) - .5) * 1.5, r = 5 + 18 * q * Rnd(i, 7); c.Rect(tip.X + face * (int)(Math.Cos(w) * r) * s, tip.Y + (int)(Math.Sin(w) * r) * s, 2 * s, s, i % 2 == 0 ? 0xFFFFFFFF : col, 1 - q); } } break;
            case Motion.Bogen or Motion.Bogenregen: { var g = To(gx + Math.Cos(an) * 6, gy - Math.Sin(an) * 6); if (u < .24) { c.Glow(g.X, g.Y, 6 + 30 * u, 6 + 30 * u, s, col, .8); for (int i = 0; i < 10; i++) { double w = Rnd(i, 3) * 6.28, r = (1 - u * 4) * 20; c.Rect(g.X + (int)(Math.Cos(w) * r) * s, g.Y + (int)(Math.Sin(w) * r) * s, s, s, col); } } else if (u < .6) { double q = (u - .24) / .36; for (int i = 0; i < 22; i++) { double l = 4 + q * 44 + i; c.Light(g.X + face * (int)(Math.Cos(an) * l) * s, g.Y - (int)(Math.Sin(an) * l) * s, s, s, i > 18 ? 0xFFFFFFFF : col, (1 - q) * i / 22); } } break; }
            case Motion.Wall: c.Glow(fx + face * 9 * s, fy - 13 * s, 17, 18, s, col, .6 * on); break;
            case Motion.Doppelstich or Motion.Stich when h.Cls == 4: foreach (double at in new[] { .1, .74 }) { double q = (u - at) / .24; if (q is <= 0 or >= 1) continue; int ax = at < .5 ? PX(h.X) : fx; for (int i = 0; i < 12; i++) { double w = Rnd(i, 1) * 6.28, r = 4 + 12 * q; int b = 1 + (int)(2.5 * (1 - q)); c.Rect(ax + (int)(Math.Cos(w) * r) * s, fy - (int)(12 + Math.Sin(w) * r) * s, b * s, b * s, i % 3 == 0 ? col : 0xFF4A3A60, 1 - q); } } goto default;
            default: if (p.Q is 3 or 4 && p.M is Motion.Stich or Motion.Doppelstich) for (int i = 0; i < 26; i++) c.Light(tip.X + face * (i - 12) * s, tip.Y, s, s * (i > 20 ? 1 : 2), i > 18 ? 0xFFFFFFFF : col, i / 26.0); break;
        }
    }
    /// <summary>Superfähigkeit: Rundum wird es dunkel, Lichtstreifen schießen auf den Helden zu, sein Name steht darüber</summary>
    void Spotlight(Canvas c, Unit h, int s)
    {
        double u = h.ActT; if (u > 1.35) return; double a = Soft(u / .12) * (1 - Soft((u - .85) / .5)); uint col = Ways.Of(h.Cls, h.Save!.Path).Color; int fx = PX(h.X), fy = PY(G.T.At(h.X)), cy = fy - 16 * s; if (G.S.Set.FullFx)
        {
            int bw = 4 * s, bh = 4 * s; for (int y = fy - 64 * s; y < fy; y += bh) for (int x = fx - 130 * s; x < fx + 130 * s; x += bw) { double dx = (x - fx) / (130.0 * s), dy = (y - cy) / (62.0 * s), d = Math.Sqrt(dx * dx + dy * dy), v = Math.Round(Math.Clamp((1 - d) * 2.2, 0, 1) * 8) / 8; if (v > .05) c.Rect(x, y, bw, bh, 0xFF07040E, .58 * a * v); }
            for (int i = 0; i < 26; i++) { double w = Rnd(i, 21) * Math.Tau, f = (u * 2.6 + Rnd(i, 22)) % 1, r = 24 + (1 - f) * 74, l = 7 + 13 * Rnd(i, 23); for (double k = 0; k < l; k++) c.Light(fx + (int)(Math.Cos(w) * (r + k)) * s, cy + (int)(Math.Sin(w) * (r + k) * .6) * s, s, s, k < 3 ? 0xFFFFFFFF : col, a * f * (1 - k / l)); }
            for (int x = -13; x <= 13; x++) c.Light(fx + x * s, fy - 64 * s, s, 64 * s, Math.Abs(x) < 4 ? 0xFFFFFFFF : col, .5 * a * (1 - Math.Abs(x) / 14.0)); c.Glow(fx, cy, 30, 26, s, col, .6 * a);
        }
    }
    void UltName(Canvas c, Terrain t, int s)
    {
        if (G.Entrance != null || _herald != null || G.Heroes.Where(h => h.Act == 3 && h.Alive && h.Save!.Path > 0 && h.ActT < 1.35).MinBy(h => h.ActT) is not { } h) return; var w = Ways.Of(h.Cls, h.Save!.Path); var (px, ww, hh) = Plaque(w.Ult, "", w.Color, 0); double u = h.ActT; int half = (int)(ww / 2 * (1 - Math.Pow(1 - Math.Clamp(u / .18, 0, 1), 3)));
        c.Fade(px, ww, hh, Math.Clamp(PX(h.X) - ww / 2, 4, Math.Max(4, t.Width - ww - 4)), Math.Max(2, PY(h.Y) - 68 * s), Math.Clamp((1.3 - u) / .3, 0, 1), ww / 2 - half, ww / 2 + half);
    }
}
