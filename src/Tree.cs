using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>Was ein großer Knoten im Skillbaum an einer Fähigkeit verändert</summary>
enum Mod { Burn, Echo, Wide, Slay, Refund, Stun, Mark, Drain, Crit, Zone, Strike, Ward, TeamWard, TeamHeal, Long, Rush, Nova, Revive, Might }
record PathDef(string Name, Stat[] Small, (string Name, Mod Mod) Key, (string Name, Mod Mod) A, (string Name, Mod Mod) B, (string Name, Mod Mod) Key2, (string Name, Mod Mod) A2, (string Name, Mod Mod) B2);
sealed class Zone { public float X; public double Left = 4, Tick, Power; public Unit By = null!; public uint Color; public int Seed; }

/// <summary>
/// Drei Pfade je Held, jeder gehört zu einer seiner drei aktiven Fähigkeiten. Knoten je Pfad, von unten nach oben:
/// 0 klein | 1, 2 klein | 3 Schlüssel (verändert die Fähigkeit) | 4 klein, 5 Fähigkeit stärker | 6 oder 7 (nur einer) | 8 Meister
/// 9 klein, 10 Fähigkeit stärker | 11 zweiter Schlüssel | 12, 13 klein | 14 oder 15 (nur einer) | 16 Großmeister | 17 endlos
/// </summary>
static class Tree
{
    public const int PerPath = 18, Count = 54, Ranks = 5;
    static readonly int[][] Parents = [[], [0], [0], [1, 2], [3], [3], [4, 5], [4, 5], [6, 7], [8], [8], [9, 10], [11], [11], [12, 13], [12, 13], [14, 15], [16]];
    public static int[] ParentsOf(int n) => Parents[n % PerPath].Select(p => n / PerPath * PerPath + p).ToArray();
    public static bool Big(int n) => n % PerPath is 3 or 6 or 7 or 8 or 11 or 14 or 15 or 16 or 17;
    public static int Max(int n) => n % PerPath == 17 ? 9999 : Big(n) ? 1 : Ranks;
    public static int Other(int n) => (n % PerPath) switch { 6 or 14 => n + 1, 7 or 15 => n - 1, _ => -1 };
    public static double PerRank(Stat s) => s switch { Stat.Atk => 1.2, Stat.Hp => 1.5, Stat.Def => 1.8, Stat.Crit => .6, Stat.CritDmg => 2.4, Stat.Speed => .9, Stat.Leech => .25, Stat.Dodge => .5, Stat.Cdr => .6, Stat.Boss => 1.8, _ => 1.8 };
    /// <summary>So viel stärker wird die Fähigkeit je Rang der Knoten 5 und 10, und je Rang des endlosen Knotens</summary>
    public const double Boost = .04, Endless = .02;

