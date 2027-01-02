using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

enum Sfx { Level, Chest, Rare, Boss, Wipe, Focus, Pet, Roar, Unlock }
enum Phase { Walk, Fight, Portal, Dead }

sealed class Unit
{
    public static readonly string[] AffixNames = ["FLINK", "GEPANZERT", "VAMPIR", "EXPLOSIV", "DORNIG"]; public static readonly uint[] AffixColors = [0xFF7DE8F2, 0xFFB8C4D8, 0xFFFF5A70, 0xFFFF9A40, 0xFF9CE060];
    public int Affix = -1; public bool Summoned, Raging, Goblin, Struck;
    public bool Giant, Limb; public bool Hero, Boss, Elite, Ghost; public int Cls; public HeroSave? Save; public MonsterDef? Mob; public HeroStats St = new(); public string Name = "";
    public float X, Y, Vy; public double Hp, MaxHp, Atk, Def, Cd, Speed = 1; public float Range = 14;
    public double[] SkillCd = new double[4]; public double Stun, Poison, PoisonLeft, Flash, Swing, Spawn, Walk, Dying, Fell, Rush; public bool Moving, Fast, Fly; public float OldX = float.NaN, OldY; public double OldWalk;
    public float Near = -99; public int Act = -1; public double ActT, ActMax = 1; public float ActX; public double Big, Veil; public MoveDef? Casting; public double CastLeft, CastMax, NextMove = 3.5, Shield, ShieldMax, ShieldLeft; public int MoveIdx; public List<Unit> Targets = [];   // Boss-Fähigkeiten
    public Hold Hold; public double HoldFree, Burn, BurnLeft, Mark, Ward, WardMax, WardLeft; public Unit? BurnBy; public uint BurnColor;   // Zustände der Helden
    public bool Alive => Hp > 0 && Dying <= 0;
    /// <summary>Schlagbewegung, reine Anzeige: ein laufender Schlag wird erst zu Ende gezeigt, statt bei jeder Fähigkeit neu anzusetzen</summary>
    public void Lash(double time = .46) { if (Swing > SwingMax * .3) return; Swing = SwingMax = time; }
    /// <summary>Wie viel Leben (Anteil) Lebensraub gerade noch zurückholen darf. Füllt sich je Sekunde um LeechRate wieder auf.</summary>
    public double Thirst;
    public double SwingMax = .46; public double SwingAt => Swing > 0 ? 1 - Swing / SwingMax : 1; public double Lunge => Swing > 0 ? Math.Sin(Math.Pow(SwingAt, .6) * Math.PI) * 4 : 0;
    public Unit? PoisonBy;
    /// <summary>So lange macht der Gegner weniger Schaden, und wie weit ihn Treffer gerade weggestoßen haben. Er rutscht von selbst zurück.</summary>
    public double Weak, Chill, Pact, Cap, Taint = 1; public float Kick; public void Push(float by) { float k = Math.Clamp(Kick + by, -5, 5); X += k - Kick; Kick = k; }
    /// <summary>Gift (0-8) und Brand (9-17) je Heldenklasse, damit sich die Helden nicht gegenseitig die Wirkung löschen: Schaden je Sekunde und Restzeit</summary>
    readonly double[,] _dot = new double[18, 2]; void Dot(int c, double dps, double left) { _dot[c, 0] = _dot[c, 1] > 0 ? Math.Max(_dot[c, 0], dps) : dps; _dot[c, 1] = left; }
    public void Venom(Unit by, double dps, double left) { Poison = dps; PoisonLeft = Math.Max(PoisonLeft, left); PoisonBy = by; Dot(by.Cls, dps, left); }
    public void Sear(Unit by, double dps, double left, uint col) { Burn = dps; BurnLeft = Math.Max(BurnLeft, left); BurnBy = by; BurnColor = col; Dot(by.Cls + 9, dps, left); }
    /// <summary>Brand aus einem Rubin in der Waffe. Ein stärkerer Brand desselben Helden bleibt.</summary>
    public void Kindle(Unit by, double dps, double left, uint col) { if (_dot[by.Cls + 9, 1] <= 0 || _dot[by.Cls + 9, 0] <= dps) Sear(by, dps, left, col); }
    public void Suffer(int from, double dt, double[]? by = null) { for (int c = from; c < from + 9; c++) if (_dot[c, 1] > 0) { _dot[c, 1] -= dt; double d = _dot[c, 0] * dt * Taint; Hp -= d; if (by != null) by[c - from] += d; } }
}
sealed class Shot { public float X, Y, OldX = float.NaN, OldY; public Unit Target = null!, From = null!; public double Dmg; public bool Crit; public uint Color; public bool Arrow; }
enum Vfx { Slash, Impact, Ring, Explosion, Ice, Bolt, Pillar, Arrows, Crack, Whirl, Aura, Claw, Breath, Beam, Meteor, Wolf, Dial, Moon, Dome, Skull, Spear, Bomb, Thorn, Cross, Fireball, Fan, Gear, Leaf }
sealed class Effect { public Vfx Kind; public float X, Y, X2, Y2, Size = 20; public double Life, Max; public uint Color; public int Seed, Dir = 1; public double T => 1 - Life / Max; }
sealed class Particle { public bool Coin, Lit; public float X, Y, Vx, Vy, G = 90; public double Life, Max; public uint Color; public int Size = 1; }
sealed class Floater { public float X, Y; public string Text = ""; public uint Color; public double Life = 1; public int Size = 1; public Unit? On; public double Sum; }
sealed class Drop { public float X, Y, Vy; public Item? Item; public bool Chest; public bool Kept; public double Fly; public float FromX, FromY; public int Mat = -1; public double Life; public int Quality; }

enum Room { Kampf, Elite, Schatz, Schrein, Falle, Quelle, Boss }
/// <summary>Ein laufender Dungeon- oder Turmbesuch</summary>
sealed class Run
{
    public int Id, Level, Floor = 1, Floors; public Room[] Rooms = []; public double Atk = 1, Def = 1, Speed = 1, Loot = 1; public int Blessings, Kills; public bool Tower => Id == Data.Tower;
    public Titan? World; public Rule? Trial; public Law Law = Law.None; public List<HeroSave>? Team; public DungeonDef Def_ => World?.Place ?? (Trial is { } q ? _def ??= new(q.Name, "", "", 0, q.Theme, q.Color) : Data.Dungeons[Id]); DungeonDef? _def; public int MobStage => World != null ? Level : Trial != null ? Level + Floor - 1 : Tower ? Floor * 2 + 4 : StageOf(Id, Level) + (Floor - 1); public static int StageOf(int id, int level) => Data.Dungeons[id].Unlock + (level - 1) * 4;
}
sealed partial class Game
{
    public Save S; public Terrain T = new(); public readonly SystemPulse Pulse = new();
    public Phase Phase = Phase.Walk; public double PhaseT; public double Time;
    public List<Unit> Heroes = new(), Mobs = new(); public List<Shot> Shots = new(); public List<Particle> Fx = new(); public List<Effect> Vfxs = new(); public double HudPulse; public List<Floater> Texts = new(); public List<Drop> Drops = new();
    /// <summary>Abstand der Helden beim Laufen in Kunst-Pixeln</summary>
    const int Gap = 17;
    public float Lead = 10; public int Encounter; public Run? Run; public int Encounters => Run?.World != null ? 1 : Run?.Trial != null ? 3 : Run?.Tower == true ? 4 : 7; public int Lvl => Run?.MobStage ?? S.Stage; public int Act => Run != null ? Run.Tower ? Run.Floor / 5 % 8 : Run.Def_.Theme : S.Stage % Data.StagesPerDiff / Data.StagesPerAct; double _pause, _lastDun; double _fightT; int _wipes;
    public double BuffAtk, BuffDef, BuffSpeed, BuffAtkV, BuffDefV, BuffSpeedV, Shake;
    public Unit? Pet; public event Action<Sfx>? Sound; public int Rev; public event Action<string, uint>? Toast; readonly Random R; public bool Visual = true;
    double _goldAcc, _xpAcc, _rateT, _pulseT;

    public Game(Save s, int? seed = null) { S = s; if (s.KeyEscrow > 0) { s.Keys += s.KeyEscrow; s.KeyEscrow = 0; } R = seed is { } x ? new Random(x) : new Random(); StartStage(); }
    public void Changed() { Rev++; foreach (var h in Heroes) Recalc(h); }
    void Play(Sfx s) { if (Visual || s == Sfx.Focus) Sound?.Invoke(s); }
    void Say(string m, uint c) { if (Visual) Toast?.Invoke(m, c); }

    void Recalc(Unit h)
    {
        double f = h.MaxHp > 0 ? h.Hp / h.MaxHp : 1; h.St = HeroStats.Of(S, h.Save!); h.MaxHp = h.St.Hp; h.Hp = h.MaxHp * f; h.Atk = h.St.Atk; h.Def = h.St.Def;
    }
    public void StartStage()
    {
        var hpOf = Run is { Floor: > 1 } ? Heroes.ToDictionary(h => h.Cls, h => Math.Max(.35, h.Hp / h.MaxHp)) : null;
        Heroes.Clear(); Mobs.Clear(); Shots.Clear(); Entrance = null; ClearTree(); CountStage(); _revived = false; S.MaxStage = Math.Max(S.MaxStage, S.Stage); S.BestStage = Math.Max(S.BestStage, S.MaxStage);
        S.Party = S.Party.Where(c => Data.Classes[c].UnlockStage <= S.BestStage).Distinct().Take(Data.PartySlots(S.BestStage)).ToList();
        foreach (int c in Bench.OrderBy(c => TripOf(c) != null).ToList()) if (S.Party.Count < Data.PartySlots(S.BestStage)) S.Party.Add(c); S.Trips.RemoveAll(t => S.Party.Contains(t.Cls) && !Back(t));   // wer gebraucht wird, kommt sofort heim
        Lead = 16; int i = 0;
        foreach (var sv in Run?.Team ?? S.Party.Select(c => S.Heroes[c]).ToList())
        {
            int c = sv.Cls; var h = new Unit { Hero = true, Cls = c, Save = sv, Range = Data.Classes[c].Range, X = Lead, Name = Data.Classes[c].Name, Spawn = .4 + i * .15 };
            Recalc(h); h.Hp = h.MaxHp * (hpOf != null && hpOf.TryGetValue(c, out double hf) ? hf : 1); h.Y = T.At(h.X); Heroes.Add(h); i++;
        }
        Pet = null; SyncPet(); Encounter = 0; Phase = Phase.Walk; PhaseT = 0; BuffAtk = BuffDef = BuffSpeed = TeamSlow = 0; _starRevived = _phoenix = _watched = _cheer = false; ResetEvents(); TellBonds(); Rev++; if (Run == null) _ahead = Sprint(Strength.Of(S), Strength.Need(S.Stage)); StartRoll();
    }
    void SyncPet() { if (S.Pet < 0) Pet = null; else if (Pet?.Cls != S.Pet) { float x = Heroes[^1].X - 18; Pet = new Unit { Hero = true, Cls = S.Pet, X = x, Y = T.At(x) }; } }
    public void ChoosePet(int p) { if (p >= 0 && S.Pets[p] == 0) return; S.Pet = p; SyncPet(); Changed(); }
    void FindPet(float x, float y)
    {
        int p = R.Next(Data.Pets.Length); if (S.Pets[p] >= Data.MaxPetLevel) return; S.Pets[p]++; bool first = S.Pets[p] == 1;
        if (first) Unlock("tier:" + p); else Say($"{Data.Pets[p].Name} ist jetzt Stufe {S.Pets[p]}", 0xFFF58AC4); Burst(x, y + 8, 0xFFF58AC4, 24); Play(Sfx.Pet); if (S.Pet < 0) ChoosePet(p); else Changed();
    }
    public void GoTo(int stage) { EndRun(); S.Stage = Math.Clamp(stage, 0, S.MaxStage); S.HoldClears = 0; _wipes = 0; StartStage(); }

