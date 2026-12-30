using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Von Hand gesetzte Helden im gedrungenen Stil. 1-4 = Stofffarbe hell bis dunkel, h/g/G = Metall, x = Auge (blinzelt).</summary>
static class Chibi
{
    static readonly Dictionary<char, uint> Pal = new()
    {
        ['k'] = 0xFF17101F, ['w'] = 0xFFFFFFFF, ['e'] = 0xFFE9DDC0, ['E'] = 0xFFB59E78, ['h'] = 0xFFD5DEEC, ['g'] = 0xFF9FABC2, ['G'] = 0xFF66708C, ['r'] = 0xFFEC4B56, ['R'] = 0xFFA3283F, ['y'] = 0xFFFFD55A, ['Y'] = 0xFFC98526,
        ['s'] = 0xFFFFD0A6, ['S'] = 0xFFD99A70, ['n'] = 0xFFA0673C, ['N'] = 0xFF643C26, ['o'] = 0xFFF0823A, ['O'] = 0xFFB04A22, ['b'] = 0xFF7DE8FF, ['m'] = 0xFFFF6FC8, ['x'] = 0xFF17101F, ['f'] = 0xFFFF5564, ['v'] = 0xFF8CFF5A, ['l'] = 0xFF8FD848, ['L'] = 0xFF4A8C34,
    };
    public const int W = 38, H = 33, Ox = 9;
    static readonly uint[][] Cloth =
    [
        [0xFF6FA8F8, 0xFF3F74D8, 0xFF2A4C9C, 0xFF1C3068], [0xFF8AE05C, 0xFF48AC4C, 0xFF2A7440, 0xFF1A4A30], [0xFFC48CFF, 0xFF8A52DC, 0xFF5A2FA4, 0xFF381C70], [0xFFFFFFFF, 0xFFE9DDC0, 0xFFC0A878, 0xFF8A7048], [0xFF8088AC, 0xFF535B80, 0xFF363B58, 0xFF22253A],
        [0xFFD07040, 0xFF9C4830, 0xFF6C2C24, 0xFF441A1C], [0xFF5E9C84, 0xFF34685A, 0xFF1E443E, 0xFF122A2A], [0xFFFFC060, 0xFFDC8A34, 0xFFA05A24, 0xFF683818], [0xFFC0D468, 0xFF84A040, 0xFF56702C, 0xFF344A20],
    ];
    /// <summary>Gewänder: Stofframpe und Metallrampe (hell, mittel, dunkel), Zierfarbe hell und dunkel</summary>
    static readonly uint[][] Dress =
    [
        [], [0xFFFF7A6A, 0xFFC83440, 0xFF8A1E34, 0xFF541024, 0xFFFFF0A0, 0xFFF2BC44, 0xFFB47820, 0xFFFFFFFF, 0xFFF0D080], [0xFF7A5CB0, 0xFF46307A, 0xFF2C1C54, 0xFF1A1036, 0xFF8C84B0, 0xFF565078, 0xFF343050, 0xFFD08CFF, 0xFF8A48D0],
        [0xFFFFD8EA, 0xFFF898C4, 0xFFCC5E96, 0xFF8E3868, 0xFFFFFFFF, 0xFFFFDCE8, 0xFFD89AB4, 0xFFFFF0A8, 0xFFF0B868], [0xFF6C8CFF, 0xFF3C48C8, 0xFF2A2880, 0xFF1A164C, 0xFFA8F4FF, 0xFF58B4E8, 0xFF3468A8, 0xFF9CFFF4, 0xFF48C0D8],
    ];
    static readonly uint[] Rims = [0xFF7FC4FF, 0xFFB8FF8A, 0xFFD79AFF, 0xFFFFE9A0, 0xFFFF6A80, 0xFFFFA050, 0xFF8AFF70, 0xFFFFD080, 0xFFD0FF80];
    /// <summary>Kennfarbe einer Klasse für Lichtschein und Porträts</summary>
    public static uint RimOf(int cls) => Rims[cls];