    static PathDef P(string n, string small, string key, Mod k, string a, Mod am, string b, Mod bm, string k2, Mod km2, string a2, Mod am2, string b2, Mod bm2) => new(n, small.Select(c => c switch { 'A' => Stat.Atk, 'H' => Stat.Hp, 'D' => Stat.Def, 'C' => Stat.Crit, 'K' => Stat.CritDmg, 'S' => Stat.Speed, 'L' => Stat.Leech, 'O' => Stat.Dodge, 'R' => Stat.Cdr, _ => Stat.Boss }).ToArray(), (key, k), (a, am), (b, bm), (k2, km2), (a2, am2), (b2, bm2));
    public static readonly PathDef[][] Paths =
    [
        [ P("Schildkampf", "DHADHAD", "Breiter Stoß", Mod.Wide, "Erschütterung", Mod.Stun, "Deckung", Mod.Ward, "Nachhall", Mod.Echo, "Schwachpunkt", Mod.Mark, "Schildheilung", Mod.Drain), P("Klinge", "ACKSKAS", "Zweiter Schwung", Mod.Echo, "Gnadenstoß", Mod.Slay, "Siegesdurst", Mod.Drain, "Blutende Wunden", Mod.Burn, "Meisterhieb", Mod.Crit, "Schwertregen", Mod.Strike), P("Bollwerk", "HDRHDHO", "Schildwall", Mod.TeamWard, "Ausdauer", Mod.Long, "Vergeltung", Mod.Nova, "Feldlager", Mod.TeamHeal, "Marschbefehl", Mod.Rush, "Steh auf!", Mod.Revive) ],
        [ P("Hagel", "ASCACKA", "Zweite Salve", Mod.Echo, "Pfeilhimmel", Mod.Wide, "Brandpfeile", Mod.Burn, "Nagelboden", Mod.Zone, "Widerhaken", Mod.Mark, "Scharfschütze", Mod.Crit), P("Gift", "ARBKBAR", "Giftwolke", Mod.Zone, "Offene Wunde", Mod.Mark, "Frische Beute", Mod.Refund, "Doppelte Dosis", Mod.Echo, "Nervengift", Mod.Stun, "Ätzregen", Mod.Strike), P("Jagd", "SOHSOSH", "Langer Atem", Mod.Long, "Rudel", Mod.Rush, "Pfeilsturm", Mod.Nova, "Tarnung", Mod.TeamWard, "Feldküche", Mod.TeamHeal, "Rettungstrupp", Mod.Revive) ],
        [ P("Feuer", "ACKAAKC", "Entzünden", Mod.Burn, "Meteor", Mod.Strike, "Feuerteppich", Mod.Zone, "Flächenbrand", Mod.Wide, "Nachglühen", Mod.Echo, "Weißglut", Mod.Crit), P("Blitz", "ASCRSRA", "Überspringen", Mod.Wide, "Hochspannung", Mod.Crit, "Aufladen", Mod.Refund, "Gewitter", Mod.Strike, "Schocklähmung", Mod.Stun, "Nachladung", Mod.Echo), P("Frost", "HRDAHDB", "Eisfeld", Mod.Zone, "Tiefkühlung", Mod.Stun, "Eiskomet", Mod.Strike, "Kältebrand", Mod.Mark, "Eispanzer", Mod.TeamWard, "Eiszeit", Mod.Wide) ],
        [ P("Licht", "HRDHHRD", "Schutzengel", Mod.TeamWard, "Auferstehung", Mod.Revive, "Blendung", Mod.Nova, "Lichtflut", Mod.TeamHeal, "Beseelt", Mod.Rush, "Erhabenheit", Mod.Might), P("Zorn", "ACBAAKB", "Gleißen", Mod.Wide, "Himmelssäule", Mod.Strike, "Gnade", Mod.Drain, "Heiliges Feuer", Mod.Burn, "Urteil", Mod.Slay, "Göttliche Gunst", Mod.TeamHeal), P("Segen", "RHSRSRH", "Langer Segen", Mod.Long, "Gebet", Mod.TeamHeal, "Erleuchtung", Mod.Rush, "Geweihter Schild", Mod.TeamWard, "Strafgericht", Mod.Nova, "Wunder", Mod.Revive) ],
        [ P("Meuchler", "CKAKCKO", "Todesstoß", Mod.Slay, "Schwachstelle", Mod.Crit, "Der Nächste", Mod.Refund, "Schattenklon", Mod.Echo, "Vergiftete Klinge", Mod.Burn, "Rauchschleier", Mod.Ward), P("Klingen", "ASCOLAS", "Bumerang", Mod.Echo, "Aufschlitzen", Mod.Burn, "Klingensturm", Mod.Wide, "Adernschnitt", Mod.Drain, "Tödlicher Fächer", Mod.Slay, "Fußfallen", Mod.Zone), P("Gift", "RAHBARB", "Zersetzung", Mod.Mark, "Giftnebel", Mod.Zone, "Lähmung", Mod.Stun, "Nachwirkung", Mod.Echo, "Seuchenträger", Mod.Refund, "Säurebombe", Mod.Strike) ],
        [ P("Wirbel", "ASLAALK", "Endlosdrehung", Mod.Echo, "Blutspur", Mod.Drain, "Orkan", Mod.Wide, "Glühender Stahl", Mod.Burn, "Henker", Mod.Slay, "Mitgerissen", Mod.Stun), P("Erde", "HDAHHDA", "Nachbeben", Mod.Strike, "Schockwelle", Mod.Stun, "Lavaspalte", Mod.Zone, "Erdbeben", Mod.Wide, "Steinhaut", Mod.Ward, "Rissige Rüstung", Mod.Mark), P("Rausch", "SCLKSHL", "Zweite Luft", Mod.TeamHeal, "Dauerrausch", Mod.Long, "Kampfschrei", Mod.Nova, "Dickes Fell", Mod.TeamWard, "Raserei", Mod.Rush, "Nicht tot genug", Mod.Revive) ],
        [ P("Seelen", "ARLHALR", "Seelenraub", Mod.Drain, "Echo der Toten", Mod.Echo, "Letzter Atemzug", Mod.Slay, "Geisterfeuer", Mod.Burn, "Seelenlast", Mod.Mark, "Schnitter", Mod.Refund), P("Seuche", "AHRBHAB", "Seuchenherd", Mod.Zone, "Fluch", Mod.Mark, "Fäulnis", Mod.Burn, "Zweite Welle", Mod.Echo, "Siechtum", Mod.Stun, "Pestmahl", Mod.Drain), P("Knochen", "CKAKCKD", "Splitter", Mod.Wide, "Mark und Bein", Mod.Crit, "Knochenregen", Mod.Strike, "Knochenkäfig", Mod.Stun, "Zweiter Speer", Mod.Echo, "Knochenpanzer", Mod.Ward) ],
        [ P("Sprengstoff", "ACKAKAC", "Napalm", Mod.Burn, "Zweitzünder", Mod.Echo, "Großkaliber", Mod.Strike, "Kettensprengung", Mod.Wide, "Minenfeld", Mod.Zone, "Blendgranate", Mod.Stun), P("Strom", "RSACSCA", "Kurzschluss", Mod.Stun, "Überschlag", Mod.Wide, "Kondensator", Mod.Refund, "Überspannung", Mod.Crit, "Rückkopplung", Mod.Echo, "Stromzaun", Mod.Zone), P("Werkstatt", "HDRSHRD", "Turbo", Mod.Rush, "Dauerlauf", Mod.Long, "Energieschild", Mod.TeamWard, "Wartung", Mod.TeamHeal, "Überdruck", Mod.Nova, "Notstart", Mod.Revive) ],
        [ P("Leben", "HRHDHRD", "Rindenkleid", Mod.TeamWard, "Neues Leben", Mod.Revive, "Sporen", Mod.Nova, "Blütenmeer", Mod.TeamHeal, "Frühling", Mod.Rush, "Kraft des Waldes", Mod.Might), P("Dornen", "ABCAACB", "Dickicht", Mod.Zone, "Lebenssaft", Mod.Drain, "Brennnesseln", Mod.Burn, "Wucherung", Mod.Wide, "Fesseln", Mod.Stun, "Giftdorn", Mod.Mark), P("Wurzeln", "DHORDHO", "Regeneration", Mod.TeamHeal, "Uralte Rinde", Mod.Long, "Dornenausbruch", Mod.Nova, "Eichenhaut", Mod.TeamWard, "Wachstumsschub", Mod.Rush, "Aus der Erde", Mod.Revive) ],
    ];
    /// <summary>Kraft des Meisterknotens, Nummer in Data.Powers</summary>
    static readonly int[][] Masters = [[5, 4, 6], [4, 7, 8], [1, 0, 8], [6, 7, 8], [7, 4, 2], [4, 1, 2], [2, 1, 0], [1, 0, 8], [6, 5, 8]];
    public static int Master(int cls, int path) => Masters[cls][path];
    public static (string Name, Mod Mod)? ModOf(int cls, int n) { var p = Paths[cls][n / PerPath]; return (n % PerPath) switch { 3 => p.Key, 6 => p.A, 7 => p.B, 11 => p.Key2, 14 => p.A2, 15 => p.B2, _ => null }; }
    public static Stat? StatOf(int cls, int n) => (n % PerPath) switch { 0 or 1 or 2 => Paths[cls][n / PerPath].Small[n % PerPath], 4 => Paths[cls][n / PerPath].Small[3], 9 => Paths[cls][n / PerPath].Small[4], 12 or 13 => Paths[cls][n / PerPath].Small[n % PerPath - 7], _ => null };