    // ---------- Hauptschleife ----------
    public void Tick(double dt)
    {
        Time += dt; S.PlaySeconds += dt; PhaseT += dt; Shake = Math.Max(0, Shake - dt);
        if ((_pulseT -= dt) <= 0) { _pulseT = 1; FillQuests(); if (Visual) Pulse.Sample(); CheckAchievements(); TellAims(); WorldDay(); TrialWeek(); TellTrips(); FeastDay(); }
        if ((_rateT += dt) >= 60) { S.GoldRate += (_goldAcc / _rateT - S.GoldRate) * (S.GoldRate == 0 ? 1 : .25); S.XpRate += (_xpAcc / _rateT - S.XpRate) * (S.XpRate == 0 ? 1 : .25); _goldAcc = _xpAcc = _rateT = 0; }
        if (S.FocusLeft > 0 && (S.FocusLeft -= dt) <= 0) FinishFocus();
        if (S.Keys < S.KeyMax && Data.Open(S, "Dungeons") && (S.KeyTime += dt) >= 1800) { S.KeyTime = 0; S.Keys++; Rev++; }
        TickEvent(dt); BuffAtk -= dt; BuffDef -= dt; BuffSpeed -= dt;
        switch (Phase)
        {
            case Phase.Walk: WalkPhase(dt); break;
            case Phase.Fight: FightPhase(dt); break;
            case Phase.Portal:
                if (PhaseT < 0) { Cheer(dt); break; }
                Depart(dt); break;
            case Phase.Dead: Retreat(dt); if (PhaseT > 3) { EndRun(); StartStage(); } break;
        }
        Follow(dt); foreach (var u in Heroes) Physics(u, dt);
        foreach (var u in Mobs) Physics(u, dt);
        if (Pet != null) { Pet.Ghost = _emerge || Heroes.All(h => h.Ghost); if (_emerge) { Pet.X = Entry; Pet.Y = T.At(Entry); } else MoveTo(Pet, Heroes.Where(h => h.Alive).Select(h => h.X).DefaultIfEmpty(Heroes[^1].X).Min() - 18, Math.Max(44, March * 1.2f), dt); Physics(Pet, dt); }
        for (int i = Mobs.Count - 1; i >= 0; i--) if (Mobs[i].Dying > 0 && (Mobs[i].Dying -= dt) <= 0) Mobs.RemoveAt(i);
        StepShots(dt); StepDrops(dt);
        if (Visual) StepFx(dt); else { Fx.Clear(); Texts.Clear(); Vfxs.Clear(); }
    }
    IEnumerable<Unit> Everyone() => Pet == null ? Heroes.Concat(Mobs) : Heroes.Concat(Mobs).Append(Pet);
    /// <summary>Vor jedem Rechenschritt: Stellen merken, damit dazwischen weich gezeichnet werden kann</summary>
    public void Mark() { OldScroll = Scroll; foreach (var u in Everyone()) { u.OldX = u.X; u.OldY = u.Y; u.OldWalk = u.Walk; } foreach (var q in Shots) { q.OldX = q.X; q.OldY = q.Y; } }
    /// <summary>Zeichnet zwischen zwei Rechenschritten; part = 0 beim vorigen, 1 beim letzten. Die Figuren stehen danach wieder an ihrer echten Stelle.</summary>
    public void Between(double part, Action draw)
    {
        var all = Everyone().Select(u => (u, u.X, u.Y)).ToList(); foreach (var (u, x, y) in all) if (Math.Abs(x - u.OldX) < 12 && Math.Abs(y - u.OldY) < 14) { u.X = u.OldX + (x - u.OldX) * (float)part; u.Y = u.OldY + (y - u.OldY) * (float)part; }
        double at = Scroll; float back = (float)((1 - part) * Math.Clamp(Scroll - OldScroll, 0, 12)); var kept = back > 0 ? Places() : null; Scroll -= back; if (back > 0) Shove(-back);
        try { draw(); } finally { Scroll = at; if (kept != null) Restore(kept); foreach (var (u, x, y) in all) { u.X = x; u.Y = y; } }
    }
    public bool Busy => Phase is Phase.Walk or Phase.Portal || Everyone().Any(u => u.Walk > 0 || u.Swing > 0 || u.Vy != 0) || Drops.Count > 0;
    void Physics(Unit u, double dt)
    {
        u.Flash = Math.Max(0, u.Flash - dt * 6); u.Swing = Math.Max(0, u.Swing - dt); if (u.Act >= 0 && (u.ActT += dt) >= u.ActMax) u.Act = -1; u.Spawn = Math.Max(0, u.Spawn - dt); if (!u.Moving) { u.Walk = u.Rush = 0; u.Fast = u.Fly = false; } else if (!u.Hero) u.Walk += dt * 9;
        float g = T.At(u.X);
        if (u.Moving && !(u.Hero && (Phase is Phase.Walk or Phase.Portal) && u.X <= u.Near + .01f)) { float a = T.At(u.X + (u.Hero ? 7 : -7)); if (a > u.Y + 2 && u.Vy <= 0 && u.Y <= g + .5f) u.Vy = MathF.Sqrt(2 * 330 * (a - u.Y + 5)); }
        u.Vy -= 330 * (float)dt; u.Y += u.Vy * (float)dt;
        if (u.Y <= g) { u.Y = u.Vy > 0 ? u.Y : (g - u.Y > 3 ? Math.Min(g, u.Y + 160 * (float)dt) : g); if (u.Vy < 0) u.Vy = 0; }
        u.Moving = false; u.Near = u.X;
    }
    void MoveTo(Unit u, float x, float speed, double dt)
    {
        // Wer schon läuft, läuft bis ans Ziel. Sonst blieben die Helden hinter dem langsamen Anführer in jedem zweiten Schritt stehen.
        float d = x - u.X; if (Math.Abs(d) < (u.Walk > 0 ? .05f : 1.2f)) return; float step = Math.Min(Math.Abs(d), speed * (float)dt);
        u.X += Math.Sign(d) * step; u.Moving = true; if (u.Hero) u.Walk += Math.Min(step * (Heroes.Contains(u) ? Life.Rate(u.Cls, u.Fly ? 2 : u.Fast ? 1 : 0) : .5), dt * (Heroes.Contains(u) ? Life.Beat(u.Cls, u.Fly ? 2 : u.Fast ? 1 : 0) : 22));
        if (u.Hero) { double v = step / Math.Max(dt, 1e-6); u.Rush = u.Rush <= 0 ? v : u.Rush + (v - u.Rush) * Math.Min(1, dt * 5); u.Fast = u.Rush > (u.Fast ? 34 : 37); u.Fly = u.Rush > (u.Fly ? 68 : 74); }   // passend zur Schrittweite, dann rutschen die Füße nicht
    }
    /// <summary>Pixel je Sekunde zu Beginn des Spiels</summary>
    const float Stroll = 23; double _ahead;
    /// <summary>So viel schneller läuft eine weit überlegene Gruppe durch eine leichte Stufe, höchstens 60 %</summary>
    public static double Sprint(double own, double need) => Math.Clamp((own / Math.Max(1, need) - 2) / 4, 0, 1) * .6;
    /// <summary>Lauftempo: Freischaltungen, 1 % je Level der Gruppe und der Vorsprung auf leichten Stufen</summary>
    public double Pace => 1 + (S.Has("march1") ? .25 : 0) + (S.Has("march2") ? .25 : 0) + LevelPace(S) + (Run == null ? _ahead : 0);
    public static double LevelPace(Save s) => s.Party.Count == 0 ? 0 : Math.Min(150, s.Party.Average(c => s.Heroes[c].Level)) * .01;
    void WalkPhase(double dt)
    {
        ClearBossEffects(); ClearTree(); if (_pause > 0) _pause -= dt; else Lead = Math.Min(Math.Max(Lead, _goal), Lead + March * (float)dt); Scout();
        for (int i = 0; i < Heroes.Count; i++)
        {
            var h = Heroes[i]; h.Ghost = Inside(h, i); h.Hp = Math.Min(h.MaxHp, Math.Max(h.Hp, h.MaxHp * .3) + h.MaxHp * (Run != null ? .015 : .05) * dt);
            for (int k = 0; k < 4; k++) h.SkillCd[k] = Math.Max(0, h.SkillCd[k] - dt);
            if (!h.Ghost) Stride(h, i, dt);
        }
        if (Lead >= _goal - .1f && _pause <= 0) { if (Run == null) SpawnWave(); else EnterRoom(Run.Rooms[Encounter]); }
    }
    // ---------- Dungeons ----------
    public string? CannotEnter(int id) => S.BestStage < Data.Dungeons[id].Unlock ? $"Ab Stufe {Data.StageName(Data.Dungeons[id].Unlock)}" : Run != null ? "Ein Dungeon läuft bereits" : S.Keys <= 0 ? "Kein Schlüssel" : null;
    public bool Enter(int id, int level)
    {
        if (CannotEnter(id) != null) return false; S.Keys--; S.KeyEscrow = 1; level = Math.Clamp(level, 1, S.Dungeon[id] + 1);
        Run = new Run { Id = id, Level = level, Floors = id == Data.Tower ? int.MaxValue : Math.Min(5, 2 + level / 4), Floor = id == Data.Tower ? Math.Max(1, S.Tower - 4) : 1 };
        RollRooms(); if (S.Has("bless")) Bless(null); Say(id == Data.Tower ? $"{Run.Def_.Name}, Etage {Run.Floor}" : $"{Run.Def_.Name}, Stufe {level}", Run.Def_.Color); Drops.RemoveAll(d => d.Chest); StartStage(); return true;
    }
    void RollRooms()
    {
        var run = Run!; run.Rooms = new Room[Encounters];
        for (int i = 0; i < Encounters; i++) { double q = R.NextDouble(); run.Rooms[i] = i == 0 || q < .46 ? Room.Kampf : q < .62 ? Room.Elite : q < .73 ? Room.Schatz : q < .85 ? Room.Schrein : q < .94 ? Room.Falle : Room.Quelle; }
        run.Rooms[^1] = run.Tower ? run.Floor % 5 == 0 ? Room.Boss : Room.Elite : run.Floor == run.Floors ? Room.Boss : Room.Elite;
    }
    void Bless(Unit? at)
    {
        var r = Run!; r.Blessings++; string n; switch (R.Next(5)) { case 0: r.Atk += .2; n = "Segen der Kraft: +20 % Angriff"; break; case 1: r.Def += .25; n = "Segen des Schutzes: -20 % Schaden"; break; case 2: r.Speed += .12; n = "Segen der Eile: +12 % Tempo"; break; case 3: r.Loot += .35; n = "Segen des Reichtums: +35 % Beute"; break; default: foreach (var h in Heroes) h.Hp = h.MaxHp; r.Atk += .08; n = "Segen des Lebens: volle Heilung"; break; }
        Say(n, 0xFFE0B0FF);
    }
    void EnterRoom(Room room)
    {
        if (room is Room.Kampf or Room.Elite or Room.Boss) { SpawnWave(); return; }
        float x = Lead + 14, y = T.At(Lead + 14); _pause = 1.3; Onward();
        switch (room)
        {
            case Room.Schatz: Drops.Add(new Drop { Chest = true, X = x, Y = y + 14, Vy = 60, Life = 25, Quality = 2 }); Add(Vfx.Pillar, x, y, 0xFFFFD75E, .9, 7); break;
            case Room.Schrein: Bless(null); Add(Vfx.Pillar, x, y, 0xFFD090FF, 1, 9); foreach (var h in Heroes) Add(Vfx.Aura, h.X, h.Y, 0xFFD090FF, 1.1, 11); break;
            case Room.Quelle: foreach (var h in Heroes) { h.Hp = Math.Min(h.MaxHp, Math.Max(0, h.Hp) + h.MaxHp * .5); Add(Vfx.Aura, h.X, h.Y, 0xFF7DE8F2, 1.1, 11); Text(h, "GEHEILT", 0xFF7DE8F2); } break;
            case Room.Falle: Add(Vfx.Explosion, Lead, T.At(Lead) + 5, 0xFFFF6A40, .6, 20); Shake = .3; foreach (var h in Heroes) if (h.Alive) { if (R.NextDouble() * 100 < 20 + h.St.Dodge) { Text(h, "AUSGEWICHEN", 0xFF9AA3B5); continue; } double d = h.MaxHp * .22; h.Hp = Math.Max(1, h.Hp - d); h.Flash = 1; Text(h, "-" + Fmt.N(d), 0xFFE04A55); } break;
        }
    }
    void NextFloor()
    {
        var r = Run!; if (r.World != null) { EndRun(); StartStage(); return; } if (r.Trial != null) { TrialFloor(); return; }
        if (r.Tower)
        {
            if (r.Floor > S.Tower) { S.Tower = r.Floor; Say($"Turmrekord: Etage {r.Floor}, +1 % Angriff und Leben", r.Def_.Color); if (r.Floor % 5 == 0) S.Fame++; S.Dust += 4 * (1 + Lvl * .1); if (r.Floor % 3 == 0) GainGem(1 + Lvl / 30); Changed(); }
            r.Floor++; RollRooms(); StartStage(); return;
        }
        if (r.Floor < r.Floors) { r.Floor++; RollRooms(); StartStage(); return; }
        Reward(r, 1); S.DungeonsDone++; if (r.Level > S.Dungeon[r.Id]) { S.Dungeon[r.Id] = r.Level; S.Fame++; Say($"{r.Def_.Name}: Stufe {r.Level + 1} offen, +1 Ruhm", 0xFFFFE27A); }
        EndRun(); StartStage();
    }
    /// <param name="part">1 bei Erfolg, sonst Anteil</param>
    void Reward(Run r, double part)
    {
        int st = r.MobStage; double q = part * r.Loot; string text;
        switch (r.Id)
        {
            case 0: double g = 420 * Data.Scale(st) * q; AddGold(g); GainXp(260 * Data.Scale(st) * q); text = $"+{Fmt.N(g)} Gold und viel Erfahrung"; break;
            case 1: int n = Math.Max(part < 1 ? 1 : 3, (int)((4 + r.Level * .4) * q)); for (int i = 0; i < n; i++) GainGem(1 + r.Level / 9, true); text = $"{n} Edelsteine"; break;
            case 2: int m = part < 1 ? 0 : 1 + (R.NextDouble() < .3 * r.Loot ? 1 : 0); for (int i = 0; i < m; i++) { var it = RollItem(st, 1.6, 0, Lim(Math.Min(7, 2 + r.Level / 5))); it.Set = R.Next(Data.Sets.Length); Receive(Found(it)); } text = m > 0 ? $"{m} Set-{(m == 1 ? "Gegenstand" : "Gegenstände")}" : "leider nichts"; break;
            case 3: double d = 45 * (1 + st * .14) * q; S.Dust += d; text = $"+{Fmt.N(d)} Staub"; break;
            default: if (part >= 1) { FindPet(Heroes[0].X, Heroes[0].Y); if (R.NextDouble() < .25 * r.Loot) FindPet(Heroes[0].X, Heroes[0].Y); text = "Haustier gefunden"; } else text = "Die Tiere sind geflohen"; break;
        }
        Say((part >= 1 ? "Dungeon geschafft: " : "Dungeon verloren: ") + text, part >= 1 ? 0xFF7ED957 : 0xFFE8505B); Rev++;
    }
    /// <summary>Ganz von vorn. Der alte Stand wird vorher gesichert; klappt das nicht, bleibt alles, wie es ist.</summary>
    public bool Restart() => Swap(() => Save.New());
    /// <summary>Holt den zuletzt gesicherten Stand zurück und sichert dafür den jetzigen</summary>
    public bool Restore() => Save.Backups().FirstOrDefault() is { } f && Swap(() => Save.FromJson(System.IO.File.ReadAllText(f)));
    bool Swap(Func<Save?> make)
    {
        try { if (make() is not { } s) return false; S.Backup(); s.Set = S.Set; s.LastSeen = DateTime.UtcNow; S = s; }
        catch (Exception e) { Program.Log("Neuanfang: " + e.Message); return false; }
        Run = null; if (S.KeyEscrow > 0) { S.Keys += S.KeyEscrow; S.KeyEscrow = 0; } _failed.Clear(); _wipes = 0; _pause = 0; _goldAcc = _xpAcc = _rateT = 0; Drops.Clear(); Fx.Clear(); Texts.Clear(); Vfxs.Clear(); Pet = null; Array.Clear(Charge); StartStage(); S.Write(); Changed(); return true;
    }
    void EndRun() { if (Run == null) return; Run = null; S.KeyEscrow = 0; Rev++; }
    public void LeaveRun() { if (Run == null) return; EndRun(); StartStage(); }
    void TryAutoDungeon()
    {
        int id = S.AutoDungeon; if (id < 0 || !S.Has("autodun") || Time - _lastDun < 20 || CannotEnter(id) != null) return; _lastDun = Time;
        Enter(id, _failed.TryGetValue(id, out int f) && f == S.Dungeon[id] + 1 && S.Dungeon[id] > 0 && R.NextDouble() < .7 ? S.Dungeon[id] : S.Dungeon[id] + 1);
    }
    readonly Dictionary<int, int> _failed = new();

