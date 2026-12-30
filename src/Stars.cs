using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Ein Sternbild: acht Sterne geben Werte für die ganze Gruppe, der neunte eine eigene Wirkung im Kampf</summary>
sealed record Sign(string Name, uint Color, string Stats, string Points, string Links, string Power, string Desc);

/// <summary>Die Sternenkarte gilt für alle Helden und bleibt auch nach einem Neustart</summary>
static class Stars
{
    public const int Per = 9, Ranks = 3, Pole = 108, Count = 109, PoleNeeds = 150;
    /// <summary>So viele verteilte Sterne öffnen die Reihe</summary>
    public static readonly int[] RowNeeds = [0, 25, 75];
    // Points: Lage je Stern in Prozent. Links: Stern hängt am vorherigen mit dieser Nummer, der letzte braucht alle acht.
    public static readonly Sign[] Signs =
    [
        new("Schwert", 0xFFFF8A70, "AKAKAAKA", "8,96 23,80 20,48 54,82 37,65 53,48 67,33 80,19 96,3", "00111456", "Erster Schlag", "Der erste Treffer gegen jeden Gegner macht doppelten Schaden."),
        new("Schild", 0xFF7DB4FF, "DHDHDHDH", "50,97 28,80 72,80 16,56 84,56 16,26 84,26 50,14 50,52", "00012345", "Schildwache", "Zu Beginn jedes Kampfes bekommt jeder Held einen Schild über 12 % des Lebens."),
        new("Münze", 0xFFFFD75E, "GMGMGMGM", "50,95 22,82 78,82 8,52 92,52 22,20 78,20 50,7 50,50", "00012345", "Goldader", "Jeder 30. Gegner platzt auf und bringt 15-mal so viel Gold."),
        new("Buch", 0xFFB8E07A, "XRXRXRXR", "50,88 24,94 76,94 6,82 94,82 6,30 94,30 28,20 50,34", "00012345", "Fernstudium", "Helden auf der Ersatzbank lernen halb so schnell mit. Ohne dieses Bild lernt nur, wer kämpft."),
        new("Auge", 0xFF7DE8F2, "CKCKCKCK", "4,52 24,28 24,76 50,16 50,88 76,28 76,76 96,52 50,52", "00012345", "Wacher Blick", "Kritische Treffer markieren den Gegner: 3 Sekunden lang nimmt er 20 % mehr Schaden."),
        new("Kelch", 0xFFFF9AC0, "HLHLHLHH", "50,95 28,95 72,95 50,68 26,48 74,48 14,16 86,16 50,22", "00003345", "Siegestrunk", "Jeder besiegte Gegner heilt die Gruppe um 3 % Leben."),
        new("Wolf", 0xFFC8D4E4, "SOSOSOSO", "50,95 34,74 66,74 14,54 86,54 22,30 78,30 14,6 86,6", "00012345", "Leitwolf", "Dein Begleiter kämpft mit und beißt alle 2,5 Sekunden kräftig zu."),
        new("Sanduhr", 0xFFE8C070, "RSRSRSRS", "50,50 24,72 76,72 16,96 84,96 24,26 76,26 16,4 84,4", "00012005", "Vorbereitet", "Zu Beginn jedes Kampfes sind alle Fähigkeiten sofort bereit."),
        new("Krone", 0xFFFFC050, "BABABABA", "10,92 36,92 64,92 90,92 6,34 28,60 50,18 72,60 94,34", "00120456", "Königsmörder", "Bosse beginnen den Kampf mit 12 % weniger Leben."),
        new("Phönix", 0xFFFFA04A, "HDHDHDHD", "50,97 50,74 26,58 74,58 6,30 94,30 38,40 62,40 50,8", "00112311", "Wiedergeburt", "Der erste gefallene Held jeder Stufe steht mit halbem Leben wieder auf."),
        new("Komet", 0xFFA8B8FF, "ACACACAC", "16,4 39,8 10,28 30,32 52,38 36,54 58,60 74,76 94,94", "00013346", "Kometenschauer", "Alle 10 Sekunden schlägt ein Komet auf den stärksten Gegner ein."),
        new("Drache", 0xFF7EE08A, "BKBKBKBK", "94,94 78,80 60,88 46,72 54,52 36,40 48,22 30,14 10,24", "00123456", "Drachenzorn", "Alle 14 Sekunden fegt Drachenfeuer über alle Gegner und lässt sie brennen."),
    ];
    static readonly Dictionary<char, Stat> Letters = new() { ['A'] = Stat.Atk, ['H'] = Stat.Hp, ['D'] = Stat.Def, ['C'] = Stat.Crit, ['K'] = Stat.CritDmg, ['S'] = Stat.Speed, ['L'] = Stat.Leech, ['O'] = Stat.Dodge, ['R'] = Stat.Cdr, ['G'] = Stat.Gold, ['M'] = Stat.Magic, ['X'] = Stat.Xp, ['B'] = Stat.Boss };
    public static double PerRank(Stat s) => s switch { Stat.Atk => 1.5, Stat.Hp => 2, Stat.Def => 2, Stat.Crit => .5, Stat.CritDmg => 2, Stat.Speed => .7, Stat.Leech => .15, Stat.Dodge => .3, Stat.Cdr => .4, Stat.Gold => 2, Stat.Magic => 2, Stat.Xp => 1.5, _ => 1.5 };
    public static Stat StatOf(int n) => Letters[Signs[n / Per].Stats[n % Per]];
    public static bool Final(int n) => n != Pole && n % Per == 8;
    public static int Max(int n) => n == Pole ? 9999 : Final(n) ? 1 : Ranks;
    public static int Row(int sign) => sign / 4;
    public static int Parent(int n) => n % Per is 0 or 8 ? -1 : n / Per * Per + (Signs[n / Per].Links[n % Per] - '0');
    public static int Done(Save s, int sign) => s.Stars.Skip(sign * Per).Take(Per).Sum();
    public static bool RowOpen(int[] t, int row) => t.Take(row * 4 * Per).Sum() >= RowNeeds[row];
    /// <summary>Untere Reihen tragen die oberen, und in einem Bild hängt jeder Stern an seinem Vorgänger</summary>
    public static bool Open(int[] t, int n) => n == Pole ? t.Take(Pole).Sum() >= PoleNeeds : RowOpen(t, Row(n / Per)) && (Final(n) ? Enumerable.Range(n - 8, 8).All(i => t[i] >= Ranks) : Parent(n) is var p && (p < 0 || t[p] > 0));
    public static bool Can(Save s, int n) => s.StarPoints > 0 && s.Stars[n] < Max(n) && Open(s.Stars, n);
    public static bool Learn(Save s, int n) { if (!Can(s, n)) return false; s.Stars[n]++; return true; }
    public static bool Undo(Save s, int n) { if (s.Stars[n] == 0) return false; s.Stars[n]--; if (Enumerable.Range(0, Count).All(i => s.Stars[i] == 0 || Open(s.Stars, i))) return true; s.Stars[n]++; return false; }
    public static void Auto(Save s, int first = 0) { while (s.StarPoints > 0) { int n = Enumerable.Range(0, Count).Select(i => i == Pole ? i : (i + first * Per) % Pole).Where(i => Can(s, i)).DefaultIfEmpty(-1).First(); if (n < 0) return; s.Stars[n]++; } }
    public static void Apply(Save s, double[] add)
    {
        for (int n = 0; n < Pole; n++) if (s.Stars[n] > 0 && !Final(n)) { var st = StatOf(n); add[(int)st] += PerRank(st) * s.Stars[n]; }
        add[0] += s.Stars[Pole]; add[1] += s.Stars[Pole];
    }
}