    public static string Name(int cls, int n) => ModOf(cls, n) is { } m ? m.Name : StatOf(cls, n) is { } s ? Data.Stats[(int)s].Name : n % PerPath == 8 ? Data.Powers[Master(cls, n / PerPath)].Name : n % PerPath == 16 ? "Großmeister" : n % PerPath == 17 ? "Ohne Grenzen" : Data.Classes[cls].Skills[n / PerPath].Name;
    /// <summary>Die Schlüssel- und Meisterknoten bringen neben ihrer Wirkung Platz im gemeinsamen Beutel</summary>
    public static int BagAt(int n) => (n % PerPath) switch { 3 or 11 => 3, 8 or 16 => 5, _ => 0 };
    public static int BagOf(HeroSave h) => Enumerable.Range(0, Math.Min(Count, h.Tree.Length)).Where(n => h.Tree[n] > 0).Sum(BagAt);
    public static string Desc(int cls, int n) => Effect(cls, n) + (BagAt(n) is > 0 and var b ? $" Dazu +{b} Beutelplätze." : "");
    static string Effect(int cls, int n)
    {
        var s = Data.Classes[cls].Skills[n / PerPath]; if (StatOf(cls, n) is { } st) return $"+{PerRank(st).ToString("0.##", Fmt.De)} % {Data.Stats[(int)st].Name} je Rang."; if (n % PerPath == 16) return $"{s.Name} ist ein Viertel schneller wieder bereit."; if (n % PerPath == 17) return $"{s.Name} wirkt {Endless * 100:0} % stärker, dazu 1 % mehr Angriff und Leben. Dieser Knoten hat kein Ende."; if (n % PerPath is 5 or 10) return $"{s.Name} wirkt {Boost * 100:0} % stärker je Rang."; if (n % PerPath == 8) return Data.Powers[Master(cls, n / PerPath)].Desc;
        return s.Name + ": " + ModOf(cls, n)!.Value.Mod switch
        {
            Mod.Burn => "Getroffene erleiden in den nächsten 4 Sekunden noch einmal 40 % des Schadens.", Mod.Echo => "Schlägt kurz darauf ein zweites Mal zu, mit halber Stärke.",
            Mod.Wide => s.Kind switch { Kind.Chain => "Springt drei weitere Male und darf Gegner dabei doppelt treffen.", Kind.Aoe => "Erreicht jeden Gegner im Kampf und macht 25 % mehr Schaden.", _ => "Trifft auch die zwei nächsten Gegner, mit 60 % Stärke." },
            Mod.Slay => "Doppelter Schaden gegen Gegner unter 35 % Leben.", Mod.Refund => "Besiegt sie einen Gegner, ist sie in der halben Zeit wieder bereit.", Mod.Stun => "Betäubt Getroffene 1 Sekunde länger, Bosse nur kurz.",
            Mod.Mark => "Getroffene nehmen 6 Sekunden lang 20 % mehr Schaden, von allen Helden.", Mod.Drain => "Jeder Treffer heilt den Helden um 4 % seines Lebens.", Mod.Crit => "Trifft immer kritisch.",
            Mod.Zone => "Der Boden bleibt 4 Sekunden lang gefährlich für alle Gegner, die darauf stehen.", Mod.Strike => "Danach kracht es von oben: 90 % zusätzlich auf das Ziel, die Hälfte auf Gegner daneben.", Mod.Ward => "Gibt dem Helden einen Schild über 20 % seines Lebens.",
            Mod.TeamWard => "Gibt allen Helden einen Schild über 15 % ihres Lebens.", Mod.TeamHeal => "Heilt dabei alle Helden um 10 % ihres Lebens.", Mod.Long => "Wirkt 60 % länger.", Mod.Might => "Danach machen alle Helden 5 Sekunden lang 15 % mehr Schaden.", Mod.Rush => "Alle anderen Helden warten 2 Sekunden weniger auf ihre Fähigkeiten.",
            Mod.Nova => "Trifft gleichzeitig alle Gegner für 100 % Angriff.", _ => "Holt einmal pro Stufe einen gefallenen Helden mit 40 % Leben zurück.",
        };
    }
    /// <summary>Voraussetzung: einer der Knoten darunter ist voll und die Alternative nicht gewählt</summary>
    public static bool Open(int[] t, int n) { var p = ParentsOf(n); return (p.Length == 0 || p.Any(q => t[q] >= Max(q))) && (Other(n) < 0 || t[Other(n)] == 0); }
    public static bool Can(HeroSave h, int n) => h.TreePoints > 0 && h.Tree[n] < Max(n) && Open(h.Tree, n);
    public static bool Learn(HeroSave h, int n) { if (!Can(h, n)) return false; h.Tree[n]++; return true; }
    /// <summary>Einen Rang zurücknehmen, solange darüber nichts den Halt verliert</summary>
    public static bool Undo(HeroSave h, int n) { if (h.Tree[n] == 0) return false; h.Tree[n]--; if (Enumerable.Range(0, Count).All(i => h.Tree[i] == 0 || Open(h.Tree, i))) return true; h.Tree[n]++; return false; }
    public static int Spent(HeroSave h, int path) => h.Tree.Skip(path * PerPath).Take(PerPath).Sum();
    /// <summary>Für die Testläufe: Pfad nach Pfad nach oben, danach Reste füllen</summary>
    public static void Auto(HeroSave h, int first, bool b)
    {
        while (h.TreePoints > 0) { int n = Enumerable.Range(0, 3).SelectMany(p => new[] { 16, b ? 15 : 14, 11, 10, 8, b ? 7 : 6, 3, 13, 12, 9, 5, 4, 2, 1, 0 }.Select(q => (p + first) % 3 * PerPath + q)).Append(first % 3 * PerPath + 17).Where(q => Can(h, q)).DefaultIfEmpty(-1).First(); if (n < 0) return; h.Tree[n]++; }
    }
    public static void Apply(HeroSave h, HeroStats r, double[] add)
    {
        int best = 0; for (int n = 0; n < Count; n++)
        {
            int v = h.Tree[n]; if (v == 0) continue; int p = n / PerPath;
            if (StatOf(h.Cls, n) is { } s) add[(int)s] += PerRank(s) * v; else if (n % PerPath is 5 or 10) r.Boost[p] += Boost * v; else if (n % PerPath == 16) r.Fast |= 1 << p; else if (n % PerPath == 17) { r.Boost[p] += Endless * v; add[0] += v; add[1] += v; } else if (n % PerPath == 8) r.Powers.Add(Master(h.Cls, p)); else r.Mods[p] |= 1u << (int)ModOf(h.Cls, n)!.Value.Mod;
        }
        for (int p = 0; p < 3; p++) if (h.Tree[p * PerPath + 3] > 0 && Spent(h, p) > best) { best = Spent(h, p); r.Path = p; }
    }