    // ---------- Edelsteine, Talente, Aufträge, Ruhm ----------
    public int QuestSlots => S.Has("quest") ? 4 : 3;
    void FillQuests()
    {
        if (S.BestStage < Data.Board) return;
        while (S.Quests.Count < QuestSlots)
        {
            var free = Enumerable.Range(0, Data.QuestTypes.Length).Where(i => Data.QuestTypes[i].MinStage <= S.BestStage && S.Quests.All(q => q.Type != i)).ToArray(); int t = free[R.Next(free.Length)]; var d = Data.QuestTypes[t]; int rw = R.Next(4); if (rw == 1 && S.BestStage < 8) rw = 0;
            S.Quests.Add(new Quest { Type = t, Goal = R.Next(d.Min, d.Max + 1), Start = d.Value(S), Reward = rw, Amount = rw switch { 0 => R.Next(1, 3), 1 => R.Next(2, 5), _ => R.Next(8, 16) } }); Rev++;
        }
    }
    public double QuestProgress(Quest q) => Math.Min(q.Goal, Data.QuestTypes[q.Type].Value(S) - q.Start);
    public string QuestReward(Quest q) => q.Reward switch { 0 => q.Amount == 1 ? "1 Schlüssel" : $"{q.Amount} Schlüssel", 1 => $"{q.Amount} Edelsteine", 2 => $"{Fmt.N(q.Amount * 3 * (1 + S.BestStage * .12))} Staub", _ => $"{Fmt.N(q.Amount * 40 * Data.Scale(S.MaxStage))} Gold" };
    public bool Claim(Quest q)
    {
        if (QuestProgress(q) < q.Goal || !S.Quests.Remove(q)) return false; S.QuestsDone++; if (S.QuestsDone % 5 == 0) S.Fame++;
        switch (q.Reward) { case 0: S.Keys += q.Amount; break; case 1: for (int i = 0; i < q.Amount; i++) GainGem(1 + S.BestStage / 40); break; case 2: S.Dust += q.Amount * 3 * (1 + S.BestStage * .12); break; default: AddGold(q.Amount * 40 * Data.Scale(S.MaxStage)); break; }
        FillQuests(); Rev++; return true;
    }
    public int ClaimAll() { int n = 0; foreach (var q in S.Quests.ToList()) if (Claim(q)) n++; return n; }
    public bool QuestReady => S.Quests.Any(q => QuestProgress(q) >= q.Goal);
    public bool Buy(UnlockDef u) { if (S.Has(u.Id) || S.Fame < u.Cost || S.BestStage < u.Stage) return false; S.Fame -= u.Cost; S.Owned.Add(u.Id); FillQuests(); Changed(); return true; }

    void SpawnWave()
    {
        foreach (var h in Heroes) { h.Cap = 0; h.Ghost = false; } if (_emerge) { _emerge = false; _shutT = Time; } if (Run?.World != null) SpawnGiant(); else if (!_mustered) { if (SpawnGoblin()) return; Muster(); }
        _mustered = false; Phase = Phase.Fight; PhaseT = 0; _fightT = _limit = 0; StarStart(); GemStart();
    }
    /// <summary>Die Gegner der nächsten Welle aufstellen</summary>
    void Muster()
    {
        int g = Lvl; var act = Data.Acts[Act]; int st = Run != null ? 8 : g % 10; bool bossWave = Encounter == Encounters - 1 || Law == Law.Bosses; var room = Run?.Rooms[Encounter];
        var gates = T.Gates.Where(q => q.X > Lead + 34 && q.X < Lead + 190 && q.X < T.W - 16).OrderBy(_ => R.Next()).ToList();
        int pool = Math.Min(act.Mobs.Length, 5 + st);
        if (bossWave)
        {
            var def = Run != null ? room == Room.Boss || Law == Law.Bosses ? Run.Tower && Run.Floor % 10 != 0 || Run.Trial != null && Encounter < Encounters - 1 ? act.MidBoss : act.Boss : null : st == 9 ? act.Boss : st == 4 ? act.MidBoss : null;
            if (def != null) { AddMob(def, Math.Min(T.W - 40, Lead + 110), true, false, ""); Enters(Mobs[^1]); if (Entrance == null) { Say($"{def.Name} erscheint!", 0xFFE8505B); Play(Sfx.Boss); } }
            else { AddMob(act.Mobs[R.Next(pool)], Math.Min(T.W - 30, Lead + 90), false, true, ""); for (int i = 0; i < 2; i++) AddMob(act.Mobs[R.Next(pool)], Math.Min(T.W - 14, Lead + 113 + i * 23), false, false, ""); }
        }
        else
        {
            int n = R.Next(2, 4) + (st >= 5 ? 1 : 0) + (g >= 40 ? 1 : 0); if (Law == Law.Horde) n = Math.Min(9, n * 2);
            for (int i = 0; i < n; i++)
            {
                var gate = gates.Count > 0 ? gates[i % gates.Count] : null;
                AddMob(act.Mobs[R.Next(pool)], gate != null ? gate.X + (i / Math.Max(1, gates.Count)) * 9 : Math.Min(T.W - 12, Lead + 85 + i * 23), false, room == Room.Elite && i == 0 || R.NextDouble() < (Pulse.Hot ? .16 : .07), gate?.Name ?? "");
            }
        }
    }
    /// <summary>Wachstum der Gegner. Ihr Leben folgt dieser Kurve ganz, ihr Schaden nur bis Akt 3: Danach steigt er etwa so schnell wie das Leben der Helden.</summary>
    public static double MobPower(int lv) => lv <= Bend ? Young(lv) : Young(Bend) * Later(lv, Tune.Far);
    /// <summary>Ab hier wachsen Gegner nur noch wenig schneller als die Helden. Dafür hebt jeder neue Akt die Latte mit einer Stufe an.</summary>
    public const int Bend = 80;
    static double Later(int lv, double grow) => Math.Pow(grow, lv - Bend) * Math.Pow(Tune.Step, (lv - Bend) / 10);
    /// <summary>Angriff der Gegner</summary>
    public static double MobBite(int lv) => MobPower(Math.Min(lv, 20)) * Math.Pow(Tune.Bite, Math.Clamp(lv - 20, 0, Bend - 20)) * (lv > Bend ? Later(lv, Tune.FarBite) : 1);
    /// <summary>Bosse am Ende eines Akts sind ab hier echte Hürden</summary>
    public static bool IsGate(int lv) => lv > Bend && lv % 10 == 9;
    static int Eased(int lv, bool stage, bool boss) => stage && lv is >= 20 and < Bend && lv % 5 == 4 ? lv - (int)((boss ? Tune.BossEase : Tune.Ease) * (lv % 10 == 9 ? 2 : 1)) : lv;
    /// <summary>Leben und Angriff eines Gegners ohne seine Art. stage: auf der Karte, sonst im Dungeon</summary>
    public static double FoeLife(int lv, bool stage, bool boss = true) { int e = Eased(lv, stage, boss); return MobPower(e) * Math.Pow(Tune.Tough, Math.Clamp(e - 19, 0, 20)) * (stage && boss && IsGate(lv) ? Tune.Gate : 1); }
    public static double FoeBite(int lv, bool stage, bool boss = true) => MobBite(Eased(lv, stage, boss)) * (stage && boss && IsGate(lv) ? Math.Sqrt(Tune.Gate) : 1);
    static double Young(int lv) => Data.Scale(lv) * Math.Pow(1.022, lv) * (1 + .03 * lv) * Math.Pow(Tune.Mob, lv) * Math.Pow(Tune.Late, Math.Max(0, lv - 19)) * (.4 + .6 * Math.Min(1, lv / 8.0)) * (1 + (Tune.Mid - 1) * Math.Min(1, lv / 30.0));
    void AddMob(MonsterDef d, float x, bool boss, bool elite, string from)
    {
        int lv = Lvl; double s = Run?.World != null ? MobPower(lv) : FoeLife(lv, Run == null, boss), bite = FoeBite(lv, Run == null, boss); double em = elite ? 2.4 : 1;
        var m = new Unit { Mob = d, Boss = boss, Elite = elite, X = x, Range = d.Range + (boss ? 6 : d.Range < 40 ? 7 : 0), Speed = d.Speed, Name = d.Name, Spawn = .55 + R.NextDouble() * .3, Cd = 1 + R.NextDouble() * .5 };
        m.MaxHp = m.Hp = Tune.Hp * s * d.Hp * em; m.Atk = Tune.Atk * bite * d.Atk * (elite ? 1.35 : 1); if (Cursed) { m.MaxHp = m.Hp *= CurseHp; m.Atk *= CurseAtk; } if (boss && Star(8)) { m.Hp *= .88; StarsUsed.Add(8); } if (Run?.Trial != null) LawMob(m); m.Y = T.At(x); Mobs.Add(m);
        if (elite && lv >= 4) { m.Affix = R.Next(5); if (m.Affix == 0) m.Speed *= 1.6; Text(m, Unit.AffixNames[m.Affix], Unit.AffixColors[m.Affix]); }
        if (Visual) for (int i = 0; i < 10; i++) Puff(x, m.Y + 6, 0xFFB57BF5, 40);
    }

