using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Leistenhelden;

sealed class Affix { public Stat Stat; public double Value; }
sealed class Item
{
    public Slot Slot; public int Cls, Shape, Mat, Level, Rarity, Power = -1; public List<Affix> Affixes = new(); public bool Locked, New = true; [System.Text.Json.Serialization.JsonIgnore] public string By = "";   /* nur für Messungen: woher das Teil seine Seltenheit hat */ public int Rerolls, Up, Fine, Set = -1;   /* Up = so viele Stufen wurde es schon aufgefrischt, Fine = Güte: so viele Prozent mehr Grundwert, nur bei Fundstücken */ public List<int> Gems = new();   // eingesetzte Edelsteine, siehe Jewel
    // Grundwerte skalieren wie die Monster, Seltenheit legt obendrauf
    double Main => Data.Scale(Level) * Data.RarityMul[Rarity] * (1 + Shape * .03) * (1 + Fine / 100.0);
    public double Atk => Slot switch { Slot.Waffe => 5 * Main, Slot.Handschuhe => 1.2 * Main, Slot.Ring => 1.5 * Main, Slot.Amulett => 1 * Main, _ => 0 };
    public double Hp => Slot switch { Slot.Helm => 12 * Main, Slot.Rüstung => 24 * Main, Slot.Stiefel => 10 * Main, Slot.Amulett => 12 * Main, _ => 0 };
    public double Def => Slot switch { Slot.Helm => 1.4 * Main, Slot.Rüstung => 2.6 * Main, Slot.Handschuhe => 1 * Main, Slot.Stiefel => 1 * Main, _ => 0 };
    public double Dust => Math.Ceiling((1 + Level * .15) * Math.Pow(2.1, Rarity));
}
sealed class HeroSave
{
    public int Cls, Level = 1; public double Xp; public int[] Skills = [1, 0, 0, 0]; public Item?[] Gear = new Item?[7]; public int[] Tree = new int[Leistenhelden.Tree.Count]; public int Skin; public int[] Gems = new int[4];   // siehe Jewel, 0 = leer
    public int Path; public int Look => Skin + Path * 10; public int TreePoints => Math.Max(0, Level - Tree.Sum());
    public int GemSlots => Data.GemSlots.Count(l => Level >= l);
    public int Points => Math.Max(0, Level - Skills.Sum());
}
sealed class Quest { public int Type, Reward, Amount; public double Goal, Start; }
/// <summary>Wann das Spiel mit 30 statt 60 Bildern je Sekunde läuft</summary>
enum Saver { Battery, On, Off }
sealed class Settings
{
    public int Scale = 3, Monitor = 0, SalvageBelow = 0; public bool AutoEquip, AutoGem = true, HudRight = false, Decor = true, HideFullscreen = true, DamageNumbers = true, Visible = true, AutoSkill = true; public int Sound = 1; public bool FullFx = true, Icons = true, ShowGear = true, Smooth = true; public int Landscape = 2; public int? MenuX, MenuY; public bool AutoShrine, AutoUpdate = true; public bool Feasts = true; public Cover Covered; public Saver Saver; public int UltMode;   // 0 = von selbst und per Klick, 1 = nur per Klick, 2 = nur von selbst
}
sealed class Save
{
    public int Version, Stage, MaxStage, BestStage, HoldClears, BestRarity, Rebirths, FocusMinutes; public bool AutoAdvance = true;
    public double Gold, Dust, TotalGold, Kernels, GoldRate, XpRate, FocusLeft;
    public long Kills, Bosses, ItemsFound, Rolls, Fusions, ChestsClicked, FocusDone; public double PlaySeconds;
    public List<HeroSave> Heroes = new(); public List<int> Party = [0, 1]; public List<Item> Bag = new(); public int[] Upgrades = new int[6]; public int[] Pets = new int[6]; public int Pet = -1;
    public int Keys = 3, KeyEscrow, Tower, AutoDungeon = -1, BestGem; public double KeyTime; public int[] Dungeon = new int[6]; public Dictionary<int, int> Gems = new(); public int GemWish = -1; public List<Quest> Quests = new();
    public int[] Stars = new int[Leistenhelden.Stars.Count]; public int StarTotal => BestStage + BestStage / 5 + Achieved.Count + Tower / 2; public int StarPoints => Math.Max(0, StarTotal - Stars.Sum()); public double Fame; public int FameStage; public HashSet<string> Owned = new(); public bool Has(string u) => Owned.Contains(u); public int BagTree => Math.Min(140, Heroes.Sum(Leistenhelden.Tree.BagOf)); public int BagFame => (Has("bag1") ? 50 : 0) + (Has("bag2") ? 100 : 0); public int BagSize => 60 + BagTree + BagFame;
    /// <summary>Wurde der Beutel kleiner als sein Inhalt, bleibt der Inhalt trotzdem liegen, bis er von selbst weniger wird</summary>
    public int BagKeep; public void KeepBag() { if (Bag.Count > BagSize) BagKeep = Bag.Count; } public int KeyMax => Has("keys") ? 20 : 10;
    public int TrialWeek, TrialLvl, TrialBest, TrialPaid, TrialRecord, Seals; public List<int> TrialTeam = new(); public int WorldDay, WorldKind, WorldTries, WorldPaid, WorldLvl; public double WorldHp; public List<int> WorldTeam = new(); public long WorldKills; public int[] Relics = new int[7]; public int[] Mats = new int[9]; public int ForgeRank = 1; public double ForgeXp; public long Crafted; public List<string> Fresh = new(); public int WallStage = -1, WallFalls, WallSlow; public List<Trip> Trips = new(); public List<string> Gifts = new(); public int FeastDay; public long StagesCleared, DungeonsDone, Elites, QuestsDone;
    public double EventIn = 120, ShopLeft; public List<Offer> Shop = new(); public long Events, Goblins, CursesBeaten, Bought;
    public Dictionary<string, long> Bestiary = new(); public HashSet<string> Achieved = new(), Aims = new(), Kept = new(); public DateTime LastSeen = DateTime.UtcNow; public Settings Set = new();