    // ---------- Symbole ----------
    const string Skull = ".111111.|11111111|1kk11kk1|1kk11kk1|111kk111|.111111.|.1k11k1.|.1.11.1.", Aim = "..1111..|.1....1.|1..11..1|1.1ww1.1|1.1ww1.1|1..11..1|.1....1.|..1111..";
    static readonly string?[] StatIcons = [null, ".11..11.|11111111|1w111111|11111112|.111112.|..1112..|...12...|........", null, Aim, null, null, null, "......11|....1111|..111112|.1111122|11.1122.|...122..|..12....|.1......", "..1111..|.1wwww1.|1ww1www1|1ww1www1|1ww111w1|1wwwwww1|.1wwww1.|..1111..", null, null, null, Skull];
    static readonly Kind[] StatKinds = [Kind.Single, Kind.Heal, Kind.BuffDef, Kind.Aoe, Kind.Aoe, Kind.BuffSpeed, Kind.Poison];
    static readonly string?[] ModIcons =
    [
        "...1....|..11....|..111.1.|.1121.11|.1122111|112ww211|11wwww11|.111111.", "11..11..|.11..11.|..11..11|..11..11|..11..11|.11..11.|11..11..|........", "........|..1..1..|.11..11.|11111111|11111111|.11..11.|..1..1..|........", Skull, "..1111.1|.1....11|1....111|1.......|1......1|1......1|.1....1.|..1111..",
        "...1....|.11111..|..111...|.1.1..1.|.....111|.1....1.|111.....|.1......", Aim, null, null, "........|.1...1..|1.1.1.1.|..1...1.|.111111.|11222211|12222221|.111111.", "......11|....112.|...1122.|.111122.|11w112..|1www1...|11w11...|.111....", null,
        "111..111|1w1..1w1|111..111|.1....1.|..1111..|..1ww1..|..1111..|...11...", null, "11111111|.1wwww1.|..1ww1..|...11...|...11...|..1..1..|.1.ww.1.|11111111", null, "1..11..1|.1.11.1.|..1ww1..|11wwww11|11wwww11|..1ww1..|.1.11.1.|1..11..1", "...ww...|...ww...|.wwwwww.|...ww...|...ww...|1..ww..1|11....11|.111111.", "..11.11.|.1111111|.1w11111|.1111111|..11111.|1..111..|11..1..1|.111111.",
    ];
    static readonly Dictionary<Mod, Kind> ModKinds = new() { [Mod.Drain] = Kind.Poison, [Mod.Crit] = Kind.Aoe, [Mod.Ward] = Kind.BuffDef, [Mod.TeamHeal] = Kind.Heal, [Mod.Rush] = Kind.BuffSpeed };
    public static Sprite StatIcon(Stat s, uint c) => StatIcons[(int)s] is { } g ? Sprites.Small(g, c) : (int)s < StatKinds.Length ? Sprites.SkillIcon(StatKinds[(int)s], c) : Sprites.Small(s switch { Stat.Gold => "..1111..|.1w1111.|1w122111|11211111|11211112|11122112|.111112.|..2222..", Stat.Magic => "...1....|...w....|..1w1...|1wwwww1.|..1w1...|...w..1.|...1.1w1|......1.", _ => "...1....|..111...|.11w11..|11www11.|..1w1...|..1w1...|..1w1...|..111..." }, c);
    public static Sprite Icon(int cls, int n, uint c)
    {
        if (n % PerPath == 8) return Sprites.Small("1......1|11.11.11|11111111|1w1ww1w1|11111111|.111111.|........|.111111.", 0xFFFFD75E); if (n % PerPath == 16) return Sprites.Small("..1111..|.1w..11.|1w..1.11|1..1...1|1.11111.|1..1...1|.1....1.|..1111..", c); if (n % PerPath == 17) return Sprites.Small("........|.11..11.|1w.11..1|1..11..1|1..11..1|1..11.w1|.11..11.|........", 0xFFFFD75E); if (n % PerPath is 5 or 10) return Sprites.SkillIcon(Data.Classes[cls].Skills[n / PerPath].Kind, c);
        if (StatOf(cls, n) is { } s) return StatIcons[(int)s] is { } g ? Sprites.Small(g, c) : Sprites.SkillIcon(StatKinds[(int)s], c); var m = ModOf(cls, n)!.Value.Mod; return ModIcons[(int)m] is { } q ? Sprites.Small(q, c) : Sprites.SkillIcon(ModKinds[m], c);
    }
}