    // ---------- Kampf ----------
    void FightPhase(double dt)
    {
        if (Entering(dt)) return; _fightT += dt; CountTime(dt); var foes = Mobs.Where(m => m.Alive).ToList(); var team = Heroes.Where(h => h.Alive).ToList();
        if (foes.Count == 0 && Shots.Count == 0) { EndWave(); return; }
        if (team.Count == 0 || OutOfTime()) { TooSlow = team.Count > 0; Wipe(); return; } TickWorld(dt);
        double haste = (BuffSpeed > 0 ? 1 + BuffSpeedV : 1) * (Run?.Speed ?? 1) * (TeamSlow > 0 ? .6 : 1); TickHolds(team, dt); TickTree(team, foes, dt); TickStars(team, foes, dt); TickPaths(team, foes, dt); foreach (var h in team) h.Pact = Math.Max(0, h.Pact - dt);
        foreach (var h in team)
        {
            h.Thirst = Math.Min(LeechRate, h.Thirst + LeechRate * dt); if (h.Stun > 0) continue;
            for (int k = 0; k < 4; k++) h.SkillCd[k] = Math.Max(0, h.SkillCd[k] - dt * (1 + h.St.Cdr / 100) * (Law == Law.Magic ? 2 : 1));
            var t = Nearest(foes, h.X); if (t == null) continue;
            float d = Math.Abs(t.X - h.X), reach = (h.Range < 40 ? h.Range + 6 + 15 * team.TakeWhile(o => o != h).Count(o => o.Range < 40) : 74 + 16 * team.TakeWhile(o => o != h).Count(o => o.Range >= 40)) + (t.Giant ? 26 : t.Boss ? 10 : 0);
            if (d > reach) { MoveTo(h, t.X - Math.Sign(t.X - h.X) * reach * .95f, Math.Max(40, PhaseT < .6 ? March : Stroll * (float)Pace) * Feet[h.Cls], dt); }
            if (d <= reach + 6) TrySkills(h, t, foes, team);
            if ((h.Cd -= dt * h.St.Speed * haste) <= 0 && d <= reach + 2) { h.Cd = 1; Swing(h, t); if (h.St.Powers.Contains(4) && R.NextDouble() < .25) h.Cd = .12; }
        }
        // Abstand halten, damit die Figuren einzeln erkennbar bleiben. Wer weiter vorne kämpfen soll, darf aber vorbei, etwa nach dem Wiederaufstehen, und Nahkämpfer kommen immer an Fernkämpfern vorbei.
        var line = team.OrderBy(h => h.X).ThenByDescending(h => Heroes.IndexOf(h)).ToList();
        for (int i = line.Count - 1; i > 0; i--) { float gap = line[i].X - line[i - 1].X; if (gap >= 15 || line[i - 1].Moving && (Heroes.IndexOf(line[i - 1]) < Heroes.IndexOf(line[i]) || line[i - 1].Range < 40 && line[i].Range >= 40)) continue; float push = Math.Min(15 - gap, 46 * (float)dt); if (line[i - 1].X - push > 5) line[i - 1].X -= push; else line[i].X += push; }
        // Gegner dürfen sich halb überlappen, sonst schieben sie einander nach hinten weg
        var mobs = foes.Where(m => m.Spawn <= 0).OrderBy(m => m.X).ToList(); for (int i = 1; i < mobs.Count; i++) { float need = mobs[i].Boss || mobs[i - 1].Boss ? 24 : Crowd, gap = mobs[i].X - mobs[i - 1].X; if (gap < need && mobs[i].X < T.W - 8) mobs[i].X += Math.Min(need - gap, 40 * (float)dt); }
        foreach (var m in foes)
        {
            m.Weak = Math.Max(0, m.Weak - dt); if (m.Chill > 0) { m.Chill -= dt; if (Visual && R.NextDouble() < dt * 5) Puff(m.X + R.Next(-5, 6), m.Y + R.Next(4, 14), 0xFFB8E8FF, 6); } if (m.Kick != 0) m.Push(-Math.Sign(m.Kick) * Math.Min(Math.Abs(m.Kick), 9 * (float)dt)); if (m.PoisonLeft > 0) { m.PoisonLeft -= dt; Drip(m, 0, dt); if (Visual && R.NextDouble() < dt * 8) Puff(m.X, m.Y + 8, 0xFF7ED957, 12); if (m.Hp <= 0) { Kill(m, m.PoisonBy); continue; } }
            if (m.Boss && !m.Summoned && m.Hp < m.MaxHp * .55) { m.Summoned = true; var ac = Data.Acts[Act]; for (int i = 0; i < 2; i++) AddMob(ac.Mobs[R.Next(ac.Mobs.Length)], Math.Min(T.W - 10, m.X + 36 + i * 23), false, false, ""); Say($"{m.Name} ruft Verstärkung!", 0xFFE8505B); }
            if (m.Boss && !m.Raging && m.Hp < m.MaxHp * .25) { m.Raging = true; Text(m, "RASEREI", 0xFFFF5A40, 2); Add(Vfx.Ring, m.X, m.Y + 1, 0xFFFF5A40, .7, 50); Shake = .3; }
            if (m.Spawn > 0) continue; if (m.Stun > 0) { m.Stun -= dt; continue; } if (m.Goblin) { GoblinTurn(m, team, dt); continue; } if (m.Boss && BossTurn(m, team, foes, dt)) continue;
            var t = Nearest(team, m.X); if (t == null) break; float d = Math.Abs(t.X - m.X);
            float rg = m.Range + (m.Range < 40 ? Crowd * foes.TakeWhile(o => o != m).Count(o => o.Range < 40) : 0);   // hintere Reihe greift über die vordere hinweg an
            if (d > rg) MoveTo(m, t.X + Math.Sign(m.X - t.X) * rg * .95f, 24 * (float)m.Speed, dt);
            if ((m.Cd -= dt) <= 0 && d <= rg + 2)
            {
                m.Cd = (m.Boss ? 1.5 : 1.35) / (m.Affix == 0 ? 1.5 : 1) / (m.Raging ? 1.45 : 1); if (m.Affix == 2) { m.Hp = Math.Min(m.MaxHp, m.Hp + m.MaxHp * .05); Text(m, "+", 0xFFFF5A70); } m.Lash(m.Boss ? .6 : .5); double dmg = m.Atk * (.85 + R.NextDouble() * .3);
                if (m.Range > 40) Shots.Add(new Shot { From = m, Target = t, X = m.X, Y = m.Y + 8, Dmg = dmg, Color = 0xFFF58AC4 }); else { Add(Vfx.Claw, t.X, t.Y + 8, 0xFFFF6A70, .22, 7, Math.Sign(t.X - m.X)); Hurt(t, m, dmg); }
            }
        }
        LawHeal();
    }
    const float Crowd = 12; static readonly double BossSeconds = Tune.BossTime;
    static Unit? Nearest(List<Unit> l, float x) { Unit? b = null; float bd = 1e9f; foreach (var u in l) if (u.Alive) { float d = Math.Abs(u.X - x) + (u.Spawn > 0 && !u.Hero ? 30 : 0); if (d < bd) { bd = d; b = u; } } return b; }
    double Roll(Unit h, Unit t, double mult, out bool crit)
    {
        crit = R.NextDouble() * 100 < h.St.Crit + (Law == Law.Luck ? 20 : 0) + (h.Cls == 4 && t.PoisonLeft > 0 && Use(Bonds.Venom) ? 35 : 0); double d = h.Atk * mult * (.88 + R.NextDouble() * .24) * (crit ? 1 + h.St.CritDmg / 100 : 1);
        if (Run != null) d *= Run.Atk * LawHit(h, crit); d *= BondHit(h, t, crit); if (t.Affix == 1) d *= .6; if (BuffAtk > 0) d *= 1 + BuffAtkV; if (Might > 0) d *= 1.15; if (Eclipse > 0) d *= 1.4; if (h.Big > 0) d *= 2; if (t.Boss) d *= 1 + h.St.Boss / 100; var p = h.St.Powers;
        if (p.Contains(9)) d *= 1 + Pulse.Cpu / 100; if (p.Contains(10) && Pulse.Night) d *= 1.4; if (p.Contains(11) && Pulse.Idle > 60) d *= 1.5; return d;
    }
    void Swing(Unit h, Unit t)
    {
        h.Lash(Math.Min(.46, .85 / Math.Max(.1, h.St.Speed * (BuffSpeed > 0 ? 1 + BuffSpeedV : 1)))); double d = Roll(h, t, Law == Law.Magic ? .25 : 1, out bool c);
        if (h.Range > 40) Shots.Add(new Shot { From = h, Target = t, X = h.X + 5, Y = h.Y + 9, Dmg = d, Crit = c, Color = ShotColor(h), Arrow = h.Cls == 1 }); else { Add(Vfx.Slash, h.X + Math.Sign(t.X - h.X) * 7, h.Y + 8, ShotColor(h), .24, h.Cls == 5 ? 13 : 11, Math.Sign(t.X - h.X)); Hit(h, t, d, c, 0xFFFFFFFF); }
    }
    void TrySkills(Unit h, Unit t, List<Unit> foes, List<Unit> team)
    {
        var defs = Data.Classes[h.Cls].Skills;
        for (int k = 0; k < 4; k++)
        {
            var s = defs[k]; int lv = h.Save!.Skills[k]; if (lv == 0 || s.Kind == Kind.Passive || h.SkillCd[k] > 0) continue;
            double pw = Data.SkillPower(s, lv); if (k < 3) pw *= 1 + h.St.Boost[k]; double span = s.Kind is Kind.BuffAtk or Kind.BuffDef or Kind.BuffSpeed ? s.Extra * (Use(h, k, Mod.Long) ? 1.6 : 1) * (k == 2 && h.Cls is 5 or 7 && Use(Bonds.Pump) ? 1.5 : 1) : s.Extra;
            if (s.Kind == Kind.Heal && team.Min(x => x.Hp / x.MaxHp) > .75 && !CanRevive(h, k)) continue;
            h.SkillCd[k] = s.Cd * ((h.St.Fast >> k & 1) != 0 ? .75 : 1); h.Lash(); SkillFx(h, t, k, s);
            switch (s.Kind)
            {
                case Kind.Single or Kind.Aoe or Kind.Chain or Kind.Poison: Attack(h, t, pw, s, k); break;
                case Kind.Heal: foreach (var x in team) { double a = x.MaxHp * Math.Min(Data.HealCap, pw) * BondCare(h); BondHeal(h, x, a, s.Color); Mend(x, a, "Heilzauber", h); Text(x, "+" + Fmt.N(a), 0xFF7ED957); Add(Vfx.Aura, x.X, x.Y, s.Color, .9, 10); if (Visual) for (int i = 0; i < 6; i++) Puff(x.X, x.Y + 4, s.Color, -30); } break;
                case Kind.BuffAtk: BuffAtk = span; BuffAtkV = pw; Aura(team, s.Color); break;
                case Kind.BuffDef: BuffDef = span; BuffDefV = Math.Min(.6, pw); Aura(team, s.Color); break;
                case Kind.BuffSpeed: BuffSpeed = span; BuffSpeedV = pw; Aura(team, s.Color); break;
            }
            if (k < 3) Support(h, s, k, team);
            return;
        }
    }
    void Hit(Unit h, Unit t, double d, bool crit, uint col, int size = 1, bool proc = true)
    {
        if (!t.Alive) return; if (t.Giant && h.Hero) d *= Quirk(h, t, crit, size > 1); if (!t.Struck) { t.Struck = true; if (Star(0)) { d *= 2; StarsUsed.Add(0); } } if (t.Mark > 0) d *= 1.2; if (h.Hero && h.St.Own[1] > 0 && t.Hp < t.MaxHp * .4) d *= 1 + h.St.Own[1] / 100; if (crit && Star(4)) { t.Mark = Math.Max(t.Mark, 3); StarsUsed.Add(4); } if (t.Affix == 4 && proc) h.Hp = Math.Max(1, h.Hp - h.MaxHp * .012); if (t.Goblin) GoblinHit(t); { double was = t.Hp; t.Hp -= Absorb(t, d); if (h.Hero) Count(Deed.Damage, h.Cls, was - Math.Max(0, t.Hp)); } t.Flash = 1; Number(t, d, crit ? 0xFFFFD75E : col == 0xFFFFFFFF ? 0xFFF8F5EE : col, crit);
        if (h.St.Leech > 0) { double suck = Math.Min(d * h.St.Leech / 100, h.MaxHp * h.Thirst); h.Thirst -= suck / h.MaxHp; Mend(h, suck, "Lebensraub"); }
        if (!t.Boss) t.Push(Math.Sign(t.X - h.X) * (crit ? 2.2f : .7f)); t.X = Math.Clamp(t.X, 4, T.W - 6);
        if (Visual)
        {
            for (int i = 0; i < (crit ? 8 : 3); i++) Puff(t.X, t.Y + 7, col, crit ? 80 : 45); if (crit || Vfxs.Count(e => e.Kind == Vfx.Impact && Math.Abs(e.X - t.X) < 9) < 2) Add(Vfx.Impact, t.X + R.Next(-3, 4), t.Y + (t.Boss ? 16 : 7) + R.Next(-2, 3), crit ? 0xFFFFD75E : col, crit ? .28 : .16, crit ? 10 : 5);
        }
        if (proc && h.St.Powers.Contains(0) && R.NextDouble() < .2) foreach (var m in Mobs.Where(m => m.Alive && m != t).Take(3).ToList()) { Bolt(t, m, 0xFF7DE8F2); Hit(h, m, d * .6, false, 0xFF7DE8F2, 1, false); }
        if (proc && h.Hero) Kindle(h, t); if (t.Hp <= 0) Kill(t, h, proc);
    }
    /// <summary>So viel vom Leben nimmt ein einzelner Treffer höchstens. Ein gesunder Held fällt also nie auf einen Schlag.</summary>
    public static readonly double LeechRate = Tune.Leech, HitCap = Tune.Cap, BossCap = Tune.BossCap;
    bool _phoenix;   // ein Phönix je Stufe für die ganze Gruppe
    /// <summary>Jede Heilung im Kampf läuft hier durch. Gemessen wird nur, was wirklich ankommt.</summary>
    void Mend(Unit h, double hp, string by, Unit? from = null) { double was = h.Hp; h.Hp = Math.Min(h.MaxHp, h.Hp + hp); Count(Deed.Heal, (from ?? h).Cls, h.Hp - was); Meter?.Invoke(h, by, (h.Hp - was) / h.MaxHp); }
    public Action<Unit, string, double>? Meter;   // nur für Messungen: Held, Quelle, Anteil am Leben
    public void Hurt(Unit h, Unit from, double d)
    {
        if (!h.Alive) return; if (h.Big > 0) d *= .5; if (h.St.Own[2] > 0 && h.Hp < h.MaxHp * .5) d *= 1 - Math.Min(50, h.St.Own[2]) / 100; if (h.Veil > 0 || R.NextDouble() * 100 < h.St.Dodge) { Text(h, "AUSWEICHEN", 0xFF9AA3B5); return; }
        double k = Tune.Armor * from.Atk, guard = Data.Guard(h.Cls); d *= Math.Max(.35, k / (k + h.Def)) * guard; if (BuffDef > 0) d *= 1 - BuffDefV; if (from.Weak > 0) d *= 1 - Data.Weaken; if (from.Giant && S.WorldKind == 4) d *= 1.5; if (Run != null) d *= LawHurt / Run.Def; if (h.Ward > 0) { double w = Math.Min(h.Ward, d); h.Ward -= w; Count(Deed.Block, h.Cls, w); Meter?.Invoke(h, "-Schild", w / h.MaxHp); d -= w; if (d <= 0) { h.Flash = .4; return; } }
        double top = h.MaxHp * (from.Boss ? BossCap : HitCap) * guard; d = top * (1 - Math.Exp(-d / top));   // weiche Obergrenze: Rüstung lohnt sich auch noch, wenn Gegner hart zuschlagen
        Meter?.Invoke(h, from.Boss ? "-Boss" : "-Treffer", d / h.MaxHp); Count(Deed.Taken, h.Cls, Math.Min(d, h.Hp)); h.Hp -= d; h.Flash = 1; if (S.Set.DamageNumbers) Number(h, d, 0xFFE04A55, false);
        if (h.St.Own[4] > 0 && from.Alive) Hit(h, from, d * h.St.Own[4] / 100, false, 0xFFB57BF5, 1, false);
        if (h.St.Powers.Contains(5) && from.Alive) Hit(h, from, d * .6, false, 0xFFF58AC4, 1, false);
        if (h.Hp <= 0)
        {
            if (h.St.Powers.Contains(6) && !_phoenix) { _phoenix = true; h.Hp = h.MaxHp * .3; Burst(h.X, h.Y + 7, 0xFFF08A3C, 30); Text(h, "PHÖNIX", 0xFFF08A3C, 2); }
            else if (BondSave(h)) { }
            else { h.Hp = 0; CountFall(h.Cls); Burst(h.X, h.Y + 7, 0xFF9AA3B5, 14); }
        }
    }
    void Kill(Unit m, Unit? by, bool proc = true)
    {
        if (m.Dying > 0) return; if (m.Limb) LimbFalls(m); PoisonKill(m); BondKill(by); m.Hp = 0; m.Dying = m.Fell = !Visual ? .35 : m.Giant ? 2.4 : m.Boss ? 1.9 : .62; S.Kills++; if (m.Goblin) GoblinLoot(m); if (m.Elite) S.Elites++; if (Run != null) Run.Kills++; if (m.Affix == 3) { Add(Vfx.Explosion, m.X, m.Y + 6, 0xFFFF9A40, .5, 20); foreach (var h in Heroes) if (h.Alive && Math.Abs(h.X - m.X) < 26) Hurt(h, m, m.Atk * .8); } if (m.Boss) { S.Bosses++; Shake = .5; } if (m.Giant) GiantFalls(m);
        if (!m.Goblin) S.Bestiary[m.Name] = S.Bestiary.GetValueOrDefault(m.Name) + 1; var hero = by?.Hero == true ? by : Heroes[0];
        double val = m.Boss ? 14 : m.Elite ? 4 : 1, sc = Data.Scale(Lvl), goldB = 0, xpB = 0, mf = S.Upgrades[4] * 3;
        foreach (var h in Heroes) { goldB = Math.Max(goldB, h.St.Gold); xpB = Math.Max(xpB, h.St.Xp); mf = Math.Max(mf, h.St.Magic + S.Upgrades[4] * 3); }
        double gold = 5 * val * sc * (1 + goldB / 100) * (1 + S.Upgrades[3] * .03) * (1 + S.Kernels * .03) * (Pulse.Hot ? 1.5 : 1) * (Feast?.Gold ?? 1) * (Cursed ? 2 : 1) * (.8 + R.NextDouble() * .4);
        if (Star(2) && S.Kills % 30 == 0) { gold *= 15; StarsUsed.Add(2); Text(m, "GOLDADER", 0xFFFFE27A, 2); Burst(m.X, m.Y + 7, 0xFFFFD75E, 30); }
        if (Star(5)) { StarsUsed.Add(5); foreach (var h in Heroes) if (h.Alive) Mend(h, h.MaxHp * .02, "Sternbild"); }
        AddGold(gold); GainXp(6 * val * Math.Pow(1.10, Lvl) * (1 + xpB / 100) * (1 + S.Upgrades[5] * .03) * (Pulse.Away ? 1.25 : 1) * (Feast?.Xp ?? 1) * (Rested > 0 ? RestXp : 1)); if (m.Boss && Encounter == Encounters - 1 && Run?.World == null) _cheer = true;
        if (Pulse.Night) mf += 20; mf += Feast?.Luck ?? 0;
        if (Visual)
        {
            Shatter(m); int coins = m.Boss ? 16 : m.Elite ? 7 : 3; for (int i = 0; i < coins; i++) { double l = 1.5 + R.NextDouble() * .6; Fx.Add(new Particle { Coin = true, X = m.X, Y = m.Y + 6, Vx = R.Next(-38, 39), Vy = R.Next(45, 105), G = 200, Life = l + 1.6, Max = l + 1.6, Color = 0xFFFFD75E, Size = 2 }); }
            if (m.Boss) { Add(Vfx.Explosion, m.X, m.Y + 12, 0xFFFFD75E, .8, 34); Add(Vfx.Ring, m.X, m.Y + 1, 0xFFFFE9A0, .8, 70); } Text(m, "+" + Fmt.N(gold), 0xFFFFD75E); }
        if (proc && hero.St.Powers.Contains(1)) { Burst(m.X, m.Y + 6, 0xFFF08A3C, 14); Add(Vfx.Explosion, m.X, m.Y + 6, 0xFFF08A3C, .4, 14); foreach (var o in Mobs.Where(o => o.Alive && Math.Abs(o.X - m.X) < 46).ToList()) Hit(hero, o, hero.Atk * .8, false, 0xFFF08A3C, 1, false); }
        if (Run?.Trial != null) return;   // in der Prüfung zählt nur, wie weit man kommt
        double chance = m.Boss ? 1 : m.Elite ? .45 : .06; if (Cursed) chance *= 2;
        if (R.NextDouble() < chance) DropItem(m.X, m.Y, Found(RollItem(Lvl, m.Boss ? 2.5 : m.Elite ? 1.6 : 1, mf), m.Boss));
        DropStuff(m, mf);
        if (m.Boss || m.Elite && R.NextDouble() < .35) Drops.Add(new Drop { Chest = true, X = Math.Min(T.W - 8, m.X + 6), Y = m.Y + 10, Vy = 70, Life = 25, Quality = m.Boss ? 2 : 1 });
        if (m.Boss && Run == null && R.NextDouble() < .12 && S.Keys < 99 && Data.Open(S, "Dungeons")) { S.Keys++; Say("Schlüssel gefunden!", 0xFFFFE27A); }
        if (m.Boss && (Run != null || Data.Open(S, "Tiere")) && R.NextDouble() < (S.Pets.All(l => l == 0) ? .5 : .12)) FindPet(m.X, m.Y);
    }
    void EndWave()
    {
        EndBoss(true);         Phase = Phase.Walk; PhaseT = 0; Lead = Math.Max(Lead, Heroes.Where(h => h.Alive).Select(h => h.X).DefaultIfEmpty(Lead).Max()); Onward();
        if (Encounter >= Encounters) { Phase = Phase.Portal; if (_cheer) PhaseT = -CheerTime; foreach (var d in Drops) if (d.Chest) d.Life = Math.Min(d.Life, 9); }
        else { Lead = Math.Min(Lead, _goal - 5); MaybeEvent(); }
    }
    void NextStage()
    {
        _wipes = 0; if (Run != null) { NextFloor(); return; } PassWall(S.Stage); S.StagesCleared++; CurseReward(); int cleared = S.Stage;
        if (cleared % 5 == 4 && cleared >= S.FameStage) { int f = cleared % 10 == 9 ? 3 : 1; S.FameStage = cleared + 1; S.Fame += f; Say($"+{f} Ruhm für den ersten Bosssieg", 0xFFFFE27A); }
        if (S.HoldClears > 0) S.HoldClears--; 
        else if (S.AutoAdvance)
        {
            int before = S.BestStage; S.Stage++; var born = new List<string>();
            if (S.Stage > before)
            {
                foreach (var c in Data.Classes) if (c.UnlockStage == S.Stage) { Recruit(Array.IndexOf(Data.Classes, c)); born.Add("held:" + Array.IndexOf(Data.Classes, c)); }
                if (Data.PartySlots(S.Stage) > Data.PartySlots(before)) born.Add("platz:" + Data.PartySlots(S.Stage));
                foreach (var f in Data.Features) if (f.Stage == S.Stage && !S.Kept.Contains(f.Tab)) born.Add("ort:" + f.Tab);
                foreach (var f in Data.Dungeons.Skip(1)) if (f.Unlock == S.Stage) born.Add("dungeon:" + Array.IndexOf(Data.Dungeons, f));
                if (S.Stage % 10 == 0 && S.Stage < 80) born.Add("akt:" + S.Stage / 10);
                S.BestStage = S.Stage; FillQuests(); foreach (string k in born) Unlock(k);
            }
        }
        else S.MaxStage = Math.Max(S.MaxStage, S.Stage + 1);
        StartStage(); TryAutoDungeon();
    }
    /// <summary>Endete der letzte verlorene Kampf, weil die Zeit um war?</summary>
    public bool TooSlow;
    void Wipe()
    {
        Play(Sfx.Wipe); Phase = Phase.Dead; PhaseT = 0; _wipes++; EndBoss(false); if (Run == null) HitWall(); Shots.Clear(); foreach (var m in Mobs) m.Dying = .5; if (!TooSlow) foreach (var h in Heroes) h.Hp = 0; else Text(Heroes.LastOrDefault(h => h.Alive) ?? Heroes[0], "ZEIT ABGELAUFEN", 0xFFFF8A6A, 2);
        if (Run != null) { _wipes = 0; if (Run.World == null) Say(TooSlow ? "Zeit abgelaufen, euch fehlt Schaden. Die Gruppe zieht sich zurück" : "Die Gruppe wurde besiegt", 0xFFE8505B); if (Run.World != null) Say($"Anlauf vorbei. Der Weltboss hat noch {Math.Ceiling(S.WorldHp * 100)} % Leben, Anläufe übrig: {S.WorldTries}", Run.World.Color); else if (Run.Trial != null) Say($"Prüfung vorbei auf Etage {Run.Floor}. Bestwert diese Woche: {S.TrialBest}", Run.Trial.Color); else if (Run.Tower) Say($"Turm beendet auf Etage {Run.Floor}", Run.Def_.Color); else { _failed[Run.Id] = Run.Level; Reward(Run, .25 * Run.Floor / Run.Floors); } return; }
        if (S.WallFalls == StuckAt && S.WallStage == S.Stage) Say("Ihr hängt fest. Im Lager steht, was jetzt hilft", 0xFFFFC94A);
        if (S.AutoAdvance) { S.Stage = Math.Max(0, S.Stage - Math.Min(3, _wipes)); S.HoldClears = 1 + _wipes; Say($"{(TooSlow ? "Zeit abgelaufen, euch fehlt Schaden" : "Gruppe besiegt")}. Training auf {Data.StageName(S.Stage)}", 0xFFE8505B); }
        else Say((TooSlow ? "Zeit abgelaufen, euch fehlt Schaden" : "Gruppe besiegt") + ". Neuer Versuch …", 0xFFE8505B);
    }

