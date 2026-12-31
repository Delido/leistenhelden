using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Zwischenbilder: Ab 1000 steckt in der Bildnummer, wie weit es schon zum nächsten Bild ist, in Vierteln.</summary>
static class Fluent
{
    public static (int Frame, double Part, bool Fine) Read(int code) => code < 1000 ? (code, 0, false) : (code % 1000, (code / 1000 - 1) / 4.0, true);
    public static int Code(int frame, double part) => frame + 1000 * (1 + Math.Clamp((int)(part * 4), 0, 3));
    /// <summary>Bild einer Schleife aus n Bildern. grain = Zwischenbilder je Bild (1, 2 oder 4)</summary>
    public static int Loop(double x, int n, bool on, int grain = 4) { double f = Math.Floor(x); int i = (int)(f % n); return on ? Code(i, Math.Floor((x - f) * grain) / grain) : i; }
    /// <summary>Angriff der Gegner: ausholen, zuschlagen, halten, zurück</summary>
    public static double Strike(int q, double part, bool fine) => !fine ? new[] { -.6, 1, 1, .4 }[q] : q switch { 0 => -.6 * (part + .25), 1 => Math.Min(1, -.6 + 1.6 * (part + .25) / .75), 2 => 1, _ => .8 - part };
}

sealed partial class Game
{
    /// <summary>Wie Between, nur dass auch Uhr, Schläge, Geschosse und Effekte zwischen zwei Rechenschritten stehen. Danach ist alles wieder genau wie vorher.</summary>
    public void Glide(double part, double step, Action draw)
    {
        double back = (1 - Math.Clamp(part, 0, 1)) * step, time = Time, ent = EntranceT; float f = (float)part, b = (float)back;
        var us = Everyone().Select(u => (u, u.Swing, u.ActT, u.Walk, u.Dying, u.Spawn)).ToList(); var es = Vfxs.Select(e => (e, e.Life)).ToList(); var ps = Fx.Select(p => (p, p.X, p.Y, p.Life)).ToList(); var ts = Texts.Select(t => (t, t.Y, t.Life)).ToList(); var ss = Shots.Select(q => (q, q.X, q.Y)).ToList();
        Time -= back; EntranceT = Math.Max(0, ent - back);
        foreach (var (u, sw, at, w, dy, sp) in us) { if (sw > 0) u.Swing = Math.Min(u.SwingMax, sw + back); if (u.Act >= 0) u.ActT = Math.Max(0, at - back); if (w > u.OldWalk && w - u.OldWalk < 1.5) u.Walk = Math.Max(.001, u.OldWalk + (w - u.OldWalk) * part); if (dy > 0) u.Dying = u.Fell > 0 ? Math.Min(u.Fell, dy + back) : dy + back; if (sp > 0) u.Spawn = sp + back; }
        foreach (var (e, l) in es) if (l <= e.Max) e.Life = Math.Min(e.Max, l + back); foreach (var (p, x, y, l) in ps) { p.X = x - p.Vx * b; p.Y = y - p.Vy * b; p.Life = Math.Min(p.Max, l + back); }
        foreach (var (t, y, _) in ts) t.Y = y - 12 * b; foreach (var (q, x, y) in ss) if (!float.IsNaN(q.OldX)) { q.X = q.OldX + (x - q.OldX) * f; q.Y = q.OldY + (y - q.OldY) * f; }
        try { Between(part, draw); }
        finally
        {
            Time = time; EntranceT = ent; foreach (var (u, sw, at, w, dy, sp) in us) { u.Swing = sw; u.ActT = at; u.Walk = w; u.Dying = dy; u.Spawn = sp; } foreach (var (e, l) in es) e.Life = l;
            foreach (var (p, x, y, l) in ps) { p.X = x; p.Y = y; p.Life = l; } foreach (var (t, y, l) in ts) { t.Y = y; t.Life = l; } foreach (var (q, x, y) in ss) { q.X = x; q.Y = y; }
        }
    }
    /// <summary>Bewegt sich gerade irgendetwas, das weich aussehen soll?</summary>
    public bool Lively => Busy || Phase == Phase.Fight || Vfxs.Count > 0 || Fx.Count > 0 || Everyone().Any(u => u.Act >= 0 || u.Dying > 0);
}
