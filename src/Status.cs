using System;
using System.Collections.Generic;

namespace Leistenhelden;

enum Cond { Stun, Weak, Mark, Poison, Burn, Chill, Rage, Ward, Big, Veil, Pact, Attack, Guard, Haste, Slow, Curse, Rest }
/// <summary>Ein Zustand mit Symbol (5 × 5 Pixel), Farbe und einer Zeile für die Legende</summary>
sealed record CondDef(string Name, string Text, uint Color, string Grid);

/// <summary>Effektleiste: welche Zustände über einer Figur und welche über der ganzen Gruppe stehen</summary>
static class Status
{
    public static readonly CondDef[] All =
    [
        new("Betäubt", "kann nichts tun", 0xFF7DE8F2, "#####|...#.|..#..|.#...|#####"), new("Geschwächt", "macht 40 % weniger Schaden", 0xFFC79BFF, "..#..|..#..|#####|.###.|..#.."),
        new("Markiert", "nimmt 20 % mehr Schaden", 0xFFFF6070, "..#..|.#.#.|#.#.#|.#.#.|..#.."), new("Vergiftet", "verliert laufend Leben", 0xFF7ED957, ".###.|#.#.#|#####|.###.|.#.#."),
        new("Brennt", "verliert laufend Leben", 0xFFFF9A40, "..#..|.##..|.###.|#####|.###."), new("Unterkühlt", "offen für den Eisbrecher", 0xFFB8E8FF, "..#..|#.#.#|.###.|#.#.#|..#.."),
        new("Raserei", "Boss greift schneller an", 0xFFFF5A40, ".#.#.|.#.#.|.#.#.|.....|.#.#."), new("Schild", "fängt Schaden ab", 0xFF9CE8FF, "#####|#...#|#...#|.#.#.|..#.."),
        new("Riesenkraft", "doppelter Schaden, halb so verletzlich", 0xFFFFC850, "..#..|.###.|#####|..#..|..#.."), new("Schattenform", "weicht jedem Treffer aus", 0xFFD0B8FF, ".###.|#.#.#|#####|#####|#.#.#"),
        new("Blutpakt", "35 % mehr Schaden", 0xFFFF5A70, "..#..|.###.|#####|#####|.###."), new("Angriff", "die Gruppe macht mehr Schaden", 0xFFFFD75E, "...##|..##.|#.#..|.#...|#.#.."),
        new("Schutz", "die Gruppe steckt weniger ein", 0xFF6FA8F0, "#####|#####|#####|.###.|..#.."), new("Tempo", "die Gruppe greift schneller an", 0xFFB8E860, "#.#..|.#.#.|..#.#|.#.#.|#.#.."),
        new("Verlangsamt", "die Gruppe greift langsamer an", 0xFFA8B0C4, "..#.#|.#.#.|#.#..|.#.#.|..#.#"), new("Verflucht", "mehr Gefahr, doppelte Beute", 0xFFD070FF, ".###.|#...#|#.#.#|#...#|.###."),
        new("Ausgeruht", "20 % mehr Erfahrung", 0xFFFFB060, ".##..|##...|##...|###.#|.###."),
    ];
    /// <summary>Zustände einer einzelnen Figur mit Restzeit, Wichtigstes zuerst</summary>
    public static void Of(Unit u, List<(Cond C, double Left)> l)
    {
        void A(Cond c, double left) { if (left > 0) l.Add((c, left)); } l.Clear(); if (!u.Alive || u.Spawn > 0) return;
        A(Cond.Stun, u.Stun); if (u.Hero) { if (u.Ward > 0) l.Add((Cond.Ward, u.WardLeft)); A(Cond.Big, u.Big); A(Cond.Veil, u.Veil); A(Cond.Pact, u.Pact); A(Cond.Burn, u.BurnLeft); return; }
        if (u.Raging) l.Add((Cond.Rage, 99)); A(Cond.Weak, u.Weak); A(Cond.Mark, u.Mark); A(Cond.Poison, u.PoisonLeft); A(Cond.Burn, u.BurnLeft); A(Cond.Chill, u.Chill);
    }
    /// <summary>Was für die ganze Gruppe gilt. Mehrere Angriffs-Effekte teilen sich ein Symbol.</summary>
    public static void Team(Game g, List<(Cond C, double Left)> l)
    {
        void A(Cond c, double left) { if (left > 0) l.Add((c, left)); } l.Clear();
        A(Cond.Attack, Math.Max(g.BuffAtk, Math.Max(g.Might, g.Eclipse))); A(Cond.Guard, g.BuffDef); A(Cond.Haste, g.BuffSpeed); A(Cond.Slow, g.TeamSlow); if (g.Cursed) l.Add((Cond.Curse, 99)); A(Cond.Rest, g.Rested);
    }
}