    static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    public static string Dir => Environment.GetEnvironmentVariable("TD_DATA") is { Length: > 0 } d ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Leistenhelden");
    /// <summary>Läuft das Spiel mit eigenem Ordner für den Spielstand, also im Test?</summary>
    public static bool Test => Environment.GetEnvironmentVariable("TD_DATA") is { Length: > 0 };
    public static string FileName => Path.Combine(Dir, "save.json");
    public static Save New() { var s = new Save { Version = 6 }; for (int i = 0; i < Data.Classes.Length; i++) s.Heroes.Add(new HeroSave { Cls = i }); return s; }
    public string ToJson() => JsonSerializer.Serialize(this, Opt);
    public static Save? FromJson(string j) { var s = JsonSerializer.Deserialize<Save>(j, Opt); if (s == null || s.Heroes.Count is < 6) return null; while (s.Heroes.Count < Data.Classes.Length) s.Heroes.Add(new HeroSave { Cls = s.Heroes.Count });
        if (s.Version < 2) { s.Version = 2; for (int g = 4; g < s.BestStage; g += 5) { s.Fame += g % 10 == 9 ? 3 : 1; s.FameStage = g + 1; } s.Fame += s.Achieved.Count * .5; int lv = s.Heroes.Take(6).Min(h => h.Level); foreach (var h in s.Heroes.Skip(6)) h.Level = Math.Max(h.Level, lv); }   // Ruhm und Level nachtragen
        if (s.Version < 3) { s.Version = 3; s.Set.AutoEquip = false; }   // Ausrüstung sucht man jetzt selbst aus
        if (s.Version < 6) foreach (var (tab, at) in Data.Before) if (s.BestStage >= at && s.BestStage < Data.Opens(tab)) s.Kept.Add(tab);   // schon Geöffnetes bleibt offen
        bool small = s.Version < 5; s.Version = 6; foreach (var h in s.Heroes) if (h.Tree.Length != Tree.Count) { var old = h.Tree; h.Tree = new int[Tree.Count]; if (old.Length != 27) continue; for (int n = 0; n < 27; n++) { int k = n / 9 * Tree.PerPath + n % 9; h.Tree[k] = Tree.Big(k) ? old[n] : old[n] >= 2 ? Tree.Ranks : old[n] * 3; } if (h.Tree.Sum() > h.Level) h.Tree = new int[Tree.Count]; }   // Skillbaum: neun Knoten je Pfad wurden achtzehn
        if (s.Stars.Length != Leistenhelden.Stars.Count) s.Stars = new int[Leistenhelden.Stars.Count];
        if (small) s.KeepBag();   // der Beutel fängt jetzt kleiner an, dabei geht nichts verloren
        return s; }
    public static Save Load()
    {
        foreach (var f in new[] { FileName, FileName + ".bak" })
            try { if (File.Exists(f) && FromJson(File.ReadAllText(f)) is { } s) return s; }
            catch (Exception e) { Program.Log("Spielstand unlesbar: " + f + " " + e.Message); try { File.Copy(f, f + ".defekt", true); } catch { } }
        return New();
    }
    /// <summary>Gesicherte Spielstände von „Neu anfangen“, der neueste zuerst</summary>
    public static string[] Backups() => Directory.Exists(Dir) ? Directory.GetFiles(Dir, "vor-neuanfang-*.json").OrderDescending(StringComparer.Ordinal).ToArray() : [];
    public void Backup() { LastSeen = DateTime.UtcNow; Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, $"vor-neuanfang-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json"), ToJson()); }
    /// <summary>Spielstand vor einem Update beiseitelegen, die letzten drei bleiben</summary>
    public static void KeepForUpdate(Version v) { File.Copy(FileName, Path.Combine(Dir, $"vor-update-{DateTime.Now:yyyyMMdd-HHmmss}-{v}.json"), true); foreach (var f in Directory.GetFiles(Dir, "vor-update-*.json").OrderDescending(StringComparer.Ordinal).Skip(3)) File.Delete(f); }
    public void Write()
    {
        try
        {
            LastSeen = DateTime.UtcNow; Directory.CreateDirectory(Dir);
            string tmp = FileName + ".tmp"; File.WriteAllText(tmp, ToJson());
            if (File.Exists(FileName)) File.Replace(tmp, FileName, FileName + ".bak"); else File.Move(tmp, FileName);
        }
        catch (Exception e) { Program.Log("Speichern fehlgeschlagen: " + e.Message); }
    }
}

