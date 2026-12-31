using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Eine Spezialisierung: was sie ausmacht, dauerhafte Werte und ihre Superfähigkeit</summary>
sealed record Way(string Motto, uint Color, (Stat S, double V)[] Stats, string Ult, string Desc);

/// <summary>Ab Level 50 wählt jeder Held einen von zwei Wegen. Das Aussehen dazu steht in Chibi.</summary>
static class Ways
{
    public const int From = 50;
    static readonly Way[] All =
    [
        new("Licht und Schutz", 0xFFFFE27A, [(Stat.Hp, 25), (Stat.Def, 30)], "Himmelsurteil", "Lichtsäulen treffen alle Gegner für 450 %. Die Gruppe wird um 25 % geheilt und bekommt Schilde."),
        new("Dunkle Klinge", 0xFF6FD8FF, [(Stat.Atk, 25), (Stat.Leech, 2)], "Seelenriss", "Reißt allen Gegnern die Seele heraus: 550 % Schaden. Jeder Getroffene heilt ihn um 8 % Leben."),
        new("Tempo und Präzision", 0xFF7DF0D0, [(Stat.Speed, 15), (Stat.Crit, 8)], "Tausend Pfeile", "Drei Sekunden lang jagen 18 Pfeile mit je 110 % in zufällige Gegner."),
        new("Wölfe und Gift", 0xFFC890FF, [(Stat.Atk, 15), (Stat.CritDmg, 40)], "Wolfsrudel", "Drei Schattenwölfe rennen durch die Reihen. Jeder beißt alle Gegner für 170 % und lässt sie bluten."),
        new("Reine Zerstörung", 0xFF6CB0FF, [(Stat.Atk, 25), (Stat.CritDmg, 25)], "Sternenfall", "Acht Sterne stürzen nacheinander herab, jeder für 240 % auf Ziel und Nachbarn."),
        new("Herr der Zeit", 0xFF58E8D8, [(Stat.Cdr, 12), (Stat.Speed, 10)], "Zeitstillstand", "Alle Gegner erstarren für 4 Sekunden, Bosse kürzer. Alle Fähigkeiten der Gruppe sind sofort bereit."),
        new("Engel der Gruppe", 0xFFFFF0B0, [(Stat.Hp, 20), (Stat.Cdr, 10)], "Auferstehung", "Holt alle Gefallenen zurück, heilt die Gruppe um 50 % und gibt jedem einen großen Schild."),
        new("Feuer und Strafe", 0xFFFF6A40, [(Stat.Atk, 30), (Stat.Boss, 25)], "Scheiterhaufen", "Alle Gegner stehen in Flammen: 300 % sofort und 400 % über 4 Sekunden."),
        new("Nicht zu fassen", 0xFFB88CFF, [(Stat.Dodge, 10), (Stat.Crit, 8)], "Geisterstunde", "Zehn Schläge aus dem Nichts, je 150 % auf den schwächsten Gegner. Solange trifft ihn niemand."),
        new("Ein Ziel, ein Stich", 0xFFFF7080, [(Stat.CritDmg, 50), (Stat.Boss, 20)], "Letzter Stich", "Ein einziger Stich für 1600 % auf den stärksten Gegner, immer kritisch."),
        new("Zäh wie ein Bär", 0xFFC89060, [(Stat.Hp, 35), (Stat.Def, 20)], "Bärengestalt", "Wird für 9 Sekunden riesig: doppelter Schaden, halber erlittener Schaden."),
        new("Höllenfeuer", 0xFFFF5030, [(Stat.Atk, 25), (Stat.Speed, 10)], "Höllentor", "Der Boden bricht auf: 350 % auf alle Gegner, und unter ihnen brennt es weiter."),
        new("König der Kälte", 0xFF70D8FF, [(Stat.Atk, 20), (Stat.Hp, 15)], "Ewiger Winter", "Friert alle Gegner 2,5 Sekunden ein, trifft sie für 400 % und macht sie verwundbar."),
        new("Meister der Seuchen", 0xFF9CF050, [(Stat.Atk, 15), (Stat.Cdr, 12)], "Pandemie", "Vergiftet alle Gegner für 800 % über 5 Sekunden."),
        new("Schwere Panzerung", 0xFF60F0FF, [(Stat.Def, 30), (Stat.Atk, 15)], "Laserkanone", "Ein Strahl brennt sich durch die ganze Reihe: 600 % auf jeden Gegner."),
        new("Alles in die Luft", 0xFFFF9040, [(Stat.Atk, 25), (Stat.Crit, 6)], "Großes Feuerwerk", "Zwölf Explosionen in zwei Sekunden, jede für 160 % auf Ziel und Nachbarn."),
        new("Wächter des Waldes", 0xFF9CE060, [(Stat.Hp, 25), (Stat.Def, 25)], "Zorn des Waldes", "Wurzeln halten alle Gegner 3 Sekunden fest und treffen für 250 %. Die Gruppe heilt um 30 %."),
        new("Kraft des Mondes", 0xFFB8C8FF, [(Stat.Atk, 15), (Stat.Magic, 25)], "Mondfinsternis", "Der Mond trifft alle Gegner für 300 %. Danach macht die Gruppe 8 Sekunden lang 40 % mehr Schaden."),
    ];
    public static Way Of(int cls, int path) => All[cls * 2 + path - 1];
    public static string Name(int cls, int path) => Chibi.LookName(cls, path);
    /// <summary>Die Superfähigkeit wächst alle 25 Level um 15 %</summary>
    public static int Rank(HeroSave h) => 1 + Math.Max(0, h.Level - From) / 25;
    public static double Power(HeroSave h) => 1 + .15 * (Rank(h) - 1);
    public static bool CanPick(HeroSave h) => h.Level >= From || h.Path > 0;
    public static bool Waiting(HeroSave h) => h.Path == 0 && h.Level >= From;
}

