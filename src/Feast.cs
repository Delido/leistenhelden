using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Leistenhelden;

/// <summary>Ein Fest im Kalender. Gold und Xp sind Faktoren, Luck kommt zum Beuteglück dazu.</summary>
sealed record Feast(string Id, string Name, string Look, string Perk, uint Color, Func<int, (DateTime From, DateTime To)> When, double Gold = 1, double Xp = 1, double Luck = 0);
/// <summary>Ein Geschenk, das heute bereitliegt. Der Schlüssel gehört zum Datum, deshalb gibt es jedes nur einmal.</summary>
sealed record Gift(string Key, string Name, bool Big, int Day);

static class Feasts
{
    static Func<int, (DateTime, DateTime)> Fix(int m, int d, int m2, int d2) => y => (new(y, m, d), new(m2 < m ? y + 1 : y, m2, d2));
    public static readonly Feast[] All =
    [
        new("neujahr", "Jahreswechsel", "Feuerwerk über der Leiste, am dichtesten um Mitternacht", "+25 % Gold", 0xFFFFD75E, Fix(12, 31, 1, 3), Gold: 1.25),
        new("valentin", "Valentinstag", "Herzen und Rosen", "+25 % Erfahrung", 0xFFFF7AA8, Fix(2, 12, 2, 15), Xp: 1.25),
        new("ostern", "Ostern", "Bunte Eier am Wegrand", "+25 % Beuteglück", 0xFF9CE070, y => (Easter(y).AddDays(-3), Easter(y).AddDays(1)), Luck: 25),
        new("sommer", "Sommerfest", "Lampions und Glühwürmchen", "+25 % Gold", 0xFFFFB040, Fix(6, 20, 6, 24), Gold: 1.25),
        new("halloween", "Halloween", "Kürbisse und Fledermäuse", "+25 % Beuteglück", 0xFFFF8A30, Fix(10, 25, 11, 1), Luck: 25),
        new("weihnachten", "Weihnachten", "Schnee, Lichterketten und Tannen", "+15 % Erfahrung", 0xFF7DD8F0, Fix(12, 1, 12, 26), Xp: 1.15),
    ];
    /// <summary>Ostersonntag nach dem gregorianischen Kalender</summary>
    public static DateTime Easter(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451, n = h + l - 7 * m + 114; return new(y, n / 31, n % 31 + 1);
    }
    public static Feast? At(DateTime now) => All.FirstOrDefault(f => new[] { now.Year - 1, now.Year }.Any(y => f.When(y) is var (a, b) && now.Date >= a && now.Date <= b));
    /// <summary>Das nächste Fest, das noch nicht angefangen hat</summary>
    public static (Feast F, DateTime From) Next(DateTime now) => All.SelectMany(f => new[] { now.Year, now.Year + 1 }.Select(y => (f, f.When(y).From))).Where(x => x.From > now.Date).MinBy(x => x.From);
    public static Gift? GiftAt(DateTime now) => At(now) switch
    {
        null => null,
        { Id: "weihnachten" } when now.Day < 24 => new($"tuer-{now:yyyy-MM-dd}", $"Türchen {now.Day}", false, now.Day),
        { Id: "weihnachten" } => new($"weihnachten-{now.Year}", "Weihnachtsgeschenk", true, 0),
        { Id: "neujahr" } when now.Month == 12 => new($"silvester-{now.Year}", "Silvestertüte", false, 0),
        { Id: "neujahr" } => new($"neujahr-{now.Year}", "Neujahrstruhe", true, 0),
        { Id: "ostern" } => new($"ostern-{now.Year}", "Osternest", true, 0),
        { Id: "valentin" } => new($"valentin-{now.Year}", "Pralinenschachtel", true, 0),
        { Id: "sommer" } => new($"sommer-{now.Year}", "Picknickkorb", true, 0),
        var f => new($"{f.Id}-{now.Year}", "Kürbis voller Beute", true, 0),
    };
    /// <summary>Wie viel Feuerwerk gerade steigt: 0 keins, 1 ab und zu, 2 am Silvesterabend, 3 um Mitternacht</summary>
    public static int Rockets(DateTime n) => At(n)?.Id != "neujahr" ? 0 : n.Month == 12 ? n.Hour >= 18 ? 2 : 1 : n.Day == 1 && n.Hour == 0 && n.Minute < 15 ? 3 : n.Day == 1 && n.Hour < 3 ? 2 : 1;
}