    // Rümpfe; die letzten drei Zeilen (Beine bzw. Saum) wechseln beim Laufen
    const string Armor = "...kkkkkkkkkkkkk....|..khhgk1122233khhk..|..khggk12yy23kggGk..|..kgGk11yyyy23kGgk..|...kkk122yy233kkk...|....kkyyyyYYYYkk....|....k1122kk2233k....|....kgggGk.kggGGk...|....khggGk.khggGk...|....kkkkkk.kkkkkk...";
    const string Tunic = "....kkkkkkkkkkk.....|...k1122nn22233k....|..k11k22nN223k33k...|..kssk122nN33kksk...|...kkk1122nN3kkk....|....kNNNyyNNNNk.....|....k1122222333k....|....kk1kNNkNNkk.....|.....knnNkknnNk.....|.....kkkkkkkkkk.....";
    const string Rogue = "kkkkkrrrrrrrRkk.....|krrRrRRrrrRR33k.....|.kkkk122kn23k33k....|..kssk1223nN3kksk...|...kkk12223nNkkk....|....kNNNggNNNNk.....|....k1k2222k33k.....|....kk2kNNkNNkk.....|.....kGGGkkGGGk.....|.....kkkkkkkkkk.....";
    const string Apron = "....kkkkkkkkkkk.....|...k112NnnnN233k....|..k11kNnnnnNk33k....|..kssknnyynnNkksk...|...kkknnyynnNkkk....|....kNNNggNNNNk.....|....knnnnnnnNNk.....|....kknkNNkNNkk.....|.....knnNkknnNk.....|.....kkkkkkkkkk.....";
    const string Robe = "....kkkkkkkkkkk.....|...k1122yy22233k....|..k1122k2yY2k333k...|..k122k22yY23k33k...|..ksskk22yY233kssk..|...kkNNNyyNNNNkkk...|....k1122yY2333k....|...k11222yY23334k...|...k11222yY233344k..|...kyyyyyyyYYYYYk...|....kkkkkkkkkkkk....";
    const string Bark = "....kkkkkkkkkkk.....|...kLlLlLLlLlLLk....|..k11kLl2LL2k33k....|..k122k2e2e23k33k...|..ksskk222223kkssk..|...kkNNNnnNNNNkkk...|....k1122222333k....|...k112222223334k...|...k1122l22L3344k...|...klLlLLlLLlLLLk...|....kkkkkkkkkkkk....";
    const string Fur = "...kkkkkkkkkkkk.....|..kENEkssSkNENEk....|.kssNkkssnkkENssk...|.ksskNnssnSNksSsk...|.kSskssNyNSSkkSSk...|..kkkNNyyyNNNkkk....|....kEENENEENEk.....|....kkNEkkENkk......|.....knnNkknnNk.....|.....kkkkkkkkkk.....";
    static readonly string[] Bodies = [Armor, Tunic, Robe, Robe, Rogue, Fur, Robe, Apron, Bark];
    // Ein einzelnes Bein. Beim Laufen steht ein Fuß und wandert nach hinten, der andere schwingt gehoben nach vorn.
    const string PlateLeg = "kgggGk|khggGk|kkkkkk", BootLeg = ".kNNk.|knnNk.|kkkkk.";
    static readonly int[] Stride = [4, 2, 0, -2, -4, -2, 1, 3], Lift = [0, 0, 0, 0, 0, 1, 1, 1];