    // ---------- Fortschritt ----------
    void AddGold(double g) { S.Gold += g; S.TotalGold += g; _goldAcc += g; }
    /// <summary>Die ersten Level kommen noch zügig, ab Level 10 gilt die volle Bremse</summary>
    public static double XpNeed(int l) => 45 * Tune.Need * Math.Min(1, .4 + .6 * (l - 1) / 9.0) * Math.Pow(Tune.Xp, l - 1) * (1 + l * .05);
    /// <summary>Nur wer kämpft, lernt. Wer hinter dem Stärksten der Gruppe zurückliegt, holt schneller auf. Die Bank lernt erst mit dem Sternbild Buch.</summary>
    public const int Behind = 3, CatchUp = 4;
    public bool Learning(HeroSave h) => h.Level <= S.Party.Max(c => S.Heroes[c].Level) - Behind;
    public void GainXp(double xp)
    {
        _xpAcc += xp; foreach (int c in S.Party) GiveXp(S.Heroes[c], Learning(S.Heroes[c]) ? xp * CatchUp : xp);
        if (Star(3)) foreach (var h in S.Heroes) if (!S.Party.Contains(h.Cls) && Data.Classes[h.Cls].UnlockStage <= S.BestStage) GiveXp(h, xp * .5);
    }
    /// <summary>Ein neuer Held kommt knapp hinter dem Schwächsten der Gruppe an, damit er gleich mitkämpfen kann</summary>
    public void Recruit(int cls) { var h = S.Heroes[cls]; int l = S.Party.Min(c => S.Heroes[c].Level) - Behind; if (h.Level < l) { h.Level = l; h.Xp = 0; if (S.Set.AutoSkill) SpendPoints(h); } }
    /// <summary>Schickt einen Helden von der Bank aufs Feld, an die Stelle eines anderen</summary>
    public bool Field(int cls, int instead)
    {
        int at = S.Party.IndexOf(instead); if (at < 0 || S.Party.Contains(cls) || Data.Classes[cls].UnlockStage > S.BestStage || TripOf(cls) is { } t && !Back(t)) return false;
        S.Party[at] = cls; LeaveRun(); StartStage(); return true;
    }
    void GiveXp(HeroSave h, double xp)
    {
        h.Xp += xp; int from = h.Level; bool up = false; while (h.Xp >= XpNeed(h.Level)) { h.Xp -= XpNeed(h.Level); h.Level++; up = true; }
        if (!up) return; if (from < Ways.From && Ways.Waiting(h)) Unlock("weg:" + h.Cls); if (S.Set.AutoSkill) SpendPoints(h); if (Visual && h.Level % 5 == 0 && h.Cls == S.Party[0]) Say($"{h.TreePoints} Punkte für den Skillbaum frei", 0xFFFFE27A);
        var u = Heroes.FirstOrDefault(x => x.Cls == h.Cls); if (u != null) { Recalc(u); if (u.Alive) { u.Hp = u.MaxHp; Text(u, "LEVEL " + h.Level, 0xFFFFE27A, 2); Burst(u.X, u.Y + 7, 0xFFFFE27A, 18); uint lc = Rank.Of(h.Level); Add(Vfx.Pillar, u.X, u.Y, lc, 1.1, 11); Add(Vfx.Pillar, u.X, u.Y, 0xFFFFFFFF, .5, 5); Add(Vfx.Ring, u.X, u.Y + 1, lc, .7, 40); Add(Vfx.Ring, u.X, u.Y + 1, 0xFFFFFFFF, .45, 22); if (h.Level % 10 == 0) { Say($"{Data.Classes[h.Cls].Name} erreicht Level {h.Level}", lc); Shake = Math.Max(Shake, .3); Add(Vfx.Explosion, u.X, u.Y + 10, lc, .7, 30); } if (h.Cls == S.Party[0]) Play(Sfx.Level); } }
        Rev++;
    }
    static void SpendPoints(HeroSave h) { while (h.Points > 0) { int b = -1; for (int i = 0; i < 4; i++) if (h.Skills[i] < Data.SkillMax(Data.Classes[h.Cls].Skills[i].Kind) && (b < 0 || h.Skills[i] < h.Skills[b])) b = i; if (b < 0) return; h.Skills[b]++; } }
    public void AutoSkillAll() { foreach (var h in S.Heroes) SpendPoints(h); Changed(); }

