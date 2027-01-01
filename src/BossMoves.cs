using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

enum Move { Breath, Quake, Freeze, Shield, Heal, Drain, Snipe, Barrage, Summon, Slow, Push, Beam }
/// <summary>Aussehen eines festgehaltenen Helden</summary>
enum Hold { Ice, Web, Roots, Tentacle, Blue, Stars }
/// <param name="Power">Schaden als Vielfaches des Boss-Angriffs, bei Schild und Heilung Anteil am Leben</param>
/// <param name="Time">Dauer von Betäubung, Brand, Schild oder Verlangsamung in Sekunden</param>
/// <param name="N">Zahl der Ziele, 0 = alle</param>
record MoveDef(string Name, string Desc, Move Kind, double Power, double Time, uint Color, int N = 0, Hold Hold = Hold.Ice);

/// <summary>Eigene Fähigkeiten der sechzehn Bosse. Jede wird sichtbar vorbereitet und lässt sich durch eine Betäubung unterbrechen.</summary>
static class BossMoves
{
    const uint Ice = 0xFF7DE8F2, Fire = 0xFFFF8A30, Leaf = 0xFF8CE050, Gold = 0xFFFFD75E, Red = 0xFFFF4A50, Purple = 0xFFB57BF5;
    static readonly Dictionary<string, MoveDef[]> All = new()
    {
        ["horse"] = [new("Sturmritt", "Überrennt die Gruppe und wirft sie zurück.", Move.Push, .7, 0, 0xFFE0A468), new("Blinde Passagiere", "Aus dem Bauch klettern zwei Monster.", Move.Summon, 0, 0, Red, 2)],
        ["slime"] = [new("Bauchklatscher", "Springt und betäubt alle kurz.", Move.Quake, .6, .8, 0xFFD070FF, 0, Hold.Stars), new("Zellteilung", "Spaltet zwei kleine Schleime ab.", Move.Summon, 0, 0, 0xFFD070FF, 2)],
        ["ghost"] = [new("Eisnetz", "Friert zwei Helden ein.", Move.Freeze, .4, 2.4, Ice, 2), new("Frosthauch", "Verlangsamt die ganze Gruppe.", Move.Slow, .5, 4, Ice)],
        ["golem"] = [new("Einfrieren", "Friert die ganze Gruppe ein.", Move.Freeze, .35, 1.7, Ice), new("Eispanzer", "Umgibt sich mit einem Schild.", Move.Shield, .1, 7, Ice)],
        ["mimic"] = [new("Verschlingen", "Beißt einen Helden und heilt sich daran.", Move.Drain, 1.7, .05, Red, 1), new("Münzregen", "Spuckt schwere Münzen auf die Gruppe.", Move.Barrage, .4, 0, Gold, 7)],
        ["lich"] = [new("Seelenraub", "Entzieht allen Helden Leben.", Move.Drain, .6, .05, 0xFF8CFF5A), new("Totenruf", "Ruft zwei Diener aus der Gruft.", Move.Summon, 0, 0, 0xFF8CFF5A, 2)],
        ["imp"] = [new("Höllenfeuer", "Setzt die ganze Gruppe in Brand.", Move.Breath, .5, 4, Fire), new("Erdbeben", "Stampft auf und betäubt alle kurz.", Move.Quake, .55, .9, Red, 0, Hold.Stars)],
        ["dragon"] = [new("Feuersturm", "Speit Feuer über die ganze Gruppe.", Move.Breath, .7, 4, Fire), new("Bluescreen", "Lässt alle Helden abstürzen.", Move.Freeze, .2, 1.9, 0xFF3A8AFF, 0, Hold.Blue)],
        ["krabbe"] = [new("Breitseite", "Feuert eine Salve auf zufällige Helden.", Move.Barrage, .45, 0, Fire, 8), new("Schalenpanzer", "Zieht sich hinter einen Schild zurück.", Move.Shield, .11, 7, 0xFFFF9A70)],
        ["kraken"] = [new("Umklammern", "Hält zwei Helden mit Fangarmen fest.", Move.Freeze, .7, 2.6, Purple, 2, Hold.Tentacle), new("Tintenwolke", "Verlangsamt die ganze Gruppe.", Move.Slow, .5, 5, 0xFF7058C0)],
        ["drohne"] = [new("Zielerfassung", "Schießt auf den schwächsten Helden.", Move.Snipe, 2.1, 0, Red, 1), new("Selbstreparatur", "Stellt eigenes Leben wieder her.", Move.Heal, .07, 0, 0xFF8CFF5A)],
        ["ritter"] = [new("Zeitüberschreitung", "Bremst die ganze Gruppe aus.", Move.Slow, .5, 5, Purple), new("Hinrichtung", "Schlägt den schwächsten Helden nieder.", Move.Snipe, 2.2, 0, Red, 1)],
        ["pflanze"] = [new("Giftsporen", "Vergiftet die ganze Gruppe.", Move.Breath, .4, 5, Leaf), new("Wurzelgriff", "Hält zwei Helden am Boden fest.", Move.Freeze, .5, 2.6, Leaf, 2, Hold.Roots)],
        ["spinne"] = [new("Kokon", "Spinnt einen Helden lange ein.", Move.Freeze, .6, 4, 0xFFF0F0FF, 1, Hold.Web), new("Spinnenbrut", "Zwei Junge schlüpfen.", Move.Summon, 0, 0, Red, 2)],
        ["kristall"] = [new("Nullstrahl", "Ein Strahl durchbohrt die ganze Gruppe.", Move.Beam, .9, 0, 0xFFFF80F0), new("Kristallschild", "Umgibt sich mit einem Schild.", Move.Shield, .12, 7, 0xFFFF80F0)],
        ["titan"] = [new("Hammer des Root", "Erschüttert den Boden und betäubt alle.", Move.Quake, .7, 1.1, Gold, 0, Hold.Stars), new("Prozess beenden", "Vernichtender Schlag auf den schwächsten Helden.", Move.Snipe, 2.4, 0, Red, 1), new("Systemwiederherstellung", "Stellt eigenes Leben wieder her.", Move.Heal, .08, 0, Ice)],
    };
    public static MoveDef[] Of(string sprite) => All[sprite];
    public static string Tip(MonsterDef d) => d.Name + "\n" + string.Join("\n", Of(d.Sprite).Select(m => $"{m.Name}: {m.Desc}"));
}

