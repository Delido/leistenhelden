using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Haltung in einem Augenblick. Atem -1 bis 1, Wind in Bogenmaß, Kraft 0 bis 1 = Waffe gehoben</summary>
readonly record struct Stance(double Breath, double Wind, double Power, bool Blink, double Turn);

/// <summary>
/// Die Helden in groß: aufrecht, breite Schultern, Rüstung aus einzelnen Platten. Mitte bei x = 81, Boden bei y = 143.
/// Gezeichnet wird von hinten nach vorne. Was der Held trägt, bestimmt Farbe und Form der Teile.
/// </summary>
sealed partial class Statue
{
    public const int Cx = 81, Foot = 143; readonly Clay c; readonly int cls, way; readonly Kit kit; readonly Stance p; readonly uint[] C, M, T, A, S; readonly uint eye, aura; double up; readonly Part? helm, vest, hands, boots, ring, neck;
    static readonly uint[] Steel = Clay.R(0x1a1c34, 0x31375a, 0x4f5b84, 0x7888b0, 0xa9b8d8, 0xdce8fa, 0xffffff), Under = Clay.R(0x0e0c1c, 0x1c1a34, 0x2e2c50, 0x474a74, 0x6a72a0, 0x9fb0d8, 0xe4eeff), Gold = Clay.R(0x3a1a18, 0x6e3a1c, 0xa8641f, 0xdc9a2e, 0xf8cc54, 0xffec9c, 0xffffff), Hide = Clay.R(0x1c1014, 0x341e1e, 0x553226, 0x7c4c34, 0xa87048, 0xcf9c6c, 0xecc89c),
        Bone = Clay.R(0x2a1c20, 0x54403c, 0x8a7060, 0xbca488, 0xe4d4b4, 0xfff4dc, 0xffffff), Skin = Clay.R(0x3a1a20, 0x7a3e34, 0xbc7050, 0xe8a076, 0xf8c49a, 0xffdcb8, 0xfff0d8), Wood = Clay.R(0x1a0e10, 0x341c18, 0x5a3422, 0x825030, 0xaa7444, 0xd0a068, 0xf0cc98), Leaf = Clay.R(0x0c1c18, 0x163424, 0x245430, 0x3c803a, 0x64ac44, 0xa0d85c, 0xe0f8a0), White = Clay.R(0x3a3450, 0x5e5878, 0x8c88a8, 0xb8b6cc, 0xdcdce8, 0xf6f6ff, 0xffffff), Ginger = Clay.R(0x3a1010, 0x6c2214, 0xa03c18, 0xd0601e, 0xf08a34, 0xffb860, 0xffe0a0), Brown = Clay.R(0x180c0c, 0x301a14, 0x4c2c1c, 0x6c4228, 0x905e38, 0xb88450, 0xe0b480), Blond = Clay.R(0x402010, 0x7a4818, 0xb47a24, 0xdca83c, 0xf8d468, 0xfff0a0, 0xffffff);
    static readonly uint[][] Dyes = [Clay.Four(0xFF6FA8F8, 0xFF3F74D8, 0xFF2A4C9C, 0xFF1C3068, .3), Clay.Four(0xFF7CC060, 0xFF3E8444, 0xFF265C38, 0xFF163A28, .2), Clay.Four(0xFFB884F8, 0xFF7C48D0, 0xFF50289C, 0xFF301868, .3), Clay.Four(0xFFFFF8E8, 0xFFE4D6B8, 0xFFB09870, 0xFF705840), Clay.Four(0xFF7880A4, 0xFF4A5278, 0xFF2E3452, 0xFF1C2034), Clay.Four(0xFFD07040, 0xFF9C4830, 0xFF6C2C24, 0xFF441A1C), Clay.Four(0xFF5E9C84, 0xFF34685A, 0xFF1E443E, 0xFF122A2A), Clay.Four(0xFFF8B058, 0xFFC87A30, 0xFF8C4C22, 0xFF542C18), Clay.Four(0xFFA8C060, 0xFF6C8C3C, 0xFF45602C, 0xFF283C1E)];
    static readonly uint[] Capes = [0xB81C38, 0x2C7040, 0x3458C0, 0xC89030, 0xA02038, 0x6C3824, 0x3C2858, 0x9C5020, 0x4C7030];

    Statue(int cls, int look, Kit kit, Stance p, Clay? on = null, Foe? foe = null)
    {
        c = on ?? new();         this.cls = cls; this.kit = kit; this.p = p; way = look >= 10 ? cls * 2 + look / 10 - 1 : -1; helm = kit[Slot.Helm]; vest = kit[Slot.Rüstung]; hands = kit[Slot.Handschuhe]; boots = kit[Slot.Stiefel]; ring = kit[Slot.Ring]; neck = kit[Slot.Amulett]; aura = kit.Aura;
        var l = way >= 0 ? Chibi.Looks[way] : null; var d = Chibi.Dress[look % 10]; eye = l?.Eye ?? (cls == 6 ? 0xFF8CFF5A : 0xFF58E8FF);
        C = d.Length > 0 ? Clay.Four(d[0], d[1], d[2], d[3], .7) : l != null ? Clay.Four(l.Cloth[0], l.Cloth[1], l.Cloth[2], l.Cloth[3], .25) : Dyes[cls]; M = d.Length > 0 ? Clay.Three(d[4], d[5], d[6]) : l != null ? Clay.Three(l.Metal[0], l.Metal[1], l.Metal[2]) : Steel; T = d.Length > 0 ? Gold : l != null ? Clay.Three(Sprites.Mix(l.Trim[0], 0xFFFFFFFF, .2), l.Trim[0], Sprites.Mix(l.Trim[1], 0xFF200818, .25)) : Gold;
        uint cape = l?.Accent[0] ?? (d.Length > 0 ? d[2] : Capes[cls] | 0xFF000000); A = Clay.Four(Sprites.Mix(cape, 0xFFFFFFFF, .3), cape, Sprites.Mix(cape, 0xFF140820, .4), Sprites.Mix(cape, 0xFF140820, .65), .15); S = l is { Skin.Length: > 0 } ? Clay.Four(Sprites.Mix(l.Skin[0], 0xFFFFFFFF, .3), l.Skin[0], l.Skin[1], Sprites.Mix(l.Skin[1], 0xFF140820, .5)) : Skin;
        this.foe = foe; if (foe != null) (C, M, T, A, S, eye) = (foe.C, foe.M, foe.T, foe.A, foe.S, foe.Eye);
    }
    /// <summary>Farben eines Gegners mit Heldenkörper. Bones = nur Knochen</summary>
    internal sealed record Foe(uint[] C, uint[] M, uint[] T, uint[] A, uint[] S, uint Eye, bool Bones, int Rank);
    readonly Foe? foe;
    public static Clay Draw(int cls, int look, Kit kit, Stance p) { var s = new Statue(cls, look, kit, p); s.All(); return s.c; }

    enum Kind { Plate, Cloth, Robe, Bare, Apron }
    Kind Body => way >= 0 ? Chibi.Looks[way].Name switch { "Paladin" or "Todesritter" or "Kriegsmaschine" => Kind.Plate, "Windläufer" or "Schattenjäger" or "Phantom" or "Duellant" => Kind.Cloth, "Bärenkrieger" or "Dämonenblut" => Kind.Bare, "Sprengmeister" => Kind.Apron, _ => Kind.Robe } : cls switch { 0 => Kind.Plate, 1 or 4 => Kind.Cloth, 5 => Kind.Bare, 7 => Kind.Apron, _ => Kind.Robe };
    static uint[] Of(Part q) { var m = Data.MatRamp(q.Mat); return Clay.Three(m[0], m[1], m[2]); }
    uint[] V(Part? q, uint[] or) => q != null ? Of(q) : or; static uint[] Gem(Part q) => Clay.Jewel(Data.RarityColor[q.Rarity]); uint[] Rim(Part? q) => q is { Rarity: >= 3 } ? Gold : q != null ? Clay.Three(0xFFF0E0C0, 0xFFB09068, 0xFF6C5040) : T;
    double Br => p.Breath * .9; double x0, y0; void At(double y, double x = 0) { c.Dy = y + y0; c.Dx = x + x0; }
    static double[] Mirror(double[] q) { var o = new double[q.Length]; int n = q.Length / 2; for (int i = 0; i < n; i++) { o[i * 2] = 2 * Cx - q[(n - 1 - i) * 2]; o[i * 2 + 1] = q[(n - 1 - i) * 2 + 1]; } return o; }
    void Stone(double x, double y, double r, uint[] g) { if (c.Small) { int q = r * c.Z > 1.6 ? 3 : 2; c.Dot(x, y, g[2], q, q, -q / 2, -q / 2); c.Dot(x, y, g[4], q - 1, q - 1, -q / 2, -q / 2); c.Dot(x, y, g[6], 1, 1, -q / 2, -q / 2); return; } c.Put(c.Curve([0, 1, 2, 3], x, y - r * 1.45, x + r, y, x, y + r * 1.45, x - r, y), T, 3, .7, true); c.Put(c.Curve([0, 1, 2, 3], x, y - r * .95, x + r * .62, y, x, y + r * .95, x - r * .62, y), g, 2, .8, true, false, 0, .15); }

    void All()
    {
        var kind = Body; string back = way >= 0 ? Chibi.Looks[way].Back : cls switch { 4 => "Scarf", 7 => "Pack", 6 => "Rags", _ => "Cape" }; At(0); Behind(back); if (kind == Kind.Robe) Robe(); else Legs(kind); At(Br * .6); Chest(kind); Belt(kind); At(Br); Neck(kind);
        // Waffenarm: Schulter, Ellbogen, Hand
        double lift = p.Power; var (hx, hy) = cls switch { 1 => (124.0, 84.0), 2 or 3 or 6 or 8 => (126.0, 86.0), _ => (127.0, 82.0) }; hy -= lift * (cls is 2 or 6 or 8 ? 9 : 16); hx -= lift * 2; var (ax, ay) = cls switch { 2 or 8 => (3.0, -78.0), 6 => (5.0, -78.0), 1 => (2.0, -78.0), 3 => (7.0, -78.0), 5 => (5.0, -78.0), 7 => (6.0, -78.0), _ => (15.0, -78.0) }; ax *= 1 - lift * .8;
        At(0); double sy = 62 + Br, ex = 112 + lift * 3, ey = 81 - lift * 10 + Br * .6; var sleeve = kind switch { Kind.Plate => V(vest, M), Kind.Bare => S, _ => C }; Arm(kind, sleeve, 105, sy, ex, ey, hx, hy, 1); Weapon(hx, hy, ax, ay); Hand(hx, hy, true); LeftArm(kind, sleeve, sy); Pads(kind);
        Offhand(); At(Br * 1.25, p.Turn); Head(); At(0);
    }

