using System;
using System.Linq;

namespace Leistenhelden;

/// <summary>Das Zeitlimit eines Kampfes. Es soll niemanden überraschen: Uhr in der Spielpille, große Anzeige zum Schluss (auf der kleinen Bühne ist dafür kein Platz), und wenn die Zeit um ist, zieht sich die Gruppe sichtbar zurück.</summary>
sealed partial class Game
{
    public const double WaveSeconds = 75, Hurry = 20; public static double BossLimit => BossSeconds; double _limit;
    /// <summary>Wie viele Sekunden noch bleiben, -1 außerhalb von Kämpfen</summary>
    public double TimeLeft => Phase == Phase.Fight && _limit > 0 ? Math.Max(0, _limit - _fightT) : -1;
    /// <summary>In der Pille erst, wenn es länger dauert, bei Bossen von Anfang an</summary>
    public bool ShowClock => TimeLeft >= 0 && (_fightT > 10 || Mobs.Any(m => m.Boss && m.Alive));
    public string Clock_ => $"{(int)Math.Ceiling(TimeLeft) / 60}:{(int)Math.Ceiling(TimeLeft) % 60:00}";
    /// <summary>War einmal ein Boss dabei, gilt dessen Zeit bis zum Ende der Welle, auch für seine letzten Helfer</summary>
    bool OutOfTime() { _limit = Math.Max(_limit, Run?.World != null ? Titans.Seconds : Mobs.Any(m => m.Boss) ? BossSeconds : WaveSeconds); return _fightT > _limit; }
    void Retreat(double dt) { if (!TooSlow) return; foreach (var h in Heroes) if (h.Alive) { h.Stun = 0; MoveTo(h, -30, 46, dt); if (h.X < -8) h.Ghost = true; } }
}

sealed unsafe partial class Renderer
{
    /// <summary>Die letzten Sekunden stehen groß über dem Kampf</summary>
    void Countdown(Canvas c, Terrain t, int s)
    {
        if (G.TimeLeft is not (>= 0 and <= Game.Hurry) || G.Run?.World != null || t.GroundY < 60 * s) return; double left = G.TimeLeft; int k = Math.Max(2, s), w = 60 * s, x = Math.Clamp((int)((G.Heroes.Where(h => h.Alive).Select(h => h.X).DefaultIfEmpty(t.W / 2).Max() + 12) * s), w / 2 + 4, Math.Max(w / 2 + 4, t.Width - w / 2 - 4)), y = Math.Max(2, t.GroundY - 56 * s); string m = $"ZEIT {G.Clock_}"; uint col = left <= 10 && left % 1 > .5 ? 0xFFFFFFFF : 0xFFFF6A5A;
        c.Text(m, x - Canvas.TextW(m, k) / 2, y, k, col); y += 7 * k; c.Rect(x - w / 2 - s, y - s, w + 2 * s, 4 * s, 0xFF120E1A, .85); c.Rect(x - w / 2, y, w, 2 * s, 0xFF3A2430); c.Rect(x - w / 2, y, (int)(w * left / Game.Hurry), 2 * s, col);
    }
}
