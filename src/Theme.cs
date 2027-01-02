using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

/// <summary>Ein Bereich des Menüs mit eigener Landschaft. Pages = Nummern in Panel.Tabs</summary>
sealed record Area(string Name, string Hint, int Act, int[] Pages);

/// <summary>Farben des gerade gezeigten Bereichs</summary>
static class Ui
{
    /// <summary>Umschalt gedrückt? Die Tests setzen es fest, damit sie nicht die echte Tastatur mitlesen.</summary>
    public static bool? ShiftFixed; public static bool Shift => ShiftFixed ?? System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift);
    const uint Gold = 0xFFFFC94A;
    /// <summary>Nummer der Startseite in Panel.Tabs</summary>
    public const int Camp = 15;
    /// <summary>Hintergrund je Seite, gemalt in Scene</summary>
    static readonly string[] Places = ["podest", "zelt", "holz", "stein", "holz", "holz", "wiese", "wiese", "holz", "holz", "holz", "himmel", "stein", "stein", "stein", "lager", "holz", "holz", "stein"];
    public static string Place => Places[_page]; static int _page = Camp;
    /// <summary>Holz, Stein oder Nachthimmel: die Tafeln passen zum Ort. Bunt sind sonst nur Dinge, bei denen Farbe etwas bedeutet.</summary>
    static uint Base => Paper ? 0xFFEAD3A0 : Place switch { "stein" => 0xFF343240, "himmel" => 0xFF23224E, _ => 0xFF3C2A2E };
    /// <summary>Wird gerade auf Pergament geschrieben? Dann sind Schrift und Flächen umgekehrt: dunkle Tinte auf hellem Grund.</summary>
    public static bool Paper;
    /// <summary>Für die Dauer eines Blocks auf Pergament oder auf dunklem Grund arbeiten</summary>
    public readonly struct Mode : IDisposable { readonly bool _was, _tip; public Mode(bool paper, bool tip = false) { _was = Paper; _tip = Tip; Paper = paper; Tip = tip; } public void Dispose() { Paper = _was; Tip = _tip; } }
    public static readonly Area[] Areas =
    [
        new("Held", "", 2, [0, 1, 18]), new("Abenteuer", "", 0, [2, 3, 14, 13]), new("Stärker werden", "", 3, [7, 11, 12, 6, 5]), new("Aufträge", "", 7, [4, 17, 9]), new("Optionen", "", 1, [10, 8, 16]), new("Lager", "", 0, [Camp]),
    ];
    /// <summary>Name und ein Satz je Seite, in der Reihenfolge von Panel.Tabs</summary>
    static readonly (string Name, string Hint)[] Pages =
    [
        ("Held", "Klick auf ein Teil am Helden oder im Beutel."), ("Großer Beutel", "Zieh ein Teil aus dem Beutel auf einen Platz, oder klick es an."), ("Abenteuer", "Wohin soll die Reise gehen?"), ("Dungeons", "Jeder Besuch kostet einen Schlüssel."),
        ("Aufträge", "Hol dir Belohnungen ab und sieh nach, was der Händler dabeihat."), ("Ruhm", "Tausche Ruhm gegen Freischaltungen, die für immer bleiben."), ("Tiere", "Ein Tier begleitet euch und hilft der ganzen Gruppe."), ("Training", "Gib Gold aus und werde dauerhaft stärker."),
        ("Fokus", "Arbeite in Ruhe, deine Helden sind solange unterwegs."), ("Erfolge", "Jeder Erfolg gibt dauerhaft 1 % Angriff."), ("Optionen", "Stell das Spiel so ein, wie es dir passt."), ("Sterne", "Ein Himmel für alle Helden. Was hier leuchtet, bleibt für immer."),
        ("Schmiede", "Aus Material wird Ausrüstung, und einen Wert bestimmst du selbst."), ("Weltboss", "Ein Riese pro Tag. Gemeinsam bringt ihr ihn zu Fall."), ("Wochenprüfung", "Jede Woche eine neue Regel. Wer passt diesmal in die Gruppe?"), ("Heldenlager", ""), ("Kampfbericht", "Wer macht den Schaden, wer heilt, und wer steckt ein?"), ("Botengänge", "Helden von der Ersatzbank holen dir, was fehlt."), ("Edelsteine", "Derselbe Stein wirkt überall anders. Wo steckt er am besten?"),
    ];
    /// <summary>Wohin „zurück“ führt: Beutel und Edelsteine gehören zum Helden, Dungeons und Riesen liegen auf der Karte</summary>
    public static int Parent(int page) => page is 1 or 18 ? 0 : page is 3 or 13 or 14 ? 2 : Camp;
    public static string Name(int page) => Pages[page].Name; public static string Hint(int page) => Pages[page].Hint;
    public static void Show(int page) { _page = page; Cur = Areas[Of(page)] with { Name = Pages[page].Name, Hint = Pages[page].Hint }; }
    public static Area Cur = Areas[0]; public static int Of(int page) => Array.FindIndex(Areas, a => a.Pages.Contains(page));
    static uint M(uint c, double t) => Sprites.Mix(Base, c, t); static uint Brown(double t) => Sprites.Mix(Base, 0xFF6A4630, t);
    public const uint Ink = 0xFF17101F;
    public static uint Card => Base; public static uint Row => Paper ? Brown(.13) : M(Ink, .38); public static uint Deep => Paper ? Brown(.2) : M(Ink, .5); public static uint Pit => Paper ? Brown(.32) : M(Ink, .72); public static uint Edge => Paper ? Brown(.45) : M(0xFFFFFFFF, .14); public static uint Edge2 => Paper ? Brown(.6) : M(0xFFFFFFFF, .26);
    public static bool Tip; public static uint Accent => Paper ? 0xFFA8382E : Gold; public static uint Dim => Paper ? 0xFF6A4628 : M(0xFFFFEAD0, .72);
    /// <summary>Eine Farbe so aufhellen (oder auf Pergament abdunkeln), dass man sie als Schrift lesen kann</summary>
    public static uint Lit(uint c, double t = .35) => Paper ? Sprites.Mix(c, 0xFF2A1408, .5) : Sprites.Mix(c, 0xFFFFFFFF, t);
}

