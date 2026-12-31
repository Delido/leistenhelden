using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Was zu einer Freischaltung gezeigt wird, auf der Leiste wie im Menü</summary>
static class Unveil
{
    const string Anvil = ".222222.|22222222|11111111|...11...|...11...|..1111..|.111111.|........", Star = "...11...|...11...|.111111.|11wwww11|11wwww11|.111111.|...11...|...11...";
    static Sprite Place(Save s, string tab) => tab switch
    {
        "Training" => Tree.StatIcon(Stat.Atk, 0xFFFF8A6A), "Ruhm" or "Sterne" => Sprites.Small(Star, 0xFFFFE27A), "Schmiede" => Sprites.Small(Anvil, 0xFFA8B4D0), "Dungeons" => Sprites.Misc("key"), "Würfel" => Sprites.Misc("dust"),
        "Tiere" => Beast(0), "Prüfung" => Sprites.Misc("chest"), "Weltboss" => Foe(Data.Acts[0].Boss), _ => Sprites.Misc("chest")
    };
    static Sprite Beast(int p) => Sprites.Mob(Data.Pets[p].Sprite, Data.Pets[p].Hue, Data.Pets[p].Sat, Data.Pets[p].Light, 0); static Sprite Foe(MonsterDef d) => Sprites.Low(Sprites.Boss(d.Sprite, d.Hue, d.Sat, d.Light, 0), 44);
    public static Herald? Of(Save s, string key)
    {
        var p = key.Split(':'); if (p.Length != 2) return null; int n = int.TryParse(p[1], out int v) ? v : -1; const uint good = 0xFF7ED957, gold = 0xFFFFD65A;
        switch (p[0])
        {
            case "held" when n >= 0 && n < Data.Classes.Length: return new($"Neuer Held: {Data.Classes[n].Name}", "Wartet auf der Ersatzbank", good, Wear.Hero(s, n, 0));
            case "platz": return new("Neuer Gruppenplatz", $"{n} Helden kämpfen jetzt zusammen", good, Wear.Hero(s, s.Party[^1], 0));
            case "ort" when Array.Find(Data.Features, f => f.Tab == p[1]) is { Tab: not null } f: return new($"Neu: {f.Tab}", f.Hint, gold, Place(s, f.Tab));
            case "dungeon" when n >= 0 && n < Data.Dungeons.Length: return new($"Neuer Dungeon: {Data.Dungeons[n].Name}", "Schlüssel bereithalten!", Data.Dungeons[n].Color, Sprites.Misc("key"));
            case "akt" when n >= 0 && n < Data.Acts.Length: return new($"Akt {n + 1}: {Data.Acts[n].Name}", $"Akt {n} ist geschafft", gold, Sprites.Mob(Data.Acts[n].Mobs[0].Sprite, Data.Acts[n].Mobs[0].Hue, Data.Acts[n].Mobs[0].Sat, Data.Acts[n].Mobs[0].Light, 0));
            case "tier" when n >= 0 && n < Data.Pets.Length: return new($"Neues Haustier: {Data.Pets[n].Name}", $"+{Data.Pets[n].Bonus:0.#} % {Data.Stats[(int)Data.Pets[n].Stat].Name}", 0xFFF58AC4, Beast(n));
            case "weg" when n >= 0 && n < Data.Classes.Length: return new($"{Data.Classes[n].Name}: neuer Weg", "Zeit für eine Spezialisierung", gold, Wear.Hero(s, n, 0));
            case "fund" when n >= 0 && n < Data.Rarities.Length: var it = s.Bag.Concat(s.Heroes.SelectMany(h => h.Gear).OfType<Item>()).LastOrDefault(i => i.Rarity == n); return new($"Erster Fund: {Data.Rarities[n]}", it != null ? Data.ItemName(it) : "So etwas Gutes hattest du noch nie", Data.RarityColor[n], it != null ? Sprites.Icon(it) : Sprites.Misc("chest"));
            default: return null;
        }
    }
}

