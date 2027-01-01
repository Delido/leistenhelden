using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

enum Slot { Waffe, Helm, Rüstung, Handschuhe, Stiefel, Ring, Amulett }
enum Stat { Atk, Hp, Def, Crit, CritDmg, Speed, Leech, Dodge, Cdr, Gold, Magic, Xp, Boss }
enum Kind { Aoe, Single, Chain, Heal, BuffAtk, BuffDef, BuffSpeed, Poison, Passive }

record StatDef(string Name, double Min, double Max);
record SkillDef(string Name, string Desc, Kind Kind, double Cd, double Power, double Extra, uint Color, Stat Stat = Stat.Atk);
record ClassDef(string Name, string Role, double Hp, double Atk, double Def, double Speed, float Range, int UnlockStage, uint Shot, SkillDef[] Skills);
record MonsterDef(string Name, string Sprite, double Hue, double Sat, double Light, double Hp, double Atk, double Speed, float Range);
record ActDef(string Name, uint Ground, uint GroundDark, uint Grass, MonsterDef[] Mobs, MonsterDef MidBoss, MonsterDef Boss);
record PowerDef(string Name, string Desc);
record Achievement(string Id, string Name, string Desc, double Goal, Func<Save, double> Value);
record PetDef(string Name, string Sprite, double Hue, double Sat, double Light, Stat Stat, double Bonus);
record DungeonDef(string Name, string Desc, string Loot, int Unlock, int Theme, uint Color);
record UnlockDef(string Id, string Name, string Desc, int Cost, int Stage, int Skin = -1);
record SetDef(string Name, Stat S2, double V2, Stat S4, double V4, int Power);
record GemDef(string Name, Stat Stat, double Base, uint Color);
record UpgradeDef(string Name, string Desc, double Cost, double Growth);

static class Data
{
    public const int StagesPerAct = 10, StagesPerDiff = 80;
    public static readonly string[] Difficulties = ["Normal", "Schwer", "Albtraum", "Hölle", "Kosmos"];
    public static readonly string[] Rarities = ["Gewöhnlich", "Ungewöhnlich", "Selten", "Episch", "Legendär", "Mythisch", "Uralt", "Astral", "Göttlich", "Kosmisch"];
    public static readonly uint[] RarityColor = [0xFFA9A6B8, 0xFF6FCF6A, 0xFF4FA4F7, 0xFFB57BF5, 0xFFF0A03C, 0xFFE8505B, 0xFF2FD3B5, 0xFF7DE8F2, 0xFFFFE27A, 0xFFFF7AD9];
    public static readonly double[] RarityMul = [1, 1.15, 1.32, .. Enumerable.Range(1, 7).Select(k => Math.Round(1.32 * Math.Pow(Tune.Rare, k), 2))];
    /// <summary>Ab dieser Stufe fällt die Seltenheit. Darüber: ab dann kann man sie herstellen oder als Belohnung bekommen.</summary>
    public static readonly int[] RarityFrom = [0, 0, 5, 24, 52, 76, 105, 135, 165, 200], RarityMake = [0, 0, 0, 12, 42, 64, 90, 120, 150, 185], FuseNeed = [3, 3, 4, 6, 8, 10, 10, 10, 10];
    public static int RarityCap(int stage) => RarityFrom.Count(f => stage >= f) - 1; public static int RarityTop(int stage) => RarityMake.Count(f => stage >= f) - 1;
    /// <summary>Fassungen in einem Teil. Ein Edelstein wirkt dort mit halber Kraft, dafür passt jede Art in jedes Teil einmal.</summary>
    public static int Sockets(int r) => r >= 6 ? 3 : r >= 4 ? 2 : r >= 2 ? 1 : 0;
    public static double InlayBonus(int gem) => GemBonus(gem / 100, gem % 100) * .5;
    public static int MaxAffixes(int r) => Math.Min(6, r == 0 ? 0 : 1 + (r + 1) / 2);

    public static readonly StatDef[] Stats =
    [
        new("Angriff", 6, 16), new("Leben", 6, 18), new("Rüstung", 8, 22), new("Krit-Chance", 2, 6), new("Krit-Schaden", 10, 30), new("Angriffstempo", 3, 9),
        new("Lebensraub", .5, 2), new("Ausweichen", 1, 4), new("Fähigkeitstempo", 2, 6), new("Goldfund", 8, 25), new("Beuteglück", 6, 20), new("Erfahrung", 5, 15), new("Bossschaden", 8, 20),
    ];

    /// <summary>Wie viel mehr Kampfkraft eine Kraft wirklich bringt, im Kampf gemessen. 0 = steckt schon in den Werten (Lebensraub, Gold, Bossschaden, Abklingzeit)</summary>
    public static readonly double[] PowerWorth = [.11, .01, 0, 0, .04, .04, .02, 0, 0, .1, .15, .15];
    public static readonly PowerDef[] Powers =
    [
        new("Kettenblitz", "20 % der Treffer springen auf 3 weitere Gegner über (60 % Schaden)."), new("Kettenreaktion", "Besiegte Gegner explodieren für 80 % Angriff."),
        new("Vampirfürst", "+8 % Lebensraub."), new("Goldrausch", "+60 % Gold für die ganze Gruppe."), new("Doppelschlag", "25 % Chance, sofort erneut zuzuschlagen."),
        new("Dornenpanzer", "Wirft 60 % des erlittenen Schadens zurück."), new("Phönix", "Steht mit 30 % Leben wieder auf. Rettet pro Stufe nur einen Helden der Gruppe."), new("Titanentöter", "+60 % Schaden gegen Bosse."),
        new("Zeitriss", "Fähigkeiten laden 25 % schneller."), new("Übertakter", "+1 % Schaden je 1 % CPU-Auslastung deines PCs."), new("Nachteule", "+40 % Schaden zwischen 20 und 6 Uhr."),
        new("Bildschirmschoner", "+50 % Schaden, sobald du 1 Minute nicht am PC bist."),
    ];

