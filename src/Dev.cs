using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

/// <summary>Entwicklerwerkzeuge: --sim [Stunden] [Seed] für die Balance, --shot Ordner für Bilder ohne Overlay.</summary>
static class Dev
{
    public static void AutoSpend(Game g)
    {
        for (int k = 0; k < 40; k++) { int b = Enumerable.Range(0, 6).OrderBy(g.UpgradeCostOf).First(); if (!g.BuyUpgrade(b)) break; }
        for (int k = 0; k < 6; k++)   // schmiedet wie ein Spieler: das Seltenste, was gerade geht, für den schwächsten Platz
        {
            int cls = g.S.Party[(int)((g.S.Crafted + k) % g.S.Party.Count)]; var weak = Enum.GetValues<Slot>().OrderBy(q => g.S.Heroes[cls].Gear[(int)q] is { } it ? it.Level + it.Rarity * 8 : -1).First(); Item? made = null;
            for (int r = 9; r >= 1 && made == null; r--) if (g.S.ForgeRank >= Smithy.RankOf(r)) { foreach (var st in new[] { Stat.Atk, Stat.CritDmg, Stat.Crit, Stat.Speed, Stat.Boss, Stat.Hp, Stat.Def, Stat.Magic }) if ((made = g.Craft(weak, cls, st, r)) != null) break; if (g.S.ForgeRank >= Smithy.RankOf(r) && r <= 9 && made == null && r > 1 && Smithy.RankOf(r) > g.S.ForgeRank - 3) break; }
            if (made == null) break;
        }
        foreach (int c in g.S.Party) foreach (var it in g.S.Heroes[c].Gear) if (it is { Rarity: >= 5 } && it.Level < g.S.MaxStage - 12) g.Refresh(it);
        g.FuseAll(); g.EquipBest(); g.AutoTree(); g.AutoStars(); foreach (var w in g.S.Heroes) if (Ways.Waiting(w)) g.PickPath(w, 1 + (int)(g.S.PlaySeconds / 300 + w.Cls) % 2); g.ClaimAll(); g.ClaimAims(); g.AutoGems(); foreach (int c in g.S.Party) foreach (var it in g.S.Heroes[c].Gear) if (it != null) g.InlayBest(it); foreach (var u in Data.Unlocks) if (u.Skin < 0) g.Buy(u);
        var open = Enumerable.Range(0, 6).Where(i => g.S.BestStage >= Data.Dungeons[i].Unlock).ToArray(); if (open.Length > 0) { int d = open[(int)(g.S.PlaySeconds / 900) % open.Length]; if (g.S.Has("autodun")) g.S.AutoDungeon = d; else if (g.S.Keys > 0 && g.Run == null) g.Enter(d, g.S.Dungeon[d] + 1); }
        foreach (var o in g.S.Shop) if (!o.Sold && o.Price < g.S.Gold) g.BuyOffer(o);
        foreach (int c in g.S.Party) foreach (var i in g.S.Heroes[c].Gear) if (i != null && i.Rarity < 9 && Game.UpgradeCost(i) < g.S.Dust * .3) g.Upgrade(i);
    }
    static bool Finite(Game g) => double.IsFinite(g.S.Gold) && double.IsFinite(g.S.Dust) && g.Heroes.All(h => double.IsFinite(h.Hp) && double.IsFinite(h.Atk) && float.IsFinite(h.X) && float.IsFinite(h.Y));
    public static int Sim(string[] a)
    {
        double hours = a.Length > 1 ? double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 5; int seed = a.Length > 2 ? int.Parse(a[2]) : 1;
        var g = new Game(Save.New(), seed) { Visual = false }; g.S.Set.AutoEquip = true; g.S.Set.AutoShrine = seed == 2; int worldTries = 0, worldDays = 0, lastDay = 0; g.Today = () => ((int)(g.S.PlaySeconds / 7200) + 1, (int)(g.S.PlaySeconds / 7200) % 7); var lvAt = new SortedDictionary<int, double>(); var stAt = new SortedDictionary<int, double>(); double t = 0, next = 0, spend = 0; int fails = 0; Console.WriteLine("Zeit     Stufe              Max  Lvl  Gold     Staub    Kills   Rang  Erfolge");
        while (t < hours * 3600)
        {
            g.Tick(1 / 30.0); t += 1 / 30.0; if (!Finite(g)) { Console.WriteLine("FEHLER: ungültige Zahl"); return 1; }
            foreach (int m in new[] { 3, 5, 7, 10, 15, 20, 30, 40, 50, 60 }) if (!lvAt.ContainsKey(m) && g.S.Heroes.Max(h => h.Level) >= m) lvAt[m] = t; foreach (int m in new[] { 2, 4, 9, 19, 29, 39, 59 }) if (!stAt.ContainsKey(m) && g.S.MaxStage >= m) stAt[m] = t;
            if (g.S.WorldDay != lastDay) { lastDay = g.S.WorldDay; worldDays++; } if (g.Run == null && g.WorldReady && g.Phase == Phase.Walk && g.EnterWorld()) worldTries++;
            if (t >= spend) { spend += 300; AutoSpend(g); }
            if (a.Length > 3 && t % (double.Parse(a[3]) * 3600) < 1 / 30.0 && t > 60) { Console.WriteLine($"Neustart mit {g.KernelsOnRebirth:0} Kernen"); g.Rebirth(); }
            if (t >= next) { next += t < 3600 ? 600 : 3600; Console.WriteLine($"{t / 3600,5:0.00}h  {Data.StageName(g.S.Stage),-18} {g.S.MaxStage,3}  {g.S.Heroes.Max(h => h.Level),3}  {Fmt.N(g.S.Gold),-8} {Fmt.N(g.S.Dust),-8} {g.S.Kills,-7} {g.S.BestRarity,-4}  {g.S.Achieved.Count,-3} D{string.Join("/", g.S.Dungeon.Take(5))} T{g.S.Tower} Ruhm {g.S.Fame:0} ({g.S.Owned.Count}) Stein {g.S.BestGem} K{g.S.Keys} getragen {string.Join("/", Enumerable.Range(0, 10).Select(r => g.S.Party.Sum(c => g.S.Heroes[c].Gear.Count(i => i?.Rarity == r))))} Beutel {g.S.Bag.Count}/{g.S.BagSize}"); }
        }
        Console.WriteLine($"Weltboss (Tag = 2 h Spielzeit): {g.S.WorldKills} von {worldDays} besiegt, {worldTries} Anläufe, jetzt {g.S.WorldHp:0.00}, Trophäen {string.Join("/", g.S.Relics)}");
        Console.WriteLine("Level nach Minuten: " + string.Join("  ", lvAt.Select(x => $"{x.Key}:{x.Value / 60:0.#}")) + "\nStufe nach Minuten: " + string.Join("  ", stAt.Select(x => $"{x.Key}:{x.Value / 60:0.#}")));
        // Prüfungen
        void Check(string n, bool ok) { Console.WriteLine($"{(ok ? "OK    " : "FEHLER")} {n}"); if (!ok) fails++; }
        var j = g.S.ToJson(); var back = Save.FromJson(j); Check("Spielstand verlustfrei", back != null && back.ToJson() == j); Check("Haustiere gefunden", hours < 2 || g.S.Pets.Any(l => l > 0));
        Check("Truhen/Beutel begrenzt", g.S.Bag.Count <= 160 && g.Drops.Count < 50); Check("Eindeutige Erfolge", Data.Achievements.Select(x => x.Id).Distinct().Count() == Data.Achievements.Length);
        var it = g.RollItem(20, 1, 0, 5); g.S.Dust = 1e9; int n0 = it.Affixes.Count; Check("Würfeln behält Anzahl", n0 > 0 && g.Reroll(it) && it.Affixes.Count == n0); while (g.AddRoll(it)) { } Check("Affix-Obergrenze", it.Affixes.Count == Data.MaxAffixes(5) && it.Affixes.Select(x => x.Stat).Distinct().Count() == it.Affixes.Count);
        g.S.GoldRate = 5; g.S.LastSeen = DateTime.UtcNow.AddHours(-3); g.S.TotalGold = g.S.Gold = 0; double b4 = 0; Check("Offline-Belohnung", g.Offline() != null && g.S.TotalGold > b4);
        g.S.Pets[2] = 1; double gf = HeroStats.Of(g.S, g.S.Heroes[0]).Gold; g.ChoosePet(g.S.Pet == 2 ? -1 : 2); Check("Haustier-Bonus wirkt", HeroStats.Of(g.S, g.S.Heroes[0]).Gold != gf); g.ChoosePet(2);
        g.Drops.Clear(); g.Drops.Add(new Drop { Chest = true, X = 50, Life = 25, Quality = 1 }); var ch = g.Drops[0]; for (int i = 0; i < 300; i++) g.Tick(1 / 30.0); Check("Haustier öffnet Truhe", !g.Drops.Contains(ch));
        Check("Alter Spielstand ladbar", Save.FromJson(System.Text.RegularExpressions.Regex.Replace(g.S.ToJson(), "\"Pets\":\\[[^]]*\\],\"Pet\":-?\\d+,", "")) is { Pet: -1, Pets.Length: 6 });
        int seen = 0, close = 0; for (int i = 0; i < 36000; i++) { g.Tick(1 / 30.0); if (g.Phase != Phase.Fight || g.PhaseT < 2) continue; var l = g.Heroes.Where(h => h.Alive).OrderBy(h => h.X).ToList(); for (int k = 1; k < l.Count; k++) { seen++; if (l[k].X - l[k - 1].X < 10) close++; } }
        Console.WriteLine($"Überlappende Helden im Kampf: {100.0 * close / Math.Max(1, seen):0.0} %"); Check("Helden stehen getrennt", close < seen * .08);
        // Jeder Boss muss alle seine Fähigkeiten zeigen, auch in Bereichen, die der Lauf nicht erreicht
        var missing = new List<string>(); int held = 0, broke = 0, inter = 0; bool fin = true; foreach (var d in Data.Acts.SelectMany(x => new[] { x.MidBoss, x.Boss }))
        {
            var b = new Game(Save.New(), seed) { Visual = false }; b.S.BestStage = 90; b.S.Party = [0, 5, 1, 3]; b.S.Stage = b.S.MaxStage = 30; foreach (var h in b.S.Heroes) h.Skills = [1, 1, 1, 1]; b.StartStage(); b.TestBoss(d); double dur = 0;
            while (dur < 95 && b.Phase == Phase.Fight) { foreach (var h in b.Heroes) { h.MaxHp = 1e9; h.Hp = h.Hp < 1e8 ? 1e9 : h.Hp; if (dur < 50) Array.Fill(h.SkillCd, 9); h.Atk = dur < 50 ? 1 : b.Mobs.Where(m => m.Boss).Select(m => m.MaxHp).FirstOrDefault() * .004; } foreach (var m in b.Mobs) if (m.Boss && dur is > 20 and < 30) m.Hp = Math.Min(m.Hp, m.MaxHp * .7); b.Tick(1 / 30.0); dur += 1 / 30.0; held += b.Heroes.Count(h => h.Stun > 0); fin &= Finite(b); }
            foreach (var v in BossMoves.Of(d.Sprite)) if (!b.MovesSeen.Contains(d.Sprite + v.Name)) missing.Add($"{d.Name}: {v.Name}"); broke += b.ShieldBreaks; inter += b.Interrupts;
        }
        Check("Bosse nutzen alle Fähigkeiten" + (missing.Count > 0 ? " – fehlt: " + string.Join(", ", missing) : ""), missing.Count == 0 && fin); Check($"Festhalten, Schildbruch ({broke}) und Unterbrechen ({inter}) wirken", held > 0 && broke > 0 && inter > 0);
        // Ausrüstung: Funde landen unberührt im Beutel, automatisches Anlegen lässt nichts Besseres liegen
        var eq = new Game(Save.New(), seed) { Visual = false }; eq.S.BestStage = eq.S.MaxStage = 30; eq.S.Party = [0, 1, 2, 3]; eq.S.Owned.UnionWith(["bag1", "bag2"]); for (int i = 0; i < 120; i++) eq.Receive(eq.RollItem(30, 1, 0, i % 5)); Check("Funde bleiben im Beutel", eq.S.Bag.Count == 120 && eq.S.Heroes.All(h => h.Gear.All(x => x == null)));
        var os = Save.New(); os.Version = 2; os.Set.AutoEquip = true; Check("Alter Spielstand stellt auf Selbstanlegen um", Save.FromJson(os.ToJson()) is { Version: 5, Set.AutoEquip: false });
        eq.EquipBest(); Check("Beste anlegen lässt nichts Besseres liegen", eq.Upgrades().Count == 0 && eq.S.Party.All(c => eq.S.Heroes[c].Gear[0] is null || eq.S.Heroes[c].Gear[0]!.Cls == c)); var fwp = eq.RollItem(30, 1, 0, 5); fwp.Slot = Slot.Waffe; fwp.Cls = 2; eq.S.Bag.Add(fwp); eq.Equip(eq.S.Heroes[0], fwp); Check("Fremde Waffe lässt sich nicht anlegen", eq.S.Bag.Contains(fwp));
        // Seltenheit folgt der Stufe, Verschmelzen kommt eine darüber hinaus
        var lg = new Game(Save.New(), seed) { Visual = false }; bool lo = true; foreach (int st in new[] { 0, 19, 20, 39, 40, 60, 200 }) { int top = Enumerable.Range(0, 20000).Max(_ => lg.RollItem(st, 2.5, 100).Rarity); lo &= top <= Data.RarityCap(st) && (st >= 60 || top == Data.RarityCap(st)); }
        lg.S.MaxStage = 21; for (int i = 0; i < 900; i++) lg.S.Bag.Add(lg.RollItem(21, 1, 0, 1)); lg.FuseAll(); lo &= lg.S.Bag.Max(x => x.Rarity) == 4; Check("Seltenheit wächst mit der Stufe", lo);
        // Edelsteine in Teilen: halbe Kraft, jede Art einmal, und keiner geht verloren
        var jg = new Game(Save.New(), seed) { Visual = false }; jg.S.Set.AutoGem = false; jg.S.MaxStage = 40; int Stones() => jg.S.Gems.Values.Sum() + jg.S.Bag.Concat(jg.S.Heroes.SelectMany(h => h.Gear)).Sum(x => x?.Gems.Count ?? 0); foreach (int k in new[] { 5, 3, 105, 205, 305 }) jg.S.Gems[k] = 4; int all = Stones();
        var ji = jg.RollItem(30, 1, 0, 4); ji.Rarity = 4; ji.Slot = Slot.Helm; ji.Affixes.Clear(); ji.Power = -1; ji.Set = -1; jg.S.Heroes[0].Gear[(int)Slot.Helm] = ji; double ja = HeroStats.Of(jg.S, jg.S.Heroes[0]).Atk; bool jo = jg.Inlay(ji, 0, 5) && Math.Abs(HeroStats.Of(jg.S, jg.S.Heroes[0]).Atk / ja - 1 - Data.GemBonus(0, 5) / 200) < 1e-6 && !jg.Inlay(ji, 1, 3) && jg.Inlay(ji, 1, 105) && !jg.Inlay(ji, 2, 205) && jg.Inlay(ji, 0, 3) && jg.S.Gems[5] == 4 && jg.InlayBest(ji) == 1 && Stones() == all && Save.FromJson(jg.S.ToJson())!.Heroes[0].Gear[(int)Slot.Helm]!.Gems.SequenceEqual(ji.Gems);
        jg.Unequip(jg.S.Heroes[0], Slot.Helm); jg.Salvage(ji); jo &= Stones() == all && jg.S.Bag.Count == 0; for (int i = 0; i < 3; i++) { var x = jg.RollItem(30, 1, 0, 2); x.Rarity = 2; jg.S.Bag.Add(x); jg.InlayBest(x); } jo &= jg.FuseAll() == 1 && Stones() == all; for (int i = 0; i < 90; i++) { var x = jg.RollItem(30, 1, 0, 2); jg.S.Bag.Add(x); jg.InlayBest(x); } jg.Receive(jg.RollItem(30, 1, 0, 2)); jo &= jg.S.Bag.Count == 60 && Stones() == all; jg.InlayBest(jg.S.Bag[0]); jg.Rebirth(); Check("Edelsteine in Teilen gehen nie verloren", jo && jg.S.Bag.Count == 0 && Stones() == all && jg.S.Gems.Values.Sum() == all);
        // Beutel: startet klein, wächst mit Knoten und Ruhm; ein alter, voller Beutel verliert nichts
        var bo = Save.New(); bool bk = bo.BagSize == 60; bo.Heroes[0].Tree[3] = bo.Heroes[0].Tree[8] = 1; bk &= bo.BagSize == 68; bo.Owned.Add("bag1"); bk &= bo.BagSize == 118; bo.Version = 4; for (int i = 0; i < 134; i++) bo.Bag.Add(jg.RollItem(30, 1, 0)); var bg = new Game(Save.FromJson(bo.ToJson())!, seed) { Visual = false }; bg.Receive(bg.RollItem(30, 1, 0)); bk &= bg.S.Bag.Count == 134; bg.S.Bag.RemoveRange(0, 30); for (int i = 0; i < 40; i++) bg.Receive(bg.RollItem(30, 1, 0)); Check("Beutel wächst und verliert beim Umstellen nichts", bk && bg.S.Bag.Count == 118);
        // Laufen: beim Wandern steht kein Held zwischendurch still, und das Zwischenbild lässt alle an ihrem Platz
        var lw = new Game(Save.New(), seed) { Visual = false }; lw.S.BestStage = 30; lw.S.Party = [0, 1, 2, 3]; lw.StartStage(); int went = 0, halt = 0; for (int i = 0; i < 90; i++) { float l0 = lw.Lead; lw.Mark(); lw.Tick(1 / 30.0); if (i < 10 || lw.Phase != Phase.Walk || lw.Lead <= l0) continue; foreach (var h in lw.Heroes) { went++; if (h.Walk == 0) halt++; } }
        var u0 = lw.Heroes[0]; float ux = u0.X, mid = 0; u0.OldX = ux - 2; lw.Between(.5, () => mid = u0.X); Check($"Helden laufen ohne Stocken ({halt} von {went})", went > 60 && halt == 0 && Math.Abs(mid - ux + 1) < .01 && u0.X == ux);
        // Skillbaum: Regeln und jede einzelne Veränderung im echten Kampf
        var th = new HeroSave { Cls = 2, Level = 300 }; int L(int n) { int q = 0; while (q < 20 && Tree.Learn(th, n)) q++; return q; }
        bool rule = !Tree.Learn(th, 3) && Tree.Learn(th, 0) && !Tree.Learn(th, 1) && L(0) == 4 && L(1) == 5 && !Tree.Undo(th, 0) && L(3) == 1 && L(4) == 5 && L(6) == 1 && !Tree.Learn(th, 7) && !Tree.Learn(th, 9) && L(8) == 1 && !Tree.Undo(th, 6) && L(10) == 5 && L(11) == 1 && L(13) == 5 && L(15) == 1 && !Tree.Learn(th, 14) && !Tree.Learn(th, 17) && L(16) == 1 && L(17) == 20 && !Tree.Undo(th, 16); Check("Skillbaum hält seine Regeln ein", rule);
        var full = new HeroSave { Cls = 4, Level = 900 }; Tree.Auto(full, 1, true); Check("Skillbaum lässt sich füllen und endet nie", full.Tree.Sum() == 900 && Enumerable.Range(0, Tree.Count).All(n => n % 18 is 6 or 14 or 17 || full.Tree[n] == Tree.Max(n)) && full.Tree[Tree.PerPath + 17] == 900 - 153);
        var om = Save.New(); om.Version = 3; om.Heroes[1].Level = 33; om.Heroes[1].Tree = new int[27]; foreach (int n in new[] { 0, 1, 4 }) om.Heroes[1].Tree[9 + n] = 2; om.Heroes[1].Tree[12] = 1; om.Heroes[1].Tree[0] = 1; var mg = Save.FromJson(om.ToJson())!.Heroes[1]; Check("Alter Skillbaum wird übernommen", mg.Tree.Length == Tree.Count && mg.Tree[18] == 5 && mg.Tree[21] == 1 && mg.Tree[0] == 3 && mg.TreePoints == 33 - 19);
        // Sternenkarte: Regeln und jede vollendete Kraft im echten Kampf
        var ss = Save.New(); ss.BestStage = 400; bool sr = !Stars.Learn(ss, 1) && Stars.Learn(ss, 0) && Stars.Learn(ss, 1) && !Stars.Undo(ss, 0) && !Stars.Learn(ss, 36) && !Stars.Learn(ss, 8) && !Stars.Learn(ss, Stars.Pole); Stars.Auto(ss); Check("Sternenkarte hält ihre Regeln ein", sr && ss.StarPoints == 0 && ss.Stars.Take(Stars.Pole).Sum() == 300 && ss.Stars[Stars.Pole] == ss.StarTotal - 300);
        var sg = new Game(Save.New(), seed) { Visual = false }; sg.S.BestStage = sg.S.MaxStage = 400; sg.S.Stage = 24; sg.S.Party = [0, 1, 2, 3]; sg.S.Pets[0] = 1; sg.ChoosePet(0); Stars.Auto(sg.S); sg.StartStage(); for (int i = 0; i < 30 * 600 && sg.StarsUsed.Count < 11; i++) { foreach (var h in sg.Heroes) { if (h.Alive) h.Hp = h.MaxHp; h.St.Crit = 40; h.Atk = sg.Mobs.Where(m => m.Alive).Select(m => m.MaxHp).DefaultIfEmpty(1).Average() * .08; } if (sg.Phase == Phase.Fight && sg.PhaseT is > 2 and < 2.05) sg.Heroes[1].Hp = 0; sg.Tick(1 / 30.0); }
        Check("Alle Sternbilder wirken im Kampf" + (sg.StarsUsed.Count < 11 ? " – nur: " + string.Join(",", sg.StarsUsed.Order()) : ""), sg.StarsUsed.Count == 11 && Finite(sg));
        var lost = new List<string>(); bool tf = true; for (int cls = 0; cls < 9; cls++) for (int alt = 0; alt < 2; alt++)
        {
            var b = new Game(Save.New(), seed * 10 + cls) { Visual = false }; b.S.BestStage = b.S.MaxStage = b.S.Stage = 72; b.S.Party = [cls, cls == 0 ? 5 : 0]; foreach (var h in b.S.Heroes) { h.Level = 200; h.Skills = [9, 9, 9, 9]; if (h.Cls == cls) Tree.Auto(h, 0, alt == 1); } b.StartStage();
            bool Missing() => Enumerable.Range(0, Tree.Count).Any(n => b.S.Heroes[cls].Tree[n] > 0 && Tree.ModOf(cls, n) is { } md && !b.ModsUsed.Contains($"{cls}.{n / Tree.PerPath}.{md.Mod}"));   // seltene Auslöser bekommen mehr Zeit
            for (int i = 0; i < 30 * 150 || i < 30 * 1200 && Missing(); i++) { foreach (var h in b.Heroes) { if (b.Phase == Phase.Fight && b.PhaseT is > 1 and < 1.05 && h == b.Heroes.First(x => x.Cls != cls)) h.Hp = 0; else if (h.Alive) h.Hp = h.MaxHp * .6; if (h.Cls == cls) h.Atk = b.Mobs.Where(m => m.Alive).Select(m => m.MaxHp).DefaultIfEmpty(1).Average() * (i / 450 % 2 == 0 ? .03 : .12); else h.Atk = 1; } if (i % 120 == 0) foreach (var m in b.Mobs) if (m.Alive) m.Hp = Math.Min(m.Hp, m.MaxHp * .3); b.Tick(1 / 30.0); } tf &= Finite(b);
            for (int n = 0; n < Tree.Count; n++) if (b.S.Heroes[cls].Tree[n] > 0 && Tree.ModOf(cls, n) is { } md && !b.ModsUsed.Contains($"{cls}.{n / Tree.PerPath}.{md.Mod}")) lost.Add($"{Data.Classes[cls].Name}: {md.Name}");
        }
        Check("Jede Veränderung wirkt im Kampf" + (lost.Count > 0 ? " – fehlt: " + string.Join(", ", lost) : ""), lost.Count == 0 && tf);
        // Weltboss: Tageslogik, Beute genau einmal, Trophäe, Neuladen mitten am Tag
        var wo = new Game(Save.New(), seed) { Visual = false }; (int, int) clock = (5, 1); wo.Today = () => clock; bool wk = !wo.EnterWorld(); wo.S.BestStage = wo.S.MaxStage = wo.S.Stage = 30; foreach (var h in wo.S.Heroes) h.Level = 30; wo.StartStage(); wk &= wo.EnterWorld() && wo.S.WorldTries == 4 && !wo.EnterWorld(); void WorldRun(double atk) { for (int i = 0; i < 30 * 120 && wo.Run != null; i++) { foreach (var h in wo.Heroes) { h.Hp = h.MaxHp; h.Atk = wo.Giant is { } gi ? gi.MaxHp * atk : 1; } wo.Tick(1 / 30.0); } }
        WorldRun(.002); double w1 = wo.S.WorldHp; int paid = wo.S.WorldPaid, keys = wo.S.Keys; wk &= wo.Run == null && w1 is > 0 and < 1; wo.S.WorldHp = Math.Min(w1, .3); var again = new Game(Save.FromJson(wo.S.ToJson())!, seed) { Visual = false, Today = () => clock }; for (int i = 0; i < 60; i++) again.Tick(1 / 30.0); wk &= again.S.WorldTries == wo.S.WorldTries && Math.Abs(again.S.WorldHp - .3) < .001; int bagW = wo.S.Bag.Count; wk &= wo.EnterWorld(); WorldRun(.03); wk &= wo.S.WorldHp == 0 && wo.S.WorldPaid == 4 && wo.S.Relics[1] == 1 && wo.S.WorldKills == 1 && !wo.EnterWorld() && wo.Run == null;
        double hb = HeroStats.Of(wo.S, wo.S.Heroes[0]).Boss; wo.S.Relics[1] = 6; wk &= HeroStats.Of(wo.S, wo.S.Heroes[0]).Boss > hb + 15; clock = (6, 2); for (int i = 0; i < 60; i++) wo.Tick(1 / 30.0); wk &= wo.S.WorldHp == 1 && wo.S.WorldTries == 5 && wo.S.WorldKind == 2 && wo.EnterWorld(); Check("Weltboss hält seine Regeln ein", wk && Finite(wo));
        // Schmiede: Kosten, Wunschwert, Rang, Auffrischen
        var fg = new Game(Save.New(), seed) { Visual = false }; bool fo = Enum.GetValues<Stat>().All(x => Smithy.For(x) is >= 0 and < 8) && fg.Craft(Slot.Helm, 0, Stat.Crit, 1) == null; fg.S.MaxStage = fg.S.BestStage = 30; fg.S.Gold = 1e9; for (int k = 0; k < 9; k++) fg.S.Mats[k] = 100000; fo &= fg.Craft(Slot.Helm, 0, Stat.Crit, 5) == null;
        var mk = fg.Craft(Slot.Helm, 0, Stat.Crit, 1); fo &= mk is { Slot: Slot.Helm, Rarity: 1, Level: 30 } && mk.Affixes[0].Stat == Stat.Crit && fg.S.Mats[2] == 100000 - Smithy.Need(1) && fg.S.Bag.Contains(mk); for (int k = 0; k < 400; k++) fg.Craft(Slot.Waffe, 1, Stat.Atk, 1 + k % 9); fo &= fg.S.ForgeRank > 10 && fg.S.Bag.All(x => x.Affixes.Count <= Data.MaxAffixes(x.Rarity) && x.Affixes.Select(q => q.Stat).Distinct().Count() == x.Affixes.Count);
        mk!.Level = 3; double mh = mk.Hp; var af = mk.Affixes.Select(x => x.Value).ToArray(); fo &= fg.Refresh(mk) && mk.Level == 30 && mk.Hp > mh && mk.Affixes.Select(x => x.Value).SequenceEqual(af) && !fg.Refresh(mk); var fb = Save.FromJson(fg.S.ToJson())!; fo &= fb.ForgeRank == fg.S.ForgeRank && fb.Mats.SequenceEqual(fg.S.Mats) && fg.S.Mats.All(x => x >= 0); Check("Schmiede hält ihre Regeln ein", fo);
        Console.WriteLine($"Schmiede: Rang {g.S.ForgeRank}, {g.S.Crafted} Teile, Vorrat {string.Join("/", g.S.Mats)}, getragen: {string.Join(" ", g.S.Party.SelectMany(c => g.S.Heroes[c].Gear).Where(x => x != null).GroupBy(x => x!.Rarity).OrderBy(x => x.Key).Select(x => $"{Data.Rarities[x.Key]} {x.Count()}"))}");
        // Wegweiser: jedes Ziel ist im leeren Spiel offen, zahlt genau einmal und hat ein gültiges Ziel
        var gg = new Game(Save.New(), seed) { Visual = false }; bool gu = Guide.All.Select(x => x.Id).Distinct().Count() == Guide.All.Length && Guide.All.All(x => !Guide.Done(gg.S, x) && x.Tab < 14) && Guide.Now(gg.S).Count() == 3 && gg.ClaimAims() == 0; gg.S.Kills = 20; var a0 = Guide.All[0]; int bag0 = gg.S.Bag.Count; gu &= gg.ClaimAim(a0) && !gg.ClaimAim(a0) && gg.S.Bag.Count == bag0 + 1 && Save.FromJson(gg.S.ToJson())!.Aims.Contains(a0.Id) && Save.FromJson(gg.S.ToJson().Replace("\"Aims\":[\"kill1\"],", "")) is { Aims.Count: 0 };
        gg.S.BestStage = gg.S.MaxStage = 90; foreach (var x in Guide.All) gu &= gg.AimReward(x).Length > 0; Check("Wegweiser zahlt jedes Ziel einmal", gu); if (hours >= 6) Check("Wegweiser bleibt nicht hängen", Guide.Row(g.S, false).All(x => x.Id is "weg4" or "boss50" or "bild" or "lv75" or "kill3" or "lv100" || x.Id.StartsWith("stufe") || x.Id is "lv50" or "weg" or "stein4" or "rang10" or "rang20" or "welt10")); Console.WriteLine($"Ziele geschafft: {g.S.Aims.Count}/{Guide.All.Length}, offen: {string.Join(", ", Guide.Now(g.S).Select(x => x.Id))}");
        // Spezialisierungen: Regeln und jede Superfähigkeit im echten Kampf
        var wg = new Game(Save.New(), seed) { Visual = false }; var wh = wg.S.Heroes[0]; bool wr = !wg.PickPath(wh, 1); wh.Level = 50; double wa = HeroStats.Of(wg.S, wh).Hp; wr &= Ways.Waiting(wh) && wg.PickPath(wh, 1) && HeroStats.Of(wg.S, wh).Hp > wa * 1.2 && !wg.PickPath(wh, 1) && wg.PickPath(wh, 2) && wh.Look == 20 && !wg.PickPath(wh, 3); wh.Level = 1; wr &= wg.PickPath(wh, 1) && Save.FromJson(wg.S.ToJson())!.Heroes[0].Path == 1; Check("Spezialisierung hält ihre Regeln ein", wr);
        var noUlt = new List<string>(); bool uf = true; for (int u = 0; u < 18; u++)
        {
            var b = new Game(Save.New(), seed * 100 + u) { Visual = false }; int cl = u / 2; b.S.BestStage = b.S.MaxStage = b.S.Stage = 72; b.S.Party = [cl, cl == 0 ? 5 : 0]; foreach (var h in b.S.Heroes) h.Level = 60; b.PickPath(b.S.Heroes[cl], u % 2 + 1); b.StartStage(); double dealt = 0;
            for (int i = 0; i < 30 * 90 && dealt == 0; i++) { foreach (var h in b.Heroes) { if (h.Alive) h.Hp = h.MaxHp * .4; h.Atk = b.Mobs.Where(m => m.Alive).Select(m => m.MaxHp).DefaultIfEmpty(1).Average() * .02; } b.Charge[cl] = Math.Max(b.Charge[cl], 60); double hp0 = b.Mobs.Sum(m => Math.Max(0, m.Hp)); int k0 = b.UltsUsed.Count; b.Tick(1 / 30.0); if (b.UltsUsed.Count > k0) { for (int q = 0; q < 110; q++) b.Tick(1 / 30.0); dealt = b.Phase != Phase.Fight ? 1 : hp0 - b.Mobs.Sum(m => Math.Max(0, m.Hp)); } }
            uf &= Finite(b); if (dealt <= 0) noUlt.Add(Ways.Name(cl, u % 2 + 1));
        }
        Check("Alle 18 Superfähigkeiten wirken" + (noUlt.Count > 0 ? " – fehlt: " + string.Join(", ", noUlt) : ""), noUlt.Count == 0 && uf);
        // Begegnungen unterwegs
        var ev = new Game(Save.New(), seed) { Visual = false }; ev.S.BestStage = ev.S.MaxStage = 20; ev.S.Stage = 6; ev.S.Gold = 1e9; ev.StartStage(); for (int i = 0; i < 90; i++) ev.Tick(1 / 30.0); void Strong() { foreach (var h in ev.Heroes) { h.MaxHp = h.Hp = 1e9; h.Atk = 1e7; } }
        ev.Trigger(Road.Merchant); bool sh = ev.S.Shop.Count == 5 && ev.Event != null && ev.EventAt(ev.Event.X, ev.T.At(ev.Event.X) + 8) && ev.ClickEvent(); var sj = ev.S.ToJson(); sh &= Save.FromJson(sj)?.ToJson() == sj; foreach (var o in ev.S.Shop.ToList()) sh &= ev.BuyOffer(o) != null && ev.BuyOffer(o) == null; ev.S.ShopLeft = .01; ev.Tick(1 / 30.0); Check("Händler verkauft jedes Angebot einmal", sh && ev.S.Shop.Count == 0 && ev.S.Bought == 5);
        ev.StartStage(); int rs = ev.S.Party.Sum(c => ev.S.Heroes[c].Gear.Sum(i => i?.Rarity ?? 0)); double du = ev.S.Dust; ev.Trigger(Road.Smith); for (int i = 0; i < 120; i++) ev.Tick(1 / 30.0); Check("Schmied verbessert Ausrüstung", ev.S.Party.Sum(c => ev.S.Heroes[c].Gear.Sum(i => i?.Rarity ?? 0)) > rs || ev.S.Dust > du);
        ev.StartStage(); ev.Trigger(Road.Shrine); ev.ClickEvent(); bool cu = ev.Cursed && !ev.EventAt(ev.Event!.X, ev.T.At(ev.Event.X) + 8); for (int i = 0; i < 30 * 400 && ev.S.CursesBeaten == 0; i++) { Strong(); ev.Tick(1 / 30.0); } Check("Fluch wird belohnt und endet", cu && ev.S.CursesBeaten == 1 && !ev.Cursed);
        ev.StartStage(); ev.Trigger(Road.Goblin); for (int i = 0; i < 30 * 60 && ev.S.Goblins == 0; i++) { Strong(); ev.Tick(1 / 30.0); } bool caught = ev.S.Goblins == 1; ev.StartStage(); ev.Trigger(Road.Goblin); int en = 0; for (int i = 0; i < 30 * 60 && (ev.GoblinsSeen < 2 || ev.Mobs.Any(m => m.Goblin)); i++) { Strong(); foreach (var m in ev.Mobs) if (m.Goblin) m.Hp = m.MaxHp = 1e15; ev.Tick(1 / 30.0); en = i; } Check("Kobold lässt sich fangen und kann entwischen", caught && ev.S.Goblins == 1 && ev.GoblinsSeen == 2 && en < 30 * 59);
        Console.WriteLine($"Begegnungen im Lauf: {g.S.Events}, Kobolde ohne Klick gefangen {g.S.Goblins} von {g.GoblinsSeen}, Flüche gebrochen {g.S.CursesBeaten}, Einkäufe {g.S.Bought}");
        long f0 = g.S.FocusDone; g.StartFocus(1); for (int i = 0; i < 1900; i++) g.Tick(1 / 30.0); Check("Fokus-Expedition", g.S.FocusDone == f0 + 1);
        string? od = Environment.GetEnvironmentVariable("TD_DATA"); string td = Path.Combine(Path.GetTempPath(), $"td-test-{Environment.ProcessId}"); Environment.SetEnvironmentVariable("TD_DATA", td);
        try { string before = g.S.ToJson(); int stg = g.S.BestStage; g.S.Set.Scale = 4; bool rs1 = g.Restart() && g.S.BestStage == 0 && g.S.Heroes.All(h => h.Level == 1) && g.S.StarPoints == 0 && g.S.Set.Scale == 4 && Save.Backups().Length == 1; for (int i = 0; i < 3000; i++) g.Tick(1 / 30.0); System.Threading.Thread.Sleep(5); bool rs2 = g.Restore() && g.S.BestStage == stg && Save.Backups().Length == 2; Check("Neu anfangen und zurückholen", rs1 && rs2 && Finite(g)); } finally { Environment.SetEnvironmentVariable("TD_DATA", od); if (Directory.Exists(td)) Directory.Delete(td, true); }
        g.S.MaxStage = 50; Check("Neustart", g.Rebirth() && g.S.Kernels > 0 && g.S.Stage <= 10); for (int i = 0; i < 9000; i++) g.Tick(1 / 30.0); Check("Läuft nach Neustart", Finite(g) && g.S.Kills > 0);
        Check("Updates: nur neuere, nur aus dem eigenen Projekt, nur mit Prüfsumme", UpdateRules());
        Console.WriteLine($"Inhalte: {Data.ItemCount} Grundgegenstände, {Data.MonsterTypes} Monsterarten, {Data.Achievements.Length} Erfolge"); return fails;
    }
    /// <summary>Probelauf vor einem Update: Spielstand lesen, ein paar Sekunden rechnen und jede Menüseite aufbauen</summary>
    public static int Probe(string save)
    {
        try
        {
            if (Save.FromJson(File.ReadAllText(save)) is not { } s) return 1; _ = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; var g = new Game(s, 1); g.StartStage(); for (int i = 0; i < 150; i++) g.Tick(1 / 30.0);
            var p = new Panel(null, g); for (int i = 0; i < Panel.Tabs.Length; i++) if (Data.Open(s, Panel.Tabs[i])) p.ShowTab(i); return 0;
        }
        catch (Exception e) { Program.Log("Probelauf: " + e); return 1; }
    }
    static bool UpdateRules()
    {
        const string site = "https://github.com/Delido/leistenhelden/releases/download/"; string sum = "sha256:" + new string('a', 64); var mine = new Version(1, 2, 0);
        string J(string tag, string url, string digest, string name = "Leistenhelden.exe", bool pre = false) => $$"""{"tag_name":"{{tag}}","draft":false,"prerelease":{{(pre ? "true" : "false")}},"assets":[{"name":"{{name}}","size":1000,"digest":"{{digest}}","browser_download_url":"{{url}}"}]}""";
        Release? R(string j) => Updater.Read(j, mine, site); bool Bad(string j) { try { R(j); return false; } catch (InvalidDataException) { return true; } } string ok = site + "v1.10.0/Leistenhelden.exe";
        return R(J("v1.10.0", ok, sum)) is { } r && r.Version == new Version(1, 10, 0) && R(J("v1.2.0", ok, sum)) == null && R(J("v1.1.9", ok, sum)) == null && R(J("quatsch", ok, sum)) == null && R(J("v1.10.0", ok, sum, pre: true)) == null && R(J("v1.10.0", ok, sum, "anderes.zip")) == null
            && Bad(J("v1.10.0", "https://example.com/Leistenhelden.exe", sum)) && Bad(J("v1.10.0", ok, "")) && Bad(J("v1.10.0", ok, "sha256:kurz"));
    }
    public static unsafe int Shot(string dir)
    {
        Directory.CreateDirectory(dir); _ = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        // Sprite-Übersicht
        var sheet = new uint[1500 * 640]; fixed (uint* p = sheet)
        {
            var c = new Canvas((IntPtr)p, 1500, 640); c.Rect(0, 0, 1500, 640, 0xFF3A3550); int x = 8;
            for (int i = 0; i < 12; i++) c.Sprite(Sprites.Prop(i / 3, i % 3), 1050 + i % 6 * 70, 260 + i / 6 * 70, 5);
            for (int i = 0; i < 6; i++) { c.Sprite(Sprites.Hero(i, i % 3), x, 8, 5); c.Sprite(Sprites.Icon(i, i * 2), x + 76, 20, 2); x += 150; } x = 900; for (int i = 9; i < 15; i++) { c.Sprite(Sprites.Icon(i, i - 3), x, 20, 2); x += 66; } x = 1050; foreach (var q in Data.Pets) { c.Sprite(Sprites.Monster(q.Sprite, q.Hue, q.Sat, q.Light, false), x, 130, 5); x += 72; }
            x = 8; int y = 110; foreach (var act in Data.Acts) { foreach (var m in act.Mobs) { c.Sprite(Sprites.Monster(m.Sprite, m.Hue, m.Sat, m.Light, false), x, y, 3); x += 60; } foreach (var m in new[] { act.MidBoss, act.Boss }) { c.Sprite(Sprites.Monster(m.Sprite, m.Hue, m.Sat, m.Light, true), x, y, 3); x += 140; } x = 8; y += 125; }
        }
        SavePng(BitmapSource.Create(1500, 640, 96, 96, PixelFormats.Pbgra32, null, sheet, 6000), Path.Combine(dir, "sprites.png"));
        var hs = new uint[1800 * 900]; fixed (uint* p = hs)
        {
            var c = new Canvas((IntPtr)p, 1800, 900); c.Rect(0, 0, 1800, 900, 0xFF2A2536); int[] fr = [0, 8, 10, 16, 17, 18, 19, 20];
            for (int i = 0; i < 9; i++) { c.Sprite(Sprites.Hero(i, 0, 0, 3), i * 198, 0, 5); for (int k = 0; k < 8; k++) c.Sprite(Sprites.Hero(i, fr[k], 0, 3, k == 7 ? 0xFFFFA030 : 0), i * 198 + k % 2 * 96, 180 + k / 2 * 104, 3); for (int k = 1; k < 5; k++) c.Sprite(Sprites.Hero(i, 0, k, k * 2), i * 198 + (k - 1) % 2 * 96, 610 + (k - 1) / 2 * 104, 3); }
        }
        SavePng(BitmapSource.Create(1800, 900, 96, 96, PixelFormats.Pbgra32, null, hs, 7200), Path.Combine(dir, "helden.png")); { var ps = new uint[1980 * 640]; fixed (uint* q = ps) { var c = new Canvas((IntPtr)q, 1980, 640); for (int i = 0; i < 9; i++) for (int v = 0; v < 3; v++) { c.Sprite(Sprites.Hero(i, 0, v * 10, 6), i * 220 - 10, v * 214 + 10, 5); } } SavePng(BitmapSource.Create(1980, 640, 96, 96, PixelFormats.Pbgra32, null, ps, 7920), Path.Combine(dir, "wege.png")); } if (dir.EndsWith("nur")) return 0;
        var bs = new uint[1600 * 1000]; fixed (uint* p = bs)
        {
            var c = new Canvas((IntPtr)p, 1600, 1000); c.Rect(0, 0, 1600, 1000, 0xFF2A2536); int q = 0; foreach (var act in Data.Acts) foreach (var m in new[] { act.MidBoss, act.Boss }) { int bx = q % 4 * 400, by = q / 4 * 250; q++; c.Sprite(Sprites.Boss(m.Sprite, m.Hue, m.Sat, m.Light, 0), bx - 50, by, 4); c.Sprite(Sprites.Boss(m.Sprite, m.Hue, m.Sat, m.Light, 4), bx + 238, by + 4, 2); c.Sprite(Sprites.Boss(m.Sprite, m.Hue, m.Sat, m.Light, 9), bx + 238, by + 118, 2); }
        }
        SavePng(BitmapSource.Create(1600, 1000, 96, 96, PixelFormats.Pbgra32, null, bs, 6400), Path.Combine(dir, "bosse.png"));
        var ms = new uint[1800 * 1640]; fixed (uint* p = ms)
        {
            var c = new Canvas((IntPtr)p, 1800, 1640); c.Rect(0, 0, 1800, 1640, 0xFF2A2536); var all = Data.Acts.SelectMany(a => a.Mobs).ToList(); int q = 0;
            foreach (var m in all) { c.Sprite(Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, 0), q % 12 * 150, q / 12 * 118 + 4, 3); q++; } q = 0;
            foreach (var m in all.DistinctBy(m => m.Sprite)) { int bx = q % 13 * 138, by = 960 + q / 13 * 180; q++; c.Sprite(Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, 9), bx, by, 3); c.Sprite(Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, 14), bx, by + 96, 2); }
            q = 0; foreach (var k in new[] { "kobold", "haendler", "schrein", "schmied" }) { c.Sprite(Sprites.Mob(k, k == "schrein" ? 275 : 95, .5, .42, 0), q * 230, 1500, 4); c.Sprite(Sprites.Mob(k, k == "schrein" ? 275 : 95, .5, .42, k == "schmied" ? 3 : 14), 940 + q++ * 200, 1500, 4); } q = 0; foreach (var m in Data.Pets) { c.Sprite(Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, 0), q * 300, 1330, 4); c.Sprite(Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, 14), q++ * 300 + 170, 1390, 2); }
        }
        SavePng(BitmapSource.Create(1800, 1640, 96, 96, PixelFormats.Pbgra32, null, ms, 7200), Path.Combine(dir, "monster.png")); if (dir.EndsWith("mob")) return 0;
        var ls = new uint[1600 * 1060]; fixed (uint* p = ls)
        {
            var c = new Canvas((IntPtr)p, 1600, 1060); c.Rect(0, 0, 1600, 1060, 0xFF2A2536); int q = 0, n = 0; int[] mt = [3, 1, 6, 10], rr = [0, 3, 4, 6];
            for (int k = 0; k < 15; k++) for (int sh = 0; sh < (k < 9 ? 3 : 4); sh++, q++) for (int j = 0; j < 4; j++) c.Sprite(Sprites.Icon(k, (mt[j] + n++ / 9 % 3) % 12, sh, rr[j] + (j == 3 ? q % 4 : 0), 0), q % 10 * 158 + j % 2 * 76, q / 10 * 160 + j / 2 * 76, 3);
            for (int i = 0; i < 6; i++) c.Sprite(Sprites.GemIcon(i), 20 + i * 90, 980, 5); c.Sprite(Sprites.Misc("chest"), 600, 970, 4); for (int f = 0; f < 8; f++) c.Sprite(Sprites.Icon(0, 6, 0, 8, f), 740 + f * 78, 975, 3);
        }
        SavePng(BitmapSource.Create(1600, 1060, 96, 96, PixelFormats.Pbgra32, null, ls, 6400), Path.Combine(dir, "beute.png")); if (dir.EndsWith("beute")) return 0;
        var es = new uint[1200 * 230 * 5]; fixed (uint* p = es)
        {
            for (int k = 0; k < 5; k++)
            {
                var b = new Game(Save.New(), 21 + k); b.S.BestStage = b.S.MaxStage = 25; b.S.Stage = k * 10 % 40 + 2; b.T.H = new float[400]; b.T.HudY = 900; b.StartStage(); void St() { foreach (var h in b.Heroes) { h.MaxHp = h.Hp = 1e9; h.Atk = k == 3 && b.Encounter > 0 ? 40 : 1e5; } b.Tick(1 / 30.0); } for (int n = 0; n < 3000 && !(b.Encounter == 1 && b.Phase == Phase.Walk); n++) St(); b.Trigger(k == 4 ? Road.Shrine : (Road)k); if (k == 4) b.ClickEvent();
                for (int n = 0; n < (k == 3 ? 900 : 45) && !(k == 3 && b.Mobs.Any(m => m.Goblin && m.Cd < 8)); n++) St(); new Renderer(b).Draw(new Canvas((IntPtr)(p + k * 1200 * 230), 1200, 230));
            }
            for (int i = 0; i < es.Length; i++) { uint d = p[i], ia = 255 - (d >> 24); uint C(int sh, uint bg) => Math.Min(255, (d >> sh & 255) + bg * ia / 255) << sh; p[i] = 0xFF000000 | C(16, 22) | C(8, 18) | C(0, 34); }
        }
        SavePng(BitmapSource.Create(1200, 1150, 96, 96, PixelFormats.Pbgra32, null, es, 4800), Path.Combine(dir, "ereignisse.png"));
        // Skillbaum im Kampf
        var ts = new uint[1200 * 230 * 6]; fixed (uint* p = ts)
        {
            for (int k = 0; k < 6; k++)
            {
                int cl = new[] { 2, 2, 2, 1, 0, 7 }[k], pa = new[] { 0, 0, 2, 1, 2, 0 }[k]; var b = new Game(Save.New(), 60 + k); b.S.BestStage = b.S.MaxStage = 60; b.S.Party = [0, cl == 0 ? 5 : cl]; b.S.Stage = new[] { 3, 13, 33, 23, 43, 53 }[k]; b.T.H = new float[400]; b.T.HudY = 900; foreach (var h in b.S.Heroes) { h.Level = 60; h.Skills = [5, 5, 5, 5]; if (h.Cls == cl) { for (int q = 0; q < 20; q++) foreach (int n in new[] { 0, 1, 3, 4, k is 0 or 3 or 4 ? 6 : 7, 8 }) Tree.Learn(h, pa * Tree.PerPath + n); } } b.StartStage();
                int left = -1; for (int n = 0; n < 6000 && left != 0; n++) { foreach (var h in b.Heroes) { h.MaxHp = 1e9; h.Hp = 9e8; h.Atk = 1; if (h.Cls == cl) for (int q = 0; q < 4; q++) if (q != pa) h.SkillCd[q] = 9; } b.Tick(1 / 30.0); if (left > 0) left--; else if (left < 0 && (k == 4 ? b.Heroes.Any(h => h.Ward > 0) : k is 0 or 5 ? b.Vfxs.Any(v => v.Kind == Vfx.Meteor && v.T > .3) : b.Zones.Count > 0)) left = k is 0 or 5 ? 5 : 22; }
                new Renderer(b).Draw(new Canvas((IntPtr)(p + k * 1200 * 230), 1200, 230));
            }
            for (int i = 0; i < ts.Length; i++) { uint d = p[i], ia = 255 - (d >> 24); uint C(int sh, uint bg) => Math.Min(255, (d >> sh & 255) + bg * ia / 255) << sh; p[i] = 0xFF000000 | C(16, 22) | C(8, 18) | C(0, 34); }
        }
        SavePng(BitmapSource.Create(1200, 1380, 96, 96, PixelFormats.Pbgra32, null, ts, 4800), Path.Combine(dir, "baumkampf.png"));
        var us = new uint[1200 * 230 * 18]; fixed (uint* p = us)
        {
            for (int k = 0; k < 18; k++)
            {
                int cl = k / 2; var b = new Game(Save.New(), 90 + k); b.S.BestStage = b.S.MaxStage = 79; b.S.Party = [0, cl == 0 ? 5 : cl]; b.S.Stage = k * 10 % 80 + 3; b.T.H = new float[400]; b.T.HudY = 900; foreach (var h in b.S.Heroes) h.Level = 60; b.PickPath(b.S.Heroes[cl], k % 2 + 1); b.StartStage(); int left = -1;
                for (int n = 0; n < 9000 && left != 0; n++) { foreach (var h in b.Heroes) { h.MaxHp = 1e9; h.Hp = left < 0 ? 4e8 : 9e8; h.Atk = 1; Array.Fill(h.SkillCd, 9); } b.Charge[cl] = left < 0 && b.Phase == Phase.Fight && b.PhaseT > 2.4 ? 100 : 0; int u0 = b.UltsUsed.Count; b.Tick(1 / 30.0); if (left > 0) left--; else if (b.UltsUsed.Count > u0) left = k switch { 2 => 30, 3 => 20, 4 => 26, 5 => 45, 8 => 14, 10 => 50, 15 => 24, 17 => 24, 12 => 14, _ => 8 }; }
                new Renderer(b).Draw(new Canvas((IntPtr)(p + k * 1200 * 230), 1200, 230));
            }
            for (int i = 0; i < us.Length; i++) { uint d = p[i], ia = 255 - (d >> 24); uint C(int sh, uint bg) => Math.Min(255, (d >> sh & 255) + bg * ia / 255) << sh; p[i] = 0xFF000000 | C(16, 22) | C(8, 18) | C(0, 34); }
        }
        SavePng(BitmapSource.Create(1200, 230 * 18, 96, 96, PixelFormats.Pbgra32, null, us, 4800), Path.Combine(dir, "super.png")); if (dir.EndsWith("super")) return 0;
        // Weltbosse, je einer pro Wochentag
        var ws = new uint[1400 * 230 * 7]; fixed (uint* p = ws)
        {
            for (int k = 0; k < 7; k++)
            {
                int kk = k; var b = new Game(Save.New(), 40 + k) { Today = () => (1, kk) }; b.S.BestStage = b.S.MaxStage = b.S.Stage = 45; b.S.Party = [0, 1, 2, 3]; foreach (var h in b.S.Heroes) h.Level = 12 + 30 * (h.Cls % 4); b.T.H = new float[467]; b.T.Width = 1400; b.T.HudY = 900; b.StartStage(); b.EnterWorld(); int n0 = 0;
                for (int n = 0; n < 1200 && n0 < 110 + 14 * k; n++) { foreach (var h in b.Heroes) { h.MaxHp = 1e9; h.Hp = 8e8; h.Atk = 1; } if (b.Giant is { } gi) { gi.Hp = gi.MaxHp * (.95 - .1 * k); if (b.Heroes.Any(h => Math.Abs(h.X - gi.X) < 90)) n0++; } b.Tick(1 / 30.0); } new Renderer(b).Draw(new Canvas((IntPtr)(p + k * 1400 * 230), 1400, 230));
            }
            for (int i = 0; i < ws.Length; i++) { uint d = p[i], ia = 255 - (d >> 24); uint C(int sh, uint bg) => Math.Min(255, (d >> sh & 255) + bg * ia / 255) << sh; p[i] = 0xFF000000 | C(16, 22) | C(8, 18) | C(0, 34); }
        }
        SavePng(BitmapSource.Create(1400, 230 * 7, 96, 96, PixelFormats.Pbgra32, null, ws, 5600), Path.Combine(dir, "weltbosse.png")); if (dir.EndsWith("welt")) return 0;
        // Alle Boss-Fähigkeiten: Vorbereitung und Wirkung
        var bm = new uint[2000 * 230 * 17]; fixed (uint* p = bm)
        {
            var all = Data.Acts.SelectMany(x => new[] { x.MidBoss, x.Boss }).ToList(); var tmp = new uint[1000 * 230]; int q = 0;
            foreach (var d in all) foreach (var v in BossMoves.Of(d.Sprite))
                {
                    var b = new Game(Save.New(), 9 + q); b.S.BestStage = 90; b.S.Party = [0, 5, 2, 1]; b.S.Stage = b.S.MaxStage = Math.Max(0, Array.FindIndex(Data.Acts, x => x.Boss == d || x.MidBoss == d)) * 10 + 3; b.T.H = new float[330]; b.T.HudY = 900; b.StartStage(); b.TestBoss(d); var bs2 = b.Mobs[0]; bs2.MoveIdx = Array.IndexOf(BossMoves.Of(d.Sprite), v); int cx = q % 2 * 1000, cy = q / 2 * 230; q++; if (cy / 230 >= 17) break;
                    fixed (uint* tp = tmp) for (int k = 0; k < 2; k++)
                        {
                            for (int n = 0; n < 400; n++) { foreach (var h in b.Heroes) { h.MaxHp = h.Hp = 1e9; h.Atk = 1; } bs2.Hp = bs2.MaxHp * .6; bs2.Summoned = true; b.Tick(1 / 30.0); if (k == 0 ? bs2.Casting != null && bs2.CastLeft < .4 : b.MovesSeen.Count > 0) { if (k == 1) for (int z = 0; z < 8; z++) b.Tick(1 / 30.0); break; } }
                            Array.Clear(tmp); var c = new Canvas((IntPtr)tp, 1000, 230); new Renderer(b).Draw(c); int off = Math.Max(0, (int)(bs2.X * 3) - 330); for (int yy = 0; yy < 230; yy++) for (int xx = 0; xx < 495; xx++) if (xx + off < 1000) p[(cy + yy) * 2000 + cx + k * 500 + xx] = tmp[yy * 1000 + xx + off];
                        }
                }
            for (int i = 0; i < bm.Length; i++) { uint d = p[i], ia = 255 - (d >> 24); uint C(int sh, uint bg) => Math.Min(255, (d >> sh & 255) + bg * ia / 255) << sh; p[i] = 0xFF000000 | C(16, 22) | C(8, 18) | C(0, 34); }
        }
        SavePng(BitmapSource.Create(2000, 230 * 17, 96, 96, PixelFormats.Pbgra32, null, bm, 8000), Path.Combine(dir, "bosskampf.png")); if (dir.EndsWith("kampf")) return 0;
        // Leiste mit breiter und kompakter Spielpille
        var strip = new uint[2560 * 460]; fixed (uint* p = strip)
            for (int i = 0; i < 2; i++)
            {
                var d = new Game(Save.New(), 3); d.T.HudW = i == 0 ? 236 : 140; d.S.Gold = 12345; d.S.Stage = d.S.MaxStage = 13; d.S.Pets[i] = 1; d.S.Pet = i; d.StartStage(); for (int k = 0; k < 330; k++) d.Tick(1 / 30.0);
                var c = new Canvas((IntPtr)(p + i * 2560 * 230), 2560, 230); new Renderer(d).Draw(c);
            }
        SavePng(BitmapSource.Create(1000, 460, 96, 96, PixelFormats.Pbgra32, null, strip, 10240), Path.Combine(dir, "leiste.png"));
        { const int k = 4; int w = Chibi.W * k, h = Chibi.H * k; var walks = new uint[w * 8 * h * 11]; for (int c = 0; c < 11; c++) for (int f = 0; f < 8; f++) { var px = c < 9 ? Sprites.Hero(c, 8 + f).Hi(k)! : Sprites.Hero(c == 9 ? 0 : 1, 8 + f, 10).Hi(k)!; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) walks[(c * h + y) * w * 8 + f * w + x] = px[y * w + x] == 0 ? 0xFF39465A : px[y * w + x]; } SavePng(BitmapSource.Create(w * 8, h * 11, 96, 96, PixelFormats.Bgra32, null, walks, w * 32), Path.Combine(dir, "laufen.png")); }
        Gallery(dir); Bench();
        // Fenster mit fortgeschrittenem Spielstand
        var s = Save.New(); var g = new Game(s, 5) { Visual = false }; for (int i = 0; i < 30 * 3600; i++) { g.Tick(1 / 30.0); if (i % 9000 == 0) AutoSpend(g); } for (int i = 0; i < 24; i++) { var it = g.RollItem(s.MaxStage, 1, 0, i % 6); s.Bag.Add(it); }
        s.Pets = [3, 1, 5, 0, 2, 1]; g.ChoosePet(0); var panel = new Panel(null, g); panel.UpTest = new Updater(() => s.Set, () => { }, () => { }); panel.Select(s.Bag.OrderByDescending(b => b.Rarity).First());
        g.Event = null; g.Trigger(Road.Merchant); g.S.Gold = 9e5;
        for (int i = 0; i < Panel.Tabs.Length; i++) { panel.ShowTab(i); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, $"tab{i}.png")); }
        for (int i = 1; i < 5; i++) { panel.Sub(i % 4, i == 4 ? 1 : 0); panel.ShowTab(i == 4 ? 1 : 0); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, $"sub{i}.png")); }
        System.Windows.Controls.Button? Node(DependencyObject o, string n) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is System.Windows.Controls.Button b && System.Windows.Automation.AutomationProperties.GetName(b).StartsWith(n)) return b; if (Node(c, n) is { } f) return f; } return null; }
        // Menü merkt sich seine Stelle, auch über den Spielstand, und bleibt erreichbar
        { var two = new[] { new System.Drawing.Rectangle(0, 0, 2560, 1400), new System.Drawing.Rectangle(2560, 0, 2560, 1400) }; bool mk = Panel.Reachable(700, 200, 1440, two) && Panel.Reachable(3000, 100, 1440, two) && !Panel.Reachable(3000, 100, 1440, two[..1]) && !Panel.Reachable(700, 1390, 1440, two) && Panel.Reachable(-1100, 50, 1440, two) && !Panel.Reachable(-1400, 50, 1440, two);
          var mg = new Game(Save.New(), 3); var mp = new Panel(null, mg); mp.Hwnd = new System.Windows.Interop.WindowInteropHelper(mp).EnsureHandle(); Native.SetWindowPos(mp.Hwnd, IntPtr.Zero, 321, 87, 0, 0, Native.NOSIZE | Native.NOACTIVATE | 4); mp.Keep(); var kept = Save.FromJson(mg.S.ToJson())!.Set; mk &= kept.MenuX == 321 && kept.MenuY == 87; Console.WriteLine($"{(mk ? "OK    " : "FEHLER")} Menü merkt sich die Stelle ({kept.MenuX}, {kept.MenuY})"); }
        // Ziehen: Beutel → Platz, Platz → anderer Held, Platz → Beutel, falsche Waffe
        { var dg = new Game(Save.New(), 8); dg.S.Party = [0, 1]; dg.S.Bag.Clear(); var ring = dg.RollItem(5, 1, 0, 2); var wh2 = dg.S.Heroes; for (int t = 0; t < 4000 && ring.Slot != Slot.Ring; t++) ring = dg.RollItem(5, 1, 0, 2); Item bow = ring; for (int t = 0; t < 9000 && !(bow.Slot == Slot.Waffe && bow.Cls == 1); t++) bow = dg.RollItem(5, 1, 0, 2); dg.S.Bag.Add(ring); dg.S.Bag.Add(bow); var dp = new Panel(null, dg);
          FrameworkElement Lay() { var root = (FrameworkElement)dp.Content; root.Measure(new Size(dp.Width, dp.Height)); root.Arrange(new Rect(0, 0, dp.Width, dp.Height)); root.UpdateLayout(); return root; } void D(Item i, double x, double y, string? pic = null) { Lay(); dp.Grab(i); dp.MoveTo(new Point(x, y)); if (pic != null) { var root = Lay(); var b = new RenderTargetBitmap((int)dp.Width, (int)dp.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, pic)); } dp.Release(new Point(x, y)); Lay(); }
          dp.ShowTab(1); D(ring, 350, 640, "zieh.png"); bool z = wh2[0].Gear[(int)Slot.Ring] == ring && !dg.S.Bag.Contains(ring); D(bow, 350, 260); z &= wh2[0].Gear[0] != bow && dg.S.Bag.Contains(bow); D(ring, 380, 150); z &= wh2[1].Gear[(int)Slot.Ring] == ring && wh2[0].Gear[(int)Slot.Ring] == null; D(bow, 350, 640); z &= wh2[1].Gear[0] == bow; D(ring, 780, 500); z &= dg.S.Bag.Contains(ring) && wh2[1].Gear[(int)Slot.Ring] == null; D(ring, 1300, 600); z &= dg.S.Bag.Count(i => i == ring) == 1; Console.WriteLine($"{(z ? "OK    " : "FEHLER")} Teile ziehen: anlegen, weitergeben, ablegen"); }
        // Anfänger: jede rote Zahl ist erklärt und führt ans Ziel
        { Ui.ShiftFixed = false; var fg = new Game(Save.New(), 5); foreach (int c in new[] { 0, 1 }) { fg.S.Heroes[c].Level = 5; fg.S.Heroes[c].Tree[0] = 4 - c; } fg.S.Party = [0, 1]; var fp = new Panel(null, fg); void F(string n) { var root = (FrameworkElement)fp.Content; root.Measure(new Size(fp.Width, fp.Height)); root.Arrange(new Rect(0, 0, fp.Width, fp.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)fp.Width, (int)fp.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); }
          fp.ShowTab(4); F("ziele0.png"); fg.S.Kills = 25; fp.ShowTab(4); F("ziele1.png"); Node((DependencyObject)fp.Content, "Ziel: kill1")?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Console.WriteLine($"{(fg.S.Aims.Contains("kill1") ? "OK    " : "FEHLER")} Ziel per Klick abgeholt"); foreach (var x in fg.S.Bag) x.New = false; fg.S.Bag.Clear(); fg.S.Aims.UnionWith(["baum1"]); fp.ShowTab(0); F("tun0.png"); var go = Node((DependencyObject)fp.Content, "Tun: Waldläufer: 2 Punkte im Skillbaum"); bool there = go != null && Node((DependencyObject)fp.Content, "Tun: Ritter: 1 Punkt im Skillbaum") != null && Node((DependencyObject)fp.Content, "Helden")?.ToolTip is string tip && tip.Contains("Waldläufer: 2 Punkte"); go?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); F("tun1.png"); Node((DependencyObject)fp.Content, "Knoten 0:")?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); there &= fg.S.Heroes[1].Tree.Sum() == 4 && fg.S.Heroes[0].Tree.Sum() == 4; Console.WriteLine($"{(there ? "OK    " : "FEHLER")} Rote Zahl führt zum richtigen Helden");
          fg.S.Heroes[0].Level = fg.S.Heroes[1].Level = 4; fp.Sub(2, 0); fp.ShowTab(0); F("tun2.png"); }
        // Skillbaum für zwei Helden, einer gewählt über echte Klicks
        s.Heroes[2].Level = 40; s.Heroes[2].Tree = new int[Tree.Count]; panel.Sub(1, 0); void TreeShot(int cls, string n) { panel.PickTree(cls); panel.ShowTab(0); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); }
        Ui.ShiftFixed = false; TreeShot(2, "baum0.png"); foreach (int n in new[] { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 3, 4, 4, 4, 4, 4, 6, 8, 9, 9, 18, 18, 36 }) { Node((DependencyObject)panel.Content, $"Knoten {n}:")?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); TreeShot(2, "baum1.png"); } Console.WriteLine($"{(s.Heroes[2].Tree.Sum() == 23 ? "OK    " : "FEHLER")} Skillbaum per Klick: {s.Heroes[2].Tree.Sum()} Punkte gelernt"); var keepTree = s.Heroes[2].Tree; s.Heroes[2].Tree = new int[Tree.Count]; TreeShot(2, "baum3.png"); Ui.ShiftFixed = true; Node((DependencyObject)panel.Content, "Knoten 0:")?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Ui.ShiftFixed = false; Console.WriteLine($"{(s.Heroes[2].Tree[0] == 5 && s.Heroes[2].Tree.Sum() == 5 ? "OK    " : "FEHLER")} Umschalt+Klick lernt alle Ränge: {s.Heroes[2].Tree.Sum()}"); s.Heroes[2].Tree = keepTree; s.Heroes[0].Level = 300; Tree.Auto(s.Heroes[0], 0, true); TreeShot(0, "baum2.png"); panel.Sub(0, 0); s.Heroes[0].Level = 45; s.Heroes[0].Tree = new int[Tree.Count];
        void StarShot(string n) { panel.ShowTab(11); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); }
        s.Stars = new int[Stars.Count]; foreach (int n in new[] { 0, 0, 0, 1, 1, 2, 27, 28 }) { panel.ShowTab(11); StarShot("sterne0.png"); Node((DependencyObject)panel.Content, $"Stern {n}:")?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); } StarShot("sterne0.png"); Console.WriteLine($"{(s.Stars.Sum() == 8 ? "OK    " : "FEHLER")} Sterne per Klick: {s.Stars.Sum()}"); int keep = s.BestStage; s.BestStage = 150; Stars.Auto(s); StarShot("sterne1.png"); var tb = Node((DependencyObject)panel.Content, "Stern 0:")!; Console.WriteLine($"{(tb.ToolTip is System.Windows.Controls.ToolTip { Content: System.Windows.Controls.StackPanel { Children.Count: >= 4 } } ? "OK    " : "FEHLER")} Erklärung am Stern"); if (tb.ToolTip is System.Windows.Controls.ToolTip tt) { var tc = (FrameworkElement)tt.Content; tt.Content = null; var bo = new System.Windows.Controls.Border { Child = tc, Padding = new Thickness(11, 7, 11, 7), Background = new SolidColorBrush(Color.FromRgb(23, 19, 31)) }; bo.Measure(new Size(400, 400)); bo.Arrange(new Rect(bo.DesiredSize)); var hb = new RenderTargetBitmap((int)bo.DesiredSize.Width, (int)bo.DesiredSize.Height, 96, 96, PixelFormats.Pbgra32); hb.Render(bo); SavePng(hb, Path.Combine(dir, "hinweis.png")); } void Flip(string n) => Node((DependencyObject)panel.Content, n)?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Flip("Weiterblättern"); StarShot("sterne2.png"); Flip("Hoher Himmel"); StarShot("sterne3.png"); Console.WriteLine($"{(Node((DependencyObject)panel.Content, "Stern 108:") != null && Node((DependencyObject)panel.Content, "Stern 0:") == null ? "OK    " : "FEHLER")} Blättern"); Flip("Unterer Himmel"); s.Stars = new int[Stars.Count]; s.BestStage = keep;
        void HeroShot(int cls, int sub, string n) { panel.PickTree(cls); panel.Sub(sub, 0); panel.ShowTab(0); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); }
        HeroShot(2, 4, "weg0.png"); s.Heroes[0].Level = 55; HeroShot(0, 4, "weg1.png"); Node((DependencyObject)panel.Content, "Weg: Paladin")?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Console.WriteLine($"{(s.Heroes[0].Path == 1 ? "OK    " : "FEHLER")} Weg per Klick gewählt"); HeroShot(0, 4, "weg2.png"); for (int i = 1; i < 9; i++) { s.Heroes[i].Path = 1 + i % 2; } HeroShot(3, 0, "weg3.png"); foreach (var x in s.Heroes) x.Path = 0; s.Heroes[0].Level = 45; panel.PickTree(0); panel.Sub(0, 0);
        // Ausrüstung: getragenes Teil, fremde Waffe, einzelner Platz und ein echter Klick auf „Anlegen“
        void Shot(string n) { panel.ShowTab(1); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); }
        System.Windows.Controls.Button? Find(DependencyObject o, string n) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is System.Windows.Controls.Button b && (b.Content as string ?? "").StartsWith(n)) return b; if (Find(c, n) is { } f) return f; } return null; }
        void Click(string n) { var b = Find((DependencyObject)panel.Content, n); Console.WriteLine(b == null ? $"FEHLER: Knopf „{n}“ fehlt" : $"Knopf „{n}“ gefunden"); b?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); }
        foreach (var x in s.Bag.Take(s.Bag.Count - 9)) x.New = false; var h0 = s.Heroes[s.Party[0]]; panel.Sub(0, 0); panel.Pick(h0, Slot.Helm); Shot("aus1.png"); var am = s.Bag.Where(b => b.Slot == Slot.Amulett).MaxBy(b => b.Rarity)!; panel.Pick(h0, null); panel.Select(am); Shot("aus0.png"); var tipTile = Node((DependencyObject)panel.Content, Data.ItemName(s.Bag.First(b => b.Slot != Slot.Waffe && h0.Gear[(int)b.Slot] != null))); bool tipOk = tipTile?.ToolTip is System.Windows.Controls.ToolTip { Content: System.Windows.Controls.Border }; Console.WriteLine($"{(tipOk ? "OK    " : "FEHLER")} Vergleich beim Drüberfahren"); if (tipOk) { var ct = (System.Windows.Controls.ToolTip)tipTile!.ToolTip; var cb = (FrameworkElement)ct.Content; ct.Content = null; System.Windows.Documents.TextElement.SetFontFamily(cb, panel.FontFamily); cb.Measure(new Size(600, 900)); cb.Arrange(new Rect(cb.DesiredSize)); var cr = new RenderTargetBitmap((int)cb.DesiredSize.Width, (int)cb.DesiredSize.Height, 96, 96, PixelFormats.Pbgra32); cr.Render(cb); SavePng(cr, Path.Combine(dir, "vergleich.png")); } Click("Anlegen"); Shot("aus2.png"); Console.WriteLine($"{(h0.Gear[(int)Slot.Amulett] == am && !s.Bag.Contains(am) ? "OK    " : "FEHLER")} Klick auf Anlegen");
        if (s.Bag.FirstOrDefault(b => b.Slot == Slot.Waffe && b.Cls != h0.Cls) is { } fw) { panel.Pick(h0, Slot.Waffe); panel.Select(fw); Shot("aus3.png"); } panel.Pick(h0, null); Shot("aus4.png");
        panel.ShowTab(10); void OptShot(string n) { var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); if (panel.Bottom()) root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); } OptShot("neuanfang.png"); int best0 = s.BestStage; Click("Neu anfangen"); OptShot("neuanfang.png"); bool ask = Find((DependencyObject)panel.Content, "Ja, neu anfangen") != null; Click("Abbrechen"); OptShot("neuanfang0.png"); Console.WriteLine($"{(ask && g.S.BestStage == best0 && Find((DependencyObject)panel.Content, "Ja, neu anfangen") == null ? "OK    " : "FEHLER")} Neuanfang fragt erst nach");
        // Effekte: Zerlegen, Verschmelzen, Schmieden als Standbilder, ausgelöst über echte Klicks
        { var eg = new Game(Save.New(), 12) { Visual = false }; eg.S.BestStage = eg.S.MaxStage = eg.S.Stage = 34; eg.S.Party = [0, 1, 2, 3]; int[] lv = [62, 48, 27, 9]; for (int i = 0; i < 4; i++) eg.S.Heroes[i].Level = lv[i]; for (int i = 0; i < 40; i++) eg.S.Bag.Add(eg.RollItem(34, 1, 0, i % 4)); eg.S.Gold = 1e9; for (int i = 0; i < 9; i++) eg.S.Mats[i] = 500; eg.S.ForgeRank = 12; eg.StartStage(); var ep = new Panel(null, eg);
          FrameworkElement EL() { var root = (FrameworkElement)ep.Content; root.Measure(new Size(ep.Width, ep.Height)); root.Arrange(new Rect(0, 0, ep.Width, ep.Height)); root.UpdateLayout(); return root; } void ES(string n, params double[] at) { for (int i = 0; i < at.Length; i++) { ep.Show_.At(at[i]); var root = EL(); var b = new RenderTargetBitmap((int)ep.Width, (int)ep.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, $"{n}{i}.png")); } }
          bool Hit(string n) { EL(); var b = Node((DependencyObject)ep.Content, n) ?? Find2((DependencyObject)ep.Content, n); b?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); return b != null; } System.Windows.Controls.Button? Find2(DependencyObject o, string n) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is System.Windows.Controls.Button b && b.Content as string == n) return b; if (Find2(c, n) is { } f) return f; } return null; }
          ep.ShowTab(1); double d0 = eg.S.Dust; int m0 = eg.S.Mats.Sum(), rare = eg.S.Bag.Count(x => x.Rarity == 2); double want = eg.S.Bag.Where(x => x.Rarity <= 2).Sum(x => x.Dust); bool ek = Hit("Bis Seltene zerlegen") && Math.Abs(eg.S.Dust - d0 - want) < .5 && eg.S.Mats.Sum() == m0 + rare && ep.Show_.Busy; ES("zerlegen", .3, .75, 1.35, 2.9);
          for (int i = 0; i < 27; i++) eg.S.Bag.Add(eg.RollItem(34, 1, 0, i % 3)); int cnt = eg.S.Bag.Count; ep.ShowTab(1); ek &= Hit("Je 3 verschmelzen") && eg.S.Bag.Count < cnt && eg.Forged.Count > 0 && eg.Forged.All(eg.S.Bag.Contains); ES("schmelzen", .6, 1.05, 1.5, 2.6); ep.ShowTab(12); ek &= Hit("Seltenheit: Legendär") | Hit("Seltenheit: Episch") && Hit("Schmieden") && ep.Show_.Busy; ES("hammer", .2, .42, .8, 1.12, 2.4); ep.Show_.Stop(); ep.ShowTab(0); ES("level", 0); eg.Today = () => (3, 2); for (int i = 0; i < 40; i++) eg.Tick(1 / 30.0); eg.S.WorldHp = .62; eg.S.WorldPaid = 1; eg.S.WorldTries = 3; eg.S.Relics = [0, 2, 1, 0, 0, 3, 0]; ep.ShowTab(13); ES("weltseite", 0); Console.WriteLine($"{(ek ? "OK    " : "FEHLER")} Zerlegen, Verschmelzen und Schmieden mit Effekt"); }
        // Weltboss: die rote Zahl steht am Reiter und geht weg, sobald man ihn angesehen hat. Edelstein per Klick in ein Teil
        { var ng = new Game(Save.New(), 12) { Visual = false }; ng.S.BestStage = ng.S.MaxStage = ng.S.Stage = 34; ng.S.Set.AutoGem = false; ng.StartStage(); ng.Today = () => (3, 2); for (int i = 0; i < 40; i++) ng.Tick(1 / 30.0); var np = new Panel(null, ng); void NS(string n) { var root = (FrameworkElement)np.Content; root.Measure(new Size(np.Width, np.Height)); root.Arrange(new Rect(0, 0, np.Width, np.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)np.Width, (int)np.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); } string Hint() => Node((DependencyObject)np.Content, "Abenteuer")?.ToolTip as string ?? "";
          np.ShowTab(2); NS("rot0.png"); bool no = Hint().Contains("Weltboss"); np.ShowTab(13); NS("rot1.png"); np.ShowTab(2); NS("rot2.png"); no &= !Hint().Contains("Weltboss"); ng.Today = () => (4, 3); for (int i = 0; i < 40; i++) ng.Tick(1 / 30.0); np.ShowTab(2); NS("rot2.png"); no &= Hint().Contains("Weltboss"); np.ShowTab(13); np.ShowTab(2); NS("rot2.png"); Console.WriteLine($"{(no ? "OK    " : "FEHLER")} Rote Zahl beim Weltboss verschwindet nach dem Ansehen");
          void NK(string n) => Node((DependencyObject)np.Content, n)?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); ng.S.Bag.Clear(); for (int i = 0; i < 40; i++) ng.S.Bag.Add(ng.RollItem(34, 1, 0, i % 4)); var gi = ng.RollItem(34, 1, 0, 4); gi.Rarity = 4; gi.Slot = Slot.Helm; ng.S.Heroes[0].Gear[(int)Slot.Helm] = gi; foreach (var (k, c) in new[] { (3, 2), (102, 1), (201, 4), (404, 1) }) ng.S.Gems[k] = c; np.Select(gi); np.Sub(0, 2); np.ShowTab(1); NS("stein0.png"); NK("Stein: Rubin 3"); NS("stein1.png"); NK("Stein: Saphir 4"); NS("stein1.png"); bool go2 = gi.Gems.SequenceEqual([3, 404]); NK("Fassung 2"); NS("stein1.png"); go2 &= gi.Gems.Count == 1 && ng.S.Gems[404] == 1; NK("Stein: Saphir 4"); np.Sub(0, 0); np.ShowTab(1); NS("stein2.png"); np.Sub(0, 1); np.ShowTab(1); NS("stein3.png"); Console.WriteLine($"{(go2 ? "OK    " : "FEHLER")} Edelstein per Klick in ein Teil"); }
        // Schmieden per Klick
        { s.Gold = 1e8; for (int i = 0; i < 9; i++) s.Mats[i] = 40 + i * 13; s.ForgeRank = 5; s.ForgeXp = 120; panel.ForgeMode(0); void FS(string n) { panel.ShowTab(12); var root = (FrameworkElement)panel.Content; root.Measure(new Size(panel.Width, panel.Height)); root.Arrange(new Rect(0, 0, panel.Width, panel.Height)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)panel.Width, (int)panel.Height, 96, 96, PixelFormats.Pbgra32); b.Render(root); SavePng(b, Path.Combine(dir, n)); } void K(string n) { Node((DependencyObject)panel.Content, n)?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); FS("schmiede1.png"); }
          FS("schmiede0.png"); K("Platz: Helm"); K("Wunsch: Rüstung"); K("Seltenheit: Episch"); FS("schmiede0.png"); long cr = s.Crafted; K("Schmieden"); bool f1 = s.Crafted == cr + 1 && s.Bag[^1] is { Slot: Slot.Helm, Rarity: 3 } nb && nb.Affixes[0].Stat == Stat.Def; var last = s.Bag[^1]; K("Geschmiedetes anlegen"); f1 &= s.Heroes.Any(h => h.Gear.Contains(last)); last.Level = 2; panel.ForgeMode(1); FS("schmiede2.png"); K("Auffrischen: Helm"); FS("schmiede2.png"); K("Jetzt auffrischen"); f1 &= last.Level == s.MaxStage; Console.WriteLine($"{(f1 ? "OK    " : "FEHLER")} Schmieden und Auffrischen per Klick"); }
        // Echtes Fenster außerhalb des Bildschirms: Animationen und Seitenwechsel
        panel.ShowActivated = false; panel.WindowStartupLocation = WindowStartupLocation.Manual; panel.Left = -9000; panel.Top = 0; panel.ShowTab(0); panel.Show(); var times = new System.Collections.Generic.List<(double, int)>(); var app = System.Windows.Application.Current.Dispatcher;
        for (int i = 0; i < 56; i++) { if (i % 4 == 0) panel.ShowTab(i / 4); var w = System.Diagnostics.Stopwatch.StartNew(); g.Tick(1 / 30.0); panel.Live(.15); app.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); times.Add((w.Elapsed.TotalMilliseconds, i)); }
        Console.WriteLine($"Menü live: 14 Seiten, 56 Animationsschritte, Median {times.Select(x => x.Item1).Order().ElementAt(22):0} ms, langsamste: {string.Join(", ", times.OrderDescending().Take(6).Select(x => $"{x.Item1:0} ms (Seite {x.Item2 / 4}, Schritt {x.Item2 % 4})"))}");
        return 0;
    }
    /// <summary>Zeichenzeit je Bild mit voller Gruppe, einschließlich der teuersten Einzelbilder beim ersten Auftauchen</summary>
    static unsafe void Bench()
    {
        var g = new Game(Save.New(), 5); g.S.BestStage = 90; g.S.Party = [0, 5, 6, 3, 8]; g.S.Stage = g.S.MaxStage = 63; g.StartStage(); var px = new uint[2560 * 230]; var t = new System.Collections.Generic.List<double>();
        fixed (uint* p = px) { var c = new Canvas((IntPtr)p, 2560, 230); var r = new Renderer(g); for (int i = 0; i < 1500; i++) { g.Tick(1 / 30.0); var w = System.Diagnostics.Stopwatch.StartNew(); c.Clear(); r.Draw(c); t.Add(w.Elapsed.TotalMilliseconds); } }
        t.Sort(); Console.WriteLine($"Zeichnen: Median {t[750]:0.00} ms, 95 % {t[1425]:0.00} ms, langsamstes {t[^1]:0.0} ms, über 15 ms: {t.Count(x => x > 15)} von 1500");
    }
    /// <summary>Effekte in vier Zeitpunkten und Kampfszenen aller Akte, über dunklem Grund zusammengesetzt wie auf dem Desktop.</summary>
    static unsafe void Gallery(string dir)
    {
        static void Compose(uint* p, int n) { for (int i = 0; i < n; i++) { uint d = p[i], ia = 255 - (d >> 24); uint C(int sh, uint bg) => Math.Min(255, (d >> sh & 255) + bg * ia / 255) << sh; p[i] = 0xFF000000 | C(16, 22) | C(8, 18) | C(0, 34); } }
        const int W = 1600, RH = 170; var kinds = Enum.GetValues<Vfx>(); var px = new uint[W * RH * 7];
        fixed (uint* p = px)
        {
            var c = new Canvas((IntPtr)p, W, RH * 7); var flat = new Terrain();
            for (int i = 0; i < kinds.Length; i++) for (int k = 0; k < 4; k++)
                {
                    var (col, size) = kinds[i] switch { Vfx.Slash => (0xFFCDD5E2u, 12f), Vfx.Impact => (0xFFFFD75Eu, 10f), Vfx.Ring => (0xFF6FA8F0u, 28f), Vfx.Explosion => (0xFFF08A3Cu, 22f), Vfx.Ice => (0xFF4FA4F7u, 28f), Vfx.Bolt => (0xFF7DE8F2u, 4f), Vfx.Pillar => (0xFFFFE27Au, 8f), Vfx.Arrows => (0xFF7ED957u, 26f), Vfx.Crack => (0xFFF0A050u, 28f), Vfx.Whirl => (0xFFF08A3Cu, 24f), Vfx.Aura => (0xFF7ED957u, 11f), _ => (0xFFFF6A70u, 7f) };
                    int x = i % 2 * 800 + 100 + k * 195, y = i / 2 * RH + (kinds[i] is Vfx.Slash or Vfx.Impact or Vfx.Explosion or Vfx.Bolt or Vfx.Whirl or Vfx.Claw or Vfx.Ring ? 95 : 150);
                    Effects.Draw(c, new Effect { Kind = kinds[i], X = 100, X2 = 140, Y2 = 4, Color = col, Size = size, Max = 1, Life = 1 - new[] { .12, .32, .55, .8 }[k], Seed = 7 }, flat, x, y, 3);
                }
            Compose(p, px.Length);
        }
        SavePng(BitmapSource.Create(W, RH * 7, 96, 96, PixelFormats.Pbgra32, null, px, W * 4), Path.Combine(dir, "effekte.png"));
        var sc = new uint[2560 * 230 * 11];
        fixed (uint* p = sc)
        {
            for (int a = 0; a < 11; a++)
            {
                var g = new Game(Save.New(), 11 + a); g.S.BestStage = 90; g.S.Party = a % 3 == 0 ? [0, 5, 2, 1] : a % 3 == 1 ? [0, 4, 7, 3] : [8, 5, 6, 1]; g.S.Pets[a % 6] = 1; g.S.Pet = a % 6; g.S.Stage = g.S.MaxStage = a * 10 + 3; if (a == 8) g.S.Stage = 79; g.S.Keys = 3; g.S.Dungeon = [9, 9, 9, 9, 9, 9];
                foreach (var h in g.S.Heroes) { h.Level = 48; h.Skills = [9, 9, 9, 9]; h.Gear[0] = g.RollItem(26, 1, 0, 3); h.Gear[0]!.Slot = Slot.Waffe; h.Gear[0]!.Cls = h.Cls; }
                g.T.Drop = new float[g.T.H.Length]; foreach (var (l, r) in new[] { (12, 90), (94, 109), (112, 146), (149, 178), (182, 211), (214, 248), (252, 285), (288, 300), (303, 373), (377, 556), (559, 635), (639, 741), (745, 760) })
                    for (int x = l; x < Math.Min(853, r + 4); x++) { g.T.H[x] = 16; double d = Math.Min(x + .5 - l, r - x - .5), q = 7.3 - Math.Clamp(d, 0, 7.3); g.T.Drop[x] = x >= r ? float.NaN : (float)(3 * (7.3 - Math.Sqrt(Math.Max(0, 53.3 - q * q)))); }
                g.StartStage();
                if (a >= 9) { g.S.Gold = 691000; g.S.HoldClears = 3; } if (a >= 9) g.Enter(a == 9 ? 1 : 3, 1); if (a == 8) { g.Encounter = g.Encounters - 1; g.Lead = 420; foreach (var h in g.Heroes) h.X = 400; } int more = -1; for (int k = 0; k < 3000 && more != 0; k++) { g.Tick(1 / 30.0); if (more > 0) more--; else if (more < 0 && g.Phase == Phase.Fight && g.PhaseT > 1.4 && g.Vfxs.Count > 4) more = 4; }
                float fx = g.Heroes[0].X * 3; int off = Math.Clamp((int)fx - 700, 0, 2560 - 1500); var tmp = new uint[2560 * 230]; fixed (uint* q = tmp) { new Renderer(g).Draw(new Canvas((IntPtr)q, 2560, 230)); Compose(q, tmp.Length); for (int y = 0; y < 230; y++) new Span<uint>(q + y * 2560 + off, 1500).CopyTo(new Span<uint>(p + (a * 230 + y) * 2560, 1500)); }
            }
        }
        SavePng(BitmapSource.Create(1500, 2530, 96, 96, PixelFormats.Pbgra32, null, sc, 10240), Path.Combine(dir, "szenen.png"));
    }
    /// <summary>Einzelne Figuren und Landschaften als PNG, für Menü-Entwürfe</summary>
    public static int Export(string dir)
    {
        Directory.CreateDirectory(dir); void P(string n, Sprite s, int k = 1) => SavePng(BitmapSource.Create(s.W * k, s.H * k, 96, 96, PixelFormats.Bgra32, null, s.Hi(k)!, s.W * k * 4), Path.Combine(dir, n + ".png"));
        for (int i = 0; i < 9; i++) { P($"held{i}", Sprites.Hero(i, 0, 0, 2)); P($"kopf{i}", Sprites.Crop($"b{i}.0", Sprites.Hero(i, 0, 0), Chibi.Ox + 1, i switch { 2 => 8, 3 or 7 or 8 => 10, _ => 11 }, 17, 15)); }
        foreach (var m in new[] { "haendler", "schmied", "schrein", "kobold" }) P(m, Sprites.Mob(m, m == "schrein" ? 275 : 95, .5, .42, 0)); foreach (var q in Data.Pets) P("tier_" + q.Sprite, Sprites.Mob(q.Sprite, q.Hue, q.Sat, q.Light, 0));
        foreach (var q in new[] { "chest", "coin", "key", "dust", "sack" }) P(q, Sprites.Misc(q)); for (int i = 0; i < 15; i++) P($"icon{i}", Sprites.Icon(i, 2, i % 3, i % 5)); for (int i = 0; i < 6; i++) P($"gem{i}", Sprites.GemIcon(i));
        void V(string n, int w, int h, int act, DungeonDef? d, double g) => SavePng(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, Landscape.Vista(w, h, act, d, 7, g), w * 4), Path.Combine(dir, n + ".png")); for (int a = 0; a < 8; a++) V($"land{a}", 420, 150, a, null, .2); V("lager", 420, 236, 0, null, .3); V("lager2", 420, 236, 2, null, .3); V("dungeon", 420, 150, 0, Data.Dungeons[0], .2); return 0;
    }
    static void SavePng(BitmapSource b, string f) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var s = File.Create(f); e.Save(s); }
}
static class Tune
{
    static double E(string n, double d) => double.TryParse(Environment.GetEnvironmentVariable(n), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : d;
    public static readonly double Mob = E("TD_MOB", 1.036), Xp = E("TD_XP", 1.16), Need = E("TD_NEED", 6), Hp = E("TD_HP", 80), Atk = E("TD_ATK", 7), Late = E("TD_LATE", 1.07), Mid = E("TD_MID", 6), Goblin = E("TD_GOB", 17), World = E("TD_WORLD", 4);
}