/// <summary>Kurze Funken über dem Menü. Mehrere dürfen gleichzeitig laufen, anders als auf der großen Bühne.</summary>
sealed class Sparks : FrameworkElement
{
    readonly List<(double At, double End, Action<DrawingContext, double> Paint)> _all = new(); double _now, _last = -1; bool _on; public int Count => _all.Count;
    public Sparks() { IsHitTestVisible = false; }
    public void Add(double end, Action<DrawingContext, double> paint) { if (_all.Count > 11) _all.RemoveAt(0); _all.Add((_now, end, paint)); if (!_on) { _on = true; _last = -1; CompositionTarget.Rendering += Step; } InvalidateVisual(); }
    void Step(object? s, EventArgs e) { double now = ((RenderingEventArgs)e).RenderingTime.TotalSeconds; if (_last >= 0) _now += Math.Min(.05, now - _last); _last = now; _all.RemoveAll(x => _now - x.At >= x.End); if (_all.Count == 0) Stop(); InvalidateVisual(); }
    public void Stop() { _all.Clear(); if (_on) { _on = false; CompositionTarget.Rendering -= Step; } InvalidateVisual(); }
    public void At(double t) { _now = t; InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) { foreach (var (at, end, paint) in _all) if (_now - at < end) paint(d, _now - at); }
}

