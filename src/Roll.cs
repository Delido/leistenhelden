using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Die Welt zieht vorbei: Die Gruppe bleibt ungefähr an einer Stelle der Leiste, Boden, Beute und Gegner kommen auf sie zu. Dadurch ist eine Stufe länger als der Bildschirm.</summary>
sealed partial class Game
{
    /// <summary>Wie weit die Welt schon vorbeigezogen ist, in Kunst-Pixeln</summary>
    public double Scroll, OldScroll; public float Exit, Entry; float _goal; double _stretch = 1; bool _mustered;
    bool _emerge; double _openT, _shutT = -9, _exitT; float _gain;
    /// <summary>Wie weit das Tor offen steht, aus dem die Gruppe kommt</summary>
    public double EntryOpen => Entry < -40 ? 0 : _emerge ? Math.Clamp((Time - _openT) * 4, 0, 1) : Math.Clamp(1 - (Time - _shutT) * 2.5, 0, 1);
    /// <summary>So schnell ist jede Klasse zu Fuß, 1 = Durchschnitt: Der Schurke zieht voraus, der Ritter schleppt seine Rüstung</summary>
    public static readonly float[] Feet = [.88f, 1.12f, .93f, .95f, 1.25f, 1.1f, 1, .9f, 1.02f];
    /// <summary>Platz von Held i unterwegs. Beim Laufen zieht sich die Gruppe auseinander, Schnelle laufen vor, Langsame fallen zurück. Kurz vor dem Kampf stehen alle wieder in Reihe.</summary>
    float Spot(int i)
    {
        float f = _pause > 0 ? 0 : Math.Clamp((_goal - Lead) / (March * .55f), 0, 1) * Math.Clamp((March - 24) / 30, 0, 1) * Math.Clamp((float)PhaseT * 1.6f, 0, 1), wide = Math.Clamp((Anchor - 24) / (Gap * Heroes.Count), 1, 1.4f); int c = Heroes[i].Cls;
        float at = Lead - Gap * i * (1 + (wide - 1) * f) + f * (Math.Clamp((Feet[c] - 1) * 30, -4, 6) + 1.8f * MathF.Sin((float)Time * (.9f + Feet[c]) + c * 2)); at = Math.Max(at, Math.Min(Lead - Gap * i, 10)); return at;
    }
    /// <summary>Jeder läuft in seinem Tempo zu seinem Platz. Wer zu weit vorne ist, wird langsamer, bleibt unterwegs aber nie stehen.</summary>
    void Stride(Unit h, int i, double dt)
    {
        float to = Camping(i) ?? Spot(i), v = Math.Max(58, March * 1.35f) * Feet[h.Cls], slow = March * .6f; if (_pause <= 0 && Lead < _goal - .1f && to < h.X + slow * (float)dt) { to = h.X + 1.3f; v = slow; }
        MoveTo(h, to, v, dt);
    }
    /// <summary>Hier bleibt die Gruppe beim Laufen</summary>
    float Anchor => T.W * .3f;
    /// <summary>Abstand zweier Kämpfe ohne Streckung</summary>
    float Leg => Encounters > 1 ? T.W * .75f / (Encounters - 1) : T.W * .3f;
    /// <summary>Schneller heißt auch weiter: Beides wächst gleich, damit eine Stufe etwa gleich lange dauert.</summary>
    public static double Stretch(double pace) => Math.Max(1, Math.Min(1.3 * pace, 220 / (Stroll * pace)));
    /// <summary>Lauftempo auf dem Weg zum nächsten Kampf in Kunst-Pixeln je Sekunde</summary>
    float March => (float)(Stroll * Pace * _stretch);
    /// <summary>Wo Kampf oder Raum i gerade auf dem Bildschirm liegt, kann auch weit rechts außerhalb sein</summary>
    public float EncAt(int i) => _goal + (float)((i - Encounter) * Leg * _stretch);
    /// <summary>Jede Stufe beginnt links am Tor und endet rechts an einem</summary>
    void StartRoll()
    {
        _stretch = Stretch(Pace); _mustered = false; _goal = Lead + (float)((Run?.World != null ? T.W * .3f - 14 : T.W * .1f - 14) * _stretch); Entry = Lead; Exit = 9999; _emerge = true; _openT = Time; Ending();
        foreach (var d in Drops) if (!d.Kept) { d.Kept = true; d.FromX = d.X; d.FromY = d.Y; }
    }
    /// <summary>So nah kommt das Ausgangstor an den rechten Rand</summary>
    float Edge => T.W - 15;
    /// <summary>Hier steht die Gruppe beim letzten Kampf. Wer schnell ist, hat danach einen weiteren Lauf bis zum Tor.</summary>
    float Last => Edge - Math.Clamp(March * 1.7f, T.W * .18f, T.W * .5f);
    /// <summary>Vor dem letzten Kampf steht fest, wo die Stufe endet</summary>
    void Ending() { if (Encounter == Encounters - 1) { Exit = Math.Max(Edge, _goal + Edge - Last); _exitT = Time; } }
    /// <summary>Wie weit das Ausgangstor leuchtet: erst schwach im Hintergrund, nach dem Sieg ganz offen</summary>
    public double ExitOpen => Phase == Phase.Portal ? Math.Clamp(.45 + Math.Max(0, PhaseT) * 2, 0, 1) : Encounter == Encounters - 1 && Run?.World == null && Phase != Phase.Dead ? Math.Clamp((Time - _exitT) * 1.5, 0, .45) : 0;
    /// <summary>Alle laufen nach rechts ins Tor</summary>
    void Depart(double dt)
    {
        Lead = Math.Max(Lead, Heroes.Where(h => h.Alive).Select(h => h.X).DefaultIfEmpty(Lead).Max()); float last = Heroes.Where(h => h.Alive && !h.Ghost).Select(h => h.X).DefaultIfEmpty(Exit).Min(), v = Math.Max(Math.Max(60, March), (Exit - last) / (float)Math.Max(.4, 2 - PhaseT));
        foreach (var h in Heroes) { if (!h.Ghost) MoveTo(h, Exit, v * Math.Max(1, Feet[h.Cls]), dt); if (h.X > Exit - 3) h.Ghost = true; }
        if (PhaseT > 2.6 || PhaseT > .6 && Heroes.All(h => h.Ghost || !h.Alive)) NextStage();
    }
    /// <summary>Einer nach dem anderen tritt aus dem Tor. Wahr, solange Held i noch drin ist.</summary>
    bool Inside(Unit h, int i) { if (!_emerge) return false; bool still = Lead - Gap * i < Entry + 1.3f; if (still) { h.X = Entry; h.Y = T.At(Entry); } else if (i == Heroes.Count - 1) { _emerge = false; _shutT = Time; } return still; }
    /// <summary>Im Tor löst sich eine Figur auf und dahinter wieder zusammen</summary>
    public double Passing(float x) => Phase == Phase.Portal && PhaseT >= 0 ? Math.Clamp((Exit - x) / 12, 0, 1) : EntryOpen > 0 && x < Entry + 12 && Phase == Phase.Walk ? Math.Clamp((x - Entry) / 12 + .1, 0, 1) : 1;
    /// <summary>Platz für aufgesammelte Truhen: über der Spielpille, auf der kleinen Bühne an ihrem linken Rand</summary>
    float Shelf(int n) { if (T.Stage != null) return Anchor - T.StageW * .33f + n * 17; float x = (T.HudX + T.HudW / 2f) / T.Scale; return x < T.W / 2 ? Math.Max(14, x) + n * 18 : Math.Min(T.W - 14, x) - n * 18; }
    /// <summary>Geht die Gruppe weiter, fliegt die Truhe in einem Bogen zu ihrem Platz und wartet dort, bis sie aufgeht. Wahr, wenn sie nicht mehr in der Welt liegt.</summary>
    bool Keep(Drop d, double dt)
    {
        if (!d.Kept) { if (d.X > Lead - (d.Chest ? 90 : 110) && (!d.Chest || (Phase is not (Phase.Walk or Phase.Portal) || PhaseT < .3 || d.X > Lead - 25 || d.Y > T.At(d.X) + .5f))) return false; d.Kept = true; if (!d.Chest) d.Life = Math.Max(d.Life, .8); d.FromX = d.X; d.FromY = d.Y; }
        float over = T.Stage != null ? 0 : (T.GroundY - T.HudY) / (float)T.Scale; if (!d.Chest)
        {
            if (d.Fly >= 2) return true; d.Fly += dt / .6; float q = (float)Math.Min(1, d.Fly); q = q * q * (3 - 2 * q); d.X = d.FromX + (Shelf(0) - d.FromX) * q; d.Y = d.FromY + (over - 6 - d.FromY) * q + MathF.Sin(q * MathF.PI) * 16; if (d.Fly >= 1) { d.Life = 0; HudPulse = 1; } return true;   // Beute fliegt in die Pille
        }
        float to = Shelf(Drops.TakeWhile(o => o != d).Count(o => o.Chest && o.Kept)), y = Math.Max(T.At(to) + 4, over + 3) + (float)Math.Sin(Time * 2.2);
        if (d.Fly < 1) { d.Fly = Math.Min(1, d.Fly + dt / .7); float e = (float)(d.Fly * d.Fly * (3 - 2 * d.Fly)); d.X = d.FromX + (to - d.FromX) * e; d.Y = d.FromY + (y - d.FromY) * e + MathF.Sin(e * MathF.PI) * 20; } else { d.X += Math.Clamp(to - d.X, -90 * (float)dt, 90 * (float)dt); d.Y = y; }
        return true;
    }
    /// <summary>Weiter zum nächsten Kampf. Was im letzten schon an Weg geschafft wurde, zählt mit.</summary>
    void Onward() { float done = Math.Clamp(Lead - _goal, 0, Leg - 5); _gain += (done - _gain) * .3f; Encounter++; _goal = Run != null ? _goal + (float)(Leg * _stretch) : Lead + (float)((Leg - done) * _stretch); Ending(); }
    /// <summary>Alles, was in der Welt liegt oder steht, rückt mit ihr nach links</summary>
    void Roll(float d)
    {
        Scroll += d; Lead -= d; Shove(d); foreach (var u in Everyone()) u.X -= d; foreach (var q in Shots) q.X -= d;
    }
    void Shove(float d)
    {
        _goal -= d; Exit -= d; Entry -= d; if (Event != null) Event.X -= d; foreach (var x in Drops) if (!x.Kept) x.X -= d; foreach (var p in Fx) p.X -= d; foreach (var e in Vfxs) { e.X -= d; e.X2 -= d; } foreach (var t in Texts) t.X -= d;
    }
    /// <summary>Stellen genau merken und zurückgeben. Nur hin und her rechnen würde durch Rundung das Spiel verändern.</summary>
    float[] Places()
    {
        var l = new float[4 + Drops.Count + Fx.Count + Vfxs.Count * 2 + Texts.Count]; int i = 0; l[i++] = _goal; l[i++] = Exit; l[i++] = Entry; l[i++] = Event?.X ?? 0;
        foreach (var x in Drops) l[i++] = x.X; foreach (var p in Fx) l[i++] = p.X; foreach (var e in Vfxs) { l[i++] = e.X; l[i++] = e.X2; } foreach (var t in Texts) l[i++] = t.X; return l;
    }
    void Restore(float[] l)
    {
        int i = 0; _goal = l[i++]; Exit = l[i++]; Entry = l[i++]; if (Event != null) Event.X = l[i]; i++;
        foreach (var x in Drops) x.X = l[i++]; foreach (var p in Fx) p.X = l[i++]; foreach (var e in Vfxs) { e.X = l[i++]; e.X2 = l[i++]; } foreach (var t in Texts) t.X = l[i++];
    }
    /// <summary>Der Blick folgt der Gruppe weich und nur nach vorne. Am Ende der Stufe bleibt er stehen, und die Gruppe läuft weiter nach rechts</summary>
    void Follow(double dt)
    {
        float ahead = Lead - Anchor, room = Encounter >= Encounters - 1 ? Exit - Edge : _goal + (float)((Encounters - 1 - Encounter) * (Leg - (Run == null ? _gain : 0)) * _stretch) - Last; if (ahead > .2f && room > 0 && (Phase is Phase.Walk || Phase == Phase.Portal && PhaseT >= 0 || Phase == Phase.Fight && PhaseT < .8 && Entrance == null)) Roll(Math.Min(room, ahead * (float)Math.Min(1, dt * 3.2)));
    }
    /// <summary>Das nächste Rudel steht schon da, bevor die Gruppe ankommt. Bosse und der Kobold treten erst auf, wenn es so weit ist.</summary>
    void Scout()
    {
        if (_mustered || _pause > 0 || _goblin || Run?.World != null || Encounter >= Encounters - 1 || Law == Law.Bosses || Run != null && Run.Rooms[Encounter] is not (Room.Kampf or Room.Elite) || _goal - Lead > March * 1.15f || _goal > T.W - 180) return;
        float at = Lead; Lead = _goal; Shots.Clear(); Muster(); Lead = at; _mustered = true;
    }
    /// <summary>Die Leiste ist schmaler oder breiter geworden</summary>
    public void Rescale(float f)
    {
        Lead *= f; _goal *= f; Exit *= f; Entry *= f; if (Event != null) Event.X *= f; foreach (var u in Everyone()) u.X *= f; foreach (var d in Drops) d.X *= f;
    }
}
