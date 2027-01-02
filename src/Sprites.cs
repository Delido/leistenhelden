using System;
using System.Collections.Generic;
using System.Linq;

namespace Leistenhelden;

/// <summary>W und H in Kunst-Pixeln. Px ist das grobe Raster (GW breit), Hi liefert die ausgearbeitete Fassung in jeder Auflösung.</summary>
sealed record Tight(int X, int Y, int W, int H, uint[] Px)
{
    public static Tight Of(uint[] p, int w, int h)
    {
        int x0 = w, y0 = h, x1 = -1, y1 = -1; for (int i = 0; i < p.Length; i++) if (p[i] != 0) { int x = i % w, y = i / w; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } if (x1 < 0) return new(0, 0, 0, 0, []);
        int a = x1 - x0 + 1, b = y1 - y0 + 1; var o = new uint[a * b]; for (int y = 0; y < b; y++) Array.Copy(p, (y0 + y) * w + x0, o, y * a, a); return new(x0, y0, a, b, o);
    }
    public uint[] Full(int w, int h) { var o = new uint[w * h]; int a = Math.Max(0, -X), b = Math.Min(W, w - X); if (b > a) for (int y = Math.Max(0, -Y); y < H && Y + y < h; y++) Array.Copy(Px, y * W + a, o, (Y + y) * w + X + a, b - a); return o; }
}

sealed class Sprite
{
    public int W, H, GW, Top; public bool Flat;   // Flat = Make vergrößert nur, die Leiste zeichnet dann aus dem kleinen Bild
    public uint[] Px = []; public (float X, float Y, uint C)[] Eyes = []; public Func<int, uint[]>? Make; readonly Dictionary<int, uint[]> _hi = new();
    /// <summary>Wie Hi, merkt sich das Ergebnis aber nicht. Fürs Menü, das eigene Bilder daraus macht</summary>
    public uint[]? Once(int k) => Draw != null ? (_tight.TryGetValue(k, out var b) ? b : Draw(k)).Full(W * k, H * k) : _hi.TryGetValue(k, out var p) ? p : k == 1 ? Hi(1) : Make?.Invoke(k);
    /// <summary>Nur der bemalte Ausschnitt, damit viele fein gezeichnete Bilder wenig Speicher brauchen</summary>
    public Func<int, Tight>? Draw; readonly Dictionary<int, Tight> _tight = new();
    /// <summary>Gehört zu derselben Figur in anderer Haltung</summary>
    public object? Kin; static readonly Dictionary<(object, int), Tight> Shown = new();
    /// <summary>Millisekunden je Leistenbild für Figuren, die es noch nicht gibt, und was davon schon verbraucht ist</summary>
    public const double Budget = 5; public static double Spent;
    /// <summary>Nur für Messungen: neu gezeichnete Bilder und wie viel Speicher das dabei verbraucht hat</summary>
    public static long Built, Waste;
    /// <summary>Gemerkte Ausschnitte leben in zwei Generationen zu je 48 MB. Ist die neue voll, fliegt nur raus, was seit der vorigen niemand mehr gebraucht hat.</summary>
    const long Half = 48 << 20; static long _held; static int _round = 1; int _mine; static List<Sprite> _now = new(), _before = new();
    void Keep(Tight? fresh)
    {
        if (_mine != _round) { _mine = _round; _now.Add(this); foreach (var t in _tight.Values) _held += t.Px.Length * 4; } else if (fresh != null) _held += fresh.Px.Length * 4;
        if (_held < Half) return; foreach (var s in _before) if (s._mine < _round) s._tight.Clear(); _before = _now; _now = new(); _round++; _held = 0;
    }
    /// <param name="live">auf der Leiste: ist die Zeit für neue Bilder verbraucht, gilt kurz noch die vorige Haltung derselben Figur</param>
    public Tight? Box(int k, bool live = false)
    {
        if (live && Draw != null && Kin != null)
        {
            var was = Shown.GetValueOrDefault((Kin, k)); if (Spent >= Budget && was != null && !_tight.ContainsKey(k)) return was; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); var now = Box(k); Spent += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
            if (!ReferenceEquals(was, now)) { if (Shown.Count > 200) Shown.Clear(); Shown[(Kin, k)] = now!; } return now;
        }
        if (Draw == null) return null; if (_tight.TryGetValue(k, out var b)) { Keep(null); return b; }
        long a0 = GC.GetAllocatedBytesForCurrentThread(); b = Draw(k); Built++; Waste += GC.GetAllocatedBytesForCurrentThread() - a0; _tight[k] = b; Keep(b); return b;
    }
    public uint[]? Hi(int k) { if (Draw != null) return Box(k)!.Full(W * k, H * k); if (Make == null) return null; if (!_hi.TryGetValue(k, out var p)) _hi[k] = p = Make(k); return p; }
}

