using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

enum Prize { Gold, Dust, Key, Gem, Item, Fame }
/// <summary>Ein Ziel auf dem Wegweiser. Tab/Sub = wohin der Knopf führt (-1: läuft von selbst), Min = ab dieser Stufe sichtbar, Amount = Menge, bei Item die Seltenheit</summary>
sealed record Aim(string Id, string Text, double Goal, Func<Save, double> Value, Prize Pay, int Amount, int Tab = -1, int Sub = 0, int Min = 0);

/// <summary>Der Wegweiser: feste Ziele von der ersten Minute bis weit ins Spiel, drei sind immer sichtbar</summary>
static class Guide
{
    public const int Shown = 3;
    static double Worn(Save s) => s.Heroes.Sum(h => h.Gear.Count(g => g != null)); static double Full(Save s) => s.Heroes.Max(h => h.Gear.Count(g => g != null)); static double Lv(Save s) => s.Heroes.Max(h => h.Level);
    static double Slimes(Save s) => s.Bestiary.Where(x => x.Key.Contains("Schleim")).Sum(x => (double)x.Value); static double B(bool b) => b ? 1 : 0;
    static Aim Stage(int at, string why, Prize p, int n) => new("stufe" + at, $"Erreiche Stufe {Data.StageName(at).Replace(" Normal", "")}{why}", 1, s => B(s.BestStage >= at), p, n, 2);
    public static readonly Aim[] All =
    [
        new("kill1", "Besiege 20 Gegner", 20, s => s.Kills, Prize.Item, 1), new("baum1", "Lerne 3 Punkte im Skillbaum", 3, s => s.Heroes.Sum(h => h.Tree.Sum()), Prize.Gold, 3, 0, 1), new("trag1", "Lege 1 Teil an", 1, Worn, Prize.Dust, 5, 1),
        Stage(1, "", Prize.Gold, 4), new("schleim", "Besiege 50 Schleime", 50, Slimes, Prize.Item, 1), new("trag3", "Lege 3 Teile an", 3, Worn, Prize.Gold, 5, 1),
        new("train", "Kaufe 3-mal Training", 3, s => s.Upgrades.Sum(), Prize.Key, 1, 7, 0, 1), Stage(3, ", dort wartet der Magier", Prize.Item, 2), new("lv10", "Bringe einen Helden auf Level 10", 10, Lv, Prize.Gem, 1),
        new("stein", "Setze einen Edelstein ein", 1, s => s.Heroes.Sum(h => h.Gems.Count(g => g > 0)), Prize.Dust, 8, 0, 2), new("stern", "Verteile 3 Sterne", 3, s => s.Stars.Sum(), Prize.Gold, 6, 11, 0, 3), new("elite", "Besiege 10 Elitegegner", 10, s => s.Elites, Prize.Item, 2),
        new("auftrag", "Hole 1 Auftrag ab", 1, s => s.QuestsDone, Prize.Key, 1, 4, 0, Data.Board), new("wurf", "Benutze einmal den Würfel", 1, s => s.Rolls, Prize.Dust, 12, 1, 0, 16), new("ruhm", "Kaufe eine Freischaltung mit Ruhm", 1, s => s.Owned.Count, Prize.Gold, 8, 5, 0, 2),
        new("dun1", "Schließe einen Dungeon ab", 1, s => s.DungeonsDone, Prize.Item, 2, 3, 0, 5), new("truhe", "Klick eine Truhe auf der Leiste an", 1, s => s.ChestsClicked, Prize.Key, 1, -1, 0, 1), Stage(8, ", dort wartet der Priester", Prize.Item, 2),
        new("schmied", "Schmiede ein eigenes Teil", 1, s => s.Crafted, Prize.Gold, 10, 12, 0, 2), new("rang4", "Erreiche Schmiederang 4", 4, s => s.ForgeRank, Prize.Gem, 2, 12, 0, 8),
        new("boss", "Besiege 2 Bosse", 2, s => s.Bosses, Prize.Fame, 1, -1, 0, 4), new("knoten", "Mach im Skillbaum einen Pfad 10 Punkte stark", 10, s => s.Heroes.Max(h => Enumerable.Range(0, 3).Max(p => Tree.Spent(h, p))), Prize.Gem, 2, 0, 1), new("misch", "Verschmelze Teile zu einem selteneren", 1, s => s.Fusions, Prize.Dust, 12, 1),
        new("voll", "Statte einen Helden mit 7 Teilen aus", 7, Full, Prize.Item, 3, 1), new("lv20", "Bringe einen Helden auf Level 20", 20, Lv, Prize.Gem, 2), Stage(15, ", dort wartet der Schurke", Prize.Item, 2),
        new("tier", "Finde ein Haustier", 1, s => s.Pets.Count(p => p > 0), Prize.Gold, 12, 6, 0, 9), new("kill2", "Besiege 1000 Gegner", 1000, s => s.Kills, Prize.Key, 2), new("event", "Erlebe 5 Begegnungen am Weg", 5, s => s.Events, Prize.Dust, 15, -1, 0, 2),
        new("bild", "Fülle ein Sternbild mit 9 Sternen", 9, s => Enumerable.Range(0, 12).Max(z => s.Stars.Skip(z * 9).Take(9).Sum()), Prize.Fame, 1, 11, 0, 3), new("episch", "Finde ein episches Teil", 1, s => B(s.BestRarity >= 3), Prize.Gem, 2), new("auftrag5", "Hole 5 Aufträge ab", 5, s => s.QuestsDone, Prize.Key, 2, 4, 0, Data.Board),
        Stage(25, ", dort wartet der Berserker", Prize.Item, 3), new("lv30", "Bringe einen Helden auf Level 30", 30, Lv, Prize.Gem, 3), new("turm", "Erreiche Etage 10 im Turm", 10, s => s.Tower, Prize.Fame, 1, 3, 0, 20),
        new("kobold", "Fang einen Schatzkobold", 1, s => s.Goblins, Prize.Gold, 20, -1, 0, 6), new("dun10", "Schließe 10 Dungeons ab", 10, s => s.DungeonsDone, Prize.Item, 3, 3, 0, 5), new("fokus", "Beende eine Fokus-Expedition", 1, s => s.FocusDone, Prize.Key, 2, 8, 0, 8),
        Stage(35, ", dort wartet ein neuer Held", Prize.Item, 3), new("lv40", "Bringe einen Helden auf Level 40", 40, Lv, Prize.Gem, 3), new("fluch", "Besiege 3 Flüche", 3, s => s.CursesBeaten, Prize.Dust, 25, -1, 0, 12),
        new("welt", "Besiege einen Weltboss", 1, s => s.WorldKills, Prize.Item, 4, 13, 0, 10), new("lv50", "Bringe einen Helden auf Level 50", 50, Lv, Prize.Fame, 2), new("weg", "Wähle eine Spezialisierung", 1, s => s.Heroes.Count(h => h.Path > 0), Prize.Item, 4, 0, 4, 30), new("stein4", "Verschmelze einen Edelstein der Stufe 4", 4, s => s.BestGem, Prize.Fame, 1, 0, 2, 20),
        new("rang10", "Erreiche Schmiederang 10", 10, s => s.ForgeRank, Prize.Item, 4, 12, 0, 25), Stage(48, ", dort wartet ein neuer Held", Prize.Gem, 4), new("boss50", "Besiege 50 Bosse", 50, s => s.Bosses, Prize.Key, 3), new("weg4", "Wähle 4 Spezialisierungen", 4, s => s.Heroes.Count(h => h.Path > 0), Prize.Fame, 2, 0, 4, 40),
        Stage(65, ", dort wartet der letzte Held", Prize.Item, 4), new("neustart", "Wage einen Systemneustart", 1, s => s.Rebirths, Prize.Fame, 3, 2, 0, 60), new("welt10", "Besiege 10 Weltbosse", 10, s => s.WorldKills, Prize.Fame, 5, 13, 0, 40), new("rang20", "Erreiche Schmiederang 20", 20, s => s.ForgeRank, Prize.Fame, 3, 12, 0, 50), new("lv75", "Bringe einen Helden auf Level 75", 75, Lv, Prize.Gem, 5),
        Stage(80, "", Prize.Item, 5), new("kill3", "Besiege 50000 Gegner", 50000, s => s.Kills, Prize.Fame, 3), new("lv100", "Bringe einen Helden auf Level 100", 100, Lv, Prize.Item, 6),
    ];
    /// <summary>Die nächsten offenen Ziele in fester Reihenfolge; was noch gesperrt ist, wird übersprungen</summary>
    public static IEnumerable<Aim> Now(Save s) => Row(s, false).Concat(Row(s, true));
    /// <summary>Glückssache oder Geschmack: eigene Reihe, damit sie den Hauptweg nie blockieren</summary>
    static readonly HashSet<string> Aside = ["truhe", "kobold", "fokus", "fluch", "event", "tier", "neustart", "turm", "welt"];
    public static IEnumerable<Aim> Row(Save s, bool aside) => All.Where(a => Aside.Contains(a.Id) == aside && (a.Tab < 0 || Data.OpenPage(s, a.Tab)) && !s.Aims.Contains(a.Id) && s.BestStage >= a.Min).Take(Shown);
    public static bool Done(Save s, Aim a) => a.Value(s) >= a.Goal;
}