sealed partial class Panel
{
    readonly Sparks _sparks = new(); public Sparks Sparks_ => _sparks; readonly Queue<Action> _shows = new(); Point? _press;
    // ---------- Was hat der Klick bewirkt? ----------
    readonly record struct Snap(int Tree, int Big, int Stars, int Signs, int Ups, int Skills, int Paths, int Owned, int Pets, int Gems, Item?[] Gear, double[] Purse);
    Snap Take() => new(S.Heroes.Sum(h => h.Tree.Sum()), S.Heroes.Sum(h => Enumerable.Range(0, Tree.Count).Count(n => Tree.Big(n) && h.Tree[n] > 0)), S.Stars.Sum(), Enumerable.Range(0, Stars.Signs.Length).Count(i => Stars.Done(S, i) == 25), S.Upgrades.Sum(), S.Heroes.Sum(h => h.Skills.Sum()), S.Heroes.Count(h => h.Path > 0), S.Owned.Count, S.Pet, S.Heroes.Sum(h => h.Gems.Sum(g => g % 100)), S.Heroes.SelectMany(h => h.Gear).ToArray(), [S.Gold, S.Dust, S.Fame, S.Keys]);
    Point Pointer()
    {
        if (_press is { } q) return q; if (Mouse.DirectlyOver is DependencyObject && IsMouseOver) return Mouse.GetPosition(_sparks); if (Keyboard.FocusedElement is FrameworkElement f && f.IsDescendantOf((Visual)_sparks.Parent)) return f.TranslatePoint(new Point(f.ActualWidth / 2, f.ActualHeight / 2), _sparks); return Mid;
    }
    /// <summary>Belohnt den Klick mit einem Effekt, der zu dem passt, was sich wirklich geändert hat</summary>
    void Cheer(Snap a, Snap b, Point at, HashSet<string> had, int[] paths, bool[] signs)
    {
        if (!Fancy) return;
        if (b.Owned > a.Owned && Data.Unlocks.FirstOrDefault(u => S.Has(u.Id) && !had.Contains(u.Id)) is { } un) { Grand(new(un.Name, un.Desc, 0xFFFFD65A, un.Skin >= 0 ? Wear.Hero(S, S.Party[0], 0, un.Skin) : Sprites.Small(StarBig, 0xFFFFE27A)), "FREIGESCHALTET"); return; }
        if (b.Paths > a.Paths && Enumerable.Range(0, paths.Length).Where(i => paths[i] == 0 && S.Heroes[i].Path > 0).Cast<int?>().FirstOrDefault() is { } c) { var w = Ways.Of(c, S.Heroes[c].Path); Grand(new(Ways.Name(c, S.Heroes[c].Path), w.Motto, w.Color, Wear.Hero(S, c, 0)), "NEUER WEG"); return; }
        if (b.Signs > a.Signs && Enumerable.Range(0, signs.Length).FirstOrDefault(i => !signs[i] && Stars.Done(S, i) == 25) is var sg) { Heaven(sg); return; }
        if (b.Big > a.Big) { Burst(at, 0xFFFFD65A, 2); Audio.Play(Sfx.Rare, S.Set.Sound); }
        else if (b.Tree > a.Tree) Burst(at, 0xFF8CE070, 1, b.Tree - a.Tree); else if (b.Stars > a.Stars) Burst(at, 0xFFBFD8FF, 1, b.Stars - a.Stars); else if (b.Ups > a.Ups) Burst(at, 0xFFFF9A5A, 1, b.Ups - a.Ups); else if (b.Skills > a.Skills) Burst(at, 0xFF8CC8FF, 1, b.Skills - a.Skills);
        else if (b.Pets != a.Pets && b.Pets >= 0) Hearts(at); else if (b.Gems > a.Gems) Burst(at, 0xFFB088FF, 1);
        else if (!_stage.Busy && Enumerable.Range(0, Math.Min(a.Gear.Length, b.Gear.Length)).Where(i => b.Gear[i] != null && b.Gear[i] != a.Gear[i]).Select(i => b.Gear[i]!).OrderByDescending(i => i.Rarity).FirstOrDefault() is { } it) Burst(at, Data.RarityColor[it.Rarity], it.Rarity >= 4 ? 2 : 1, 0, Sprites.Icon(it));
        if (!_stage.Busy) for (int i = 0; i < 4; i++) if (b.Purse[i] > a.Purse[i] + 1e-6) Payout(at, i, b.Purse[i] - a.Purse[i]);
    }
    /// <summary>Funken am Mauszeiger: Welle, Sterne und bei mehreren Punkten die Zahl</summary>
    void Burst(Point p, uint c, int size, int n = 0, Sprite? pic = null)
    {
        int seed = Environment.TickCount & 0xFFF, cnt = 26 + 34 * size; double len = .7 + .35 * size; if (size == 1) Audio.Play(Sfx.Level, S.Set.Sound);
        _sparks.Add(len, (d, t) =>
        {
            double f = Math.Clamp((len - t) / .4, 0, 1); if (size > 1) Rays(d, p.X, p.Y, 190 * Ease(t * 2.4), c, .7 * f, t); Glow(d, p.X, p.Y, 34 + 56 * size * Ease(t * 3), c, .75 * f); if (t < .14) Glow(d, p.X, p.Y, 50 * size, 0xFFFFFFFF, 1 - t / .14);
            for (int k = 0; k < size + 1; k++) { double w = t * 2.1 - k * .22; if (w is > 0 and < 1) Wave(d, p.X, p.Y, 24 + 80 * size * Ease(w), k == 0 ? 0xFFFFFFFF : c, 1 - w); }
            for (int i = 0; i < cnt; i++) { double w = Hash(i, seed) * Math.Tau, v = (40 + 90 * Hash(i, seed + 1)) * (size + .4), o = Ease(t / .6); Dot(d, p.X + Math.Cos(w) * v * o, p.Y + Math.Sin(w) * v * o - 30 * t + 130 * t * t, 4 + 4 * Hash(i, 6), i % 3 == 0 ? 0xFFFFFFFF : i % 3 == 1 ? c : Sprites.Mix(c, 0xFFFFE9A0, .5), 1 - t / (len * (.6 + .4 * Hash(i, 7)))); }
            if (pic != null) Icn(d, pic, p.X, p.Y - 46 * Ease(t * 2), 3 + 1.4 * Math.Pow(1 - Ease(t * 3), 2), Math.Max(0, 1 - t * 4), 0xFFFFFFFF, f); if (n > 0) Words(d, "+" + n, p.X, p.Y - 34 - 44 * Ease(t * 1.4), 26, Sprites.Mix(c, 0xFFFFFFFF, .4), f, 1 + .5 * Math.Pow(1 - Ease(t * 4), 2));
        });
    }
    void Hearts(Point p)
    {
        var h = Sprites.Small(".22..22.|22222222|22222222|11111111|.111111.|..1111..|...11...|........", 0xFFFF7AB0); Audio.Play(Sfx.Pet, S.Set.Sound);
        _sparks.Add(1.5, (d, t) => { Glow(d, p.X, p.Y, 90 * Ease(t * 3), 0xFFFF7AB0, .5 * (1 - t / 1.5)); for (int i = 0; i < 12; i++) { double u = t - i * .045; if (u > 0) Icn(d, h, p.X + (Hash(i, 2) - .5) * 170 * Ease(u * 1.4) + Math.Sin(u * 5 + i) * 8, p.Y - 130 * u * (.6 + Hash(i, 3)), 2 + 1.6 * Hash(i, 4), 0, 0xFFFFFFFF, Math.Clamp(1.3 - u * 1.1, 0, 1)); } });
    }
    /// <summary>Belohnungen fliegen in die Kasse. Schlüssel haben dort keinen Platz und steigen nur auf.</summary>
    void Payout(Point p, int kind, double n)
    {
        var s = kind switch { 0 => Sprites.Misc("coin"), 1 => Sprites.Misc("dust"), 2 => Sprites.Small(StarBig, 0xFFFFE27A), _ => Sprites.Misc("key") }; uint c = kind switch { 1 => 0xFFC78BFF, 3 => 0xFFFFD070, _ => 0xFFFFE27A }; double k = kind == 1 ? 1.5 : kind == 3 ? 2 : 3;
        var home = kind < 3 && _purse[kind] is { } pu && pu.IsDescendantOf((Visual)_sparks.Parent) ? pu.TranslatePoint(new Point(-16, 12), _sparks) : new Point(p.X, p.Y - 150); int cnt = kind == 3 ? (int)Math.Min(5, n) : 14; double y0 = p.Y - 30 - 34 * kind;
        _sparks.Add(1.75, (d, t) =>
        {
            for (int i = 0; i < cnt; i++) { double o = Ease(t / .35), f = Math.Clamp((t - .35 - i * .03) / .6, 0, 1); if (f >= 1) continue; f *= f; double w = Hash(i, kind + 20) * Math.Tau, r = 26 + 54 * Hash(i, kind + 30), x = p.X + Math.Cos(w) * r * o, y = p.Y + Math.Sin(w) * r * o; x += (home.X - x) * f + Math.Sin(f * Math.PI) * (Hash(i, 9) - .5) * 180; y += (home.Y - y) * f; Icn(d, s, x, y, k, 0, 0xFFFFFFFF, Math.Min(1, t * 8)); }
            double hit = t - .95; if (hit > 0) { Glow(d, home.X, home.Y, 26 + 60 * Ease(hit * 2), c, .9 * Math.Clamp(1 - hit / .7, 0, 1)); if (hit < .6) Wave(d, home.X, home.Y, 10 + 70 * Ease(hit * 1.6), 0xFFFFFFFF, 1 - hit / .6); }
            Words(d, "+" + Fmt.N(n), p.X, y0 - 40 * Ease(t), 24, c, Math.Clamp((1.5 - t) * 3, 0, 1));
        });
    }