    // ---------- Rücken ----------
    void Behind(string back)
    {
        double w = p.Wind; double W(double k, double a = 2.4) => Math.Sin(w + k) * a;
        void Cape(bool rag)
        {
            double r = rag ? 7 : 0; c.Put(c.Curve([4, 5, 6, 7, 8, 9, 10, 11], 64, 50, 98, 50, 108, 80, 110 + W(0, 1), 112, 112 + W(.4, 1.5), 137, 96, 133 - r, 84 + W(1, 1), 139, 66, 134 - r, 50 + W(2, 1.5), 140, 36, 133 - r + W(2.4, 1), 18 + W(3, 3), 137 + W(3, 2), 8 + W(3.4, 3.5), 127 + W(3.4, 3), 26 + W(2.6, 2), 108 + W(2.6), 42 + W(2, 1), 80), A, 9, 0, tint: -.1);
            void Fold(double x1, double y1, double x2, double y2, double x3, double y3, double x4, double y4, double k) => c.Put(c.Chain(x1, y1, 1.5, x2 + W(k, .6), y2, 3.2, x3 + W(k + .5, 1.6), y3, 4.6, x4 + W(k + 1, 3), y4 + W(k + 1, 1.5), 4), A, 4.5, .05, line: false, tint: -.01); Fold(60, 56, 48, 80, 30, 108, 14, 130, 2.4); Fold(64, 60, 54, 88, 42, 112, 34, 129, 1.6); Fold(98, 60, 103, 90, 105, 112, 104, 131, -.4);
        }
        switch (back)
        {
            case "Cape": Cape(false); break; case "Rags": Cape(true); break;
            case "Scarf": Cape(true); c.Put(c.Chain(66, 52, 5, 48, 56 + W(1), 4.4, 30, 52 + W(2, 4), 4, 12, 58 + W(3, 6), 2.4), A, 4, .05, tint: .06); break;
            case "Wings":
                foreach (int s in new[] { -1, 1 }) for (int i = 6; i >= 0; i--) { double a = (.18 + i * .21 + W(0, .05)) * (s < 0 ? 1 : .9), len = 76 - i * 6.5, x0 = Cx + s * 10, y0 = 62 + i * 2, dx = Math.Cos(a) * s, dy = -Math.Sin(1.15 - a), e = Math.Sqrt(dx * dx + dy * dy); dx /= e; dy /= e; c.Put(c.Curve([2], x0, y0 - 3, x0 + dx * len * .6 - dy * 6 * s, y0 + dy * len * .6 + dx * 6 * s, x0 + dx * len, y0 + dy * len, x0 + dx * len * .6 + dy * 5 * s, y0 + dy * len * .6 - dx * 5 * s, x0, y0 + 5), White, 5, .2); c.Line(0xFFB8B6CC, .5, x0 + dx * 12, y0 + dy * 12, x0 + dx * (len - 8), y0 + dy * (len - 8)); }
                break;
            case "Clock":
                Cape(false); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6 + w * .16; c.Put(c.Chain(Cx + Math.Cos(a) * 42, 44 + Math.Sin(a) * 42, 4.5, Cx + Math.Cos(a) * 47, 44 + Math.Sin(a) * 47, 3.4), T, 4, .6); } c.Put(c.Ball(Cx, 44, 43), T, 5, .6); c.Put(c.Ball(Cx, 44, 36), Under, 4, .2); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; c.Line(T[5], .9, Cx + Math.Cos(a) * 30, 44 + Math.Sin(a) * 30, Cx + Math.Cos(a) * 34, 44 + Math.Sin(a) * 34); } c.Line(eye, 1.2, Cx, 44, Cx + Math.Cos(w) * 31, 44 + Math.Sin(w) * 31); break;
            case "Moon": Cape(false); { var m = c.Curve([0, 4], 118, 6, 82, -2, 42, 22, 38, 62, 62, 92, 50, 62, 58, 30, 86, 12); c.Put(m, Clay.Jewel(0xFFB8C8FF), 9, .3, tint: -.05); c.Lit(m, .5f); } break;
            case "Orbs": Cape(false); for (int i = 0; i < 3; i++) { double a = w + i * Math.Tau / 3; var m = c.Ball(Cx - 2 + Math.Cos(a) * 56, 46 + Math.Sin(a) * 15, 6); c.Put(m, Clay.Jewel(0xFF4CC0FF), 6, .8); c.Lit(m); } break;
            case "Flames": for (int k = 0; k < 2; k++) for (int i = 0; i < 9; i++) { double x = 42 + i * 9.8, h = 38 + Math.Sin(i * 2.3 + w * 2) * 10 - Math.Abs(i - 4) * 2 - k * 14; var m = c.Curve([1], x - 9, 72, x + W(i, 4), 66 - h, x + 9, 72, x, 92); c.Put(m, k == 0 ? Clay.R(0x3a0808, 0x7a1810, 0xc03414, 0xf06820, 0xffa838, 0xffe070, 0xfff8d0) : Clay.R(0x7a1810, 0xc03414, 0xf06820, 0xffa838, 0xffe070, 0xfff8d0, 0xffffff), 8, 0, line: k == 0, shade: 0); c.Lit(m, .5f); } break;
            case "Pack" or "Cannon" or "Dynamite" or "Vials":
                c.Put(c.Curve([], 44, 46, 74, 42, 92, 44, 96, 84, 60, 90, 42, 82), Hide, 7, .1); if (back is "Pack" or "Cannon") foreach (var (x, y) in new[] { (50.0, 18.0), (61.0, 26.0) }) { c.Put(c.Chain(x, 50, 4.4, x, y, 4), Steel, 4, .6); c.Put(c.Chain(x - 3.5, y, 2.2, x + 3.5, y, 2.2), Gold, 2, .7); for (int i = 0; i < 3; i++) { double u = (p.Wind / Math.Tau + i / 3.0 + x * .01) % 1; c.Put(c.Ball(x - u * 8 + W(i), y - 5 - u * 16, 2 + u * 3), White, 4, 0, line: false, shade: 0, tint: -.25); } }
                if (back == "Cannon") { c.Put(c.Chain(34, 34, 8, 74, 44, 9), Steel, 8, .6); c.Put(c.Chain(36, 34.5, 9.4, 39, 35.3, 9.4), Gold, 3, .7); c.Fill(c.Ball(33, 33.6, 3.4, 5.4), 0xFF120810); }
                if (back == "Dynamite") for (int i = 0; i < 4; i++) { double x = 46 + i * 7; c.Put(c.Chain(x, 52, 3.4, x - 3, 30 + i % 2 * 4, 3.4), Clay.Jewel(0xFFC83028), 3, .2); c.Line(0xFFE8D8B0, .6, x - 3, 27 + i % 2 * 4, x - 6, 20 + i % 2 * 4); var m = c.Ball(x - 6, 19 + i % 2 * 4, 1.6 + W(i, .5)); c.Fill(m, 0xFFFFE070); c.Lit(m); }
                if (back == "Vials") for (int i = 0; i < 3; i++) { var m = c.Chain(48 + i * 9, 54, 4, 48 + i * 9, 42, 2.4); c.Put(m, Clay.Jewel(i == 1 ? 0xFFB050E0 : 0xFF8CE040), 4, .8); c.Put(c.Chain(48 + i * 9, 39, 2, 48 + i * 9, 37.6, 2), Wood, 2, .1); }
                break;
        }
    }

    // ---------- Beine und Gewand ----------
    void Legs(Kind kind)
    {
        bool plate = kind == Kind.Plate; var metal = V(vest, M); var shoe = V(boots, plate ? metal : Hide); var gold = Rim(boots ?? vest); var cloth = kind switch { Kind.Plate => Under, Kind.Bare => Brown, Kind.Apron => Clay.Four(0xFF7A7C98, 0xFF4E5074, 0xFF32344E, 0xFF1E2034), _ => Under };
        foreach (int s in new[] { -1, 1 })
        {
            double hx = s < 0 ? 71 : 90, kx = s < 0 ? 62 : 100, ax = s < 0 ? 57 : 105; c.Put(c.Chain(hx, 92, 8.4, (hx + kx) / 2, 102, 8, kx, 111, 6.3, (kx + ax) / 2, 122, 5.6, ax, 133, 4.4), cloth, 8, plate ? .35 : .05); if (!plate) { c.Line(cloth[1], .6, hx - s * 3, 101, kx + s * 1, 104); c.Line(cloth[1], .6, kx - s * 5, 108, kx + s * 2, 107); }
            if (plate) c.Put(c.Chain(hx + s * 1.5, 94, 6.6, kx, 107, 5.6), metal, 7, .5);
            bool tall = plate || boots is { Shape: 0 or 2 } || boots == null; double top = tall ? 114 : 121, tx = kx + (ax - kx) * (top - 111) / 22; c.Put(c.Chain(tx, top, 6.3, kx + (ax - kx) * .5, 123, 6.4, ax, 133, 4.6), shoe, 7, boots != null || plate ? .6 : .12); if (boots != null || plate) c.Line(shoe[1], .5, kx - s, 118, ax - s * .6, 132); else for (int i = 0; i < 3; i++) c.Line(shoe[5], .5, ax - 4 - s * i * .8, 119 + i * 4, ax + 3 - s * i * .8, 120.5 + i * 4);
            double[] f = [ax - s * 5, 132, ax + s * 3, 131, ax + s * 8, 136, ax + s * 14, 140.5, ax + s * 13, 143, ax - s * 6, 143]; c.Put(c.Curve([3, 4, 5], f), shoe, 5, boots != null || plate ? .5 : .1); for (int i = 0; i < 3; i++) if (boots != null || plate) c.Line(shoe[1], .45, ax + s * (1 + i * 3.6), 133.5 + i * 1.9, ax + s * (-.5 + i * 3.8), 142);
            if (plate || boots is { Shape: 2 }) c.Put(c.Curve([2, 6], kx - 7, 110, kx - 4, 105, kx, 103, kx + 4, 105, kx + 7, 110, kx + 3, 115.5, kx, 119, kx - 3, 115.5), gold, 5, .7); else c.Trim(boots != null ? gold : Hide, 1.5, tx - 6, top - 1, tx, top + 1, tx + 6, top - 1.5);
            c.Trim(gold, .9, ax - s * 4.6, 130.6, ax, 132.4, ax + s * 4.4, 130.2); if (boots is { Rarity: > 0 }) Stone(tx + s * .6, tall ? top + 3 : top + 2, 2.1 + boots.Rarity * .1, Gem(boots)); if (boots is { Rarity: >= 5 }) c.Put(c.Curve([0, 1, 2], ax + s * 4, 128, ax + s * 13, 117, ax + s * 7, 131), gold, 3, .7);
        }
        Skirt(kind);
    }
    void Skirt(Kind kind)
    {
        bool plate = kind == Kind.Plate; var metal = V(vest, M); At(Br * .3);
        if (plate)
        {
            c.Put(c.Poly(74, 88, 88, 88, 91 + Math.Sin(p.Wind) * .8, 112, 86, 118, 81 + Math.Sin(p.Wind) * 1.2, 123, 76, 118, 71, 112), C, 6, 0, tint: .04); c.Trim(T, .7, 74.5, 90, 72, 111.5, 81 + Math.Sin(p.Wind) * 1.2, 121.5, 90 + Math.Sin(p.Wind) * .8, 111.5, 87.5, 90); c.Put(c.Curve([0, 1, 2, 3], 81, 101, 84.5, 106, 81, 113, 77.5, 106), T, 2.5, .6, true);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { double y = 84 + i * 6.2, x0 = Cx + s * (5.5 + i * .6), x1 = Cx + s * (17 + i * 2.2); c.Put(c.Curve([0, 1, 2, 4], x0, y, x1 - s, y - 1, x1 + s * 1.4, y + 6.4, Cx + s * (12 + i), y + 9.5, x0 + s * .4, y + 7.5), metal, 5, .5); } c.Trim(Rim(vest), .7, Cx + s * 7, 104.2, Cx + s * 14, 106, Cx + s * 22.4, 102.8); }
        }
        else if (kind == Kind.Cloth) { foreach (int s in new[] { -1, 1 }) { double k = Math.Sin(p.Wind + s) * 1.2; c.Put(c.Curve([0, 1, 2, 3, 4], Cx + s * 2, 82, Cx + s * 17, 81, Cx + s * 24 + k, 108, Cx + s * 13 + k, 112, Cx + s * 3, 100), C, 7, .03); c.Trim(T, .7, Cx + s * 23.4 + k, 107.4, Cx + s * 13 + k, 111, Cx + s * 3.6, 99.6); } }
        else if (kind == Kind.Bare) { for (int i = 0; i < 9; i++) { double x = 61 + i * 5, k = Math.Sin(p.Wind + i * .7); c.Put(c.Curve([1], x - 4, 84, x + k, 105 + i % 2 * 4, x + 4.5, 84), i % 2 == 0 ? Hide : Brown, 4, .03); } c.Put(c.Poly(74, 86, 88, 86, 90, 108, 81, 115, 72, 108), C, 6, .03); c.Trim(T, .7, 72.6, 107, 81, 113.6, 89.4, 107); }
        else { c.Put(c.Curve([0, 1, 2, 5], 66, 84, 96, 84, 101 + Math.Sin(p.Wind), 112, 92, 120, 70, 120, 61, 112), Hide, 7, .08); c.Trim(T, .7, 62.4, 111.6, 71, 118.6, 91.4, 118.6, 99.8, 111.6); foreach (int s in new[] { -1, 1 }) { c.Put(c.Curve([0, 1, 2, 3], Cx + s * 5, 97, Cx + s * 15, 96, Cx + s * 15.6, 107, Cx + s * 5.6, 108), Brown, 3, .05); c.Line(Hide[5], .5, Cx + s * 5.4, 99.4, Cx + s * 14.8, 98.6); } }
    }
    void Robe()
    {
        double w = p.Wind; double W(double k, double a = 1.6) => Math.Sin(w + k) * a; var shoe = V(boots, Hide); if (!c.Small) foreach (int s in new[] { -1, 1 }) { c.Put(c.Curve([2, 3], Cx + s * 7, 135, Cx + s * 17, 134, Cx + s * 24, 143, Cx + s * 5, 143), shoe, 5, boots != null ? .5 : .1); if (boots is { Rarity: > 0 }) Stone(Cx + s * 15, 138.6, 1.8, Gem(boots)); }
        c.Put(c.Curve([0, 1, 4, 5, 6, 7, 8], 67, 80, 95, 80, 103, 100, 110 + W(0), 124, 115 + W(.4), 138, 98, 141, 81, 138.5, 64, 141, 46 + W(1), 139, 51 + W(.8), 124, 59, 100), C, 12, .02); void Fold(double x1, double x2, double x3, double k) => c.Put(c.Chain(x1, 88, 1.4, x2, 112, 2.8, x3 + W(k), 136, 4.2), C, 4.5, .03, line: false, tint: .02); Fold(70, 62, 54, .8); Fold(73, 69, 66, 1.2); Fold(92, 99, 108, .2); Fold(89, 93, 97, .6);
        // Mittelbahn mit Borten
        c.Put(c.Poly(74, 84, 88, 84, 92, 139, 81, 136.5, 70, 139), A, 7, .02, tint: .02); c.Trim(T, .8, 74.6, 86, 71, 138); c.Trim(T, .8, 87.4, 86, 91, 138); for (int i = 0; i < 3; i++) c.Put(c.Curve([0, 1, 2, 3], 81, 98 + i * 12, 84 - i * .2, 102.4 + i * 12, 81, 107 + i * 12, 78 + i * .2, 102.4 + i * 12), T, 2.5, .6, true); c.Trim(T, 1, 47 + W(1), 137.4, 64, 139.4, 69, 138.2); c.Trim(T, 1, 93, 138.2, 98, 139.4, 114 + W(.4), 136.6);
    }

    // ---------- Rumpf ----------
    void Chest(Kind kind)
    {
        var metal = V(vest, M); var rim = Rim(vest);
        if (kind == Kind.Plate)
        {
            for (int i = 0; i < 3; i++) c.Put(c.Curve([0, 2, 3, 4], 67.5 - i * .4, 86 - i * 4.2, 81, 88.5 - i * 4.2, 94.5 + i * .4, 86 - i * 4.2, 94 + i * .5, 80 - i * 4.2, 68 - i * .5, 80 - i * 4.2), Under, 4, .45); Plate(metal, rim, 1); return;
        }
        var top = kind == Kind.Bare ? S : C; c.Put(c.Curve([0, 6], 60, 54, 70, 49, 92, 49, 102, 54, 101, 66, 95, 78, 96, 88, 66, 88, 67, 78, 61, 66), top, 14, kind == Kind.Bare ? .12 : .03);
        if (kind == Kind.Bare)
        {
            foreach (int s in new[] { -1, 1 }) { c.Put(c.Curve([], Cx + s * 1, 56, Cx + s * 12, 53, Cx + s * 19, 58, Cx + s * 15, 67, Cx + s * 5, 69, Cx + s * 1, 66), S, 7, .12, line: false, shade: .45, tint: .03); for (int i = 0; i < 3; i++) c.Put(c.Ball(Cx + s * 4.6, 73 + i * 5, 4.2, 2.6), S, 3, .08, line: false, shade: .4); } c.Line(S[2], .6, 81, 56, 81, 85);
            if (vest == null) { c.Put(c.Chain(62, 54, 2.6, 98, 82, 2.6), Hide, 2.4, .15); c.Put(c.Ball(80, 68, 4.4), T, 3, .7); }
            else { foreach (int s in new[] { -1, 1 }) c.Put(c.Chain(Cx + s * 19, 54, 2.2, Cx, 68, 2.4, Cx + s * 15, 83, 2.2), Hide, 2, .15); c.Put(c.Curve([0, 2, 4], 70, 60, 81, 58, 92, 60, 90, 70, 81, 77, 72, 70), metal, 7, .6); c.Trim(rim, .8, 70.6, 60.6, 81, 59, 91.4, 60.6, 89.6, 70, 81, 76.4, 72.4, 70, 70.6, 60.6); Stone(81, 67, 3 + vest.Rarity * .1, Gem(vest)); }
            return;
        }
        if (kind == Kind.Robe) { c.Put(c.Poly(75, 50, 87, 50, 87.5, 88, 74.5, 88), A, 6, .02); c.Trim(T, .8, 70, 50, 75, 66, 75, 86); c.Trim(T, .8, 92, 50, 87, 66, 87, 86); foreach (int s in new[] { -1, 1 }) c.Put(c.Chain(Cx + s * 11, 62, 1, Cx + s * 12, 84, 2.2), C, 2, .03, line: false); }
        else { c.Put(c.Curve([0, 1, 4, 5], 64, 54, 76, 51, 81, 62, 86, 51, 98, 54, 96, 78, 95, 87, 67, 87, 66, 78), kind == Kind.Apron ? Hide : Brown, 9, .12); for (int i = 0; i < 4; i++) { c.Line(Hide[6], .55, 78.4, 64 + i * 5.4, 83.6, 66.4 + i * 5.4); c.Line(Hide[6], .55, 83.6, 64 + i * 5.4, 78.4, 66.4 + i * 5.4); } c.Put(c.Chain(62, 55, 2, 97, 80, 2), Hide, 2, .2); for (int i = 0; i < 3; i++) c.Put(c.Ball(70 + i * 9, 61.6 + i * 6.4, 1.5), T, 1.5, .7, line: false); }
        if (vest != null) Plate(metal, rim, kind == Kind.Robe ? .78 : .86); else if (kind == Kind.Robe) Stone(81, 64, 3.4, Clay.Jewel(eye));
    }
    /// <summary>Brustpanzer mit Kante, Borten und Stein. z = Größe</summary>
    void Plate(uint[] m, uint[] rim, double z)
    {
        double X(double x) => Cx + (x - Cx) * z; double Y(double y) => 50 + (y - 50) * (z < 1 ? z * .96 : 1); c.Put(c.Curve([8], X(57), Y(55), X(64), Y(49), X(81), Y(52), X(98), Y(49), X(105), Y(55), X(104), Y(66), X(96.5), Y(76), X(88), Y(79.5), X(81), Y(82), X(74), Y(79.5), X(65.5), Y(76), X(58), Y(66)), m, 15 * z, .55, k: 1.15);
        foreach (int s in new[] { -1, 1 }) { c.Line(m[1], .6, X(81 + s * 1.5), Y(70), X(81 + s * 10), Y(73), X(81 + s * 19), Y(68)); c.Line(m[5], .45, X(81 + s * 1.5), Y(71), X(81 + s * 10), Y(74), X(81 + s * 18), Y(69.4)); } c.Line(m[2], .5, 81, Y(54), 81, Y(81)); c.Line(m[5], .5, 80, Y(55), 80, Y(80));
        c.Trim(rim, 1, X(60), Y(57), X(66), Y(52.5), X(73), Y(57), X(81), Y(60), X(89), Y(57), X(96), Y(52.5), X(102), Y(57)); c.Trim(rim, .9, X(66), Y(76.5), X(74), Y(80), X(81), Y(82.4), X(88), Y(80), X(96), Y(76.5)); if (vest is { Rarity: >= 5 }) foreach (int s in new[] { -1, 1 }) c.Trim(rim, .7, X(81 + s * 6), Y(66), X(81 + s * 13), Y(62), X(81 + s * 20), Y(64)); Stone(81, Y(67), 4 + (vest?.Rarity ?? 2) * .12, vest is { Rarity: > 0 } ? Gem(vest) : Clay.Jewel(eye));
    }
    void Belt(Kind kind)
    {
        c.Put(c.Curve([0, 2, 3, 5], 66, 84.5, 81, 87.5, 96, 84.5, 96, 88.5, 81, 92, 66, 88.5), Hide, 3, .15); c.Put(c.Curve([0, 1, 2, 3, 4], 76, 84.5, 86, 84.5, 87.5, 89, 81, 94, 74.5, 89), T, 3.5, .7); c.Fill(c.Ball(79, 88, 1), 0xFF08060E); c.Fill(c.Ball(83, 88, 1), 0xFF08060E);
        if (kind is Kind.Cloth or Kind.Apron) foreach (int s in new[] { -1, 1 }) { c.Put(c.Curve([], Cx + s * 10, 87, Cx + s * 17, 86, Cx + s * 18, 94, Cx + s * 10, 95), Hide, 3, .1); c.Trim(T, .6, Cx + s * 10.5, 89.5, Cx + s * 17.4, 88.6); }
    }
    void Neck(Kind kind)
    {
        if (kind == Kind.Plate) { c.Put(c.Curve([], 69, 48, 74, 43, 89, 43, 94, 48, 90, 54, 81, 57, 72, 54), Under, 6, .5); c.Trim(T, .8, 70, 49, 75, 53.6, 81, 55.6, 88, 53.6, 93, 49); }
        else { c.Put(c.Chain(82, 44, 7, 82, 51, 7.6), S, 7, .05); if (kind != Kind.Bare) c.Put(c.Curve([0, 4], 68, 50, 73, 45, 82, 52, 91, 45, 96, 50, 90, 57, 81, 60, 73, 57), kind == Kind.Robe ? C : A, 5, .04); }
        if (neck == null) return; var m = Of(neck); double y = vest != null ? 0 : 4; foreach (int s in new[] { -1, 1 }) c.Put(c.Chain(Cx + s * 14, 51, 1, Cx + s * 9, 57 + y * .6, 1, Cx + s * 2, 61 + y, 1), m, 1.3, .8, shade: .4); c.Put(c.Ball(81, 64 + y, 4.2 + neck.Rarity * .1), m, 3, .8); c.Put(c.Ball(81, 64 + y, 2.7 + neck.Rarity * .08), neck.Rarity > 0 ? Gem(neck) : T, 3, .9, line: false, shade: 0, tint: .06);
    }

    // ---------- Arme ----------
    void Arm(Kind kind, uint[] sleeve, double sx, double sy, double ex, double ey, double hx, double hy, int s)
    {
        bool plate = kind == Kind.Plate, bare = kind == Kind.Bare; if (plate) c.Put(c.Chain(sx, sy, 6.2, ex, ey, 5.4, hx, hy, 4), Under, 6, .3); var fore = hands != null ? Of(hands) : plate ? sleeve : Hide; double w = Math.Atan2(hy - ey, hx - ex), cx = Math.Cos(w), cy = Math.Sin(w), len = Math.Sqrt((hx - ex) * (hx - ex) + (hy - ey) * (hy - ey));
        c.Put(c.Chain(sx, sy, bare ? 7.4 : 6.6, (sx + ex) / 2 + s * .8, (sy + ey) / 2, bare ? 7.6 : 6.2, ex, ey, bare ? 5.8 : 5.4), sleeve, 7, plate ? .5 : bare ? .12 : .03); if (kind == Kind.Robe) c.Put(c.Curve([2, 3], ex - 5, ey - 4, ex + cx * len * .55 - cy * 6, ey + cy * len * .55 - 6, ex + cx * len * .62, ey + cy * len * .6 + 13, ex - 4, ey + 15, ex - 6, ey + 4), sleeve, 6, .03); else c.Put(c.Chain(ex, ey, 5.2, ex + cx * len * .5, ey + cy * len * .5, 5.4, hx - cx * 3, hy - cy * 3, 4), plate ? sleeve : bare ? S : sleeve, 6, plate ? .5 : bare ? .12 : .03);
        double from = hands?.Shape is 2 or 3 || plate ? .22 : .42; c.Put(c.Chain(ex + cx * len * from, ey + cy * len * from, 6, hx - cx * 3.4, hy - cy * 3.4, 4.6), fore, 6, hands != null || plate ? .6 : .12); void Ring(double at, double r, uint[] t) { double a = ex + cx * len * at, b = ey + cy * len * at; c.Trim(t, 1, a - cy * r, b + cx * r, a + cy * r, b - cx * r); } Ring(from, 6, hands != null ? Rim(hands) : T); Ring(1 - 3.6 / len, 4.6, hands != null ? Rim(hands) : T); if (hands is { Rarity: > 0 }) Stone(ex + cx * len * (from + .3), ey + cy * len * (from + .3), 1.9 + hands.Rarity * .1, Gem(hands));
        if (plate) c.Put(c.Curve([4], ex - 5, ey - 1, ex, ey - 4, ex + 5, ey, ex + 4, ey + 6, ex - 2 + s * 2, ey + 9, ex - 6, ey + 5), Rim(vest), 5, .6);
    }
    void Hand(double x, double y, bool grip)
    {
        var r = hands != null ? Of(hands) : Body == Kind.Plate ? V(vest, M) : S; c.Put(c.Curve([], x - 5, y - 4, x + 1, y - 5.5, x + 5, y - 3, x + 5, y + 3, x, y + 5, x - 5, y + 3), r, 4, hands != null || Body == Kind.Plate ? .5 : .1); for (int i = 0; i < 3; i++) c.Line(r[1], .45, x - 1.2, y - 2.4 + i * 2.6, x + 4.6, y - 2 + i * 2.5); if (ring != null && grip) { c.Trim(Of(ring), .8, x - .6, y - 2.6, x + 5, y - 2.2); c.Put(c.Ball(x + 2.4, y - 2.8, 1.7 + ring.Rarity * .05), Gem(ring), 2, .9, shade: 0, tint: .1); }
    }
    void LeftArm(Kind kind, uint[] sleeve, double sy)
    {
        var (ex, ey, hx, hy) = cls switch { 0 => (49.0, 80.0, 50.0, 92.0), 2 or 6 or 8 => (45.0, 80.0, 36.0, 74.0), 3 => (46.0, 81.0, 55.0, 86.0), _ => (46.0, 81.0, 43.0, 98.0) }; if (cls is 2 or 6 or 8) hy -= p.Power * 8 - Br * .5; Arm(kind, sleeve, 57, sy, ex, ey + Br * .5, hx, hy, -1); if (cls != 0) Hand(hx, hy, false);
    }
    void Pads(Kind kind)
    {
        bool big = vest != null || kind == Kind.Plate; int rar = vest?.Rarity ?? 2; var m = V(vest, kind == Kind.Plate ? M : kind == Kind.Bare ? Hide : C); var rim = Rim(vest); At(Br); double z = big ? kind == Kind.Plate ? 1 : .8 : .74;
        foreach (int s in new[] { -1, 1 })
        {
            double q = Cx + s * (kind == Kind.Plate ? 28 : 26); double X(double v) => q + s * v * z; double Y(double v) => 55 + (v - 55) * z; double metal = big ? .6 : .05;
            if (kind == Kind.Bare) for (int i = 0; i < 6; i++) { double a = i * 4.4 - 11; c.Put(c.Curve([1], X(a - 3), 56, X(a + Math.Sin(p.Wind + i) * .8), 71 - Math.Abs(a) * .2, X(a + 4), 56), i % 2 == 0 ? Brown : Hide, 3, .03); }
            if (big) for (int i = 2; i > 0; i--) c.Put(c.Curve([2, 3], X(-9 + i), Y(58 + i * 5), X(3 + i * .4), Y(54 + i * 6), X(11 - i * .3), Y(60 + i * 6.2), X(9 - i), Y(68 + i * 5.4), X(0), Y(65 + i * 5.4), X(-8 + i), Y(66 + i * 4)), m, 5, .5);
            if (big && rar >= 3) c.Put(c.Curve([2], X(3), Y(47), X(9.5), Y(49), X(14 + rar * .3), Y(40 - rar * 1.5), X(1), Y(42.5)), m, 4, .7); if (big && rar >= 6) c.Put(c.Curve([2], X(-3), Y(47), X(2), Y(48), X(5), Y(31), X(-5), Y(43)), rim, 4, .7);
            c.Put(c.Curve([4], X(-12), Y(51), X(-5), Y(44), X(4), Y(43.5), X(11.5), Y(50), X(14), Y(61), X(9), Y(65.5), X(2), Y(62), X(-6), Y(62), X(-12), Y(58)), m, 11 * z, metal, k: 1.1); c.Trim(rim, .9, X(-11.5), Y(58.5), X(-6), Y(61.8), X(2), Y(62), X(9), Y(65), X(13.6), Y(61)); if (big) c.Trim(rim, .6, X(-7), Y(48), X(1), Y(46.4), X(8), Y(51)); if (big && rar >= 4 && vest != null) Stone(X(1.5), Y(54), 2.6, Gem(vest));
        }
    }

    // ---------- Waffen ----------
    void Weapon(double hx, double hy, double dx, double dy)
    {
        double L = Math.Sqrt(dx * dx + dy * dy), ux = dx / L, uy = dy / L, nx = -uy, ny = ux, z = kit.Form switch { 1 => 1.04, 2 => 1.08, _ => 1 }; var m = Data.MatRamp(kit.Mat); uint[] B = Clay.Three(m[0], m[1], m[2]), G = Clay.Jewel(aura != 0 ? aura : cls switch { 2 => 0xFF5CC8FF, 6 => 0xFF7CF05A, 8 => 0xFF6CE860, 3 => 0xFFFFD060, _ => 0xFF9CC8FF }); bool rare = aura != 0;
        double fat = !c.Small ? 1 : cls switch { 0 => 1.5, 4 => 1.45, 1 => 1, _ => 1.15 }, far = c.Small && cls == 1 ? .8 : 1; double X(double l, double k) => hx + ux * l * far + nx * k * fat; double Y(double l, double k) => hy + uy * l * far + ny * k * fat; double[] At2(double[] q) { var o = new double[q.Length]; for (int i = 0; i < q.Length; i += 2) { o[i] = X(q[i], q[i + 1]); o[i + 1] = Y(q[i], q[i + 1]); } return o; } double[] At3(double[] q) { var o = new double[q.Length]; for (int i = 0; i < q.Length; i += 3) { o[i] = X(q[i], q[i + 1]); o[i + 1] = Y(q[i], q[i + 1]); o[i + 2] = q[i + 2] * (c.Small ? 1.2 : 1); } return o; }
        Mask Po(params double[] q) => c.Poly(At2(q)); Mask Cu(int[] s, params double[] q) => c.Curve(s, At2(q)); Mask Ch(params double[] q) => c.Chain(At3(q)); void Glows(Mask k, float v = 1) { if (rare) c.Lit(k, v); }
        void Rod(double a, double b, double r, uint[] t) => c.Put(Ch(a, 0, r, b, 0, r), t, r, .12); void Wrap(double a, double b) { for (double l = a; l < b; l += 2.6) c.Line(Hide[5], .45, X(l, -1.6), Y(l, -1.6), X(l + 1.4, 1.6), Y(l + 1.4, 1.6)); } void Knob(double l, double r) => c.Put(Ch(l, 0, r), T, 3, .8); void Eye(double l, double r) { c.Put(Ch(l, 0, r + 1.4), T, 2, .7); var k = Ch(l, 0, r); c.Put(k, G, r, .9, line: false, shade: 0, tint: .08); Glows(k); }
        void Blade(Mask k, Mask dark) { c.Put(k, B, 3, .2, tint: .16); c.Wash(dark, B[1], .5); Glows(k); } void Runes(double a, double b, int n) { for (int i = 0; i < n; i++) { double l = a + (b - a) * i / (n - 1); c.Fill(Po(l - 2.4, 0, l, -1.8, l + 2.4, 0, l, 1.8), rare ? G[5] : B[6]); } }
        switch (cls)
        {
            case 0:
                Rod(-10, 3, 1.8, Hide); Wrap(-8, 1); Blade(Po(4, -4.7, 9, -3.9, 12, -4.7 * z, 58, -3.6 * z, 75 * z, 0, 58, 3.6 * z, 12, 4.7 * z, 9, 3.9, 4, 4.7), Po(4, .6, 74 * z, 0, 58, 3.6 * z, 12, 4.7 * z, 9, 3.9, 4, 4.7)); c.Fill(Ch(7, 0, 1.2, 56, 0, .6), rare ? G[2] : B[1]); if (rare) c.Fill(Ch(7, 0, .6, 54, 0, .5), G[4]); Runes(14, 44, 4);
                c.Put(Cu([0, 1, 5, 6], 2, -12, 5.5, -12.6, 5, -5, 6.4, 0, 5, 5, 5.5, 12.6, 2, 12, 1.4, 4, .6, 0, 1.4, -4), T, 3, .7); Eye(3.4, 1.9); Knob(-11, 2.9); break;
            case 4:
                Rod(-9, 3, 1.7, Hide); Wrap(-7, 1); Blade(Cu([0, 4, 7], 3, -3, 16, -5, 32, -5, 46, -1, 60 * z, 9, 42, 6, 24, 2.6, 3, 2.6), Cu([0, 1, 5], 3, .4, 60 * z, 9, 42, 6, 24, 2.6, 3, 2.6, 3, 1)); c.Line(rare ? G[4] : B[1], .6, X(6, -1), Y(6, -1), X(24, -1.4), Y(24, -1.4), X(42, 1.4), Y(42, 1.4)); Runes(12, 30, 3); c.Put(Cu([0, 4], 6, -9, 3.6, -4, 3.6, 3, 0, 8, -3, 9, 0, 4, 1, -4), T, 3, .7); Eye(2.4, 1.5); Knob(-10, 2.4); break;
            case 5:
                Rod(-26, 54, 2.1, Wood); Wrap(-22, -8); Wrap(4, 16); foreach (int s in new[] { -1, 1 }) { Blade(Cu([0, 1, 3, 4], 36, s * 2, 24, s * 17, 40, s * 21.5, 56, s * 17, 48, s * 2), Cu([0, 1, 3], 25.5, s * 15, 40, s * 21.5, 55, s * 16.4, 40, s * 17)); c.Line(rare ? G[4] : B[5], .7, X(37, s * 7), Y(37, s * 7), X(41.5, s * 12), Y(41.5, s * 12), X(46, s * 7), Y(46, s * 7)); } c.Put(Cu([0, 1, 2], 50, -3, 68 * z, 0, 50, 3), B, 3, .6, true); c.Put(Ch(34, 0, 3.4, 50, 0, 3.4), T, 3, .7); Eye(42, 3); Knob(-27, 3.2); break;
            case 3:
                Rod(-20, 38, 1.9, White); Wrap(-5, 6); foreach (int l in new[] { 12, 24 }) c.Put(Ch(l, 0, 2.6, l + 1, 0, 2.6), T, 2, .7); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4, q = i % 2 == 0 ? 20 * z : 15, co = Math.Cos(a), si = Math.Sin(a); var k = Po(47 + co * 8 - si * 3.6, si * 8 + co * 3.6, 47 + co * q, si * q, 47 + co * 8 + si * 3.6, si * 8 - co * 3.6); c.Put(k, T, 3, .6, true); Glows(k, .5f); } c.Put(Ch(47, 0, 10), B, 8, .6); Eye(47, 5.4); Knob(-21, 2.8); break;
            case 2:
                Rod(-56, 46, 1.9, Wood); Wrap(-6, 6); c.Put(Ch(22, 0, 2.8, 24, 0, 2.8), T, 2, .7); foreach (int s in new[] { -1, 1 }) c.Put(Cu([0, 3], 40, 0, 46, s * 11, 58, s * 13, 70 * z, s * 5, 59, s * 8.4, 50, s * 6), T, 3, .7); { var k = Ch(56, 0, 6.6); c.Put(k, G, 7, .9, tint: .04); c.Lit(k); } c.Put(Cu([0, 1, 2, 3], 40, 0, 45, -3, 49, 0, 45, 3), T, 2, .7, true); Knob(-57, 2.6); break;
            case 6:
                Rod(-56, 58, 2, Wood); Wrap(-6, 6); { var k = Cu([0, 3, 7], 60, 3, 70 * z, -4, 67 * z, -22, 51, -41 * z, 59, -24, 57, -10, 51, -2, 52, 3); Blade(k, Cu([0, 2], 53, -3, 58, -10, 51, -41 * z, 60, -24, 60, -8)); c.Line(rare ? G[4] : B[6], .6, X(62, -6), Y(62, -6), X(64, -20), Y(64, -20), X(56, -36), Y(56, -36)); } c.Put(Ch(56, 0, 5.4), Bone, 5, .2); foreach (int s in new[] { -1, 1 }) { var k = c.Ball(X(56.4, 0) + s * 2, Y(56.4, 0), 1.2); c.Fill(k, G[4]); c.Lit(k); } Knob(-57, 2.4); break;
            case 7:
                Rod(-22, 40, 2.2, Wood); Wrap(-14, 8); c.Put(Cu([0, 1, 2, 3], 36, -17, 54, -17, 54, 17, 36, 17), B, 6, .6); c.Wash(Po(36, 2, 54, 2, 54, 17, 36, 17), B[1], .3); foreach (int s in new[] { -1, 1 }) { c.Put(Cu([0, 1, 2, 3], 34.4, s * 8, 55.6, s * 8, 55.6, s * 12, 34.4, s * 12), T, 2.4, .7); for (int i = 0; i < 2; i++) c.Put(Ch(40 + i * 10, s * 14.6, 1.1), T, 1, .8, line: false); } Eye(45, 5); c.Put(Ch(55, 0, 3, 59 * z, 0, 2), T, 3, .7); Knob(-23, 3.2); break;
            case 8:
                c.Put(Ch(-56, 1, 2.2, -30, -1.4, 2, 0, 0, 2, 20, 1.6, 2.2, 36, -1.6, 2.8, 48, -8, 2.6, 62, -7, 1.8, 70 * z, 1, .8), Wood, 3, .12); c.Put(Ch(30, 0, 2.4, 42, 8, 2.2, 54, 9, 1.4, 60, 6, .7), Wood, 2, .1); for (int i = 0; i < 5; i++) c.Put(Ch(-24 + i * 9, -2.4, .9, -19 + i * 9, 2.4, .9), Leaf, 1, .1, shade: .2); { var k = Cu([0, 1, 2, 3], 40, 1, 49, -4, 59, 1, 49, 5); c.Put(k, G, 4, .9, true); c.Lit(k); } foreach (var (l, k, s) in new[] { (34, -6, -1), (47, -14, -1), (62, -12, -1), (70, 3, 1), (56, 13, 1), (42, 12, 1), (18, 5, 1) }) c.Put(Cu([0, 2], l - 3, k - s * 3, l + 1, k - s * 2, l + 4, k + s * 4, l - 2, k + s * 2), Leaf, 3, .1); break;
            default:
                foreach (int s in new[] { -1, 1 }) { c.Put(Ch(0, 0, 3, s * 12, 4, 3.2, s * 28, 5, 2.8, s * 42, -2, 2.2, s * 51 * z, -11, 1.5, s * 56 * z, -9, .9), Wood, 3, .15); var k = Cu([0, 1, 2], s * 20, 6, s * 36, 11, s * 32, 1); c.Put(k, B, 3, .6); Glows(k, .7f); c.Put(Ch(s * 12, 4, 4, s * 15, 4.3, 4), T, 3, .7); Eye(s * 8.5, 0); c.Line(0xFFE8E4F4, c.Small ? .9 : .45, X(s * 51 * z, -11), Y(s * 51 * z, -11), nock?.X ?? X(0, -11), nock?.Y ?? Y(0, -11)); if (rare) c.Lit(c.Chain(X(s * 51, -11), Y(s * 51, -11), .6, X(0, -11), Y(0, -11), .6), .6f); } Rod(-5, 5, 2.6, Hide); Wrap(-4, 4); break;
        }
    }
    void Offhand()
    {
        At(0); double t = p.Wind;
        switch (cls)
        {
            case 0:
                {
                    const double x = 46; double y = 97 + Br * .4; double[] q = [-15, -20, -7, -20.5, 0, -23, 7, -20.5, 15, -20, 15, -2, 9, 13, 0, 25, -9, 13, -15, -2]; double[] F(double v) { var o = new double[q.Length]; for (int i = 0; i < q.Length; i += 2) { o[i] = x + q[i] * v; o[i + 1] = y + q[i + 1] * v; } return o; } int[] hard = [0, 2, 4, 7];
                    c.Put(c.Curve(hard, F(1)), T, 3, .7, shade: .6); c.Put(c.Curve(hard, F(.84)), M, 3, .5, shade: .3); c.Put(c.Curve(hard, F(.74)), C, 14, .25, shade: 0, tint: .05, k: .8); c.Put(c.Poly(x, y - 15, x + 2.2, y - 5, x + 10, y - 3, x + 2.4, y, x, y + 16, x - 2.4, y, x - 10, y - 3, x - 2.2, y - 5), T, 3, .5, true, shade: .4); foreach (var (a, b) in new[] { (-12.4, -17.0), (12.4, -17.0), (0, -20.0), (0, 20.5) }) c.Put(c.Ball(x + a, y + b, 1.3), M, 1.3, .8, line: false, shade: 0); break;
                }
            case 4: c.Put(c.Chain(43, 97, 1.5, 40, 103, 1.5), Hide, 1.5, .1); c.Put(c.Curve([0, 3], 42, 101, 36, 112, 27, 126, 36, 120, 44, 106), Steel, 3, .5, tint: .1); c.Trim(T, 1.4, 36, 101, 46, 106); break;
            case 1: for (int i = 0; i < 3; i++) { double x = 37 - i * 3; c.Put(c.Chain(x + 8, 92, .8, x - 1, 119, .8), Wood, 1, .1); c.Put(c.Curve([0, 1, 2], x - 3.6, 118, x - 3, 127, x + 1.8, 120), Steel, 2, .6, true); c.Put(c.Curve([0, 1], x + 8, 90, x + 13, 83, x + 10, 92), A, 2, .1); } Hand(43, 98, false); break;
            case 3: c.Put(c.Curve([0, 1, 2, 3], 42, 76, 62, 79, 60, 101, 40, 98), A, 3, .2); c.Put(c.Curve([0, 1, 2, 3], 42.6, 97, 60, 99.6, 59.6, 102, 41, 99.4), White, 2, .05, shade: 0); foreach (var (x, y) in new[] { (43.4, 77.6), (60.6, 80), (58.6, 98), (41.6, 95.6) }) c.Put(c.Ball(x, y, 2), T, 2, .7); c.Put(c.Chain(51.6, 83, 1.3, 50.4, 95, 1.3), T, 1.4, .7); c.Put(c.Chain(47, 87, 1.3, 55.4, 88, 1.3), T, 1.4, .7); Hand(58, 90, false); break;
            case 2 or 6 or 8:
                {
                    double y = 58 - p.Power * 12 + Math.Sin(t) * 1.6, r = 7 + p.Power * 2.5; uint q = cls == 2 ? 0xFF4CB8FF : cls == 6 ? 0xFF6CF04C : 0xFF9CE850; if (way == 7) q = 0xFFFF6A30; var k = c.Ball(36, y, r); if (cls == 6 && way < 0) { for (int i = 0; i < 5; i++) { double x = 29 + i * 3.5; var f = c.Curve([1], x - 4, y + 2, x + Math.Sin(t * 2 + i) * 2, y - 13 - i % 2 * 5, x + 4, y + 2, x, y + 7); c.Put(f, Clay.Jewel(q), 4, 0, line: false, shade: 0); c.Lit(f, .8f); } c.Put(c.Ball(36, y + 1, 5.6, 6), Bone, 5, .2); c.Fill(c.Ball(34, y + 1, 1.5), 0xFF10180C); c.Fill(c.Ball(38.4, y + 1, 1.5), 0xFF10180C); }
                    else if (cls == 8) { c.Put(k, Clay.Jewel(q), 7, .5, tint: -.04); c.Lit(k, .8f); for (int i = 0; i < 5; i++) { double a = t + i * Math.Tau / 5, x = 36 + Math.Cos(a) * 13, v = y + Math.Sin(a) * 5; c.Put(c.Curve([0, 2], x - 3, v + 1, x, v - 2, x + 3.4, v - 1, x, v + 2), Leaf, 2, .1); } }
                    else { c.Put(k, Clay.Jewel(q), 7, .9); c.Lit(k); for (int i = 0; i < 4; i++) { double a = t * 1 + i * Math.PI / 2; c.Fill(c.Ball(36 + Math.Cos(a) * (r + 5), y + Math.Sin(a) * 4.4, 1), Sprites.Mix(q, 0xFFFFFFFF, .5)); } } break;
                }
            case 7: c.Put(c.Ball(42, 108, 7.4), Under, 7, .6); c.Trim(T, 1, 36, 105, 42, 107.4, 48, 105); c.Put(c.Chain(42, 101, 2.4, 42, 99.6, 2.4), T, 2, .7); { var k = c.Ball(44, 96 + Math.Sin(t * 2) * .6, 1.8); c.Line(0xFFE8D8B0, .6, 42, 99, 44, 97); c.Fill(k, 0xFFFFE070); c.Lit(k); } break;
        }
    }

    // ---------- Kopf ----------
    void Head()
    {
        string n = way >= 0 ? Chibi.Looks[way].Name : cls switch { 0 => "Ritter", 1 => "Waldläufer", 2 => "Magier", 3 => "Priester", 4 => "Schurke", 5 => "Berserker", 6 => "Nekromant", 7 => "Mechaniker", _ => "Druide" }; var hm = V(helm, M); var rim = helm != null ? Rim(helm) : T; var dark = Under;
        if (foe is { Bones: true }) { if (foe.Rank == 2) foreach (int s in new[] { -1, 1 }) Horn(s, Bone, 1); Skull(); if (foe.Rank == 0) Cap(M, T); else if (foe.Rank == 1) Band(M, T); return; }
        switch (n)
        {
            case "Ritter": c.Put(c.Chain(83, 15, 4, 74, 8 + Wv(0), 5.4, 62, 9 + Wv(1, 2), 5.6, 52, 17 + Wv(2, 3), 4, 47, 27 + Wv(3, 4), 1.6), A, 5, .04, tint: .06); Helm(hm, rim, 0); break;
            case "Paladin": Wing(-1, White); Helm(hm, rim, 0); Wing(1, White); break;
            case "Todesritter": foreach (int s in new[] { -1, 1 }) Horn(s, Bone, 1); Helm(hm, rim, 1); break;
            case "Kriegsmaschine": Helm(hm, rim, 2); break;
            case "Waldläufer": Hood(C, () => { Face(Brown); c.Put(c.Curve([0, 2], 74, 41, 84, 43, 94, 40, 92, 50, 84, 54, 76, 49), C, 5, .03); }); Plume(A, 68, 22); Band(hm, rim); break;
            case "Windläufer": Hair(Blond); Face(Blond); Brim(C, 11); Plume(White, 70, 15); Band(hm, rim); break;
            case "Schattenjäger": Hood(C, () => Shadowed(true), true); Band(hm, rim); break;
            case "Magier": Face(White); Beard(White, 14); Pointed(C); Band(hm, rim); break;
            case "Erzmagier": Face(White, true); Beard(White, 20); Pointed(C); Band(hm, rim); break;
            case "Chronomant": Hood(C, () => { Face(White); c.Put(c.Ball(90.4, 33.6, 3.4), Gold, 2, .8); c.Put(c.Ball(90.4, 33.6, 2), Clay.Jewel(eye), 2, .9, line: false, shade: 0); }); Beard(White, 10); Band(hm, rim); break;
            case "Priester": Halo(0xFFFFE080); Hood(C, () => Face(Brown)); c.Put(c.Curve([0, 1, 2], 74, 22, 84.5, 3, 96, 21, 84.5, 25), C, 7, .04); c.Trim(T, .9, 75, 21, 84.5, 4.6, 95, 20); c.Put(c.Chain(84.5, 10, 1.2, 84.5, 20, 1.2), T, 1.4, .7); c.Put(c.Chain(81, 13.6, 1.2, 88, 13.6, 1.2), T, 1.4, .7); Band(hm, rim); break;
            case "Seraph": Halo(0xFFFFE8A0); Hair(Blond, 14); Face(Blond, true); Band(hm, rim); break;
            case "Inquisitor": Hair(Brown); Face(Brown, true); c.Put(c.Curve([0, 2], 72, 41, 84, 43, 95, 40, 96, 52, 84, 57, 72, 53), A, 5, .04); Brim(C, 17); Band(hm, rim); break;
            case "Schurke": Hood(C, () => { Face(Brown); Mask_(); }); Band(hm, rim); break;
            case "Phantom": Hood(C, () => { c.Put(c.Curve([6], 74, 26, 84, 22, 93, 26, 94, 38, 90, 47, 84, 52, 78, 47, 73.6, 38), White, 9, .4); foreach (double x in new[] { 79.4, 89.6 }) { c.Fill(c.Ball(x, 34, 2.9, 2), 0xFF10081C); Glint(x, 34); } c.Line(A[4], .8, 79, 37, 78.6, 45); c.Line(White[1], .6, 82, 45, 87, 44.4); }); Band(hm, rim); break;
            case "Duellant": Hair(Brown); Face(Brown); c.Fill(c.Curve([0, 3], 72, 31, 79, 30, 90, 30, 96, 30, 92, 36.6, 84.6, 34.6, 77, 37), 0xFF16101E); Eyes(false); c.Put(c.Chain(79, 42.6, 1, 84, 41, 1.5, 89.6, 42, 1), Brown, 1, .05, shade: 0); Brim(C, 9); Plume(White, 72, 12); Band(hm, rim); break;
            case "Berserker": foreach (int s in new[] { -1, 1 }) Horn(s, Bone, 1.05); Hair(Ginger, 8); Face(Ginger); Beard(Ginger, 11); Cap(hm, rim); break;
            case "Bärenkrieger": foreach (int s in new[] { -1, 1 }) { c.Put(c.Ball(83 + s * 13, 15, 5.6), Brown, 5, .03); c.Put(c.Ball(83 + s * 13, 16, 2.8), Hide, 3, .03, shade: 0); } Hood(Brown, () => Face(Ginger)); Beard(Ginger, 10); c.Put(c.Curve([], 75, 12, 84, 9, 93, 12, 92, 21, 84, 24, 76, 21), Brown, 6, .03, tint: .05); c.Fill(c.Ball(84, 21, 3, 2), 0xFF140C10); foreach (int s in new[] { -1, 1 }) { c.Fill(c.Ball(84 + s * 6, 14.6, 1.3), 0xFF140C10); for (int i = 0; i < 2; i++) c.Put(c.Curve([1], 82.6 + s * (3 + i * 4), 24.5, 84 + s * (3.4 + i * 4), 29.5, 85.4 + s * (3 + i * 4), 24.5), Bone, 1.5, .3, shade: .2); } Band(hm, rim); break;
            case "Dämonenblut": foreach (int s in new[] { -1, 1 }) Horn(s, Clay.R(0x0c0810, 0x1c1420, 0x342838, 0x544458, 0x7c6a80, 0xb0a0b0, 0xf0e0e8), 1.15); Hair(Under, 12); Face(Under, true); foreach (int s in new[] { -1, 1 }) c.Put(c.Curve([1], 82.6 + s * 4, 43, 84.4 + s * 4, 49, 86 + s * 4, 43), Bone, 1.5, .3, shade: .1); Band(hm, rim); break;
            case "Nekromant": Hood(C, () => Skull()); Band(hm, rim); break;
            case "Lich": Hood(C, () => Skull()); Crown(T); Band(hm, rim); break;
            case "Seuchendoktor": Hood(C, () => { c.Put(c.Curve([], 74, 28, 84, 24, 93, 28, 93, 42, 84, 50, 75, 44), Hide, 8, .15); c.Put(c.Curve([3], 82, 33, 92, 32, 104, 42, 112, 55, 98, 50, 84, 47), Bone, 5, .2); c.Line(Bone[2], .5, 88, 40, 99, 44, 109, 53); c.Put(c.Ball(79.6, 34, 4), Gold, 2, .8); var k = c.Ball(79.6, 34, 2.5); c.Put(k, Clay.Jewel(eye), 2, .9, line: false, shade: 0); c.Put(c.Ball(91, 33, 3.4), Gold, 2, .8); c.Put(c.Ball(91, 33, 2), Clay.Jewel(eye), 2, .9, line: false, shade: 0); }); Brim(Under, 15); Band(hm, rim); break;
            case "Mechaniker": Hair(Ginger); Face(Ginger); Tash(Ginger); Cap(helm != null ? hm : Hide, rim); Goggles(); break;
            case "Sprengmeister": Hair(Ginger, 6); Face(Ginger); Beard(Ginger, 6); c.Put(c.Curve([0, 3], 69, 30, 72, 16, 84, 11, 97, 28, 84, 27), A, 8, .05); c.Put(c.Curve([2], 70, 26, 62, 24 + Wv(0), 52, 32 + Wv(1, 3), 62, 31), A, 3, .03); Goggles(); Band(hm, rim); break;
            case "Baumhüter": foreach (int s in new[] { -1, 1 }) Antler(s); c.Put(c.Curve([5], 71, 24, 84, 17, 96, 24, 96, 40, 90, 52, 84, 60, 78, 52, 71, 40), Wood, 9, .08); for (int i = 0; i < 4; i++) c.Line(Wood[1], .6, 74 + i * 6, 22 + i % 2 * 3, 75 + i * 5.4, 30, 76 + i * 5, 54 - i % 2 * 4); foreach (double x in new[] { 79.0, 90 }) { c.Fill(c.Ball(x, 34, 3, 2.3), 0xFF100C0C); Glint(x, 34); } c.Fill(c.Chain(80, 45, 1, 88, 44.4, 1), 0xFF100C0C); for (int i = 0; i < 9; i++) { double a = Math.PI + i * Math.PI / 8; c.Put(c.Ball(83.5 + Math.Cos(a) * 13, 25 + Math.Sin(a) * 12 + Math.Sin(p.Wind + i) * .5, 5.2), Leaf, 4, .05); } Band(hm, rim); break;
            case "Mondwächter": Halo(0xFFB8D0FF); Hood(C, () => Face(White, true)); { var k = c.Curve([0, 4], 74, 4, 77, 13, 84.5, 16.6, 92, 13, 95, 4, 94, 15, 84.5, 22, 75, 15); c.Put(k, Clay.Jewel(0xFFC8D8FF), 4, .7); c.Lit(k, .6f); } Band(hm, rim); break;
            default: foreach (int s in new[] { -1, 1 }) Antler(s); Hair(Brown, 12); Face(Brown); Beard(Brown, 13); for (int i = 0; i < 9; i++) { double x = 70.5 + i * 3.2; c.Put(c.Curve([0, 2], x - 3, 26 + Math.Abs(i - 4) * -.3, x - 1, 20 + i % 2 * 2, x + 2 + i % 2, 16 + i % 2 * 3, x + 3, 25), Leaf, 3, .08); } foreach (double x in new[] { 74.0, 92 }) c.Put(c.Ball(x, 24, 1.8), Clay.Jewel(0xFFE03848), 2, .7); Band(hm, rim); break;
        }
    }
    double Wv(double k, double a = 1.2) => Math.Sin(p.Wind + k) * a;
    void Glint(double x, double y) { if (c.Small) { int q = c.Z > .6 ? 2 : 1; c.Dot(x, y, eye, q + 1, q, -1); c.Dot(x, y, 0xFFFFFFFF, 1, 1); return; } var k = c.Chain(x - 1.1, y, .95, x + 1.1, y + .1, .95); c.Fill(k, eye); c.Lit(k, .7f); c.Fill(c.Ball(x + .5, y, .7), 0xFFFFFFFF); }
    void Helm(uint[] m, uint[] rim, int style)
    {
        var face = helm != null ? Steel : style == 0 ? m : Steel; c.Put(c.Curve([9], 70.5, 33, 71.5, 24, 76, 18.5, 83, 16.5, 90, 19, 94, 25, 95, 33, 94, 41, 89, 48, 84, 51.5, 77, 48, 72, 42), m, 10, .65, k: 1.1); c.Put(c.Curve([0, 2, 5], 75, 36, 84, 37.6, 95.6, 35, 94.5, 42, 89.5, 48.5, 84.5, 52, 78, 48, 75, 42), style == 2 ? m : face, 7, .6);
        if (style == 2) { var k = c.Poly(75, 30, 84.5, 32, 95.4, 29.6, 95, 36, 84.5, 39, 75, 36); c.Fill(k, 0xFF0A0C14); var g = c.Poly(77, 32, 84.5, 33.6, 94, 31.4, 93.6, 34.4, 84.5, 36.8, 77, 34.4); c.Put(g, Clay.Jewel(eye), 2, .6, line: false, shade: 0); c.Lit(g, .8f); c.Put(c.Chain(76, 18, 1, 74, 6, 1), Steel, 1, .6); c.Fill(c.Ball(74, 5, 1.8), 0xFFFF5040); }
        else { c.Fill(c.Poly(75.5, 31, 84.5, 33.6, 95, 30.4, 95, 34, 84.5, 37.4, 75.5, 34.6), 0xFF08060E); Glint(79, 33.6); Glint(89.8, 33.3); } c.Line(face[6], .5, 84.5, 38.5, 84.5, 51); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) c.Fill(c.Chain(84.5 + s * (3 + i * 2.5), 41.6 - i * .7, .55, 84.5 + s * (3 + i * 2.4), 45.8 - i * 1.1, .55), 0xFF08060E);
        if (helm is { Shape: 2 }) Crown(m); c.Trim(rim, 1.1, 74, 31, 84.4, 33, 96, 30); c.Trim(rim, 1.3, 83.2, 17, 85.4, 24, 84.8, 32); Stone(84.8, 27, 2.3 + (helm?.Rarity ?? 1) * .12, helm is { Rarity: > 0 } ? Gem(helm) : Clay.Jewel(eye));
    }
    void Horn(int s, uint[] r, double z) { double X(double v) => 82.5 + s * v; c.Put(c.Chain(X(9), 27, 4, X(16), 25, 3.8, X(21.5 * z), 19.5, 3.1, X(23 * z), 13, 2.1, X(20.5 * z), 6.5 / z, .7), r, 4, .35); c.Put(c.Chain(X(10), 27, 4.6, X(11.6), 26.7, 4.6), T, 2.5, .7); for (int i = 0; i < 2; i++) c.Line(r[2], .4, X(15.5 + i * 3), 22 - i * 2.5, X(17 + i * 3.4), 27.6 - i * 3.4); }
    void Wing(int s, uint[] r) { for (int i = 2; i >= 0; i--) { double f = Wv(0, .6); c.Put(c.Curve([1], 82.5 + s * 9, 30 - i * 3, 82.5 + s * (28 - i * 2), 20 - i * 8 + f, 82.5 + s * 18, 30 - i * 2, 82.5 + s * 10, 34 - i * 2), r, 4, .3); } c.Put(c.Ball(82.5 + s * 11, 30, 3), T, 3, .7); }
    void Antler(int s) { double X(double v) => 83.5 + s * v; c.Put(c.Chain(X(7), 23, 2.4, X(13), 15, 2.2, X(22), 10, 1.9, X(27), 3, .8), Bone, 2, .15); c.Put(c.Chain(X(13), 15, 2, X(12), 7, 1.4, X(14), 1.5, .7), Bone, 2, .15); c.Put(c.Chain(X(20), 11, 1.7, X(20), 5, 1.2, X(18.6), 1, .6), Bone, 1.6, .15); c.Put(c.Chain(X(22), 10, 1.5, X(29), 10.5, .7), Bone, 1.5, .15); }
    void Face(uint[] hair, bool glow = false)
    {
        c.Put(c.Ball(72.4, 35, 2.6, 3.4), S, 2, .05); c.Put(c.Curve([], 73, 27, 77, 20, 86, 18, 93, 22, 95, 30, 94, 39, 90, 46, 84.6, 49.6, 78, 46, 74, 38), S, 9, .06, k: .8, tint: .07); c.Wash(c.Ball(79.6, 33.4, 4, 2.6), S[2], .45); c.Wash(c.Ball(90, 33, 3.6, 2.4), S[2], .45); Eyes(glow); c.Line(hair[1], 1, 76, 30.4, 79.6, 29.4, 82.8, 31); c.Line(hair[1], 1, 87.8, 31, 90.4, 29.2, 93.4, 30);
        c.Line(S[2], .55, 85.4, 32, 87.6, 38.6, 84.6, 40.2); c.Line(S[5], .6, 86, 33, 86.4, 37.6); c.Line(S[1], .55, 81.4, 44, 85, 44.6, 88.8, 43.6); c.Wash(c.Curve([], 75, 38, 80, 44, 84, 49.6, 77, 46), S[2], .35);
    }
    void Eyes(bool glow)
    {
        foreach (double x in new[] { 79.8, 90.2 }) { if (c.Small && !glow) { int q = c.Z > .6 ? 2 : 1; if (p.Blink) { c.Dot(x, 33.8, S[1], q + 1, 1, -1); continue; } c.Dot(x, 32.6, 0xFFFFFFFF, q, q + 1, -q); c.Dot(x, 32.6, 0xFF1C2440, q, q + 1); continue; } if (glow) { Glint(x, 33.6); continue; } if (p.Blink) { c.Line(S[1], .6, x - 2, 33.8, x + 2, 33.8); continue; } c.Fill(c.Curve([0, 2], x - 2.7, 33.8, x, 31.7, x + 2.7, 33.4, x, 35.4), 0xFFFFFFFF); c.Fill(c.Ball(x + .5, 33.5, 1.35), 0xFF1C2440); c.Line(0xFF1A0E16, .45, x - 2.8, 33, x, 31.5, x + 2.8, 32.6); }
    }
    void Mask_() { c.Put(c.Curve([0, 2], 73, 37, 84, 39.4, 95, 36, 93, 46, 84.6, 53, 76, 47), A, 7, .04, tint: .05); c.Line(A[1], .5, 77, 42, 84, 44.4, 91, 41); c.Line(A[1], .5, 79, 46, 84.4, 48.4, 90, 45.4); }
    void Hood(uint[] r, Action inner, bool ears = false)
    {
        if (ears) foreach (int s in new[] { -1, 1 }) c.Put(c.Curve([1], 83.5 + s * 5, 16, 83.5 + s * 17, 1, 83.5 + s * 15, 24), r, 5, .03); c.Put(c.Curve([0, 8], 64, 54, 65, 34, 70, 19, 80, 11, 91, 14, 99, 26, 101, 38, 99, 50, 95, 56, 82, 60), r, 11, .03); c.Fill(c.Curve([], 74, 48, 71.6, 34, 76, 23, 86, 19.6, 94, 26, 95.6, 38, 92, 49, 83, 53), 0xFF0C0814); inner(); c.Wash(c.Curve([2, 3], 73, 30, 76, 22.6, 85, 19, 94, 25, 95, 29.6, 85, 24.6), 0xFF08040E, .6);
        c.Put(c.Chain(72.6, 51, 2, 70, 36, 2.2, 74.4, 23, 2.4, 85.6, 17.4, 2.4, 95.4, 24.6, 2.2, 97.6, 37, 2.1, 94, 50.6, 2), r, 2.4, .04, tint: .08); c.Put(c.Chain(67, 26, 1, 71, 40, 1.8, 67, 52, 2.4), r, 2, .03, line: false);
    }
    void Shadowed(bool mask) { if (mask) Mask_(); Glint(79.4, 33); Glint(90, 32.8); }
    void Skull()
    {
        c.Put(c.Curve([], 73.6, 27, 78, 20.6, 86, 19, 93, 23, 95, 31, 92, 38.6, 91, 47.6, 84.6, 50, 78.6, 47.6, 77, 39.4, 73.6, 35), Bone, 9, .2, k: .85); foreach (double x in new[] { 79.6, 90 }) { c.Fill(c.Ball(x, 33.4, 3.4, 3), 0xFF0C0A10); Glint(x, 33.4); } c.Fill(c.Poly(85.2, 36.4, 87, 40.6, 83.6, 40.6), 0xFF0C0A10); c.Fill(c.Chain(80, 44.4, .6, 90, 44, .6), 0xFF0C0A10); for (int i = 0; i < 4; i++) c.Line(0xFF2A1C20, .4, 81 + i * 2.7, 42.4, 81 + i * 2.7, 46.6);
    }
    void Hair(uint[] r, double len = 0) { c.Put(c.Curve([6], 69, 30, 72, 18, 82, 13, 93, 16, 98, 28, 97, 42 + len * .5, 92, 48 + len * .6, 78, 48 + len, 70, 46 + len), r, 8, .08); for (int i = 0; i < 3; i++) c.Put(c.Chain(71 + i * 1.6, 24, 1, 69.6 + i * 2.6, 38, 1.8, 70 + i * 3.4, 46 + len * .8, .8), r, 2, .08, line: false); }
    void Beard(uint[] r, double len)
    {
        double s = Wv(0, .8); c.Put(c.Curve([6], 73, 36, 79, 41, 84.6, 40.4, 91, 40.6, 95.6, 35, 96, 46, 92 + s * .5, 50 + len, 85 + s, 54 + len, 77 + s * .5, 50 + len, 72, 46), r, 8, .06); for (int i = 0; i < 4; i++) c.Put(c.Chain(76.6 + i * 5, 46, 1, 79 + i * 3.8 + s * .5, 48 + len * .6, 1.5, 82 + i * 2 + s, 51 + len * .9, .6), r, 2, .06, line: false); c.Fill(c.Chain(82, 45, .9, 88, 44.6, .9), 0xFF2A0C12); Tash(r);
    }
    void Tash(uint[] r) { foreach (int s in new[] { -1, 1 }) c.Put(c.Chain(85 + s * 1, 41.4, 1.7, 85 + s * 5, 42.6, 1.9, 85 + s * 10, 46, .8), r, 2, .08, shade: .3); }
    void Pointed(uint[] r)
    {
        double w = Wv(1, 1.4); up = 2.5; c.Dy -= up; c.Put(c.Curve([0, 4], 54, 26, 70, 22, 84, 21, 98, 21, 115, 25, 100, 31, 84, 32.6, 68, 31.6), r, 5, .04); c.Put(c.Curve([0, 3, 7], 69, 27, 73, 15, 72, 8, 58, 9 + w, 73, 1.5, 87, 6, 94, 15, 98, 26, 84, 29), r, 10, .04); c.Put(c.Chain(76, 12, 1, 80, 20, 1.8, 77, 27, 1), r, 2, .03, line: false); c.Dy += up;
    }
    void Brim(uint[] r, double tall) { double t = 24 - tall; up = 3.5; c.Dy -= up; c.Put(c.Curve([0, 4], 52, 25, 69, 24, 84, 22, 99, 21, 117, 20, 101, 29, 84, 32, 67, 31), r, 5, .05); c.Put(c.Curve([0, 1, 4, 5], 71.6, 27, 73, t + 1, 79, t - 1, 89, t - 2, 95.4, t, 97, 25, 84, 28.6), r, 9, .05); c.Dy += up; }
    void Plume(uint[] r, double x, double y) { c.Put(c.Curve([3], x + 2, y + 4, x - 4, y - 8 + Wv(0), x - 15, y - 11 + Wv(.6, 1.6), x - 29, y - 1 + Wv(1.2, 2.4), x - 14, y - 1 + Wv(.8, 1.6)), r, 4, .1); c.Line(r[2], .5, x, y, x - 10, y - 6 + Wv(.5), x - 24, y - 2 + Wv(1.1, 2)); }
    void Goggles() { c.Put(c.Chain(70, 27, 1.9, 84, 28, 2, 97, 25.6, 1.9), Hide, 2, .1); foreach (double x in new[] { 79.0, 90.6 }) { c.Put(c.Ball(x, 27.6, 5.2), Gold, 2.6, .8); var k = c.Ball(x, 27.6, 3.4); c.Put(k, Clay.Jewel(eye), 3, 1, line: false, shade: 0); c.Lit(k, .4f); } }
    void Halo(uint col) { var q = new double[75]; for (int i = 0; i < 25; i++) { q[i * 3] = 83.5 + Math.Cos(i * Math.Tau / 24) * 24; q[i * 3 + 1] = 27 + Math.Sin(i * Math.Tau / 24) * 24; q[i * 3 + 2] = 1.7; } var k = c.Chain(q); c.Put(k, Clay.Jewel(col), 2, .7); c.Lit(k, .6f); }
    void Cap(uint[] m, uint[] rim) { c.Put(c.Curve([0, 6], 69, 31, 70, 19, 77, 12.6, 85, 11.6, 93, 15, 98, 23, 98, 29.6, 84.5, 27), m, 9, helm != null ? .65 : .12); c.Trim(rim, 1.5, 69.4, 30.6, 77, 28, 84.5, 27.4, 92, 27.4, 98, 29.2); c.Trim(rim, 1.2, 82, 12.4, 85, 19, 84.6, 27); if (helm is { Shape: 2 }) Crown(m); if (helm is { Rarity: > 0 }) Stone(84.6, 23, 2.3 + helm.Rarity * .12, Gem(helm)); }
    void Crown(uint[] m) { c.Put(c.Curve([0, 1, 2, 3, 4, 5, 6], 69.6, 27, 67, 12, 75.6, 18.6, 84, 7, 92, 18, 101, 11, 97.6, 26, 84, 29.4), m, 4, .7); foreach (var (x, y) in new[] { (67.2, 12.4), (84.0, 7.4), (100.8, 11.4) }) c.Put(c.Ball(x, y, 1.9), T, 2, .8); }
    /// <summary>Getragener Kopfschmuck über Hut, Kapuze oder Haar: Reif, ab Form 2 eine Krone</summary>
    void Band(uint[] m, uint[] rim)
    {
        if (helm == null) return; c.Dy -= up; if (helm.Shape == 2) { if (up > 0) c.Dy += 1; Crown(m); } c.Put(c.Chain(70, 25, 2, 77, 27, 2.2, 84.5, 27.8, 2.4, 92, 26.6, 2.2, 97.6, 24, 2), m, 2.4, .7); if (helm.Shape == 3) foreach (int s in new[] { -1, 1 }) c.Put(c.Curve([2], 84 + s * 11, 24, 84 + s * 15, 26, 84 + s * 13.6, 44, 84 + s * 10.6, 36), m, 3, .6); if (helm.Rarity >= 5) foreach (int s in new[] { -1, 1 }) c.Put(c.Curve([1], 84 + s * 12, 27, 84 + s * 24, 13, 84 + s * 15, 20), rim, 3, .7); if (helm.Rarity > 0) Stone(84.6, 26.6, 2.4 + helm.Rarity * .12, Gem(helm));
    }
}
