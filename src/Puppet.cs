using System;
using static Leistenhelden.Bosses;

namespace Leistenhelden;

/// <summary>Haltung einer kleinen Figur, alles in Einheiten der großen Figur: Waffenhand, Richtung der Waffe, hintere Hand, Füße mit Höhe</summary>
/// <param name="Lean">So weit sind die Schultern nach vorne geneigt</param>
/// <param name="Flow">So stark wehen Umhang und Gewand nach hinten</param>
readonly record struct Pose2(double Hx, double Hy, double Ax, double Ay, double Bx, double By, double Lean, double Drop, double Head, double Nod, double Front, double FrontUp, double Rear, double RearUp, double Flow, double Dy, double Draw, bool Walk, double FrontTilt = 0, double RearTilt = 0, double Waft = 0, double Wave = 0, double Twist = 0, bool Run = false);

/// <summary>Die Helden auf der Leiste, im Lager und auf Kärtchen: dieselben wie auf dem Podest, nur klein und in Bewegung. Die Haltungen kommen aus Life und Acting.</summary>
static class Puppet
{
    /// <summary>Kunst-Pixel der Leiste je Einheit der großen Figur</summary>
    public const double Unit = .245;
    /// <summary>Helden sind etwas niedriger als die große Figur, aber gleich breit</summary>
    const double Short = .86;
    static double Ux(double x) => Statue.Cx + (x - 18) / Unit; static double Uy(double y) => Statue.Foot + (y - 28) / Unit;

    public static Sprite Of(int cls, int frame, int skin, Kit kit) => new() { Kin = (cls, skin, kit), W = Chibi.W, H = Chibi.H, GW = Chibi.W, Draw = k => { var t = Tight.Of(Paint(cls, frame, skin, kit, k), Wide * k, Tall * k); return t with { X = t.X - Side * k, Y = t.Y - Over * k }; } };
    /// <summary>Rand um das Bild, damit erhobene und ausgestreckte Waffen nicht abgeschnitten werden</summary>
    const int Side = 10, Over = 14, Wide = Chibi.W + 2 * Side, Tall = Chibi.H + Over;