/// <summary>Alle Grafiken als Textraster. 1/2/3 = helle/mittlere/dunkle Hauptfarbe, wird je Variante eingefärbt.</summary>
static class Sprites
{
    static readonly Dictionary<char, uint> Pal = new()
    {
        ['k'] = 0xFF1A1423, ['w'] = 0xFFF8F5EE, ['g'] = 0xFF9AA3B5, ['G'] = 0xFF5D6579, ['h'] = 0xFFCDD5E2, ['r'] = 0xFFE04A55, ['R'] = 0xFF8F2340, ['o'] = 0xFFF08A3C, ['O'] = 0xFFB3541E,
        ['y'] = 0xFFFFD75E, ['Y'] = 0xFFD99A2B, ['b'] = 0xFF4FA4F7, ['c'] = 0xFF7DE8F2, ['s'] = 0xFFF5C9A0, ['S'] = 0xFFCF9468, ['n'] = 0xFFA0673C, ['N'] = 0xFF683F28, ['e'] = 0xFFE8DFC4, ['m'] = 0xFFF58AC4, ['L'] = 0xFF3C9A4B, ['l'] = 0xFF7ED957, ['p'] = 0xFFB57BF5, ['C'] = 0xFF35A5BD, ['E'] = 0xFFB3A684,
    };
    const uint Outline = 0xFF120E1A;


