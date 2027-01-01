using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Kampfkraft: eine Zahl dafür, wie stark eine Gruppe ist, und wie viel davon eine Stufe verlangt</summary>
static class Strength
{
    /// <summary>Schaden zählt doppelt so viel wie Zähigkeit, denn die meisten Kämpfe scheitern an der Zeit</summary>
    const double Weight = .67;
    static double Hits(HeroStats r) => r.Atk * r.Speed * (1 + Math.Min(r.Crit, 100) / 100 * r.CritDmg / 100) * r.HitX * (1 + r.Cdr / 250) * (1 + r.Powers.Sum(p => Data.PowerWorth[p]));
    static double Holds(HeroStats r, int cls) => r.HoldX * r.Hp * (1 + r.Def / 30 / Math.Max(1, r.Hp / 150)) / Data.Guard(cls) / (1 - r.Dodge / 100);
    static double Mix(double hit, double hold) => Math.Pow(hit, Weight) * Math.Pow(hold, 1 - Weight);
    public static (double Hit, double Hold) Split(Save s, IEnumerable<HeroSave> team) { double a = 0, b = 0; foreach (var h in team) { var r = HeroStats.Of(s, h); a += Hits(r); b += Holds(r, h.Cls); } return (a, b); }
    public static double Of(Save s, IEnumerable<HeroSave> team) { var (a, b) = Split(s, team); return Mix(a, b); }
    public static double Of(Save s) => Of(s, s.Party.Select(c => s.Heroes[c]));
    /// <summary>Was Gruppen in den Simulationen wirklich hatten, als sie eine Stufe zum ersten Mal schafften, im Verhältnis zu den Gegnern dort</summary>
    static readonly (int Lv, double K)[] Marks = [(0, 90), (6, 40), (20, 40), (30, 19), (40, 9.5), (50, 6), (60, 5.2), (70, 3.9), (80, 3), (90, 2.15), (100, 1.6), (110, 1.25), (120, 1), (135, .72), (150, .48), (165, .32), (180, .24), (200, .17), (260, .06)];
    static double K(int lv) { int i = Array.FindIndex(Marks, m => m.Lv >= lv); if (i < 0) return Marks[^1].K; if (i == 0) return Marks[0].K; var (a, x) = Marks[i - 1]; var (b, y) = Marks[i]; return x * Math.Pow(y / x, (lv - a) / (double)(b - a)); }
    /// <summary>Empfohlene Kampfkraft für eine Stufe. stage: auf der Karte, sonst im Dungeon oder beim Weltboss</summary>
    public static double Need(int lv, bool stage = true) => K(lv) * Raw(lv, stage);
    /// <summary>Bis zu welcher Stufe reicht diese Kampfkraft?</summary>
    public static int Level(double power, int top) { int l = 0; while (l < top && Need(l + 1, false) <= power) l++; return l; }
    /// <summary>Wo klafft die größte Lücke? Das Teil der Gruppe, das am weitesten hinter der Stufe liegt</summary>
    public static (int Cls, Slot Slot, int Level)? Gap(Save s, int stage) { (int, Slot, int)? r = null; int low = stage - 4; foreach (int c in s.Party) for (int i = 0; i < 7; i++) { int l = s.Heroes[c].Gear[i]?.Level ?? 0; if (l < low) { low = l; r = (c, (Slot)i, l); } } return r; }
    public static double Raw(int lv, bool stage) => Mix(Game.FoeLife(lv, stage), Game.FoeBite(lv, stage));
}