    /// <summary>Höchste Seltenheit, die man gerade herstellen, kaufen oder als Belohnung bekommen kann</summary>
    public int RarityMax => Data.RarityTop(S.MaxStage);
    /// <summary>Schmiede und Aufträge des Wegweisers merken sich die beste Stufe, auch nach einem Systemneustart</summary>
    public int RarityBest => Data.RarityTop(S.BestStage);
    int Lim(int r) => Math.Min(r, RarityMax);
    public Item RollItem(int level, double luck, double mf, int minRarity = 0, [System.Runtime.CompilerServices.CallerMemberName] string by = "")
    {
        double w = R.NextDouble(), f = .18 + Math.Min(.07, (luck - 1) * .035 + mf / 2200); int r = minRarity, cap = Data.RarityCap(level);
        if (luck > 1.5 && r == 0) r = 1;
        while (r < 9 && r < Math.Max(cap, minRarity) && R.NextDouble() < f) r++;
        var slot = (Slot)R.Next(7); var classes = Enumerable.Range(0, Data.Classes.Length).Where(c => Data.Classes[c].UnlockStage <= S.BestStage).ToArray();
        // Waffen bevorzugt für die aktive Gruppe
        int cls = R.NextDouble() < .75 ? S.Party[R.Next(S.Party.Count)] : classes[R.Next(classes.Length)];
        var i = new Item { By = by, Slot = slot, Cls = cls, Shape = R.Next(Data.Shapes(slot)), Level = level, Rarity = r, Mat = Math.Clamp(level / 14 + R.Next(-1, 2), 0, Data.MaterialCount - 1) };
        int n = Math.Max(0, Data.MaxAffixes(r) - R.Next(0, 2)); for (int k = 0; k < n; k++) AddAffix(i);
        if (r >= 4) i.Power = R.Next(Data.Powers.Length); if (r >= 3 && R.NextDouble() < .1) i.Set = R.Next(Data.Sets.Length); return i;
    }
    /// <summary>Nur was man selbst findet, hat Güte: meist wenig, selten fast alles. Bosse würfeln zweimal. Schmiede und Händler liefern immer null.</summary>
    public Item Found(Item i, bool boss = false) { double q = R.NextDouble(); if (boss) q = Math.Max(q, R.NextDouble()); i.Fine = (int)Math.Round(Tune.Fine * q * q); return i; }
    /// <summary>Ab hier bekommt ein Teil im Beutel einen Stern</summary>
    public const int Superb = 25;
    void AddAffix(Item i)
    {
        var free = Enum.GetValues<Stat>().Where(s => i.Affixes.All(a => a.Stat != s)).ToArray(); var st = free[R.Next(free.Length)]; var d = Data.Stats[(int)st];
        i.Affixes.Add(new Affix { Stat = st, Value = Math.Round((d.Min + R.NextDouble() * (d.Max - d.Min)) * (1 + i.Rarity * .12), 1) });
    }
    void DropItem(float x, float y, Item i) => Drops.Add(new Drop { X = x, Y = y + 8, Vy = 90, Item = i, Life = Visual ? 2.2 : .1 });
    public void Receive(Item i)
    {
        bool first = i.Rarity >= 4 && i.Rarity > S.BestRarity; S.ItemsFound++; S.BestRarity = Math.Max(S.BestRarity, i.Rarity); if (first) Unlock("fund:" + i.Rarity, Sprites.Icon(i), Data.ItemName(i)); else if (i.Rarity >= 3) Say($"{Data.Rarities[i.Rarity]}: {Data.ItemName(i)}", Data.RarityColor[i.Rarity]); if (i.Rarity >= 4) Play(Sfx.Rare);
        if (S.Set.AutoEquip && TryEquipAnyone(i)) { Changed(); return; }
        if (i.Rarity < S.Set.SalvageBelow) { S.Dust += i.Dust; return; }
        S.Bag.Add(i);
        while (S.Bag.Count > Math.Max(S.BagSize, S.BagKeep)) { var w = S.Bag.Where(b => !b.Locked).OrderBy(b => b.Rarity).ThenBy(b => b.Level).FirstOrDefault(); if (w == null) break; S.Dust += w.Dust; S.Bag.Remove(w); TakeOut(w); }
        S.BagKeep = S.Bag.Count > S.BagSize ? Math.Min(S.BagKeep, S.Bag.Count) : 0;
        Rev++;
    }
    /// <summary>Ab diesem Zuwachs gilt etwas als besser. Danach richten sich das automatische Anlegen und der Pfeil im Beutel.</summary>
    public const double Worth = .005;
    public static bool Fits(HeroSave h, Item i) => i.Slot != Slot.Waffe || i.Cls == h.Cls;
    /// <summary>Alles im Beutel, was jemand aus der Gruppe besser gebrauchen kann als sein jetziges Stück</summary>
    public HashSet<Item> Upgrades()
    {
        var r = new HashSet<Item>(); foreach (int c in S.Party) { var h = S.Heroes[c]; double cur = HeroStats.Of(S, h).Score; foreach (var i in S.Bag) if (Fits(h, i) && h.Gear[(int)i.Slot]?.Locked != true && HeroStats.Of(S, h, i).Score / cur - 1 > Worth) r.Add(i); }
        return r;
    }
    bool TryEquipAnyone(Item i)
    {
        HeroSave? best = null; double gain = 1 + Worth;
        foreach (int c in S.Party)
        {
            var h = S.Heroes[c]; if (!Fits(h, i) || h.Gear[(int)i.Slot]?.Locked == true) continue;
            double q = HeroStats.Of(S, h, i).Score / HeroStats.Of(S, h).Score; if (q > gain) { gain = q; best = h; }
        }
        if (best == null) return false; var old = best.Gear[(int)i.Slot]; best.Gear[(int)i.Slot] = i; i.New = false; if (old != null) { if (old.Rarity < S.Set.SalvageBelow) { S.Dust += old.Dust; TakeOut(old); } else S.Bag.Add(old); } return true;
    }
    /// <summary>Nur für Messungen: alles, was je angelegt wurde, und wie oft aufgefrischt</summary>
    public readonly HashSet<Item> Worn = new(ReferenceEqualityComparer.Instance); public int Renews;
    public void Equip(HeroSave h, Item i) { if (!Fits(h, i) || !S.Bag.Remove(i)) return; var old = h.Gear[(int)i.Slot]; h.Gear[(int)i.Slot] = i; i.New = false; Worn.Add(i); if (old != null) S.Bag.Add(old); Changed(); }
    public void Unequip(HeroSave h, Slot s) { if (h.Gear[(int)s] is { } i) { h.Gear[(int)s] = null; S.Bag.Add(i); Changed(); } }
    public int EquipBest()
    {
        int n = 0; for (int pass = 0, last = -1; pass < 12 && n != last; pass++) { last = n; foreach (var i in S.Bag.OrderByDescending(b => b.Atk + b.Hp + b.Def).ToList()) if (S.Bag.Remove(i)) { if (TryEquipAnyone(i)) n++; else S.Bag.Add(i); } }
        Changed(); return n;
    }
    public void Salvage(Item i) { if (!i.Locked && S.Bag.Remove(i)) { TakeOut(i); S.Dust += i.Dust; if (i.Rarity >= 2) S.Mats[i.Level % 80 / 10] += i.Rarity - 1; Rev++; } }
    public int SalvageAll(int maxRarity) { var l = S.Bag.Where(b => !b.Locked && b.Rarity <= maxRarity).ToList(); foreach (var i in l) Salvage(i); return l.Count; }

