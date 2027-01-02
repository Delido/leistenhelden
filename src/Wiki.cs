using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

/// <summary>Schreibt das Wiki samt Bildern direkt aus den Spieldaten, damit keine Zahl veraltet. Aufruf: --wiki Projektordner</summary>
static unsafe class Wiki
{
    static string _dir = ""; static readonly StringBuilder B = new();
    static string N(double v) => v.ToString("0.##", Fmt.De);
    static string St(Stat s) => Data.Stats[(int)s].Name;
    static string Stage(int g) => Data.StageName(g).Replace(" Normal", "");
    static void L(string s = "") => B.Append(s).Append('\n');
    static void Page(string name) { File.WriteAllText(Path.Combine(_dir, "wiki", name + ".md"), B.ToString().TrimEnd() + "\n"); B.Clear(); }
    static string Img(string file, string alt, int w = 0) => w > 0 ? $"<img src=\"../bilder/wiki/{file}.png\" width=\"{w}\" alt=\"{alt}\">" : $"![{alt}](../bilder/wiki/{file}.png)";
    static void Table(string head, IEnumerable<string> rows) { L($"| {head} |"); L("|" + string.Concat(Enumerable.Repeat("---|", head.Split('|').Length))); foreach (var r in rows) L($"| {r} |"); L(); }