sealed partial class Game
{
    /// <summary>Für die Selbsttests: welches vollendete Sternbild hat schon gewirkt?</summary>
    public readonly HashSet<int> StarsUsed = new(); bool _starRevived; double _comet = 4, _dragon = 8, _bite;
    bool Star(int sign) => S.Stars[sign * Stars.Per + 8] > 0;
    /// <summary>Beginn eines Kampfes</summary>
    void StarStart()
    {
        if (Star(1)) { StarsUsed.Add(1); foreach (var h in Heroes) if (h.Alive) Protect(h, .12, Stars.Signs[1].Color); }
        if (Star(7)) { StarsUsed.Add(7); foreach (var h in Heroes) Array.Clear(h.SkillCd); }
    }
    void TickStars(List<Unit> team, List<Unit> foes, double dt)
    {
        var best = team.MaxBy(h => h.Atk)!; var live = foes.Where(m => m.Alive && m.Spawn <= 0).ToList();
        if (Star(9) && !_starRevived && Heroes.FirstOrDefault(h => !h.Alive) is { } d) { _starRevived = true; StarsUsed.Add(9); d.Hp = d.MaxHp * .5; d.Stun = 0; Text(d, "WIEDERGEBURT", 0xFFFFA04A, 2); Add(Vfx.Pillar, d.X, d.Y, 0xFFFFA04A, .9, 10); Burst(d.X, d.Y + 7, 0xFFFFA04A, 24); }
        if (live.Count == 0) return;
        if (Star(6) && Pet is { } pet && (_bite -= dt) <= 0)
        {
            _bite = 2.5; StarsUsed.Add(6); var t = Nearest(live, pet.X)!; pet.Swing = .25; Add(Vfx.Claw, t.X, t.Y + 8, Stars.Signs[6].Color, .3, 10, 1); Hit(best, t, Roll(best, t, 1.5, out bool c), c, Stars.Signs[6].Color, 1, false);
        }
        if (Star(10) && (_comet -= dt) <= 0)
        {
            _comet = 10; StarsUsed.Add(10); float x = live.MaxBy(m => m.Hp)!.X; uint col = Stars.Signs[10].Color; Add(Vfx.Meteor, x, T.At(x) + 4, col, .5, 9);
            _later.Add((Time + .45, () => { Add(Vfx.Explosion, x, T.At(x) + 6, col, .7, 34); Add(Vfx.Ring, x, T.At(x) + 1, 0xFFFFFFFF, .5, 50); Shake = Math.Max(Shake, .25); foreach (var m in Mobs.ToList()) if (m.Alive && Math.Abs(m.X - x) < 40) Hit(best, m, Roll(best, m, Math.Abs(m.X - x) < 9 ? 4 : 1.6, out bool c), c, col, 2, false); }));
        }
        if (Star(11) && (_dragon -= dt) <= 0)
        {
            _dragon = 14; StarsUsed.Add(11); Shake = Math.Max(Shake, .2); foreach (var m in live) { if (!m.Alive) continue; Add(Vfx.Pillar, m.X, m.Y, 0xFFFF8A3C, .7, 10); m.Burn = best.Atk * .25; m.BurnLeft = 4; m.BurnColor = 0xFFFF8A3C; m.BurnBy = best; Hit(best, m, Roll(best, m, 1.5, out bool c), c, 0xFFFF8A3C, 2, false); }
        }
    }
    public void AutoStars(int first = 0) { Stars.Auto(S, first); Changed(); }
}