sealed partial class Game
{
    /// <summary>Ladung der Superfähigkeit je Klasse, 0 bis 100. Bleibt über Kämpfe und Stufen erhalten.</summary>
    public readonly double[] Charge = new double[9]; double _ultLock; public double Eclipse; public readonly HashSet<string> UltsUsed = new();
    public bool PickPath(HeroSave h, int path) { if (!Ways.CanPick(h) || path is < 1 or > 2 || h.Path == path) return false; h.Path = path; Charge[h.Cls] = 0; Changed(); if (Heroes.FirstOrDefault(x => x.Cls == h.Cls) is { } u) { uint c = Ways.Of(h.Cls, path).Color; Text(u, Ways.Name(h.Cls, path).ToUpperInvariant(), c, 2); Add(Vfx.Pillar, u.X, u.Y, c, 1, 11); Add(Vfx.Ring, u.X, u.Y + 1, c, .8, 50); Burst(u.X, u.Y + 8, c, 30); Play(Sfx.Rare); } return true; }
    void TickPaths(List<Unit> team, List<Unit> foes, double dt)
    {
        _ultLock -= dt; Eclipse -= dt; if ((_callT -= dt) <= 0) _call = -1; foreach (var h in team) { h.Big = Math.Max(0, h.Big - dt); h.Veil = Math.Max(0, h.Veil - dt); }
        var live = foes.Where(m => m.Alive && m.Spawn <= 0).ToList();
        foreach (var h in team)
        {
            if (h.Save!.Path == 0) continue; ref double c = ref Charge[h.Cls]; c = Math.Min(100, c + dt * 3.4 * (1 + h.St.Cdr / 200)); bool call = _call == h.Cls && c >= UltReady; if (!call && (c < 100 || S.Set.UltMode == 1) || _ultLock > 0 || h.Stun > 0 || live.Count == 0) continue;
            bool worth = live.Count > 1 || live[0].Boss || live[0].Elite || _fightT > 5; if (h.Cls == 3 && h.Save.Path == 1) worth = Heroes.Any(x => !x.Alive) || team.Any(x => x.Hp < x.MaxHp * .5) || live[0].Boss && _fightT > 6; if (!worth && !call) continue; double full = c / 100;
            c = 0; _ultLock = 1.4; if (call) { _call = -1; UltClicks++; } Ultimate(h, live, team, full); return;
        }
    }
    /// <summary>Ab dieser Ladung hört ein Held auf den Klick. Wer früher auslöst, trifft entsprechend schwächer.</summary>
    public const double UltReady = 70; int _call = -1; double _callT; public int UltClicks;
    public bool Ready(Unit h) => S.Set.UltMode != 2 && Phase == Phase.Fight && h.Alive && !h.Ghost && h.Save is { Path: > 0 } && Charge[h.Cls] >= UltReady && Mobs.Any(m => m.Alive && m.Spawn <= 0 && !m.Goblin);
    public Unit? ReadyAt(float x, float y) => Heroes.Where(h => Ready(h) && Math.Abs(h.X - x) < 9 && y > h.Y - 1 && y < h.Y + 22).MinBy(h => Math.Abs(h.X - x));
    /// <summary>Klick auf einen geladenen Helden: gleich oder sobald der nächste Schlag frei ist</summary>
    public bool Call(Unit h) { if (!Ready(h)) return false; _call = h.Cls; _callT = 3; return true; }
    void Ultimate(Unit h, List<Unit> foes, List<Unit> team, double full = 1)
    {
        int path = h.Save!.Path, id = h.Cls * 2 + path - 1; var w = Ways.Of(h.Cls, path); double p = Ways.Power(h.Save) * full; uint col = w.Color; UltsUsed.Add($"{h.Cls}.{path}");
        h.Lash(.6); Perform(h, 3, foes.MaxBy(m => m.Hp)!.X); Add(Vfx.Ring, h.X, h.Y + 1, col, .8, 60); Add(Vfx.Aura, h.X, h.Y, col, 1, 12); Shake = Math.Max(Shake, .35);
        void Strike(Unit m, double mult, uint c, bool crit = false) { if (!m.Alive) return; double d = Roll(h, m, mult * p, out bool k); if (crit && !k) { d *= 1 + h.St.CritDmg / 100; k = true; } Hit(h, m, d, k, c, 2, false); }
        void All(double mult) { foreach (var m in foes) Strike(m, mult, col); }
        void Heal(double part) { part *= full; foreach (var x in team) if (x.Alive) { Mend(x, x.MaxHp * part, "Super", h); Text(x, "+" + Fmt.N(x.MaxHp * part), 0xFF7ED957); Add(Vfx.Aura, x.X, x.Y, col, 1, 11); } }
        void Freeze(double sec) { foreach (var m in foes) if (m.Alive) { m.Stun = Math.Max(m.Stun, m.Boss ? sec * .4 : sec); Interrupt(m); } }
        void Later(double t, Action a) => _later.Add((Time + t, () => { if (Mobs.Any(m => m.Alive)) a(); }));
        Unit? Any() { var l = Mobs.Where(m => m.Alive && m.Spawn <= 0).ToList(); return l.Count == 0 ? null : l[R.Next(l.Count)]; }
        void Splash(float x, double mult, float r, uint c) { foreach (var m in Mobs.ToList()) if (m.Alive && Math.Abs(m.X - x) < r) Strike(m, Math.Abs(m.X - x) < 9 ? mult : mult * .5, c); }
        switch (id)
        {
            case 0: foreach (var m in foes) Add(Vfx.Pillar, m.X, m.Y, 0xFFFFF0A0, 1.1, 13); All(4.5); Heal(.25); foreach (var x in team) Protect(x, .2, col); break;
            case 1: foreach (var m in foes) { Add(Vfx.Slash, m.X, m.Y + 9, col, .5, 22, 1); Add(Vfx.Bolt, m.X, m.Y + 8, col, .6, 6, 1, h.X, h.Y + 9); } int n = foes.Count; All(5.5); Mend(h, h.MaxHp * .08 * n, "Super"); break;
            case 2: Add(Vfx.Whirl, h.X, h.Y + 6, col, 1, 20); for (int i = 0; i < 18; i++) Later(.15 + i * .16, () => { if (!h.Alive || Any() is not { } m) return; h.Lash(.3); Shots.Add(new Shot { From = h, Target = m, X = h.X + 5, Y = h.Y + 7 + R.Next(8), Dmg = Roll(h, m, 1.1 * p, out bool k), Crit = k, Color = col, Arrow = true }); }); break;
            case 3: for (int i = 0; i < 3; i++) { Add(Vfx.Wolf, h.X - 10 - i * 34, h.Y, col, 1.5 + i * .2, 12, 1, Math.Min(T.W, h.X + 190), 0); Later(.55 + i * .35, () => { foreach (var m in Mobs.ToList()) if (m.Alive) { Add(Vfx.Claw, m.X, m.Y + 8, col, .35, 12, 1); m.Sear(h, h.Atk * .2 * p, 4, 0xFFE04060); Strike(m, 1.7, col); } }); } break;
            case 4: for (int i = 0; i < 8; i++) Later(i * .3, () => { if (Any() is not { } m) return; float x = m.X; uint c = R.Next(2) == 0 ? col : 0xFFFFE27A; Add(Vfx.Meteor, x, T.At(x) + 4, c, .5, 6); _later.Add((Time + .45, () => { Add(Vfx.Explosion, x, T.At(x) + 6, c, .6, 26); Shake = Math.Max(Shake, .15); Splash(x, 2.4, 36, c); })); }); break;
            case 5: Add(Vfx.Dial, foes.Average(m => m.X), foes[0].Y, col, 3.6, 30); Freeze(4); foreach (var x in team) Array.Clear(x.SkillCd); All(1.2); break;
            case 6: foreach (var x in Heroes) if (!x.Alive) { x.Hp = x.MaxHp * .5; x.Stun = 0; Text(x, "ZURÜCK", col, 2); Add(Vfx.Pillar, x.X, x.Y, col, 1.1, 12); team.Add(x); } Heal(.5); foreach (var x in team) Protect(x, .3, col); All(1.5); break;
            case 7: foreach (var m in foes) { Add(Vfx.Pillar, m.X, m.Y, 0xFFFF7A30, 1.2, 12); Add(Vfx.Explosion, m.X, m.Y + 6, col, .8, 22); m.Sear(h, h.Atk * p, 4, col); } All(3); break;
            case 8: h.Veil = 2.6; for (int i = 0; i < 10; i++) Later(.1 + i * .22, () => { if (!h.Alive || Mobs.Where(m => m.Alive && m.Spawn <= 0).MinBy(m => m.Hp) is not { } m) return; Add(Vfx.Slash, m.X, m.Y + 8, R.Next(2) == 0 ? col : 0xFFFFFFFF, .25, 15, R.Next(2) * 2 - 1); Strike(m, 1.5, col); }); break;
            case 9: var t = foes.MaxBy(m => m.Hp)!; Add(Vfx.Beam, h.X, h.Y + 8, col, .5, 3, 1, t.X, t.Y + 8); Add(Vfx.Slash, t.X, t.Y + 9, 0xFFFFFFFF, .5, 26); Add(Vfx.Explosion, t.X, t.Y + 8, col, .6, 24); Strike(t, 16, col, true); break;
            case 10: h.Big = 9; Add(Vfx.Explosion, h.X, h.Y + 8, col, .7, 26); Mend(h, h.MaxHp * .3, "Super"); foreach (var m in foes) if (!m.Boss) { m.Stun = Math.Max(m.Stun, .8); Interrupt(m); } All(1); break;
            case 11: foreach (var m in foes) { Add(Vfx.Crack, m.X, T.At(m.X), col, 1.6, 26); Add(Vfx.Explosion, m.X, m.Y + 6, col, .7, 24); if (Zones.Count < 5) Zones.Add(new Zone { X = m.X, Power = .3 * p, By = h, Color = col, Seed = R.Next(9999) }); } All(3.5); break;
            case 12: foreach (var m in foes) { Add(Vfx.Ice, m.X, T.At(m.X), col, 2.2, 28); m.Mark = 6; } Freeze(2.5); All(4); break;
            case 13: foreach (var m in foes) { Add(Vfx.Breath, h.X, h.Y + 9, col, .9, 12, 1, m.X, m.Y + 7); m.Venom(h, h.Atk * 8 * p / 5, 5); } All(.6); break;
            case 14: float far = foes.Max(m => m.X); Add(Vfx.Beam, h.X + 6, h.Y + 10, col, 1.1, 9, 1, Math.Min(T.W, far + 26), h.Y + 9); Shake = .6; foreach (var m in foes) Add(Vfx.Explosion, m.X, m.Y + 7, col, .7, 18); All(6); break;
            case 15: for (int i = 0; i < 12; i++) Later(i * .17, () => { if (Any() is not { } m) return; float x = m.X + R.Next(-10, 11); uint c = new[] { 0xFFFF9040u, 0xFFFFE27Au, 0xFFFF5A8Au, 0xFF7DE8FFu }[R.Next(4)]; Add(Vfx.Explosion, x, T.At(x) + R.Next(4, 18), c, .6, 24); Burst(x, T.At(x) + 12, c, 12); Shake = Math.Max(Shake, .12); Splash(m.X, 1.6, 32, c); }); break;
            case 16: foreach (var m in foes) { Add(Vfx.Crack, m.X, T.At(m.X), 0xFF6CC040, 1.8, 22); Add(Vfx.Pillar, m.X, m.Y, col, .9, 9); } Freeze(3); All(2.5); Heal(.3); break;
            default: Add(Vfx.Moon, foes.Average(m => m.X), foes[0].Y, col, 2.6, 17); Eclipse = 8; Later(.5, () => { foreach (var m in Mobs.ToList()) if (m.Alive) { Add(Vfx.Pillar, m.X, m.Y, col, .8, 9); Strike(m, 3, col); } }); foreach (var x in team) Add(Vfx.Aura, x.X, x.Y, col, 1.2, 11); break;
        }
    }
}