    static readonly Dictionary<string, string> M = new()
    {
        ["key"] = "...yyyy.........|..yYYYYy........|.yY....Yy.......|.yY....YyyyyyyyY|.yY....YyYYYyYYY|..yYYYYy...yy.y.|...yyyy....yy.y.",
        ["dust"] = "......c......|.....cwc.....|..c...c...c..|.cwc.ppp.cwc.|..c.ppwpp.c..|...ppwpppp...|..ppppppwpp..|.ppwpppppppp.|ppppppwppppwp",
        ["sack"] = "....nn..nn....|.....nnnn.....|.....yYYy.....|....nSSSSn....|...nSSSSSSn...|..nSSyyyySSn..|..nSyySSyySn..|.nSSSSSyySSSn.|.nSSSSyySSSSn.|.nSSSSSSSSSSn.|.nSSSSyySSSSn.|..nnSSSSSSnn..|....nnnnnn....",
        ["sign"] = "......NNNN......|......NnN.......|.NNNNNNnNNNNN...|NynnnnnnnnnnnN..|NynNNnNNnNNnnnN.|NynnnnnnnnnnnN..|.NNNNNNnNNNNN...|......NnN.......|..NNNNNnNNNN....|.NnnnnnnnnyN....|NnnNNnNNnnyN....|.NnnnnnnnnyN....|..NNNNNnNNNN....|......NnN.......|......NnN.......|......NnN.......",
        ["board"] = "..NNNNNNNNNNNNNNNN..|.NnnnnnnnnnnnnnnnnN.|NNNNNNNNNNNNNNNNNNNN|NnnweeeennnweeeennnN|NnneEEEEnnneEEEEnnnN|NnneeeeennneeeeennnN|NnneEEEEnnneEEEEnnnN|NnneeeeennneeeeennnN|NnneerrennnneerrnnnN|NnnnnrnnnnnnnnrnnnnN|NNNNNNNNNNNNNNNNNNNN|..NN............NN..|..NN............NN..|..NN............NN..",
        ["tent"] = "............yy..........|...........ryR..........|..........rrwRR.........|.........rrwwwRR........|........rrrwwwRRR.......|.......rrrwwkwwRRR......|......rrrrwkkkwRRRR.....|.....rrrrwwkkkwwRRRR....|....rrrrrwkkkkkwRRRRR...|...rrrrrwwkkkkkwwRRRRR..|..rrrrrrwkkkkkkkwRRRRRR.|.rrrrrrwwkkkkkkkwwRRRRRR",
        ["gear"] = "....hh....|.h.hhhh.h.|.hhhgghhh.|..hg..gh..|hhg....ghh|hhg....ghh|..hg..gh..|.hhhgghhh.|.h.hhhh.h.|....hh....",
        ["coin"] = ".yyy.|yywyY|ywyyY|yyyyY|.YYY.",
    };
    /// <summary>Waffen, wie die Helden sie in der Hand halten</summary>
    static readonly string[] Icons =
    [
        ".........111|........1121|.......1121.|......1121..|.....1121...|.y..1121....|.yy1121.....|..yy21......|..nyy.......|.nn.yy......|nn..........|n...........",
        "...22.......|...h222.....|...h..22....|...h...22...|...h....2...|eeennnnn2n11|...h....2...|...h...22...|...h..22....|...h222.....|...22.......",
        ".........11.|........1cc1|........1cc1|.......2.11.|......22....|.....nn.....|....nn......|...nn.......|..nn........|.nn.........|nn..........",
        ".......222..|......21112.|.....2111122|.....2111122|......211122|......n2222.|.....nn.....|....nn......|...nn.......|..yy........|.yy.........",
        "............|..........1.|.........11.|........121.|.......121..|......121...|...y.121....|...yy21.....|....yy......|...nnyy.....|..nn........|..n.........",
        ".......22...|.....2211n2.|....21111n12|....2111n112|.....21nn112|......n.2122|.....nn..22.|....nn......|...nn.......|..nn........|.nn.........",
        "...22222....|..2111112n..|.211...2nn..|.2.....nn...|......nn....|.....nn.....|....nn......|...nn.......|..nn........|.nn.........|nn..........",
        ".......2..2.|......21..12|......211112|.......2112.|......2112..|.....2112...|....2112....|...2112.....|..2112......|.2112.......|.222........",
        ".......lLl..|......lllLl.|.....2.lll..|......22l...|.....n1.....|....nnL.....|...nnl......|..nn........|.nn.........|nn..........",
    ];

    static readonly string[] KindIcons =
    [
        "...2....|2..1..2.|.21112..|..1w12..|221w1122|..1112..|.2.1..2.|2..2....", "......11|.....121|....121.|.1.121..|.1121...|..11....|.1.11...|1.......", "...111..|..111...|.111....|.111111.|....111.|...111..|..11....|.1......",
        "..1111..|..1ww1..|111ww111|1wwwwww1|1wwwwww1|111ww111|..1ww1..|..1111..", "...11...|..1111..|.111111.|11.11.11|...11...|...11...|...11...|...11...", "11111111|1222wee1|1222wee1|1222wee1|.122we1.|.122we1.|..12e1..|...11...",
        "11..11..|.11..11.|..11..11|...11..1|..11..11|.11..11.|11..11..|........", "...1....|..111...|..121...|.11121..|.11112..|.1w111..|.111111.|..1111..", "...11...|...11...|.111111.|11.ww.11|11.ww.11|.111111.|...11...|...11...",
    ];
    public static Sprite SkillIcon(Kind k, uint c) => Get($"s{k}.{c}", () => Parse(KindIcons[(int)k], [Mix(c, 0xFFFFFFFF, .25), c, Mix(c, 0xFF000000, .4)]));
    /// <summary>Kleines Symbol in drei Tönen einer Farbe</summary>
    public static Sprite Small(string grid, uint c) => Get($"y{grid}.{c}", () => Parse(grid, [Mix(c, 0xFFFFFFFF, .25), c, Mix(c, 0xFF000000, .4)]));
    static Sprite Fixed(int w, int h, uint[] p) => new() { W = w, H = h, GW = w, Px = p, Make = k => Zoom(p, w, h, k) };
    public static Sprite Once(string key, int w, int h, uint[] px) => Get(key, () => Fixed(w, h, px));
    public static Sprite GemIcon(int type) => Get($"g{type}", () => Fixed(Loot.GemN, Loot.GemN, Loot.Gem(type, Jewel.Color(type))));
    static readonly Dictionary<string, Sprite> Cache = new();