    // ---------- Würfel ----------
    public double Cost(double c) => S.Has("dust") ? Math.Ceiling(c * .75) : c;
    static double DiceCost(Item i) => 3 * Math.Pow(1.7, i.Rarity) * (1 + i.Level * .08);
    /// <summary>Jeder Wurf macht den nächsten am selben Teil ein Viertel teurer.</summary>
    public static double RerollCost(Item i) => Math.Ceiling(DiceCost(i) * Math.Pow(1.25, i.Rerolls));
    public static double AddCost(Item i) => Math.Ceiling(DiceCost(i) * 3);
    public static double UpgradeCost(Item i) => Math.Ceiling(14 * Math.Pow(2.5, i.Rarity) * (1 + i.Level * .08));
    /// <summary>Ab Legendär will das Veredeln auch Bossherzen, so viele wie das Schmieden</summary>
    public static int UpgradeHearts(Item i) => i.Rarity is >= 3 and < 9 ? Smithy.HeartsFor(i.Rarity + 1) : 0;
    bool Pay(double c) { c = Cost(c); if (S.Dust < c) return false; S.Dust -= c; S.Rolls++; return true; }
    public bool Reroll(Item i) { if (i.Affixes.Count == 0 || !Pay(RerollCost(i))) return false; int n = i.Affixes.Count; i.Affixes.Clear(); for (int k = 0; k < n; k++) AddAffix(i); i.Rerolls++; Changed(); return true; }
    public bool AddRoll(Item i) { if (i.Affixes.Count >= Data.MaxAffixes(i.Rarity) || !Pay(AddCost(i))) return false; AddAffix(i); Changed(); return true; }
    public bool Upgrade(Item i) { int hearts = UpgradeHearts(i); if (i.Rarity >= RarityMax || S.Mats[Smithy.Heart] < hearts || !Pay(UpgradeCost(i))) return false; S.Mats[Smithy.Heart] -= hearts; i.Rarity++; i.By = "Veredeln"; if (i.Rarity >= 4 && i.Power < 0) i.Power = R.Next(Data.Powers.Length); S.BestRarity = Math.Max(S.BestRarity, i.Rarity); Changed(); return true; }
    /// <summary>Letztes Verschmelzen: verbrauchte Teile und was davon übrig blieb</summary>
    public readonly List<Item> Melted = new(), Forged = new();
    public int FuseAll()
    {
        int n = 0; Melted.Clear(); Forged.Clear();
        for (int r = 0; r < RarityMax; r++)
            while (true)
            {
                var l = S.Bag.Where(b => !b.Locked && b.Rarity == r).OrderBy(b => b.Level).Take(Data.FuseNeed[r]).ToList(); if (l.Count < Data.FuseNeed[r]) break;
                foreach (var i in l) { S.Bag.Remove(i); TakeOut(i); if (!Forged.Remove(i)) Melted.Add(i); } int lvl = l.Max(b => b.Level); var made = RollItem(lvl, 1, 0, r + 1); made.Rarity = r + 1; made.Fine = (int)l.Average(b => b.Fine); if (made.Rarity < 4) made.Power = -1; while (made.Affixes.Count > Data.MaxAffixes(r + 1)) made.Affixes.RemoveAt(0);
                S.Bag.Add(made); Forged.Add(made); S.BestRarity = Math.Max(S.BestRarity, r + 1); S.Fusions++; n++;
            }
        Changed(); return n;
    }
    public double UpgradeCostOf(int u) => Data.Upgrades[u].Cost * Math.Pow(Data.Upgrades[u].Growth, S.Upgrades[u]);
    public bool BuyUpgrade(int u) { double c = UpgradeCostOf(u); if (S.Gold < c) return false; S.Gold -= c; S.Upgrades[u]++; Changed(); return true; }

    // ---------- Neustart, Fokus, Truhen, Offline ----------
    public double KernelsOnRebirth => S.MaxStage < 30 ? 0 : Math.Floor(Math.Pow(S.MaxStage - 20, 1.35) / 4);
    public bool Rebirth()
    {
        double k = KernelsOnRebirth; if (k <= 0) return false; S.Kernels += k; S.Rebirths++; EndRun(); S.Stage = S.MaxStage = S.Has("head") ? 10 : 0; S.HoldClears = 0; S.Gold = 0; S.Upgrades = new int[6]; foreach (var i in S.Bag.Concat(S.Heroes.SelectMany(h => h.Gear)).ToList()) if (i is { Locked: false }) TakeOut(i); S.Bag.RemoveAll(b => !b.Locked);
        foreach (var h in S.Heroes) { h.Level = 1; h.Xp = 0; h.Skills = [1, 0, 0, 0]; h.Tree = new int[Tree.Count]; for (int i = 0; i < 7; i++) if (h.Gear[i]?.Locked != true) h.Gear[i] = null; }
        S.GoldRate = S.XpRate = 0; Drops.Clear(); StartStage(); Say($"Systemneustart: +{Fmt.N(k)} Kerne", 0xFF7DE8F2); return true;
    }
    public void StartFocus(int min) { S.FocusMinutes = min; S.FocusLeft = min * 60; Rev++; Say($"Fokus-Expedition: {min} Minuten", 0xFFB57BF5); }
    public void CancelFocus() { S.FocusLeft = 0; S.FocusMinutes = 0; Rev++; }
    public int FocusRarity(int min) => Lim(min >= 50 ? 4 : min >= 25 ? 3 : 2);
    void FinishFocus()
    {
        int m = S.FocusMinutes; S.FocusLeft = 0; S.FocusMinutes = 0; S.FocusDone++; int min = FocusRarity(m); int n = m >= 50 ? 4 : m >= 25 ? 3 : 2;
        for (int i = 0; i < n; i++) Receive(RollItem(S.MaxStage, 1.6, 0, Lim(i == 0 ? min : min - 1))); AddGold(m * 60 * Math.Max(S.GoldRate, 2) * .5); Say($"Expedition geschafft! {n} Gegenstände, mach eine Pause.", 0xFF7ED957); Play(Sfx.Focus); if (R.NextDouble() < m / 60.0) FindPet(Heroes[0].X, Heroes[0].Y); Rev++;
    }
    public Drop? ChestAt(float x, float y) => Drops.FirstOrDefault(d => d.Chest && Math.Abs(d.X - x) < 9 && y > d.Y - 3 && y < d.Y + 13);
    public void OpenChest(Drop d, bool byHand, bool byPet = false)
    {
        if (!Drops.Remove(d)) return; if (byHand) { S.ChestsClicked++; Play(Sfx.Chest); } double g = 25 * Data.Scale(Lvl) * d.Quality * (byHand ? 2 : 1); AddGold(g);
        S.Dust += 3 * d.Quality * (1 + Lvl * .1) * (byHand ? 2 : 1); Burst(d.X, d.Y + 5, 0xFFFFD75E, 26); Add(Vfx.Pillar, d.X, d.Y, 0xFFFFD75E, .7, 6); Texts.Add(new Floater { X = d.X, Y = d.Y + 14, Text = "+" + Fmt.N(g), Color = 0xFFFFD75E, Size = 2 });
        if (byHand || byPet || R.NextDouble() < .4) DropItem(d.X, d.Y, Found(RollItem(Lvl, byHand ? 2 : 1.3, 0))); if (d.Kept && Drops.LastOrDefault() is { Item: not null, Kept: false } got && got.X == d.X) { got.Kept = true; got.Fly = 2; got.Y = d.Y + 14; }   // die Beute bleibt über der Pille stehen, statt mit der Welt wegzuziehen
    }
    void CheckAchievements() { foreach (var a in Data.Achievements) if (!S.Achieved.Contains(a.Id) && a.Value(S) >= a.Goal) { S.Achieved.Add(a.Id); S.Fame += .5; Say("Erfolg: " + a.Name, 0xFFFFE27A); Changed(); } }