    static SkillDef S(string n, string d, Kind k, double cd, double p, double e, uint c, Stat s = Stat.Atk) => new(n, d, k, cd, p, e, c, s);
    public static readonly ClassDef[] Classes =
    [
        new("Ritter", "Schild der Gruppe", 1.7, .9, 1.8, .9, 15, 0, 0xFFCDD5E2,
        [ S("Schildstoß", "Trifft ein Ziel und betäubt es.", Kind.Single, 7, 1.8, 1.5, 0xFF6FA8F0), S("Rundumhieb", "Trifft alle Gegner in der Nähe.", Kind.Aoe, 9, 1.4, 0, 0xFFCDD5E2),
          S("Bollwerk", "Senkt den Schaden der Gruppe.", Kind.BuffDef, 18, .25, 5, 0xFF6FA8F0), S("Eisenhaut", "Dauerhaft mehr Leben.", Kind.Passive, 0, 5, 0, 0xFF6FA8F0, Stat.Hp) ]),
        new("Waldläufer", "Schwächt die Gegner", .9, 1.33, .8, 1.25, 120, 0, 0xFFFFD75E,
        [ S("Pfeilhagel", "Trifft alle in der Nähe. Sie machen 5 s lang 40 % weniger Schaden.", Kind.Aoe, 8, 1.5, 0, 0xFF7ED957), S("Giftpfeil", "Vergiftet das Ziel. Es macht 5 s lang 40 % weniger Schaden.", Kind.Poison, 6, 4.8, 5, 0xFF7ED957),
          S("Jagdfieber", "Erhöht das Tempo der Gruppe.", Kind.BuffSpeed, 20, .25, 6, 0xFFFFD75E), S("Adlerauge", "Dauerhaft mehr Krit-Chance.", Kind.Passive, 0, 1.5, 0, 0xFF7ED957, Stat.Crit) ]),
        new("Magier", "Flächenschaden", .75, 1.35, .6, .75, 110, 3, 0xFFB57BF5,
        [ S("Feuerball", "Explodiert in einer großen Fläche.", Kind.Aoe, 6, 1.75, 0, 0xFFF08A3C), S("Blitzkette", "Springt über bis zu 4 Gegner.", Kind.Chain, 8, 1.8, 4, 0xFF7DE8F2),
          S("Frostnova", "Friert alle Gegner kurz ein.", Kind.Aoe, 14, .9, 1.8, 0xFF4FA4F7), S("Arkane Macht", "Dauerhaft mehr Angriff.", Kind.Passive, 0, 4, 0, 0xFFB57BF5, Stat.Atk) ]),
        new("Priester", "Heilt die Gruppe", 1.0, .65, 1.0, .9, 95, 8, 0xFFFFE27A,
        [ S("Heilendes Licht", "Heilt alle Helden.", Kind.Heal, 7, .08, 0, 0xFF7ED957), S("Heiliger Zorn", "Lichtstrahl auf ein Ziel.", Kind.Single, 8, 3.0, 0, 0xFFFFE27A),
          S("Segen", "Erhöht den Angriff der Gruppe.", Kind.BuffAtk, 18, .25, 7, 0xFFFFD75E), S("Andacht", "Fähigkeiten laden dauerhaft schneller.", Kind.Passive, 0, 2, 0, 0xFFFFE27A, Stat.Cdr) ]),
        new("Schurke", "Kritische Einzelziele", 1.4, 1.25, 1.0, 1.4, 15, 15, 0xFF9AA3B5,
        [ S("Meucheln", "Gewaltiger Schlag auf ein Ziel.", Kind.Single, 7, 3.2, 0, 0xFFE04A55), S("Klingenfächer", "Trifft alle Gegner in der Nähe.", Kind.Aoe, 8, 2.8, 0, 0xFFCDD5E2),
          S("Giftklinge", "Vergiftet das Ziel über 5 Sekunden.", Kind.Poison, 9, 3.2, 5, 0xFF7ED957), S("Präzision", "Dauerhaft mehr Krit-Schaden.", Kind.Passive, 0, 8, 0, 0xFFE04A55, Stat.CritDmg) ]),
        new("Berserker", "Wilder Nahkampf", 1.55, 1.55, 1.0, 1.0, 16, 25, 0xFFF08A3C,
        [ S("Wirbelwind", "Trifft alle Gegner in der Nähe.", Kind.Aoe, 7, 2.1, 0, 0xFFF08A3C), S("Erdspalter", "Betäubt alle Gegner in der Nähe.", Kind.Aoe, 13, 1.3, 1.3, 0xFFA0673C),
          S("Blutrausch", "Erhöht das Tempo der Gruppe.", Kind.BuffSpeed, 18, .3, 6, 0xFFE04A55), S("Blutdurst", "Dauerhaft Lebensraub.", Kind.Passive, 0, .6, 0, 0xFFE04A55, Stat.Leech) ]),
        new("Nekromant", "Flüche und Seelenraub", .9, 1.4, .7, .8, 105, 35, 0xFF7ED957,
        [ S("Seelensturm", "Trifft alle in der Nähe. Jede Seele heilt die Gruppe um 2 %.", Kind.Aoe, 7, 2.5, 0, 0xFF5CE0A0), S("Verfall", "Lässt das Ziel 5 Sekunden lang verrotten.", Kind.Poison, 6, 5, 5, 0xFF7ED957),
          S("Knochenspeer", "Durchbohrt bis zu 3 Gegner.", Kind.Chain, 9, 2.4, 3, 0xFFE8DFC4), S("Seelenernte", "Dauerhaft Lebensraub.", Kind.Passive, 0, .5, 0, 0xFF5CE0A0, Stat.Leech) ]),
        new("Mechaniker", "Bomben und Verstärkung", 1.05, 1.2, 1.1, 1.05, 100, 48, 0xFFF0B060,
        [ S("Streubombe", "Explodiert in einer großen Fläche.", Kind.Aoe, 8, 2.4, 0, 0xFFF08A3C), S("Tesla-Spule", "Blitz springt über bis zu 5 Gegner.", Kind.Chain, 9, 2, 5, 0xFF7DE8F2),
          S("Übertaktung", "Erhöht den Angriff der Gruppe.", Kind.BuffAtk, 20, .3, 7, 0xFFF0B060), S("Feinmechanik", "Dauerhaft mehr Angriffstempo.", Kind.Passive, 0, 2, 0, 0xFFF0B060, Stat.Speed) ]),
        new("Druide", "Natur, Heilung und Schutz", 1.05, 1.0, 1.0, .95, 90, 65, 0xFFB8C860,
        [ S("Wildwuchs", "Heilt alle Helden.", Kind.Heal, 9, .06, 0, 0xFF7ED957), S("Dornenranken", "Hält alle Gegner in der Nähe fest.", Kind.Aoe, 11, 1.8, 1.1, 0xFF7ED957),
          S("Rindenhaut", "Senkt den Schaden der Gruppe.", Kind.BuffDef, 20, .17, 6, 0xFFA0673C), S("Urkraft", "Dauerhaft mehr Leben.", Kind.Passive, 0, 5, 0, 0xFFB8C860, Stat.Hp) ]),
    ];
    /// <summary>Angriffe und Verstärkungen wachsen bis Rang 100. Heilung, Schutz und Dauerwirkungen haben mit 25 ihr Höchstmaß.</summary>
    public static int SkillMax(Kind k) => k is Kind.Passive or Kind.Heal or Kind.BuffDef ? 25 : 100;
    public static double SkillPower(SkillDef s, int lv) => s.Kind == Kind.Passive ? s.Power * lv : s.Kind is Kind.BuffAtk or Kind.BuffSpeed ? s.Power * (1 + .12 * (Math.Clamp(lv, 1, 25) - 1) + .02 * Math.Max(0, lv - 25)) : s.Power * (1 + .12 * Math.Max(0, lv - 1)) * (1 + .25 * (lv / 25));
    /// <summary>Anteil des Schadens, der bei einem Helden ankommt. Wer vorne steht, steckt mehr weg.</summary>
    public static double Guard(int cls) => cls switch { 0 => .55, 4 => .75, 5 => .63, _ => 1 };
    /// <summary>Waldläufer: Pfeilhagel und Giftpfeil schwächen Getroffene so stark und so lange. Nekromant: So viel Leben bringt jede vom Seelensturm getroffene Seele der Gruppe.</summary>
    public const double Weaken = .4, WeakenFor = 5, SoulHeal = .02, HealCap = .22;
    public static int PartySlots(int maxStage) => maxStage >= 60 ? 5 : maxStage >= 20 ? 4 : maxStage >= 5 ? 3 : 2;