sealed partial class Game
{
    static readonly DateTime? Fake = DateTime.TryParse(Environment.GetEnvironmentVariable("TD_HEUTE"), System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null; static readonly DateTime Born = DateTime.Now;
    /// <summary>Ortszeit für die Feste. Simulation und Tests sollen nicht vom Datum abhängen, dort ist ohne eigene Uhr ein gewöhnlicher Tag.</summary>
    public Func<DateTime>? Calendar; public DateTime Now => Calendar?.Invoke() ?? (Fake is { } f ? f + (DateTime.Now - Born) : Visual && !Save.Test ? DateTime.Now : new DateTime(2026, 9, 9, 12, 0, 0));
    public Feast? Feast; int _year;
    public Gift? GiftNow => Feasts.GiftAt(Now) is { } g && !S.Gifts.Contains(g.Key) ? g : null;
    /// <summary>Einmal je Sekunde: Welches Fest ist gerade, und beginnt ein neues Jahr?</summary>
    void FeastDay()
    {
        var now = Now; var was = Feast; Feast = Feasts.At(now); if (was != Feast) Rev++; int day = now.Year * 10000 + now.Month * 100 + now.Day; bool turned = _year > 0 && now.Year == _year + 1; _year = now.Year;
        if (turned && Visual) { Heralded?.Invoke(new("FROHES NEUES JAHR!", $"Willkommen in {now.Year}. In den Aufträgen wartet die Neujahrstruhe.", 0xFFFFD75E, Sprites.Misc("chest"))); Play(Sfx.Unlock); S.FeastDay = day; Rev++; return; }
        if (S.FeastDay == day || Feast == null) return; S.FeastDay = day; Rev++; if (GiftNow is { } g) Say($"{Feast.Name}: {g.Name} liegt bei den Aufträgen", Feast.Color);
    }
    /// <summary>Packt das heutige Geschenk aus und sagt, was drin war</summary>
    public string? OpenGift()
    {
        if (GiftNow is not { } g) return null; S.Gifts.Add(g.Key); while (S.Gifts.Count > 80) S.Gifts.RemoveAt(0); double gold = MinuteGold * (g.Big ? 20 : 5); AddGold(gold); var l = new List<string> { $"{Fmt.N(gold)} Gold" };
        if (g.Big) { var it = RollItem(S.MaxStage, 2, 0, Lim(3)); Receive(it); l.Add(Data.ItemName(it)); for (int i = 0; i < 2; i++) GainGem(1 + S.MaxStage / 30); l.Add("2 Edelsteine"); S.Keys++; l.Add("1 Schlüssel"); S.Fame += 2; l.Add("2 Ruhm"); }
        else switch (g.Day % 3) { case 0: GainGem(1 + S.MaxStage / 30); l.Add("1 Edelstein"); break; case 1: S.Keys++; l.Add("1 Schlüssel"); break; default: double d = 40 * (1 + S.MaxStage * .12); S.Dust += d; l.Add($"{Fmt.N(d)} Staub"); break; }
        Play(Sfx.Rare); Changed(); return $"{g.Name}: {string.Join(", ", l)}";
    }
}

sealed partial class Panel
{
    string? _gift;
    static readonly System.Globalization.CultureInfo De = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    string NextFeast() { var (f, at) = Feasts.Next(G.Now); return $"Nächstes Fest: {f.Name} ab {at.ToString("d. MMMM", De)}"; }
    /// <summary>Was gerade gefeiert wird, oben auf der Auftragsseite</summary>
    FrameworkElement FeastBox(Feast f)
    {
        var g = G.GiftNow; var pic = new Border { Child = Pic(Festive.Icon(f.Id), 5), Width = 76, Height = 76, VerticalAlignment = VerticalAlignment.Center, Background = B(Ui.Pit) }; var tx = V(T(f.Name, 18, B(f.Color), true), T($"{f.Look}. Solange gefeiert wird: {f.Perk}.", 13, Dim, false, 2), T(_gift ?? (g != null ? $"Für dich: {g.Name}" : "Dein Geschenk hast du schon ausgepackt."), 14, _gift != null ? Good : Txt, g != null, 5), T(NextFeast(), 12, Dim, false, 3)); tx.VerticalAlignment = VerticalAlignment.Center;
        FrameworkElement go = new Border(); if (g != null) { var b = Btn("Auspacken", () => Do(() => _gift = G.OpenGift()), true); AutomationProperties.SetName(b, "Geschenk auspacken"); b.VerticalAlignment = VerticalAlignment.Center; go = b; } var x = Box(Cols(14, (Px(76), pic), (Star(), tx), (GridLength.Auto, go)), 12); x.Margin = new Thickness(0, 0, 0, 14); return x;
    }
}

/// <summary>Schmuck für die Festtage. Alles ist gerechnet und hängt nur von der Zeit ab, das Spiel selbst merkt nichts davon.</summary>
static unsafe class Festive
{
    static double Rnd(int a, int b) => Sculpt.Hash(a * 31 + 11, b * 17 + 5);
    sealed record Prop(string[] G, params (char C, uint V)[] Pal) { public int W => G[0].Length; public int H => G.Length; public uint Of(char c) { foreach (var (k, v) in Pal) if (k == c) return v; return 0; } }
    static readonly Prop Pumpkin = new(["....g....", "..oOgOo..", ".oOOOOOo.", "oOyOOOyOo", "oOyyOyyOo", "oOOOOOOOo", "oOyOyOyOo", "oOOyyyOOo", ".ooooooo."], ('g', 0xFF5A8A3C), ('o', 0xFFB8541C), ('O', 0xFFF08A2C), ('y', 0xFFFFE87A));
    static readonly Prop Rocket = new(["..r..", ".rrr.", ".wbw.", ".wbw.", ".wbw.", ".rrr.", "..s..", "..s..", ".gsg.", ".gsg.", ".ggg."], ('r', 0xFFE84A58), ('w', 0xFFF4F0FF), ('b', 0xFF4F8CF0), ('s', 0xFFB08850), ('g', 0xFF3C8A5C));
    static readonly Prop Fir = new([".....y.....", "....yYy....", ".....g.....", "....gGg....", "...gGrGg...", "....gGg....", "...gbGGg...", "..gGGGyGg..", "...gGGGg...", "..gGrGGGg..", ".gGGGGbGGg.", "gGyGGGGGrGg", ".....t.....", ".....t....."], ('y', 0xFFFFE27A), ('Y', 0xFFFFFFFF), ('g', 0xFF23684A), ('G', 0xFF36906A), ('r', 0xFFFF5A6A), ('b', 0xFF6AB8FF), ('t', 0xFF6A4630));
    static readonly Prop Snowman = new(["..kkk..", "..kkk..", ".kkkkk.", "..www..", ".wkwkw.", ".wwoww.", "..rrr..", ".wwwrw.", "wwwkwww", "wwwwwww", "wwwkwww", ".wwwww."], ('k', 0xFF2C3048), ('w', 0xFFEAF4FF), ('o', 0xFFFF9A40), ('r', 0xFFE04A5A));
    static readonly Prop Parcel = new(["..y...y..", "...yyy...", "rrrryrrrr", "RRRRyRRRR", "rrrryrrrr", "rrrryrrrr", "rrrryrrrr", "RRRRyRRRR"], ('y', 0xFFFFE27A), ('r', 0xFFD84458), ('R', 0xFF9C2A44));
    static readonly Prop Heart = new([".hh.hh.", "hwhhhhh", "hhhhhhH", ".hhhhH.", "..hhH..", "...H..."], ('h', 0xFFFF5A88), ('H', 0xFFC83466), ('w', 0xFFFFD8E8));
    static readonly Prop Rose = new([".rRr.", "rRrRr", ".rRr.", "..g..", ".gg..", "..gg.", "..g..", "..g.."], ('r', 0xFFE8405C), ('R', 0xFFA8243C), ('g', 0xFF4C9A54));
    static readonly Prop Lamp = new([".kkk.", "oOOOo", "OOyOO", "OyyyO", "OOyOO", "oOOOo", ".kkk."], ('k', 0xFF5A3A2C), ('o', 0xFFD86A2C), ('O', 0xFFFFA040), ('y', 0xFFFFF0B0));
    static readonly Prop BatA = new(["k.......k", "kk.k.k.kk", ".kkkkkkk.", "...kkk...", "....k...."], ('k', 0xFF7A62A8)), BatB = new([".........", "...k.k...", ".kkkkkkk.", "kk.kkk.kk", "k...k...k"], ('k', 0xFF7A62A8));
    static readonly Prop[] Eggs = new (uint A, uint B)[] { (0xFFFF8AA8, 0xFFFFF0B0), (0xFF7CC8FF, 0xFFFFFFFF), (0xFFB8E078, 0xFF6A9C50), (0xFFC89CFF, 0xFFFFE27A), (0xFFFFC860, 0xFFFF7A60) }.Select(e => new Prop(["..aa..", ".awaa.", "aaaaaa", "bababa", "ababab", "aaaaaa", ".aaaa."], ('a', e.A), ('b', e.B), ('w', 0xFFFFFFFF))).ToArray();
    static readonly uint[] Bright = [0xFFFFD75E, 0xFFFF6A7A, 0xFF7DE8F2, 0xFF9CE070, 0xFFC88CFF, 0xFFFF9A50];

