using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

enum Road { Merchant, Shrine, Smith, Goblin, Camp }
/// <summary>Begegnung am Wegrand. Die Gruppe hält kurz an und zieht dann weiter.</summary>
sealed class RoadEvent { public Road Kind; public float X; public double Age; public bool Used; public string Sprite => Kind switch { Road.Merchant => "haendler", Road.Shrine => "schrein", Road.Camp => "", _ => "schmied" }; public string Title => Kind switch { Road.Merchant => "HÄNDLER", Road.Shrine => "VERFLUCHTER SCHREIN", _ => "WANDERSCHMIED" }; }
/// <summary>Kind: 0 Gegenstand, 1 Schlüssel, 2 Edelstein, 3 Staub, 4 Wundertüte</summary>
sealed class Offer { public int Kind, Amount; public double Price; public Item? Item; public bool Sold; }

sealed partial class Game
{
    public const int EventStage = 5; public const double ShopTime = 45 * 60, CurseHp = 1.6, CurseAtk = 1.3;
    public RoadEvent? Event; public bool Cursed; bool _goblin; public int GoblinsSeen;
    double MinuteGold => Math.Max(S.GoldRate, 1.5 * Data.Scale(S.MaxStage)) * 60;

    void ResetEvents() { Event = null; Cursed = _goblin = false; }
    /// <summary>Nach einer gewonnenen Welle: Ist die Wartezeit um, passiert unterwegs etwas.</summary>
    void MaybeEvent()
    {
        if (Run != null || S.BestStage < EventStage || S.EventIn > 0 || Encounter < 1 || Encounter > Encounters - 3 || Event != null || Cursed) return;
        if (Pulse.Night && R.NextDouble() < .35) { Trigger(Road.Camp); return; }
        Trigger(R.Next(100) switch { < 26 => Road.Merchant, < 50 => Road.Shrine, < 70 => Road.Smith, _ => Road.Goblin });
    }
    public void Trigger(Road k)
    {
        S.EventIn = 420 + R.Next(360); S.Events++; if (k == Road.Goblin) { _goblin = true; return; }
        Event = new RoadEvent { Kind = k, X = Math.Min(T.W - 24, Lead + 34) }; _pause = k switch { Road.Shrine => 9, Road.Merchant => 6, Road.Camp => CampTime, _ => 5 }; Add(Vfx.Ring, Event.X, T.At(Event.X) + 1, 0xFFFFE27A, .6, 24); Play(Sfx.Chest);
        switch (k)
        {
            case Road.Merchant: Restock(); Say("Ein fahrender Händler! Seine Waren findest du 45 Minuten lang unter „Aufträge“", 0xFFFFD75E); break;
            case Road.Shrine: Say("Verfluchter Schrein: Klick ihn an für stärkere Monster und doppelte Beute", 0xFFD090FF); break;
            case Road.Camp: Say("Die Gruppe macht Rast am Lagerfeuer", 0xFFFFB060); break;
            default: Say("Ein Wanderschmied nimmt sich eure Ausrüstung vor", 0xFFFFB060); break;
        }
    }
    void TickEvent(double dt)
    {
        if (S.EventIn > 0) S.EventIn -= dt; if (S.ShopLeft > 0 && (S.ShopLeft -= dt) <= 0) { S.Shop.Clear(); Rev++; }
        Rested -= dt; if (Event is not { } e) return; e.Age += dt; if (e.Kind == Road.Camp) { TickCamp(e, dt); return; }
        if (e.Kind == Road.Smith && !e.Used && e.Age > 3.2) Forge(e); if (e.Kind == Road.Shrine && !e.Used && S.Set.AutoShrine && e.Age > 1.5) ClickEvent();
    }
    /// <summary>Verbessert das am schlechtesten bewertete getragene Stück der Gruppe um eine Seltenheit.</summary>
    void Forge(RoadEvent e)
    {
        e.Used = true; var it = S.Party.SelectMany(c => S.Heroes[c].Gear).Where(i => i != null && i.Rarity < RarityMax).OrderBy(i => i!.Rarity).ThenByDescending(i => i!.Level).FirstOrDefault();
        if (it == null) { S.Dust += 20 * (1 + S.MaxStage * .1); Say("Der Schmied findet nichts zu verbessern und schenkt euch Staub", 0xFFFFB060); return; }
        it.Rarity++; it.By = "Wanderschmied"; if (it.Rarity >= 4 && it.Power < 0) it.Power = R.Next(Data.Powers.Length); if (it.Affixes.Count < Data.MaxAffixes(it.Rarity)) AddAffix(it); S.BestRarity = Math.Max(S.BestRarity, it.Rarity);
        Burst(e.X - 8, T.At(e.X) + 10, 0xFFFFC040, 30); Add(Vfx.Pillar, e.X, T.At(e.X), Data.RarityColor[it.Rarity], .9, 7); Say($"Geschmiedet: {Data.ItemName(it)} ist jetzt {Data.Rarities[it.Rarity]}", Data.RarityColor[it.Rarity]); Play(Sfx.Rare); Changed();
    }
    /// <summary>Trifft der Zeiger etwas Anklickbares? Nur Händler, unbenutzter Schrein und Kobold.</summary>
    public bool EventAt(float x, float y)
    {
        if (Mobs.Any(m => m.Goblin && m.Alive && m.Spawn <= 0 && Math.Abs(m.X - x) < 14 && y > m.Y - 2 && y < m.Y + 28)) return true;
        return Event is { } e && (e.Kind == Road.Merchant && S.Shop.Count > 0 || e.Kind == Road.Shrine && !e.Used) && Math.Abs(e.X - x) < 14 && y > T.At(e.X) - 2 && y < T.At(e.X) + 30;
    }
    /// <summary>Klick auf Kobold, Schrein oder Händler. Wahr, wenn sich der Laden öffnen soll.</summary>
    public bool ClickEvent()
    {
        if (Mobs.FirstOrDefault(m => m.Goblin && m.Alive) is { } g)
        {
            if (g.HoldFree > 0) return false; g.HoldFree = 1.2; g.Stun = 1; Text(g, "ERWISCHT!", 0xFFFFE27A, 2); Burst(g.X, g.Y + 8, 0xFFFFD75E, 16); Play(Sfx.Chest); Hit(Heroes.FirstOrDefault(h => h.Alive) ?? Heroes[0], g, g.MaxHp * .15, false, 0xFFFFE27A, 1, false); return false;
        }
        if (Event is not { } e) return false; if (e.Kind == Road.Merchant) return S.Shop.Count > 0; if (e.Kind != Road.Shrine || e.Used) return false;
        e.Used = Cursed = true; _pause = Math.Min(_pause, 1.2); Add(Vfx.Pillar, e.X, T.At(e.X), 0xFFB050FF, 1, 10); foreach (var h in Heroes) Add(Vfx.Aura, h.X, h.Y, 0xFFB050FF, 1.2, 11); Shake = Math.Max(Shake, .3);
        Say("Verflucht! Schafft die Stufe für einen Schatz", 0xFFD090FF); Play(Sfx.Boss); return false;
    }
    void CurseReward()
    {
        if (!Cursed) return; S.CursesBeaten++; var it = Found(RollItem(Math.Max(S.Stage, S.MaxStage - 5), 2.5, 0, Lim(3)), true); Receive(it); AddGold(MinuteGold * 4); GainGem(1 + S.MaxStage / 25); S.Fame++; Say($"Fluch gebrochen: {Data.ItemName(it)}, ein Edelstein und 1 Ruhm", 0xFFD090FF); Play(Sfx.Rare);
    }
    // ---------- Lagerfeuer und Siegesjubel ----------
    public const double CampTime = 9, RestTime = 300, RestXp = 1.2, CheerTime = 1.7; public double Rested; bool _cheer;
    /// <summary>Platz am Feuer: abwechselnd rechts und links davon</summary>
    float? Camping(int i) => Event is { Kind: Road.Camp } e && _pause > .8 ? e.X + (i % 2 == 0 ? 1 : -1) * (25 + i / 2 * 17) : null;
    void TickCamp(RoadEvent e, double dt)
    {
        if (_pause <= .8 && e.Age > 2) { e.Used = true; if (_pause <= .05) Event = null; return; }
        foreach (var h in Heroes) h.Hp = Math.Min(h.MaxHp, Math.Max(h.Hp, 1) + h.MaxHp * .2 * dt); if (Rested < RestTime - 20 && e.Age > 3) { Rested = RestTime; Say("Ausgeruht: 5 Minuten lang 20 % mehr Erfahrung", 0xFFFFB060); }
        if (Visual && e.Age > 3 && R.NextDouble() < dt * .9) { var h = Heroes[R.Next(Heroes.Count)]; Texts.Add(new Floater { X = h.X + R.Next(-3, 4), Y = h.Y + 19, Text = R.Next(3) == 0 ? "ZZ" : "Z", Color = 0xFFB8C8FF }); }
        if (Visual && R.NextDouble() < dt * 9) Fx.Add(new Particle { X = e.X + R.Next(-3, 4), Y = T.At(e.X) + 6, Vx = R.Next(-4, 5), Vy = 14, G = -14, Life = 1.3, Max = 1.3, Color = 0xFFFFA040, Lit = true });
    }
    /// <summary>Nach einem Bosssieg hüpft die Gruppe kurz vor Freude, bevor es weitergeht</summary>
    void Cheer(double dt)
    {
        foreach (var h in Heroes) { if (!h.Alive) continue; if (h.Y <= T.At(h.X) + .3f && R.NextDouble() < dt * 6) { h.Vy = 48 + R.Next(24); if (R.Next(2) == 0) h.Lash(); } if (Visual && R.NextDouble() < dt * 5) Fx.Add(new Particle { X = h.X + R.Next(-9, 10), Y = h.Y + 24, Vx = R.Next(-24, 25), Vy = R.Next(20, 50), G = 60, Life = 1.3, Max = 1.3, Size = 2, Color = Data.RarityColor[R.Next(1, 10)] }); }
    }
    // ---------- Kobold ----------
    bool SpawnGoblin()
    {
        if (!_goblin) return false; _goblin = false; GoblinsSeen++; AddMob(Data.Goblin, Math.Min(T.W - 60, Lead + 70), false, false, ""); var m = Mobs[^1]; m.Goblin = true; m.Affix = -1; m.Cd = 11;
        Say("Ein Schatzkobold! Klick ihn an, bevor er entwischt", 0xFFFFD75E); Play(Sfx.Boss); Phase = Phase.Fight; PhaseT = 0; _fightT = _limit = 0; return true;
    }
    void GoblinTurn(Unit m, List<Unit> team, double dt)
    {
        m.HoldFree -= dt; if ((m.Cd -= dt) <= 0 || m.X > T.W - 12) { Mobs.Remove(m); Burst(m.X, m.Y + 8, 0xFFB57BF5, 24); Add(Vfx.Ring, m.X, m.Y + 1, 0xFFB57BF5, .5, 24); Say("Der Kobold ist entwischt", 0xFF9AA3B5); return; }
        float lead = team.Max(h => h.X); MoveTo(m, T.W, m.X - lead < 40 ? 25 : 13, dt);
    }
    void GoblinHit(Unit m) { if (R.NextDouble() < .35) { AddGold(MinuteGold * .04); if (Visual) Fx.Add(new Particle { Coin = true, X = m.X, Y = m.Y + 8, Vx = R.Next(-38, 39), Vy = R.Next(45, 105), G = 200, Life = 3, Max = 3, Color = 0xFFFFD75E, Size = 2 }); } }
    void GoblinLoot(Unit m)
    {
        S.Goblins++; double g = MinuteGold * 5; AddGold(g); GainGem(1 + S.MaxStage / 22); DropItem(m.X, m.Y, Found(RollItem(S.MaxStage, 2, 0, Lim(3)), true)); if (R.NextDouble() < .3) DropItem(m.X + 6, m.Y, Found(RollItem(S.MaxStage, 2, 0, 2))); Drops.Add(new Drop { Chest = true, X = Math.Min(T.W - 8, m.X + 8), Y = m.Y + 10, Vy = 70, Life = 25, Quality = 3 });
        Say($"Kobold gefasst! +{Fmt.N(g)} Gold und Beute", 0xFFFFD75E); Play(Sfx.Rare); Add(Vfx.Explosion, m.X, m.Y + 8, 0xFFFFD75E, .6, 22);
    }
    // ---------- Händler ----------
    void Restock()
    {
        double p = MinuteGold; var l = S.Shop = new(); int lv = S.MaxStage; for (int i = 0; i < 2; i++) { var it = RollItem(lv, 1.6, 0, Lim(R.NextDouble() < .25 ? 4 : 3)); l.Add(new Offer { Kind = 0, Item = it, Price = p * 9 * Math.Pow(1.9, it.Rarity - 3) }); }
        l.Add(Data.Open(S, "Dungeons") ? new Offer { Kind = 1, Amount = 1, Price = p * 12 } : new Offer { Kind = 3, Amount = (int)(60 * (1 + lv * .1)), Price = p * 5 }); l.Add(new Offer { Kind = 2, Amount = 2 + lv / 22, Price = p * 8 }); l.Add(new Offer { Kind = 4, Price = p * 6 });
        foreach (var o in l) o.Price = Math.Ceiling(o.Price); S.ShopLeft = ShopTime; Rev++;
    }
    /// <summary>Kauft ein Angebot. Rückgabe: Meldung oder null, wenn es nicht geht.</summary>
    public string? BuyOffer(Offer o)
    {
        if (o.Sold || S.Gold < o.Price || !S.Shop.Contains(o)) return null; S.Gold -= o.Price; o.Sold = true; S.Bought++; string r;
        switch (o.Kind)
        {
            case 0: r = Data.ItemName(o.Item!); Receive(o.Item!); o.Item = null; break; case 1: S.Keys += o.Amount; r = "Schlüssel"; break; case 2: GainGem(o.Amount); r = $"Edelstein der Stufe {o.Amount}"; break; case 3: S.Dust += o.Amount; r = $"{Fmt.N(o.Amount)} Staub"; break;
            default: double q = R.NextDouble(); if (q < .1 && Data.Open(S, "Tiere")) { FindPet(Heroes[0].X, Heroes[0].Y); r = "ein Haustier!"; } else if (q < .3) { var it = RollItem(S.MaxStage, 2, 0, Lim(4)); r = Data.ItemName(it) + "!"; Receive(it); } else if (q < .55) { AddGold(o.Price * 2); r = $"{Fmt.N(o.Price * 2)} Gold, doppelt zurück!"; } else if (q < .8) { double d = 80 * (1 + S.MaxStage * .12); S.Dust += d; r = $"{Fmt.N(d)} Staub"; } else r = "eine einzelne Socke"; r = "In der Wundertüte: " + r; break;
        }
        Play(Sfx.Chest); Changed(); return r;
    }
}