    static MonsterDef[] V(string spr, double hp, double atk, double spd, float rng, params (string n, double hue, double sat, double li)[] v) =>
        v.Select(x => new MonsterDef(x.n, spr, x.hue, x.sat, x.li, hp, atk, spd, rng)).ToArray();
    static MonsterDef Boss(string n, string spr, double hue, double sat, double li, double hp, double atk, float rng) => new(n, spr, hue, sat, li, hp, atk, .8, rng);

    public static readonly ActDef[] Acts =
    [
        new("Wiesen des Desktops", 0xFF6B4A32, 0xFF3F2A22, 0xFF5CBF52,
        [ ..V("slime", 1, .9, .8, 14, ("Cache-Schleim", 110, .55, .48), ("Temp-Schleim", 195, .6, .5), ("Klebriger Schleim", 325, .6, .58)),
          ..V("bug", .9, 1, 1.1, 14, ("Kleiner Bug", 25, .7, .5), ("Heisenbug", 270, .5, .52), ("Kritischer Bug", 355, .7, .48)),
          ..V("bat", .7, 1.1, 1.3, 14, ("Spam-Fledermaus", 265, .35, .45), ("Werbe-Flatterer", 45, .75, .5), ("Newsletter-Plage", 170, .45, .42)),
          ..V("cookie", 1.2, .9, .8, 14, ("Cookie-Wicht", 30, .5, .5), ("Tracking-Cookie", 15, .45, .35), ("Drittanbieter-Keks", 45, .55, .62)) ],
            Boss("Trojanisches Ross", "horse", 28, .5, .42, 9, 1.7, 22), Boss("Overflow, König der Schleime", "slime", 280, .6, .52, 13, 2, 26)),
        new("Frostige Registry", 0xFF8FB6D6, 0xFF4B6C94, 0xFFF2F8FF,
        [ ..V("worm", 1, 1, 1, 14, ("Netzwerk-Wurm", 200, .6, .52), ("Eiswurm", 185, .5, .68), ("Mail-Wurm", 335, .5, .55)),
          ..V("ghost", .8, 1.2, .9, 80, ("Popup-Geist", 210, .5, .72), ("Toter Link", 160, .35, .62), ("Phantom-Prozess", 260, .45, .62)),
          ..V("rat", .8, 1, 1.4, 14, ("Datenratte", 220, .15, .5), ("Schneeratte", 200, .25, .75), ("Adware-Nager", 20, .4, .42)),
          ..V("golem", 1.8, .9, .6, 16, ("Frostgolem", 205, .45, .58), ("Regedit-Koloss", 230, .3, .45), ("Gletscherbrocken", 180, .5, .6)) ],
            Boss("Frostweber", "ghost", 195, .7, .7, 9, 1.8, 90), Boss("Der Große Freeze", "golem", 200, .65, .55, 15, 2, 30)),
        new("Gruft des Papierkorbs", 0xFF544A63, 0xFF2F2839, 0xFF8A6FB0,
        [ ..V("skeleton", 1, 1.1, 1, 15, ("Gelöschte Datei", 45, .3, .68), ("Verwaister Ordner", 150, .3, .55), ("Verfluchtes Backup", 350, .4, .58)),
          ..V("mimic", 1.6, 1.1, .7, 15, ("Zip-Mimik", 30, .55, .42), ("Gepackter Schrecken", 215, .4, .42), ("RAR-Rachen", 300, .4, .42)),
          ..V("eye", .8, 1.3, .8, 90, ("Spyware-Auge", 0, .6, .48), ("Webcam-Späher", 220, .3, .4), ("Telemetrie-Auge", 130, .5, .4)),
          ..V("bat", .8, 1.2, 1.4, 14, ("Gruftflatterer", 340, .4, .35), ("Phishing-Schwinge", 210, .6, .45), ("Schattenkopie", 250, .2, .3)) ],
            Boss("Der Große Mimik", "mimic", 45, .7, .45, 11, 2, 26), Boss("Lich der Altdaten", "lich", 265, .5, .42, 15, 2.3, 95)),
        new("Kernel-Schmiede", 0xFF5A2A26, 0xFF2C1518, 0xFFF0702C,
        [ ..V("imp", 1, 1.2, 1.1, 15, ("Hintergrund-Daemon", 0, .6, .48), ("Cron-Teufel", 285, .5, .46), ("Zombie-Prozess", 100, .4, .4)),
          ..V("flame", .8, 1.4, 1, 85, ("Überhitzter Kern", 25, .9, .56), ("Blaue Flamme", 205, .85, .56), ("Lüfterbrand", 340, .8, .56)),
          ..V("golem", 1.9, 1, .6, 16, ("Silizium-Golem", 15, .45, .38), ("Kühlkörper", 220, .12, .55), ("Magma-Einheit", 10, .75, .45)),
          ..V("eye", .9, 1.4, .9, 90, ("Rootkit-Auge", 280, .6, .45), ("Keylogger", 50, .7, .45), ("Watchdog", 180, .5, .4)) ],
            Boss("Erzdaemon Overclock", "imp", 350, .75, .48, 12, 2.2, 28), Boss("Bluescreen, Drache des Absturzes", "dragon", 215, .75, .52, 18, 2.5, 70)),
        new("Meer der Downloads", 0xFFD8B878, 0xFF9A7A48, 0xFF38B0B8,
        [ ..V("qualle", .9, 1.3, .8, 85, ("Buffer-Qualle", 190, .6, .6), ("Stream-Qualle", 310, .55, .62), ("Leuchtqualle", 150, .6, .55)),
          ..V("krabbe", 1.7, 1, .8, 16, ("Portscan-Krabbe", 12, .7, .52), ("Tresorkrabbe", 45, .65, .48), ("Tiefseekrabbe", 225, .45, .45)),
          ..V("fisch", .8, 1.4, 1.5, 14, ("Phishing-Piranha", 355, .6, .5), ("Datenhai", 215, .35, .5), ("Neonfisch", 175, .8, .5)),
          ..V("worm", 1.1, 1.2, 1.1, 14, ("Torrent-Aal", 95, .5, .42), ("Zitteraal", 55, .8, .52), ("Seeschlange", 250, .5, .5)) ],
            Boss("Admiral Portscan", "krabbe", 5, .75, .5, 13, 2.3, 30), Boss("Kraken der Bandbreite", "kraken", 285, .5, .48, 19, 2.6, 60)),
        new("Cloud-Zitadelle", 0xFFC8D4EC, 0xFF8090B8, 0xFFFFFFFF,
        [ ..V("wolke", 1.2, 1.3, .7, 85, ("Gewitterwolke", 220, .25, .55), ("Schwarze Cloud", 260, .2, .35), ("Zuckerwolke", 330, .6, .72)),
          ..V("drohne", .9, 1.3, 1.2, 80, ("Lieferdrohne", 30, .5, .5), ("Spähdrohne", 200, .4, .5), ("Kampfdrohne", 0, .55, .45)),
          ..V("ritter", 1.5, 1.2, .9, 16, ("Token-Wächter", 48, .6, .5), ("Firewall-Ritter", 15, .65, .45), ("Proxy-Ritter", 210, .4, .5)),
          ..V("ghost", .9, 1.4, 1, 85, ("Schatten-IT", 240, .25, .4), ("Verlorenes Backup", 180, .4, .7), ("Sync-Konflikt", 300, .45, .6)) ],
            Boss("Wächterdrohne Uptime", "drohne", 45, .7, .5, 13, 2.4, 90), Boss("Sir Timeout, Herr der Latenz", "ritter", 265, .5, .45, 20, 2.7, 32)),
        new("Dschungel des Darknets", 0xFF3A4A2C, 0xFF1E2A1C, 0xFF38D890,
        [ ..V("spinne", 1, 1.3, 1.3, 14, ("Web-Crawler", 0, 0, .35), ("Giftspinne", 110, .6, .4), ("Indexspinne", 280, .5, .42)),
          ..V("pilz", 1.4, 1.1, .7, 15, ("Sporenpilz", 0, .65, .5), ("Schlafpilz", 270, .5, .52), ("Forken-Pilz", 180, .5, .45)),
          ..V("schlange", 1, 1.4, 1.2, 15, ("Python-Skript", 100, .55, .42), ("Natter der Lecks", 50, .7, .48), ("Purpurviper", 320, .5, .45)),
          ..V("pflanze", 1.3, 1.4, .5, 60, ("Schnappwurzel", 125, .5, .42), ("Botnetz-Blüte", 330, .6, .5), ("Fleischfresser", 12, .6, .45)) ],
            Boss("Mutter Botnetz", "pflanze", 300, .6, .45, 14, 2.5, 60), Boss("Königin Crawler", "spinne", 345, .7, .4, 21, 2.8, 32)),
        new("Der Nullraum", 0xFF4A3A78, 0xFF221A40, 0xFFE070F0,
        [ ..V("kristall", 1.6, 1.3, .6, 85, ("Speicherkristall", 265, .6, .6), ("Bitrot-Kristall", 340, .6, .5), ("Nullkristall", 190, .7, .6)),
          ..V("glitch", 1, 1.6, 1.4, 14, ("Glitch", 170, .8, .5), ("Artefakt", 300, .8, .55), ("Pufferüberlauf", 60, .8, .5)),
          ..V("ritter", 1.7, 1.4, 1, 16, ("Leerenritter", 270, .4, .3), ("Gefallener Admin", 0, .5, .32), ("Sudo-Vollstrecker", 45, .5, .35)),
          ..V("imp", 1.1, 1.6, 1.2, 15, ("Nulldämon", 250, .6, .4), ("Segfault", 325, .7, .45), ("Endlosschleife", 150, .6, .35)) ],
            Boss("Herz des Nullraums", "kristall", 285, .8, .55, 15, 2.6, 95), Boss("Root, der erste Administrator", "titan", 255, .45, .4, 24, 3, 40)),
    ];
    public static int MonsterTypes => Acts.Sum(a => a.Mobs.Length + 2);

