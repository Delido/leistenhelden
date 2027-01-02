using System;
using System.Collections.Generic;
using static Leistenhelden.Bosses;

namespace Leistenhelden;

/// <summary>Die Helden: breite Schultern, lange Beine, wehende Umhänge. Gezeichnet mit demselben Pixelpinsel wie die Gegner. Mitte bei x = 18, Boden bei y = 28, Blick nach rechts.</summary>
static class Chibi
{
    public const int W = 70, H = 42, Ox = 17, Oy = 13, FaceX = Ox + 10;
    const uint K = Brush4.K, Wh = 0xFFFFFFFF;
    internal enum Body { Armor, Tunic, Rogue, Apron, Robe, Bark, Fur }
    const Body Armor = Body.Armor, Tunic = Body.Tunic, Rogue = Body.Rogue, Apron = Body.Apron, Robe = Body.Robe, Bark = Body.Bark, Fur = Body.Fur;
    static readonly Body[] Bodies = [Armor, Tunic, Robe, Robe, Rogue, Fur, Robe, Apron, Bark];
    static readonly string[] BaseBacks = ["Cape", "Cape", "Cape", "Cape", "Scarf", "Cape", "Rags", "Pack", "Cape"];
    static readonly uint[][] Cloth =
    [
        [0xFF6FA8F8, 0xFF3F74D8, 0xFF2A4C9C, 0xFF1C3068], [0xFF8AE05C, 0xFF48AC4C, 0xFF2A7440, 0xFF1A4A30], [0xFFC48CFF, 0xFF8A52DC, 0xFF5A2FA4, 0xFF381C70], [0xFFFFFFFF, 0xFFE9DDC0, 0xFFC0A878, 0xFF8A7048], [0xFF8088AC, 0xFF535B80, 0xFF363B58, 0xFF22253A],
        [0xFFD07040, 0xFF9C4830, 0xFF6C2C24, 0xFF441A1C], [0xFF5E9C84, 0xFF34685A, 0xFF1E443E, 0xFF122A2A], [0xFFFFC060, 0xFFDC8A34, 0xFFA05A24, 0xFF683818], [0xFFC0D468, 0xFF84A040, 0xFF56702C, 0xFF344A20],
    ];
    /// <summary>Gewänder: Stofframpe und Metallrampe (hell, mittel, dunkel), Zierfarbe hell und dunkel</summary>
    internal static readonly uint[][] Dress =
    [
        [], [0xFFFF7A6A, 0xFFC83440, 0xFF8A1E34, 0xFF541024, 0xFFFFF0A0, 0xFFF2BC44, 0xFFB47820, 0xFFFFFFFF, 0xFFF0D080], [0xFF7A5CB0, 0xFF46307A, 0xFF2C1C54, 0xFF1A1036, 0xFF8C84B0, 0xFF565078, 0xFF343050, 0xFFD08CFF, 0xFF8A48D0],
        [0xFFFFD8EA, 0xFFF898C4, 0xFFCC5E96, 0xFF8E3868, 0xFFFFFFFF, 0xFFFFDCE8, 0xFFD89AB4, 0xFFFFF0A8, 0xFFF0B868], [0xFF6C8CFF, 0xFF3C48C8, 0xFF2A2880, 0xFF1A164C, 0xFFA8F4FF, 0xFF58B4E8, 0xFF3468A8, 0xFF9CFFF4, 0xFF48C0D8],
    ];
    static readonly uint[] Rims = [0xFF7FC4FF, 0xFFB8FF8A, 0xFFD79AFF, 0xFFFFE9A0, 0xFFFF6A80, 0xFFFFA050, 0xFF8AFF70, 0xFFFFD080, 0xFFD0FF80];
    /// <summary>Kennfarbe einer Klasse für Lichtschein und Porträts</summary>
    public static uint RimOf(int cls) => Rims[cls];
    /// <summary>Aussehen einer Spezialisierung: Rumpf, etwas auf dem Rücken und eigene Farben</summary>
    internal sealed record Look(string Name, Body Body, string Back, uint[] Cloth, uint[] Metal, uint[] Trim, uint[] Accent, uint Eye, uint[] Skin);
    /// <summary>Zwei Wege je Klasse, in der Reihenfolge der Klassen</summary>
    internal static readonly Look[] Looks =
    [
        new("Paladin", Armor, "Cape", [0xFFFFFFFF, 0xFFE6E2D0, 0xFFB8AE90, 0xFF7A7058], [0xFFFFF4C0, 0xFFF2C450, 0xFFB07A24], [0xFFFFF0A0, 0xFFE0A030], [0xFFFFFFFF, 0xFFC8C4DC], 0xFF7DE8FF, []),
        new("Todesritter", Armor, "Rags", [0xFF5A4C78, 0xFF3A3054, 0xFF241E38, 0xFF14101F], [0xFF7C7898, 0xFF4A4664, 0xFF2A2840], [0xFF9CF0FF, 0xFF3E9CC8], [0xFF3C2A5C, 0xFF22183A], 0xFF7DF4FF, []),
        new("Windläufer", Tunic, "Cape", [0xFFA8FFE4, 0xFF4CCCB4, 0xFF268C88, 0xFF165458], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE88A, 0xFFD8A040], [0xFFE8FFF4, 0xFF90D8C8], 0xFF7DE8FF, []),
        new("Schattenjäger", Rogue, "Rags", [0xFF6A5A8C, 0xFF453A66, 0xFF2C2446, 0xFF191428], [0xFF8088A8, 0xFF565C7C, 0xFF343850], [0xFFC890FF, 0xFF7A48C0], [0xFF7A48C0, 0xFF4A2880], 0xFFE890FF, []),
        new("Erzmagier", Robe, "Orbs", [0xFF6C9CFF, 0xFF3A5CE0, 0xFF2838A0, 0xFF1A2264], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE070, 0xFFD89830], [0xFF7DF0FF, 0xFF3890D8], 0xFF7DE8FF, []),
        new("Chronomant", Robe, "Clock", [0xFF58D8C8, 0xFF2A9C98, 0xFF1C6470, 0xFF103C4C], [0xFFF0C080, 0xFFB07838, 0xFF6A4420], [0xFFFFD070, 0xFFB87830], [0xFFFFF0C8, 0xFFD8B880], 0xFF7DFFF0, []),
        new("Seraph", Robe, "Wings", [0xFFFFFFFF, 0xFFF0ECFF, 0xFFC4BCE0, 0xFF8C84B0], [0xFFFFF4C0, 0xFFF2C450, 0xFFB07A24], [0xFFFFE070, 0xFFF0A830], [0xFFFFFFFF, 0xFFC4D0F0], 0xFF7DE8FF, []),
        new("Inquisitor", Robe, "Cape", [0xFF5C5468, 0xFF3C3648, 0xFF26222E, 0xFF16131C], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFD060, 0xFFC07820], [0xFFF04A40, 0xFF9C2030], 0xFFFF6A40, []),
        new("Phantom", Rogue, "Rags", [0xFF8070C0, 0xFF544890, 0xFF362E64, 0xFF201A40], [0xFFC8C0F0, 0xFF8880B8, 0xFF504A78], [0xFFD0A0FF, 0xFF8A58D0], [0xFFA060F0, 0xFF5830A0], 0xFFD8A0FF, []),
        new("Duellant", Tunic, "Cape", [0xFFF05A60, 0xFFBC2C44, 0xFF801C38, 0xFF501028], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE070, 0xFFD89830], [0xFFD83848, 0xFF8C1C38], 0xFF7DE8FF, []),
        new("Bärenkrieger", Fur, "", [0xFFD07040, 0xFF9C4830, 0xFF6C2C24, 0xFF441A1C], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFD55A, 0xFFC98526], [0xFF9C6840, 0xFF64402C], 0xFFFFD55A, []),
        new("Dämonenblut", Fur, "Flames", [0xFF8A2430, 0xFF641828, 0xFF40101C, 0xFF280A14], [0xFF58485C, 0xFF382C40, 0xFF201824], [0xFFFFE070, 0xFFFF9030], [0xFFFF9030, 0xFFD83020], 0xFFFFF07A, [0xFFE85048, 0xFFA82838]),
        new("Lich", Robe, "Rags", [0xFF58B8F0, 0xFF2C74C0, 0xFF1C4888, 0xFF102850], [0xFFD8F4FF, 0xFF88B8E0, 0xFF4870A0], [0xFFB8F8FF, 0xFF4CA8E8], [0xFF2C5CA0, 0xFF183468], 0xFF60F8FF, []),
        new("Seuchendoktor", Robe, "Vials", [0xFF50585C, 0xFF343A40, 0xFF22262C, 0xFF14161C], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFA8E050, 0xFF5C9030], [0xFF8CE048, 0xFF4C8828], 0xFFA8FF50, []),
        new("Kriegsmaschine", Armor, "Cannon", [0xFFF07048, 0xFFC04030, 0xFF802828, 0xFF501820], [0xFFE8C890, 0xFFB88848, 0xFF704C2C], [0xFFFFE070, 0xFFD89830], [0xFFFF6040, 0xFFB02828], 0xFF60F0FF, []),
        new("Sprengmeister", Apron, "Dynamite", [0xFFFF7050, 0xFFD83830, 0xFF982028, 0xFF5C1420], [0xFFB0B8C8, 0xFF707890, 0xFF444C60], [0xFFFFE070, 0xFFD89830], [0xFFF04040, 0xFF981C28], 0xFFFFE860, []),
        new("Baumhüter", Bark, "", [0xFFA8D858, 0xFF6C9C38, 0xFF446C28, 0xFF284418], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE070, 0xFFD89830], [0xFFA8F060, 0xFF5CA030], 0xFFFFF070, [0xFFC08850, 0xFF805030]),
        new("Mondwächter", Robe, "Moon", [0xFFA8B8FF, 0xFF6078D0, 0xFF3C4A98, 0xFF242C60], [0xFFF0F4FF, 0xFFB0B8E0, 0xFF6870A8], [0xFFF8F8FF, 0xFFA8B8F0], [0xFFF0F4FF, 0xFFA0B0F0], 0xFFB8D8FF, []),
    ];
    /// <summary>Oberkante des Ausschnitts, der das Gesicht zeigt</summary>
    public static int FaceTop(int cls, int skin) => Oy - 8;
    public static string LookName(int cls, int path) => Looks[cls * 2 + path - 1].Name;
    static uint Deep(uint c, double t = .5) => Sprites.Mix(c, 0xFF140C20, t);
    static readonly uint[] SkinTone = [0xFFFFE2BE, 0xFFF6BE92, 0xFFC98560, 0xFF8A5040], Hide = [0xFFC08A5C, 0xFF8A5638, 0xFF583424, 0xFF341E1A];
    static uint[] Rotate(uint[] src, int w, int h, double px, double py, double deg, int W2, int H2, double ox, double oy, double z = 1)
    {
        // achtfach geglättet vergrößern und erst dann drehen, damit die Kanten sauber bleiben
        var s = new Sprite { W = w, H = h, GW = w, Px = src }; for (int i = 0; i < 3; i++) s = Sprites.Epx(s); var o = new uint[W2 * H2]; double a = deg * Math.PI / 180, c = Math.Cos(a), n = Math.Sin(a);
        for (int y = 0; y < H2; y++) for (int x = 0; x < W2; x++) { double dx = (x + .5 - ox) / z, dy = (y + .5 - oy) / z; int u = (int)Math.Floor((px + dx * c - dy * n) * 8), v = (int)Math.Floor((py + dx * n + dy * c) * 8); if (u >= 0 && v >= 0 && u < s.W && v < s.H) o[y * W2 + x] = s.Px[v * s.W + u]; }
        return o;
    }

    /// <param name="frame">0-7 Atmen, 8-15 Laufen, 16-21 Angriff, ab 22 alle Bewegungen aus Acting</param>
    /// <param name="kit">Was der Held sichtbar trägt</param>
    public static uint[] Draw(int cls, int frame, int skin, Kit kit)
    {
        (frame, double part, bool fine) = Fluent.Read(frame); int mat = kit.Mat; uint aura = kit.Aura; Part? hat = kit[Slot.Helm], vest = kit[Slot.Rüstung], glv = kit[Slot.Handschuhe], shoe = kit[Slot.Stiefel], ring = kit[Slot.Ring], neck = kit[Slot.Amulett];
        var b = new Brush4(W, H) { Ox = Ox, Oy = Oy }; int way = skin >= 10 ? cls * 2 + skin / 10 - 1 : -1; var look = way >= 0 ? Looks[way] : null; var d = Dress[skin % 10]; var body = look?.Body ?? Bodies[cls]; string back = look?.Back ?? BaseBacks[cls];
        bool walk = Life.Walks(frame), hit = frame is >= 16 and < Life.Gesture, geste = frame is >= Life.Gesture and < Life.Cheer; bool robe = body is Robe or Bark, caster = cls is 2 or 3 or 6 or 8; var (move, q) = hit ? Acting.Read(cls, frame) : (Motion.Hieb, 0); var pose = Acting.At(move, q, part, fine, cls); double step = walk ? (frame >= Life.Cheer ? frame - Life.Cheer : frame - 8) + part : 0; var rig = hit ? default : Life.Of(cls, frame, part); var gait = Life.Walk(cls);
        uint[] C = d.Length > 0 ? [d[0], d[1], d[2], d[3]] : look?.Cloth ?? Cloth[cls], M = d.Length > 0 ? [d[4], d[5], d[6], Deep(d[6])] : look != null ? [look.Metal[0], look.Metal[1], look.Metal[2], Deep(look.Metal[2])] : [0xFFE8EEFA, 0xFFA9B6CE, 0xFF66708C, 0xFF3A4058], T = d.Length > 0 ? [Wh, d[7], d[8], Deep(d[8])] : look != null ? [look.Trim[0], look.Trim[0], look.Trim[1], Deep(look.Trim[1])] : Gold;
        uint[] A = look != null ? [look.Accent[0], look.Accent[0], look.Accent[1], Deep(look.Accent[1])] : d.Length > 0 ? [d[1], d[2], d[3], Deep(d[3])] : cls switch { 0 => Red, 3 => Gold, 5 => Hide, 8 => Leaf, _ => [C[1], C[2], C[3], Deep(C[3])] }, Sk = look is { Skin.Length: > 0 } ? [Sprites.Mix(look.Skin[0], Wh, .25), look.Skin[0], look.Skin[1], Deep(look.Skin[1])] : SkinTone; uint eye = look?.Eye ?? (cls == 6 ? 0xFF8CFF5A : 0xFF7DE8FF);
        var HM = hat?.R ?? M; if (vest != null) M = vest.R; double an = step * Math.PI / 4, drop = hit ? Acting.Drop(move, q, part, fine) : rig.Drop, lean = hit ? pose.Lean : rig.Lean, cx = 18 + lean, sy = 10 + drop, hip = 18 + drop * .5, wave = Math.Sin((walk ? step : frame + part) * Math.PI / 4 + 1);

        // ---- hinter der Figur
        Behind(b, back, A, T, eye, frame, cx, sy, walk || hit, wave);
        // ---- hinterer Arm
        double ax = cx - 6.2, ay = sy + 1.8, arm = body == Fur ? 2.3 : 1.9; uint[] sleeve = body is Armor ? M : body == Fur ? Sk : robe ? C : C, glove = body == Armor ? M : body is Fur or Robe or Bark ? Sk : Hide; double sw = walk ? Math.Cos(an) * gait.Arm : 0;
        double bx = ax - 1.5 + sw + rig.Bx, by = sy + 8.5 + rig.By; if (cls == 1) { bx = cx - 1 + rig.Bx; by = sy + 5 + rig.By; } if (hit && !double.IsNaN(pose.Bx)) { bx = cx + pose.Bx; by = sy + pose.By + (cls == 1 ? 0 : 1.8); }
        if (glv != null) glove = glv.R; if (cls != 1) { b.Curve(sleeve, ax, ay, arm, ax - 1.6 + sw * .4, sy + 5, arm, bx, by, robe ? 2.4 : arm - .2); if (glv != null) Wear.Glove(b, glv, ax - 1.6 + sw * .4, sy + 5, bx, by + .4, false); else b.Ell(bx, by + .8, 1.7, 1.7, glove); if (cls == 4) b.Limb(bx - .5, by + 1, .9, bx - 5, by + 5, .6, Steel); }
        // ---- Beine
        void Leg(double hx, double fx, double lift, bool rear)
        {
            uint[] r = body switch { Armor => M, Fur => Hide, Apron => Hide, Rogue => C, _ => Hide }, boot = body switch { Armor => M, Rogue => Dark, _ => [Hide[1], Hide[2], Hide[3], K] }; if (rear) { r = [r[2], r[2], r[3], Deep(r[3])]; boot = [boot[2], boot[2], boot[3], Deep(boot[3])]; }
            double fy = 26.3 - lift, kx = (hx + fx) / 2 + 1.2 + lift * .6, ky = (hip + fy) / 2 - lift * .3; b.Curve(r, hx, hip, 2.3, kx, ky, 2, fx, fy - 1, 1.7); b.Limb(fx - .4, fy, 1.6, fx + 2, fy + .3, 1.4, boot); if (shoe != null) Wear.Boot(b, shoe, kx, ky, fx, fy, rear); if (body == Armor) b.Dot(kx, ky - 1, r[0], 2, 2);
        }
        if (robe)
        {
            if (walk) foreach (int o in new[] { 4, 0 }) { double a = an + o * Math.PI / 4; b.Limb(17 + Math.Cos(a) * gait.Stride, 26.4 - Math.Max(0, -Math.Sin(a)) * gait.Lift, 1.5, 19.5 + Math.Cos(a) * gait.Stride, 26.6 - Math.Max(0, -Math.Sin(a)) * gait.Lift, 1.3, shoe?.R ?? [Hide[1], Hide[2], Hide[3], K]); }
            double s = walk ? Math.Sin(an) * 1.6 : hit ? -pose.Lean * .5 : wave * .5 - rig.Lean * .5, hem = walk ? 25.5 : 27.5, bk = walk || hit ? 1.5 : 0; b.Poly(C, .1, cx - 4, hip - 2, cx + 4, hip - 2, 24.5 + s, hem - 1, 21 + s * .7, hem, 14 + s * .5 - bk, hem, 10.5 + s * .4 - bk, hem - 1);
            for (int i = 0; i < 9; i++) { double f = i / 8.0; b.Dot(cx + (18 + s - cx) * f, hip - 1 + i, f < .5 ? T[1] : T[2], 2); } b.Limb(12.3 + s * .4 - bk, hem - 1.3, .8, 23 + s, hem - 1.3, .8, body == Bark ? Leaf : T, false); b.Dot(cx - 3, hip + 2, C[3], 1, 5); b.Dot(cx + 3, hip + 3, C[3], 1, 4); if (!walk && shoe != null) foreach (double fx in new[] { 14.0, 20.0 }) b.Limb(fx, 26.8, 1.3, fx + 2.6, 27, 1.2, shoe.R);
        }
        else if (walk) { double a = an + Math.PI; Leg(17.2, 17.5 + Math.Cos(a) * gait.Stride, Math.Max(0, -Math.Sin(a)) * gait.Lift, true); Leg(19, 17.5 + Math.Cos(an) * gait.Stride, Math.Max(0, -Math.Sin(an)) * gait.Lift, false); }
        else { bool close = Acting.Melee(move); double Wd(int i) => i is >= 2 and < 5 ? close ? 4 : 2.5 : 0; double wide = hit ? Wd(q) + (Wd(q + 1) - Wd(q)) * part : 0, lift = hit && close && q is 1 or 2 ? 1.6 * Math.Sin((q - 1 + part) * Math.PI / 2) : rig.Lift; Leg(16.2 + lean * .3, 13 - wide * .8, 0, true); Leg(20.2 + lean * .3, 22 + wide + rig.Front, lift, false); }
        // ---- Rumpf: breite Brust, schmale Taille
        uint[] chest = body switch { Armor => M, Fur => Sk, _ => C }; double bw = body is Armor or Fur ? 6.6 : 5.6; b.Poly(chest, .12, cx - bw, sy + .5, cx - bw + 2, sy - .8, cx + bw - 2, sy - .8, cx + bw, sy + .5, cx + bw - .8, sy + 4, 18 + lean * .4 + 4, hip + 1, 18 + lean * .4 - 4, hip + 1, cx - bw + .8, sy + 4);
        double wx = 18 + lean * .4;
        switch (body)
        {
            case Armor: b.Poly(C, .1, wx - 2.8, hip - 1, wx + 3, hip - 1, wx + 3.4, hip + 4.5, wx, hip + 6, wx - 3, hip + 4.5); b.Dot(cx - 3, sy + 1, M[0], 3); b.Dot(cx, sy + 1, M[3], 1, 6); b.Dot(cx - 1, sy + 2, T[1], 3); b.Dot(cx, sy + 1, T[1], 1, 4); b.Dot(cx - 4, sy + 5, M[2], 8); break;
            case Tunic: b.Limb(cx - 4, sy + .5, .8, cx + 3.5, sy + 6.5, .8, Hide, false); b.Dot(cx + 1, sy, C[0], 3); break;
            case Rogue: b.Limb(cx - 4, sy + 1, .7, cx + 3.5, sy + 6.5, .7, Hide, false); b.Limb(cx + 4, sy + 1, .7, cx - 3.5, sy + 6.5, .7, Hide, false); b.Dot(cx - 1, sy + 3, T[1], 2, 2); break;
            case Fur: b.Dot(cx - 4, sy + 3, Sk[2], 3); b.Dot(cx + 1, sy + 3, Sk[2], 4); b.Dot(cx, sy + 1, Sk[2], 1, 6); b.Dot(cx - 2, sy + 5, Sk[2], 1); b.Dot(cx + 2, sy + 5, Sk[2], 1); b.Limb(cx - 5, sy + .5, .8, cx + 4, sy + 6, .8, Hide, false); break;
            case Apron: b.Poly(Hide, .1, cx - 3, sy + 1.5, cx + 3.5, sy + 1.5, wx + 4, hip + 4, wx - 3.6, hip + 4); b.Dot(cx - 1, sy + 3, T[1], 3, 2); break;
            case Bark: for (int i = 0; i < 5; i++) b.Dot(cx - 5 + i * 2, sy + 1 + i % 2, i % 2 == 0 ? Leaf[0] : Leaf[1], 2); goto default;
            default: b.Dot(cx, sy, T[1], 2, 7); b.Dot(cx + 1, sy, T[2], 1, 7); break;
        }
        if (vest != null) Wear.Vest(b, vest, body == Armor, robe, cx, sy, wx, hip); if (neck != null) Wear.Chain(b, neck, cx, vest != null ? sy - 1 : sy);
        uint[] belt = body == Armor ? T : Hide; b.Limb(wx - 3.4, hip, .9, wx + 3.6, hip, .9, belt); b.Dot(wx - 1, hip - 1, T[0], 3, 2); b.Dot(wx, hip, K);
        // ---- Schultern
        void Pad(double x, uint[] r, double w, double h) { b.Ell(x, sy + .6, w, h, r); }
        switch (body)
        {
            case Armor: Pad(cx - 6.8, M, 3.6, 3.2); Pad(cx + 6.6, M, 3.4, 3.2); b.Dot(cx - 9, sy + 2, T[1], 5); b.Dot(cx + 4, sy + 2, T[1], 5); if (way is 1 or 14) { b.Poly(way == 1 ? M : T, .3, cx - 9, sy - 1, cx - 10.5, sy - 5.5, cx - 6, sy - 2); b.Poly(way == 1 ? M : T, .1, cx + 6, sy - 2, cx + 10.5, sy - 5, cx + 9, sy); } break;
            case Fur: foreach (double x in new[] { cx - 6.8, cx + 6.4 }) { Pad(x, A == Hide ? Hide : Hide, 3.6, 2.8); b.Dot(x - 3, sy + 3, Hide[2], 1, 2); b.Dot(x, sy + 3, Hide[1], 1, 2); b.Dot(x + 2, sy + 3, Hide[2], 1, 2); } if (cls == 5) { b.Poly(Bone, .3, cx - 9, sy - 1, cx - 10, sy - 5, cx - 6.5, sy - 2); } break;
            case Robe or Bark: Pad(cx - 5.8, body == Bark ? Leaf : A, 3.2, 2.6); Pad(cx + 5.6, body == Bark ? Leaf : A, 3, 2.6); b.Dot(cx - 8, sy + 2, body == Bark ? Leaf[0] : T[1], 5); b.Dot(cx + 3, sy + 2, body == Bark ? Leaf[0] : T[1], 5); break;
            default: Pad(cx - 5.8, Hide, 2.9, 2.4); Pad(cx + 5.6, Hide, 2.8, 2.4); b.Dot(cx - 6, sy, T[1]); b.Dot(cx + 5, sy, T[1]); break;
        }
        if (vest != null) Wear.Pads(b, vest, cx, sy);
        if (cls == 4 && way != 9) { b.Limb(cx - 4, sy - 1, 1.5, cx + 4, sy - .8, 1.5, way == 8 ? A : Red); }
        if (cls == 1 && geste) b.Curve(sleeve, cx - 5.5, ay, arm, cx - 6 + rig.Bx * .2, sy - 1 + rig.By * .25, arm - .1, bx, by, 1.6);
        // ---- Kopf
        double hdx0 = cx + .6 + (hit ? pose.Lean * .2 : rig.Head), hy0 = sy - 5.6 + rig.Nod; Heads(b, cls, way, hdx0, hy0, C, HM, T, A, Sk, eye, rig.Blink, wave); if (hat != null) Wear.Hat(b, hat, way is 0 or 1 or 14 || way < 0 && cls is 0 or 5 && way < 0, way is 4 or 7 or 9 or 13 || way < 0 && cls == 2, hdx0, hy0);
        // ---- Schild des Ritters liegt vor dem hinteren Arm
        if (body == Armor && cls == 0) { double hx = bx - .5, hy = by - 1; b.Poly(way >= 0 ? C : Cloth0(C), .15, hx - 4.4, hy - 4.5, hx, hy - 5.5, hx + 4.4, hy - 4.5, hx + 4, hy + 2, hx, hy + 6.5, hx - 4, hy + 2); b.Dot(hx, hy - 4, T[1], 1, 9); b.Dot(hx - 3, hy - 1, T[1], 7); b.Dot(hx - 3, hy - 4, C[0], 2, 2); }
        // ---- vorderer Arm und Waffe
        double sx2 = cx + 6, sy2 = sy + 1.8, hdx, hdy, deg;
        if (hit) { hdx = sx2 + pose.X; hdy = sy2 + pose.Y; deg = pose.Deg; } else { hdx = sx2 + rig.X; hdy = sy2 + rig.Y; deg = rig.Deg; }
        double ex = (sx2 + hdx) / 2 + ((hit ? pose.X : rig.X) < 2 ? 2.5 : -.5), ey = (sy2 + hdy) / 2 + 1; b.Curve(sleeve, sx2, sy2, arm, ex, ey, arm, hdx, hdy, robe ? 2.3 : arm - .2); if (cls == 1 && !geste) { b.Curve(sleeve, cx - 5.5, ay, arm, cx - 5 + (bx - cx) * .4, sy + 5.5, arm - .1, bx, by, 1.6); }
        var o2 = b.Px; var (wp, ww, wh) = Sprites.WeaponGrid(cls, mat, aura); double Big = kit.Form switch { 1 => 1.45, 2 => 1.58, _ => 1.35 }; double px = hdx + Ox, py = hdy + Oy; uint[] l = cls == 1 ? Rotate(wp, ww, wh, 2.5, 5.5, deg, W, H, px, py, Big) : Rotate(wp, ww, wh, 3, wh - 3, deg, W, H, px, py, Big);
        uint line = aura != 0 ? Sprites.Mix(aura, 0xFF17101F, .45) : K;
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; if (l[i] != 0) o2[i] = l[i]; else if (x > 0 && l[i - 1] != 0 || x < W - 1 && l[i + 1] != 0 || y > 0 && l[i - W] != 0 || y < H - 1 && l[i + W] != 0) o2[i] = line; }
        if (glv != null) Wear.Glove(b, glv, ex, ey, hdx, hdy, true); else b.Ell(hdx, hdy, 1.8, 1.8, glove); if (cls == 1) b.Ell(bx, by, 1.6, 1.6, glove); if (ring != null) { b.Dot(hdx, hdy, ring.Gem[1], 2); b.Dot(hdx, hdy, ring.Gem[0]); }
        if (geste) { double w = (45 + deg) * Math.PI / 180; Life.Extras(b, cls, frame - Life.Gesture + part, hdx + Math.Cos(w) * 15, hdy - Math.Sin(w) * 15, bx, by); }
        return o2;
    }
    static uint[] Cloth0(uint[] c) => c;

    static void Heads(Brush4 b, int cls, int way, double x, double y, uint[] C, uint[] M, uint[] T, uint[] A, uint[] Sk, uint eye, bool blink, double wave)
    {
        // x, y = Mitte des Kopfes, Blick nach rechts
        void Eyes(uint c, double dy = 0, bool glow = false) { if (blink && !glow) { b.Dot(x + 1, y + dy + 1, Sk[2]); b.Dot(x + 4, y + dy + 1, Sk[2]); return; } b.Dot(x + 1, y + dy, c, 1, glow ? 1 : 2); b.Dot(x + 4, y + dy, c, 1, glow ? 1 : 2); if (glow) { b.Dot(x, y + dy, Deep(c, .35)); b.Dot(x + 3, y + dy, Deep(c, .35)); } }
        uint[] Fl = [Sk[0], Sk[0], Sk[1], Sk[2]]; void Face() { b.Ell(x + .5, y + .3, 4.4, 4.7, Fl); }
        void Brow(uint c) { b.Dot(x, y - 2, c, 2); b.Dot(x + 4, y - 2, c, 2); }
        void Hood(uint[] r, double tail = 2) { b.Poly(r, .05, x - 5.5, y + 5.2, x - 6, y - 1, x - 5 - tail, y - 3.2, x - 2.5, y - 5.6, x + 2, y - 5.8, x + 5, y - 3.2, x + 5.2, y + .5, x + 3.6, y + 5.2); b.Ell(x + 1.6, y + .8, 3.6, 3.9, [K, K, K, K], false); }
        void Beard(uint[] r, double len) { b.Poly(r, .15, x - 3.4, y + .8, x - 1, y + 2, x + 3, y + 2, x + 5, y + 1, x + 4.6, y + 4, x + 1.5, y + 4 + len, x - 2.4, y + 4); b.Dot(x + 1, y + 3, Sprites.Mix(r[2], K, .5), 3); }
        void Brim(uint[] r, double w, double dy, uint[] band) { b.Limb(x - w, y + dy + .6, 1, x + w + 1, y + dy, 1, r); b.Limb(x - 3.6, y + dy - 1.6, .8, x + 4.4, y + dy - 1.8, .8, band, false); }
        void Horn(double bx, double by, int d, uint[] r, double s = 1) => b.Curve(r, x + bx, y + by, 1.7 * s, x + bx + d * 3 * s, y + by - 1.5 * s, 1.4 * s, x + bx + d * 3.6 * s, y + by - 5 * s, .6);
        void Skull(uint col) { b.Ell(x + 1.2, y, 4, 4.3, Bone); b.Dot(x, y + 3, Bone[1], 5, 2); b.Dot(x, y - 1, K, 2, 3); b.Dot(x + 3, y - 1, K, 2, 3); b.Dot(x, y, col); b.Dot(x + 3, y, col); b.Dot(x + 1, y + 4, K); b.Dot(x + 3, y + 4, K); b.Dot(x + 2, y + 2, K); }
        void Helm(uint[] r) { b.Ell(x, y - .4, 5.2, 5.2, r); b.Poly(r, .05, x - 4.8, y, x + 5, y, x + 4.4, y + 4.6, x + 1.5, y + 5.6, x - 3.8, y + 4.4); b.Dot(x - 1, y, K, 7, 2); }
        if (way >= 0) switch (way)
            {
                case 0: Helm(M); b.Dot(x + 2, y - 5, T[0], 1, 10); Eyes(eye, 0, true); b.Poly(A, .3, x - 3, y - 1, x - 8, y - 6, x - 10, y - 9, x - 4.5, y - 7, x - 1.5, y - 3); b.Dot(x - 6, y - 6, A[2], 3); b.Dot(x - 2, y - 5, Wh, 2); return;
                case 1: Horn(-4, -3, -1, M, 1.15); Horn(4, -3, 1, M, 1.15); Helm(M); b.Dot(x - 1, y - 1, K, 7, 3); Eyes(eye, 0, true); for (int i = 0; i < 3; i++) b.Dot(x + i * 2, y + 3, K, 1, 2); b.Dot(x + 2, y - 5, M[0], 1, 4); return;
                case 2: b.Poly(Gold, .1, x - 4, y - 2, x - 7, y + 5, x - 2, y + 6, x - 1, y); Face(); Eyes(K); Brow(Gold[2]); b.Poly(C, .15, x - 5, y - 2.6, x - 3, y - 6.5, x + 3, y - 6, x + 5, y - 2.6); b.Limb(x - 6, y - 2.2, 1, x + 8, y - 2.8, .9, C); b.Curve(A, x - 3, y - 4, 1, x - 8, y - 7, 1.2, x - 11, y - 6 + wave, .7); return;
                case 3: b.Poly(C, .2, x - 5, y - 3, x - 5.5, y - 9, x - 1, y - 5); b.Poly(C, 0, x + 1, y - 5, x + 5, y - 9, x + 5, y - 2); Hood(C, 0); Eyes(eye, 0, true); b.Poly(A, 0, x - 1, y + 2, x + 5, y + 2, x + 3.6, y + 5, x + .5, y + 5); return;
                case 4: Face(); Eyes(eye, 0, true); Brow(Snow[2]); Beard(Snow, 5); b.Poly(C, .2, x - 4.6, y - 3, x - 2, y - 8, x - 5, y - 12, x + 1, y - 9.5, x + 4.8, y - 3); Brim(C, 7, -3, T); b.Dot(x, y - 8, T[0]); b.Dot(x - 1, y - 7, T[0], 3); b.Dot(x, y - 6, T[0]); return;
                case 5: Hood(C); b.Ell(x + 1.4, y + .6, 3.6, 3.8, Fl, false); Eyes(K); b.Dot(x + 3, y - 1, T[0], 3, 3); b.Dot(x + 4, y, eye); Beard(Snow, 2); b.Limb(x - 4.5, y - 3, .9, x + 5, y - 3, .9, T, false); b.Dot(x + 1, y - 4, eye, 2, 2); return;
                case 6: b.Poly(Gold, .1, x - 4, y - 3, x - 6, y + 6, x - 1, y + 6, x, y); Face(); Eyes(eye, 0, true); Brow(Gold[2]); b.Poly(C, .2, x - 5.4, y, x - 5, y - 5, x, y - 6.6, x + 4.6, y - 5, x + 5, y - 2, x - 1, y - 2.6, x - 2.6, y + 4, x - 5, y + 4); b.Limb(x - 4.4, y - 2.8, .8, x + 5, y - 2.6, .8, T, false); b.Curve(T, x - 5, y - 9, .8, x, y - 10.2, .8, x + 5.5, y - 9, .8); return;
                case 7: Face(); b.Dot(x - 1, y - 1, K, 7, 2); Eyes(eye, 0, true); b.Poly(A, 0, x - 4, y + 2.4, x + 5, y + 2.4, x + 4, y + 6, x - 4, y + 6); b.Poly(C, .1, x - 4, y - 3, x - 3.4, y - 9, x + 4, y - 9.4, x + 4.6, y - 3); Brim(C, 7.5, -3, T); b.Dot(x + 1, y - 6, T[0], 2, 2); return;
                case 8: Hood(C, 3); b.Ell(x + 1.8, y + .8, 3.4, 3.9, Snow, false); b.Dot(x, y - 1, K, 2, 2); b.Dot(x + 3, y - 1, K, 2, 2); b.Dot(x + 1, y, eye); b.Dot(x + 4, y, eye); b.Dot(x, y + 1, A[1], 1, 3); b.Dot(x + 2, y + 3, K, 2); return;
                case 9: b.Poly(Hide, 0, x - 4, y - 2, x - 6.5, y + 5, x - 2, y + 4, x - 1, y); Face(); b.Dot(x - 1, y - 1, K, 7, 2); Eyes(Wh, -1); b.Dot(x + 1, y + 2, Hide[3], 5); b.Dot(x + 3, y + 4, Hide[3], 1); b.Poly(C, .1, x - 4, y - 3, x - 3, y - 6.5, x + 3.6, y - 7, x + 4.6, y - 3); Brim(C, 8, -3, T); b.Curve(Snow, x - 2, y - 5, 1.2, x - 7, y - 9, 1.6, x - 11, y - 6 + wave, .8); return;
                case 10: b.Ell(x - 3.4, y - 5.4, 1.9, 1.9, A); b.Ell(x + 3.6, y - 5.6, 1.9, 1.9, A); b.Ell(x, y - .6, 5.8, 6, A); b.Ell(x + 1, y + 1.6, 3.9, 3.6, Fl, false); Eyes(K, 1); b.Dot(x, y, Hide[3], 2); b.Dot(x + 4, y, Hide[3], 2); Beard([0xFFFFB060, 0xFFF0823A, 0xFFB04A22, 0xFF6C2818], 2.5); b.Dot(x + 1, y - 4, eye); b.Dot(x + 4, y - 4, eye); for (int i = 0; i < 4; i++) b.Dot(x - 2 + i * 2, y - 2, Wh, 1, 2); return;
                case 11: Horn(-3.6, -3, -1, M, 1.3); Horn(4, -3, 1, M, 1.3); Face(); b.Dot(x - 1, y - 1, Deep(Sk[2]), 7, 2); Eyes(eye, 0, true); b.Dot(x, y + 3, K, 5); b.Dot(x, y + 2, Wh); b.Dot(x + 4, y + 2, Wh); b.Poly(M, .2, x - 4, y - 2.6, x - 1, y - 6, x + 1.5, y - 2.6); return;
                case 12: Hood(C); Skull(eye); b.Poly(T, .2, x - 5, y - 2.6, x - 6, y - 9, x - 3, y - 6, x - .6, y - 10.5, x + 1.6, y - 6, x + 5, y - 9.4, x + 5, y - 2.6); b.Dot(x - 1, y - 5, eye, 2, 2); return;
                case 13: b.Ell(x, y, 4.8, 5, C); b.Curve(Bone, x + 1, y + 1, 2.8, x + 6, y + 2, 1.8, x + 10, y + 5, .7); b.Ell(x + 1.5, y - .6, 2.1, 2.1, M); b.Dot(x + 1, y - 1, eye, 2, 2); b.Poly(C, .1, x - 4, y - 3.4, x - 4, y - 11, x + 4.4, y - 11, x + 4.4, y - 3.4); Brim(C, 6.5, -3.4, A); return;
                case 14: b.Limb(x - 1, y - 5, .7, x - 1, y - 9, .7, Iron); b.Dot(x - 2, y - 11, eye, 2, 2); b.Poly(M, .1, x - 5, y - 3, x - 3, y - 6, x + 3.5, y - 6, x + 5.6, y - 3, x + 5.4, y + 4, x + 3, y + 5.6, x - 4, y + 5); b.Dot(x - 1, y - 2, K, 7, 4); b.Dot(x, y - 1, eye, 6, 2); b.Dot(x + 4, y - 1, Wh, 1); for (int i = 0; i < 3; i++) b.Dot(x + i * 2, y + 3, K, 1, 2); return;
                case 15: Face(); b.Ell(x + 1, y - 1, 2, 2, T); b.Ell(x + 4.6, y - 1, 1.9, 2, T); b.Dot(x + 1, y - 1, eye); b.Dot(x + 4, y - 1, eye); b.Ell(x + 3, y + 3.4, 3, 2.3, M); b.Dot(x + 2, y + 3, K); b.Dot(x + 4, y + 3, K); b.Poly(A, .2, x - 5, y - 2.8, x - 7, y - 4.6, x - 3, y - 7, x + 3, y - 6.6, x + 5.6, y - 3); b.Dot(x + 3, y - 5, T[0]); return;
                case 16: b.Ell(x + .5, y + 1, 4.6, 5, Sk); b.Dot(x, y, K, 2, 2); b.Dot(x + 3, y, K, 2, 2); b.Dot(x + 1, y, eye); b.Dot(x + 4, y, eye); b.Dot(x + 1, y + 4, K, 3); b.Dot(x - 2, y + 2, Sk[3], 1, 4); b.Ell(x - 4.4, y - 3, 3.6, 3, Leaf); b.Ell(x + 5, y - 3.4, 3.4, 2.9, Leaf); b.Ell(x, y - 5.6, 5.6, 4.2, Leaf); b.Dot(x - 3, y - 7, Leaf[0], 2); b.Dot(x + 2, y - 5, 0xFFEC4B56, 2, 2); b.Dot(x - 5, y - 3, 0xFFEC4B56); return;
                default: Hood(C); b.Ell(x + 1.6, y + .8, 3.5, 3.8, Fl, false); Eyes(eye, 0, true); b.Dot(x - 2, y - 1, Wh, 1, 6); b.Dot(x - 1, y - 2, Wh, 6); b.Curve(T, x - 2.6, y - 8, .7, x - 1, y - 5, 1, x + 1.4, y - 4.4, 1.2, x + 4, y - 5, 1, x + 5.4, y - 8, .7); return;
            }
        switch (cls)
        {
            case 0: b.Curve(Red, x + 1, y - 5.4, 1.5, x - 3, y - 7.6, 2, x - 7, y - 5.4, 1.9, x - 9, y - 1 + wave, 1); Helm(M); b.Dot(x - 4, y - 1, T[1], 9); b.Dot(x + 2, y - 5, T[1], 1, 10); Eyes(eye, 0, true); b.Dot(x + 4, y + 3, K); b.Dot(x, y + 3, K); b.Dot(x - 3, y - 4, Wh, 2); break;
            case 1: Hood(C, 3); b.Ell(x + 1.8, y + .8, 3.4, 3.7, Fl, false); b.Dot(x, y - 2, Sk[2], 5); Eyes(K); b.Dot(x + 1, y - 1, Hide[3], 2); b.Dot(x + 4, y - 1, Hide[3], 2); b.Dot(x, y + 3, C[2], 5, 2); b.Dot(x + 1, y + 5, C[3], 3); b.Curve(Red, x - 3, y - 4.6, .9, x - 7, y - 7.5, .9, x - 9, y - 7 + wave, .5); break;
            case 2: Face(); Eyes(eye, 0, true); Brow(Snow[2]); Beard(Snow, 4.5); b.Poly(C, .2, x - 4.6, y - 3, x - 2.4, y - 7.5, x - 6.5, y - 11.4, x + .6, y - 9.4, x + 4.8, y - 3); Brim(C, 7, -3, T); b.Dot(x + 1, y - 5, 0xFF7DE8FF, 2, 2); break;
            case 3: Face(); Eyes(K); Brow(Hide[2]); b.Dot(x + 1, y + 3, Sk[2], 3); b.Poly(C, .15, x - 5.4, y + 4, x - 5.6, y - 3, x - 2, y - 6.4, x + 2.6, y - 6.4, x + 5.2, y - 3, x + 5.2, y - 1.6, x - 1.4, y - 1.8, x - 2, y + 4.6); b.Limb(x - 4.6, y - 2.4, .8, x + 5, y - 2.4, .8, T, false); b.Dot(x + 2, y - 6, T[1], 1, 5); b.Dot(x + 1, y - 5, T[0], 3); break;
            case 4: Hood(C, 3); b.Dot(x, y - 1, Sk[1], 6, 3); b.Dot(x, y - 1, Sk[2], 6); Eyes(Wh, 0); b.Dot(x + 2, y, K); b.Dot(x + 5, y, K); b.Poly(Red, 0, x - 1.6, y + 1.6, x + 5.4, y + 1.6, x + 4, y + 5.4, x, y + 5.4); break;
            case 5: Horn(-3.8, -2.6, -1, Bone, 1.25); Horn(4.2, -2.6, 1, Bone, 1.25); Face(); Eyes(K); b.Dot(x, y - 1, 0xFFB04A22, 2); b.Dot(x + 4, y - 1, 0xFFB04A22, 2); Beard([0xFFFFB060, 0xFFF0823A, 0xFFB04A22, 0xFF6C2818], 3.6); int f = b.Floor; b.Floor = (int)(y - 1) + Oy; b.Ell(x, y - 1, 5.2, 5, M); b.Floor = f; b.Limb(x - 4.8, y - 2, .9, x + 5, y - 2, .9, T, false); b.Dot(x + 2, y - 5, M[0], 1, 3); break;
            case 6: Hood(C, 3); Skull(eye); break;
            case 7: Face(); b.Poly(Hide, .15, x - 5.4, y + 2.6, x - 5.4, y - 3, x - 2, y - 6.2, x + 2.6, y - 6.2, x + 5, y - 3.4, x + 5, y - 2, x - 2, y - 2, x - 2.6, y + 3); b.Limb(x - 4.6, y - .4, .8, x + 5, y - .4, .8, Dark, false); b.Ell(x + 1, y - .2, 2, 2, T); b.Ell(x + 4.8, y - .2, 1.8, 2, T); b.Dot(x + 1, y - 1, eye, 1, 2); b.Dot(x + 4, y - 1, eye, 1, 2); b.Dot(x, y + 3, 0xFFF0823A, 6); b.Dot(x + 1, y + 4, 0xFFB04A22, 4, 2); break;
            default: b.Curve(Bone, x - 3, y - 4, 1.2, x - 5, y - 7, 1, x - 8, y - 9, .8, x - 8, y - 12, .5); b.Limb(x - 5, y - 7, .8, x - 4, y - 11, .5, Bone); b.Curve(Bone, x + 3.6, y - 4, 1.2, x + 5.6, y - 7, 1, x + 8.6, y - 9, .8, x + 8.6, y - 12, .5); b.Limb(x + 5.6, y - 7, .8, x + 4.6, y - 11, .5, Bone); b.Poly(Hide, .1, x - 5, y - 3, x - 6, y + 6, x - 1, y + 5, x - 1, y - 2); Face(); Eyes(K); Brow(Hide[3]); Beard(Hide, 3.6); b.Limb(x - 4.4, y - 3.4, 1.4, x + 4.8, y - 3.4, 1.4, Leaf); b.Dot(x - 2, y - 5, Leaf[0], 2); b.Dot(x + 2, y - 4, 0xFFFFD55A, 2); break;
        }
    }

    /// <summary>Was hinter der Figur liegt: Umhang, Flügel, Uhr, Mond, Kugeln, Flammen, Gerät</summary>
    static void Behind(Brush4 b, string back, uint[] A, uint[] T, uint eye, int frame, double cx, double sy, bool fast, double wave)
    {
        int beat = frame % 8 is >= 2 and < 6 ? 1 : 0;
        switch (back)
        {
            case "Cape" or "Rags":
                double fl = fast ? 5.5 : 0, w = wave * (fast ? 1.4 : .7), ex = cx - 13 - fl, ey = 26.5 - fl * .55 + w; if (back == "Cape") b.Poly(A, .05, cx + 3, sy - 1, cx - 5, sy - 1.5, cx - 10.4 - fl * .5, sy + 5 - w * .5, ex, ey - 1, ex + 4, ey + .6, ex + 9, ey - .6 + w * .5, cx + 2, 23);
                else b.Poly(A, 0, cx + 3, sy - 1, cx - 5, sy - 1.5, cx - 10.4 - fl * .5, sy + 5 - w * .5, ex - 1, ey, ex + 2, ey - 3.5, ex + 3.6, ey + 1, ex + 6, ey - 3, ex + 8, ey + .8, ex + 9.5, ey - 3, cx + 2, 23); b.Curve([A[2], A[2], A[3], A[3]], cx - 5, sy + 3, .5, cx - 7.5 - fl * .5, sy + 8, .5, ex + 4, ey - 3, .4); break;
            case "Scarf": b.Curve(Red, cx - 3, sy - .5, 1.6, cx - 8, sy + (fast ? 0 : 2.5) - wave, 1.7, cx - 13 - (fast ? 2 : 0), sy + (fast ? 1 : 6) + wave, 1.1); b.Curve(Red, cx - 3, sy + .5, 1.3, cx - 7, sy + (fast ? 3 : 6) + wave * .6, 1.4, cx - 11, sy + (fast ? 5 : 10) - wave, .8); break;
            case "Wings":
                foreach (int s in new[] { 1, -1 }) { double r = s == 1 ? 1 : .75, y = beat; for (int i = 0; i < 4; i++) b.Poly(A, .25 - i * .1, cx - s * 3, sy + 3 + i, cx - s * (9 + i * .6) * r, sy - 7 + i * 4 + y, cx - s * (17 - i * 1.7) * r, sy - 10 + i * 5.2 + y * 2, cx - s * (15.5 - i * 1.7) * r, sy - 3 + i * 4.4 + y * 2, cx - s * 6, sy + 6 + i * 1.6); } break;
            case "Clock": b.Ell(cx - 1, sy - 3, 11, 11, T); b.Ell(cx - 1, sy - 3, 8.6, 8.6, A, false); for (int i = 0; i < 12; i++) b.Dot(cx - 1.5 + Math.Sin(i * Math.PI / 6) * 9.6, sy - 3.5 - Math.Cos(i * Math.PI / 6) * 9.6, K); double an = frame % 8 * Math.PI / 4; for (int i = 1; i < 8; i++) b.Dot(cx - 1.5 + Math.Sin(an) * i, sy - 3.5 - Math.Cos(an) * i, K); break;
            case "Moon": for (int y = -13; y <= 13; y++) for (int x = -13; x <= 13; x++) { double r = Math.Sqrt(x * x + y * y), q = Math.Sqrt((x - 6) * (x - 6) + (y + 1) * (y + 1)); if (r < 12.5 && q > 10.4) b.Dot(cx - 2 + x, sy - 3 + y, r > 11.4 || q < 11.4 ? K : r > 9.4 ? T[2] : T[1]); } break;
            case "Orbs": b.Poly(A == null ? T : [A[2], A[2], A[3], A[3]], 0, cx + 3, sy - 1, cx - 5, sy - 1, cx - 10 - (fast ? 5 : 0), 25 - (fast ? 3 : 0) + wave, cx - 3, 26); for (int i = 0; i < 3; i++) { double a = (frame % 8 / 8.0 + i / 3.0) * Math.Tau; b.Ell(cx + Math.Cos(a) * 13, sy - 2 + Math.Sin(a) * 6, 2.2, 2.2, [0xFFFFFFFF, A[1], A[2], A[3]]); } break;
            case "Flames": for (int i = 0; i < 9; i++) { double h = 8 + (i * 5 + frame * 3) % 7 - Math.Abs(i - 4) * .6, x = cx - 9 + i * 2.1; for (int y = 0; y < h; y++) b.Dot(x, sy + 6 - y, y > h - 3 ? A[2] : y > h - 6 ? A[1] : T[0], 2); } break;
            case "Pack": b.Poly(Hide, .1, cx - 12, sy, cx - 4, sy - 1, cx - 4, sy + 9, cx - 11, sy + 9); b.Limb(cx - 10, sy - 6, 1.2, cx - 10, sy, 1.4, Iron); b.Limb(cx - 6.6, sy - 4, 1.2, cx - 6.6, sy, 1.4, Iron); b.Ell(cx - 9, sy + 4.4, 2.4, 2.4, Gold); b.Dot(cx - 10, sy + 4, K, 2); for (int i = 0; i < 2; i++) b.Dot(cx - 12 - (frame + i * 4) % 8 * .4, sy - 9 - (frame + i * 4) % 8 * .6, 0xFFB8B0C8, 2, 2); break;
            case "Cannon": b.Limb(cx - 13, sy - 4, 3.4, cx - 3, sy - 6, 3.4, Iron); b.Ell(cx - 2, sy - 6, 3.4, 3.8, Iron); b.Ell(cx - 1.6, sy - 6, 1.7, 2, Fire, false); b.Limb(cx - 9, sy - 1, 1.6, cx - 6, sy + 4, 1.6, Iron); break;
            case "Dynamite": for (int i = 0; i < 3; i++) { b.Limb(cx - 12 + i * 3, sy - 3 + i, 1.5, cx - 11 + i * 3, sy + 7, 1.5, Red); b.Limb(cx - 12 + i * 3, sy - 6 + i, .5, cx - 12 + i * 3, sy - 4 + i, .5, Bone, false); b.Dot(cx - 13 + i * 3, sy - 8 + i - beat, i % 2 == beat ? 0xFFFFF070 : 0xFFFF9030, 2, 2); } b.Limb(cx - 13, sy + 3, .8, cx - 4, sy + 4, .8, Gold, false); break;
            case "Vials": b.Poly(Hide, .1, cx - 12, sy + 1, cx - 4, sy, cx - 4, sy + 10, cx - 11, sy + 10); for (int i = 0; i < 2; i++) { b.Ell(cx - 10 + i * 4, sy + 1.5, 1.9, 2.6, [0xFFFFFFFF, A[1], A[2], A[3]]); b.Dot(cx - 11 + i * 4, sy - 2, Hide[1], 2, 2); } break;
        }
    }
}