    static readonly string[] Heads =
    [
        "......kkkkkk........|....kkrrrrrrk.......|...krrrRRRkkkk......|..krrRkkkhhhhgkk.....|..krRkhwwhhhhggGk....|..krkhwwhhhhhhggGk...|..kRkhwhhhhhhhggGk...|...kkyyyyyyyyyYYYk...|...khhhhkkkkkkkkkk...|...khhhhkbbkkbbkkk...|...kghhhhkkyYkkkGk...|...kgghhhggyYggGk....|....kkgggggyYGGk.....",
        "...kk...............|...krrkkkkkkk.......|....krR111122kk.....|....kk1111222223k....|...k111122222333k....|..k11112223333334k...|..k1112233knnnnkkk...|..k112223knnsssssk...|..k11222ksssxssxsk...|..k12222ksssxssxsk...|..k12223kSssssssk....|...k2233kkSSsSSk.....|....kk333kkkkkk......",
        "....kkkk............|...k1122kk..........|....kkk122kk........|......k1122k........|.....k112223k.......|....k11222233k......|...k1112222333k.....|...kyyyyymmyYYk.....|.kkkkkkkkkkkkkkkkk..|k1111122222222333k..|.kkkkSssssssSkkkkk..|...kwsxsssxssk......|...kwwxsssxswk......|...kwwwwsswwwk......|....kwwwwwwwek......|.....kkewwwek.......",
        ".......kkkk.........|......kyyyYk........|.....k22yY22k.......|....k112yY223k......|...k1122yY2233k.....|...kyyyyyyyYYYk.....|..k11kkkkkkkkkk.....|..k112knnnnnnsk.....|..k112kssssssssk....|..k122kssxssxsk.....|..k122kssxssxsk.....|..kk22kSsssssSk.....|....kk2kkSSSkk......",
        "......kkkkkk........|....kk112222kk......|...k1112222233k.....|..k111222223333k....|..k1122233333334k...|..k112233kkkkkkkk...|..k12223kssxssxsk...|..k12223kssxssxsk...|..k12223krrrrrrrk...|..k22233krrrRrrRk...|...k2333kkrrRRRk....|....kk33kkkkkkk.....",
        ".kk............kk...|kwek..........kwek..|kweek.kkkkkk.kweek..|.keekkhhhggGkkeEk...|..kEkhwhhgggGkEk....|...kkyyyyyyYYYkk.....|...koosssssssOk.....|...koosxssxsSOk.....|...koosxssxsSOk.....|...koorssssrSOk.....|...koooooooooOk.....|....kooOooOoOk......|.....kkoOkOkk.......",
        "......kkkkk.........|....kk11222kk.......|...k1112222223k.....|..k111222333333k....|..k1122333kkkkkkk...|..k112233kwweeeek...|..k12223kwweeeeek...|..k12223kekkeekkk...|..k12223kekveekvk...|..k12223keeekeeek...|..k22233kkewewewk...|...k2333kkEkEkEk....|....kk33kkkkkkk.....",
        "......kkkkkkk.......|....kknnnnnnnkk.....|...knnwwnnnnnNNk....|..knnwnnnnnnnNNNk...|..knnnnnnnnnNNNNk...|..kkkkkyyykkyyykk...|..kNNkywbbyywbbYk...|..kNNkybbbyybbbYk...|..kNNkkyyykkyyykk...|..kNNkssssssssSk....|..kkNkoooosooooSk...|...kkkooookoooOk....|.....kkkSSSSkkk.....",
        "..k...k......k...k..|.kek.kek....kek.kek.|.keEkeek....keekEek.|..kkeeEk....kEeekk..|....kkeEkkkkEekk....|...kkllLllLllLkk....|..kLllLLlllLLllLk...|..knnkssssssssNk....|..knnksssxssxsNk....|..knnksssxssxsNk....|..knnnkssssssnNk....|..knnnnnnkknnnNk....|...knnnNnnnNnnk.....|....knnNnnNnnk......|.....kknnNnkk.......",
    ];
    /// <summary>Aussehen einer Spezialisierung: Kopf, Rumpf, etwas auf dem Rücken und eigene Farben (a/A = Akzent, b = Augen)</summary>
    sealed record Look(string Name, string Body, string Back, uint[] Cloth, uint[] Metal, uint[] Trim, uint[] Accent, uint Eye, uint[] Skin, string Head);
    /// <summary>Zwei Wege je Klasse, in der Reihenfolge der Klassen</summary>
    static readonly Look[] Looks =
    [
        new("Paladin", Armor, "Cape", [0xFFFFFFFF, 0xFFE6E2D0, 0xFFB8AE90, 0xFF7A7058], [0xFFFFF4C0, 0xFFF2C450, 0xFFB07A24], [0xFFFFF0A0, 0xFFE0A030], [0xFFFFFFFF, 0xFFC8C4DC], 0xFF7DE8FF, [], "..kk|.kwwk..kkkkkk|.kwwwkkhwwhhgkk|kwwwwkhwwhyhhhgk|kwewwkwwhhyhhhggk|.kwwwkwhhhyhhhhgk|.kkwewkhhhyhhhhgGk|..kkwkyyyyyyyyyYYk|...khhhhkkkkkkkkkk|...khhhhkbbkkbbkkk|...kghhhhkkyYkkkGk|...kgghhhggyYggGk|....kkgggggyYGGk"),
        new("Todesritter", Armor, "Rags", [0xFF5A4C78, 0xFF3A3054, 0xFF241E38, 0xFF14101F], [0xFF7C7898, 0xFF4A4664, 0xFF2A2840], [0xFF9CF0FF, 0xFF3E9CC8], [0xFF3C2A5C, 0xFF22183A], 0xFF7DF4FF, [], "..kk..........kk|.khek........kehk|.khek.kkkkkk.kehk|..khekgghggGkehk|..kkkghhgggGGkkk|...kghhggggGGGk|...kghgggggGGGGk|...kkkkkkkkkkkkkk|...kgGkbbkkkbbkkk|...kgGkkbbkbbkkGk|...kggGkkkGkkkGGk|...kgggGkGkGkGGk|....kkGGkGkGkGk"),
        new("Windläufer", Tunic, "Cape", [0xFFA8FFE4, 0xFF4CCCB4, 0xFF268C88, 0xFF165458], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE88A, 0xFFD8A040], [0xFFE8FFF4, 0xFF90D8C8], 0xFF7DE8FF, [], "kkk|kwwkk|.kwawkkkkkkkk|..kwaa1112223kk|...kk111222223k|..k1112222223333k|.kyyyyyyyyyyyyYYYkk|..kkkyykkkkkkkkk|..kyyYkssssssssk|..kyYkksxssxsssk|..kyYkssxssxsssk|..kyykkSssssssk|...kkk.kkSSSSk"),
        new("Schattenjäger", Rogue, "Rags", [0xFF6A5A8C, 0xFF453A66, 0xFF2C2446, 0xFF191428], [0xFF8088A8, 0xFF565C7C, 0xFF343850], [0xFFC890FF, 0xFF7A48C0], [0xFF7A48C0, 0xFF4A2880], 0xFFE890FF, [], "...kk......kk|..k12k....k23k|..k122kkkk223k|..k1112222233k|.k111222222333k|.k1122222233334k|.k112233kkkkkkkk|.k12223kkkkkkkkk|.k12223kkbbkkbbk|.k12223kkkbkkkbk|.k12223kaaaaaaAk|..k2333kkaaaAAk|...kk333kkkkkk"),
        new("Erzmagier", Robe, "Orbs", [0xFF6C9CFF, 0xFF3A5CE0, 0xFF2838A0, 0xFF1A2264], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE070, 0xFFD89830], [0xFF7DF0FF, 0xFF3890D8], 0xFF7DE8FF, [], "......kkk|.....k11kk|......kk12k|.......k112k|......k1y122k|.....k1yyy223k|....k11y22233k|....k1122y2233k|...kyky2kyk2kyYk|...kyyyyyayyyYYk|.kkkkkkkkkkkkkkkkk|k1111122222222333k|.kkkkSssssssSkkkkk|...kwsxsssxssk|...kwwxsssxswk|...kwwwwsswwwk|....kwwwwwwwek|....kwwwwwwwek|.....kkewwwek"),
        new("Chronomant", Robe, "Clock", [0xFF58D8C8, 0xFF2A9C98, 0xFF1C6470, 0xFF103C4C], [0xFFF0C080, 0xFFB07838, 0xFF6A4420], [0xFFFFD070, 0xFFB87830], [0xFFFFF0C8, 0xFFD8B880], 0xFF7DFFF0, [], "......kkkkkk|....kk112222kk|...k1111222223k|..k111122222233k|..k1yyyyyyyyyYYk|..k1122kkakkkkkkk|..k122kksssssssk|..k122ksxssyyyk|..k122ksxssybyk|..k122kSsssyyyk|..k223kkwwwwwwk|...k22kkewwwek|....kkk.kkkkk"),
        new("Seraph", Robe, "Wings", [0xFFFFFFFF, 0xFFF0ECFF, 0xFFC4BCE0, 0xFF8C84B0], [0xFFFFF4C0, 0xFFF2C450, 0xFFB07A24], [0xFFFFE070, 0xFFF0A830], [0xFFFFFFFF, 0xFFC4D0F0], 0xFF7DE8FF, [], "......kkkkkk|....kk111111kk|...k1111111122k|..k111111111223k|..kyyyyyyayyyYYk|..k11kyyyyyyyykk|..k12kyysssyysk|..k12kyssssssssk|..k12kssxssxssk|..k12kssxssxssk|..k12kSssssssSk|...kk2kkSSSSkk"),
        new("Inquisitor", Robe, "Cape", [0xFF5C5468, 0xFF3C3648, 0xFF26222E, 0xFF16131C], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFD060, 0xFFC07820], [0xFFF04A40, 0xFF9C2030], 0xFFFF6A40, [], ".....kkkkkkk|....k1122223k|....k1122223k|....k1122233k|....kaayyaAAk|.kkkkkkkkkkkkkkkk|k1111222222223333k|.kkkkkkkkkkkkkkkk|...knnkssssssk|...knkkkkskkkkk|...knkssxssxssk|...kk2ssxssxssk|...k12kkssSSk2k|...k1122kkkk23k"),
        new("Phantom", Rogue, "Rags", [0xFF8070C0, 0xFF544890, 0xFF362E64, 0xFF201A40], [0xFFC8C0F0, 0xFF8880B8, 0xFF504A78], [0xFFD0A0FF, 0xFF8A58D0], [0xFFA060F0, 0xFF5830A0], 0xFFD8A0FF, [], "......kkkkkk|....kk112222kk|...k1112222233k|..k111222223333k|..k1122333333334k|..k112233kkkkkkkk|..k12223kwwwwwwwk|..k12223kwkkwwkkk|..k12223kwbkwwbkk|..k12223kwwwwwwek|..k22233kwakwwakk|...k2333kkwwwwek|....kk33kkkkkkk"),
        new("Duellant", Tunic, "Cape", [0xFFF05A60, 0xFFBC2C44, 0xFF801C38, 0xFF501028], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE070, 0xFFD89830], [0xFFD83848, 0xFF8C1C38], 0xFF7DE8FF, [], "..kkkk|.kwwwwkk|kwwekkwwkkkkkk|.kkk.kkw112223k|.....k11122223k|....kyyyyyyyyYYk|.kkkkkkkkkkkkkkkkk|k11111222222223333k|.kkkkkkkkkkkkkkkkk|...kNnkkkkkkkkkk|...kNnkkwkkkwkkk|...kNnkssssssssk|...kNNkssNNNNssk|....kkkkSSNSkk"),
        new("Bärenkrieger", Fur, "", [0xFFD07040, 0xFF9C4830, 0xFF6C2C24, 0xFF441A1C], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFD55A, 0xFFC98526], [0xFF9C6840, 0xFF64402C], 0xFFFFD55A, [], "...kkk......kkk|..kaaAk....kaaAk|..kaSAkkkkkkaSAk|..kkaaaaaaaaaAkk|..kaaaakaaakaaAk|..kaaaaaeeeaaAAk|..kaAaaeekkeeaAk|..kaAkwkwkwkwkAk|..kaAkssssssskAk|..kaAksxssxsSkAk|..kaAksxssxsSkAk|..kAAkrssssrSkAk|..kkAkooooooOkkk|....kkooOooOk|.....kkoOkkk"),
        new("Dämonenblut", Fur, "Flames", [0xFF8A2430, 0xFF641828, 0xFF40101C, 0xFF280A14], [0xFF58485C, 0xFF382C40, 0xFF201824], [0xFFFFE070, 0xFFFF9030], [0xFFFF9030, 0xFFD83020], 0xFFFFF07A, [0xFFE85048, 0xFFA82838], ".kk............kk|khhk..........khhk|khgk..kkkkkk..kghk|khggkkoooooOkkgghk|.khggkoyoooOkgghk|..kkkooooooOOkkk|...kkssssssssSk|...kssssssssSSk|...kskkssskkSSk|...ksbbkskbbSSk|...ksssssssSSSk|...kskwkkkkwkSk|....kksssssSkk|......kkkkkk"),
        new("Lich", Robe, "Rags", [0xFF58B8F0, 0xFF2C74C0, 0xFF1C4888, 0xFF102850], [0xFFD8F4FF, 0xFF88B8E0, 0xFF4870A0], [0xFFB8F8FF, 0xFF4CA8E8], [0xFF2C5CA0, 0xFF183468], 0xFF60F8FF, [], "..k....kk....k|.kyk..kyyk..kyk|.kyyk.kyyk.kyYk|.kyyykyyyykyyYk|.kyayyyayyyaYYk|.kkkkkkkkkkkkkkk|..k11kwwwwweeek|..k12kwwwweeeeek|..k12kekkwwkkeek|..k12kekbwwkbeek|..k12keeekkeeek|..k223kwewewek|...k23kkEkEkk|....kkk.kkkk"),
        new("Seuchendoktor", Robe, "Vials", [0xFF50585C, 0xFF343A40, 0xFF22262C, 0xFF14161C], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFA8E050, 0xFF5C9030], [0xFF8CE048, 0xFF4C8828], 0xFFA8FF50, [], "....kkkkkkkk|....k112222k|....k112223k|....k112223k|....kaaaaAAk|..kkkkkkkkkkkkk|.k1112222222333k|..kkkkkkkkkkkkk|...k1keeeeeekk|...k1kekkeeeeekk|...k1kkbbkeeeeeekk|...k2kkbbkeeEEeeeek|...k2keekkEEEkkkEEk|...k22kEEEkkk...kk|....kk2kkk"),
        new("Kriegsmaschine", Armor, "Cannon", [0xFFF07048, 0xFFC04030, 0xFF802828, 0xFF501820], [0xFFE8C890, 0xFFB88848, 0xFF704C2C], [0xFFFFE070, 0xFFD89830], [0xFFFF6040, 0xFFB02828], 0xFF60F0FF, [], "........kk|.......kaak|........kk|....kkkkkkkkkk|...khhhhhggggGk|..khhwwhhggggGGk|..khwhhhhggggGGk|..khhkkkkkkkkkkkk|..kggkbbbbbbbbbbk|..kggkbwbbbbbwbbk|..kggkkkkkkkkkkkk|..kGghGkGkGkGGGk|...kkGGkGkGkGGk|....kkkkkkkkkk"),
        new("Sprengmeister", Apron, "Dynamite", [0xFFFF7050, 0xFFD83830, 0xFF982028, 0xFF5C1420], [0xFFB0B8C8, 0xFF707890, 0xFF444C60], [0xFFFFE070, 0xFFD89830], [0xFFF04040, 0xFF981C28], 0xFFFFE860, [], "......kkkkkkk|....kk1122222kk|...k11122222233k|...k1122222223333k|..k11222222222233k|.kk1kkkkkkkkkkkkkk|k12kksskkkkskkkkk|k2k.kskbbbkkbbbk|.k..kskbwbkkbwbk|....ksSkkkGGkkkk|....kGGkhhhhhkGk|....kGGkhGhGhkGk|.....kkkkhhhkkk|.......kkkkk"),
        new("Baumhüter", Bark, "", [0xFFA8D858, 0xFF6C9C38, 0xFF446C28, 0xFF284418], [0xFFD5DEEC, 0xFF9FABC2, 0xFF66708C], [0xFFFFE070, 0xFFD89830], [0xFFA8F060, 0xFF5CA030], 0xFFFFF070, [0xFFC08850, 0xFF805030], ".....kkkkkkkk|...kkllllLllLkk|..klllrllllLllLk|.kllllllLlllllLLk|.klllLllllllrlLLk|kllLllllllLlllLLLk|kLlllLllLllllLLLLk|.kkLLLLkLLLLkLLkk|...knnnnnnnnnNNk|...knnkknnnkkNNk|...knnkbnnnkbNNk|...knnnnnNnnnNNk|...knNnkkkkknNNk|...knNnnnnnnNNNk|....kknNnNnNkk"),
        new("Mondwächter", Robe, "Moon", [0xFFA8B8FF, 0xFF6078D0, 0xFF3C4A98, 0xFF242C60], [0xFFF0F4FF, 0xFFB0B8E0, 0xFF6870A8], [0xFFF8F8FF, 0xFFA8B8F0], [0xFFF0F4FF, 0xFFA0B0F0], 0xFFB8D8FF, [], "...kk.......kk|..kyyk.....kyyk|..kyyyk...kyyYk|...kyyykkkyyYk|....kkyyyyYkk|....k111a2222k|...k1111222223k|..k11112222233k|..k112kkkkkkkkk|..k112kwwwsssswk|..k122kwsxssxswk|..k122kwsxssxswk|..k122kwSssssSk|..k22kwwkSSSkwk|...kk2kwk.kkkk"),
    ];
    /// <summary>Oberkante des Ausschnitts, der das Gesicht zeigt</summary>
    public static int FaceTop(int cls, int skin) { var l = Looks[cls * 2 + skin / 10 - 1]; int n = l.Head.Split('|').Length; return Math.Clamp(H - l.Body.Split('|').Length - n + 1 + Math.Max(0, n - 15), 0, H - 15); }
    public static string LookName(int cls, int path) => Looks[cls * 2 + path - 1].Name;
    static readonly Dictionary<string, (int X, int Y, string Grid)> Backs = new()
    {
        ["Cape"] = (-3, 0, "...kkkkk|..kaaaaA|..kaaaAA|.kaaaaAA|.kaaaAAA|kaaaaAAA|kaaaAAAA|kaaAAAAk|.kkkkkkk"), ["Rags"] = (-4, -1, "....kkkkk|...kaaaaA|..kaaaaAA|..kaaaAAA|.kaaaaAAA|.kaaaAAAA|kaakaAAAk|kakkaAkAk|.k..kk.kk"),
        ["Wings"] = (-8, -8, ".......kkk|.....kkaaak|...kkaaaaak|..kaaaaaaak|..kaaAaaaaAk|.kaaaaaAaaAk|kaaAaaaaaaAk|kaaaaaAaaAAk|.kkaaaaaaAAk|..kkaaAaAAk|....kkaaAAk|......kkAAk|........kkk"),
        ["Cannon"] = (-6, -7, ".kkkkkkk|kGhhggGGk|khkkkggGk|khkakggGk|khkkkggGk|kGhhggGGk|.kkkGGGkk|...kgGGk|...kgGGk|...kkkkk"), ["Dynamite"] = (-4, -4, ".y..o..y|.k..k..k|kakkakkaAk|kakkakkaAk|kakkakkaAk|kyyyyyyyYk|kakkakkaAk|kakkakkaAk|kakkakkaAk|.kk.kk.kkk"),
        ["Vials"] = (-3, 1, ".kkkkk|kNnnnNk|kbkakbk|kbkakbk|kakAkak|kNnnnNk|.kkkkk"),
    };
    static uint[] Rotate(uint[] src, int w, int h, double px, double py, double deg, int W2, int H2, double ox, double oy)
    {
        // achtfach geglättet vergrößern und erst dann drehen, damit die Kanten sauber bleiben
        var s = new Sprite { W = w, H = h, GW = w, Px = src }; for (int i = 0; i < 3; i++) s = Sprites.Epx(s); var o = new uint[W2 * H2]; double a = deg * Math.PI / 180, c = Math.Cos(a), n = Math.Sin(a);
        for (int y = 0; y < H2; y++) for (int x = 0; x < W2; x++) { double dx = x + .5 - ox, dy = y + .5 - oy; int u = (int)Math.Floor((px + dx * c - dy * n) * 8), v = (int)Math.Floor((py + dx * n + dy * c) * 8); if (u >= 0 && v >= 0 && u < s.W && v < s.H) o[y * W2 + x] = s.Px[v * s.W + u]; }
        return o;
    }
    static readonly double[] Swing = [45, 80, 15, -50, -70, -25], Cast = [15, 28, 0, -22, -26, -10]; static readonly int[] Lean = [-1, -1, 1, 2, 1, 0];
    /// <param name="frame">0-7 Atmen, 8-15 Laufen, 16-21 Angriff</param>
    /// <param name="mat">Material der getragenen Waffe</param>
    /// <param name="aura">Leuchtfarbe seltener Waffen oder 0</param>
    public static uint[] Draw(int cls, int frame, int skin, int mat, uint aura)
    {
        var o = new uint[W * H]; var look = skin >= 10 ? Looks[cls * 2 + skin / 10 - 1] : null; skin %= 10; bool plate = look != null ? look.Body == Armor : cls == 0; string[] head = (look?.Head ?? Heads[cls]).Split('|'), body = (look?.Body ?? Bodies[cls]).Split('|'); bool walk = frame is >= 8 and < 16, hit = frame >= 16, robe = body.Length == 11, caster = cls is 2 or 3 or 6 or 8; int q = hit ? frame - 16 : 0, step = walk ? frame - 8 : 0;
        int up = walk && step % 4 is 1 or 2 ? 1 : 0, sink = !walk && !hit && frame >= 4 ? 1 : 0, dx = hit ? Lean[q] : 0; var d = Dress[skin]; bool blink = frame == 7;
        uint Col(char c)
        {
            if (look != null) { if (c == 'a') return look.Accent[0]; if (c == 'A') return look.Accent[1]; if (c == 'b') return look.Eye; if (look.Skin.Length > 0) { if (c is 's' or 'n' || c == 'x' && blink) return look.Skin[0]; if (c is 'S' or 'N') return look.Skin[1]; } if (d.Length == 0) { if (c is >= '1' and <= '4') return look.Cloth[c - '1']; if (c == 'h') return look.Metal[0]; if (c == 'g') return look.Metal[1]; if (c == 'G') return look.Metal[2]; if (c == 'y') return look.Trim[0]; if (c == 'Y') return look.Trim[1]; } }
            if (c is >= '1' and <= '4') return d.Length > 0 ? d[c - '1'] : Cloth[cls][c - '1']; if (c == 'x' && blink) return Pal['S'];
            if (d.Length > 0) { if (c == 'h') return d[4]; if (c == 'g') return d[5]; if (c == 'G') return d[6]; if (c == 'y') return d[7]; if (c == 'Y') return d[8]; } return Pal[c];
        }
        void Rows(IReadOnlyList<string> r, int x0, int y0, int from, int to) { for (int y = from; y < to; y++) for (int x = 0; x < r[y].Length; x++) { char c = r[y][x]; int yy = y0 + y, xx = x0 + x; if (c != '.' && yy >= 0 && yy < H && xx >= 0 && xx < W) o[yy * W + xx] = Col(c); } }
        int split = body.Length - 3, top = H - body.Length; if (look != null) Behind(look, o, Col, frame, dx, up - sink, top, top - head.Length + 1 - up + sink);
        if (robe && walk)
        {   // der Saum schwingt, darunter treten abwechselnd die Füße hervor
            int sway(int n) => (int)Math.Round(Math.Sin(step * Math.PI / 4) * n * .7); Rows(body, Ox + sway(1), top - 1, split + 1, split + 2); Rows(body, Ox + sway(2), top - 1, split + 2, split + 3);
            foreach (int f in new[] { (step + 4) % 8, step }) if (Lift[f] == 0) { int fx = Ox + 7 + Stride[f] * 3 / 4; for (int x = 0; x < 6; x++) { o[(H - 1) * W + fx + x] = Pal['k']; o[(H - 2) * W + fx + x] = Pal[x is 0 or 5 ? 'k' : x < 3 ? 'n' : 'N']; } }
        }
        else if (robe) {
            for (int r = split; r < body.Length; r++) Rows(body, Ox, top, r, r + 1); }
        else if (walk || hit && q is >= 2 and < 5) {
            var leg = (plate ? PlateLeg : BootLeg).Split('|'); if (!plate) for (int x = 5; x < 15; x++) o[(H - 3) * W + Ox + x] = Pal['k'];
            foreach (int f in new[] { (step + 4) % 8, step }) { Rows(leg, Ox + 7 + Stride[f], H - 3 - Lift[f], 0, 3); if (f != step) for (int i = (H - 4) * W; i < o.Length; i++) if (o[i] != 0) o[i] = Sprites.Mix(o[i], Pal['k'], .35); }   // das hintere Bein liegt im Schatten
        }
        else Rows(body, Ox, top, split, body.Length);
        if (up > 0) Rows(body, Ox + dx, top, split - 1, split);   // beim Hochwippen bliebe sonst eine Zeile leer
        Rows(body, Ox + dx, top - up, 0, split); Rows(head, Ox + dx, top - head.Length + 1 - up + sink, 0, head.Length);
        // Waffe als eigene Ebene mit Kontur
        var (wp, ww, wh) = Sprites.WeaponGrid(cls, mat, aura); double hx = Ox + 17.5 + dx, hy = H - 7.5 - up + sink; uint[] l; if (cls == 1) l = Rotate(wp, ww, wh, 1, 5, 0, W, H, Ox + 14 + (hit ? q is 2 or 3 ? -2 : -1 : 0), H - 8 - up + sink); else l = Rotate(wp, ww, wh, 3, wh - 3, -(hit ? (caster ? Cast : Swing)[q] : 0), W, H, hx, hy);
        uint line = aura != 0 ? Sprites.Mix(aura, 0xFF17101F, .5) : Pal['k'];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; if (l[i] != 0) o[i] = l[i]; else if (x > 0 && l[i - 1] != 0 || x < W - 1 && l[i + 1] != 0 || y > 0 && l[i - W] != 0 || y < H - 1 && l[i + W] != 0) o[i] = line; }
        if (cls != 1) { uint a = plate ? Col('h') : Col('s'), b = plate ? Col('G') : Col('S'); int x = (int)hx - 1, y = (int)hy; if (x + 1 < W) { o[y * W + x] = a; o[y * W + x + 1] = a; o[(y + 1) * W + x] = b; o[(y + 1) * W + x + 1] = b; } }
        return o;
    }
    /// <summary>Was hinter der Figur liegt: Umhang, Flügel, Heiligenschein, Uhr, Mond, Kugeln, Flammen</summary>
    static void Behind(Look l, uint[] o, Func<char, uint> col, int frame, int dx, int up, int top, int head)
    {
        void P(int x, int y, uint c) { if (x >= 0 && y >= 0 && x < W && y < H) o[y * W + x] = c; }
        void G(string g, int x0, int y0, bool flip) { var r = g.Split('|'); int w = 0; foreach (var s in r) w = Math.Max(w, s.Length); for (int y = 0; y < r.Length; y++) for (int x = 0; x < r[y].Length; x++) if (r[y][x] != '.') P(flip ? x0 - x : x0 + x, y0 + y, col(r[y][x])); }
        int beat = frame % 8 is >= 2 and < 6 ? 1 : 0; uint k = Pal['k'];
        if (Backs.TryGetValue(l.Back, out var b)) { bool cloth = l.Back is "Cape" or "Rags"; int sway = cloth && frame is >= 8 ? -1 : 0; G(b.Grid, Ox + b.X + dx + sway, top + b.Y - up + (l.Back == "Wings" ? beat : 0), false); if (l.Back == "Wings") G(b.Grid, Ox + 24 + dx, top + b.Y - up + beat, true); }
        if (l.Back == "Wings") for (int x = -5; x <= 5; x++) { int y = Math.Abs(x) == 5 ? 0 : 1; P(Ox + 9 + dx + x, head - 3 - y, col('y')); P(Ox + 9 + dx + x, head - 3 + y, col('Y')); }
        if (l.Back is "Clock" or "Moon")
        {
            double cx = Ox + 7.5 + dx, cy = head + 6.5, rad = 10; for (int y = -11; y <= 11; y++) for (int x = -11; x <= 11; x++)
            {
                double r = Math.Sqrt(x * x + y * y); int px = (int)(cx + x), py = (int)(cy + y); if (l.Back == "Moon") { if (r < rad && Math.Sqrt((x - 5) * (x - 5) + (y + 1) * (y + 1)) > 9) P(px, py, r > rad - 1.1 ? k : r > rad - 3.2 ? col('Y') : col('y')); continue; }
                if (r < rad + .4) P(px, py, r > rad - .7 ? k : r > rad - 2.6 ? (x + y < 0 ? col('y') : col('Y')) : r > rad - 3.5 && (x == 0 || y == 0) ? k : col('A'));
            }
            if (l.Back == "Clock") { double an = frame % 8 * Math.PI / 4; for (int i = 1; i < 7; i++) P((int)(cx + Math.Sin(an) * i), (int)(cy - Math.Cos(an) * i), k); }
        }
        if (l.Back is "Orbs") for (int i = 0; i < 3; i++) { double an = (frame % 8 / 8.0 + i / 3.0) * Math.PI * 2; int x = (int)(Ox + 8 + dx + Math.Cos(an) * 11), y = (int)(head + 11 + Math.Sin(an) * 5); for (int u = -1; u < 3; u++) for (int v = -1; v < 3; v++) P(x + u, y + v, u is 0 or 1 && v is 0 or 1 ? u + v == 0 ? 0xFFFFFFFF : col('a') : (u is 0 or 1) || (v is 0 or 1) ? col('A') : 0u); }
        if (l.Back == "Flames") for (int i = 0; i < 9; i++) { int h = 5 + (i * 5 + frame * 3) % 6 - Math.Abs(i - 4) / 2, x = Ox + 1 + i * 2 + dx; for (int y = 0; y < h + 5; y++) { uint c = y > h + 1 ? col('A') : y > h - 3 ? col('a') : col('y'); P(x, top + 6 - y, c); if (y < h + 2) P(x + 1, top + 6 - y, c); } }
    }
}