    /// <summary>Zeichnet in der echten Auflösung. Ganz klein wird doppelt so groß gezeichnet und verkleinert</summary>
    static uint[] Paint(int cls, int code, int skin, Kit kit, double k, Statue.Foe? foe = null)
    {
        if (k == 1) return Half(Paint(cls, code, skin, kit, 2), Wide, Tall);
        var (frame, part, fine) = Fluent.Read(code); bool walk = Life.Walks(frame), hit = frame is >= 16 and < Life.Gesture, geste = frame is >= Life.Gesture and < Life.Cheer, joy = Life.Joys(frame), run = Life.Runs(frame); int mode = Life.Mode(frame); var (move, q) = hit ? Acting.Read(cls, frame) : (Motion.Hieb, 0);
        var pose = hit ? Acting.At(move, q, part, fine, cls) : default; var rig = hit ? default : Life.Of(cls, frame, part); var gait = Life.Walk(cls); double step = walk ? Life.Step(frame) + part : 0, an = step * Math.PI / 4;
        double drop = hit ? Acting.Drop(move, q, part, fine) : rig.Drop, lean = hit ? pose.Lean : rig.Lean, cx = 18 + lean, sy = 10 + drop, deg = hit ? pose.Deg : rig.Deg;
        // Hände wie bisher, damit Waffenspur und Zauberlicht genau an der Waffe bleiben
        double hx = cx + 6 + (hit ? pose.X : rig.X), hy = sy + 1.8 + (hit ? pose.Y : rig.Y), sw = walk ? Math.Cos(an) * Life.Arm(cls, mode) : 0, bx = cx - 7.7 + sw + rig.Bx, by = sy + 8.5 + rig.By; if (cls == 1 && !run) { bx = cx - 1 + rig.Bx; by = sy + 5 + rig.By; }
        bool back = hit && !double.IsNaN(pose.Bx); if (back) { bx = cx + pose.Bx; by = sy + pose.By + (cls == 1 ? 0 : 1.8); } double a = (cls == 1 ? 90 + deg : 45 + deg) * Math.PI / 180;
        // Füße
        double fx, rx, fu = 0, ru = 0, ft = 0, rt = 0; if (walk) { (fx, fu, ft) = Life.Foot(cls, step / 8, mode); (rx, ru, rt) = Life.Foot(cls, step / 8 + .5, mode); fx += 18; rx += 17.4; }
        else { bool close = Acting.Melee(move); double Wide(int i) => i is >= 2 and < 5 ? close ? 4 : 2.5 : 0; double w = hit ? Wide(q) + (Wide(q + 1) - Wide(q)) * part : 0; fx = 22 + w + rig.Front; rx = 13.2 - w * .8; fu = hit && close && q is 1 or 2 ? 1.6 * Math.Sin((q - 1 + part) * Math.PI / 2) : rig.Lift; }
        double rush = run ? (mode == 2 ? .5 : .36) + .05 * Math.Sin(an * 2) : walk ? joy ? .06 : .2 + .03 * Math.Sin(an * 2) : hit ? .05 + Math.Max(-.1, pose.Lean * .035) : rig.Lean * .012, wind = (walk ? an * 2 : (frame + part) * Math.PI / 4) + cls;
        var m = new Pose2(Ux(hx), Uy(hy), Math.Cos(a), -Math.Sin(a), Ux(bx), Uy(by), lean / Unit, drop / Unit + 5, hit ? pose.Lean * .2 / Unit : rig.Head * .8 / Unit, hit ? 0 : rig.Nod / Unit, Ux(fx), fu / Unit, Ux(rx), ru / Unit, rush, 0, cls == 1 && hit && back ? 1 : 0, walk, ft, rt, run ? (mode == 2 ? .42 : .27) : walk ? .1 : 0, wind, run && cls != Life.Ghost ? -2.6 * Math.Cos(an) : 0, run);
        var c = new Clay((int)(Wide * k), (int)(Tall * k), Unit * k, (18 + Chibi.Ox + Side - Statue.Cx * Unit) * k, (28 + Chibi.Oy + Over - Statue.Foot * Unit) * k) { Low = foe == null ? Short : 1, Floor = Statue.Foot }; Statue.Small(c, cls, skin, kit, new Stance(0, wind, 0, !hit && rig.Blink, 0), m, foe);
        if (geste) { var e = new Brush4(Wide, Tall, (int)Math.Ceiling(k)) { Ox = Chibi.Ox + Side, Oy = Chibi.Oy + Over }; Life.Extras(e, cls, frame - Life.Gesture + part, hx + Math.Cos(a) * 15, hy - Math.Sin(a) * 15, bx, by); double g = Math.Ceiling(k) / k; for (int y = 0; y < c.Hd; y++) for (int x = 0; x < c.Wd; x++) { uint u = e.Px[(int)(y * g) * e.W + (int)(x * g)]; if (u != 0) c.Px[y * c.Wd + x] = u; } }
        return c.Px;
    }
    // ---------- Gegner mit Heldenkörper ----------
    public static bool Foe(string id) => id is "skeleton" or "ritter" or "imp";
    /// <summary>Skelett, dunkler Ritter oder Teufel, blickt nach links. m = Farbstufen des Gegners, code wie in Mobs</summary>
    public static Tight Foe(string id, uint[] m, int v, int code, int k)
    {
        var (f, part, fine) = Fluent.Read(code); int n = f < 8 ? f : f < 12 ? Acting.Frame(id == "imp" ? Motion.Spalten : Motion.Hieb, f - 7) : 8 + f - 12; if (fine) n = Fluent.Code(n, part);
        uint glow = v % 3 == 1 ? Mobs.GlowG : v % 3 == 2 ? Mobs.GlowM : Mobs.GlowR; var body = Clay.Four(m[0], m[1], m[2], m[3]); var iron = Clay.Three(0xFF9A94AC, 0xFF5A5670, 0xFF34304A); var rust = Clay.Three(0xFFE0A860, 0xFFA06430, 0xFF5C3420); var bone = Clay.Four(0xFFF4E8C8, 0xFFC8B48C, 0xFF8A7458, 0xFF4C3C34); var rag = Clay.Four(Sprites.Mix(m[1], m[2], .3), m[2], m[3], Sprites.Mix(m[3], 0xFF08050E, .5));
        var (cls, look, foe) = id switch
        {
            "skeleton" => (0, 20, new Statue.Foe(rag, iron, rust, rag, bone, v % 3 == 1 ? Mobs.GlowG : Mobs.GlowR, true, v % 3)),
            "imp" => (5, 20, new Statue.Foe(rag, iron, Bosses0, rag, body, Mobs.GlowY, false, v % 3)),
            _ => v % 3 == 2 ? (7, 10, new Statue.Foe(rag, body, rust, rag, body, glow, false, 2)) : (0, v % 3 == 0 ? 20 : 0, new Statue.Foe(rag, body, rust, rag, body, glow, false, v % 3)),
        };
        int w = Wide * k, h = Tall * k; var t = Tight.Of(Paint(cls, n, look, new Kit(v % 4 + 1, 0, v % 3, 0), k, foe), w, h); var o = new uint[t.Px.Length]; for (int y = 0; y < t.H; y++) for (int x = 0; x < t.W; x++) o[y * t.W + t.W - 1 - x] = t.Px[y * t.W + x];
        return new((18 + Chibi.Ox + Side + 18 + Mobs.Ox) * k - t.X - t.W, t.Y - (Chibi.Oy + Over - Mobs.Oy) * k, t.W, t.H, o);
    }
    static readonly uint[] Bosses0 = Clay.Three(0xFFFFF0A0, 0xFFF6BE44, 0xFFB87822);
    static readonly System.Collections.Generic.Dictionary<(int, int, int, Kit), Sprite> Seated = new();
    /// <summary>Held im Lager: anderthalbfach, gleich im Raster der Szene gezeichnet</summary>
    public static Sprite Seat(Save s, int cls, int frame)
    {
        const double k = 1.5; var h = s.Heroes[cls]; var key = (cls, frame, h.Look, Kit.Of(s, h)); if (Seated.TryGetValue(key, out var p)) return p; if (Seated.Count > 700) Seated.Clear(); int w = (int)(Wide * k), t = (int)(Tall * k);
        return Seated[key] = new Sprite { W = w, H = t, GW = w, Draw = z => z == 1 ? Tight.Of(Paint(cls, frame, h.Look, key.Item4, k), w, t) : throw new InvalidOperationException("nur für die Szene") };
    }
    static uint[] Half(uint[] p, int w, int h)
    {
        var o = new uint[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            uint r = 0, g = 0, b = 0, n = 0; for (int i = 0; i < 4; i++) { uint c = p[(y * 2 + i / 2) * w * 2 + x * 2 + i % 2]; if (c == 0) continue; n++; r += c >> 16 & 255; g += c >> 8 & 255; b += c & 255; } if (n > 1) o[y * w + x] = 0xFF000000 | r / n << 16 | g / n << 8 | b / n;
        }
        return o;
    }
}