    static readonly string[][] Weapons =
    [
        ["Schwert", "Langschwert", "Klinge"], ["Kurzbogen", "Langbogen", "Jagdbogen"], ["Stab", "Zepter", "Runenstab"], ["Streitkolben", "Hammer", "Weihstab"], ["Dolch", "Stilett", "Krummdolch"], ["Axt", "Spalter", "Kriegsbeil"], ["Sense", "Seelensichel", "Kriegssense"], ["Schraubenschlüssel", "Drehmoment", "Zange"], ["Wurzelstab", "Rankenstab", "Eichenstab"],
    ];
    static readonly string[][] Armor =
    [
        ["Helm", "Haube", "Krone", "Visier"], ["Harnisch", "Kettenhemd", "Robe", "Brustplatte"], ["Handschuhe", "Fäustlinge", "Stulpen", "Armschienen"],
        ["Stiefel", "Sandalen", "Beinschienen", "Läufer"], ["Ring", "Siegelring", "Reif", "Band"], ["Amulett", "Talisman", "Medaillon", "Anhänger"],
    ];
    static readonly (string n, uint[] r)[] Mats =
    [
        ("Holz", [0xFFC98F5A, 0xFFA0673C, 0xFF683F28]), ("Kupfer", [0xFFF0A878, 0xFFC8693E, 0xFF7E3A24]), ("Bronze", [0xFFE8C070, 0xFFB08838, 0xFF6E5020]), ("Eisen", [0xFFCDD5E2, 0xFF8A93A6, 0xFF525A6E]),
        ("Stahl", [0xFFE4F0FA, 0xFF86A8C4, 0xFF486482]), ("Silber", [0xFFFFFFFF, 0xFFC8CCDC, 0xFF7E829A]), ("Gold", [0xFFFFF0A0, 0xFFF0B830, 0xFFA06A18]), ("Mithril", [0xFFB0FFF0, 0xFF40C8B8, 0xFF1E7078]),
        ("Obsidian", [0xFF9080B8, 0xFF483868, 0xFF241838]), ("Runen", [0xFFF0A0FF, 0xFFA848E0, 0xFF582088]), ("Drachen", [0xFFFFA080, 0xFFE03838, 0xFF7C1430]), ("Sternen", [0xFFC0F0FF, 0xFF58A0FF, 0xFF3040B0]),
    ];
    public static int MaterialCount => Mats.Length;
    public static int ItemCount => (Weapons.Sum(w => w.Length) + Armor.Sum(a => a.Length)) * Mats.Length;
    public static uint[] MatRamp(int m) => Mats[Math.Clamp(m, 0, Mats.Length - 1)].r;
    public static int Shapes(Slot s) => s == Slot.Waffe ? 3 : 4;
    public static string BaseName(Slot s, int cls, int shape) => s == Slot.Waffe ? Weapons[cls][shape % 3] : Armor[(int)s - 1][shape % 4];
    public static string ItemName(Item i) => $"{Mats[i.Mat].n}-{BaseName(i.Slot, i.Cls, i.Shape)}" + (i.Power >= 0 ? $" „{Powers[i.Power].Name}“" : i.Set >= 0 ? $" ({Sets[i.Set].Name})" : "");
    public static int IconOf(Item i) => i.Slot == Slot.Waffe ? i.Cls : 8 + (int)i.Slot;