    /// <summary>Zeichnet auf eine leere, durchsichtige oder mit einer Landschaft gefüllte Fläche</summary>
    static void Paint(string file, int w, int h, uint[]? back, Action<Canvas> draw)
    {
        var px = back ?? new uint[w * h]; if (back != null) for (int i = 0; i < px.Length; i++) px[i] |= 0xFF000000; fixed (uint* p = px) draw(new Canvas((IntPtr)p, w, h));
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w, h, 96, 96, back == null ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, px, w * 4))); using var f = File.Create(Path.Combine(_dir, "bilder", "wiki", file + ".png")); e.Save(f);
    }
    /// <summary>Held ohne den breiten Rand, den nur Schläge brauchen</summary>
    static Sprite Figure(int cls, int frame, int skin, int mat) => Sprites.Cut(Sprites.Hero(cls, frame, skin, mat), 6, 0, Chibi.W - 12, Chibi.H);
    /// <summary>Held in voller Ausrüstung einer Seltenheit, so wie man ihn im Spiel sieht</summary>
    static Sprite Geared(int cls, int rarity)
    {
        var s = Save.New(); var h = s.Heroes[cls]; int mat = rarity switch { 0 => 0, 1 => 1, 2 => 3, 3 => 4, 4 or 5 => 6, 6 or 7 => 7, _ => 10 };
        for (int g = 0; g < 7; g++) h.Gear[g] = new Item { Slot = (Slot)g, Cls = cls, Shape = (g + 3 + cls) % Data.Shapes((Slot)g), Rarity = rarity, Mat = mat }; return Sprites.Cut(Wear.Hero(s, cls, 0), 6, 0, Chibi.W - 12, Chibi.H);
    }
    static void One(string file, Sprite s, int k) => Paint(file, s.W * k, s.H * k, null, c => c.Sprite(s, 0, 0, k));
    static void Row(string file, IEnumerable<Sprite> sprites, int k, int gap) { var l = sprites.ToList(); int h = l.Max(s => s.H) * k, x = 0; Paint(file, l.Sum(s => s.W * k + gap) - gap, h, null, c => { foreach (var s in l) { c.Sprite(s, x, h - s.H * k, k); x += s.W * k + gap; } }); }
    /// <summary>Unterste belegte Zeile, damit alle Figuren auf dem Boden stehen</summary>
    static int Foot(Sprite s, int k) { var t = new uint[s.W * k * s.H * k]; fixed (uint* p = t) new Canvas((IntPtr)p, s.W * k, s.H * k).Sprite(s, 0, 0, k); int i = Array.FindLastIndex(t, q => q >> 24 > 200); return i < 0 ? s.H * k : i / (s.W * k) + 1; }
    static void Stand(Canvas c, Sprite s, int cx, int ground, int k) => c.Sprite(s, cx - s.W * k / 2, ground - Foot(s, k), k);

    public static int Write(string dir)
    {
        _dir = dir; Directory.CreateDirectory(Path.Combine(dir, "wiki")); Directory.CreateDirectory(Path.Combine(dir, "bilder", "wiki"));
        Banner(); Home(); Heroes(); Worlds(); Giants(); Weekly(); Dungeons(); Gear(); Forge(); Friends(); Sky(); Fame(); Road(); return 0;
    }

    static void Banner()
    {
        const int W = 1280, H = 400, G = 352; Paint("../titel", W, H, Landscape.Vista(W, H, 2, null, 5, .12), c =>
        {
            c.Rect(0, 0, W, 190, 0xFF0A0814, .35); const string t = "LEISTENHELDEN"; const int mid = 470; int k = 16, x = mid - (Canvas.TextW(t, k) - k) / 2;
             for (int i = 1; i <= 3; i++) c.Text(t, x, 26 + i * 4, k, 0xFF5A2410); c.Text(t, x, 26, k, 0xFFFFD75E);
            const string u = "EIN RPG AUF DEINER TASKLEISTE"; c.Text(u, mid - (Canvas.TextW(u, 5) - 5) / 2 + 2, 132 + 2, 5, 0xFF0A0814); c.Text(u, mid - (Canvas.TextW(u, 5) - 5) / 2, 132, 5, 0xFFF2ECFF);
            int[] order = [3, 8, 6, 2, 7, 1, 4, 5, 0]; for (int i = 0; i < 9; i++) Stand(c, Geared(order[i], i switch { 1 or 6 => 6, 2 or 4 or 8 => 4, _ => 3 }), 70 + i * 88, G, 4);
            var d = Data.Acts[3].Boss; Stand(c, Sprites.Boss(d.Sprite, 8, .85, .48, 0), 1090, G, 5);
        });
    }

    static void Home()
    {
        L(Img("../titel", "Leistenhelden").Replace("bilder/wiki/../", "bilder/")); L();
        L("# Willkommen im Wiki"); L(); L("Leistenhelden ist ein Idle-RPG auf deiner Windows-Taskleiste. Hier steht, wer kämpft, was es zu finden gibt und wie alles zusammenhängt. **Achtung, Spoiler:** Die Seiten verraten auch Welten und Bosse, die du noch nicht gesehen hast."); L();
        Table("Seite | Worum es geht", [
            "[Erste Schritte](Erste-Schritte.md) | Starten, Menü, was zuerst zu tun ist", $"[Helden](Helden.md) | {Data.Classes.Length} Klassen, ihre Fähigkeiten, Skillbäume und Spezialisierungen", $"[Welten und Bosse](Welten-und-Bosse.md) | {Data.Acts.Length} Welten, {Data.MonsterTypes} Monsterarten, {Data.Acts.Length * 2} Bosse",
            "[Weltbosse](Weltbosse.md) | Jeden Wochentag ein anderer Riese", "[Wochenprüfung](Wochenpruefung.md) | Jede Woche eine andere Regel und deine eigene Gruppe", $"[Dungeons und Turm](Dungeons.md) | {Data.Dungeons.Length - 1} Dungeons und der Turm der Ewigkeit", "[Ausrüstung](Ausruestung.md) | Seltenheiten, Kräfte, Sets, Würfel", "[Schmiede](Schmiede.md) | Material und Schmiederang", "[Edelsteine und Tiere](Edelsteine-und-Tiere.md) | Fassungen und Begleiter",
            $"[Sternenkarte](Sternenkarte.md) | {Stars.Signs.Length} Sternbilder für die ganze Gruppe", "[Ruhm und Neustart](Ruhm-und-Neustart.md) | Dauerhafte Freischaltungen und Kerne", "[Unterwegs](Unterwegs.md) | Händler, Schreine, Kobolde, Fokus und System-Puls", "[Fragen und Antworten](Fragen-und-Antworten.md) | Updates, Spielstand, Probleme" ]); Page("Home");
        L("# Erste Schritte"); L(); L("1. [Leistenhelden.exe](https://github.com/Delido/leistenhelden/releases/latest/download/Leistenhelden.exe) in einen eigenen Ordner legen und starten."); L("2. Auf der Taskleiste erscheint eine kleine **Pille** mit Stufe und Gold. Ein Klick darauf öffnet dein Heldenlager, ein Rechtsklick zeigt Ausblenden und Beenden."); L("3. Deine ersten beiden Helden laufen von selbst los. Schau unter **Aufträge** nach den nächsten Zielen und hol dir dort die Belohnungen ab."); L(); L("## Das Heldenlager"); L(); L("![Das Heldenlager mit Schmiede, Truhe, Lagerfeuer und Sternwarte](../bilder/lager.png)"); L(); L("Das Lager ist dein Startbild. Klick auf einen Ort, um hinzugehen: Schmiede, Beute, Training, Sternwarte, Abenteuer oder Aufträge. Ein Klick auf einen Helden am Feuer öffnet seine Seite. Auf dem Zettel oben links steht, was du gerade tun kannst. Mit der Leiste unten wechselst du von überall direkt den Ort, und **Esc** bringt dich zurück ins Lager."); L();
        L("## Was die roten Zahlen bedeuten"); L(); L("Eine rote Zahl heißt: Hier kannst du gerade etwas tun. Es gibt sie für freie Punkte und für Belohnungen, die auf dich warten. Fahr mit der Maus über den Bereich, dann steht dort, was genau."); L();
        for (int i = 0; i < Status.All.Length; i++) One($"effekt-{i}", Sprites.Cond((Cond)i), 5);
        L("## Was die kleinen Symbole bedeuten"); L(); L("Über den Lebensbalken siehst du, was gerade auf eine Figur wirkt. Die Reihe mit der goldenen Linie über der Gruppe gilt für alle Helden. Kurz bevor ein Effekt endet, blinkt sein Symbol. Unter **Optionen → Effektsymbole** kannst du sie abschalten."); L();
        Table("Symbol | Name | Bedeutung", Status.All.Select((d, i) => $"{Img($"effekt-{i}", d.Name, 28)} | **{d.Name}** | {char.ToUpper(d.Text[0]) + d.Text[1..]}"));
        L("## Was sich wann öffnet"); L(); Table("Ab Stufe | Bereich | Wozu", Data.Features.OrderBy(f => f.Stage).Select(f => $"{Stage(f.Stage)} | **{f.Tab}** | {f.Hint}"));
        L("## Wie groß ist die Gruppe?"); L(); int was = 0; Table("Ab Stufe | Helden in der Gruppe", Enumerable.Range(0, 80).Where(g => { bool n = Data.PartySlots(g) != was; was = Data.PartySlots(g); return n; }).Select(g => $"{Stage(g)} | {Data.PartySlots(g)}").ToList());
        L("Unter **Helden** siehst du unten, wer auf dem Feld steht, und daneben die Ersatzbank. Klick dort auf **Einsetzen** und dann auf den Helden, der Platz machen soll."); L(); L($"Erfahrung bekommt nur, wer auf dem Feld steht. Liegt dort jemand mindestens {Game.Behind} Level hinter dem Stärksten, lernt er {Game.CatchUp}-mal so schnell. Neue Helden kommen knapp hinter dem Schwächsten der Gruppe an."); L();
        L("## Wenn du nicht da bist"); L(); L("Ist das Spiel aus, sammelt die Gruppe trotzdem weiter: ein Viertel so viel Gold und Erfahrung wie zuletzt, bis zu 12 Stunden lang und höchstens 2 Level je Held. Die Freischaltung „Nachtwache“ macht daraus 24 Stunden. Wenn du wiederkommst, zeigt dir eine Karte über der Leiste, was dabei herausgekommen ist."); Page("Erste-Schritte");
        L("**[Startseite](Home.md)**"); L(); foreach (var (n, f) in new[] { ("Erste Schritte", "Erste-Schritte"), ("Helden", "Helden"), ("Welten und Bosse", "Welten-und-Bosse"), ("Weltbosse", "Weltbosse"), ("Wochenprüfung", "Wochenpruefung"), ("Dungeons und Turm", "Dungeons"), ("Ausrüstung", "Ausruestung"), ("Schmiede", "Schmiede"), ("Edelsteine und Tiere", "Edelsteine-und-Tiere"), ("Sternenkarte", "Sternenkarte"), ("Ruhm und Neustart", "Ruhm-und-Neustart"), ("Unterwegs", "Unterwegs"), ("Fragen und Antworten", "Fragen-und-Antworten") }) L($"- [{n}]({f}.md)"); L(); L("[Spiel herunterladen](https://github.com/Delido/leistenhelden/releases/latest)"); Page("_Sidebar");
        L($"Die Tabellen kommen direkt aus Leistenhelden {Updater.Mine}. [Fehler gefunden?](https://github.com/Delido/leistenhelden/issues)"); Page("_Footer");
        L("# Fragen und Antworten"); L(); void Q(string q, string a) { L($"### {q}"); L(); L(a); L(); }
        Q("Windows warnt beim ersten Start. Ist das normal?", "Ja. Die Datei ist nicht signiert, deshalb kennt Windows sie nicht. Lade sie nur von der [Projektseite](https://github.com/Delido/leistenhelden/releases/latest). Neben jeder Datei zeigt GitHub dort ihre SHA-256-Prüfsumme zum Vergleichen. Wer mag, baut das Spiel aus dem Quelltext selbst.");
        Q("Wie funktionieren Updates?", "Beim Start und alle zwölf Stunden fragt das Spiel bei GitHub nach einer neuen Version. Gibt es eine, steht das auf der Leiste und unter **Optionen**. Erst ein Klick auf **Installieren** lädt sie. Vor dem Tausch prüft das Spiel die Prüfsumme, startet die neue Version zur Probe und sichert den Spielstand. In den Optionen lässt sich die Suche abschalten.");
        Q("Meine Gruppe hat mit vollem Leben verloren. Warum?", $"Die Zeit war um. Ein Kampf darf {N(Game.WaveSeconds)} Sekunden dauern, mit Boss {N(Game.BossLimit)}. Mehr Angriff hilft: bessere Waffen, Training, Skillpunkte. In Dungeons hilft auch eine niedrigere Stufe.");
        Q("Wo liegt mein Spielstand?", "In `%APPDATA%\\Leistenhelden`. `save.json` ist der Spielstand, `save.json.bak` die letzte Kopie. Dateien mit `vor-update-` und `vor-neuanfang-` sind Sicherungen.");
        Q("Wie nehme ich den Spielstand auf einen anderen PC mit?", "Spiel auf beiden PCs beenden, dann `save.json` in denselben Ordner auf dem neuen PC kopieren.");
        Q("Ich will von vorn anfangen.", "**Optionen → Neu anfangen.** Der alte Stand wird gesichert, und du kannst ihn an derselben Stelle zurückholen.");
        Q("Das Spiel ist verschwunden!", "Bei Vollbildprogrammen blendet es sich aus und läuft weiter. Sonst: Rechtsklick auf das Symbol im Infobereich und **Spiel anzeigen** anhaken.");
        Q("Welche Daten verlassen meinen PC?", "Nur die Updatesuche geht ins Internet, und zwar zu GitHub. Übertragen wird die Versionsnummer, und wie bei jedem Aufruf sieht GitHub deine IP-Adresse. Auslastung und Abwesenheit für den System-Puls liest das Spiel nur auf deinem PC.");
        Q("Wie werde ich es wieder los?", "**Optionen → Mit Windows starten → Aus**, Spiel beenden, dann die exe und den Ordner `%APPDATA%\\Leistenhelden` löschen."); Page("Fragen-und-Antworten");
    }

    static string Skill(SkillDef s) => s.Kind switch
    {
        Kind.Passive => $"+{N(s.Power)} % {St(s.Stat)} je Punkt", Kind.Heal => $"{N(s.Power * 100)} % Leben", Kind.BuffDef => $"−{N(s.Power * 100)} % Schaden, {N(s.Extra)} s", Kind.BuffAtk or Kind.BuffSpeed => $"+{N(s.Power * 100)} %, {N(s.Extra)} s", _ => $"{N(s.Power * 100)} % Angriff"
    };
    static void Heroes()
    {
        Row("helden", Enumerable.Range(0, 9).Select(i => Geared(i, 3)), 4, 2); Row("aufstieg", new[] { Figure(0, 0, 0, 0) }.Concat(new[] { 0, 2, 3, 4, 6, 9 }.Select(q => Geared(0, q))), 4, 2);
        L("# Helden"); L(); L(Img("helden", "Alle neun Klassen")); L(); L("Jedes Level gibt einen Punkt für die vier Fähigkeiten und einen für den Skillbaum. Den ersten Fähigkeitspunkt hat jeder Held von Anfang an verteilt."); L(); L("Jede Klasse kämpft auf ihre eigene Art, und jede Fähigkeit hat eine eigene Bewegung. Was ein Held trägt, siehst du an seiner Figur. Beides gilt auf der Leiste und im Menü."); L(); L(Img("aufstieg", "Der Ritter mit immer besserer Ausrüstung")); L();
        Table("Klasse | Rolle | Dabei ab", Data.Classes.Select(c => $"[{c.Name}](#{c.Name.ToLowerInvariant()}) | {c.Role} | {(c.UnlockStage == 0 ? "Beginn" : "Stufe " + Stage(c.UnlockStage))}"));
        L("## So funktioniert der Skillbaum"); L(); L($"Jeder Held hat drei Pfade, je einen für seine drei aktiven Fähigkeiten. Jeder Pfad hat {Tree.PerPath} Knoten. Kleine Knoten haben {Tree.Ranks} Ränge, große verändern die Fähigkeit. Zweimal je Pfad entscheidest du dich zwischen zwei Knoten. Ganz oben wartet ein Knoten ohne Ende."); L();
        L("## Spezialisierungen"); L(); L($"Ab **Level {Ways.From}** wählt jeder Held einen von zwei Wegen. Er bekommt ein neues Aussehen, feste Werte und eine Superfähigkeit, die sich im Kampf auflädt. Sie wird alle 25 Level um 15 % stärker."); L(); L($"Ist sie voll, löst sie von selbst aus. Ab {Game.UltReady:0} % kannst du den Helden auf der Leiste auch anklicken: Dann kommt sie sofort, aber mit entsprechend weniger Kraft. Unter **Optionen → Superfähigkeiten** stellst du ein, ob sie auf dich warten soll."); L(); L("Wer in deiner Gruppe den Schaden macht, wer heilt und wer einsteckt, zeigt **Optionen → Kampfbericht**. Hängt ihr an einer Stufe fest, steht dort auch, was jetzt am meisten hilft."); L();
        L("## Verbindungen"); L(); L("Jeder Held hat zwei Partner. Stehen beide auf dem Feld, haben sie zusammen einen zusätzlichen Vorteil. Fällt einer von ihnen, setzt die Wirkung aus. Eine Ausnahme ist die Totenwache: Sie greift gerade dann, wenn der Ritter fällt."); L();
        foreach (var (y, i) in Bonds.All.Select((y, i) => (y, i))) Row($"bund-{i}", [Figure(y.A, 0, 0, 3), Figure(y.B, 0, 0, 3)], 2, 4); Table("| Verbindung | Wer | Wirkung", Bonds.All.Select((y, i) => $"{Img($"bund-{i}", y.Name, 100)} | **{y.Name}** | {Data.Classes[y.A].Name} und {Data.Classes[y.B].Name} | {y.Desc}"));
        for (int c = 0; c < 9; c++)
        {
            var d = Data.Classes[c]; One($"held-{c}", Figure(c, 0, 0, 3), 5); for (int w = 1; w < 3; w++) One($"weg-{c}-{w}", Figure(c, 0, w * 10, 4), 3);
            L("---"); L(); L($"## {d.Name}"); L(); L(Img($"held-{c}", d.Name)); L(); L($"*{d.Role}*"); L();
            Table("Fähigkeit | Was sie tut | Wert zu Beginn | Wartezeit", d.Skills.Select(s => $"**{s.Name}** | {s.Desc} | {Skill(s)} | {(s.Cd > 0 ? N(s.Cd) + " s" : "immer aktiv")}"));
            Table("| Spezialisierung | Werte | Superfähigkeit", new[] { 1, 2 }.Select(w => { var y = Ways.Of(c, w); return $"{Img($"weg-{c}-{w}", Ways.Name(c, w), 81)} | **{Ways.Name(c, w)}**<br>{y.Motto} | {string.Join("<br>", y.Stats.Select(s => $"+{N(s.V)} % {St(s.S)}"))} | **{y.Ult}:** {y.Desc}"; }));
            L("<details><summary><b>Skillbaum anzeigen</b></summary>"); L();
            for (int p = 0; p < 3; p++)
            {
                L($"**{Tree.Paths[c][p].Name}** (für {d.Skills[p].Name})"); L(); string[] role = ["", "", "", "Schlüssel", "", "", "Entweder", "oder", "Meister", "", "", "Schlüssel", "", "", "Entweder", "oder", "Großmeister", "Ohne Ende"];
                Table("Knoten | Name | Wirkung", Enumerable.Range(0, Tree.PerPath).Where(n => role[n] != "").Select(n => { int k = p * Tree.PerPath + n; string t = Tree.Desc(c, k), pre = d.Skills[p].Name + ": "; return $"{role[n]} | {Tree.Name(c, k)} | {(t.StartsWith(pre) ? t[pre.Length..] : t)}"; }));
            }
            L("</details>"); L();
        }
        Page("Helden");
    }

    static void Worlds()
    {
        L("# Welten und Bosse"); L(); L($"Es gibt {Data.Acts.Length} Welten mit je {Data.StagesPerAct} Stufen. Auf Stufe 5 und 10 wartet jeweils ein Boss. Danach beginnt alles in der nächsten Schwierigkeit: {string.Join(", ", Data.Difficulties)}, und dann endlos weiter."); L();
        L("Jeder Boss tritt mit Gebrüll auf. Trefft ihr euch kurz darauf wieder, fällt der Auftritt kürzer aus. Jede Bossfähigkeit kündigt sich an. Wird der Boss dabei betäubt, bricht er ab."); L();
        for (int a = 0; a < 8; a++)
        {
            var act = Data.Acts[a]; Paint($"welt-{a + 1}", 1000, 230, Landscape.Vista(1000, 230, a, null, 7, .16), c => { for (int i = 0; i < 4; i++) { var m = act.Mobs[i * 3 + a % 3]; Stand(c, Sprites.Mob(m.Sprite, m.Hue, m.Sat, m.Light, 0), 75 + i * 118, 208, 3); } int x = 620; foreach (var m in new[] { act.MidBoss, act.Boss }) { Stand(c, Sprites.Boss(m.Sprite, m.Hue, m.Sat, m.Light, 0), x, 208, 3); x += 235; } });
            L($"## {a + 1}. {act.Name}"); L(); L(Img($"welt-{a + 1}", act.Name)); L(); L($"*{Data.Story[a]}*"); L(); L($"**Monster:** {string.Join(", ", act.Mobs.Select(m => m.Name))}"); L(); L($"**Material:** {Smithy.All[a].Name}"); L();
            Table("Boss | Stufe | Fähigkeiten", new[] { (act.MidBoss, 5), (act.Boss, 10) }.Select(b => $"**{b.Item1.Name}** | {a + 1}-{b.Item2} | {string.Join("<br>", BossMoves.Of(b.Item1.Sprite).Select(m => $"**{m.Name}:** {m.Desc}"))}"));
        }
        L("## Lauftempo"); L(); L("Je stärker eure Gruppe wird, desto schneller kommt sie voran. Erst geht sie, dann rennt sie, und irgendwann fliegt sie fast. Sie bleibt dabei ungefähr an ihrem Platz, und die Welt zieht an ihr vorbei. Wer schneller ist, legt in einer Stufe auch mehr Weg zurück: am Anfang gut einen Bildschirm, später fast zwei. Am Ende jeder Stufe steht rechts ein Portal, durch das es weitergeht. Truhen, die du liegen lässt, warten über der Pille auf deinen Klick. Gezählt wird immer vom Anfangstempo:"); L(); L("- **Level:** 1 % je Level, im Durchschnitt der Helden auf dem Feld, höchstens 150 %."); L("- **Ruhm:** Die Freischaltungen Wanderstiefel und Siebenmeilenstiefel bringen je 25 %."); L("- **Leichte Stufen:** Ab der doppelten empfohlenen Kampfkraft wird die Gruppe noch einmal schneller, bis zu 60 %. Das gilt nur auf der Weltkarte."); L(); L("## Kampfkraft und Hürden"); L(); L("Die **Kampfkraft** fasst Schaden und Zähigkeit deiner Gruppe in einer Zahl zusammen. Du siehst sie im Heldenlager. Auf der Weltkarte und bei den Dungeons steht, wie viel empfohlen wird: Grün reicht meistens, Gelb wird knapp, Rot ist noch zu schwach."); L(); L($"Ab Stufe {Stage(Game.Bend + 9)} ist jeder zehnte Boss eine **Hürde**. Er ist deutlich stärker als alles davor. Dort hängt jede Gruppe eine Weile fest und sammelt: bessere Ausrüstung, Training, Edelsteine und Level."); L(); Page("Welten-und-Bosse");
    }

    static void Giants()
    {
        string[] day = ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"];
        L("# Weltbosse"); L(); L("![Zwei Weltbosse](../bilder/weltboss.webp)"); L(); L($"Ab Stufe {Stage(Titans.From)} stampft jeden Tag ein anderer Riese über die Leiste. Du findest ihn unter **Abenteuer → Weltboss**."); L();
        L($"- **{Titans.Tries} Anläufe am Tag**, jeder dauert höchstens {N(Titans.Seconds)} Sekunden."); L("- **Dein Schaden bleibt** bis Mitternacht bestehen. Zwischen den Anläufen stärker zu werden lohnt sich also."); L("- **Beute bei 75, 50 und 25 %:** Material, 2 Bossherzen, 1 Schlüssel, Gold und Staub."); L("- **Beim Sieg** gibt es dazu die Trophäe, ein Teil von mindestens epischer Seltenheit, 3 Edelsteine und 3 Ruhm."); L();
        L("## Wer kommt wann?"); L(); for (int i = 0; i < 7; i++) { var t = Titans.All[i]; One($"riese-{i}", Sprites.Boss(t.Boss.Sprite, t.Boss.Hue, t.Boss.Sat, t.Boss.Light, 0), 3); One($"trophaee-{i}", Sprites.Small(t.Grid, t.Color), 6); }
        Table("Tag | Weltboss | Name | Trophäe | Wirkung je Stufe", new[] { 1, 2, 3, 4, 5, 6, 0 }.Select(i => { var t = Titans.All[i]; return $"**{day[i]}** | {Img($"riese-{i}", t.Place.Name, 170)} | {t.Place.Name} | {Img($"trophaee-{i}", t.Relic, 40)}<br>{t.Relic} | +{N(t.Per)} % {St(t.Stat)}"; }));
        L("## Stärken, Schwächen und die passende Gruppe"); L(); L("Jeder Weltboss ist so stark, wie es zur Kampfkraft deiner Gruppe passt. Du stellst für ihn eine eigene Gruppe auf. Jeder Held bekommt dafür das höchste Level und leiht sich die beste Ausrüstung, auch wer sonst auf der Bank sitzt. Passende Helden machen die ganze Gruppe stärker. Zu schaffen ist er auch ohne sie, es dauert nur länger."); L();
        Table("Weltboss | Stärke | Schwäche | Es helfen | Bonus je Held", new[] { 1, 2, 3, 4, 5, 6, 0 }.Select(i => $"**{Titans.All[i].Place.Name}** | {Titans.Quirks[i].Bane} | {Titans.Quirks[i].Boon} | {string.Join(", ", Titans.Quirks[i].Best.Select(c => Data.Classes[c].Name))} | +{N(Titans.Help[i] * 100)} %")); L("## Trophäen"); L();
        L("Trophäen gelten für alle Helden, bleiben für immer und steigen mit jedem weiteren Sieg um eine Stufe."); Page("Weltbosse");
    }

    static void Weekly()
    {
        L("# Wochenprüfung"); L(); L($"Ab Stufe {Stage(Trials.From)} wartet jede Woche eine Prüfung mit einer eigenen Regel. Du findest sie unter **Abenteuer → Wochenprüfung**. Montags kommt die nächste."); L();
        L("- **Eigene Gruppe:** Für die Prüfung stellst du eine Gruppe zusammen. Deine normale Gruppe bleibt, wie sie ist."); L("- **Alle sind gleich weit:** Jeder hat das Level deines stärksten Helden und leiht sich die beste Ausrüstung, die deine Helden tragen. Auch wer sonst auf der Bank sitzt, kann also mit."); L("- **So weit wie möglich:** Jede Etage hat drei Kämpfe und ist schwerer als die vorige. Auf jeder dritten wartet ein Boss."); L("- **Beliebig viele Versuche:** Du steigst jedes Mal kurz vor deinem Bestwert der Woche wieder ein. Fällt die Gruppe, ist nur dieser Versuch vorbei."); L("- **Unterwegs fällt nichts:** Gold und Erfahrung gibt es wie sonst, Beute nur für erreichte Etagen."); L();
        L("## Belohnungen"); L(); L("Jede gibt es einmal pro Woche. Wie viel Material du bekommst, hängt von deiner Stufe zu Beginn der Woche ab."); L(); string[] more = ["1 Schlüssel", "2 Bossherzen", "1 Siegel", "ein mindestens seltenes Teil", "1 Siegel und 3 Edelsteine"]; Table("Etage | Belohnung", Trials.Steps.Select((e, i) => $"{e} | {Trials.Fame[i]} Ruhm, Material, {more[i]}")); L($"Jedes **Siegel** gibt allen Helden dauerhaft {N(Trials.PerSeal)} % mehr Angriff und Leben."); L();
        L("## Die Regeln"); L(); Table("Prüfung | Regel | Tipp", Trials.All.Select(r => $"**{r.Name}** | {r.Desc} | {r.Tip}")); Page("Wochenpruefung");
    }

    static void Dungeons()
    {
        L("# Dungeons und Turm"); L(); L("Ein Dungeon kostet einen Schlüssel. Alle 30 Minuten bekommst du einen neuen, bis 10 Stück im Bund sind. Mit der Freischaltung „Schlüsselbund“ passen 20 hinein. Jeder geschaffte Dungeon öffnet seine nächste, schwerere Stufe."); L(); L($"**Zeitlimit:** Für jeden Kampf habt ihr {N(Game.WaveSeconds)} Sekunden, mit Boss {N(Game.BossLimit)}. Das gilt auch außerhalb der Dungeons. Die Uhr steht in der Spielpille, die letzten {N(Game.Hurry)} Sekunden groß über dem Kampf. Ist die Zeit um, zieht sich die Gruppe zurück, auch wenn alle noch gesund sind. Dann fehlt euch Schaden."); L();
        for (int i = 0; i < Data.Dungeons.Length; i++) { var d = Data.Dungeons[i]; Paint($"dungeon-{i}", 1000, 170, Landscape.Vista(1000, 170, d.Theme, d, 7, .16), _ => { }); L($"## {d.Name}"); L(); L(Img($"dungeon-{i}", d.Name)); L(); L(d.Desc); L(); L($"**Ab Stufe:** {Stage(d.Unlock)} · **Beute:** {d.Loot}"); L(); }
        Page("Dungeons");
    }

    static void Gear()
    {
        Row("ausruestung", new[] { 0, 1, 2, 9, 10, 11, 12, 13, 14 }.Select((i, k) => Sprites.Icon(i, 3 + k, 0, Math.Min(9, k + 1))), 3, 12); for (int r = 0; r < 10; r++) One($"selten-{r}", Sprites.Icon(0, r + 1, 0, r), 2);
        L("# Ausrüstung"); L(); L(Img("ausruestung", "Verschiedene Ausrüstung")); L(); L($"Jeder Held trägt sieben Teile: {string.Join(", ", Enum.GetValues<Slot>())}. Waffen passen nur zu ihrer Klasse, alles andere kann jeder tragen. Es gibt {Data.ItemCount} Grundgegenstände aus {Data.MaterialCount} Materialien."); L(); L("Auf der Seite eines Helden liegt rechts sein Beutel. Ganz oben steht, was ihn stärker macht. Ein Doppelklick oder Rechtsklick legt ein Teil an. Fährst du mit der Maus darüber, siehst du links das angelegte und rechts das neue Teil. **Alles verbessern** macht das für die ganze Gruppe: Es legt bessere Teile an, setzt Edelsteine ein und verteilt freie Punkte. Teile verschmelzen und zerlegen kannst du unter **Aufräumen**."); L();
        L("## Seltenheiten"); L(); Table("| Seltenheit | Grundwerte | Zusatzwerte höchstens", Enumerable.Range(0, 10).Select(r => $"{Img($"selten-{r}", Data.Rarities[r], 40)} | **{Data.Rarities[r]}** | ×{N(Data.RarityMul[r])} | {Data.MaxAffixes(r)}")); L($"Teile ab der Seltenheit **{Data.Rarities[4]}** können eine besondere Kraft tragen."); L(); L("Je weiter du kommst, desto Selteneres gibt es. Schmieden, Verschmelzen, Veredeln, kaufen oder als Belohnung bekommen kannst du eine Seltenheit meist etwas früher, als sie von Gegnern fällt."); L(); Table("Seltenheit | Herstellen ab Stufe | Fällt ab Stufe | Fassungen", Enumerable.Range(0, 10).Select(r => $"**{Data.Rarities[r]}** | {(Data.RarityMake[r] == 0 ? "Beginn" : Data.StageName(Data.RarityMake[r]))} | {(Data.RarityFrom[r] == 0 ? "Beginn" : Data.StageName(Data.RarityFrom[r]))} | {(Data.Sockets(r) == 0 ? "–" : Data.Sockets(r))}"));
        L("## Beutel"); L(); L("Der Beutel hat zu Beginn 60 Plätze. In den Skillbäumen bringt jeder erste und zweite Schlüsselknoten 3 weitere, jeder Meister- und Großmeisterknoten 5, zusammen höchstens 140. Ruhm schaltet noch einmal bis zu 150 frei. Ist der Beutel voll, wird das Schwächste zu Staub."); L();
        L("## Kräfte"); L(); Table("Kraft | Wirkung", Data.Powers.Select(p => $"**{p.Name}** | {p.Desc}")); L($"**Lebensraub** gibt einen Teil des Schadens als Leben zurück, höchstens {N(Game.LeechRate * 100)} % des Lebens je Sekunde."); L();
        L("## Sets"); L(); L("Set-Teile gibt es vor allem im Verlies der Archive. Die Wirkungen addieren sich."); L(); Table("Set | 2 Teile | 4 Teile | 6 Teile", Data.Sets.Select(s => $"**{s.Name}** | +{N(s.V2)} % {St(s.S2)} | +{N(s.V4)} % {St(s.S4)} | {Data.Powers[s.Power].Name}"));
        L("## Zerlegen, Verschmelzen, Würfeln"); L(); L("- **Zerlegen** macht aus einem Teil Staub. Ab „Selten“ kommt Schmiedematerial dazu."); L("- **Verschmelzen** macht aus mehreren Teilen gleicher Seltenheit ein neues der nächsten: " + string.Join(", ", Enumerable.Range(0, 6).Select(r => $"{Data.FuseNeed[r]} × {Data.Rarities[r]}")) + $", darüber immer {Data.FuseNeed[^1]}."); L("- **Würfel** (ab Stufe " + Stage(Data.Opens("Würfel")) + "): Zusatzwerte neu auswürfeln, einen Wert hinzufügen oder die Seltenheit erhöhen. Das kostet Staub, ab Legendär auch Bossherzen, und jeder neue Wurf am selben Teil kostet 25 % mehr als der vorige."); L("- **Sperren** schützt ein Teil vor alldem. Gesperrte Teile überstehen auch einen Systemneustart."); L();
        L("## Training"); L(); L("Mit Gold kaufst du dauerhafte Stufen für alle Helden. Ein Systemneustart setzt sie zurück."); L(); Table("Training | Wirkung", Data.Upgrades.Select(u => $"**{u.Name}** | {u.Desc}")); Page("Ausruestung");
    }

    static void Forge()
    {
        for (int m = 0; m < 9; m++) One($"material-{m}", Smithy.Pic(m), 6); L("# Schmiede"); L(); L("![Die Schmiede zeigt, wer was trägt und was du jetzt machen kannst](../bilder/schmiede.png)"); L(); L($"Ab Stufe {Stage(Data.Opens("Schmiede"))} schmiedest du unter **Stärker werden → Schmiede** eigene Teile. Oben siehst du deine ganze Gruppe mit allem, was sie trägt. Darunter steht unter **Das kannst du jetzt machen** alles, wofür Teile, Material und Gold schon reichen: für wen es ist, was es bringt und was es kostet."); L(); L("Klick auf ein Teil, und du siehst, was damit geht: etwas Besseres aus dem Beutel anlegen, auffrischen oder neu schmieden. Beim Schmieden sind Seltenheit und Wunschwert schon passend gewählt, du kannst beides ändern. Der Rest ist Glück. Der Wunschwert entscheidet, welches Material du brauchst."); L();
        L("## Material"); L(); Table("| Material | Woher | Für diese Wunschwerte", Enumerable.Range(0, 9).Select(m => { var s = Smithy.All[m]; return $"{Img($"material-{m}", s.Name, 40)} | **{s.Name}** | {(m == Smithy.Heart ? "Bosse und Weltbosse" : Data.Acts[m].Name)} | {(m == Smithy.Heart ? "seltenere Teile, siehe unten" : string.Join(", ", s.Gives.Select(St)))}"; }));
        L("## Kosten"); L(); L("Dazu kommt Gold, das mit deiner höchsten Stufe steigt."); L(); Table("Seltenheit | Ab Schmiederang | Material | Bossherzen", Enumerable.Range(1, 9).Select(r => $"**{Data.Rarities[r]}** | {Smithy.RankOf(r)} | {Smithy.Need(r)} | {(Smithy.HeartsFor(r) == 0 ? "–" : Smithy.HeartsFor(r))}"));
        L("Jedes geschmiedete Teil bringt Erfahrung für deinen Schmiederang."); L(); L("## Auffrischen"); L(); L("Ein altes Lieblingsteil hebst du damit näher an deine höchste Stufe. Seltenheit, Werte und Kraft bleiben genau so, wie sie sind. Es kostet halb so viel Material und Gold wie ein neues Teil."); L(); L($"Jedes Teil lässt sich insgesamt höchstens **{Smithy.Reach} Stufen** auffrischen. Danach ist es ausgereizt, und du brauchst ein neues."); L(); L("## Güte"); L(); L($"Nur Teile, die du selbst findest, haben Güte: bis zu {Tune.Fine:0} % mehr Grundwerte. Meist ist es wenig, selten sehr viel, und Bosse würfeln zweimal. Ab {Game.Superb} % steht ein Stern auf dem Teil. Geschmiedetes und Gekauftes hat keine Güte. Beim Veredeln und Auffrischen bleibt sie erhalten, beim Verschmelzen zählt der Durchschnitt."); L(); L("## Alles auf einmal"); L(); L("Der Knopf **Alles auf einmal** legt der ganzen Gruppe das Beste aus dem Beutel an und frischt veraltete Teile auf, solange das Material reicht. Preis und Zuwachs stehen vorher da. Gesperrte Teile bleiben, wo sie sind, und neu geschmiedet wird nichts."); L(); L("## Tauschen und holen lassen"); L(); L($"- **Tauschen:** Klick links auf ein Material, das dir fehlt. Der Schmied nimmt dafür {Game.TradeRate} Stück von etwas anderem. Bossherzen tauscht er nicht."); L($"- **Botengänge** (**Aufträge → Botengänge**): Bis zu {Game.TripMax} Helden von der Ersatzbank holen dir ein Material deiner Wahl, {string.Join(", ", Game.TripTimes.Select(t => t.Hours))} Stunden lang und auch dann, wenn das Spiel aus ist. Je höher ihr Level, desto mehr bringen sie mit. Solange sie weg sind, können sie nicht mitkämpfen."); Page("Schmiede");
    }

    static void Friends()
    {
        for (int i = 6; i < 13; i++) One($"stein-{i}", Sprites.GemIcon(i), 4); for (int i = 0; i < 6; i++) { One($"stein-{i}", Sprites.GemIcon(i), 4); var q = Data.Pets[i]; One($"tier-{i}", Sprites.Mob(q.Sprite, q.Hue, q.Sat, q.Light, 0), 4); }
        L("# Edelsteine und Tiere"); L(); L("## Edelsteine"); L(); L($"Ab Stufe {Stage(Data.Opens("Edelsteine"))} kannst du Edelsteine einsetzen. Die Fassungen eines Helden siehst du oben links auf seiner Seite: Klick auf eine, und die passenden Steine stehen zur Wahl. Über **Alle Steine ansehen und schleifen** kommst du in die **Edelsteintasche** mit dem ganzen Vorrat."); L();
        L($"- **Fassungen:** Jeder Held bekommt eine auf Level {string.Join(", ", Data.GemSlots)}. Ausrüstung hat eine ab **{Data.Rarities[2]}**, zwei ab **{Data.Rarities[4]}**, drei ab **{Data.Rarities[6]}**."); L("- **Jede Art einmal:** je Held und je Teil passt von jeder Art nur ein Stein."); L("- **Herausnehmen kostet nichts.** Beim Zerlegen oder Verschmelzen eines Teils kommen die Steine zurück in den Vorrat."); L($"- **Verschmelzen:** Drei gleiche ergeben einen der nächsten Stufe, höchstens bis Stufe {Data.MaxGem}. Eingesetzte Steine wachsen zuerst und bleiben dabei, wo sie sind."); L($"- **Tauschen:** {Game.TradeNeed} gleiche gegen einen derselben Stufe in einer anderen Art."); L("- **Wunschart:** In der Kristallhöhle ist jeder zweite Stein von der Art, die du auswählst."); L();
        L("## Der Platz entscheidet"); L(); L("Derselbe Stein wirkt je nach Platz anders. Die Werte gelten für Stufe 5, mit jeder Stufe steigen sie schneller."); L();
        Table("| Stein | Beim Helden | In der Waffe | Helm, Rüstung, Handschuhe, Stiefel | Ring, Amulett", Data.Gems.Select((g, i) => $"{Img($"stein-{i}", g.Name, 40)} | **{g.Name}** | {Jewel.Tell(i * 100 + 5, Nook.Hero)} | {Jewel.Tell(i * 100 + 5, Nook.Weapon)} | {Jewel.Tell(i * 100 + 5, Nook.Guard)} | {Jewel.Tell(i * 100 + 5, Nook.Jewel)}"));
        for (var f = Charm.Ember; f <= Charm.Thorns; f++) L($"- **{Jewel.What(f)}:** {Jewel.Help[(int)f]}"); L();
        L("## Schleifen"); L(); L($"Ab Stufe {Jewel.CutFrom} kannst du einen Stein schleifen. Er bekommt eine zweite, halb so starke Wirkung, und du wählst eine von beiden. Das kostet Staub und Bossherzen. Der Schliff bleibt, wenn der Stein wächst."); L(); Table("Stein | Erste Wahl | Zweite Wahl", Jewel.Cuts.Select((c, i) => $"**{Jewel.Name(i)}** | {c[0].Name}: {Jewel.What(c[0].What)} | {c[1].Name}: {Jewel.What(c[1].What)}"));
        L("## Steine der Weltbosse"); L(); L("Jeder [Weltboss](Weltbosse.md) hat einen eigenen Stein mit zwei vollen Wirkungen. Beim ersten Sieg bekommst du ihn sicher, danach jedes zweite Mal noch einmal: Dann steigt er um eine Stufe. Er passt nur zu einem Helden, und jeder Held trägt höchstens einen."); L();
        Table("| Stein | Weltboss | Auf Stufe 5", new[] { 1, 2, 3, 4, 5, 6, 0 }.Select(i => $"{Img($"stein-{6 + i}", Jewel.Name(6 + i), 40)} | **{Jewel.Name(6 + i)}** | {Titans.All[i].Place.Name} | {Jewel.Tell((6 + i) * 100 + 5, Nook.Hero)}"));
        L("## Tiere"); L(); L($"Haustiere findest du bei Bossen, bei Fokus-Expeditionen und im Gehege der Prozesse. Findest du eines noch einmal, steigt seine Stufe, höchstens bis {Data.MaxPetLevel}. Dein Begleiter stärkt die ganze Gruppe und öffnet liegen gebliebene Truhen."); L();
        Table($"| Tier | Wert | Stufe 1 | Stufe {Data.MaxPetLevel}", Data.Pets.Select((p, i) => $"{Img($"tier-{i}", p.Name, 90)} | **{p.Name}** | {St(p.Stat)} | +{N(Data.PetBonus(i, 1))} % | +{N(Data.PetBonus(i, Data.MaxPetLevel))} %")); Page("Edelsteine-und-Tiere");
    }

    static void Sky()
    {
        L("# Sternenkarte"); L(); L("![Die Sternenkarte](../bilder/sterne.png)"); L(); L($"Ab Stufe {Stage(Data.Opens("Sterne"))} verteilst du Sterne für alle Helden zugleich. Sie bleiben für immer, auch nach einem Neustart. Neue Sterne gibt es für jede neue Stufe, dazu für Erfolge und Etagen im Turm."); L();
        L($"Jedes Sternbild hat acht Sterne mit je {Stars.Ranks} Rängen. Sind alle voll, öffnet sich der neunte mit einer eigenen Wirkung. Die zweite Reihe öffnet sich nach {Stars.RowNeeds[1]} verteilten Sternen, die dritte nach {Stars.RowNeeds[2]}. Nach {Stars.PoleNeeds} leuchtet der Polarstern: +1 % Angriff und Leben je Stern, ohne Ende."); L();
        for (int r = 0; r < 3; r++) { L($"## Reihe {r + 1}"); L(); Table("Sternbild | Werte | Neunter Stern", Enumerable.Range(r * 4, 4).Select(i => { var s = Stars.Signs[i]; return $"**{s.Name}** | {string.Join(", ", Enumerable.Range(i * Stars.Per, 8).Select(Stars.StatOf).Distinct().Select(St))} | **{s.Power}:** {s.Desc}"; })); } Page("Sternenkarte");
    }

    static void Fame()
    {
        Row("aussehen", Enumerable.Range(1, 4).Select(k => Figure(k % 3, 0, k, 8)), 5, 14); L("# Ruhm und Neustart"); L(); L("## Ruhm"); L(); L("Ruhm bekommst du für erste Bosssiege, neue Dungeon-Stufen, Turmrekorde, Weltbosse, Erfolge und Aufträge. Was du damit kaufst, bleibt für immer."); L();
        Table("Freischaltung | Wirkung | Ruhm | Ab Stufe", Data.Unlocks.Select(u => $"**{u.Name}** | {u.Desc} | {u.Cost} | {Data.StageName(u.Stage).Replace(" Normal", "")}")); L(Img("aussehen", "Vier freischaltbare Aussehen")); L();
        L("## Systemneustart"); L(); L($"Ab Stufe {Stage(30)} kannst du von vorn beginnen und bekommst dafür Kerne. Jeder Kern gibt dauerhaft **+5 % Angriff und Leben** sowie **+3 % Gold**. Je weiter du warst, desto mehr Kerne."); L(); double Ker(int m) => Math.Floor(Math.Pow(m - 20, 1.35) / 4); Table("Höchste Stufe | Kerne", new[] { 30, 40, 50, 60, 80, 120, 160 }.Select(m => $"{Data.StageName(m)} | {N(Ker(m))}"));
        Table("Geht verloren | Bleibt", ["Stufen, Level und verteilte Punkte | Kerne, Ruhm und Freischaltungen", "Gold und Training | Staub, Material und Schmiederang", "Ausrüstung, die nicht gesperrt ist | Gesperrte Ausrüstung", "| Sterne, Trophäen, Edelsteine, Tiere", "| Erfolge und freigeschaltete Helden"]);
        L("Nicht verwechseln: **Optionen → Neu anfangen** setzt das ganze Spiel zurück. Der alte Stand wird dabei gesichert."); Page("Ruhm-und-Neustart");
    }

    static void Road()
    {
        Row("unterwegs", new[] { Sprites.Mob("haendler", 95, .5, .42, 0), Sprites.Mob("schrein", 275, .6, .5, 0), Sprites.Mob("schmied", 95, .5, .42, 0), Sprites.Mob("kobold", 95, .5, .42, 0) }, 4, 20);
        L("# Unterwegs"); L(); L(Img("unterwegs", "Händler, Schrein, Wanderschmied und Schatzkobold")); L(); L($"Ab Stufe {Stage(Game.EventStage)} trifft deine Gruppe alle paar Minuten jemanden am Weg."); L();
        Table("Begegnung | Was passiert", [$"**Händler** | Seine Waren findest du {N(Game.ShopTime / 60)} Minuten lang unter „Aufträge“.", $"**Verfluchter Schrein** | Klick ihn an: Bis zum Ende der Stufe haben Monster {N((Game.CurseHp - 1) * 100)} % mehr Leben und {N((Game.CurseAtk - 1) * 100)} % mehr Angriff, dafür gibt es doppelte Beute und am Ende einen Schatz.", "**Wanderschmied** | Er hebt ein getragenes Teil um eine Seltenheit.", "**Schatzkobold** | Er läuft mit der Beute davon. Ein Klick hält ihn kurz fest, dann muss die Gruppe ihn erwischen.", $"**Lagerfeuer** | Nur nachts: Die Gruppe rastet kurz, heilt sich voll und bekommt {N(Game.RestTime / 60)} Minuten lang {N((Game.RestXp - 1) * 100)} % mehr Erfahrung."]);
        L("## Truhen"); L(); L("Truhen bleiben auf der Leiste liegen. Von Hand geöffnet geben sie doppelt so viel Gold und Staub."); L();
        L("## Fokus-Expedition"); L(); L("Du arbeitest konzentriert, deine Helden gehen solange auf Expedition. Der Countdown läuft in der Leiste mit. Wer durchhält, bekommt sichere Beute."); L(); Table("Dauer | Beute", [$"15 Minuten | 2 Teile, eines mindestens {Data.Rarities[2]}", $"25 Minuten | 3 Teile, eines mindestens {Data.Rarities[3]}", $"50 Minuten | 4 Teile, eines mindestens {Data.Rarities[4]}"]); L(); L("Seltener als das, was du auf deiner Stufe herstellen kannst, wird es dabei nie.");
        L("## Feste"); L(); L("An manchen Tagen feiert die Leiste mit. Das Geschenk holst du unter **Aufträge** ab. Den Schmuck kannst du in den Optionen abschalten."); L(); Table("Fest | Wann | Auf der Leiste | Bonus", Feasts.All.Select(f => { var (a, b) = f.When(2026); return $"**{f.Name}** | {(f.Id == "ostern" ? "Karfreitag bis Ostermontag" : $"{a:d.M.} bis {b:d.M.}")} | {f.Look} | {f.Perk}"; })); L("- **Weihnachten:** Bis zum 23. Dezember öffnest du jeden Tag ein Türchen, ab dem 24. das große Geschenk."); L("- **Jahreswechsel:** An Silvester gibt es eine kleine Tüte, ab Neujahr die Neujahrstruhe."); L();
        L("## System-Puls"); L(); L("Dein PC beeinflusst das Spiel. Alles wird nur auf deinem PC gelesen."); L(); Table("Wann | Wirkung", ["CPU-Auslastung ab 60 % | Dungeons überhitzen: +50 % Gold und mehr Elitegegner", "3 Minuten ohne Eingabe | +25 % Erfahrung", "Zwischen 20 und 6 Uhr | +20 % Beuteglück"]); Page("Unterwegs");
    }

    /// <summary>Bewegte Szenen als rohe Bilder (RGB, 20 je Sekunde) für die Projektseite. Aufruf: --film Zielordner</summary>
    public static int Film(string dir, string? own = null)
    {
        Directory.CreateDirectory(dir); const int W = 1200, H = 230;
        void Shoot(Stream f, Game g, int frames, Func<int> from)
        {
            var r = new Renderer(g); int full = g.T.Width; var px = new uint[full * H]; var line = new byte[W * H * 3]; double t = 0; int cam = -1;
            for (int n = 0; n < frames; n++)
            {
                for (t += 1.5; t >= 1; t--) g.Tick(1 / 30.0); int want = Math.Clamp(from(), 0, full - W); cam = cam < 0 ? want : cam + (want - cam) / 8; fixed (uint* p = px) { var c = new Canvas((IntPtr)p, full, H); c.Clear(); r.Draw(c); }
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { uint d = px[y * full + x + cam], ia = 255 - (d >> 24); int o = (y * W + x) * 3; uint C(int sh, int bg) => Math.Min(255, (d >> sh & 255) + (uint)bg * ia / 255); line[o] = (byte)C(16, 24 + y / 9); line[o + 1] = (byte)C(8, 18 + y / 14); line[o + 2] = (byte)C(0, 44 + y / 6); }
                f.Write(line);
            }
        }
        if (own != null)   // 20 Sekunden aus einem echten Spielstand
        {
            using var f = File.Create(Path.Combine(dir, "eigen.rgb")); var g = new Game(Save.FromJson(File.ReadAllText(own))!, 5); g.S.Set.Sound = 0; g.S.EventIn = 9999; g.S.AutoDungeon = -1; g.T.H = new float[600]; Array.Fill(g.T.H, 24); g.T.Width = W; g.T.Scale = 2; g.StartStage(); for (int i = 0; i < 60; i++) g.Tick(1 / 30.0); double s0 = g.Scroll; int st = g.S.Stage; Shoot(f, g, 400, () => 0); Console.WriteLine($"Weg {g.Scroll - s0:0} Pixel, Tempo {g.Pace:0.00}, Stufe {st} bis {g.S.Stage}");
            using var f2 = File.Create(Path.Combine(dir, "tor.rgb")); g.GoTo(19); g.S.AutoAdvance = true; for (int i = 0; i < 9000 && g.Phase != Phase.Portal; i++) g.Tick(1 / 30.0); Shoot(f2, g, 130, () => 0); return 0;
        }
        using (var f = File.Create(Path.Combine(dir, "kampf.rgb")))
            foreach (var (act, party, pet) in new[] { (0, new[] { 0, 5, 2, 1 }, 0), (3, [0, 4, 7, 3], 2), (6, [8, 5, 6, 1], 5) })
            {
                var g = new Game(Save.New(), 21 + act); g.S.BestStage = 90; g.S.Party = [.. party]; g.S.Pets[pet] = 1; g.S.Pet = pet; g.S.Stage = g.S.MaxStage = act * 10 + 3; g.S.EventIn = 9999; g.T.HudY = 900; if (act > 0) { g.S.Owned.Add("march1"); g.S.Owned.Add("march2"); }
                foreach (var h in g.S.Heroes) { h.Level = act * 9 + 22; h.Skills = [9, 9, 9, 9]; h.Gear[0] = g.RollItem(act * 10 + 3, 1, 0, 3); h.Gear[0]!.Slot = Slot.Waffe; h.Gear[0]!.Cls = h.Cls; }
                void Hold() { foreach (var h in g.Heroes) { h.MaxHp = 1e6; h.Hp = 9e5; } }
                g.StartStage(); for (int k = 0; k < 2500 && !(g.Phase == Phase.Fight && g.PhaseT < .1 && g.Encounter > 1); k++) { g.Tick(1 / 30.0); Hold(); }
                double hit = g.Heroes.Sum(h => h.Atk * h.St.Speed); foreach (var m in g.Mobs) m.Hp = m.MaxHp = hit * 3.2; Shoot(f, g, 90, () => { Hold(); return (int)(g.Heroes.Max(h => h.X) * 3) - 560; });
            }
        foreach (bool fast in new[] { false, true })   // dieselbe Gruppe geht und rennt
            using (var f = File.Create(Path.Combine(dir, fast ? "rennen.rgb" : "gehen.rgb")))
            {
                var g = new Game(Save.New(), 9); g.S.BestStage = 90; g.S.Party = [0, 5, 2, 7, 1]; g.S.Stage = g.S.MaxStage = fast ? 23 : 1; g.S.EventIn = 9999; g.T.HudY = 900; if (fast) { g.S.Owned.Add("march1"); g.S.Owned.Add("march2"); foreach (var h in g.S.Heroes) h.Level = 88; }
                g.StartStage(); for (int i = 0; i < 20; i++) g.Tick(1 / 30.0); Shoot(f, g, 160, () => (int)(g.Heroes.Max(h => h.X) * 3) - 560);
            }
        using (var f = File.Create(Path.Combine(dir, "weltboss.rgb")))
            foreach (int k in new[] { 1, 2 })
            {
                var g = new Game(Save.New(), 40 + k) { Today = () => (1, k) }; g.S.BestStage = g.S.MaxStage = g.S.Stage = 45; g.S.Party = [0, 1, 2, 3]; foreach (var h in g.S.Heroes) { h.Level = 48; h.Skills = [12, 12, 12, 12]; }
                g.StartStage(); g.EnterWorld(); void Hold() { foreach (var h in g.Heroes) { h.MaxHp = 5e5; h.Hp = 4e5; } } for (int n = 0; n < 1500 && !(g.Giant is { } gi && g.Heroes.Any(h => Math.Abs(h.X - gi.X) < 90)); n++) { g.Tick(1 / 30.0); Hold(); } if (g.Giant is { } m) { m.MaxHp = 9e4; m.Hp = 6e4; }
                Shoot(f, g, 100, () => { Hold(); return (int)((g.Giant?.X ?? g.Heroes[0].X) * 3) - 720; });
            }
        return 0;
    }
}