sealed partial class Statue
{
    (double X, double Y)? nock;
    public static void Small(Clay c, int cls, int look, Kit kit, Stance p, Pose2 m, Foe? foe = null) => new Statue(cls, look, kit, p, c, foe).Act(m);

    /// <summary>Knie oder Ellbogen zwischen zwei Punkten. bend = Seite, zu der das Gelenk zeigt</summary>
    static (double X, double Y) Joint(double x1, double y1, double x2, double y2, double len, Func<double, double, bool> side)
    {
        double dx = x2 - x1, dy = y2 - y1, d = Math.Sqrt(dx * dx + dy * dy) + 1e-6, h = d < len * 2 ? Math.Sqrt(len * len - d * d / 4) : 0, nx = -dy / d, ny = dx / d; if (!side(nx, ny)) { nx = -nx; ny = -ny; } return ((x1 + x2) / 2 + nx * h, (y1 + y2) / 2 + ny * h);
    }
    void Act(Pose2 m)
    {
        var kind = Body; string back = way >= 0 ? Chibi.Looks[way].Back : cls switch { 4 => "Scarf", 7 => "Pack", 6 => "Rags", _ => "Cape" }; double tilt = m.Lean / 81; void Top(double x = 0, double y = 0) { x0 = x; y0 = m.Drop + y; c.Tilt = tilt; c.Fat = 1.24; c.Bulk = 1.12; At(0); } void Free() { x0 = y0 = 0; c.Tilt = c.Flow = 0; c.Fat = 1; c.Bulk = 1.3; At(0); }
        Top(); c.Flow = m.Flow; c.Waft = m.Waft; c.Wave = m.Wave; Behind(back); c.Waft = 0; Free();
        // Beine: das hintere dunkler
        bool dead = foe is { Bones: true }; if (dead) { c.Dark = .1; Shank(75 + m.Lean * .3, m.Rear, m.RearUp, m.Drop * .5, m.RearTilt); c.Dark = 0; Shank(89 + m.Lean * .3, m.Front, m.FrontUp, m.Drop * .5, m.FrontTilt); }
        else if (kind == Kind.Robe) { void Shin(double hip, double at, double up, double tilt) { if (!m.Run) return; var q = Roll(at, up, tilt, at, 134 - up); c.Put(c.Chain(hip, 104, 7, q[0], q[1], 4.6), Under, 6, .05); } c.Dark = .12; Shin(76, m.Rear, m.RearUp, m.RearTilt); Shoe(m.Rear, m.RearUp, m.RearTilt); c.Dark = 0; Shin(87, m.Front, m.FrontUp, m.FrontTilt); Shoe(m.Front, m.FrontUp, m.FrontTilt); Top(0, m.Run ? -9 : m.Walk ? -5 : -m.Drop * .6); c.Flow = m.Flow * .45; c.Waft = m.Waft * .2; c.Wave = m.Wave; Robe(); c.Flow = c.Waft = 0; }
        else { c.Dark = .14; Leg(kind, 72 + m.Lean * .3, m.Rear, m.RearUp, m.Drop * .5, m.RearTilt); c.Dark = 0; Leg(kind, 91 + m.Lean * .3, m.Front, m.FrontUp, m.Drop * .5, m.FrontTilt); Top(0, -m.Drop * .5); c.Flow = m.Flow * .5; Skirt(kind); c.Flow = 0; }
        Top(); if (dead) Ribs(); else { Chest(kind); Belt(kind); Top(); Neck(kind); }
        double rx = 110 + m.Lean + m.Twist, lx = 52 + m.Lean - m.Twist, sy = 62 + m.Drop; if (dead) kind = Kind.Bare; var sleeve = kind switch { Kind.Plate => V(vest, M), Kind.Bare => S, _ => C };
        void Near() { Free(); var (ex, ey) = Joint(rx, sy, m.Hx, m.Hy, 24, (_, y) => y > 0); if (dead) { Limb(rx, sy, ex, ey); Limb(ex, ey, m.Hx, m.Hy); } else Arm(kind, sleeve, rx, sy, ex, ey, m.Hx, m.Hy, 1); if (m.Draw > 0) nock = (m.Bx, m.By); c.Bulk = 1.1; c.Ink = aura != 0 ? Sprites.Mix(aura, 0xFF17101F, .45) : 0; Weapon(m.Hx, m.Hy, m.Ax * 78, m.Ay * 78); c.Ink = 0; c.Bulk = 1.3; c.Grow(1.25, m.Hx, m.Hy); Hand(m.Hx, m.Hy, true); c.Grow(1); }
        void Far() { Free(); var (ex, ey) = Joint(lx, sy, m.Bx, m.By, 22, (x, y) => cls == 1 ? y > 0 : x < 0); c.Dark = .05; if (dead) { Limb(lx, sy, ex, ey); Limb(ex, ey, m.Bx, m.By); } else Arm(kind, sleeve, lx, sy, ex, ey, m.Bx, m.By, -1); if (cls != 0) Hand(m.Bx, m.By, false); c.Dark = 0; }
        if (cls == 1) { Near(); Far(); } else { Far(); Near(); }
        Top(); Pads(dead ? Kind.Plate : kind);
        if (cls == 1) { if (m.Draw > 0) { Free(); double ax = m.Hx - m.Bx, ay = m.Hy - m.By, d = Math.Sqrt(ax * ax + ay * ay) + 1e-6; if (d > 24) c.Line(0xFFE8D8B0, .9, m.Bx, m.By, m.Hx + ax / d * 10, m.Hy + ay / d * 10); } }
        else { var (ox, oy) = cls switch { 0 => (50.0, 92.0), 2 or 6 or 8 => (36.0, 74.0), 3 => (55.0, 86.0), _ => (43.0, 98.0) }; Free(); x0 = m.Bx - ox; y0 = m.By - oy; At(0); c.Bulk = 1.1; c.Grow(1.18, ox, oy); Offhand(); c.Grow(1); }
        Top(m.Head, m.Nod); c.Fat = 1; c.Bulk = 1; c.Grow(1.48, 84, 53); Head(); c.Grow(1); Free();
    }
    void Limb(double x1, double y1, double x2, double y2) { c.Put(c.Chain(x1, y1, 2.9, (x1 + x2) / 2, (y1 + y2) / 2, 2.2, x2, y2, 2.9), S, 3, .15); c.Put(c.Ball(x2, y2, 3.8), S, 3, .15); }
    /// <summary>Dreht Punkte am Fuß um Zehen oder Ferse, je nachdem, was gerade am Boden bleibt</summary>
    static double[] Roll(double fx, double up, double tilt, params double[] p)
    {
        if (tilt == 0) return p; double ox = tilt > 0 ? fx + 12 : fx - 7, oy = 143 - up, co = Math.Cos(tilt), si = Math.Sin(tilt); for (int i = 0; i < p.Length; i += 2) { double dx = p[i] - ox, dy = p[i + 1] - oy; p[i] = ox + dx * co - dy * si; p[i + 1] = oy + dx * si + dy * co; } return p;
    }
    void Shank(double hx, double fx, double up, double drop, double tilt) { double hy = 94 + drop; var an = Roll(fx, up, tilt, fx, 137 - up); double ax = an[0], ay = an[1]; var (kx, ky) = Joint(hx, hy, ax, ay, 22, (x, _) => x > 0); Limb(hx, hy, kx, ky); Limb(kx, ky, ax, ay); c.Put(c.Curve([1, 2, 3], Roll(fx, up, tilt, fx - 5, 136 - up, fx + 13, 143 - up, fx - 5, 143 - up)), S, 3, .15); }
    /// <summary>Wirbelsäule, Rippen, Becken und ein Fetzen Stoff</summary>
    void Ribs()
    {
        c.Put(c.Chain(81, 50, 3, 81, 90, 3), S, 3, .15); c.Fill(c.Curve([], 64, 53, 81, 50, 98, 53, 95, 74, 81, 79, 67, 74), 0xFF120A14); c.Put(c.Chain(81, 50, 3, 81, 90, 3), S, 3, .15);
        for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { double y = 54 + i * 6.6, w = 18 - i * 1.8; c.Put(c.Chain(Cx + s * 2, y, 2.1, Cx + s * w, y + 1, 2.1, Cx + s * (w - 1), y + 4.6, 1.6, Cx + s * 7, y + 5.6, 1.3), S, 2, .15); }
        c.Put(c.Curve([], 69, 86, 81, 90, 93, 86, 91, 95, 81, 98, 71, 95), S, 4, .15); c.Put(c.Poly(70, 92, 92, 92, 95 + Wv(0), 112, 88, 106, 84, 118 + Wv(1), 79, 108, 73, 115 + Wv(2), 69, 106), C, 5, .03); c.Trim(T, 1.2, 69, 92, 93, 92);
    }
    void Shoe(double x, double up, double tilt) { var shoe = V(boots, Hide); c.Put(c.Curve([2, 3, 4], Roll(x, up, tilt, x - 8, 131 - up, x + 4, 130 - up, x + 17, 143 - up, x - 7, 143 - up)), shoe, 5, boots != null ? .5 : .1); }
    void Leg(Kind kind, double hx, double at, double up, double drop, double tilt)
    {
        bool plate = kind == Kind.Plate; var metal = V(vest, M); var shoe = V(boots, plate ? metal : Hide); var gold = Rim(boots ?? vest); var cloth = kind switch { Kind.Plate => Under, Kind.Bare => Brown, Kind.Apron => Clay.Four(0xFF7A7C98, 0xFF4E5074, 0xFF32344E, 0xFF1E2034), _ => Under };
        var an = Roll(at, up, tilt, at, 134 - up); double hy = 92 + drop, fx = an[0], ay = an[1]; var (kx, ky) = Joint(hx, hy, fx, ay, 22, (x, _) => x > 0); c.Put(c.Chain(hx, hy, 8.6, kx, ky, 6.8, fx, ay, 4.8), plate ? metal : cloth, 8, plate ? .5 : .05);
        bool tall = plate || boots is { Shape: 0 or 2 } || boots == null; double t = tall ? .12 : .5, tx = kx + (fx - kx) * t, ty = ky + (ay - ky) * t; c.Put(c.Chain(tx, ty, 6.9, fx, ay, 5), shoe, 7, boots != null || plate ? .6 : .12);
        c.Put(c.Curve([2, 3, 4], Roll(at, up, tilt, at - 8, 130 - up, at + 5, 129 - up, at + 18, 143 - up, at - 8, 143 - up)), shoe, 5, boots != null || plate ? .5 : .1); double dx = fx - kx, dy = ay - ky, d = Math.Sqrt(dx * dx + dy * dy) + 1e-6; c.Trim(boots != null || plate ? gold : Hide, 1.3, tx - dy / d * 6, ty + dx / d * 6, tx + dy / d * 6, ty - dx / d * 6);
        if (plate || boots is { Shape: 2 }) c.Put(c.Ball(kx + 1, ky, 5.4, 6), gold, 5, .7); if (boots is { Rarity: > 0 }) Stone(tx + 1, ty + 4, 2.1, Gem(boots));
    }
}