    public static readonly UpgradeDef[] Upgrades =
    [
        new("Waffenmeister", "+4 % Angriff je Stufe", 60, 1.17), new("Ausdauer", "+4 % Leben je Stufe", 60, 1.17), new("Schmiedekunst", "+4 % Rüstung je Stufe", 50, 1.17),
        new("Goldnase", "+3 % Gold je Stufe", 90, 1.2), new("Schatzsucher", "+3 % Beuteglück je Stufe", 140, 1.22), new("Lehrmeister", "+3 % Erfahrung je Stufe", 110, 1.2),
    ];

    public static readonly DungeonDef[] Dungeons =
    [
        new("Kaninchenbau der Tabs", "Hundert offene Tabs, und in jedem lauert etwas.", "Viel Gold und Erfahrung", 6, 0, 0xFFFFD75E),
        new("Kristallhöhle des Caches", "Hier lagert, was nie gelöscht wurde.", "Edelsteine", 12, 1, 0xFF7DE8F2),
        new("Verlies der Archive", "Fest gepackt, mit Passwort verschlossen.", "Set-Gegenstände", 18, 2, 0xFFB57BF5),
        new("Schmelzofen der Kerne", "Heiß genug, um Ausrüstung zu Staub zu mahlen.", "Viel Staub", 25, 3, 0xFFF08A3C),
        new("Gehege der Prozesse", "Verwilderte Begleiter suchen ein Zuhause.", "Haustiere", 32, 6, 0xFF7ED957),
        new("Turm der Ewigkeit", "Endlose Etagen ohne Pause. Jeder Rekord gibt ein Siegel: dauerhaft +1 % Angriff und Leben.", "Siegel", 15, 7, 0xFFF58AC4),
    ];
    public static readonly MonsterDef Goblin = new("Schatzkobold", "kobold", 95, .5, .42, Tune.Goblin, 0, 1, 14);
    public const int Tower = 5;
    public static readonly SetDef[] Sets =
    [
        new("Firewall", Stat.Hp, 18, Stat.Def, 35, 5), new("Overclock", Stat.Speed, 10, Stat.Atk, 22, 9), new("Quantensprung", Stat.Crit, 6, Stat.CritDmg, 45, 4), new("Goldesel", Stat.Gold, 35, Stat.Magic, 35, 3),
        new("Kernel-Panik", Stat.Atk, 14, Stat.Boss, 35, 7), new("Ewiger Cache", Stat.Cdr, 9, Stat.Xp, 25, 8), new("Blutdruck", Stat.Leech, 2, Stat.Hp, 28, 2), new("Nachtschicht", Stat.Dodge, 6, Stat.Crit, 9, 10),
    ];
    public const int MaxGem = 15;
    public static readonly GemDef[] Gems =
    [
        new("Rubin", Stat.Atk, 3, 0xFFE8505B), new("Diamant", Stat.Hp, 4, 0xFFE8F4FF), new("Smaragd", Stat.Crit, .9, 0xFF5CD88A), new("Amethyst", Stat.CritDmg, 4, 0xFFB57BF5), new("Saphir", Stat.Cdr, 1, 0xFF4FA4F7), new("Topas", Stat.Gold, 5, 0xFFFFD75E),
    ];
    public static double GemBonus(int type, int level) => Gems[type].Base * level * (1 + .06 * level);
    public static readonly int[] GemSlots = [10, 30, 60, 100];
    public static readonly (string Text, Func<Save, double> Value, int Min, int Max, int MinStage)[] QuestTypes =
    [
        ("Besiege {0} Monster", s => s.Kills, 200, 450, 0), ("Besiege {0} Bosse", s => s.Bosses, 2, 6, 6), ("Finde {0} Gegenstände", s => s.ItemsFound, 15, 40, 0), ("Schließe {0} Stufen ab", s => s.StagesCleared, 8, 18, 0),
        ("Schließe {0} Dungeons ab", s => s.DungeonsDone, 1, 3, 8), ("Besiege {0} Elitegegner", s => s.Elites, 12, 30, 0), ("Benutze den Würfel {0}-mal", s => s.Rolls, 3, 8, 16), ("Öffne {0} Truhen von Hand", s => s.ChestsClicked, 2, 5, 5),
    ];
    public static readonly string[] Story =
    [
        "Etwas ist aus dem Papierkorb entkommen. Auf den Wiesen des Desktops wimmelt es plötzlich von Bugs, und ein hölzernes Ross rollt durch das hohe Gras.",
        "Die Spur führt in die Registry, wo Einträge aus alten Zeiten unter dem Eis liegen. Jemand hat sie absichtlich eingefroren.",
        "Unter dem Eis öffnet sich die Gruft. Hier liegt alles, was je gelöscht wurde, und es hat nichts vergessen.",
        "Der Lich verriet einen Namen, bevor er zerfiel: Root. Seine Befehle werden tief unten in der Kernel-Schmiede gehämmert.",
        "Mit dem Drachen brach die Schmiede. Die Flut spült euch in das Meer der Downloads, wo halbfertige Dateien treiben.",
        "Über den Wolken steht die Zitadelle. Sir Timeout bewacht das einzige Tor, und er hat alle Zeit der Welt.",
        "Hinter dem Tor liegt kein Himmel, sondern Dickicht. Im Darknet spinnt die Königin ein Netz, das jede Leitung berührt.",
        "Am Ende aller Pfade ist nichts. In diesem Nichts sitzt Root, der erste Administrator, und möchte alles auf null setzen.",
    ];