sealed partial class Panel
{
    static Brush Accent => B(Ui.Accent); static Brush Dim => B(Ui.Dim); static Brush Line => B(Ui.Edge2); static Brush OnLine => B(Ui.Accent); static Brush GoldText => B(Ui.Paper ? 0xFF5A2A18 : 0xFFFFDC84); static Brush Shine => B(Ui.Paper ? 0xFF94560E : 0xFFFFE27A);
    static Brush Txt => B(Ui.Paper ? 0xFF3A2418 : 0xFFF8F4EA); static Brush Good => B(Ui.Paper ? 0xFF3C7428 : 0xFF8CE868); static Brush Bad => B(Ui.Paper ? 0xFFB02A38 : 0xFFFF8088);
    static Brush OnFill => Grad(Sprites.Mix(Ui.Card, Ui.Accent, .5), Sprites.Mix(Ui.Card, Ui.Accent, .3));
    /// <summary>Pixelschrift Jersey 10 (SIL Open Font License, siehe schrift/OFL.txt). Sie läuft schmal, darum rechnet Pt übliche Größen um.</summary>
    static readonly FontFamily Head = new(new Uri("pack://application:,,,/"), "./schrift/#Jersey 10, Segoe UI"); static double Pt(double size) => Fit(size * 1.36);
    /// <summary>Nur Größen, in denen das Pixelraster der Schrift aufgeht</summary>
    static double Fit(double px) => px < 25.5 ? 20 : px < 36 ? 30 : 40;
    /// <summary>Zeile in Pixelschrift, auf Wunsch mit dunkler Kontur für Text über einem Bild</summary>
    static TextBlock Px10(string s, double size, Brush c, bool shade = false) { var t = new TextBlock { Text = s, FontFamily = Head, FontSize = Fit(size), Foreground = c }; if (shade) t.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 0, ShadowDepth = 3, Direction = 270, Opacity = 1, Color = C(Ui.Ink) }; return t; }
    /// <summary>Aktionen, die sich merken, ob sie auf Pergament schreiben</summary>
    sealed class Lives { readonly List<Action> _l = new(); public void Clear() => _l.Clear(); public void Add(Action a) { bool p = Ui.Paper; _l.Add(() => { using var _ = new Ui.Mode(p); a(); }); } public List<Action>.Enumerator GetEnumerator() => _l.GetEnumerator(); }

    /// <summary>Tafel: Holzbrett mit Nieten, auf Pergament ein Blatt. Metal färbt die Zierkante, Fill ist ein Bild statt der Füllung.</summary>
    sealed class Plate : Border
    {
        public Color? Metal; public Brush? Fill; public bool Paper = Ui.Paper, Pin; public int Spine; public double Unit; readonly uint _card = Ui.Card;
        public Plate() => RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 24 || h < 20) return; double u = Unit > 0 ? Unit : h < 150 ? 2 : 3; int a = (int)Math.Round(w / u), b = (int)Math.Round(h / u); uint m = Metal is { } q ? 0xFF000000 | (uint)q.R << 16 | (uint)q.G << 8 | q.B : 0;
            if (Fill != null) d.DrawRectangle(Fill, null, new Rect(2 * u, 2 * u, w - 4 * u, h - 4 * u)); d.DrawImage(Paper ? Scene.Sheet(a, b, Pin, (int)(Spine / u)) : Scene.Board(a, b, Fill != null ? 0 : _card, m), new Rect(0, 0, w, h));
        }
    }
    /// <summary>Bild als Hintergrund, ohne dass die Pixel verwischen</summary>
    static X Skin<X>(X e, BitmapSource s) where X : FrameworkElement { RenderOptions.SetBitmapScalingMode(e, BitmapScalingMode.NearestNeighbor); if (e is Border b) b.Background = Tex(s); else if (e is Control c) c.Background = Tex(s); return e; }
    static ImageBrush Tex(BitmapSource s) { var b = new ImageBrush(s) { Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(b, BitmapScalingMode.NearestNeighbor); return b; }
    static Image Big(BitmapSource s, double k) { var i = new Image { Source = s, Width = s.PixelWidth * k, Height = s.PixelHeight * k, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.NearestNeighbor); return i; }
    /// <summary>Kleines Holzschild mit Text. Set(true) macht es golden</summary>
    static (Border E, Action<bool> Set) Sign(string s, double size = 24)
    {
        var t = Px10(s, size, B(0xFFFFE9B8)); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; t.Measure(new Size(900, 90)); int w = (int)Math.Ceiling((t.DesiredSize.Width + 36) / 4); var b = new Border { Child = t, Width = w * 4, Height = 44 }; Skin(b, Scene.Plank(w, 11));
        return (b, on => { b.Background = Tex(Scene.Plank(w, 11, on)); t.Foreground = B(on ? 0xFF3A1E10 : 0xFFFFE9B8); });
    }

    // ---------- Rahmen: Schilder oben, Schnellzugriff unten, dahinter der Ort ----------
    readonly ContentControl _head = new() { Focusable = false, Height = 78 }, _foot = new() { Focusable = false, Height = 82 }; readonly TextBlock[] _purse = new TextBlock[4]; readonly Image _scene = new() { Stretch = Stretch.Fill }; readonly System.Windows.Controls.Canvas _field = new();
    readonly WriteableBitmap _wb = new(Scene.W, Scene.H, 96, 96, PixelFormats.Bgr32, null); readonly int[] _last = new int[6];   // zuletzt offene Seite je Bereich
    static readonly (string Name, int[] Pages)[] Quick = Ui.Areas.Take(5).Select(a => (a.Name, a.Pages)).ToArray();
    static string? LockTip(IEnumerable<int> pages) => Data.Features.Where(f => pages.Any(p => Tabs[p] == f.Tab)).OrderBy(f => f.Stage).FirstOrDefault() is { Tab: not null } lf ? $"Ab Stufe {Data.StageName(lf.Stage)}: {lf.Hint}" : null;
    void Shell()
    {
        int at = Ui.Of(_tab); _last[at] = _tab; bool camp = _tab == Ui.Camp; var bar = new DockPanel { LastChildFill = false, Margin = new Thickness(20, 16, 20, 0), VerticalAlignment = VerticalAlignment.Top };
        void Left(FrameworkElement e, double gap = 8) { e.Margin = new Thickness(e.Margin.Left, e.Margin.Top, gap, 0); DockPanel.SetDock(e, Dock.Left); bar.Children.Add(e); }
        if (camp) { Left(Px10("Heldenlager", 46, B(0xFFFFE27A), true), 22); var pw0 = Px10("Kampfkraft " + Fmt.N(Strength.Of(S)), 28, B(0xFFFFF2CC)); pw0.VerticalAlignment = VerticalAlignment.Center; pw0.ToolTip = "So stark ist eure Gruppe: Schaden und Zähigkeit zusammen. Auf der Karte steht, wie viel eine Stufe verlangt."; pw0.Background = Brushes.Transparent; Left(pw0); }
        else
        {
            int up = Ui.Parent(_tab); bool tabs = up == Ui.Camp && Ui.Cur.Pages.Length > 1 && _tab is not (0 or 2); var back = Btn("‹  " + (up == 0 ? "Held" : up == 2 ? "Karte" : "Lager"), () => ShowTab(up)); back.Height = 46; back.FontSize = 30; AutomationProperties.SetName(back, up == Ui.Camp ? "Zurück ins Lager" : "Zurück"); Left(back, 18); if (!tabs) Left(Px10(Ui.Cur.Name, 36, B(0xFFFFE27A), true), 12);
            else foreach (int p in Ui.Cur.Pages) { int k = p; bool op = Data.Open(S, Tabs[p]); var b = Btn(Ui.Name(p), () => ShowTab(k), _tab == p, op); b.Height = 46; b.FontSize = 30; b.Padding = new Thickness(13, 0, 13, 2); b.ToolTip = op ? Ui.Hint(p) : LockTip([p]); ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Seite: " + Ui.Name(p)); Left(Badge(b, _todo.Where(q => q.Page == p).Sum(q => q.N)), 7); }
            if (About(_tab) is { } help) Left(Help(help, 34));
        }
        var purse = H(); (Sprite s, double k)[] ic = [(Sprites.Misc("coin"), 4), (Sprites.Misc("dust"), 2), (Sprites.Small(StarBig, 0xFFFFE27A), 3), (Sprites.GemIcon(3), 2)]; string[] tip = ["Gold: für Training und Händler", "Staub: zum Würfeln und Veredeln", "Ruhm: für dauerhafte Freischaltungen", "Kerne aus Neustarts"];
        for (int i = 0; i < 4; i++) { if (i == 2 && !Data.Open(S, "Ruhm") || i == 3 && S.Kernels <= 0) { _purse[i] = new TextBlock(); continue; } var x = _purse[i] = Px10("", 26, B(0xFFFFE9B8)); x.VerticalAlignment = VerticalAlignment.Center; x.Margin = new Thickness(7, 0, 0, 2); var c = H(Pic(ic[i].s, ic[i].k), x); c.Margin = new Thickness(i > 0 ? 20 : 0, 0, 0, 0); c.ToolTip = tip[i]; c.Background = Brushes.Transparent; purse.Children.Add(c); }
        Money(); purse.Measure(new Size(900, 60)); int pw = (int)Math.Ceiling((purse.DesiredSize.Width + 40) / 4); purse.HorizontalAlignment = HorizontalAlignment.Center; var plank = Skin(new Border { Child = purse, Width = pw * 4, Height = 48 }, Scene.Plank(pw, 12));
        var close = Btn("✕", Hide); close.Width = close.Height = 48; close.Padding = new Thickness(0); close.HorizontalContentAlignment = HorizontalAlignment.Center; close.Margin = new Thickness(10, 0, 0, 0); AutomationProperties.SetName(close, "Schließen"); foreach (var e in new FrameworkElement[] { close, plank }) { DockPanel.SetDock(e, Dock.Right); bar.Children.Add(e); } _head.Content = bar;
        // Unten: mit einem Klick überall hin
        var row = H(); foreach (var (n, pages) in Quick)
        {
            bool on = pages.Contains(_tab), open = pages.Any(p => Data.Open(S, Tabs[p])), home = pages[0] is 0 or 2; int first = pages.FirstOrDefault(p => Data.Open(S, Tabs[p]), pages[0]); if (!home && _last[Ui.Of(pages[0])] is int l && pages.Contains(l) && Data.Open(S, Tabs[l])) first = l; var here = _todo.Where(q => q.N > 0 && pages.Contains(q.Page)).ToList();
            FrameworkElement pic = n switch { "Held" => Bust(S.Party[0], S.Heroes[S.Party[0]].Look, 2), "Stärker werden" => Pic(Tree.StatIcon(Stat.Atk, 0xFFFF8A6A), 4), "Abenteuer" => Pic(Sprites.Misc("sign"), 2), "Aufträge" => Pic(Sprites.Misc("board"), 2), _ => Pic(Sprites.Misc("gear"), 3) }; var cap = Px10(n, 26, B(on ? 0xFF3A1E10 : 0xFFFFE9B8)); cap.VerticalAlignment = VerticalAlignment.Center; cap.Margin = new Thickness(10, 0, 0, 2);
            var b = Btn(H(pic, cap), () => { Shut(); if (_tab == 0) { _sub = 6; _note = ""; } ShowTab(first); }, false, open); b.Height = 54; b.Padding = new Thickness(12, 0, 14, 0); b.Background = on ? Grad(0xFFFFE08A, 0xFFFFC94A, 0xFFC88428) : B(0xFF2C1816); b.Margin = new Thickness(0, 0, 8, 0); AutomationProperties.SetName(b, "Menü: " + n); b.ToolTip = !open ? LockTip(pages) : here.Count > 0 ? "Hier wartet:\n" + string.Join("\n", here.Select(q => "•  " + q.Text)) : pages.Length > 1 ? string.Join(", ", pages.Select(Ui.Name)) : null; ToolTipService.SetShowOnDisabled(b, true); row.Children.Add(open ? Badge(b, here.Sum(q => q.N)) : b);
        }
        row.Margin = new Thickness(17, 9, 9, 9); row.Measure(new Size(1400, 90)); int rw = (int)Math.Ceiling(row.DesiredSize.Width / 4); _foot.Content = Skin(new Border { Child = row, Width = rw * 4, Height = 72, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top }, Scene.Plank(rw, 18));
    }
    /// <summary>Ein kleines Fragezeichen. Wer es wissen will, fährt darüber, alle anderen müssen nichts lesen.</summary>
    static Border Help(string text, double size = 26) { var q = Px10("?", size > 30 ? 30 : 20, B(0xFF3A2418)); q.HorizontalAlignment = HorizontalAlignment.Center; q.VerticalAlignment = VerticalAlignment.Center; q.Margin = new Thickness(0, 0, 0, 2); var b = new Border { Width = size, Height = size, Background = B(0xFFE0B860), BorderBrush = B(Ui.Ink), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(size / 2), Child = q, ToolTip = text, VerticalAlignment = VerticalAlignment.Center, Cursor = System.Windows.Input.Cursors.Help }; ToolTipService.SetInitialShowDelay(b, 80); ToolTipService.SetShowDuration(b, 60000); AutomationProperties.SetName(b, "Erklärung"); return b; }
    /// <summary>Was eine Seite erklären müsste, steht hinter dem Fragezeichen neben ihrem Titel</summary>
    static string? About(int page) => page switch
    {
        0 => "Klick auf ein Teil am Helden oder im Beutel, um es zu vergleichen und anzulegen.\nDie Fassungen über dem Kopf sind für Edelsteine.\nEinen anderen Helden wählst du unten aus.",
        2 => "Klick auf ein Gebiet und dann rechts auf eine Stufe.\nOben liegen die besonderen Ziele: Weltboss, Dungeons und Wochenprüfung.",
        3 => $"Jeder Besuch kostet einen Schlüssel. Neue gibt es mit der Zeit, von Bossen und für Aufträge.\nIn Dungeons heilt ihr kaum. Schreine geben Segen für den ganzen Lauf, Quellen heilen, Fallen kosten Leben.\nAm Ende der letzten Etage wartet ein Boss. Je höher die Stufe, desto besser die Beute.\nZeit je Kampf: {Game.WaveSeconds:0} Sekunden, mit Boss {Game.BossLimit:0}.",
        4 => "Ziele zeigen, was es noch zu entdecken gibt. Ist eins geschafft, rückt das nächste nach.\nAufträge am Brett gehen nie aus, jeder fünfte bringt zusätzlich 1 Ruhm.",
        5 => "Ruhm bekommst du für erste Bosssiege, neue Dungeon-Stufen, Turmrekorde, Erfolge und Aufträge.\nFreischaltungen bleiben für immer, auch nach einem Systemneustart.",
        6 => "Haustiere findest du bei Bossen und Fokus-Expeditionen. Doppelte Funde erhöhen die Stufe.\nDein Begleiter stärkt die ganze Gruppe und öffnet liegen gebliebene Truhen.",
        7 => "Training kostet Gold und wirkt dauerhaft für alle Helden.", 9 => "Jeder Erfolg gibt dauerhaft 1 % Angriff.",
        8 => "Arbeite konzentriert, während deine Helden auf Expedition gehen. Der Countdown läuft in der Leiste mit.\nWer durchhält, bekommt garantierte Beute. Was dein PC gerade tut, wird nur lokal gelesen.",
        11 => "Sterne bekommst du für neue Stufen, Bosse, Erfolge und Turmetagen. Sie gelten für alle Helden.",
        12 => "Klick auf ein Teil, um es zu verbessern. Die Zahl ist seine Stufe. Ein Zeichen in der Ecke heißt, dass sofort etwas geht: Pfeil = auffrischen, Beutel = anlegen, Hammer = neu schmieden.\nFehlt Material? Klick darauf und tausche es ein.",
        13 => $"Der Riese ist so stark, wie es zu eurer Kampfkraft passt. Der Schaden bleibt den ganzen Tag, jeder Anlauf dauert höchstens {Titans.Seconds:0} Sekunden.\nJeder bekommt hier das höchste Level und leiht sich die beste Ausrüstung. Auch wer sonst auf der Bank sitzt, ist stark genug.",
        14 => "Jede Woche gilt eine neue Regel. Unterwegs fällt keine Beute, es zählt nur, wie weit ihr kommt.\nJeder bekommt das höchste Level der Gruppe und leiht sich die beste Ausrüstung. Auch von der Ersatzbank darf jeder mit.",
        16 => "Gezählt wird nur die Zeit im Kampf. Die Werte sind je Sekunde, der Balken zeigt den Anteil an der Gruppe.",
        17 => $"Wer auf der Ersatzbank sitzt, kann Material holen. Höchstens {Game.TripMax} zugleich, und es läuft weiter, wenn das Spiel aus ist.",
        18 => "Derselbe Stein wirkt je nach Platz anders: Ein Rubin gibt dem Helden Angriff, entzündet in der Waffe die Gegner und schützt in der Rüstung bei wenig Leben.",
        _ => null,
    };
    void Money() { if (_purse[0] == null) return; _purse[0].Text = Fmt.N(S.Gold); _purse[1].Text = Fmt.N(S.Dust); _purse[2].Text = Fmt.N(S.Fame); _purse[3].Text = Fmt.N(S.Kernels); }

    /// <summary>Ein Wert mit farbigem Symbol</summary>
    static FrameworkElement StatBit(Stat st, uint col, string val, string name)
    {
var tx = V(T(val, 15, Txt, true), T(name, 12, Dim)); tx.Margin = new Thickness(9, 0, 0, 0); tx.VerticalAlignment = VerticalAlignment.Center;
        var p = H(new Border { Child = Pic(Tree.StatIcon(st, col), 3), Width = 38, Height = 38, Background = B(Sprites.Mix(Ui.Ink, col, .22)) }, tx); p.Margin = new Thickness(0, 0, 0, 7); return p;
    }
}