    // ---------- Effekte ----------
    void StepShots(double dt)
    {
        for (int i = Shots.Count - 1; i >= 0; i--)
        {
            var s = Shots[i]; float tx = s.Target.X, ty = s.Target.Y + 8, dx = tx - s.X, dy = ty - s.Y, d = MathF.Sqrt(dx * dx + dy * dy), v = 190 * (float)dt;
            if (!s.Target.Alive) { if (s.From.Hero && Nearest(Mobs.Where(m => m.Alive && m.Spawn <= 0).ToList(), s.X) is { } next) s.Target = next; else Shots.RemoveAt(i); continue; }   // Ziel schon besiegt: weiter zum nächsten
            if (d <= v + 3) { Shots.RemoveAt(i); if (s.From.Hero) Hit(s.From, s.Target, s.Dmg, s.Crit, s.Color); else Hurt(s.Target, s.From, s.Dmg); continue; }
            s.X += dx / d * v; s.Y += dy / d * v; if (Visual && !s.Arrow && Fx.Count < 500) Fx.Add(new Particle { X = s.X, Y = s.Y, G = 0, Life = .25, Max = .25, Color = s.Color });
        }
    }
    void StepDrops(double dt)
    {
        for (int i = Drops.Count - 1; i >= 0; i--)
        {
            var d = Drops[i]; float g = T.At(d.X); if (!Keep(d, dt)) { d.Vy -= 300 * (float)dt; d.Y += d.Vy * (float)dt; } if (!d.Kept && d.Y < g) { d.Y = g; d.Vy = d.Vy < -40 ? -d.Vy * .35f : 0; }
            if (d.Chest && Pet != null && d.Life < 17) { OpenChest(d, false, true); continue; }
            if ((d.Life -= dt) > 0) continue; if (d.Chest) OpenChest(d, false); else { Drops.RemoveAt(i); if (d.Item != null) Receive(d.Item); }
        }
    }
    void StepFx(double dt)
    {
        for (int i = Fx.Count - 1; i >= 0; i--) { var p = Fx[i]; if ((p.Life -= dt) <= 0) { Fx.RemoveAt(i); continue; }
            if (p.Coin && p.Max - p.Life > .75)   // Münzen fliegen in die Spielpille
            {
                float tx = (T.HudX + T.HudW - 40) / (float)T.Scale, ty = (T.GroundY - T.HudY - T.HudH / 2) / (float)T.Scale, dx = tx - p.X, dy = ty - p.Y, d = MathF.Sqrt(dx * dx + dy * dy), v = Math.Max(260, d * 3.2f);
                if (d < v * (float)dt + 3) { HudPulse = 1; Fx.RemoveAt(i); continue; } p.X += dx / d * v * (float)dt; p.Y += (dy / d * v + Math.Min(26, d * .3f)) * (float)dt; continue;
            } p.X += p.Vx * (float)dt; p.Y += p.Vy * (float)dt; p.Vy -= p.G * (float)dt; if (p.G > 0 && p.Y < T.At(p.X)) { p.Y = T.At(p.X); p.Vx *= .8f; p.Vy = 0; } }
        for (int i = Vfxs.Count - 1; i >= 0; i--) if ((Vfxs[i].Life -= dt) <= 0) Vfxs.RemoveAt(i);
        HudPulse = Math.Max(0, HudPulse - dt * 3); Ambient(dt);
        for (int i = Texts.Count - 1; i >= 0; i--) { var t = Texts[i]; if ((t.Life -= dt * 1.2) <= 0) Texts.RemoveAt(i); else t.Y += 12 * (float)dt; }
    }
    void Puff(float x, float y, uint c, float v) { if (Fx.Count < 500) { double l = .3 + R.NextDouble() * .5; bool rise = v < 0; v = Math.Abs(v); Fx.Add(new Particle { X = x + R.Next(-5, 6), Y = y + R.Next(-4, 5), Vx = (float)(R.NextDouble() * 2 - 1) * (rise ? 8 : v), Vy = (float)R.NextDouble() * v, G = rise ? 0 : 120, Life = l, Max = l, Color = c }); } }
    void Burst(float x, float y, uint c, int n) { if (Visual) for (int i = 0; i < n; i++) Puff(x, y, i % 4 == 0 ? 0xFFFFFFFF : c, 95); }
    void Add(Vfx k, float x, float y, uint c, double life, float size, int dir = 1, float x2 = 0, float y2 = 0) { if (Visual && Vfxs.Count < 60 && (S.Set.FullFx || k is not (Vfx.Impact or Vfx.Ring or Vfx.Aura))) { if (k == Vfx.Aura) Vfxs.RemoveAll(v => v.Kind == k && Math.Abs(v.X - x) < 5); if (life < .7) life *= 1.35; Vfxs.Add(new Effect { Kind = k, X = x, Y = y, X2 = x2, Y2 = y2, Color = c, Life = k is Vfx.Slash or Vfx.Claw ? life + .08 : life, Max = life, Size = size, Dir = dir == 0 ? 1 : dir, Seed = R.Next(9999) }); } }   // Auren lösen sich ab, übereinander würde die Figur weiß
    void SkillFx(Unit h, Unit t, int k, SkillDef s)
    {
        if (!Visual) return; Perform(h, k, t.X); int dir = Math.Sign(t.X - h.X); float ty = t.Y + (t.Boss ? 14 : 7); void Each(Vfx v, float up, float size, double life) { foreach (var x in Heroes) if (x.Alive) Add(v, x.X, x.Y + up, s.Color, life, size); } var all = Heroes.Where(x => x.Alive).Select(x => x.X).DefaultIfEmpty(h.X).ToList(); float mid = (all.Min() + all.Max()) / 2, half = (all.Max() - all.Min()) / 2;
        switch (h.Cls * 10 + k)
        {
            case 0: Add(Vfx.Ring, t.X, ty, s.Color, .35, 18); Add(Vfx.Impact, t.X, ty, 0xFFFFFFFF, .3, 12); Shake = Math.Max(Shake, .1); break;
            case 1: Add(Vfx.Whirl, h.X, h.Y + 6, s.Color, .6, 24, dir); break;
            case 41: Add(Vfx.Fan, h.X, h.Y + 9, s.Color, .75, 60, dir); break;
            case 2 or 82: Add(Vfx.Dome, mid, T.At(mid), s.Color, 1.6, half + 18); if (k == 2 && h.Cls == 8) Each(Vfx.Leaf, 0, 12, 1.4); Shake = Math.Max(Shake, .08); break;
            case 12: Each(Vfx.Leaf, 0, 12, 1.2); break;
            case 21: Add(Vfx.Bolt, t.X - 8 * dir, t.Y + 62, s.Color, .5, 5, 1, t.X, t.Y + 4); Add(Vfx.Explosion, t.X, ty, s.Color, .4, 14); Shake = Math.Max(Shake, .1); break;
            case 30 or 32: Add(Vfx.Cross, mid, T.At(mid) + 8, s.Color, 1.5, 11); break;
            case 52: for (int i = 0; i < 3; i++) { int n = i; After(i * .14, () => Add(Vfx.Ring, h.X, h.Y + 1, n == 1 ? 0xFFFFFFFF : s.Color, .7, 46 + 14 * n)); } Add(Vfx.Pillar, h.X, h.Y, s.Color, .8, 9); break;
            case 62: Add(Vfx.Spear, h.X + 6 * dir, h.Y + 10, s.Color, .3, 13, dir, Math.Clamp(t.X + 34 * dir, 4, T.W - 4), ty); break;
            case 71: Add(Vfx.Gear, h.X, h.Y + 30, s.Color, 1, 7); Add(Vfx.Bolt, h.X, h.Y + 30, s.Color, .5, 5, 1, t.X, ty); break;
            case 72: Add(Vfx.Gear, mid, T.At(mid) + 46, s.Color, 1.5, 11); break;
            case 80: Each(Vfx.Leaf, 0, 13, 1.5); break;
            case 50: Add(Vfx.Whirl, h.X, h.Y + 6, s.Color, .7, 26, dir); break;
            case 10: Add(Vfx.Arrows, t.X, t.Y, s.Color, .7, 34); break;
            case 20: Add(Vfx.Fireball, h.X + 9 * dir, h.Y + 22, s.Color, .26, 5, dir, t.X, ty); After(.24, () => { Add(Vfx.Explosion, t.X, ty, s.Color, .65, 28); Add(Vfx.Ring, t.X, T.At(t.X) + 1, 0xFFFFD75E, .5, 48); Shake = Math.Max(Shake, .16); }); break;
            case 22: Add(Vfx.Ice, t.X, t.Y, s.Color, 1.1, 42); Add(Vfx.Ring, t.X, t.Y + 1, 0xFFC8F4FF, .5, 48); break;
            case 31: Add(Vfx.Pillar, t.X, t.Y, s.Color, .8, 12); Add(Vfx.Cross, t.X, t.Y, s.Color, 1, 11); Add(Vfx.Ring, t.X, t.Y + 1, s.Color, .5, 34); break;
            case 40: Add(Vfx.Slash, t.X - 4 * dir, ty, 0xFFFF5A66, .32, 15, dir); Add(Vfx.Slash, t.X + 4 * dir, ty, 0xFFFFFFFF, .36, 13, -dir); break;
            case 51: Add(Vfx.Crack, t.X, t.Y, 0xFFF0A050, 1, 44); Add(Vfx.Ring, t.X, t.Y + 1, s.Color, .5, 44); for (int i = 0; i < 18; i++) Fx.Add(new Particle { X = t.X + R.Next(-30, 31), Y = t.Y + 1, Vx = R.Next(-25, 26), Vy = R.Next(50, 120), G = 260, Life = .8, Max = .8, Color = i % 2 == 0 ? 0xFF8A5A3A : 0xFF5A3A2A, Size = 2 }); Shake = Math.Max(Shake, .2); break;
            case 60: Add(Vfx.Whirl, t.X, t.Y + 7, s.Color, .6, 24, dir); for (int i = 0; i < 5; i++) { int n = i; After(i * .08, () => Add(Vfx.Skull, t.X + (n - 2) * 12, T.At(t.X) + 4, s.Color, 1.2, 5)); } for (int i = 0; i < 16; i++) Puff(t.X, ty, 0xFF5CE0A0, -45); break;
            case 70: for (int i = 0; i < 3; i++) { int n = i; float bx = t.X + (n - 1) * 15; Add(Vfx.Bomb, h.X + 8 * dir, h.Y + 22, s.Color, .3 + n * .08, 3, dir, bx, T.At(bx) + 3); After(.36 + n * .1, () => { Add(Vfx.Explosion, bx, T.At(bx) + 6, n == 1 ? s.Color : 0xFFFFD75E, .6, n == 1 ? 26 : 17); Shake = Math.Max(Shake, .15); }); } break;
            case 81: Add(Vfx.Thorn, t.X, t.Y, s.Color, 1.3, 42); break;
            case 61: Add(Vfx.Skull, t.X, t.Y + 8, s.Color, 1.3, 9); for (int i = 0; i < 12; i++) Puff(t.X, ty, 0xFF7ED957, -22); break;
            case 11 or 42: if (h.Cls == 1) Add(Vfx.Spear, h.X + 8 * dir, h.Y + 10, s.Color, .24, 9, dir, t.X, ty); else { Add(Vfx.Slash, t.X, ty, s.Color, .4, 15, dir); Add(Vfx.Skull, t.X, t.Y + 10, s.Color, 1, 6); } for (int i = 0; i < 12; i++) Puff(t.X, ty, 0xFF7ED957, -22); break;
        }
    }
    /// <summary>Gegner zerfallen in ihre eigenen Pixel.</summary>
    void Shatter(Unit m)
    {
        var d = m.Mob!; var s = m.Boss ? Sprites.Boss(d.Sprite, d.Hue, d.Sat, d.Light, 0) : Sprites.Mob(d.Sprite, d.Hue, d.Sat, d.Light, 0); int step = m.Boss ? 5 : 4;
        for (int i = R.Next(step); i < s.Px.Length && Fx.Count < 800; i += step)
        {
            if (s.Px[i] == 0) continue; int sx = (int)((i % s.GW - s.GW / 2) * (double)s.W / s.GW), sy = s.H - (int)(i / s.GW * (double)s.W / s.GW); double l = .45 + R.NextDouble() * .7;
            Fx.Add(new Particle { X = m.X + sx, Y = m.Y + sy, Vx = sx * 4 + R.Next(-14, 15), Vy = R.Next(5, m.Boss ? 95 : 65), G = 170, Life = l, Max = l, Color = s.Px[i] });
        }
    }
    double _amb;
    void Ambient(double dt)
    {
        if (!S.Set.Decor || !S.Set.FullFx || (_amb -= dt) > 0 || Fx.Count > 400) return; int act = Act; _amb = act switch { 1 => .09, 3 => .12, _ => .2 }; float x = R.Next((int)T.W), g = T.At(x); double l = 2.5 + R.NextDouble() * 2.5;
        Fx.Add(act switch
        {
            0 => new Particle { X = x, Y = g + R.Next(3, 22), Vx = R.Next(-5, 6), Vy = R.Next(-2, 4), G = 0, Life = l, Max = l, Color = 0xFFD8FF7A, Lit = true },
            1 => new Particle { X = x, Y = g + 34, Vx = R.Next(-7, 2), Vy = -R.Next(7, 13), G = .01f, Life = l, Max = l, Color = 0xFFF2F8FF },
            2 => new Particle { X = x, Y = g + 2, Vx = R.Next(-3, 4), Vy = R.Next(4, 9), G = 0, Life = l, Max = l, Color = 0xFFB08CFF, Lit = true },
            4 => new Particle { X = x, Y = g + 1, Vx = R.Next(-2, 3), Vy = R.Next(6, 13), G = 0, Life = l, Max = l, Color = 0xFFA0F0FF, Lit = true },
            5 => new Particle { X = x, Y = g + R.Next(4, 30), Vx = -R.Next(6, 16), Vy = 0, G = 0, Life = l, Max = l, Color = 0xFFFFFFFF },
            6 => new Particle { X = x, Y = g + R.Next(3, 24), Vx = R.Next(-4, 5), Vy = R.Next(-3, 4), G = 0, Life = l, Max = l, Color = R.Next(3) == 0 ? 0xFFFF80D0 : 0xFF50FFB0, Lit = true },
            7 => new Particle { X = x, Y = g + R.Next(0, 26), Vx = R.Next(-3, 4), Vy = R.Next(2, 7), G = 0, Life = l, Max = l, Color = R.Next(2) == 0 ? 0xFFFF80F0 : 0xFF70E0FF, Lit = true },
            _ => new Particle { X = x, Y = g + 1, Vx = R.Next(-6, 9), Vy = R.Next(9, 20), G = 0, Life = l * .6, Max = l * .6, Color = R.Next(2) == 0 ? 0xFFFFA040 : 0xFFFF6030, Lit = true },
        });
    }
    void Bolt(Unit a, Unit b, uint c) => Add(Vfx.Bolt, a.X, a.Y + 9, c, .3, 4, 1, b.X, b.Y + (b.Boss ? 14 : 8));
    void Aura(List<Unit> l, uint c) { if (Visual) foreach (var u in l) { Add(Vfx.Aura, u.X, u.Y, c, 1.1, 11); for (int i = 0; i < 9; i++) Puff(u.X, u.Y + 2, c, -45); } }
    /// <summary>Schadenszahl. Was kurz nacheinander dieselbe Figur trifft, wird zu einer Zahl zusammengezählt.</summary>
    /// <summary>Freie Höhe für einen Text: rutscht nach oben, solange dort schon einer steht</summary>
    float Free(float x, float y) { for (int i = 0; i < 5 && Texts.Any(t => t.Life > .2 && Math.Abs(t.X - x) < 20 && Math.Abs(t.Y - y) < 8); i++) y += 8; return y; }
    void Number(Unit u, double d, uint c, bool crit)
    {
        if (!Visual) return; var f = Texts.FindLast(t => t.On == u && t.Life > .5); string Say(double v) => (u.Hero ? "-" : "") + Fmt.N(v);
        if (f == null) { foreach (var o in Texts) if (o.On == u) o.Life = Math.Min(o.Life, .2); f = new Floater { On = u, X = u.X, Y = Free(u.X, u.Y + (u.Boss ? 36 : 24)), Color = c }; Texts.Add(f); }
        f.Sum += d; if (crit) { f.Size = 2; f.Color = 0xFFFFD75E; } f.Text = Say(f.Sum) + (f.Size > 1 ? "!" : "");
    }
    void Text(Unit u, string s, uint c, int size = 1)
    {
        if (!Visual || Texts.Count >= 40) return; float x = u.X + R.Next(-4, 5), y = u.Y + (u.Boss ? 34 : 24); int near = Texts.Count(t => Math.Abs(t.X - x) < 14 && t.Life > .55 && Math.Abs(t.Y - y) < 24);
        if (near > 2 && size < 2 || near > 4) return; Texts.Add(new Floater { X = x, Y = Free(x, y), Text = s, Color = c, Size = size });   // stapeln statt überlagern
    }
}