sealed partial class Game
{
    /// <summary>Boden, der nach einer Fähigkeit weiterwirkt</summary>
    public readonly List<Zone> Zones = new(); readonly List<(double At, Action Do)> _later = new(); bool _revived;
    /// <summary>Für die Selbsttests: welche Veränderung hat bei wem schon gewirkt?</summary>
    public readonly HashSet<string> ModsUsed = new();
    static bool Has(Unit h, int k, Mod m) => k < 3 && (h.St.Mods[k] >> (int)m & 1) != 0;
    bool Use(Unit h, int k, Mod m) { if (!Has(h, k, m)) return false; ModsUsed.Add($"{h.Cls}.{k}.{m}"); return true; }
    public static uint ShotColor(Unit h) => h.St.Path >= 0 ? Data.Classes[h.Cls].Skills[h.St.Path].Color : Data.Classes[h.Cls].Shot;
    public double Might; void ClearTree() { Might = Eclipse = 0; if (Zones.Count > 0) Zones.Clear(); if (_later.Count > 0) _later.Clear(); }

    void TickTree(List<Unit> team, List<Unit> foes, double dt)
    {
        for (int i = 0; i < _later.Count; i++) if (_later[i].At <= Time) { var a = _later[i].Do; _later.RemoveAt(i--); a(); }
        Might -= dt; foreach (var h in team) if (h.Ward > 0 && (h.WardLeft -= dt) <= 0) h.Ward = 0;
        for (int i = Zones.Count - 1; i >= 0; i--)
        {
            var z = Zones[i]; if ((z.Left -= dt) <= 0) { Zones.RemoveAt(i); continue; } if ((z.Tick -= dt) > 0) continue; z.Tick = .5;
            foreach (var m in foes) if (m.Alive && m.Spawn <= 0 && Math.Abs(m.X - z.X) < 34) Hit(z.By, m, Roll(z.By, m, z.Power, out bool c), c, z.Color, 1, false);
        }
        foreach (var m in foes)
        {
            m.Mark = Math.Max(0, m.Mark - dt); if (!m.Alive || m.BurnLeft <= 0) continue; m.BurnLeft -= dt; m.Suffer(9, dt); if (Visual && R.NextDouble() < dt * 14) Puff(m.X + R.Next(-5, 6), m.Y + R.Next(3, 14), m.BurnColor, -30); if (m.Hp <= 0) Kill(m, m.BurnBy);
        }
    }
    void SkillHit(Unit h, Unit m, double pw, SkillDef s, int k, double stun = 0)
    {
        if (!m.Alive) return; double d = Roll(h, m, pw, out bool c); if (m.Hp < m.MaxHp * .35 && Use(h, k, Mod.Slay)) d *= 2; if (Use(h, k, Mod.Crit) && !c) { d *= 1 + h.St.CritDmg / 100; c = true; }
        if (Use(h, k, Mod.Burn)) m.Sear(h, d * .4 / 4, 4, s.Color); if (Use(h, k, Mod.Drain)) h.Hp = Math.Min(h.MaxHp, h.Hp + h.MaxHp * .04);
        if (Use(h, k, Mod.Stun)) stun += 1; if (stun > 0) { m.Stun = Math.Max(m.Stun, m.Boss ? s.Kind == Kind.Single ? 0 : stun * .3 : stun); Interrupt(m); }
        if (h.Cls == 1 && k < 2) m.Weak = Data.WeakenFor; if (h.Cls == 2 && k == 2) m.Chill = 6; if (k == 0 && h.Cls is 2 or 7 && Use(Bonds.Fire)) m.Sear(h, d * .8 / 3, 3, s.Color); if (h.Cls == 6 && k == 0) foreach (var x in Heroes) if (x.Alive) x.Hp = Math.Min(x.MaxHp, x.Hp + x.MaxHp * Data.SoulHeal);
        Hit(h, m, d, c, s.Color, 2); if (Use(h, k, Mod.Mark)) m.Mark = 6; if (!m.Alive && Use(h, k, Mod.Refund)) h.SkillCd[k] = Math.Min(h.SkillCd[k], s.Cd * .5);
    }
    /// <summary>Angriffsfähigkeit ausführen, samt allem, was der Skillbaum daran verändert</summary>
    void Attack(Unit h, Unit t, double pw, SkillDef s, int k, bool echo = false)
    {
        var foes = Mobs.Where(m => m.Alive).ToList(); if (foes.Count == 0) return; if (!t.Alive) t = Nearest(foes, h.X)!; if (s.Kind == Kind.Single && Has(h, k, Mod.Slay)) t = foes.Where(m => m.Spawn <= 0 && Math.Abs(m.X - h.X) < 90).DefaultIfEmpty(t).MinBy(m => m.Hp / m.MaxHp)!; bool wide = Use(h, k, Mod.Wide); float tx = t.X;
        switch (s.Kind)
        {
            case Kind.Single: SkillHit(h, t, pw, s, k, s.Extra); if (wide) foreach (var m in foes.Where(m => m != t).OrderBy(m => Math.Abs(m.X - tx)).Take(2)) { SkillHit(h, m, pw * .6, s, k, s.Extra * .5); Add(Vfx.Impact, m.X, m.Y + 7, s.Color, .3, 12); } break;
            case Kind.Aoe: foreach (var m in foes) if (wide || Math.Abs(m.X - tx) < 72) SkillHit(h, m, wide ? pw * 1.25 : pw, s, k, s.Extra); if (wide) Add(Vfx.Ring, tx, t.Y + 1, s.Color, .6, 80); break;
            case Kind.Chain: var o = h; var l = foes.OrderBy(m => Math.Abs(m.X - tx)).ToList(); int n = wide ? (int)s.Extra + 3 : Math.Min(l.Count, (int)s.Extra); for (int i = 0; i < n; i++) { var m = l[i % l.Count]; if (!m.Alive) continue; if (o != m) Bolt(o, m, s.Color); SkillHit(h, m, i < l.Count ? pw : pw * .6, s, k); o = m; } break;
            case Kind.Poison: t.Venom(h, h.Atk * pw / s.Extra, s.Extra); SkillHit(h, t, .5, s, k); break;
        }
        if (echo) return;
        if (Use(h, k, Mod.Echo)) _later.Add((Time + .45, () => { if (!h.Alive || Nearest(Mobs, h.X) is not { } q) return; h.Swing = .25; SkillFx(h, q, k, s); Attack(h, q, pw * .5, s, k, true); }));
        if (Use(h, k, Mod.Zone)) Zones.Add(new Zone { X = tx, Power = pw * (s.Kind == Kind.Poison ? .04 : .07), By = h, Color = s.Color, Seed = R.Next(9999) });
        if (Use(h, k, Mod.Strike)) { Add(Vfx.Meteor, tx, T.At(tx) + 4, s.Color, .5, 6); _later.Add((Time + .45, () => { bool ice = h.Cls == 2 && k == 2; Add(ice ? Vfx.Ice : Vfx.Explosion, tx, T.At(tx) + (ice ? 0 : 6), s.Color, ice ? 1 : .6, 30); Add(Vfx.Ring, tx, T.At(tx) + 1, 0xFFFFFFFF, .5, 46); Shake = Math.Max(Shake, .2); foreach (var m in Mobs.ToList()) if (m.Alive && Math.Abs(m.X - tx) < 44) Hit(h, m, Roll(h, m, pw * (Math.Abs(m.X - tx) < 9 ? .9 : .45), out bool c), c, s.Color, 2); })); }
        if (Use(h, k, Mod.Ward)) Protect(h, .2, s.Color);
    }
    /// <summary>Gift tötet erst später, die Wartezeit soll trotzdem sinken</summary>
    void PoisonKill(Unit m) { if (m.PoisonLeft <= 0 || m.PoisonBy is not { } h) return; for (int k = 0; k < 3; k++) { var s = Data.Classes[h.Cls].Skills[k]; if (s.Kind == Kind.Poison && Use(h, k, Mod.Refund)) h.SkillCd[k] = Math.Min(h.SkillCd[k], s.Cd * .5); } }
    void Protect(Unit h, double part, uint col) { h.Ward = Math.Max(h.Ward, h.MaxHp * part); h.WardMax = h.Ward; h.WardLeft = 8; Add(Vfx.Aura, h.X, h.Y, col, .6, 9); }
    /// <summary>Was der Skillbaum an Heilungen und Verstärkungen verändert</summary>
    void Support(Unit h, SkillDef s, int k, List<Unit> team)
    {
        if (Use(h, k, Mod.TeamWard)) foreach (var x in team) Protect(x, .15, s.Color);
        if (Use(h, k, Mod.TeamHeal)) foreach (var x in team) { x.Hp = Math.Min(x.MaxHp, x.Hp + x.MaxHp * .1); Text(x, "+" + Fmt.N(x.MaxHp * .1), 0xFF7ED957); }
        if (Use(h, k, Mod.Rush)) foreach (var x in team) if (x != h) for (int i = 0; i < 4; i++) x.SkillCd[i] = Math.Max(0, x.SkillCd[i] - 2);
        if (Use(h, k, Mod.Might)) { Might = 5; Aura(team, s.Color); }
        if (Use(h, k, Mod.Nova)) { foreach (var m in Mobs.ToList()) if (m.Alive) { Hit(h, m, Roll(h, m, 1 * (1 + h.St.Boost[k]), out bool c), c, s.Color, 2); Add(Vfx.Pillar, m.X, m.Y, s.Color, .5, 6); } Add(Vfx.Ring, h.X, h.Y + 2, s.Color, .7, 90); }
        if (CanRevive(h, k) && Use(h, k, Mod.Revive)) { var d = Heroes.First(x => !x.Alive); _revived = true; d.Hp = d.MaxHp * .4; d.Stun = 0; Text(d, "ZURÜCK", 0xFFFFE27A, 2); Add(Vfx.Pillar, d.X, d.Y, 0xFFFFE27A, .9, 10); }
    }
    bool CanRevive(Unit h, int k) => !_revived && Has(h, k, Mod.Revive) && Heroes.Any(x => !x.Alive);
    public void AutoTree() { foreach (var h in S.Heroes) Tree.Auto(h, h.Cls switch { 0 or 5 => 1, 3 => 0, _ => 0 }, h.Cls % 2 == 1); Changed(); }
}
