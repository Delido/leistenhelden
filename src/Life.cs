using System;

namespace Leistenhelden;

/// <summary>Haltung des ganzen Körpers, wenn gerade nicht angegriffen wird. Hände zur Schulter, Füße zum festen Stand.</summary>
/// <param name="Drop">Oberkörper tiefer (+) oder höher (-)</param>
/// <param name="Deg">Winkel der Waffe</param>
/// <param name="X">Waffenhand zur Schulter</param>
/// <param name="Bx">Hintere Hand, Abweichung von der Ruhe</param>
/// <param name="Front">Vorderer Fuß, Abweichung vom Stand</param>
readonly record struct Rig(double Drop, double Lean, double Head, double Nod, double Deg, double X, double Y, double Bx, double By, double Front, double Lift, bool Blink);

/// <summary>Atmen, Laufen, Gesten, Jubeln und Zurückzucken: jede Klasse bewegt sich anders. Reine Anzeige.</summary>
static class Life
{
    /// <summary>Ab hier liegen die Bilder: 16 für die Geste, 8 für Laufen mit erhobener Waffe, 4 fürs Zurückzucken</summary>
    public const int Gesture = 120, Cheer = 140, Flinch = 150, Run = 160, RunCheer = 170, Fly = 180; public const double GestureTime = 2.6, CheerTime = 1.1, FlinchTime = .26;
    /// <summary>Ruhe je Klasse: wie tief der Atem geht und wie weit die Waffe mitgeht</summary>
    static readonly (double Bob, double Deg)[] Rest = [(.8, 1.5), (.7, 2), (.6, 1.5), (.6, 1.5), (.9, 3), (1.1, 2.5), (.7, 2), (.8, 2.5), (.6, 1.5)];
    /// <summary>Bilder je Sekunde beim Atmen: ein Atemzug dauert gut drei Sekunden, im Kampf knapp zwei</summary>
    public const double Calm = 2.5, Tense = 4.5;
    /// <summary>Gang je Klasse: Schrittweite, Fußhöhe, Hüpfen, Neigung, Armschwung, Winkel der Waffe und wie weit sie schwingt, Hand</summary>
    static readonly (double Stride, double Lift, double Bob, double Lean, double Arm, double Deg, double Swing, double X, double Y)[] Gait =
    [
        (5.8, 1.5, 1, 1, 1.6, -4, 3, 3, 6.2), (6, 1.7, 1, 1.3, .6, -4, 3, 3.5, 3.4), (4.8, 1.1, .7, .6, 1.6, 6, 4, 3.6, 5), (4.8, 1.1, .7, .7, 1.6, -10, 4, 3, 6), (6.4, 1.3, .6, 2.4, 2.2, -52, 4, .5, 6.4),
        (6.2, 2, 1.3, 1.1, 2.6, 38, 4, 3.4, 4.4), (4.8, 1, .6, 1.6, 1.2, -4, 4, 3.4, 5.4), (5.8, 1.5, 1.1, .8, 2.4, -12, 6, 3, 6.4), (5, 1.1, .8, .9, 1.6, 8, 4, 3.6, 5),
    ];
    public static (double Stride, double Lift, double Arm) Walk(int cls) => (Gait[cls].Stride, Gait[cls].Lift, Gait[cls].Arm);
    /// <summary>Rennen je Klasse: Schrittweite, wie hoch das Knie kommt, Federn, Neigung, Armschwung, Ausschlag der Waffe, Wiegen zur Seite und höchstens so viele Bilder je Sekunde</summary>
    static readonly (double Stride, double Knee, double Bob, double Lean, double Arm, double Swing, double Rock, double Beat)[] Dash =
    [
        (6, 4.4, 2, .5, 2.2, 9, .3, 16), (7.2, 5.4, 2.2, 1.2, 3.4, 7, 0, 20), (5, 3.6, 1.3, .4, 2.4, 7, .3, 19), (5, 3.4, 1.2, .5, 2.2, 8, .2, 18), (7.4, 4.6, 1, 3, 1.5, 5, 0, 23),
        (7, 6, 3, 1, 3.8, 20, .6, 18), (5, 0, 1, .8, .8, 5, 0, 8), (5, 4.6, 1.9, .3, 3.2, 14, 1.1, 20), (6, 4, 1.8, .7, 2.6, 9, .4, 17),
    ];
    /// <summary>Der Nekromant rennt nicht, er schwebt</summary>
    public const int Ghost = 6;
    public static double Arm(int cls, int mode) => mode == 0 ? Gait[cls].Arm : cls == 0 ? 1.1 : Dash[cls].Arm;   // der Schild bleibt vorne
    public static double Beat(int cls, int mode) => mode == 0 ? 22 : Dash[cls].Beat;
    static double Reach(int cls, int mode) => mode == 0 ? Gait[cls].Stride : Dash[cls].Stride;
    /// <summary>So lange steht ein Fuß am Boden, als Anteil eines Doppelschritts</summary>
    const double Stand = .6, Push = .42, Leap = .25;   // beim Rennen kürzer, dazwischen sind beide Füße in der Luft
    /// <summary>Bilder je Pixel Weg. Genau so viel, dass der stehende Fuß am Boden haftet.</summary>
    public static double Rate(int cls, int mode = 0) => 8 * (mode == 2 ? Leap : mode == 1 ? Push : Stand) / (2 * Reach(cls, mode));
    /// <summary>Ein Fuß im Schritt: aufsetzen, stehen, über die Zehen abrollen, nach vorne schwingen. u = 0 beim Aufsetzen, Tilt über 0 hebt die Ferse, unter 0 die Zehen</summary>
    public static (double X, double Up, double Tilt) Foot(int cls, double u, int mode = 0)
    {
        var g = Gait[cls]; u -= Math.Floor(u); double Ease(double v) { v = Math.Clamp(v, 0, 1); return v * v * (3 - 2 * v); }
        if (mode > 0)
        {
            if (cls == Ghost) return (-2.2 + .5 * Math.Sin(u * Math.Tau), 2.6, .7); var (stride, knee, _, _, _, _, _, _) = Dash[cls];
            double on = mode == 2 ? Leap : Push, high = mode == 2 ? 1.8 * Air(u) : 0; if (u < on) return (stride * (1 - 2 * u / on), 0, u < .06 ? -.15 * (1 - u / .06) : .8 * Ease((u - on / 2) / (on / 2)));
            double f = (u - on) / (1 - on); return ((stride + (mode == 2 ? 1.5 * Math.Sin(Math.PI * f) : 0)) * (2 * Ease(f) - 1), high + knee * Math.Sin(Math.PI * Math.Pow(f, .75)), .8 + .5 * Math.Sin(Math.PI * Math.Min(1, f * 1.6)) - .95 * Ease(f * 1.1));   // Ferse hoch, dann das Knie nach vorne
        }
        if (u < Stand) return (g.Stride * (1 - 2 * u / Stand), 0, u < .1 ? -.28 * (1 - u / .1) : .62 * Ease((u - .36) / (Stand - .36)));
        double s = (u - Stand) / (1 - Stand); return (g.Stride * (2 * Ease(s) - 1), 1.5 * g.Lift * Math.Sin(Math.PI * s), .62 - .9 * Ease(s * 1.15));
    }
    static double Home(int cls) => cls == 1 ? 0 : cls is 2 or 3 or 6 or 8 ? -14 : -6;
    static Rig Still(int cls) => new(0, 0, 0, 0, Home(cls), cls == 1 ? 3.5 : 3, cls == 1 ? 3.2 : 6.2, 0, 0, 0, 0, false);
    public static bool Walks(int frame) => Step(frame) >= 0;
    /// <summary>Schritt 0 bis 7 in einem der vier Läufe: gehen, jubelnd gehen, rennen, jubelnd rennen. Sonst -1</summary>
    public static int Step(int f) => f is >= 8 and < 16 ? f - 8 : f is >= Cheer and < Cheer + 8 ? f - Cheer : f is >= Run and < Run + 8 ? f - Run : f is >= RunCheer and < RunCheer + 8 ? f - RunCheer : f is >= Fly and < Fly + 8 ? f - Fly : -1;
    public static bool Joys(int f) => f is >= Cheer and < Cheer + 8 or >= RunCheer and < RunCheer + 8; public static bool Runs(int f) => f is >= Run and < Fly + 8;
    /// <summary>0 gehen, 1 rennen, 2 in weiten Sätzen fliegen</summary>
    public static int Mode(int f) => f >= Fly && f < Fly + 8 ? 2 : Runs(f) ? 1 : 0;
    /// <summary>Wie weit in der Luft, 0 bis 1, zwischen zwei Sätzen</summary>
    public static double Air(double u) { u = (u - Math.Floor(u)) % .5; return u < Leap ? 0 : Math.Sin(Math.PI * (u - Leap) / (.5 - Leap)); }

