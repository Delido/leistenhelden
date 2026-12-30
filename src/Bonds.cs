using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Zwei Helden, die zusammen mehr können. Wirkt, solange beide stehen.</summary>
sealed record Bond(int A, int B, string Name, uint Color, string Desc);

/// <summary>Jeder Held hat genau zwei Partner. Die neun Verbindungen bilden einen Kreis, darum schafft eine Fünfergruppe höchstens vier.</summary>
static class Bonds
{
    public const int Shield = 0, Spring = 1, Hunt = 2, Venom = 3, Ice = 4, Fire = 5, Pump = 6, Blood = 7, Watch = 8;
    public static readonly Bond[] All =
    [
        new(0, 3, "Heiliger Schild", 0xFFFFE27A, "Heilung gibt dem Ritter einen Schild über 15 % seines Lebens."),
        new(3, 8, "Lebensquell", 0xFF7ED957, "Beide heilen 30 % mehr. Was zu viel ist, wird zum Schild."),
        new(8, 1, "Jagdgründe", 0xFFB8C860, "Beide machen 25 % mehr Schaden an geschwächten Gegnern."),
        new(1, 4, "Giftmischer", 0xFF9CF050, "Vergiftete Gegner trifft der Schurke 35 % öfter kritisch."),
        new(4, 2, "Eisbrecher", 0xFF7DC8FF, "Nach der Frostnova: 6 s lang doppelt harte Krits des Schurken."),
        new(2, 7, "Flächenbrand", 0xFFFF9040, "Feuerball und Streubombe setzen in Brand: 80 % Schaden extra."),
        new(7, 5, "Volle Drehzahl", 0xFFF0B060, "Übertaktung und Blutrausch halten 50 % länger."),
        new(5, 6, "Blutpakt", 0xFFE84A5A, "Besiegt einer einen Gegner: beide 5 s lang 35 % mehr Schaden."),
        new(6, 0, "Totenwache", 0xFF5CE0A0, "Fällt der Ritter, kommt er 1× pro Stufe mit 40 % Leben zurück."),
    ];
    public static IEnumerable<int> Of(int cls) => Enumerable.Range(0, All.Length).Where(i => All[i].A == cls || All[i].B == cls);
    public static int Other(int bond, int cls) => All[bond].A == cls ? All[bond].B : All[bond].A;
    public static IEnumerable<int> In(IEnumerable<int> party) { var p = party.ToHashSet(); return Enumerable.Range(0, All.Length).Where(i => p.Contains(All[i].A) && p.Contains(All[i].B)); }
}

sealed partial class Game
{
    /// <summary>Für die Selbsttests: welche Verbindungen haben schon gewirkt?</summary>
    public readonly HashSet<int> BondsUsed = new(); bool _watched;
    Unit? Up(int cls) { foreach (var h in Heroes) if (h.Cls == cls && h.Alive) return h; return null; }
    bool Tied(int bond) => Tune.Bond > 0 && Up(Bonds.All[bond].A) != null && Up(Bonds.All[bond].B) != null;
    bool Use(int bond) { if (!Tied(bond)) return false; BondsUsed.Add(bond); return true; }
    /// <summary>Beim Losziehen kurz zeigen, wer hier mit wem verbunden ist</summary>
    void TellBonds()
    {
        if (!Visual || Tune.Bond <= 0) return; string now = string.Join(",", Bonds.In(Heroes.Select(h => h.Cls))); if (now == _toldBonds) return; bool first = _toldBonds == null; _toldBonds = now; if (first || now == "") return;
        var l = Bonds.In(Heroes.Select(h => h.Cls)).ToList(); Say((l.Count == 1 ? "Verbindung: " : "Verbindungen: ") + string.Join(", ", l.Select(i => Bonds.All[i].Name)), Bonds.All[l[0]].Color); foreach (int i in l) foreach (int c in new[] { Bonds.All[i].A, Bonds.All[i].B }) if (Up(c) is { } h) Add(Vfx.Ring, h.X, h.Y + 1, Bonds.All[i].Color, .8, 18);
    }
    string? _toldBonds;
    double BondCare(Unit by) => by.Cls is 3 or 8 && Use(Bonds.Spring) ? 1.3 : 1;
    void BondHeal(Unit by, Unit x, double heal, uint col)
    {
        double over = x.Hp + heal - x.MaxHp; if (over > 0 && by.Cls is (3 or 8) && Use(Bonds.Spring)) Protect(x, Math.Min(.1, over / x.MaxHp), col);
        if (by.Cls == 3 && x.Cls == 0 && Use(Bonds.Shield)) Protect(x, .15, Bonds.All[Bonds.Shield].Color);
    }
    /// <summary>Zuschlag auf den Schaden durch Verbindungen</summary>
    double BondHit(Unit h, Unit t, bool crit)
    {
        double q = 1; if (t.Weak > 0 && h.Cls is (1 or 8) && Use(Bonds.Hunt)) q *= 1.25; if (crit && h.Cls == 4 && t.Chill > 0 && Use(Bonds.Ice)) q *= 2; if (h.Pact > 0) q *= 1.35; return q;
    }
    void BondKill(Unit? by) { if (by is not { Hero: true, Cls: 5 or 6 } || !Use(Bonds.Blood)) return; foreach (int c in new[] { 5, 6 }) { var h = Up(c)!; if (h.Pact <= 0 && Visual) Add(Vfx.Aura, h.X, h.Y, Bonds.All[Bonds.Blood].Color, .7, 9); h.Pact = 5; } }
    bool BondSave(Unit h)
    {
        if (h.Cls != 0 || _watched || Tune.Bond <= 0 || Up(6) is not { } n) return false; _watched = true; BondsUsed.Add(Bonds.Watch); uint c = Bonds.All[Bonds.Watch].Color; h.Hp = h.MaxHp * .4; Text(h, "TOTENWACHE", c, 2); Add(Vfx.Pillar, h.X, h.Y, c, .9, 9); Bolt(n, h, c); return true;
    }
}