    public static Sprite Icon(string id) { var p = id switch { "neujahr" => Rocket, "valentin" => Heart, "ostern" => Eggs[0], "sommer" => Lamp, "halloween" => Pumpkin, _ => Fir }; return Sprites.Once("fest" + id, p.W, p.H, p.G.SelectMany(r => r.Select(p.Of)).ToArray()); }
    static double Wrap(double x, double w) => x - Math.Floor(x / w) * w;
    static void Put(Canvas c, Prop p, int x, int y, int s, double a) { for (int j = 0; j < p.H; j++) for (int i = 0; i < p.W; i++) if (p.Of(p.G[j][i]) is not 0 and var v) c.Rect(x + (i - p.W / 2) * s, y - (p.H - j) * s, s, s, v, a); }

    /// <summary>Hinter den Figuren. n = Ortszeit, a = wie deutlich (0 bis 1), full = mit Leuchten und Partikeln</summary>
    public static void Draw(Canvas c, Terrain t, Feast f, DateTime n, double time, double a, bool full, double roll = 0)
    {
        int s = t.Scale; double w = t.W, h = t.GroundY / (double)s; int PX(double x) => (int)Math.Round(x * s); int PY(double y) => t.GroundY - (int)Math.Round(y * s); double At(double x) => t.At((float)x);
        void Ground(int gap, int seed, Action<int, double, int, int> put) { for (int i = Math.Max(0, (int)(roll / gap) - 1); i * gap - roll < w + 20; i++) { double x = i * gap + 14 + Rnd(i, seed) * (gap - 28) - roll; if (x > -20 && x < w + 20) put(i, x, PX(x), PY(At(x))); } }
        void Chain(int gap, double top, Action<int, int, int> bulb) { for (int i = (int)(roll / gap) - 1; i * gap - roll < w; i++) { if (i < 0) continue; double x0 = i * gap + 6 - roll; for (int k = 0; k <= gap; k++) { double u = k / (double)gap, x = x0 + k; if (x >= w) break; double y = Math.Min(top, h - 6) - Math.Sin(u * Math.PI) * 5; c.Rect(PX(x), PY(y), s, s, 0xFF3A3450, .8 * a); if (k % 8 == 4) bulb(i * gap / 8 + k / 8, PX(x), PY(y)); } double g = At(x0); c.Rect(PX(x0), PY(Math.Min(top, h - 6)), s, PY(g) - PY(Math.Min(top, h - 6)), 0xFF4A3A3C, .85 * a); } }
        switch (f.Id)
        {
            case "neujahr":
                Ground(150, 1, (i, _, x, y) => Put(c, Rocket, x, y, s, a)); int lots = Feasts.Rockets(n) switch { 3 => Math.Max(6, (int)(w / 50)), 2 => Math.Max(1, (int)(w / 420)), _ => 1 }; double every = Feasts.Rockets(n) switch { 3 => 2.4, 2 => 5.5, _ => 16 }; for (int k = 0; k < lots; k++) Shell(c, t, k, time, every, w, h, a, full); break;
            case "valentin":
                Ground(95, 2, (_, _, x, y) => Put(c, Rose, x, y, s, a)); for (int i = 0; i < w / 60; i++) { double life = 7 + 4 * Rnd(i, 3), q = time / life + Rnd(i, 4); int turn = (int)q; double u = q - turn, x = Rnd(i, turn * 7 + 5) * w + Math.Sin(time * 1.3 + i) * 3, y = 6 + u * (h - 14), fade = Math.Min(1, Math.Min(u * 6, (1 - u) * 4)) * a * .75; Put(c, Heart, PX(x), PY(y), i % 3 == 0 ? s : Math.Max(1, s - 1), fade); } break;
            case "ostern": Ground(48, 6, (i, _, x, y) => { Put(c, Eggs[(i * 3 + 1) % Eggs.Length], x, y, s, a); if (i % 3 == 0) Put(c, Eggs[(i + 3) % Eggs.Length], x + 6 * s, y, s, a); for (int k = -4; k < 5; k++) c.Rect(x + k * 2 * s, y - (k & 1) * s - s, s, 2 * s, 0xFF6AB04C, a); }); break;
            case "sommer":
                Chain(84, 40, (i, x, y) => { if (i % 2 == 0) { if (full) c.Glow(x, y + 5 * s, 9, 9, s, 0xFFFFB050, (.16 + .05 * Math.Sin(time * 2 + i)) * a); Put(c, Lamp, x, y + 8 * s, s, a); } }); if (full) for (int i = 0; i < w / 30; i++) { double x = Wrap(Rnd(i, 8) * w + Math.Sin(time * .5 + i * 2) * 9 - roll * .8, w), y = 5 + Rnd(i, 9) * 20 + Math.Sin(time * .8 + i) * 3, b = Math.Max(0, Math.Sin(time * 1.6 + i * 2.4)); c.Glow(PX(x), PY(y), 3, 3, s, 0xFFD8FF70, .5 * b * a); c.Rect(PX(x), PY(y), s, s, 0xFFF0FFA0, b * a); } break;
            case "halloween":
                Ground(82, 10, (i, _, x, y) => { if (full) c.Glow(x, y - 4 * s, 12, 9, s, 0xFFFF9030, (.22 + .07 * Math.Sin(time * 7 + i * 3)) * a); Put(c, Pumpkin, x, y, s, a); });
                for (int i = 0; i < Math.Max(2, w / 130); i++) { double v = 14 + 9 * Rnd(i, 11), x = (Rnd(i, 12) * w + time * v * (i % 2 == 0 ? 1 : -1)) % (w + 30); if (x < 0) x += w + 30; double y = h * (.55 + .3 * Rnd(i, 13)) + Math.Sin(time * 1.7 + i) * 3; Put(c, (int)(time * 7 + i) % 2 == 0 ? BatA : BatB, PX(x - 15), PY(y), s, .85 * a); } break;
            default:
                Chain(72, 34, (i, x, y) => { uint v = Bright[i % 4]; double on = .55 + .45 * Math.Sin(time * 2.2 + i * 1.7); if (full) c.Glow(x, y + s, 5, 5, s, v, .35 * on * a); c.Rect(x, y + s, s, 2 * s, v, (.5 + .5 * on) * a); });
                Ground(76, 14, (i, _, x, y) => { switch (i % 4) { case 1: Put(c, Snowman, x, y, s, a); break; case 3: Put(c, Parcel, x, y, s, a); break; default: Put(c, Fir, x, y, s, a); break; } });
                for (int i = 0; i < (full ? w / 7 : w / 20); i++) { double v = 5 + 6 * Rnd(i, 15), y = h - (time * v + Rnd(i, 16) * h) % h, x = Wrap(Rnd(i, 17) * w + Math.Sin(time * .7 + i) * 4 + time * 1.5 - roll * .7, w); if (y > At(x)) c.Rect(PX(x), PY(y), s, s, 0xFFF4FAFF, (.5 + .4 * Rnd(i, 18)) * a); } break;
        }
    }
    /// <summary>Eine Rakete: steigt, platzt und rieselt herunter</summary>
    static void Shell(Canvas c, Terrain t, int k, double time, double every, double w, double h, double a, bool full)
    {
        double q = time / every + Rnd(k, 21); int turn = (int)q; double u = (q - turn) * every - Rnd(k, turn + 40) * (every - 2.2); if (u is < 0 or > 2.2) return; int s = t.Scale, id = k * 977 + turn; double x = 12 + Rnd(id, 22) * (w - 24), top = h * (.6 + .16 * Rnd(id, 23)), size = h * (.26 + .12 * Rnd(id, 24)); uint v = Bright[(int)(Rnd(id, 25) * Bright.Length) % Bright.Length], v2 = Bright[(int)(Rnd(id, 26) * Bright.Length) % Bright.Length]; int PX(double e) => (int)Math.Round(e * s); int PY(double e) => t.GroundY - (int)Math.Round(e * s);
        if (u < .7) { double e = 1 - Math.Pow(1 - u / .7, 2), y = t.At((float)x) + (top - t.At((float)x)) * e; for (int i = 0; i < 7; i++) c.Rect(PX(x + Math.Sin(i + time * 20) * .4), PY(y - i * 1.4), s, s, i < 2 ? 0xFFFFF4D0 : 0xFFFFA040, (1 - i / 7.0) * a); return; }
        double b = u - .7, open = 1 - Math.Exp(-b * 4.2), fade = Math.Clamp((1.5 - b) / .6, 0, 1) * a; if (full && b < .5) c.Glow(PX(x), PY(top), size * 1.5, size * 1.3, s, v, .4 * (1 - b / .5) * a); int rays = 18 + id % 3 * 4; bool ring = id % 4 == 0;
        for (int i = 0; i < rays; i++) for (int e = ring ? 1 : 0; e < 2; e++)
            {
                double an = i * Math.PI * 2 / rays + e * .17, far = size * open * (e == 1 ? 1 : .55) * (ring ? 1 : .85 + .15 * Rnd(i, id)), tw = b > .7 && (int)(time * 14 + i * 3) % 3 == 0 ? .3 : 1; uint col = e == 1 ? v : v2;
                for (int z = 0; z < 3; z++) { double r = far * (1 - z * .16), px = x + Math.Cos(an) * r, py = top + Math.Sin(an) * r - b * b * 5; c.Rect(PX(px), PY(py), s, s, z == 0 && b < .35 ? 0xFFFFFFFF : col, fade * tw * (1 - z * .3)); if (full && z == 0) c.Light(PX(px) - s, PY(py) - s, 3 * s, 3 * s, col, .3 * fade * tw); }
            }
    }
}