    public static Rig Of(int cls, int frame, double part)
    {
        if (frame is >= Gesture and < Gesture + 16) return Act(cls, frame - Gesture + part);
        if (frame is >= Flinch and < Flinch + 4)
        {
            double f = 1 - (frame - Flinch + part) / 4; f *= f; var q = Still(cls); return q with { Drop = 1.6 * f, Lean = -3.6 * f, Head = -1.6 * f, Nod = .8 * f, Deg = q.Deg + 26 * f, X = q.X + 1.5 * f, Y = q.Y - 2.4 * f, Bx = cls == 1 ? 0 : 2.4 * f, By = -2.6 * f, Front = 1.5 * f, Blink = f > .3 };
        }
        if (Walks(frame))
        {
            var g = Gait[cls]; bool joy = Joys(frame); double a = (Step(frame) + part) * Math.PI / 4, hop = .5 - .5 * Math.Cos(2 * a);
            double to = -Math.Cos(a); var w = new Rig(-.9 - g.Bob * hop * (joy ? 1.3 : 1), g.Lean, .4, .25 * hop, g.Deg + g.Swing * to, g.X + to * g.Arm * .5, g.Y - .3 * to, 0, 0, 0, 0, false);   // Arme pendeln hin und her, sie kreisen nicht
            if (Runs(frame))
            {
                var d = Dash[cls]; double air = Mode(frame) == 2 ? Air(a / Math.Tau) : .5 + .5 * Math.Cos(2 * (a - .46 * Math.Tau));
                if (cls == Ghost) w = w with { Drop = -2.4 - d.Bob * Math.Sin(a), Lean = d.Lean, Head = .5, Deg = g.Deg + d.Swing * Math.Sin(a), X = g.X + 1, Y = g.Y - 1, By = -1.5 - .6 * Math.Sin(a) };
                else w = w with { Drop = -1.7 - d.Bob * air, Lean = d.Lean + d.Rock * to, Head = .4 - d.Rock * to * .6, Nod = .35 * (1 - air), Deg = g.Deg + d.Swing * to, X = g.X - (cls == 4 ? 1.5 : 0) + to * d.Arm, Y = g.Y - 1 - .45 * d.Arm * Math.Max(0, to), Bx = cls == 4 ? -2.5 : .8, By = (cls == 0 ? -1 : -2) - .5 * Arm(cls, 1) * Math.Max(0, -to) };
                hop = air;
            }
            return !joy ? w : w with { Lean = Runs(frame) ? 1.6 : 0, Deg = (cls == 1 ? 25 : 42) + 9 * Math.Sin(2 * a), X = 3.4, Y = (cls switch { 1 => -6, 0 or 4 or 7 => -4.6, _ => -7 }) - hop, Bx = cls is 0 or 1 ? 0 : -1, By = cls is 0 or 1 ? 0 : -12 - hop };
        }
        {
            // Ruhiges Atmen: Alles hebt und senkt sich gemeinsam. Zeitversetztes Wiegen sähe aus, als kreisten die Figuren.
            var (bob, deg) = Rest[cls]; double b = .5 - .5 * Math.Cos((frame + part) * Math.PI / 4); var s = Still(cls); double tap = cls == 7 && frame is >= 3 and < 6 ? Math.Abs(Math.Sin((frame - 3 + part) * Math.PI * 2 / 3)) * 1.4 : 0;
            return s with { Drop = bob * b, Nod = .2 * b, Deg = s.Deg + deg * b, Lift = tap, Blink = frame == 7 && part < .5 };
        }
    }

