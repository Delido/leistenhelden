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
        new("Gruppe", "", 2, [0, 1, 18]), new("Abenteuer", "", 0, [2, 3, 14, 13, 8, 16]), new("Stärker werden", "", 3, [7, 11, 12, 6, 5]), new("Aufträge", "", 7, [4, 17, 9]), new("Optionen", "", 1, [10]), new("Lager", "", 0, [Camp]),
    ];
    /// <summary>Name und ein Satz je Seite, in der Reihenfolge von Panel.Tabs</summary>
    static readonly (string Name, string Hint)[] Pages =
    [
        ("Helden", "Wer kämpft, und wie? Wähle einen Helden aus der Reihe."), ("Ausrüstung", "Zieh ein Teil aus dem Beutel auf einen Platz, oder klick es an."), ("Weltkarte", "Wohin soll die Reise gehen?"), ("Dungeons", "Jeder Besuch kostet einen Schlüssel."),
        ("Ziele und Händler", "Hol dir Belohnungen ab und sieh nach, was der Händler dabeihat."), ("Ruhm", "Tausche Ruhm gegen Freischaltungen, die für immer bleiben."), ("Tiere", "Ein Tier begleitet euch und hilft der ganzen Gruppe."), ("Training", "Gib Gold aus und werde dauerhaft stärker."),
        ("Fokus", "Arbeite in Ruhe, deine Helden sind solange unterwegs."), ("Erfolge", "Jeder Erfolg gibt dauerhaft 1 % Angriff."), ("Optionen", "Stell das Spiel so ein, wie es dir passt."), ("Sterne", "Ein Himmel für alle Helden. Was hier leuchtet, bleibt für immer."),
        ("Schmiede", "Aus Material wird Ausrüstung, und einen Wert bestimmst du selbst."), ("Weltboss", "Ein Riese pro Tag. Gemeinsam bringt ihr ihn zu Fall."), ("Wochenprüfung", "Jede Woche eine neue Regel. Wer passt diesmal in die Gruppe?"), ("Heldenlager", ""), ("Kampfbericht", "Wer macht den Schaden, wer heilt, und wer steckt ein?"), ("Botengänge", "Helden von der Ersatzbank holen dir, was fehlt."), ("Edelsteine", "Derselbe Stein wirkt überall anders. Wo steckt er am besten?"),
    ];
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
    static readonly (string Name, int[] Pages)[] Quick = [("Helden", [0]), ("Beute", [1, 18]), ("Training", [7, 6, 5]), ("Sterne", [11]), ("Schmiede", [12]), ("Abenteuer", [2, 3, 14, 13, 8, 16]), ("Aufträge", [4, 17, 9]), ("Optionen", [10])];
    static string? LockTip(IEnumerable<int> pages) => Data.Features.Where(f => pages.Any(p => Tabs[p] == f.Tab)).OrderBy(f => f.Stage).FirstOrDefault() is { Tab: not null } lf ? $"Ab Stufe {Data.StageName(lf.Stage)}: {lf.Hint}" : null;
    void Shell()
    {
        int at = Ui.Of(_tab); _last[at] = _tab; bool camp = _tab == Ui.Camp; var bar = new DockPanel { LastChildFill = false, Margin = new Thickness(20, 16, 20, 0), VerticalAlignment = VerticalAlignment.Top };
        void Left(FrameworkElement e, double gap = 8) { e.Margin = new Thickness(e.Margin.Left, e.Margin.Top, gap, 0); DockPanel.SetDock(e, Dock.Left); bar.Children.Add(e); }
        if (camp) { Left(Px10("Heldenlager", 46, B(0xFFFFE27A), true), 22); var pw0 = Px10("Kampfkraft " + Fmt.N(Strength.Of(S)), 28, B(0xFFFFF2CC)); pw0.VerticalAlignment = VerticalAlignment.Center; pw0.ToolTip = "So stark ist eure Gruppe: Schaden und Zähigkeit zusammen. Auf der Karte steht, wie viel eine Stufe verlangt."; pw0.Background = Brushes.Transparent; Left(pw0); }
        else
        {
            var back = Btn("‹  Lager", () => ShowTab(Ui.Camp)); back.Height = 46; back.FontSize = 30; AutomationProperties.SetName(back, "Zurück ins Lager"); Left(back, 18); if (Ui.Cur.Pages.Length < 2) Left(Px10(Ui.Cur.Name, 36, B(0xFFFFE27A), true));
            else foreach (int p in Ui.Cur.Pages) { int k = p; bool op = Data.Open(S, Tabs[p]); var b = Btn(Ui.Name(p), () => ShowTab(k), _tab == p, op); bool tight = Ui.Cur.Pages.Length > 5; b.Height = 46; b.FontSize = tight ? 26 : 30; b.Padding = new Thickness(tight ? 8 : 13, 0, tight ? 8 : 13, 2); b.ToolTip = op ? Ui.Hint(p) : LockTip([p]); ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Seite: " + Ui.Name(p)); Left(Badge(b, _todo.Where(q => q.Page == p).Sum(q => q.N)), 7); }
        }
        var purse = H(); (Sprite s, double k)[] ic = [(Sprites.Misc("coin"), 4), (Sprites.Misc("dust"), 2), (Sprites.Small(StarBig, 0xFFFFE27A), 3), (Sprites.GemIcon(3), 2)]; string[] tip = ["Gold: für Training und Händler", "Staub: zum Würfeln und Veredeln", "Ruhm: für dauerhafte Freischaltungen", "Kerne aus Neustarts"];
        for (int i = 0; i < 4; i++) { if (i == 2 && !Data.Open(S, "Ruhm") || i == 3 && S.Kernels <= 0) { _purse[i] = new TextBlock(); continue; } var x = _purse[i] = Px10("", 26, B(0xFFFFE9B8)); x.VerticalAlignment = VerticalAlignment.Center; x.Margin = new Thickness(7, 0, 0, 2); var c = H(Pic(ic[i].s, ic[i].k), x); c.Margin = new Thickness(i > 0 ? 20 : 0, 0, 0, 0); c.ToolTip = tip[i]; c.Background = Brushes.Transparent; purse.Children.Add(c); }
        Money(); purse.Measure(new Size(900, 60)); int pw = (int)Math.Ceiling((purse.DesiredSize.Width + 40) / 4); purse.HorizontalAlignment = HorizontalAlignment.Center; var plank = Skin(new Border { Child = purse, Width = pw * 4, Height = 48 }, Scene.Plank(pw, 12));
        var close = Btn("✕", Hide); close.Width = close.Height = 48; close.Padding = new Thickness(0); close.HorizontalContentAlignment = HorizontalAlignment.Center; close.Margin = new Thickness(10, 0, 0, 0); AutomationProperties.SetName(close, "Schließen"); foreach (var e in new FrameworkElement[] { close, plank }) { DockPanel.SetDock(e, Dock.Right); bar.Children.Add(e); } _head.Content = bar;
        // Unten: mit einem Klick überall hin
        var row = H(); foreach (var (n, pages) in Quick)
        {
            bool on = pages.Contains(_tab), open = pages.Any(p => Data.Open(S, Tabs[p])); int first = pages.FirstOrDefault(p => Data.Open(S, Tabs[p]), pages[0]); if (_last[Ui.Of(pages[0])] is int l && pages.Contains(l) && l > 0 && Data.Open(S, Tabs[l])) first = l; var here = _todo.Where(q => q.N > 0 && pages.Contains(q.Page)).ToList();
            FrameworkElement pic = n switch { "Helden" => Bust(S.Party[0], S.Heroes[S.Party[0]].Look, 2), "Beute" => Pic(Sprites.Misc("chest"), 1.5), "Training" => Pic(Tree.StatIcon(Stat.Atk, 0xFFFF8A6A), 4), "Sterne" => Pic(Sprites.Small(StarBig, 0xFFFFE27A), 4), "Schmiede" => Pic(Sprites.Small(".222222.|22222222|11111111|...11...|...11...|..1111..|.111111.|........", 0xFFA8B4D0), 4), "Abenteuer" => Pic(Sprites.Misc("sign"), 2), "Aufträge" => Pic(Sprites.Misc("board"), 2), _ => Pic(Sprites.Misc("gear"), 3) };
            var b = Btn(pic, () => ShowTab(first), false, open); b.Width = 62; b.Height = 54; b.Padding = new Thickness(0); if (on) b.Background = Grad(0xFFFFE08A, 0xFFFFC94A, 0xFFC88428); else b.Background = B(0xFF2C1816); b.Margin = new Thickness(0, 0, 6, 0); AutomationProperties.SetName(b, n); b.ToolTip = !open ? LockTip(pages) : here.Count > 0 ? $"{n}. Hier wartet:\n" + string.Join("\n", here.Select(q => "•  " + q.Text)) : pages.Length > 1 ? $"{n}: {string.Join(", ", pages.Select(Ui.Name))}" : n; ToolTipService.SetShowOnDisabled(b, true); row.Children.Add(open ? Badge(b, here.Sum(q => q.N)) : b);
        }
        row.Margin = new Thickness(17, 9, 11, 9); _foot.Content = Skin(new Border { Child = row, Width = 572, Height = 72, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top }, Scene.Plank(143, 18));
    }
    void Money() { if (_purse[0] == null) return; _purse[0].Text = Fmt.N(S.Gold); _purse[1].Text = Fmt.N(S.Dust); _purse[2].Text = Fmt.N(S.Fame); _purse[3].Text = Fmt.N(S.Kernels); }

    /// <summary>Ein Wert mit farbigem Symbol</summary>
    static FrameworkElement StatBit(Stat st, uint col, string val, string name)
    {
var tx = V(T(val, 15, Txt, true), T(name, 12, Dim)); tx.Margin = new Thickness(9, 0, 0, 0); tx.VerticalAlignment = VerticalAlignment.Center;
        var p = H(new Border { Child = Pic(Tree.StatIcon(st, col), 3), Width = 38, Height = 38, Background = B(Sprites.Mix(Ui.Ink, col, .22)) }, tx); p.Margin = new Thickness(0, 0, 0, 7); return p;
    }
}