    /// <summary>Freischaltungen, bezahlt mit Ruhm. Skin >= 0 ist ein Aussehen für alle Helden.</summary>
    public static readonly UnlockDef[] Unlocks =
    [
        new("bag1", "Größerer Beutel", "+50 Plätze", 3, 3), new("march1", "Wanderstiefel", "+25 % Lauftempo", 4, 5), new("autodun", "Dungeon-Späher", "Schlüssel automatisch einsetzen", 5, 8), new("quest", "Schwarzes Brett", "Ein vierter Auftrag gleichzeitig", 6, 10),
        new("skin1", "Aussehen: Gold", "Goldene Gewänder", 6, 10, 1), new("bless", "Wegzehrung", "Jeder Dungeon beginnt mit einem Segen", 8, 15), new("keys", "Schlüsselbund", "Bis zu 20 statt 10 Schlüssel", 8, 15), new("dust", "Meisterwürfel", "Würfel kosten 25 % weniger Staub", 10, 20),
        new("skin2", "Aussehen: Schatten", "Dunkle Gewänder mit Violett", 10, 20, 2), new("pets", "Tierfreundschaft", "Alle gefundenen Haustiere wirken zu 25 % mit", 14, 30), new("offline", "Nachtwache", "Offline-Fortschritt bis 24 statt 12 Stunden", 14, 30), new("bag2", "Riesiger Beutel", "Weitere +100 Plätze", 16, 40),
        new("skin3", "Aussehen: Kirschblüte", "Zarte Gewänder in Rosa", 16, 40, 3), new("march2", "Siebenmeilenstiefel", "Weitere +25 % Lauftempo", 20, 50), new("head", "Schnellstart", "Nach einem Systemneustart beginnst du auf Stufe 2-1", 24, 70), new("fuse", "Alchemistenlabor", "Verschmelzen nutzt nur 2 statt 3 Edelsteine", 30, 80),
        new("skin4", "Aussehen: Kosmos", "Gewänder aus Sternenlicht", 40, 120, 4),
    ];
    /// <summary>Bereiche, die sich im Verlauf öffnen (Stufenindex)</summary>
    public static readonly (string Tab, int Stage, string Hint)[] Features =
    [
        ("Training", 1, "Gib Gold für dauerhafte Stärke aus"), ("Ruhm", 13, "Schalte Komfort und Aussehen frei"), ("Sterne", 7, "Dein Ruhm leuchtet am Himmel: verteile Sterne für die ganze Gruppe"), ("Schmiede", 11, "Schmiede dir Ausrüstung aus Material"), ("Prüfung", Trials.From, "Jede Woche gilt eine andere Regel. Stell dafür deine eigene Gruppe zusammen"), ("Weltboss", Titans.From, "Jeden Tag stampft ein anderer Riese über die Leiste"), ("Würfel", 16, "Verändere deine Ausrüstung im Beutel"), ("Dungeons", 6, "Der erste Dungeon ist offen"), ("Tiere", 9, "Bosse können Haustiere hinterlassen"),
    ];
    public static bool Open(Save s, string tab) => Array.Find(Features, f => f.Tab == tab) is not { Tab: not null } f || s.BestStage >= f.Stage || s.Kept.Contains(tab);
    /// <summary>Dasselbe nach Seitennummer des Menüs, ohne dass das Spiel das Menü kennen muss</summary>
    public static bool OpenPage(Save s, int page) => Open(s, page switch { 3 => "Dungeons", 5 => "Ruhm", 6 => "Tiere", 7 => "Training", 11 => "Sterne", 12 => "Schmiede", 13 => "Weltboss", 14 => "Prüfung", _ => "" });
    public static int Opens(string tab) => Array.Find(Features, f => f.Tab == tab).Stage;
    /// <summary>Bis 1.9.2 öffnete sich fast alles in den ersten Minuten. Wer damals schon so weit war, behält es</summary>
    public static readonly (string Tab, int Stage)[] Before = [("Ruhm", 2), ("Schmiede", 2), ("Sterne", 3), ("Würfel", 4), ("Dungeons", 5), ("Weltboss", 10), ("Prüfung", 15)];
    /// <summary>Ab dieser Stufe hängen Aufträge am Brett</summary>
    public const int Board = 4;