    public static uint Mix(uint a, uint b, double t)
    {
        uint C(int s) => (uint)((a >> s & 255) * (1 - t) + (b >> s & 255) * t) << s;
        return (a & 0xFF000000) | C(16) | C(8) | C(0);
    }
    public static uint Hsl(double h, double s, double l)
    {
        double F(double n) { double k = (n + h / 30) % 12; return l - s * Math.Min(l, 1 - l) * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)); }
        return 0xFF000000 | (uint)(F(0) * 255) << 16 | (uint)(F(8) * 255) << 8 | (uint)(F(4) * 255);
    }
    public static uint[] Ramp(double hue, double sat = .65, double light = .5) => [Hsl(hue, sat, Math.Min(.92, light + .2)), Hsl(hue, sat, light), Hsl((hue + 340) % 360, sat, light * .58)];

    static Sprite Parse(string grid, uint[] ramp, double size = 1, bool metal = false, uint rim = 0xFFA890FF)
    {
        const bool outline = true;
        var rows = grid.Split('|'); int w = rows.Max(r => r.Length), h = rows.Length, o = outline ? 1 : 0;
        var s = new Sprite { W = w + 2 * o, H = h + 2 * o }; s.Px = new uint[s.W * s.H];
        for (int y = 0; y < h; y++) for (int x = 0; x < rows[y].Length; x++)
            { char c = rows[y][x]; if (c != '.') s.Px[(y + o) * s.W + x + o] = c is >= '1' and <= '3' ? ramp[c - '1'] : Pal[c]; }
        int gw = s.W, gh = s.H; var raw = (uint[])s.Px.Clone();
        Shade(s, .2); AddOutline(s); s.GW = s.W; double f = size; s.W = (int)Math.Round(gw * f); s.H = (int)Math.Round(gh * f); int hw = s.W, hh = s.H;
        uint[]? fine = f == 1 ? s.Px : null; s.Make = k => Zoom(fine ??= Sculpt.Relief(raw, gw, gh, hw, hh, ramp, metal, rim), hw, hh, k); return s;
    }
    static bool Plain(uint c) => c == Pal['k'] || c == Pal['w'];   // Augen und Zähne nicht schattieren
    /// <summary>Licht von links oben: helle Oberkanten, dunkle Unterkanten.</summary>
    static void Shade(Sprite s, double k)
    {
        var src = (uint[])s.Px.Clone(); bool Solid(int x, int y) => x >= 0 && y >= 0 && x < s.W && y < s.H && src[y * s.W + x] != 0;
        for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++)
            {
                uint c = src[y * s.W + x]; if (c == 0 || Plain(c)) continue; double l = 0;
                if (!Solid(x, y - 1)) l += 1; if (!Solid(x - 1, y)) l += .5; if (!Solid(x, y + 1)) l -= 1; if (!Solid(x + 1, y)) l -= .6;
                l += .35 - .7 * y / s.H; l = Math.Clamp(l, -1.3, 1.2) * k; s.Px[y * s.W + x] = l > 0 ? Mix(c, 0xFFFFF6D8, l) : Mix(c, 0xFF1C1038, -l * 1.25);
            }
    }
    static void AddOutline(Sprite s)
    {
        var src = (uint[])s.Px.Clone();
        bool Solid(int x, int y) => x >= 0 && y >= 0 && x < s.W && y < s.H && src[y * s.W + x] != 0;
        for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++)
                if (src[y * s.W + x] == 0 && (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1)))
                {
                    uint n = Solid(x, y + 1) ? src[(y + 1) * s.W + x] : Solid(x, y - 1) ? src[(y - 1) * s.W + x] : Solid(x + 1, y) ? src[y * s.W + x + 1] : src[y * s.W + x - 1];
                    s.Px[y * s.W + x] = Mix(n, Outline, Solid(x, y + 1) && !Solid(x, y - 1) ? .66 : .8);   // Kontur in dunkler Eigenfarbe
                }
    }
    /// <summary>EPX-Verdopplung mit geglätteten Kanten</summary>
    public static Sprite Epx(Sprite s)
    {
        var d = new Sprite { W = s.W * 2, H = s.H * 2, Px = new uint[s.W * s.H * 4] };
        uint G(int x, int y) => x < 0 || y < 0 || x >= s.W || y >= s.H ? 0 : s.Px[y * s.W + x];
        for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++)
            {
                uint p = G(x, y), a = G(x, y - 1), b = G(x + 1, y), c = G(x - 1, y), e = G(x, y + 1);
                uint p1 = p, p2 = p, p3 = p, p4 = p;
                if (c == a && c != e && a != b) p1 = a; if (a == b && a != c && b != e) p2 = b;
                if (e == c && e != b && c != a) p3 = c; if (b == e && b != a && e != c) p4 = e;
                int i = y * 2 * d.W + x * 2; d.Px[i] = p1; d.Px[i + 1] = p2; d.Px[i + d.W] = p3; d.Px[i + d.W + 1] = p4;
            }
        return d;
    }
    /// <summary>Waffe ohne Kontur, damit sie sich drehen lässt</summary>
    public static (uint[] Px, int W, int H) WeaponGrid(int cls, int mat, uint aura = 0)
    {
        var rows = Icons[cls].Split('|'); var ramp = Data.MatRamp(mat); if (aura != 0) ramp = [Mix(aura, 0xFFFFFFFF, .6), Mix(ramp[1], aura, .5), Mix(ramp[2], aura, .3)]; int w = rows.Max(x => x.Length), h = rows.Length; var s = new Sprite { W = w, H = h, GW = w, Px = new uint[w * h] };
        for (int y = 0; y < h; y++) for (int x = 0; x < rows[y].Length; x++) { char c = rows[y][x]; if (c != '.') s.Px[y * w + x] = c is >= '1' and <= '3' ? ramp[c - '1'] : Pal[c]; } Shade(s, .2); return (s.Px, w, h);
    }
    public static uint[] Zoom(uint[] p, int w, int h, int k) { if (k == 1) return p; var o = new uint[w * k * h * k]; for (int y = 0; y < h * k; y++) for (int x = 0; x < w * k; x++) o[y * w * k + x] = p[y / k * w + x / k]; return o; }
    /// <summary>Ausschnitt einer Figur, z. B. Porträt</summary>
    public static Sprite Crop(string key, Sprite s, int x, int y, int w, int h) => Get("c" + key, () => Cut(s, x, y, w, h));
    public static Sprite Cut(Sprite s, int x, int y, int w, int h) => new() { W = w, H = h, GW = w, Make = k =>
    {
        if (s.Box(k) is { } t) return (t with { X = t.X - x * k, Y = t.Y - y * k }).Full(w * k, h * k);
        var src = s.Hi(k)!; var o = new uint[w * k * h * k]; for (int b = 0; b < h * k; b++) for (int a = 0; a < w * k; a++) { int xx = a + x * k, yy = b + y * k; if (xx >= 0 && yy >= 0 && xx < s.W * k && yy < s.H * k) o[b * w * k + a] = src[yy * s.W * k + xx]; } return o;
    } };
    static Sprite Get(string key, Func<Sprite> make) { if (!Cache.TryGetValue(key, out var s)) Cache[key] = s = make(); return s; }

    /// <param name="mat">Material der getragenen Waffe, bestimmt die Klingenfarbe</param>
    public static Sprite Hero(int cls, int frame, int skin = 0, int mat = 1, uint aura = 0) => Get($"h{cls}.{frame}.{skin}.{mat}.{aura}", () =>
Puppet.Of(cls, frame, skin, new Kit(mat, aura, 0, 0)));
    static readonly string[] PropGrids =
    [
        "..rrr..|.rwrrr.|rrrrrwr|..eee..|..ewe..", "...22...|.222222.|22122212|22222222|.222222.", ".y.|yoy|.y.|.L.|LL.|.L.", 
        "...c...|..cwc..|c.cwc..|cccwcc.|.ccwccc", "...1...|..111..|..222..|.11111.|.22222.|1111111|...n...", "..11..|.1111.|111111",
        ".hhhh.|hhgghh|hghhgh|hhgghh|hhhhhh|gggggg", "..y..|.yoy.|..e..|..e..|.eeE.", "...n...|n..n.n.|.n.nn..|..nn...|..nn...",
        "...3...|..32...|.322.3.|.322332|3322322", "..oy...|.oyyo..|3oyyo33|3333333", ".g..g.|.gGgG.|gGGGGg|.GGGG.",
        "r.r.r|rr.rr|.rrr.|..r..|..r..", "..ss..|.sSsS.|sSsSsS|ssssss", "L..|.L.|.LL|L..|.L.|.LL|.L.",
        "..hh..|.hhhhh|hhhhhh", "..r..|..g..|g.g.g|.ggg.|..G..|..G..", "GGGGG|GcGGG|GGGGG|GyGGG|GGGGG|GlGGG",
        ".ccc.|ccwcc|c.e.c|..e..", "L.L.L|LLLLL|.LLL.|..L..", ".eee.|ekeke|eeeee|.eEe.",
        ".mmm.|mkkkm|mkmkm|mkkkm|.mmm.", "...p..|..pp..|.ppwp.|.pwpp.|pppppp", "hhhhh|.ggg.|.gGg.|.ggG.|.ggg.|ggggg",
    ];
    /// <summary>Je Akt drei Requisiten</summary>
    public static Sprite Prop(int act, int i) => act > 7 ? Prop(7, i) : Get($"p{act}.{i}", () => Parse(PropGrids[act * 3 + i], act switch { 0 => Ramp(115, .5, .38), 1 => [0xFFFFFFFF, 0xFFC4DDF2, 0xFF7FA6CC], 2 => Ramp(270, .2, .45), _ => [0xFFC05040, 0xFF7A3034, 0xFF451C26] }));
    /// <param name="frame">0-7 Ruhe, 8-11 Angriff</param>
    public static Sprite Boss(string id, double hue, double sat, double light, int frame) => Get($"B{id}.{hue}.{sat}.{light}.{frame}", () =>
    {
        var p = Bosses.Draw(id, hue, sat, light, frame); return new Sprite { Kin = (id, hue, sat, light, true), W = Bosses.W, H = Bosses.H, GW = Bosses.W, Flat = true, Px = p, Eyes = FindEyes(p, Bosses.W), Top = Math.Max(0, Array.FindIndex(p, c => c != 0) / Bosses.W), Draw = k => Tight.Of(k == 1 ? p : Bosses.Draw(id, hue, sat, light, frame, k), Bosses.W * k, Bosses.H * k) };
    });
    static readonly Dictionary<(string, double, double, double), int> Variants = Number();
    static Dictionary<(string, double, double, double), int> Number()
    {
        var d = new Dictionary<(string, double, double, double), int>(); var n = new Dictionary<string, int>(); foreach (var a in Data.Acts) foreach (var m in a.Mobs) { int i = n.GetValueOrDefault(m.Sprite); if (d.TryAdd((m.Sprite, m.Hue, m.Sat, m.Light), i)) n[m.Sprite] = i + 1; } return d;
    }
    /// <param name="frame">0-7 Ruhe, 8-11 Angriff, 12-19 Laufen</param>
    public static Sprite Mob(string id, double hue, double sat, double light, int frame) => Get($"m{id}.{hue}.{sat}.{light}.{frame}", () =>
    {
        int v = Variants.GetValueOrDefault((id, hue, sat, light)), w = Mobs.W, h = Mobs.H; bool tame = Mobs.Tame(id); if (tame) { w = 44; h = 32; }
        uint[] At(int k) { var a = Mobs.Draw(id, hue, sat, light, v, frame, k, k > 1); if (!tame) return a; var q = new uint[w * k * h * k]; for (int y = 0; y < h * k; y++) Array.Copy(a, (y + (Mobs.H - h) * k) * Mobs.W * k + (Mobs.W - w) * k / 2, q, y * w * k, w * k); return q; }
        var p = At(1);
        return new Sprite { Kin = (id, hue, sat, light, false), W = w, H = h, GW = w, Flat = true, Px = p, Eyes = Puppet.Foe(id) ? [(24, 11, id == "imp" ? Mobs.GlowY : v % 3 == 1 ? Mobs.GlowG : id == "ritter" && v % 3 == 2 ? Mobs.GlowM : Mobs.GlowR)] : FindEyes(p, w), Top = Math.Max(0, Array.FindIndex(p, c => c != 0) / w), Draw = k => k > 1 && Puppet.Foe(id) ? Puppet.Foe(id, Mobs.Grim(hue, sat, light), v, frame, k) : Tight.Of(k == 1 ? p : At(k), w * k, h * k) };
    });
    /// <summary>Der Schmied in Ruhe betrachtet: zweimal so fein gezeichnet, für das Menü</summary>
    public static Sprite BigSmith(int frame) => Get($"schmied2.{frame}", () =>
    {
        const int z = 2, w = 44 * z, h = 32 * z; int full = Mobs.W * z, all = Mobs.H * z; var p = Mobs.Draw("schmied", 0, .6, .5, 0, frame, z); var q = new uint[w * h]; for (int y = 0; y < h; y++) Array.Copy(p, (y + all - h) * full + (full - w) / 2, q, y * w, w); return new Sprite { W = w, H = h, GW = w, Flat = true, Px = q, Make = k => Zoom(q, w, h, k) };
    });
    /// <summary>Schwerpunkte der glühenden Augen, damit die Leiste dort ein Licht setzen kann</summary>
    static (float, float, uint)[] FindEyes(uint[] p, int w)
    {
        var l = new List<(float X, float Y, uint C, int N)>(); for (int i = 0; i < p.Length; i++) if (p[i] is Mobs.GlowR or Mobs.GlowY or Mobs.GlowG or Mobs.GlowC or Mobs.GlowM) { float x = i % w + .5f, y = i / w + .5f; int j = l.FindIndex(e => Math.Abs(e.X - x) < 4 && Math.Abs(e.Y - y) < 4); if (j < 0) l.Add((x, y, p[i], 1)); else { var e = l[j]; l[j] = ((e.X * e.N + x) / (e.N + 1), (e.Y * e.N + y) / (e.N + 1), e.C, e.N + 1); } }
        return l.Take(6).Select(e => (e.X, e.Y, e.C)).ToArray();
    }
    /// <summary>Nur ein Streifen einer Figur (sonst die untersten Zeilen), für niedrige Flächen</summary>
    public static Sprite Low(Sprite s, int rows, int from = -1) { if (s.H <= rows) return s; if (!Lows.TryGetValue((s, rows), out var o)) Lows[(s, rows)] = o = Crop($"low{Lows.Count}", s, 0, from < 0 ? s.H - rows : from, s.W, rows); return o; }
    static readonly Dictionary<(Sprite, int), Sprite> Lows = new();
    /// <summary>Symbol der Effektleiste: dunkles Plättchen, 7 × 7 Pixel</summary>
    public static Sprite Cond(Cond k) => Get($"c{k}", () =>
    {
        var d = Status.All[(int)k]; var p = new uint[49]; for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) if (x is > 0 and < 6 || y is > 0 and < 6) p[y * 7 + x] = Mix(0xFF120E1A, d.Color, .16);
        var g = d.Grid.Split('|'); for (int y = 0; y < 5; y++) for (int x = 0; x < 5; x++) if (g[y][x] == '#') p[(y + 1) * 7 + x + 1] = y < 2 ? Mix(d.Color, 0xFFFFFFFF, .35) : d.Color; return Fixed(7, 7, p);
    });
    /// <summary>Funkeln über einem Gegenstand: vier Anordnungen, 16 Bilder. Je seltener, desto mehr Sterne.</summary>
    public static Sprite Twinkle(int rarity, int seed, int frame) => Get($"t{rarity}.{seed}.{frame}", () =>
    {
        const int n = Loot.N; var p = new uint[n * n]; uint c = Data.RarityColor[rarity]; int count = rarity switch { 2 => 2, 3 => 3, 4 => 4, 5 => 5, _ => 6 }; void P(int x, int y, uint k) { if (x >= 0 && y >= 0 && x < n && y < n) p[y * n + x] = k; }
        for (int i = 0; i < count; i++)
        {
            int f = (frame + i * 16 / count + seed * 3) % 16, x = 4 + (i * 7 + seed * 5) % 17, y = 4 + (i * 11 + seed * 7) % 16; if (f > 5) continue; int a = f switch { 0 or 5 => 0, 1 or 4 => 1, _ => i % 2 == 0 ? rarity >= 4 ? 4 : 3 : 2 };
            for (int q = 1; q <= a; q++) { uint k = q == a && a > 1 ? Mix(c, 0xFFFFFFFF, .25) : Mix(c, 0xFFFFFFFF, .75); P(x - q, y, k); P(x + q, y, k); P(x, y - q, k); P(x, y + q, k); } if (a > 1) { P(x - 1, y - 1, c); P(x + 1, y + 1, c); P(x + 1, y - 1, c); P(x - 1, y + 1, c); } P(x, y, 0xFFFFFFFF);
        }
        return Fixed(n, n, p);
    });
    /// <summary>Standbild fürs Menü, bei normalen Monstern auf den sichtbaren Teil beschnitten</summary>
    public static Sprite Monster(string id, double hue, double sat, double light, bool big)
    {
        if (big) return Crop($"B{id}.{hue}.{sat}.{light}", Boss(id, hue, sat, light, 0), Bosses.Ox, 0, 64, Bosses.H); var s = Mob(id, hue, sat, light, 0);
        var t = s.Box(4)!; int x0 = (int)Math.Floor(t.X / 4.0), x1 = (int)Math.Ceiling((t.X + t.W) / 4.0) - 1, y0 = (int)Math.Floor(t.Y / 4.0), y1 = (int)Math.Ceiling((t.Y + t.H) / 4.0) - 1;
        return Crop($"m{id}.{hue}.{sat}.{light}", s, x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }
    public static Sprite Misc(string id) => Get("x" + id, () => id == "chest" ? Fixed(Loot.ChestW, Loot.ChestH, Loot.Box()) : Parse(M[id], Ramp(0)));
    /// <param name="i">0-8 Waffe je Klasse, 9 Helm, 10 Rüstung, 11 Handschuhe, 12 Stiefel, 13 Ring, 14 Amulett</param>
    /// <param name="frame">0 ruhig, 1-7 wandernder Glanz</param>
    public static Sprite Icon(int i, int mat, int shape = 0, int rarity = 0, int frame = 0) => Get($"i{i}.{mat}.{shape}.{rarity}.{frame}", () => Fixed(Loot.N, Loot.N, Loot.Draw(i, shape, Data.MatRamp(mat), rarity, frame)));
    public static Sprite Icon(Item i, int frame = 0) => Icon(Data.IconOf(i), i.Mat, i.Shape % Data.Shapes(i.Slot), i.Rarity, frame);
}