    /// <summary>Stützstellen der Gesten: Zeit 0 bis 16, dann Winkel, Hand, Neigung, Tiefe, Kopf, Nicken, hintere Hand, Fuß</summary>
    static readonly double[][][] Keys =
    [
        // Ritter: salutiert mit dem Schwert vor dem Helm und verneigt sich
        [[3, 46, 4, -1.6, -.4, -.9, -.2, -.6, 1, -1.4, 0], [7, 48, 4, -2, -.6, -1, -.3, -.7, 1, -1.6, 0], [9, -34, 6, 4.4, 1.6, 1, .8, 1.4, -1, .6, 1.5], [12, -38, 6, 5, 1.9, 1.4, 1, 1.7, -1, .8, 1.5], [14, -12, 3.6, 6, .3, .2, .2, .2, 0, 0, 0]],
        // Waldläufer: hält die Hand über die Augen und späht
        [[3, -38, 2.5, 6, .6, 0, .4, 0, 5.4, -13.4, 0], [6, -40, 2.5, 6.4, 1.8, .6, 1.4, .4, 6.6, -12.8, 1], [9, -40, 2.5, 6.2, .6, 0, .2, 0, 5.2, -13.4, 1], [12, -38, 2.5, 6.4, 2, .8, 1.5, .4, 6.7, -12.6, 1], [14, -12, 3.2, 4, .4, 0, .3, 0, 1, -3, 0]],
        // Magier: lässt Funken um die Stabspitze tanzen
        [[3, 24, 4.4, -1, -.6, -.5, 0, -.6, 0, -2, 0], [6, 40, 4, -3.4, -1, -1, .4, -1, -2.4, -7, 0], [9, 18, 5.4, -3, -.4, -.8, .6, -.8, -3, -8, 0], [12, 38, 4, -3.4, -1, -1, .3, -1, -2.4, -7, 0], [14, 6, 3.6, 3, 0, 0, 0, 0, 0, -2, 0]],
        // Priester: faltet die Hände und verneigt sich
        [[3, 30, .6, 3, .6, .6, .6, .8, 9, -3, 0], [6, 38, .2, 2.6, 1.4, 1.4, 1, 1.8, 9.6, -3, 0], [11, 38, .2, 2.4, 1.2, 1.2, 1, 1.7, 9.6, -3.2, 0], [14, 4, 2.4, 5, .2, .2, .2, .2, 2, -1, 0]],
        // Schurke: wirbelt den Dolch durch die Finger
        [[2, 10, 4, 2, 0, .4, .2, .2, 0, 0, 0], [5, 364, 4.4, .4, -.5, -.4, .6, -.4, -1, -1.5, 0], [8, 718, 4, 2, .2, .5, .6, .3, 0, 0, 0], [11, 1070, 4.6, -.6, -.6, -.6, .6, -.6, -1, -1.5, 0], [13.5, 1086, 3.6, 4, .4, .3, .2, .2, 0, 0, 0]],
        // Berserker: brüllt und reißt die Arme hoch
        [[3, 10, 2, 5, 2, 2.6, 1, 1.6, 3, 1, 0], [5, 66, 5, -7.6, -2.4, -1.4, -.6, -1.6, -3, -13, 2], [7, 58, 5.4, -8.4, -2.8, -.6, -.9, -1.4, -3.6, -14, 2], [9, 68, 5, -7.6, -2.4, -1.4, -.5, -1.7, -3, -13, 2], [11, 58, 5.4, -8.2, -2.6, -.6, -.8, -1.3, -3.4, -14, 2], [13.5, 10, 4, 2, 0, 1, 0, .4, 0, -4, 1]],
        // Nekromant: kichert über eine grüne Flamme in der Hand
        [[3, -20, 3, 6, -.4, 0, .4, .3, 1, -7, 0], [5, -18, 3, 5.6, -1, -.8, -.4, -.7, .6, -8, 0], [6.3, -20, 3, 6, -.6, .8, 0, .4, .6, -7.4, 0], [7.6, -18, 3, 5.6, -1, -.8, -.4, -.7, .6, -8, 0], [8.9, -20, 3, 6, -.6, .8, 0, .4, .6, -7.4, 0], [10.2, -18, 3, 5.6, -1, -.8, -.4, -.7, .6, -8, 0], [13.5, -16, 3, 6, 0, 0, .2, 0, .4, -4, 0]],
        // Ingenieur: klopft mit dem Schlüssel in die Hand
        [[2.5, 50, 3, 1, 0, 0, .4, .4, 9, -2, 0], [4, 8, 4, 2.6, .5, .6, .8, .8, 9.4, -1.4, 0], [6, 54, 3, .6, 0, 0, .4, .2, 9, -2, 0], [7.5, 8, 4, 2.6, .5, .6, .8, .8, 9.4, -1.4, 0], [9.5, 54, 3, .6, 0, 0, .4, .2, 9, -2, 0], [11, 8, 4, 2.6, .5, .6, .8, .8, 9.4, -1.4, 0], [14, -4, 3.2, 5, 0, 0, 0, 0, 2, -1, 0]],
        // Druide: streckt die Hand aus, ein Schmetterling setzt sich darauf
        [[3, 20, 3.4, 4, -.4, 0, -.6, 0, -2.4, -6, 0], [6, 24, 3.4, 3.8, -.8, -.4, -1.2, -.4, -3.4, -7.4, 0], [10, 24, 3.4, 4, -.7, .3, -1.2, .2, -3.4, -6.8, 0], [13.5, 2, 3, 5.4, 0, 0, -.2, 0, -1, -2, 0]],
    ];
    static Rig Act(int cls, double t)
    {
        var s = Still(cls); double end = cls == 4 ? 1074 : s.Deg; double[] a = [0, s.Deg, s.X, s.Y, 0, 0, 0, 0, 0, 0, 0], b = [16, end, s.X, s.Y, 0, 0, 0, 0, 0, 0, 0];
        foreach (var k in Keys[cls]) if (k[0] <= t) a = k; else { b = k; break; }
        double f = (t - a[0]) / (b[0] - a[0]); f = f * f * (3 - 2 * f); double L(int i) => a[i] + (b[i] - a[i]) * f; return new(L(5), L(4), L(6), L(7), L(1), L(2), L(3), L(8), L(9), L(10), 0, cls switch { 3 => t is > 4.5 and < 12.5, 5 => false, _ => t is > 9 and < 9.6 });
    }
    /// <summary>Was zur Geste gehört: Funken, Flamme, Schmetterling. tx, ty = Waffenspitze, hx, hy = hintere Hand</summary>
    public static void Extras(Brush4 b, int cls, double t, double tx, double ty, double hx, double hy)
    {
        double on = Math.Clamp(Math.Min(t - 3, 13.5 - t), 0, 1); if (on <= 0) return;
        switch (cls)
        {
            case 2: for (int i = 0; i < 6; i++) { double a = t * .9 + i * Math.Tau / 6, r = 4.6 * on; uint c = (i % 3) switch { 0 => 0xFFFFFFFF, 1 => 0xFF7DE8FF, _ => 0xFFD79AFF }; b.Dot(tx + Math.Cos(a) * r, ty + Math.Sin(a) * r * .8, c); } break;
            case 3: for (int i = 0; i < 3; i++) { double f = (t * .13 + i / 3.0) % 1; double x = tx - 6 + i * 4 + Math.Sin(t + i) * 1.2, y = 4 - f * 12; b.Dot(x, y, 0xFFFFF0A0, 1, 3); b.Dot(x - 1, y + 1, 0xFFFFD65A, 3); } break;
            case 6: for (int i = 0; i < 7; i++) b.Dot(hx - 1 + Math.Round(Math.Sin(t * 2.4 + i * .8) * i * .28), hy - 2 - i * on, i < 2 ? 0xFFE8FFC0 : i < 5 ? 0xFF8CFF5A : 0xFF3E9C4A, i < 4 ? 3 : i < 6 ? 2 : 1); break;
            case 7: foreach (double at in new[] { 4, 7.5, 11 }) if (t - at is >= 0 and < 1 and var q) for (int i = 0; i < 5; i++) { double a = -Math.PI * (i + .5) / 5; b.Dot(hx + 1 + Math.Cos(a) * (3 + q * 4), hy - 2 + Math.Sin(a) * (3 + q * 4), i % 2 == 0 ? 0xFFFFFFFF : 0xFFFFD65A); } break;
            case 8: { double f = Math.Clamp((t - 3) / 3, 0, 1), x = hx - 1 - (1 - f) * 7 + Math.Sin(t * 1.7) * (1 - f) * 3, y = hy - 3 - (1 - f) * 8; int w = (int)(t * 2) % 2; b.Dot(x - (w == 0 ? 2 : 1), y - 2, 0xFFFFB0E0, w == 0 ? 2 : 1, 2); b.Dot(x + 1, y - 2, 0xFFFF7AC8, w == 0 ? 2 : 1, 2); b.Dot(x, y - 2, Brush4.K, 1, 3); } break;
        }
    }

    /// <summary>Bild für einen Helden, der nichts zu tun hat: meist Atmen, ab und zu seine Geste. Jeder hat seinen eigenen Takt.</summary>
    /// <param name="rare">So viel seltener kommt die Geste. Am Lagerfeuer soll nicht ständig einer herumfuchteln</param>
    public static int Idle(double time, int cls, bool fine, int seed = 0, double rare = 1)
    {
        double round = (8.5 + cls * .7) * rare, at = (time + 2.5 + seed * 2.3 + cls * 1.9) % round - (round - GestureTime); if (at < 0) return Fluent.Loop(time * Calm + seed * 3, 8, fine, 2);
        double t = Math.Min(15.99, at / GestureTime * 16); return fine ? Fluent.Code(Gesture + (int)t, Math.Floor(t % 1 * 2) / 2) : Gesture + (int)t;
    }
    public static int At(int from, int count, double u, bool fine) { double t = Math.Clamp(u, 0, .999) * count; return fine ? Fluent.Code(from + (int)t, Math.Floor(t % 1 * 2) / 2) : from + (int)t; }
}