    public const int MaxPetLevel = 20;
    public static readonly PetDef[] Pets =
    [
        new("Pinguin", "pinguin", 218, .5, .48, Stat.Cdr, 5), new("Katze", "katze", 28, .75, .55, Stat.Crit, 4), new("Fuchs", "fuchs", 18, .85, .52, Stat.Gold, 15),
        new("Eule", "eule", 30, .4, .42, Stat.Xp, 10), new("Roboter", "roboter", 200, .2, .6, Stat.Atk, 8), new("Mini-Drache", "drache", 150, .6, .45, Stat.Boss, 12),
    ];
    public static double PetBonus(int pet, int level) => Pets[pet].Bonus * (1 + .2 * (level - 1));

    public static readonly Achievement[] Achievements = Build().ToArray();
    static IEnumerable<Achievement> Build()
    {
        IEnumerable<Achievement> T(string id, string name, string desc, Func<Save, double> v, params double[] goals) =>
            goals.Select((g, i) => new Achievement(id + i, $"{name} {Roman(i + 1)}", string.Format(desc, Fmt.N(g)), g, v));
        return T("kill", "Monsterjäger", "Besiege {0} Monster", s => s.Kills, 50, 500, 2500, 10000, 50000, 250000, 1e6)
            .Concat(T("boss", "Bosstöter", "Besiege {0} Bosse", s => s.Bosses, 5, 25, 100, 500, 2500))
            .Concat(T("gold", "Goldgräber", "Sammle insgesamt {0} Gold", s => s.TotalGold, 1e3, 1e5, 1e7, 1e9, 1e12, 1e15))
            .Concat(T("stage", "Entdecker", "Erreiche Stufe {0}", s => s.BestStage + 1, 5, 10, 20, 40, 60, 80, 120, 160, 200))
            .Concat(T("level", "Veteran", "Bringe einen Helden auf Level {0}", s => s.Heroes.Max(h => h.Level), 10, 25, 50, 75, 100, 150))
            .Concat(Enumerable.Range(2, 8).Select(r => new Achievement("rar" + r, $"Fund: {Rarities[r]}", $"Finde einen Gegenstand der Stufe {Rarities[r]}", 1, s => s.BestRarity >= r ? 1 : 0)))
            .Concat(T("loot", "Sammler", "Finde {0} Gegenstände", s => s.ItemsFound, 25, 250, 1000, 5000, 25000))
            .Concat(T("dice", "Glücksritter", "Benutze den Würfel {0}-mal", s => s.Rolls, 5, 50, 250, 1000))
            .Concat(T("fuse", "Alchemist", "Verschmelze {0}-mal", s => s.Fusions, 3, 25, 100, 500))
            .Concat(T("chest", "Truhenknacker", "Öffne {0} Truhen von Hand", s => s.ChestsClicked, 1, 25, 100, 500))
            .Concat(T("focus", "Fokussiert", "Schließe {0} Fokus-Expeditionen ab", s => s.FocusDone, 1, 10, 50, 200))
            .Concat(T("best", "Forscher", "Entdecke {0} Monsterarten", s => s.Bestiary.Count, 10, 25, 40, MonsterTypes))
            .Concat(T("pet", "Tierfreund", "Finde {0} verschiedene Haustiere", s => s.Pets.Count(l => l > 0), 1, 3, 6))
            .Concat(T("dun", "Verliesgänger", "Abgeschlossene Dungeons: {0}", s => s.DungeonsDone, 1, 10, 50, 200, 1000))
            .Concat(T("deep", "Tiefenforscher", "Schließe einen Dungeon der Stufe {0} ab", s => s.Dungeon.Max(), 3, 8, 15, 25, 40))
            .Concat(T("tower", "Turmsteiger", "Erreiche Etage {0} im Turm", s => s.Tower, 5, 15, 30, 50, 80, 120))
            .Concat(T("quest", "Auftragsheld", "Erfülle {0} Aufträge", s => s.QuestsDone, 3, 20, 100, 400))
            .Concat(T("elite", "Elitejäger", "Besiege {0} Elitegegner", s => s.Elites, 10, 100, 1000, 10000))
            .Concat(T("gem", "Juwelier", "Besitze einen Edelstein der Stufe {0}", s => s.BestGem, 3, 6, 10, 15))
            .Concat(T("gob", "Koboldfänger", "Fange {0} Schatzkobolde", s => s.Goblins, 1, 10, 50, 200))
            .Concat(T("curse", "Fluchbrecher", "Brich {0} Flüche", s => s.CursesBeaten, 1, 10, 50))
            .Concat(T("shop", "Stammkunde", "Kaufe {0}-mal beim Händler", s => s.Bought, 1, 25, 100))
            .Concat(T("reb", "Neustart", "Führe {0} Systemneustarts durch", s => s.Rebirths, 1, 5, 20));
    }
    static string Roman(int i) => new[] { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" }[i];

    public static double Scale(int g) => Math.Pow(1.10, g);
    public static string StageName(int g)
    {
        int d = g / StagesPerDiff, a = g % StagesPerDiff / StagesPerAct, s = g % StagesPerAct;
        return $"{a + 1}-{s + 1} {(d < 5 ? Difficulties[d] : $"Endlos {d - 4}")}";
    }
}

static class Fmt
{
    static readonly string[] Suf = ["", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"];
    public static readonly System.Globalization.CultureInfo De = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    public static string N(double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) return "∞";
        if (Math.Abs(v) >= 1e36) return v.ToString("0.0e0", De);
        int i = 0; while (Math.Abs(v) >= 1000 && i < Suf.Length - 1) { v /= 1000; i++; }
        return i == 0 ? Math.Floor(v).ToString("0", De) : v.ToString(v < 10 ? "0.##" : v < 100 ? "0.#" : "0", De) + Suf[i];
    }
}