sealed class HeroStats
{
    public double Atk, Hp, Def, Crit = 5, CritDmg = 50, Speed = 1, Leech, Dodge, Cdr, Gold, Magic, Xp, Boss; public HashSet<int> Powers = new();
    /// <summary>Eigene Wirkungen der Edelsteine in Prozent, ab Charm.Ember: Brand, Angeschlagene, Schutz, Schild, Dornen. HitX und HoldX schätzen, was das im Kampf wert ist.</summary>
    public double[] Own = new double[5]; public double HitX => 1 + Own[0] * .004 + Own[1] * .003 + Own[4] * .0003; public double HoldX => (1 + Math.Min(50, Own[2]) * .005) * (1 + Math.Min(60, Own[3]) * .006);
    /// <summary>Skillbaum: Veränderungen und Verstärkung je Fähigkeit, Path = am weitesten ausgebauter Pfad oder -1</summary>
    public uint[] Mods = new uint[3]; public double[] Boost = new double[3]; public int Path = -1, Fast; public bool Way; double TreeScore => (Way ? 1.2 : 1) + Mods.Sum(m => System.Numerics.BitOperations.PopCount(m)) * .05 + Boost.Sum() * .15;
    public double Score => Atk * Speed * (1 + Math.Min(Crit, 100) / 100 * CritDmg / 100) * (1 + Cdr / 250) * (1 + Boss / 300) * (1 + Powers.Sum(p => Data.PowerWorth[p])) * TreeScore * HitX
        * Math.Sqrt(HoldX * Hp * (1 + Def / 30 / Math.Max(1, Hp / 150)) * (1 + Leech / 20) / (1 - Dodge / 100)) * (1 + (Gold + Magic + Xp) / 1500);