sealed partial class Game
{
    /// <summary>Für die Selbsttests: ausgeführte Fähigkeiten</summary>
    public readonly HashSet<string> MovesSeen = new(); public int Interrupts, ShieldBreaks;
    public double TeamSlow;

    void ClearBossEffects() { TeamSlow = 0; foreach (var h in Heroes) { h.Stun = h.HoldFree = h.BurnLeft = 0; } }
    /// <summary>Startet, führt und beendet das Wirken. Wahr, solange der Boss dafür stillsteht.</summary>
    bool BossTurn(Unit m, List<Unit> team, List<Unit> foes, double dt)
    {
        if (m.ShieldLeft > 0 && (m.ShieldLeft -= dt) <= 0) m.Shield = 0; var moves = BossMoves.Of(m.Mob!.Sprite);
        if (m.Casting is { } mv)
        {
            m.Targets.RemoveAll(h => !h.Alive); if ((m.CastLeft -= dt) > 0) { if (Visual && R.NextDouble() < dt * 14) Puff(m.X, m.Y + 14, mv.Color, -40); return true; }
            m.Casting = null; m.NextMove = (m.Raging ? 5 : 7.5) + R.NextDouble(); m.Lash(.6); m.Cd = .9; MovesSeen.Add(m.Mob.Sprite + mv.Name); Execute(m, mv, team, foes); return false;
        }
        if ((m.NextMove -= dt) > 0 || !team.Any(h => Math.Abs(h.X - m.X) < 130)) return false;
        for (int tries = 0; tries < moves.Length; tries++)
        {
            var next = moves[m.MoveIdx++ % moves.Length]; if (next.Kind == Move.Heal && m.Hp > m.MaxHp * .8 || next.Kind == Move.Shield && m.Shield > 0 || next.Kind == Move.Summon && foes.Count > 3) continue;
            m.Casting = next; m.CastLeft = m.CastMax = m.Raging ? 1.1 : 1.5;
            m.Targets = next.Kind switch { Move.Shield or Move.Heal or Move.Summon => [], Move.Snipe => team.OrderBy(h => h.Hp / h.MaxHp).Take(1).ToList(), Move.Barrage => team.ToList(), _ => next.N > 0 ? team.OrderBy(_ => R.Next()).Take(next.N).ToList() : team.ToList() };
            Play(Sfx.Boss); return true;
        }
        m.NextMove = 2; return false;
    }
    /// <summary>Betäubungen brechen das Wirken ab, danach braucht der Boss eine Pause.</summary>
    void Interrupt(Unit m)
    {
        if (m.Casting == null || !m.Alive) return; m.Casting = null; m.NextMove = 5; Interrupts++; Text(m, "UNTERBROCHEN", 0xFF9CE8FF, 2); Add(Vfx.Impact, m.X, m.Y + 18, 0xFF9CE8FF, .4, 16);
    }
    /// <summary>Schild fängt Schaden ab. Rückgabe: was noch durchkommt.</summary>
    double Absorb(Unit t, double d)
    {
        if (t.Shield <= 0) return d; double a = Math.Min(t.Shield, d); t.Shield -= a; if (t.Shield > 0) return 0;
        t.Shield = t.ShieldLeft = 0; ShieldBreaks++; t.Stun = Math.Max(t.Stun, 1.6); Interrupt(t); Text(t, "SCHILD ZERBROCHEN", 0xFFFFFFFF, 2); Add(Vfx.Ring, t.X, t.Y + 12, 0xFFFFFFFF, .5, 40); Burst(t.X, t.Y + 16, 0xFFB8F0FF, 30); return d - a;
    }
    void Seize(Unit h, double time, Hold kind) { if (!h.Alive || h.HoldFree > 0) return; h.Stun = time; h.Hold = kind; h.HoldFree = time + 2.5; }
    void Execute(Unit m, MoveDef v, List<Unit> team, List<Unit> foes)
    {
        double pw = m.Atk * v.Power * Math.Min(1, .55 + Lvl / 50.0); var hit = m.Targets.Where(h => h.Alive).ToList(); if (hit.Count == 0 && v.Kind is not (Move.Shield or Move.Heal or Move.Summon)) return; float far = hit.Count > 0 ? hit.Min(h => h.X) : m.X; int dir = far < m.X ? -1 : 1;
        switch (v.Kind)
        {
            case Move.Breath: Add(Vfx.Breath, m.X + dir * 14, m.Y + 18, v.Color, 1, 12, dir, far - 8, T.At(far) + 6); Shake = Math.Max(Shake, .2); foreach (var h in hit) { Hurt(h, m, pw); if (h.Alive) { h.Burn = Math.Min(pw * .3, h.MaxHp * .2) / v.Time; h.BurnLeft = v.Time; h.BurnColor = v.Color; } } break;
            case Move.Quake: Add(Vfx.Crack, m.X, m.Y, v.Color, 1.1, 70); Add(Vfx.Ring, m.X, m.Y + 1, v.Color, .7, 80); Shake = .45; foreach (var h in hit) { Hurt(h, m, pw); Seize(h, v.Time, v.Hold); h.Vy = 70; } break;
            case Move.Freeze: foreach (var h in hit) { Hurt(h, m, pw); Seize(h, v.Time, v.Hold); if (v.Hold is Hold.Ice) Add(Vfx.Ice, h.X, h.Y, v.Color, .8, 10); else Add(Vfx.Ring, h.X, h.Y + 1, v.Color, .5, 16); Burst(h.X, h.Y + 8, v.Color, 10); } break;
            case Move.Shield: m.Shield = m.ShieldMax = m.MaxHp * v.Power; m.ShieldLeft = v.Time; Add(Vfx.Ring, m.X, m.Y + 1, v.Color, .6, 40); break;
            case Move.Heal: if (Choked(m)) break; double a = (m.MaxHp - m.Hp) * .15 + m.MaxHp * v.Power * .5; a = Math.Min(a, m.MaxHp * v.Power) * (m.Giant ? Titans.Mending : 1); m.Hp = Math.Min(m.MaxHp, m.Hp + a); Text(m, "+" + Fmt.N(a), 0xFF7ED957, 2); Add(Vfx.Aura, m.X, m.Y, v.Color, 1.2, 24); break;
            case Move.Drain: foreach (var h in hit) { Add(Vfx.Bolt, h.X, h.Y + 9, v.Color, .5, 4, 1, m.X, m.Y + 16); Hurt(h, m, pw); } double sip = Choked(m) ? 0 : m.MaxHp * v.Time * (m.Giant ? Titans.Mending : 1); m.Hp = Math.Min(m.MaxHp, m.Hp + sip); Text(m, "+" + Fmt.N(sip), 0xFF7ED957); break;
            case Move.Snipe: foreach (var h in hit) { Add(Vfx.Beam, m.X + dir * 12, m.Y + 18, v.Color, .45, 3, dir, h.X, h.Y + 8); Add(Vfx.Explosion, h.X, h.Y + 7, v.Color, .5, 16); Hurt(h, m, pw); } Shake = Math.Max(Shake, .25); break;
            case Move.Beam: Add(Vfx.Beam, m.X + dir * 8, m.Y + 14, v.Color, .8, 6, dir, far - 14, T.At(far) + 8); Shake = .3; foreach (var h in hit) { Hurt(h, m, pw); Add(Vfx.Impact, h.X, h.Y + 8, v.Color, .4, 12); } break;
            case Move.Barrage: for (int i = 0; i < v.N; i++) { var h = hit[R.Next(hit.Count)]; Shots.Add(new Shot { From = m, Target = h, X = m.X + dir * (4 + R.Next(12)), Y = m.Y + 22 + R.Next(18), Dmg = pw, Color = v.Color }); } break;
            case Move.Slow: TeamSlow = v.Time; foreach (var h in hit) { Hurt(h, m, pw); Add(Vfx.Whirl, h.X, h.Y + 5, v.Color, .8, 12); } break;
            case Move.Push: Add(Vfx.Crack, m.X, m.Y, v.Color, .8, 60); Shake = .35; foreach (var h in hit) { Hurt(h, m, pw); h.X = Math.Clamp(h.X + dir * 26, 6, T.W - 6); h.Vy = 60; Burst(h.X, h.Y + 3, v.Color, 6); } break;
            case Move.Summon: var pool = Data.Acts[Math.Max(0, Array.FindIndex(Data.Acts, x => x.Boss == m.Mob || x.MidBoss == m.Mob))].Mobs; for (int i = 0; i < v.N; i++) AddMob(pool[R.Next(3)], Math.Min(T.W - 10, m.X + 36 + i * 23), false, false, ""); break;
        }
    }
    /// <summary>Laufende Zustände der Helden. Brand und Gift schwächen, töten aber nicht.</summary>
    void TickHolds(List<Unit> team, double dt)
    {
        TeamSlow = Math.Max(0, TeamSlow - dt);
        foreach (var h in team)
        {
            h.HoldFree = Math.Max(0, h.HoldFree - dt); h.Stun = Math.Max(0, h.Stun - dt); if (h.BurnLeft <= 0) continue;
            h.BurnLeft -= dt; h.Hp = Math.Max(Math.Min(h.Hp, 1), h.Hp - h.Burn * dt); if (Visual && R.NextDouble() < dt * 12) Puff(h.X, h.Y + 8, h.BurnColor, -30);
        }
    }
    public void TestAct(Unit h, Unit t, int k) { if (k < 0) Swing(h, t); else if (k > 2) Ultimate(h, [t], Heroes.ToList()); else { var s = Data.Classes[h.Cls].Skills[k]; SkillFx(h, t, k, s); if (s.Kind == Kind.Chain) Bolt(h, t, s.Color); } }
    public void Slay(Unit m) => Kill(m, null); public void TestEnter() { _met.Clear(); Mobs[0].X = Lead + 130; Enters(Mobs[0]); }
    public void TestAdd() => AddMob(Data.Acts[0].Mobs[0], Lead + 60, false, false, "");
    public void TestBoss(MonsterDef d) { Mobs.Clear(); Shots.Clear(); foreach (var h in Heroes) { h.X = Math.Max(h.X, 60 - 15 * Heroes.IndexOf(h)); h.Hp = h.MaxHp; } Lead = Heroes[0].X; AddMob(d, Lead + 40, true, false, ""); Phase = Phase.Fight; PhaseT = _fightT = 0; }
}