sealed partial class Game
{
    double AimGold(Aim a) => a.Amount * 40 * Data.Scale(S.BestStage); double AimDust(Aim a) => a.Amount * 3 * (1 + S.BestStage * .12);
    public string AimReward(Aim a) => a.Pay switch { Prize.Gold => $"{Fmt.N(AimGold(a))} Gold", Prize.Dust => $"{Fmt.N(AimDust(a))} Staub", Prize.Key => $"{a.Amount} Schlüssel", Prize.Gem => a.Amount == 1 ? "1 Edelstein" : $"{a.Amount} Edelsteine", Prize.Fame => $"{a.Amount} Ruhm", _ => $"1 Teil, mindestens {Data.Rarities[Math.Min(a.Amount, RarityBest)]}" };
    public bool ClaimAim(Aim a)
    {
        if (!Guide.Now(S).Contains(a) || !Guide.Done(S, a)) return false; S.Aims.Add(a.Id);
        switch (a.Pay)
        {
            case Prize.Gold: AddGold(AimGold(a)); break; case Prize.Dust: S.Dust += AimDust(a); break; case Prize.Key: S.Keys += a.Amount; break; case Prize.Fame: S.Fame += a.Amount; break; case Prize.Gem: for (int i = 0; i < a.Amount; i++) GainGem(1 + S.BestStage / 40); break;
            default:   // am liebsten ein Teil, das einem Helden der Gruppe noch fehlt
                Item best = RollItem(S.BestStage, 1.2, 0, Math.Min(a.Amount, RarityBest)); for (int i = 0; i < 40 && !S.Party.Any(c => S.Heroes[c].Gear[(int)best.Slot] == null && Fits(S.Heroes[c], best)); i++) { var n = RollItem(S.BestStage, 1.2, 0, Math.Min(a.Amount, RarityBest)); if (S.Party.Any(c => Fits(S.Heroes[c], n))) best = n; }
                best.New = true; S.ItemsFound++; S.BestRarity = Math.Max(S.BestRarity, best.Rarity); S.Bag.Insert(S.Bag.Count, best); Say($"Belohnung: {Data.ItemName(best)}", Data.RarityColor[best.Rarity]); break;
        }
        if (Visual) Play(Sfx.Rare); Changed(); return true;
    }
    public int ClaimAims() { int n = 0; while (Guide.Now(S).FirstOrDefault(a => Guide.Done(S, a)) is { } a && ClaimAim(a)) n++; return n; }
    readonly HashSet<string> _told = new(); bool _toldInit;
    /// <summary>Kurz Bescheid sagen, wenn ein sichtbares Ziel erreicht ist</summary>
    void TellAims() { foreach (var a in Guide.Now(S)) if (!_told.Contains(a.Id) && Guide.Done(S, a)) { _told.Add(a.Id); Rev++; if (_toldInit) Say($"Ziel erreicht: {a.Text}", 0xFF8CE868); } _toldInit = true; }
}