    public static HeroStats Of(Save s, HeroSave h, Item? swap = null)
    {
        var c = Data.Classes[h.Cls]; var r = new HeroStats { Way = h.Path > 0 }; var add = new double[13]; double atk = 6, hp = 70, def = 4; Span<int> sets = stackalloc int[8];
        for (int i = 0; i < 7; i++)
        {
            var it = swap != null && (int)swap.Slot == i ? swap : h.Gear[i]; if (it == null) continue;
            atk += it.Atk; hp += it.Hp; def += it.Def; foreach (var a in it.Affixes) add[(int)a.Stat] += a.Value; foreach (int g in it.Gems) Jewel.Apply(g, Jewel.PlaceOf((Slot)i), add, r.Own); if (it.Power >= 0) r.Powers.Add(it.Power); if (it.Set >= 0) sets[it.Set]++;
        }
        for (int i = 0; i < 4; i++) if (c.Skills[i].Kind == Kind.Passive) add[(int)c.Skills[i].Stat] += c.Skills[i].Power * h.Skills[i];
        if (s.Pet >= 0 && s.Pets[s.Pet] > 0) add[(int)Data.Pets[s.Pet].Stat] += Data.PetBonus(s.Pet, s.Pets[s.Pet]);
        if (s.Has("pets")) for (int i = 0; i < 6; i++) if (i != s.Pet && s.Pets[i] > 0) add[(int)Data.Pets[i].Stat] += Data.PetBonus(i, s.Pets[i]) * .25;
        for (int i = 0; i < 8; i++) { var d = Data.Sets[i]; if (sets[i] >= 2) add[(int)d.S2] += d.V2; if (sets[i] >= 4) add[(int)d.S4] += d.V4; if (sets[i] >= 6) r.Powers.Add(d.Power); }
        if (h.Path > 0) foreach (var (ws, wv) in Ways.Of(h.Cls, h.Path).Stats) add[(int)ws] += wv; for (int i = 0; i < 7; i++) add[(int)Titans.All[i].Stat] += Titans.All[i].Per * s.Relics[i]; Stars.Apply(s, add); Tree.Apply(h, r, add);
        foreach (int g in h.Gems) if (g > 0) Jewel.Apply(g, Nook.Hero, add, r.Own);
        double lvl = Math.Pow(1.022, h.Level - 1) * (1 + .03 * (h.Level - 1)), ker = 1 + s.Kernels * .05, ach = (1 + s.Achieved.Count * .01) * (1 + s.Tower * .01) * (1 + s.Seals * Trials.PerSeal / 100);
        r.Atk = atk * c.Atk * lvl * ker * ach * (1 + add[0] / 100) * (1 + s.Upgrades[0] * .04);
        r.Hp = hp * c.Hp * lvl * ker * (1 + s.Tower * .01) * (1 + s.Seals * Trials.PerSeal / 100) * (1 + add[1] / 100) * (1 + s.Upgrades[1] * .04);
        r.Def = def * c.Def * lvl * (1 + add[2] / 100) * (1 + s.Upgrades[2] * .04);
        r.Crit += add[3]; r.CritDmg += add[4]; r.Speed = c.Speed * (1 + Math.Min(150, add[5]) / 100); r.Leech = Math.Min(20, add[6] + (r.Powers.Contains(2) ? 8 : 0));
        r.Dodge = Math.Min(50, add[7]); r.Cdr = Math.Min(60, add[8] + (r.Powers.Contains(8) ? 25 : 0)); r.Gold = add[9] + (r.Powers.Contains(3) ? 60 : 0); r.Magic = add[10]; r.Xp = add[11]; r.Boss = add[12] + (r.Powers.Contains(7) ? 60 : 0);
        return r;
    }
}