    // ---------- Große Enthüllungen ----------
    /// <summary>Alles, was seit dem letzten Öffnen dazugekommen ist. Neue Orte warten, bis das Lager zu sehen ist.</summary>
    void Unwrap()
    {
        if (S.Fresh.Count == 0) return; if (!Fancy) { S.Fresh.Clear(); return; } var now = S.Fresh.Where(k => _tab == Ui.Camp || !k.StartsWith("ort:")).ToList(); if (now.Count == 0) return; S.Fresh.RemoveAll(now.Contains);
        foreach (string k in now) if (Unveil.Of(S, k) is { } h) { var spot = k.StartsWith("ort:") ? SpotOf(k[4..]) : null; _shows.Enqueue(() => { if (spot is { } r) Awaken(h, r); else Grand(h, k[..k.IndexOf(':')] switch { "held" => "NEUER HELD", "tier" => "NEUES HAUSTIER", "weg" => "BEREIT", "fund" => "SELTENER FUND", "akt" => "NEUES LAND", _ => "FREIGESCHALTET" }); }); }
        Next();
    }
    void Next() { if (!_stage.Busy && _shows.Count > 0) _shows.Dequeue()(); }
    /// <summary>Wo im Lager liegt dieser Bereich? In Kunst-Pixeln</summary>
    static Rect? SpotOf(string tab) => tab switch { "Schmiede" => new(4, 46, 94, 104), "Sterne" or "Ruhm" => new(292, 32, 60, 96), "Training" => new(128, 90, 48, 56), "Dungeons" or "Weltboss" or "Prüfung" => new(244, 94, 40, 66), "Würfel" => new(24, 154, 58, 50), _ => null };
    /// <summary>Für Prüfbilder: alle Funken auf einmal, mitten im Lauf</summary>
    public void Party_() { Burst(new(300, 300), 0xFF8CE070, 1, 3); Burst(new(620, 300), 0xFFFFD65A, 2); Burst(new(950, 300), Data.RarityColor[4], 2, 0, Sprites.Icon(0, 5)); Hearts(new(300, 600)); Payout(new(700, 620), 0, 12500); Payout(new(700, 620), 3, 3); _sparks.At(.42); } public void Heaven_(int s) => Heaven(s);
    public void Unwrap_(string key, bool camp) { if (Unveil.Of(S, key) is { } h) { if (camp && SpotOf(key[4..]) is { } r) Awaken(h, r); else Grand(h, "FREIGESCHALTET"); } }
    void Confetti(DrawingContext d, Point m, double u, uint c, int n)
    {
        uint[] cols = [c, 0xFFFFE27A, 0xFFFFFFFF, 0xFFFF8AC0, 0xFF8CE0FF]; if (u <= 0) return;
        for (int i = 0; i < n; i++) { double w = -Math.PI * (.06 + .88 * Hash(i, 11)), v = 240 + 560 * Hash(i, 12), o = 1 - Math.Exp(-u * 2.2), x = m.X + Math.Cos(w) * v * o + Math.Sin(u * 3 + i) * 12, y = m.Y + Math.Sin(w) * v * o * .8 + 170 * u * u; bool side = Math.Sin(u * 9 + i) > 0; double a = Math.Clamp(2.6 - u, 0, 1); if (a > .02) d.DrawRectangle(Ink(cols[i % 5], a), null, new Rect(Math.Round(x / 2) * 2, Math.Round(y / 2) * 2, side ? 10 : 5, side ? 5 : 10)); }
    }
    /// <summary>Die große Karte: erst ein Umriss, dann Blitz, Strahlen, Bild und Name</summary>
    void Grand(Herald h, string word)
    {
        if (!Fancy) return; var m = Mid; const double boom = .55; double k = Math.Clamp(Math.Floor(250.0 / Math.Max(h.Pic.H, h.Pic.W * .8)), 2, 16); Audio.Play(Sfx.Unlock, S.Set.Sound);
        _stage.Run(3.1, (d, t) =>
        {
            Dark(d, Math.Min(.84, t * 4)); double u = t - boom;
            if (u < 0) { double g = t / boom; Glow(d, m.X, m.Y, 60 + 130 * g, h.Color, g * .8); for (int i = 0; i < 70; i++) { double w = i * 2.4 + t * 3, r = 420 * (1 - (t * 1.5 + Hash(i, 1)) % 1); Dot(d, m.X + Math.Cos(w) * r, m.Y + Math.Sin(w) * r, 5, Sprites.Mix(h.Color, 0xFFFFFFFF, Hash(i, 2)), g); } Icn(d, h.Pic, m.X + (Hash((int)(t * 50), 1) - .5) * 12 * g, m.Y, k * .9, 1, 0xFF05030A, g); return; }
            double a = Math.Clamp(u * 5, 0, 1); Rays(d, m.X, m.Y, 430 * Ease(u * 2), h.Color, .6 * a, u * .45); Rays(d, m.X, m.Y, 260 * Ease(u * 2), 0xFFFFFFFF, .3 * a, -u * .6); Glow(d, m.X, m.Y, 210, h.Color, .7 * a); for (int i = 0; i < 4; i++) { double w = u * 1.2 - i * .14; if (w is > 0 and < 1) Wave(d, m.X, m.Y, 520 * Ease(w), i % 2 == 0 ? h.Color : 0xFFFFFFFF, 1 - w); }
            Icn(d, h.Pic, m.X, m.Y + Math.Sin(u * 3) * 5, k * (1 + .6 * Math.Pow(1 - Ease(u * 3), 2)), Math.Max(0, 1 - u * 3)); Confetti(d, m, u, h.Color, 130); if (u < .2) Dark2(d, 1 - u / .2);
            Words(d, word, m.X, m.Y - 232, 44, 0xFFFFE8B0, a, 1 + .4 * Math.Pow(1 - Ease(u * 3), 2)); Band(d, m, m.Y + 118, 106, a, h.Color); Words(d, h.Title, m.X, m.Y + 124, 34, Sprites.Mix(h.Color, 0xFFFFFFFF, .35), Math.Clamp((u - .15) * 5, 0, 1)); Words(d, h.Text, m.X, m.Y + 180, 18, 0xFFF4EEE4, Math.Clamp((u - .3) * 5, 0, 1));
        });
    }
    /// <summary>Ein Ort im Lager erwacht: Das Lager wird dunkel, ein Lichtstrahl fällt auf den neuen Platz</summary>
    void Awaken(Herald h, Rect r)
    {
        r.Scale(4, 4); var m = new Point(r.X + r.Width / 2, r.Y + r.Height / 2); double foot = r.Bottom; bool up = foot > 640; var say = new Point(Math.Clamp(m.X, 470, 970), up ? r.Y - 150 : foot + 14); if (say.Y > 720) say.Y = 720; if (say.Y < 90) say.Y = 90; Audio.Play(Sfx.Unlock, S.Set.Sound);
        _stage.Run(3.4, (d, t) =>
        {
            double open = Ease((t - .35) / .5), a = Math.Clamp(t * 4, 0, 1); var hole = new RadialGradientBrush { Center = new(m.X, m.Y), GradientOrigin = new(m.X, m.Y), RadiusX = 60 + r.Width * .95 * open + 1, RadiusY = 60 + r.Height * .95 * open + 1, MappingMode = BrushMappingMode.Absolute }; hole.GradientStops.Add(new(C(0x0005040A), .55)); hole.GradientStops.Add(new(C((uint)(205 * a) << 24 | 0x05040A), 1)); hole.Freeze(); d.DrawRectangle(hole, null, new Rect(0, 0, Math.Max(1440, _stage.ActualWidth), Math.Max(900, _stage.ActualHeight)));
            double half = r.Width * .52 * open; if (half > 1) { var g = new LinearGradientBrush(new GradientStopCollection { new(C(h.Color & 0xFFFFFF), 0), new(C(0x70000000 | h.Color & 0xFFFFFF), .3), new(C(0x90FFFFFF), .5), new(C(0x70000000 | h.Color & 0xFFFFFF), .7), new(C(h.Color & 0xFFFFFF), 1) }, 0); g.Freeze(); d.PushOpacity(Math.Clamp(1.9 - t * .55, .2, .75)); d.DrawRectangle(g, null, new Rect(m.X - half, 0, half * 2, foot)); d.Pop(); }
            double u = t - .5; if (u < 0) return; for (int i = 0; i < 3; i++) { double w = u * 1.1 - i * .17; if (w is > 0 and < 1) Wave(d, m.X, foot - 20, 380 * Ease(w), i % 2 == 0 ? h.Color : 0xFFFFFFFF, 1 - w); } if (u < .2) Glow(d, m.X, m.Y, 330, 0xFFFFFFFF, 1 - u / .2);
            for (int i = 0; i < 70; i++) { double q = (u * (.35 + .4 * Hash(i, 3)) + Hash(i, 4)) % 1; Dot(d, m.X + (Hash(i, 5) - .5) * r.Width * 1.1 + Math.Sin(q * 9 + i) * 8, foot - q * (r.Height + 60), 4 + 4 * Hash(i, 6), i % 3 == 0 ? 0xFFFFFFFF : h.Color, Math.Sin(q * Math.PI) * Math.Min(1, u * 3)); } Confetti(d, m, u, h.Color, 90);
            double b = Math.Clamp((u - .1) * 5, 0, 1); Band(d, say, say.Y, 112, b, h.Color); Words(d, h.Title, say.X, say.Y + 6, 40, 0xFFFFE8B0, b, 1 + .4 * Math.Pow(1 - Ease((u - .1) * 3), 2)); Words(d, h.Text, say.X, say.Y + 72, 18, 0xFFF4EEE4, Math.Clamp((u - .35) * 5, 0, 1));
        });
    }
    /// <summary>Ein Sternbild ist vollendet: Seine Sterne gehen einzeln auf, Linien verbinden sie, dann strahlt das ganze Bild</summary>
    void Heaven(int sign)
    {
        if (!Fancy) return; var g = Stars.Signs[sign]; var m = Mid; m.Y -= 30; var pts = g.Points.Split(' ').Select(x => x.Split(',')).Select(q => new Point(m.X + (double.Parse(q[0]) - 50) * 4.2, m.Y + (double.Parse(q[1]) - 52) * 3.6)).ToArray(); var star = Sprites.Small(StarBig, 0xFFFFE9A0); const double boom = 1.35; Audio.Play(Sfx.Unlock, S.Set.Sound);
        _stage.Run(boom + 2.6, (d, t) =>
        {
            Dark(d, Math.Min(.88, t * 4)); double u = t - boom, a = Math.Clamp(u * 4, 0, 1); for (int i = 0; i < 90; i++) Dot(d, m.X + (Hash(i, 1) - .5) * 1100, m.Y + (Hash(i, 2) - .5) * 700, 3, 0xFFFFFFFF, .5 * (.5 + .5 * Math.Sin(t * 3 + i)) * Math.Min(1, t * 2)); if (u > 0) { Rays(d, m.X, m.Y, 460 * Ease(u * 2), g.Color, .5 * a, u * .3); Glow(d, m.X, m.Y, 330, g.Color, .5 * a); }
            for (int i = 1; i < 8; i++) { var (p, q) = (pts[g.Links[i] - '0'], pts[i]); double f = Ease((t - .15 - i * .13) / .25); for (double z = 0; z < f; z += .035) Dot(d, p.X + (q.X - p.X) * z, p.Y + (q.Y - p.Y) * z, u > 0 ? 6 : 4, u > 0 ? 0xFFFFFFFF : g.Color, .9); }
            for (int i = 0; i < pts.Length; i++) { double b = t - .1 - i * .13; if (b <= 0) continue; if (b < .3) Wave(d, pts[i].X, pts[i].Y, 10 + 200 * b, g.Color, 1 - b / .3); Glow(d, pts[i].X, pts[i].Y, 34 + 6 * Math.Sin(t * 5 + i), g.Color, .9); Icn(d, star, pts[i].X, pts[i].Y, 4 + 3 * Math.Pow(1 - Ease(b * 3), 2), Math.Max(0, 1 - b * 4)); }
            if (u <= 0) return; if (u < .2) Dark2(d, 1 - u / .2); for (int i = 0; i < 4; i++) { double w = u * 1.2 - i * .14; if (w is > 0 and < 1) Wave(d, m.X, m.Y, 560 * Ease(w), i % 2 == 0 ? g.Color : 0xFFFFFFFF, 1 - w); } Confetti(d, m, u, g.Color, 90); Words(d, "STERNBILD VOLLENDET", m.X, m.Y - 296, 42, 0xFFFFE8B0, a, 1 + .4 * Math.Pow(1 - Ease(u * 3), 2)); Band(d, m, m.Y + 206, 112, a, g.Color); Words(d, $"{g.Name}: {g.Power}", m.X, m.Y + 212, 34, Sprites.Mix(g.Color, 0xFFFFFFFF, .4), a); Words(d, g.Desc, m.X, m.Y + 270, 18, 0xFFF4EEE4, Math.Clamp((u - .3) * 5, 0, 1));
        });
    }
}
