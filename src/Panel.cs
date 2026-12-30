using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Leistenhelden;

sealed partial class Panel : Window
{
    public static readonly string[] Tabs = ["Helden", "Ausrüstung", "Welt", "Dungeons", "Aufträge", "Ruhm", "Tiere", "Training", "Fokus", "Erfolge", "Optionen", "Sterne", "Schmiede", "Weltboss", "Prüfung"];
    readonly Host? _host; readonly Game G; Save S => G.S; int _tab, _hero, _sub, _sort, _itemTab, _filter = -1, _diff = -1, _rev = -1; Item? _sel; string _note = ""; bool _confirmRebirth, _confirmReset;
    readonly Plate _back; readonly ContentControl _body = new() { Focusable = false }; readonly List<Action> _live = new(); double _t; ScrollViewer? _scroll;
    public IntPtr Hwnd;
    static Brush B(uint c) { var b = new SolidColorBrush(C(c)); b.Freeze(); return b; }
    static Color C(uint c) => Color.FromArgb((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c);
    static readonly Brush Txt = B(0xFFF8F4EA), Good = B(0xFF8CE868), Bad = B(0xFFFF8088);

    const string Xaml = """
    <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
      <Style x:Key="star" TargetType="Button"><Setter Property="Cursor" Value="Hand"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button"><Border x:Name="o" Background="#01000000"><ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="o" Property="Background" Value="#50FFFFFF"/></Trigger><Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="o" Property="Background" Value="#50FFFFFF"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
      <Style x:Key="b" TargetType="ButtonBase">
        <Setter Property="Foreground" Value="#F8F4EA"/><Setter Property="BorderBrush" Value="Transparent"/><Setter Property="BorderThickness" Value="0"/>
        <Setter Property="Padding" Value="14,6"/><Setter Property="Cursor" Value="Hand"/><Setter Property="FontSize" Value="14"/><Setter Property="FocusVisualStyle" Value="{x:Null}"/>
        <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ButtonBase">
          <Grid><Rectangle Fill="#0C0A12" Margin="3,0"/><Rectangle Fill="#0C0A12" Margin="0,3"/>
            <Border x:Name="o" Margin="3" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}">
            <Grid><Border BorderBrush="#58FFFFFF" BorderThickness="2,2,0,0"/><Border x:Name="l" BorderBrush="#60000000" BorderThickness="0,0,2,4"/><Border x:Name="h" Opacity="0" Background="#28FFFFFF"/>
              <DockPanel x:Name="c" Margin="{TemplateBinding Padding}" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}">
                <Image x:Name="i" DockPanel.Dock="Left" Stretch="None" Margin="0,0,8,0" VerticalAlignment="Center" RenderOptions.BitmapScalingMode="NearestNeighbor" Source="{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}"/><ContentPresenter VerticalAlignment="Center"/></DockPanel></Grid></Border>
            <Border x:Name="g" Margin="1" BorderBrush="#FFF3C0" BorderThickness="2" Opacity="0" IsHitTestVisible="False"/></Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="Tag" Value="{x:Null}"><Setter TargetName="i" Property="Visibility" Value="Collapsed"/></Trigger>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="h" Property="Opacity" Value="1"/><Setter TargetName="g" Property="Opacity" Value=".75"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="h" Property="Opacity" Value=".6"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="l" Property="BorderThickness" Value="0,0,2,1"/><Setter TargetName="c" Property="RenderTransform"><Setter.Value><TranslateTransform Y="3"/></Setter.Value></Setter></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.42"/></Trigger>
          </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
      </Style>
      <Style TargetType="ToolTip"><Setter Property="BorderBrush" Value="#6A6480"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ToolTip"><Border Background="#17131F" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="2" Padding="11,7"><ContentPresenter><ContentPresenter.Resources><Style TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/><Setter Property="MaxWidth" Value="340"/></Style></ContentPresenter.Resources></ContentPresenter></Border></ControlTemplate></Setter.Value></Setter><Setter Property="Foreground" Value="#F8F4EA"/><Setter Property="FontSize" Value="14"/></Style>
      <Style TargetType="ScrollBar"><Setter Property="Width" Value="11"/><Setter Property="MinWidth" Value="11"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar">
        <Border Background="#80000000"><Track x:Name="PART_Track" IsDirectionReversed="True"><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb"><Border Background="#90FFFFFF" BorderBrush="#0C0A12" BorderThickness="2"/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Border>
      </ControlTemplate></Setter.Value></Setter></Style>
    </ResourceDictionary>
    """;
    static LinearGradientBrush Grad(params uint[] c) { var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; for (int i = 0; i < c.Length; i++) g.GradientStops.Add(new GradientStop(C(c[i]), i / (double)(c.Length - 1))); g.Freeze(); return g; }
    static BitmapSource Bmp(Sprite s, int k) { if (!Img.TryGetValue((s, k), out var b)) { b = BitmapSource.Create(s.W * k, s.H * k, 96, 96, PixelFormats.Bgra32, null, s.Hi(k)!, s.W * k * 4); b.Freeze(); Img[(s, k)] = b; } return b; }
    static readonly Dictionary<string, ImageBrush> Vistas = new();
    static ImageBrush Vista(int w, int h, int act, DungeonDef? dun, int seed, double ground = .2)
    {
        string key = $"{w}.{h}.{act}.{dun?.Name}.{seed}.{ground}"; if (Vistas.TryGetValue(key, out var v)) return v; int a = w / 3, c = h / 3; var px = Landscape.Vista(a, c, act, dun, seed, ground); for (int i = 0; i < px.Length; i++) { uint Q(int sh) => (uint)Math.Min(255, (int)((px[i] >> sh & 255) * 1.16 / 14 + .5 + ((i % a + i / a) % 2 == 0 ? .2 : -.2)) * 14) << sh; px[i] = Q(16) | Q(8) | Q(0); } var b = BitmapSource.Create(a, c, 96, 96, PixelFormats.Bgr32, null, px, a * 4); b.Freeze();
        v = new ImageBrush(b) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Bottom }; RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.NearestNeighbor); return Vistas[key] = v;
    }
    /// <summary>Figuren, die im Menü atmen; laufen über Live()</summary>
    readonly List<Action<int>> _anim = new(); double _animT; int _frame;
    Image HeroPic(int cls, int skin, int k, int cx, int cw, double opacity = 1)
    {
        var g = S.Heroes[cls].Gear[0]; uint aura = g is { Rarity: >= 3 } ? Data.RarityColor[g.Rarity] : 0; int mat = g?.Mat ?? 1; Sprite F(int f) => Sprites.Crop($"{cls}.{f}.{skin}.{mat}.{aura}.{cx}.{cw}", Sprites.Hero(cls, f, skin, mat, aura), cx, 2, cw, Chibi.H - 2);
        var i = Pic(F(0), k, opacity); int off = cls * 3; if (opacity == 1) _anim.Add(n => i.Source = Bmp(F((n + off) % 8), k)); return i;
    }
    static Image Bust(int cls, int skin, int k, double opacity = 1) => Pic(Sprites.Crop($"b{cls}.{skin}", Sprites.Hero(cls, 0, skin), Chibi.FaceX, Chibi.FaceTop(cls, skin), 17, 15), k, opacity);
    /// <summary>Aufsteigende Glut</summary>
    static System.Windows.Controls.Canvas Embers(double w, double h, uint col, int n)
    {
        var c = new System.Windows.Controls.Canvas { IsHitTestVisible = false, ClipToBounds = true }; var r = new Random(7);
        for (int i = 0; i < n; i++)
        {
            double z = 2 + r.Next(3), x = r.NextDouble() * w, y = h * (.35 + r.NextDouble() * .6); var e = new System.Windows.Shapes.Ellipse { Width = z * 3, Height = z * 3, Fill = new RadialGradientBrush(new GradientStopCollection { new(C(0xFFFFFFFF), 0), new(C(col), .3), new(C(col & 0xFFFFFF), 1) }), Opacity = .75 }; System.Windows.Controls.Canvas.SetLeft(e, x); System.Windows.Controls.Canvas.SetTop(e, y); c.Children.Add(e);
            var d = TimeSpan.FromSeconds(4 + r.NextDouble() * 5); var up = new System.Windows.Media.Animation.DoubleAnimation(y, y - h * .5, d) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever }; e.BeginAnimation(System.Windows.Controls.Canvas.TopProperty, up); e.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(.85, 0, d) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever });
        }
        return c;
    }

    public Panel(Host? host, Game? g = null)
    {
        _host = host; G = g ?? host!.G; Width = 1440; Height = 900; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; Background = B(Ui.Ink); Title = "Leistenhelden"; FontFamily = Body; FontSize = 14; Foreground = Txt; UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display); Resources = (ResourceDictionary)XamlReader.Parse(Xaml);
        _nav.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) Drag(); }; _head.Margin = new Thickness(12, 8, 14, 8);
        var root = new DockPanel { Margin = new Thickness(4) }; DockPanel.SetDock(_nav, Dock.Left); root.Children.Add(_nav); DockPanel.SetDock(_head, Dock.Top); root.Children.Add(_head); root.Children.Add(_body); var stack = new Grid(); stack.Children.Add(root); stack.Children.Add(_over); stack.Children.Add(_stage); stack.PreviewMouseDown += (_, _) => _stage.Skip(); _back = new Plate { Big = true, Child = stack }; Content = _back; TextElement.SetForeground(root, Txt); TextElement.SetFontFamily(root, FontFamily); root.Resources = Resources;
        IsVisibleChanged += (_, _) => { if (!IsVisible) { Seen(); EndDrag(); _stage.Stop(); } }; PreviewKeyDown += (_, e) => { if (e.Key != Key.Escape) return; if (_drag != null) { EndDrag(); Refresh(); } else Hide(); }; Closing += (_, e) => { if (_host != null && !Dispatcher.HasShutdownStarted) { e.Cancel = true; Hide(); } };
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    public void Open()
    {
        if (Hwnd == IntPtr.Zero) { Hwnd = new WindowInteropHelper(this).EnsureHandle(); int v = 1; DwmSetWindowAttribute(Hwnd, 33, ref v, 4); }
        _diff = -1; ShowTab(_tab); var t = G.T; if (Kept() is { } k) { Native.SetWindowPos(Hwnd, IntPtr.Zero, k.X, k.Y, 0, 0, Native.NOSIZE | Native.NOACTIVATE | 4); Show(); Native.SetWindowPos(Hwnd, IntPtr.Zero, k.X, k.Y, 0, 0, Native.NOSIZE | 4); Activate(); return; }
        Native.SetWindowPos(Hwnd, IntPtr.Zero, t.Left + 20, t.Top, 0, 0, Native.NOSIZE | Native.NOACTIVATE | 4); Show();
        Native.GetWindowRect(Hwnd, out var r); int px = Math.Clamp(t.HudX + t.HudW / 2 - r.W / 2, 12, Math.Max(12, t.Width - r.W - 12)); int py = Math.Max(t.Top + t.Height - 4000, t.Top + t.BarTop - 24 * t.Scale - r.H);
        Native.SetWindowPos(Hwnd, IntPtr.Zero, t.Left + px, py, 0, 0, Native.NOSIZE | 4); Activate();
    }
    /// <summary>Verschieben und die neue Stelle merken</summary>
    void Drag() { try { DragMove(); } catch (InvalidOperationException) { return; } Keep(); }
    public void Keep() { if (Hwnd == IntPtr.Zero || !Native.GetWindowRect(Hwnd, out var r)) return; S.Set.MenuX = r.L; S.Set.MenuY = r.T; }
    (int X, int Y)? Kept() { if (S.Set.MenuX is not { } x || S.Set.MenuY is not { } y) return null; Native.GetWindowRect(Hwnd, out var r); return Reachable(x, y, r.W, System.Windows.Forms.Screen.AllScreens.Select(s => s.WorkingArea)) ? (x, y) : null; }
    /// <summary>Liegt genug vom Kopf des Menüs auf einem Bildschirm, um es greifen zu können? Sonst gilt wieder der normale Platz</summary>
    public static bool Reachable(int x, int y, int w, IEnumerable<System.Drawing.Rectangle> screens) => screens.Any(s => Math.Min(s.Right, x + w) - Math.Max(s.Left, x) >= 240 && y >= s.Top - 20 && y + 80 <= s.Bottom);
    public void Live(double dt)
    {
        if (!IsVisible) return; if ((_animT -= dt) <= 0) { _animT = .14; _frame++; foreach (var a in _anim) a(_frame); }
        if ((_t -= dt) > 0) return; _t = .25; Money(); foreach (var a in _live) a();
        if (_rev != G.Rev && _drag == null && Mouse.LeftButton == MouseButtonState.Released && _tab is not (8 or 10)) Refresh();
    }
    /// <summary>Beutel gesehen: Beim Verlassen verschwinden die Neu-Marken</summary>
    void Seen() { if (_tab == 1) foreach (var x in S.Bag) x.New = false; }
    public void ShowTab(int i) { _send = -1; if (i != _tab) { Seen(); _confirmRebirth = _confirmReset = false; _note = ""; } _tab = i; _scroll = null; Refresh(); }
    void Refresh()
    {
        double off = _scroll?.VerticalOffset ?? 0; _rev = G.Rev; _live.Clear(); _anim.Clear(); _spots.Clear(); _tiles.Clear(); if (_drag != null) EndDrag(); Ui.Show(_tab); _back.InvalidateVisual(); _todo = Todos();
        Shell();
        var page = _tab switch { 0 => Heroes(), 1 => Bag(), 2 => World(), 3 => DungeonPage(), 4 => QuestPage(), 5 => FamePage(), 6 => PetsPage(), 7 => Training(), 8 => Focus_(), 9 => Achievements(), 11 => StarPage(), 12 => ForgePage(), 13 => WorldPage(), 14 => TrialPage(), _ => Options() };
        page.Margin = new Thickness(12, 0, 14, 12); _body.Content = page; if (off > 0 && !_treeJump) _scroll?.ScrollToVerticalOffset(off); _treeJump = false;
    }
    public void Sub(int hero, int item) { _sub = hero; _itemTab = item; }
    public bool Bottom() { _scroll?.ScrollToEnd(); return _scroll != null; }
    public void Select(Item i) => _sel = i;
    void Do(Action a) { a(); Refresh(); }

    // ---------- Bausteine ----------
    static readonly FontFamily Body = new("Segoe UI Variable Text, Segoe UI");
    static TextBlock T(string s, double size = 13, Brush? c = null, bool bold = false, double top = 0) { bool head = bold && size >= 14; return new() { Text = s.Replace(" %", "\u00A0%"), FontSize = head ? size + 1 : size < 14 ? size + 1 : size, FontFamily = head && size > 16 ? Head : Body, Foreground = c ?? (head ? GoldText : Txt), FontWeight = head ? FontWeights.Bold : bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0) }; }
    Button Btn(object c, Action a, bool on = false, bool enabled = true, double radius = 15) { var b = new Button { Content = c, IsEnabled = enabled, Style = (Style)Resources["b"], Background = Shade(Sprites.Mix(Sprites.Mix(Ui.Card, Ui.Accent, .16), 0xFFFFFFFF, .1)) }; if (on && c is string) { b.Background = Grad(Sprites.Mix(Ui.Accent, 0xFFFFFFFF, .2), Ui.Accent, Sprites.Mix(Ui.Accent, Ui.Card, .25)); b.Foreground = B(0xFF1A1208); b.FontWeight = FontWeights.Bold; } else if (on) { b.Background = OnFill; b.BorderBrush = OnLine; b.BorderThickness = new Thickness(2); } b.Click += (_, _) => a(); return b; }
    static Brush Shade(uint c) => Grad(Sprites.Mix(c, 0xFFFFFFFF, .2), c, Sprites.Mix(c, Ui.Ink, .25));
    /// <summary>Knopf mit eigener Farbe und kleinem Pixelbild. Die Farbe sagt, worum es geht: Rot zerstört, Violett ist Magie, Gold schützt, Blau legt ab.</summary>
    static Button Look(Button b, uint col, string icon, uint tint = 0xFFF8F0DC) { b.Background = Shade(col); b.Tag = Bmp(Sprites.Small(icon, tint), 2); return b; }
    const uint Red = 0xFF9A3440, Violet = 0xFF6A48B4, Gold = 0xFF8F6A1E, Blue = 0xFF35608C;
    const string IcLock = "..11111..|.11...11.|.11...11.|111111111|111121111|111222111|111121111|111111111|.2222222.", IcOpen = "..11111..|.11...11.|.11......|111111111|111121111|111222111|111121111|111111111|.2222222.",
        IcSmash = "11.....11|111...111|.111.111.|..11111..|...111...|..11111..|.111.111.|111...111|22.....22", IcFuse = "1...1...1|11..1..11|.11.1.11.|..11111..|...111...|.........|..11111..|.1112111.|..22222..",
        IcDown = "...111...|...111...|...111...|1111111..|.111111..|..1111...|...11....|111111111|222222222", IcUp = "....1....|...111...|..11111..|.1111111.|...111...|...111...|...111...|111111111|222222222", IcDie = "111111111|1.......1|1.1...1.1|1.......1|1...1...1|1.......1|1.1...1.1|1.......1|222222222",
        IcGem = "..11111..|.1w1.121.|1ww111121|111111122|.1111122.|..11122..|...112...|....2....|.........", IcSwap = "......1..|......11.|11111111.|......11.|..1...1..|.11......|.22222222|.22......|..2......";
    static Border Box(UIElement c, double pad = 14, Brush? line = null) { var p = new Plate { Child = c, Padding = new Thickness(pad + 3) }; if (line is SolidColorBrush q) p.Metal = q.Color; return p; }
    static StackPanel V(params UIElement[] c) { var p = new StackPanel(); foreach (var e in c) p.Children.Add(e); return p; }
    static StackPanel H(params UIElement[] c) { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var e in c) p.Children.Add(e); return p; }
    static Grid Cols(double gap, params (GridLength w, UIElement e)[] c) { var g = new Grid(); for (int i = 0; i < c.Length; i++) { g.ColumnDefinitions.Add(new ColumnDefinition { Width = c[i].w }); if (i > 0) ((FrameworkElement)c[i].e).Margin = new Thickness(gap, 0, 0, 0); Grid.SetColumn(c[i].e, i); g.Children.Add(c[i].e); } return g; }
    static GridLength Px(double w) => new(w); static GridLength Star(double w = 1) => new(w, GridUnitType.Star);
    ScrollViewer Scroll(UIElement c) => _scroll = new ScrollViewer { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    static readonly Dictionary<(Sprite, int), BitmapSource> Img = new();
    static Image Pic(Sprite s, double k, double opacity = 1)
    {
        int d = Math.Max(2, (int)Math.Ceiling(k)); var i = new Image { Source = Bmp(s, d), Width = s.W * k, Height = s.H * k, Opacity = opacity, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(i, k == d ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality); return i;
    }
    static Grid Progress(double f, Brush c, double h = 6)
    {
        f = Math.Clamp(double.IsFinite(f) ? f : 0, 0, 1); var g = new Grid { Height = h, Margin = new Thickness(0, 6, 0, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = Star(Math.Max(.0001, f)) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = Star(Math.Max(.0001, 1 - f)) });
        if (h > 4) h = g.Height = h + 4; var bg = new Border { Background = B(Ui.Ink), BorderBrush = B(Ui.Edge2), BorderThickness = new Thickness(h > 4 ? 1 : 0), CornerRadius = new CornerRadius(2) }; Grid.SetColumnSpan(bg, 2); g.Children.Add(bg); if (f <= 0) return g;
        uint k = c is SolidColorBrush q ? 0xFF000000 | (uint)q.Color.R << 16 | (uint)q.Color.G << 8 | q.Color.B : 0xFFE6B65A; g.Children.Add(new Border { Background = Grad(Sprites.Mix(k, 0xFFFFFFFF, .5), k, Sprites.Mix(k, 0xFF200808, .5)), CornerRadius = new CornerRadius(1), Margin = new Thickness(h > 4 ? 2 : 0) }); return g;
    }
    /// <summary>Gegenstand als Bild. Ab Selten wandert ein Glanz darüber und es funkelt, ab Episch pausenlos.</summary>
    FrameworkElement ItemPic(Item it, int k)
    {
        var i = Pic(Sprites.Icon(it), k); if (it.Rarity < 2) return i; int off = _anim.Count * 5, last = 0, seed = off / 5 % 4, wait = it.Rarity switch { 2 => 32, 3 => 24, _ => 16 }; var tw = Pic(Sprites.Twinkle(it.Rarity, seed, 0), k); tw.IsHitTestVisible = false; var both = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; both.Children.Add(i); both.Children.Add(tw);
        _anim.Add(n => { int f = (n + off) % wait; tw.Source = Bmp(Sprites.Twinkle(it.Rarity, seed, it.Rarity < 4 && f > 15 ? 15 : f % 16), k); if (f > 7) f = 0; if (f != last) i.Source = Bmp(Sprites.Icon(it, last = f), k); }); return both;
    }
    Button Tile(Item? i, Slot slot, int cls, Action a, bool on = false, double size = 58, double dim = 1, int owner = -1, bool up = false)
    {
        var g = new Grid { Width = size, Height = size }; if (i != null) g.Children.Add(ItemPic(i, size >= 78 ? 3 : 2)); else g.Children.Add(Pic(Sprites.Icon(slot == Slot.Waffe ? cls : 8 + (int)slot, 3), 2, .2));
        if (i != null) { g.Children.Add(new Border { Child = new TextBlock { Text = (i.Locked ? "🔒" : "") + i.Level, FontSize = size >= 78 ? 15 : 12, FontWeight = FontWeights.Bold, Foreground = Txt }, Background = B(0xC00E0A07), CornerRadius = new CornerRadius(3), Padding = new Thickness(3, 0, 3, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 5, 5) }); }
        if (i != null)
        {
            TextBlock Mark(string s, Brush c, double fs) => new() { Text = s, FontSize = fs, FontWeight = FontWeights.Bold, Foreground = c }; void Put(UIElement e, HorizontalAlignment ha) => g.Children.Add(new Border { Child = e, Background = B(0xD00E0A07), CornerRadius = new CornerRadius(3), Padding = new Thickness(3, 0, 3, 1), HorizontalAlignment = ha, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(5) });
            if (i.Gems.Count > 0) { var st = H(); foreach (int q in i.Gems) st.Children.Add(Pic(Sprites.GemIcon(q / 100), 1)); g.Children.Add(new Border { Child = st, Background = B(0xD00E0A07), Padding = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(5) }); }
            if (up) Put(Mark("▲", Good, 12), HorizontalAlignment.Right); else if (i.New && owner < 0) g.Children.Add(new Border { Width = 8, Height = 8, Background = Accent, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(6) }); if (owner >= 0) Put(Bust(owner, 0, 1), HorizontalAlignment.Left);
        }
        var b = Btn(g, a, false, true, 10); b.Opacity = dim; b.Width = b.Height = size + 5; b.Padding = new Thickness(0); b.Margin = new Thickness(0, 0, 6, 6); b.Background = i != null ? (Brush)new RadialGradientBrush(C(Sprites.Mix(Ui.Card, Data.RarityColor[i.Rarity], .62)), C(Sprites.Mix(Ui.Pit, Data.RarityColor[i.Rarity], .1))) : Grad(Ui.Pit, Ui.Deep); b.BorderBrush = on ? Txt : i != null ? Grad(Sprites.Mix(Data.RarityColor[i.Rarity], 0xFFFFFFFF, .35), Data.RarityColor[i.Rarity], Sprites.Mix(Data.RarityColor[i.Rarity], 0xFF000000, .5)) : Line; b.BorderThickness = new Thickness(on || i is { Rarity: >= 3 } ? 2 : 1);
        if (i != null) { b.ToolTip = Tip(i); ToolTipService.SetInitialShowDelay(b, 250); }
        System.Windows.Automation.AutomationProperties.SetName(b, i != null ? Data.ItemName(i) : slot + " (leer)"); return b;
    }
    static string Num(double v) => v.ToString("0.#", Fmt.De);
    static UIElement Row(string a, string b, Brush? c = null) { var d = new DockPanel { Margin = new Thickness(0, 3, 0, 0) }; var r = T(b, 13, c, true); DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); d.Children.Add(T(a, 13, Dim)); return d; }

    UIElement Tip(Item i)
    {
        var p = V(T(Data.ItemName(i), 14, B(Data.RarityColor[i.Rarity]), true), T($"{Data.Rarities[i.Rarity]} · Stufe {i.Level} · {i.Slot}", 12, Dim)); p.MinWidth = 210; p.MaxWidth = 280; AddStats(p, i);
        return new ToolTip { Content = new Border { Child = p, Background = B(Ui.Deep), BorderBrush = B(Data.RarityColor[i.Rarity]), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Padding = new Thickness(12) }, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), HasDropShadow = false, Foreground = Txt };
    }
    static void AddStats(StackPanel p, Item i)
    {
        if (i.Atk > 0) p.Children.Add(Row("Angriff", "+" + Fmt.N(i.Atk))); if (i.Hp > 0) p.Children.Add(Row("Leben", "+" + Fmt.N(i.Hp))); if (i.Def > 0) p.Children.Add(Row("Rüstung", "+" + Fmt.N(i.Def)));
        foreach (var a in i.Affixes) p.Children.Add(Row(Data.Stats[(int)a.Stat].Name, $"+{Num(a.Value)} %", Accent)); GemLines(p, i); if (i.Power >= 0) p.Children.Add(T($"{Data.Powers[i.Power].Name}: {Data.Powers[i.Power].Desc}", 12, B(0xFFFFE27A), false, 6)); if (i.Set >= 0) p.Children.Add(T("Set: " + Data.Sets[i.Set].Name, 12, Good, true, 6));
    }
    static void GemLines(StackPanel p, Item i) { foreach (int q in i.Gems) { var d = Data.Gems[q / 100]; p.Children.Add(Row($"{d.Name} {q % 100}: {Data.Stats[(int)d.Stat].Name}", $"+{Num(Data.InlayBonus(q))} %", B(Sprites.Mix(d.Color, 0xFFFFFFFF, .3)))); } }
    static string SetText(SetDef d, int n) => $"2 Teile: +{Num(d.V2)} % {Data.Stats[(int)d.S2].Name}\n4 Teile: +{Num(d.V4)} % {Data.Stats[(int)d.S4].Name}\n6 Teile: {Data.Powers[d.Power].Name}";

    // ---------- Helden ----------
    static uint Tone(int act) => new[] { 0xFFB8FF80, 0xFFD8F0FF, 0xFFB890FF, 0xFFFF9040, 0xFF70F0FF, 0xFFE0E8FF, 0xFF60FFB0, 0xFFFF80F0 }[act];
    FrameworkElement Heroes()
    {
        var c = Data.Classes[_hero]; var h = S.Heroes[_hero]; var st = HeroStats.Of(S, h); bool open = c.UnlockStage <= S.BestStage; int pos = S.Party.IndexOf(_hero), slots = Data.PartySlots(S.BestStage);
        var bench = Lineup();
        if (_sub == 1) return TreePage(h, c, open, bench);
        // Links: der Held mit allem, was er trägt
        Button GT(Slot sl) { var it = h.Gear[(int)sl]; var b = Tile(it, sl, _hero, () => { Pick(h, sl); ShowTab(1); }, false, 80); b.Margin = new Thickness(0, 0, 0, 12); if (it == null) b.ToolTip = sl + ": leer. Klick zeigt, was im Beutel passt."; return b; }
        var doll = Doll(h, open, GT, 86);
        var party = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) }; void PB(string n, Action a, bool en) { var b = Btn(n, () => Do(() => { a(); G.LeaveRun(); G.StartStage(); }), false, en); b.Margin = new Thickness(0, 0, 6, 0); b.Padding = new Thickness(11, 4, 11, 5); party.Children.Add(b); }
        if (pos >= 0) { PB("Weiter nach vorne", () => { S.Party.RemoveAt(pos); S.Party.Insert(pos - 1, _hero); }, pos > 0); PB("Weiter nach hinten", () => { S.Party.RemoveAt(pos); S.Party.Insert(pos + 1, _hero); }, pos < S.Party.Count - 1); }
        else if (!open) party.Children.Add(T($"Wird auf Stufe {Data.StageName(c.UnlockStage)} freigeschaltet.", 13, Txt));
        else if (_send == _hero) party.Children.Add(T("Klick oben auf den Helden, den er ablösen soll.", 13, Accent, true));
        else { var go = Look(Btn("Aufs Feld schicken", () => Do(() => _send = _hero)), Green, IcUp); go.FontSize = 15; go.Padding = new Thickness(14, 5, 14, 6); go.Margin = new Thickness(0, 0, 10, 0); AutomationProperties.SetName(go, "Aufs Feld schicken"); party.Children.Add(go); party.Children.Add(Pad(T("Sitzt auf der Ersatzbank", 12, Dim), 0, 0, 7)); }
        var ties = V(); if (open) foreach (int i in Bonds.Of(_hero)) ties.Children.Add(BondRow(i, S.Party.Contains(_hero) && S.Party.Contains(Bonds.Other(i, _hero)), _hero)); ties.Margin = new Thickness(0, 6, 0, 0);
        var headL = new Border { Child = V(HeroHead(h, h.Path > 0 ? $"{c.Name} · {Ways.Of(_hero, h.Path).Motto}" : c.Role, 25), party, ties), Background = B(0xA80C0A12), Padding = new Thickness(12, 4, 12, 10) }; var ld = new DockPanel(); DockPanel.SetDock(headL, Dock.Top); ld.Children.Add(headL); doll.VerticalAlignment = VerticalAlignment.Bottom; doll.Margin = new Thickness(4, 6, 4, 2); ld.Children.Add(doll);
        var left = new Plate { Child = ld, Padding = new Thickness(12), Fill = Vista(486, 700, S.Stage % 80 / 10, null, 9, .16) };
        // Rechts oben: Werte mit farbigen Symbolen
        var bits = new UniformGrid { Columns = 4, Margin = new Thickness(0, 8, 0, 0) }; void Bit(Stat s, uint col, string v, string n) => bits.Children.Add(StatBit(s, col, v, n));
        Bit(Stat.Atk, 0xFFFF6B5E, Fmt.N(st.Atk), "Schaden"); Bit(Stat.Hp, 0xFFFF7FB0, Fmt.N(st.Hp), "Leben"); Bit(Stat.Def, 0xFF6FB4FF, Fmt.N(st.Def), "Rüstung"); Bit(Stat.Speed, 0xFFFFD75E, Num(st.Speed) + "/s", "Tempo");
        Bit(Stat.Crit, 0xFFFF9A4A, Num(st.Crit) + " %", "Krit-Chance"); Bit(Stat.CritDmg, 0xFFFFB84A, "+" + Num(st.CritDmg) + " %", "Krit-Schaden"); Bit(Stat.Dodge, 0xFF7DE8D8, Num(st.Dodge) + " %", "Ausweichen"); Bit(Stat.Leech, 0xFFE84A6A, Num(st.Leech) + " %", "Lebensraub");
        Bit(Stat.Boss, 0xFFC78BFF, "+" + Num(st.Boss) + " %", "Gegen Bosse"); Bit(Stat.Cdr, 0xFF8FD0FF, "+" + Num(st.Cdr) + " %", "Fähigkeitstempo"); Bit(Stat.Gold, 0xFFFFD040, "+" + Num(st.Gold) + " %", "Goldfund"); Bit(Stat.Magic, 0xFF8CE868, "+" + Num(st.Magic) + " %", "Beuteglück");
        var extra = new WrapPanel(); void Chip(string s, string tip, uint col) { var b = new Border { Child = T(s, 12, B(Sprites.Mix(col, 0xFFFFFFFF, .3)), true), Background = B(Sprites.Mix(Ui.Ink, col, .25)), Padding = new Thickness(9, 2, 9, 3), Margin = new Thickness(0, 2, 6, 0), ToolTip = tip }; extra.Children.Add(b); }
        foreach (int q in st.Powers) Chip(Data.Powers[q].Name, Data.Powers[q].Desc, 0xFFFFD75E); foreach (var q in h.Gear.Where(i => i?.Set >= 0).GroupBy(i => i!.Set)) Chip($"{Data.Sets[q.Key].Name} {q.Count()}/6", SetText(Data.Sets[q.Key], q.Count()), 0xFF6FCF6A);
        var power = new DockPanel(); var kk = H(T("Kampfkraft", 13, Dim, false, 7), Pad(T(Fmt.N(st.Score), 22, null, true), 9)); DockPanel.SetDock(kk, Dock.Right); power.Children.Add(kk); power.Children.Add(T("Werte", 19, null, true)); var stats = Box(V(power, bits, extra), 9);
        // Mitte: der Weg zum Skillbaum in den Farben der drei Pfade
        var icons = H(); for (int p = 0; p < 3; p++) { uint k = c.Skills[p].Color; icons.Children.Add(new Border { Child = Pic(Tree.Icon(_hero, p * Tree.PerPath + 3, k), 4), Width = 50, Height = 50, Background = B(Sprites.Mix(Ui.Ink, k, .35)), BorderBrush = B(k), BorderThickness = new Thickness(2), Margin = new Thickness(0, 0, 8, 0) }); }
        var tt = V(T("Skillbaum", 18, B(0xFFFFFFFF), true), T(h.TreePoints > 0 ? $"{(h.TreePoints == 1 ? "1 Punkt wartet" : $"{h.TreePoints} Punkte warten")} auf dich. Klick hier!" : string.Join("  ·  ", Tree.Paths[_hero].Select(p => p.Name)), 13, Txt)); tt.Margin = new Thickness(8, 0, 0, 0); tt.VerticalAlignment = VerticalAlignment.Center; var tree = Btn(H(icons, tt), () => Do(() => _sub = 1), false, open); tree.HorizontalContentAlignment = HorizontalAlignment.Left; tree.Padding = new Thickness(12, 4, 12, 4); tree.Margin = new Thickness(0, 7, 0, 7); System.Windows.Automation.AutomationProperties.SetName(tree, "Skillbaum öffnen");
        tree.Background = new LinearGradientBrush(new GradientStopCollection { new(C(Sprites.Mix(Ui.Ink, c.Skills[0].Color, .5)), 0), new(C(Sprites.Mix(Ui.Ink, c.Skills[1].Color, .5)), .5), new(C(Sprites.Mix(Ui.Ink, c.Skills[2].Color, .5)), 1) }, new Point(0, 0), new Point(1, 0)); if (h.TreePoints > 0) { tree.BorderBrush = Accent; tree.BorderThickness = new Thickness(2); }
        // Unten: Fähigkeiten, Edelsteine, Aussehen
        var subs = H(); foreach (var (n, k) in new[] { ("Fähigkeiten", 0), ("Spezialisierung", 4), ("Edelsteine", 2), ("Aussehen", 3) }) { var b = Btn(n, () => Do(() => _sub = k), _sub == k); b.Padding = new Thickness(14, 4, 14, 5); b.Margin = new Thickness(0, 0, 6, 0); subs.Children.Add(Badge(b, TodoN(_hero, k))); }
        var low = new DockPanel(); subs.Margin = new Thickness(0, 0, 0, 6); DockPanel.SetDock(subs, Dock.Top); low.Children.Add(subs); low.Children.Add(new ScrollViewer { Content = _sub switch { 0 => Skills(h, c, open), 2 => Gems(h), 4 => WayPage(h, c, open), _ => Skins(h) }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        var right = new DockPanel(); DockPanel.SetDock(stats, Dock.Top); right.Children.Add(stats); var treeB = Badge(tree, TodoN(_hero, 1)); DockPanel.SetDock(treeB, Dock.Top); right.Children.Add(treeB); right.Children.Add(Box(low, 9)); bench.Margin = new Thickness(0, 0, 0, 10);
        var d = new DockPanel(); var bar = TodoBar(); DockPanel.SetDock(bar, Dock.Top); d.Children.Add(bar); DockPanel.SetDock(bench, Dock.Top); d.Children.Add(bench); d.Children.Add(Cols(10, (Px(486), left), (Star(), right))); return d;
    }
    const uint Green = 0xFF3E8E48; int _send = -1;   // dieser Held wartet darauf, jemanden abzulösen
    /// <summary>Alle Helden in einer Reihe: links das Feld in Kampfreihenfolge, daneben die Ersatzbank, rechts die gesperrten</summary>
    FrameworkElement Lineup()
    {
        if (_send >= 0 && (S.Party.Contains(_send) || Data.Classes[_send].UnlockStage > S.BestStage)) _send = -1;
        var all = Enumerable.Range(0, Data.Classes.Length).ToArray(); var spare = all.Where(i => !S.Party.Contains(i) && Data.Classes[i].UnlockStage <= S.BestStage).ToArray(); var shut = all.Where(i => Data.Classes[i].UnlockStage > S.BestStage && !S.Party.Contains(i)).ToArray(); var parts = new List<(GridLength, UIElement)>();
        void Group(string title, Brush col, int[] who) { if (who.Length == 0) return; var u = new UniformGrid { Rows = 1 }; foreach (int i in who) { var t = Tile(i); t.Margin = new Thickness(0, 0, i == who[^1] ? 0 : 5, 0); u.Children.Add(t); } var cap = T(title, 12, col, true); cap.TextWrapping = TextWrapping.NoWrap; cap.Margin = new Thickness(1, 0, 0, 3); parts.Add((new GridLength(who.Length, GridUnitType.Star), V(cap, u))); }
        FrameworkElement Tile(int i)
        {
            int k = i, at = S.Party.IndexOf(i); var d = Data.Classes[i]; bool un = at >= 0 || d.UnlockStage <= S.BestStage, pick = _send >= 0 && at >= 0;
            FrameworkElement last = pick ? T("Ablösen", 12, Accent, true) : at >= 0 ? T(at == 0 ? "Ganz vorne" : $"Platz {at + 1}", 11, Dim) : T(un ? "" : "Gesperrt", 11, Dim);
            if (un && at < 0) { var go = Look(Btn(_send == i ? "Abbrechen" : "Einsetzen", () => Do(() => { _send = _send == k ? -1 : k; _hero = k; _node = -1; })), _send == i ? 0xFF7A4A4A : Green, ""); go.Click += (_, e) => e.Handled = true;   /* sonst zählt der Klick auch für die Karte dahinter */ go.Tag = null; go.FontSize = 11; go.Padding = new Thickness(4, 0, 4, 1); go.HorizontalAlignment = HorizontalAlignment.Left; go.ToolTip = _send == i ? null : $"{d.Name} aufs Feld schicken"; AutomationProperties.SetName(go, "Einsetzen: " + d.Name); last = go; }
            var t = V(T(un ? d.Name : "???", d.Name.Length > 8 ? 11 : 12, un ? Txt : Dim, true), un ? T($"Level {S.Heroes[i].Level}", 13, B(Sprites.Mix(Rank.Of(S.Heroes[i].Level), 0xFFFFFFFF, .25)), true) : T($"Ab {Data.StageName(d.UnlockStage).Split(' ')[0]}", 11, Dim), last); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(4, 0, 0, 0);
            var b = Btn(H(Face(i, 3, 43, 14, un ? 1 : .15), t), () => Do(() => { if (pick) { if (G.Field(_send, k)) _hero = _send; _send = -1; } else { _hero = k; _send = -1; } _node = -1; }), _hero == i && !pick, true, 10); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(3); b.Height = 66;
            if (pick) { b.BorderBrush = Accent; b.BorderThickness = new Thickness(2); b.ToolTip = $"{Data.Classes[_send].Name} kämpft statt {d.Name}. Die Stufe beginnt von vorn."; } AutomationProperties.SetName(b, (pick ? "Ablösen: " : "Held: ") + (un ? d.Name : "gesperrt")); return Badge(b, pick ? 0 : TodoN(i));
        }
        Group(_send >= 0 ? $"Wen soll {Data.Classes[_send].Name} ablösen?" : $"Auf dem Feld ({S.Party.Count} von {Data.PartySlots(S.BestStage)})", _send >= 0 ? Accent : Txt, S.Party.ToArray()); Group("Ersatzbank", Txt, spare); Group("Noch gesperrt", Dim, shut);
        var g = Cols(16, parts.ToArray()); g.Margin = new Thickness(0, 0, 0, 10); return g;
    }
    FrameworkElement Skills(HeroSave h, ClassDef c, bool open)
    {
        var sk = new StackPanel(); var two = new UniformGrid { Columns = 2 }; sk.Children.Add(two);
        for (int i = 0; i < 4; i++)
        {
            int k = i; var s = c.Skills[i]; int lv = h.Skills[i]; double pw = Data.SkillPower(s, lv); int max = Data.SkillMax(s.Kind); string val = s.Kind switch { Kind.Passive => $"+{Num(pw)} % {Data.Stats[(int)s.Stat].Name}", Kind.BuffAtk or Kind.BuffSpeed => $"+{Num(pw * 100)} % für {s.Extra} s", Kind.BuffDef => $"-{Num(Math.Min(.6, pw) * 100)} % Schaden für {s.Extra} s", Kind.Heal => $"{Num(Math.Min(Data.HealCap, pw) * 100)} % Leben", _ => $"{Num(pw * 100)} % Angriff" };
            var plus = Btn("+", () => Do(() => { int n = Ui.Shift ? 10 : 1; while (n-- > 0 && h.Points > 0 && h.Skills[k] < max) h.Skills[k]++; G.Changed(); }), false, h.Points > 0 && lv < max && open); System.Windows.Automation.AutomationProperties.SetName(plus, s.Name + " verbessern"); plus.VerticalAlignment = VerticalAlignment.Center; var d = new DockPanel(); DockPanel.SetDock(plus, Dock.Right); d.Children.Add(plus);
            var ic = new Border { Child = Pic(Sprites.SkillIcon(s.Kind, s.Color), 3.4), Width = 46, Height = 46, CornerRadius = new CornerRadius(3), Background = B(Sprites.Mix(Ui.Card, s.Color, .2)), BorderBrush = B(Sprites.Mix(Ui.Card, s.Color, .6)), BorderThickness = new Thickness(1), Opacity = lv > 0 ? 1 : .45, Margin = new Thickness(0, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic); d.Children.Add(V(H(T(s.Name, 13, B(s.Color), true), Pad(T($"{lv} / {max}", 12, Dim), 8, 0)), T(s.Desc, 12, Dim), T(lv == 0 ? "Noch nicht gelernt" : val + (s.Cd > 0 ? $", alle {s.Cd:0} s" : "") + (max > 25 && lv < 100 && s.Kind is not (Kind.BuffAtk or Kind.BuffSpeed) ? $"  ·  Schub bei Rang {(lv / 25 + 1) * 25}" : ""), 12))); var bx = new Border { Child = d, Background = B(Ui.Row), CornerRadius = new CornerRadius(3), Padding = new Thickness(9), Margin = new Thickness(0, 0, 7, 7), BorderBrush = B(Sprites.Mix(Ui.Row, s.Color, .75)), BorderThickness = new Thickness(4, 0, 0, 0) }; two.Children.Add(bx);
        }
        sk.Children.Add(H(T(h.Points > 0 ? $"{h.Points} Punkte frei. " : S.Set.AutoSkill ? "Punkte werden automatisch verteilt. " : "Keine Punkte frei. ", 12, h.Points > 0 ? Good : Dim, false, 8), Btn("Zurücksetzen", () => Do(() => { S.Set.AutoSkill = false; h.Skills = [1, 0, 0, 0]; G.Changed(); }), false, h.Skills.Sum() > 1))); return sk;
    }
    /// <summary>Die zwei Wege eines Helden nebeneinander</summary>
    FrameworkElement WayPage(HeroSave h, ClassDef c, bool open)
    {
        var g = new UniformGrid { Columns = 2 }; bool can = open && Ways.CanPick(h);
        for (int i = 1; i < 3; i++)
        {
            int p = i; var w = Ways.Of(h.Cls, p); bool on = h.Path == p; var pic = new Border { Child = HeroPic(h.Cls, h.Skin + p * 10, 3, 9, 39), Width = 118, Height = 122, Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Ink, w.Color, .45)), C(Ui.Ink)), Padding = new Thickness(0, 0, 0, 3) };
            var bon = H(); foreach (var (s, v) in w.Stats) { var x = H(Pic(Tree.StatIcon(s, w.Color), 2), Pad(T($"+{Num(v)} %", 14, Txt, true), 6)); x.Margin = new Thickness(0, 7, 14, 0); x.ToolTip = $"+{Num(v)} % {Data.Stats[(int)s].Name}"; bon.Children.Add(x); }
            var tx = V(T(Ways.Name(h.Cls, p), 18, B(Sprites.Mix(w.Color, 0xFFFFFFFF, .3)), true), T(w.Motto, 13, Dim), bon); string names = string.Join(" und ", w.Stats.Select(s => Data.Stats[(int)s.S].Name)); tx.Children.Add(T(names, 12, Dim, false, 2));
            var b = Btn(on ? "Dein Weg" : !can ? $"Ab Level {Ways.From}" : h.Path == 0 ? "Diesen Weg wählen" : "Hierher wechseln", () => Do(() => G.PickPath(h, p)), on, can || on); System.Windows.Automation.AutomationProperties.SetName(b, "Weg: " + Ways.Name(h.Cls, p)); b.Margin = new Thickness(0, 9, 0, 0);
            var ult = V(T(w.Ult + (on && Ways.Rank(h) > 1 ? $"  Rang {Ways.Rank(h)}" : ""), 15, B(0xFFFFE27A), true, 7), T(w.Desc, 13, Txt)); ult.MinHeight = 78; if (on) { var ch = new ContentControl { Focusable = false }; void Live() => ch.Content = Progress(G.Charge[h.Cls] / 100, B(w.Color)); Live(); _live.Add(Live); ult.Children.Add(ch); }
            var bx = new Border { Child = V(Cols(11, (Px(118), pic), (Star(), tx)), ult, b), Background = B(on ? Sprites.Mix(Ui.Row, w.Color, .16) : Ui.Row), BorderBrush = B(on ? w.Color : Sprites.Mix(Ui.Row, w.Color, .4)), BorderThickness = new Thickness(on ? 3 : 2), Padding = new Thickness(10), Margin = new Thickness(0, 0, 8, 4) }; g.Children.Add(bx);
        }
        return V(g, T(can ? "Die Superfähigkeit lädt sich im Kampf auf und löst von selbst aus. Wechseln kostet nichts, alle 25 Level wird sie stärker." : $"Ab Level {Ways.From} wählst du einen Weg: neues Aussehen, dauerhafte Werte und eine Superfähigkeit. {c.Name} ist Level {h.Level}.", 12, Dim, false, 2));
    }
    int _gemSlot;
    FrameworkElement Gems(HeroSave h)
    {
        var row = H();
        for (int i = 0; i < 4; i++)
        {
            int k = i, q = h.Gems[i]; bool op = i < h.GemSlots; var b = Btn(q > 0 ? V(Pic(Sprites.GemIcon(q / 100), 3), T($"Stufe {q % 100}", 11, Dim)) : T(op ? "Leer" : $"Level {Data.GemSlots[i]}", 12, Dim), () => Do(() => { if (_gemSlot == k && q > 0) G.SetGem(h, k, 0); _gemSlot = k; }), _gemSlot == i && op, op, 10); b.Width = 78; b.Height = 78; b.Padding = new Thickness(2); b.Margin = new Thickness(0, 0, 8, 0); if (q > 0) b.ToolTip = $"{Data.Gems[q / 100].Name}: +{Num(Data.GemBonus(q / 100, q % 100))} % {Data.Stats[(int)Data.Gems[q / 100].Stat].Name}. Erneut klicken zum Entfernen."; row.Children.Add(b);
        }
        var bag = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) }; foreach (var (k, n) in S.Gems.OrderByDescending(x => x.Key % 100).ThenBy(x => x.Key)) { int key = k; var gd = Data.Gems[k / 100]; var b = Btn(V(Pic(Sprites.GemIcon(k / 100), 2), T($"St. {k % 100}  ×{n}", 11, Dim)), () => Do(() => G.SetGem(h, _gemSlot, key)), false, _gemSlot < h.GemSlots, 9); b.Padding = new Thickness(7, 5, 7, 4); b.Margin = new Thickness(0, 0, 6, 6); b.ToolTip = $"{gd.Name}: +{Num(Data.GemBonus(k / 100, k % 100))} % {Data.Stats[(int)gd.Stat].Name}"; bag.Children.Add(b); }
        var act = H(Look(Btn("Beste einsetzen", () => Do(G.AutoGems)), Violet, IcGem), Pad(Look(Btn(S.Has("fuse") ? "Je 2 verschmelzen" : "Je 3 verschmelzen", () => Do(() => G.MergeGems())), Violet, IcFuse), 6)); act.Margin = new Thickness(0, 10, 0, 0);
        if (S.Gems.Count == 0 && h.Gems.All(q => q == 0)) return V(row, T("Hier kommen später Edelsteine hinein. Im Moment gibt es nichts zu tun.", 14, Txt, true, 10), T($"Der erste Platz öffnet sich mit Level {Data.GemSlots[0]}. Edelsteine findest du in der Kristallhöhle, im Turm und als Belohnung für Aufträge.", 13, Dim, false, 4));
        return V(row, T($"Wähle eine Fassung und dann einen Edelstein. Auch Ausrüstung hat Fassungen, ab der Seltenheit {Data.Rarities[2]}: Teil anklicken, dann „Edelsteine“.", 12, Dim, false, 8), S.Gems.Count > 0 ? bag : T("Noch keine Edelsteine im Vorrat. Es gibt sie in der Kristallhöhle, im Turm und für Aufträge.", 13, Dim, false, 8), act);
    }
    FrameworkElement Skins(HeroSave h)
    {
        var w = new WrapPanel(); for (int i = 0; i < 5; i++) { int k = i; var u = Data.Unlocks.FirstOrDefault(x => x.Skin == k); bool has = i == 0 || S.Has(u!.Id); var b = Btn(V(HeroPic(h.Cls, i + h.Path * 10, 3, 10, 38, has ? 1 : .22), T(i == 0 ? "Standard" : u!.Name[10..].Trim(), 12, has ? Txt : Dim)), () => Do(() => h.Skin = k), h.Skin == i, has, 10); ((TextBlock)((StackPanel)b.Content).Children[1]).TextAlignment = TextAlignment.Center; b.Width = 124; b.Padding = new Thickness(4, 6, 4, 6); b.Margin = new Thickness(0, 0, 7, 7); w.Children.Add(b); }
        return V(w, T("Weitere Gewänder schaltest du unter „Ruhm“ frei.", 12, Dim, false, 4));
    }
    static FrameworkElement Pad(FrameworkElement e, double l, double w = 0, double t = 0) { e.Margin = new Thickness(l, t, 0, 0); if (w > 0) e.Width = w; return e; }

    // ---------- Beutel & Würfel ----------
    /// <summary>Platz öffnen und zeigen, was der Held dort trägt</summary>
    public void Pick(HeroSave h, Slot? sl) { _hero = h.Cls; _itemTab = 0; _note = ""; _filter = sl is { } s ? (int)s : -1; _sel = sl is { } q ? h.Gear[(int)q] : null; }
    FrameworkElement Bag()
    {
        var hero = S.Heroes[_hero]; string name = Data.Classes[_hero].Name; if (_sel != null && !S.Bag.Contains(_sel) && !S.Heroes.Any(h => h.Gear.Contains(_sel))) _sel = null;
        // 1. Wer?
        var who = H(); foreach (int c in S.Party.Contains(_hero) ? S.Party : S.Party.Append(_hero))
        {
            var o = S.Heroes[c]; var tx = V(T(Data.Classes[c].Name, 13, Txt, true), T($"Level {o.Level}", 14, B(Sprites.Mix(Rank.Of(o.Level), 0xFFFFFFFF, .25)), true)); tx.Margin = new Thickness(8, 0, 4, 0); tx.VerticalAlignment = VerticalAlignment.Center;
            var b = Btn(H(Face(c, 2, 42, 14), tx), () => Do(() => Pick(o, _filter < 0 ? null : (Slot)_filter)), _hero == c, true, 10); b.Padding = new Thickness(7, 4, 9, 4); b.Margin = new Thickness(0, 0, 6, 0); b.ToolTip = "Zieh ein Teil hierher, um es diesem Helden zu geben"; var glow = new Border { Child = b }; _spots.Add(new(glow, i => Game.Fits(o, i), i => { _hero = o.Cls; Give(o, i); }, _ => glow)); who.Children.Add(glow);
        }
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 10) }; top.Children.Add(who);
        // 2. Was trägt er? Ein Klick auf den Platz zeigt, was dafür im Beutel liegt
        var rows = new Dictionary<Slot, Border>(); FrameworkElement Place(Slot sl)
        {
            var it = hero.Gear[(int)sl]; int fits = S.Bag.Count(x => x.Slot == sl && Game.Fits(hero, x)); var tile = Tile(it, sl, _hero, () => Do(() => Pick(hero, sl)), _sel != null && _sel == it, 80); tile.Margin = new Thickness(0); if (it != null) Draggable(tile, it);
            else tile.ToolTip = $"{sl}: noch leer. " + (fits == 0 ? "Im Beutel liegt gerade nichts dafür." : $"Klick zeigt, was im Beutel dafür liegt ({fits}).");
            var g = new Grid(); g.Children.Add(tile); if (it == null && fits > 0) g.Children.Add(new Border { Child = T($"{fits} im Beutel", 11, Txt, true), Background = B(0xD00C0A12), Padding = new Thickness(5, 0, 5, 1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 7), IsHitTestVisible = false });
            return rows[sl] = new Border { Child = g, Padding = new Thickness(3), Background = _filter == (int)sl ? B(Ui.Accent) : Brushes.Transparent };
        }
        var fig = Doll(hero, true, Place, 91); fig.VerticalAlignment = VerticalAlignment.Bottom; var cap = new Border { Child = HeroHead(hero, "Klick auf einen Platz zeigt, was dafür passt.", 22), Background = B(0xA80C0A12), Padding = new Thickness(12, 5, 12, 9) };
        var wd = new DockPanel(); DockPanel.SetDock(cap, Dock.Top); wd.Children.Add(cap); wd.Children.Add(fig); var worn = new Plate { Child = wd, Padding = new Thickness(9), Fill = Vista(436, 690, S.Stage % 80 / 10, null, 9, .16) };
        // 3. Was liegt im Beutel? Der grüne Pfeil zeigt, was den gewählten Helden stärker macht
        var pool = S.Bag.Select((i, n) => (i, n)).Where(x => _filter < 0 || (int)x.i.Slot == _filter); var items = (_sort switch { 1 => pool.OrderByDescending(x => x.i.Rarity).ThenByDescending(x => x.i.Level), 2 => pool.OrderByDescending(x => x.i.Level).ThenByDescending(x => x.i.Rarity), 3 => pool.OrderBy(x => x.i.Slot).ThenByDescending(x => x.i.Rarity), _ => pool.OrderByDescending(x => x.n) }).Select(x => x.i).ToList();
        var list = new StackPanel(); void Group(string n, string sub, Brush col, List<Item> l, double dim)
        {
            if (l.Count == 0) return; list.Children.Add(T($"{n} ({l.Count})", 13, col, true, list.Children.Count > 0 ? 10 : 0)); list.Children.Add(T(sub, 11, Dim)); var g = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            foreach (var it in l) { bool fit = Game.Fits(hero, it); var t = Tile(it, it.Slot, it.Cls, () => Do(() => { _sel = it; it.New = false; _itemTab = 0; _note = ""; }), _sel == it, 58, dim, fit ? -1 : it.Cls, fit && Gain(hero, it) > Game.Worth); t.ToolTip = CompareTip(it, fit ? hero : S.Heroes[it.Cls]); ToolTipService.SetInitialShowDelay(t, 120); ToolTipService.SetBetweenShowDelay(t, 0); ToolTipService.SetShowDuration(t, 60000); Draggable(t, it); _tiles[it] = t; void Wear() => Do(() => { if (!fit) return; G.Equip(hero, it); _note = $"{name} trägt jetzt {Data.ItemName(it)}."; }); t.MouseRightButtonUp += (_, e) => { e.Handled = true; Wear(); }; t.MouseDoubleClick += (_, e) => { if (e.ChangedButton == MouseButton.Left) Dispatcher.BeginInvoke(Wear); }; g.Children.Add(t); }
            list.Children.Add(g);
        }
        if (items.Count == 0) list.Children.Add(T("Hier liegt gerade nichts.", 13, Dim));
        Group($"Kann getragen werden von: {name}", $"Grüner Pfeil: macht {name} stärker. Goldener Punkt: neu.", Txt, items.Where(x => Game.Fits(hero, x)).ToList(), 1); Group("Waffen für andere Helden", "Das kleine Bild zeigt, wer sie tragen kann.", Dim, items.Where(x => !Game.Fits(hero, x)).ToList(), .6);
        var mh = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; string[] sorts = ["Neueste", "Seltenheit", "Stufe", "Platz"]; var so = Btn("Zuerst: " + sorts[_sort], () => Do(() => _sort = (_sort + 1) % 4)); so.ToolTip = "Sortierung wechseln"; so.Padding = new Thickness(10, 4, 10, 4); so.Margin = new Thickness(6, 0, 0, 0); DockPanel.SetDock(so, Dock.Right); mh.Children.Add(so); if (_filter >= 0) { var b = Btn("Ganzen Beutel zeigen", () => Do(() => _filter = -1)); b.Padding = new Thickness(10, 4, 10, 4); DockPanel.SetDock(b, Dock.Right); mh.Children.Add(b); } mh.Children.Add(T(_filter < 0 ? "Beutel" : $"Beutel: {(Slot)_filter}", 16, null, true));
        var act = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) }; void A(string n, string tip, Action a, uint col, string ic) { var b = Look(Btn(n, () => Do(a)), col, ic); b.Padding = new Thickness(10, 6, 11, 8); b.ToolTip = tip + "\nGesperrte Teile bleiben verschont."; b.Margin = new Thickness(0, 0, 6, 6); act.Children.Add(b); }
        A("Je 3 verschmelzen", $"Macht aus 3 Teilen gleicher Seltenheit ein selteneres, zurzeit höchstens {Data.Rarities[G.RarityMax]}. Je weiter du kommst, desto seltener.", () => { var at = Places(S.Bag); int n = G.FuseAll(); _note = n > 0 ? $"{n}-mal verschmolzen." : S.Bag.Where(x => !x.Locked && x.Rarity >= G.RarityMax).GroupBy(x => x.Rarity).Any(x => x.Count() > 2) ? $"Seltener als {Data.Rarities[G.RarityMax]} geht erst auf späteren Stufen." : "Dafür brauchst du 3 Teile gleicher Seltenheit."; if (n > 0) Melt(G.Melted.ToList(), G.Forged.ToList(), n == 1 ? "VERSCHMOLZEN" : $"{n}-MAL VERSCHMOLZEN", at); }, Violet, IcFuse); A("Gewöhnliche zerlegen", "Verwandelt alles Gewöhnliche in Staub", () => Smash(S.Bag.Where(x => x.Rarity <= 0).ToList()), Red, IcSmash); A("Bis Seltene zerlegen", "Verwandelt alles bis einschließlich Selten in Staub. Seltene geben dazu Schmiedematerial.", () => Smash(S.Bag.Where(x => x.Rarity <= 2).ToList()), Red, IcSmash);
        var room = T($"{S.Bag.Count} / {S.BagSize}", 12, S.Bag.Count > S.BagSize * .9 ? Bad : Dim); room.Background = Brushes.Transparent; room.ToolTip = $"60 Grundplätze\n+{S.BagTree} aus den Skillbäumen (Schlüssel- und Meisterknoten, höchstens 140)\n+{S.BagFame} durch Ruhm" + (S.Bag.Count > S.BagSize ? "\nDein Beutel ist übervoll. Es bleibt alles liegen, aber neue Funde verdrängen das Schwächste." : "\nIst er voll, wird das Schwächste zu Staub.");
        var foot = V(Cols(10, (GridLength.Auto, room), (Star(), Progress(S.Bag.Count / (double)S.BagSize, S.Bag.Count > S.BagSize * .9 ? Bad : Accent, 5))), act, T(_note.Length > 0 ? _note : "Zurück in den Beutel ziehen legt ein Teil ab. Doppelklick legt an.", 12, _note.Length > 0 ? Good : Dim, false, 7)); foot.Margin = new Thickness(0, 8, 0, 0);
        var mid = new DockPanel(); var mh2 = new Border { Child = mh }; mid.Children.Add(mh2); DockPanel.SetDock(mh2, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); mid.Children.Add(foot); mid.Children.Add(Scroll(list));
        var wornBox = worn; var bagBox = Box(mid, 12); var bagLit = new Border { Child = bagBox };
        _spots.Add(new(wornBox, i => Game.Fits(hero, i), i => Give(hero, i), i => rows[i.Slot])); _spots.Add(new(bagLit, i => !S.Bag.Contains(i), i => { var w = S.Heroes.First(h => h.Gear.Contains(i)); G.Unequip(w, i.Slot); _note = $"{Data.ItemName(i)} liegt wieder im Beutel."; }, _ => mh2));
        var body = Cols(10, (Px(436), wornBox), (Star(), bagLit), (Px(356), _sel != null ? Detail(_sel, hero) : Box(V(T("Kein Teil gewählt", 15, Txt, true), T("Klick auf ein Teil. Hier stehen dann beide Teile mit ihren Werten nebeneinander.", 13, Dim, false, 6)))));
        var d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(body); return d;
    }
    /// <summary>Zuwachs an Kampfkraft, wenn der Held dieses Teil anlegt</summary>
    double Gain(HeroSave h, Item i) => h.Gear.Contains(i) ? 0 : HeroStats.Of(S, h, i).Score / HeroStats.Of(S, h).Score - 1;
    FrameworkElement Detail(Item i, HeroSave hero)
    {
        uint col = Data.RarityColor[i.Rarity]; var rc = B(col); var owner = S.Heroes.FirstOrDefault(h => h.Gear.Contains(i)); bool usable = Game.Fits(hero, i); var worn = hero.Gear[(int)i.Slot]; string name = Data.Classes[hero.Cls].Name;
        Border Frame(Item? x, double z) { uint c = x != null ? Data.RarityColor[x.Rarity] : Ui.Edge2; return new Border { Child = x != null ? ItemPic(x, z > 70 ? 3 : 2) : Pic(Sprites.Icon(i.Slot == Slot.Waffe ? hero.Cls : 8 + (int)i.Slot, 3), 2, .2), Width = z, Height = z, HorizontalAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(3), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Card, c, .6)), C(Sprites.Mix(Ui.Card, c, .1))), BorderBrush = B(c), BorderThickness = new Thickness(1) }; }
        var p = new StackPanel { Margin = new Thickness(14, 12, 14, 12) }; TextBlock Mid(TextBlock t) { t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
        if (owner == null && usable)
        {
            // Alt gegen Neu nebeneinander
            UIElement Side(string h, Item? x, Brush hb) => V(Mid(T(h, 12, hb, true)), Pad(Frame(x, 64), 0, 0, 3), Mid(T(x != null ? Data.ItemName(x) : "Leer", 13, x != null ? B(Data.RarityColor[x.Rarity]) : Dim, true, 6)), Mid(T(x != null ? $"{Data.Rarities[x.Rarity]} · Stufe {x.Level}" : "", 11, Dim)));
            double gain = Gain(hero, i); var arrow = Mid(T("→", 24, Dim)); arrow.Padding = new Thickness(0, 34, 0, 0); p.Children.Add(Cols(4, (Star(), Side("Angelegt", worn, Dim)), (Px(30), arrow), (Star(), Side("Aus dem Beutel", i, Txt)))); p.Children.Add(Mid(T(gain > Game.Worth ? $"▲ {name}: +{Num(gain * 100)} % Kampfkraft" : gain < -Game.Worth ? $"▼ {name}: −{Num(-gain * 100)} % Kampfkraft" : "Etwa gleich stark", 13, gain > Game.Worth ? Good : gain < -Game.Worth ? Bad : Dim, true, 5)));
        }
        else { var ti = V(T(Data.ItemName(i), 15, rc, true), T($"{Data.Rarities[i.Rarity]} · Stufe {i.Level} · {i.Slot}", 12, Dim)); ti.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(Cols(12, (Px(76), Frame(i, 76)), (Star(), ti))); }
        // Nur sagen, wer es trägt oder tragen kann
        if (owner != null || !usable) p.Children.Add(new Border { Child = Mid(T(owner != null ? $"Wird getragen von: {Data.Classes[owner.Cls].Name}" : $"Nur für: {Data.Classes[i.Cls].Name}", 15, Accent, true)), Background = B(Ui.Row), BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Padding = new Thickness(8, 5, 8, 6), Margin = new Thickness(0, 12, 0, 0) });
        Button Main(string n, Action a, bool on, string ic) { var b = Btn(n, () => Do(a), on); if (on) b.Tag = Bmp(Sprites.Small(ic, 0xFF3A2A10), 2); else Look(b, Blue, ic); b.FontSize = 15; b.Height = 40; b.Margin = new Thickness(0, 8, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Stretch; System.Windows.Automation.AutomationProperties.SetName(b, n); return b; }
        if (owner != null) p.Children.Add(Main("Ablegen", () => G.Unequip(owner, i.Slot), false, IcDown)); else if (usable) p.Children.Add(Main("Anlegen", () => { G.Equip(hero, i); _note = $"{name} trägt jetzt {Data.ItemName(i)}."; }, true, IcUp)); else if (Data.Classes[i.Cls].UnlockStage <= S.BestStage) p.Children.Add(Main($"Zu {Data.Classes[i.Cls].Name} wechseln", () => { _hero = i.Cls; _filter = -1; }, false, IcSwap));
        var tabs = H(); tabs.Margin = new Thickness(0, 9, 0, 0); string[] tn = ["Werte", "Würfel", "Edelsteine"]; foreach (int k in new[] { 0, 2, 1 }) { int q = k; var b = Btn(tn[k], () => Do(() => _itemTab = q), _itemTab == k, k != 1 || Data.Open(S, "Würfel")); b.Padding = new Thickness(11, 4, 11, 6); b.Margin = new Thickness(0, 0, 5, 0); if (k > 0 && _itemTab != k) b.Tag = Bmp(Sprites.Small(k == 1 ? IcDie : IcGem, k == 1 ? 0xFFF8F0DC : 0xFFC79BFF), 2); if (k == 1) { b.ToolTip = b.IsEnabled ? "Zusatzwerte neu auslosen oder das Teil veredeln" : $"Ab Stufe {Data.StageName(4)}"; ToolTipService.SetShowOnDisabled(b, true); } tabs.Children.Add(b); } p.Children.Add(tabs);
        if (_itemTab == 1 && Data.Open(S, "Würfel")) Dice(p, i, rc); else if (_itemTab == 2) Inlays(p, i);
        else
        {
            if (owner == null && usable)
            {
                // Werte beider Teile, links das angelegte, rechts das neue
                p.Children.Add(Table(worn, i));
                Extra("Angelegt", worn); Extra("Aus dem Beutel", i);
            }
            else { p.Children.Add(T("Werte dieses Teils", 13, Txt, true, 12)); if (i.Atk > 0) p.Children.Add(Row("Angriff", "+" + Fmt.N(i.Atk))); if (i.Hp > 0) p.Children.Add(Row("Leben", "+" + Fmt.N(i.Hp))); if (i.Def > 0) p.Children.Add(Row("Rüstung", "+" + Fmt.N(i.Def))); foreach (var a in i.Affixes) p.Children.Add(Row(Data.Stats[(int)a.Stat].Name, $"+{Num(a.Value)} %")); GemLines(p, i); Extra("Besonderheit", i); }
            void Extra(string h, Item? x)
            {
                if (x == null || x.Power < 0 && x.Set < 0 && (x.Gems.Count == 0 || h == "Besonderheit")) return; p.Children.Add(T(h, 13, Txt, true, 12)); if (h != "Besonderheit") GemLines(p, x); if (x.Power >= 0) p.Children.Add(T($"{Data.Powers[x.Power].Name}: {Data.Powers[x.Power].Desc}", 12, B(0xFFFFE27A), false, 3));
                if (x.Set >= 0) { int cnt = hero.Gear.Count(g => g?.Set == x.Set); p.Children.Add(T($"Set {Data.Sets[x.Set].Name} ({cnt} getragen)", 13, Accent, true, 5)); p.Children.Add(T(SetText(Data.Sets[x.Set], cnt), 12, Dim)); }
            }
        }
        var w2 = new WrapPanel { Margin = new Thickness(14, 8, 14, 8) }; void A(string n, string tip, Action a, uint col, string ic, bool en = true) { var b = Look(Btn(n, () => Do(a), false, en), col, ic); b.Padding = new Thickness(9, 5, 10, 7); b.ToolTip = tip; b.Margin = new Thickness(0, 0, 6, 0); w2.Children.Add(b); }
        if (owner == null) A($"Zerlegen (+{Fmt.N(i.Dust)})", i.Rarity >= 2 ? $"Zerstört das Teil. Gibt Staub und {i.Rarity - 1} {Smithy.All[i.Level % 80 / 10].Name}" : "Zerstört das Teil und gibt Staub", () => { Smash([i]); _sel = null; }, Red, IcSmash, !i.Locked); A(i.Locked ? "Entsperren" : "Sperren", "Gesperrte Teile werden nie zerlegt, verschmolzen oder automatisch ersetzt", () => i.Locked = !i.Locked, i.Locked ? Gold : Blue, i.Locked ? IcOpen : IcLock);
        var d = new DockPanel(); DockPanel.SetDock(w2, Dock.Bottom); d.Children.Add(w2); d.Children.Add(new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); return Box(d, 0, B(Sprites.Mix(Ui.Card, col, .5)));
    }
    /// <summary>Zusatzwerte mit Balken: wie nah ist der Wurf am Bestwert?</summary>
    static void Affixes(StackPanel p, Item i)
    {
        foreach (var a in i.Affixes) { var d = Data.Stats[(int)a.Stat]; double m = 1 + i.Rarity * .12, q = (a.Value / m - d.Min) / (d.Max - d.Min); p.Children.Add(Row(d.Name, $"+{Num(a.Value)} %", q > .85 ? B(0xFFFFE27A) : Accent)); var pr = Progress(Math.Clamp(q, .03, 1), q > .85 ? B(0xFFFFE27A) : Accent, 3); pr.Margin = new Thickness(0, 2, 0, 3); pr.ToolTip = $"Möglich: {Num(d.Min * m)} bis {Num(d.Max * m)} %"; p.Children.Add(pr); }
    }
    int _inlay;
    /// <summary>Fassungen dieses Teils: Fassung wählen, dann einen Stein aus dem Vorrat</summary>
    void Inlays(StackPanel p, Item i)
    {
        int n = Data.Sockets(i.Rarity); p.Children.Add(T("Fassungen", 13, Txt, true, 12)); if (n == 0) { p.Children.Add(T($"Dieses Teil hat keine. Fassungen gibt es ab der Seltenheit {Data.Rarities[2]}, ab {Data.Rarities[4]} sind es zwei und ab {Data.Rarities[6]} drei.", 13, Dim)); return; }
        if (_inlay >= n) _inlay = 0; var row = H(); row.Margin = new Thickness(0, 6, 0, 0);
        for (int k = 0; k < n; k++)
        {
            int at = k, q = k < i.Gems.Count ? i.Gems[k] : 0; var b = Btn(q > 0 ? V(Pic(Sprites.GemIcon(q / 100), 3), Center(T($"Stufe {q % 100}", 11, Dim))) : T("Leer", 12, Dim), () => Do(() => { if (_inlay == at && q > 0) G.Unlay(i, at); _inlay = at; }), _inlay == k); b.Width = b.Height = 78; b.Padding = new Thickness(2); b.Margin = new Thickness(0, 0, 8, 0); AutomationProperties.SetName(b, $"Fassung {k + 1}");
            if (q > 0) b.ToolTip = $"{Data.Gems[q / 100].Name}: +{Num(Data.InlayBonus(q))} % {Data.Stats[(int)Data.Gems[q / 100].Stat].Name}. Gewählte Fassung noch einmal klicken: Stein herausnehmen."; row.Children.Add(b);
        }
        p.Children.Add(row); GemLines(p, i); p.Children.Add(T("In Ausrüstung wirkt ein Stein mit halber Kraft, jede Art passt einmal in jedes Teil. Herausnehmen kostet nichts, und beim Zerlegen bekommst du ihn zurück.", 12, Dim, false, 8));
        p.Children.Add(T("Dein Vorrat", 13, Txt, true, 12)); if (S.Gems.Count == 0) { p.Children.Add(T("Leer. Edelsteine gibt es in der Kristallhöhle, im Turm, bei Kobolden und für Aufträge.", 12, Dim)); return; }
        var bag = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) }; foreach (var (k, c) in S.Gems.OrderByDescending(x => x.Key % 100).ThenBy(x => x.Key))
        {
            int key = k; bool twice = i.Gems.Where((_, m) => m != _inlay).Any(g => g / 100 == k / 100); var d = Data.Gems[k / 100]; var b = Btn(V(Pic(Sprites.GemIcon(k / 100), 2), Center(T($"St. {k % 100}  ×{c}", 11, Dim))), () => Do(() => { if (G.Inlay(i, _inlay, key) && i.Gems.Count < n) _inlay = i.Gems.Count; }), false, !twice); b.Padding = new Thickness(7, 5, 7, 6); b.Margin = new Thickness(0, 0, 6, 6);
            b.ToolTip = $"{d.Name}: +{Num(Data.InlayBonus(k))} % {Data.Stats[(int)d.Stat].Name}" + (twice ? "\nSteckt schon in diesem Teil." : ""); ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, $"Stein: {d.Name} {k % 100}"); bag.Children.Add(b);
        }
        p.Children.Add(bag); var best = Look(Btn("Beste einsetzen", () => Do(() => G.InlayBest(i))), Violet, IcGem); best.HorizontalAlignment = HorizontalAlignment.Left; best.Margin = new Thickness(0, 6, 0, 0); p.Children.Add(best);
    }
    void Dice(StackPanel p, Item i, Brush rc)
    {
        p.Children.Add(T("Zusatzwerte", 13, Txt, true, 12)); if (i.Affixes.Count == 0) p.Children.Add(T("Gewöhnliche Gegenstände haben keine. Veredle ihn zuerst.", 12, Dim)); Affixes(p, i);
        void D(string n, string d, double cost, bool can, Func<bool> f) { cost = G.Cost(cost); var b = Look(Btn($"{Fmt.N(cost)} Staub", () => Do(() => f()), false, can && S.Dust >= cost), Violet, n == "Veredeln" ? IcUp : IcDie); b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new Thickness(8, 0, 0, 0); System.Windows.Automation.AutomationProperties.SetName(b, n); var dp = new DockPanel(); DockPanel.SetDock(b, Dock.Right); dp.Children.Add(b); dp.Children.Add(V(T(n, 13, Txt, true), T(d, 12, Dim))); p.Children.Add(new Border { Child = dp, Background = B(Ui.Row), CornerRadius = new CornerRadius(3), Padding = new Thickness(11, 9, 9, 9), Margin = new Thickness(0, 8, 0, 0) }); }
        int mx = Data.MaxAffixes(i.Rarity); D("Neu würfeln", "Lost alle Zusatzwerte neu aus. Jeder Wurf kostet 25 % mehr.", Game.RerollCost(i), i.Affixes.Count > 0, () => G.Reroll(i)); D("Wert hinzufügen", $"{i.Affixes.Count} von {mx} Zusatzwerten", Game.AddCost(i), i.Affixes.Count < mx, () => G.AddRoll(i)); D("Veredeln", i.Rarity >= 9 ? "Höchste Seltenheit erreicht" : i.Rarity >= G.RarityMax ? $"Weiter ab Stufe {Data.StageName(Data.RarityFrom[i.Rarity])}" : $"Wird {Data.Rarities[i.Rarity + 1]}" + (i.Rarity == 3 ? " mit Spezialkraft" : ""), Game.UpgradeCost(i), i.Rarity < G.RarityMax, () => { bool ok = G.Upgrade(i); if (ok) Melt([i], [i], "VEREDELT", Places([i])); return ok; }); p.Children.Add(T($"Dein Vorrat: {Fmt.N(S.Dust)} Staub", 12, Dim, false, 9));
    }

    // ---------- Dungeons ----------
    readonly int[] _level = new int[6];
    FrameworkElement DungeonPage()
    {
        var p = new StackPanel(); var next = new ContentControl { Focusable = false }; void N() => next.Content = T(S.Keys >= S.KeyMax ? "Voll" : $"Nächster in {TimeSpan.FromSeconds(1800 - S.KeyTime):mm\\:ss}", 12, Dim); N(); _live.Add(N);
        var top = new DockPanel { Margin = new Thickness(0, 0, 9, 10) }; if (G.Run != null) { var lv = Btn(G.Run.Trial != null ? "Prüfung verlassen" : "Dungeon verlassen", () => Do(G.LeaveRun)); lv.ToolTip = "Der Schlüssel ist dann verbraucht"; DockPanel.SetDock(lv, Dock.Right); top.Children.Add(lv); } top.Children.Add(H(T($"{S.Keys} Schlüssel", 18, B(0xFFFFE27A), true), Pad(next, 12, 0, 7), Pad(T("Weitere gibt es von Bossen und für Aufträge.", 12, Dim), 14, 0, 7))); p.Children.Add(top);
        var g = new UniformGrid { Columns = 2 };
        for (int i = 0; i < 6; i++)
        {
            int k = i; var d = Data.Dungeons[i]; bool open = S.BestStage >= d.Unlock, tower = i == Data.Tower, run = G.Run?.Id == i; int max = S.Dungeon[i] + 1; if (_level[i] == 0 || _level[i] > max) _level[i] = max; var why = G.CannotEnter(i); var act = Data.Acts[d.Theme]; var bossDef = act.Boss;
            var art = new Plate { Width = 188, Metal = C(d.Color), Fill = Vista(188, 168, d.Theme, d, i * 7 + 2, .22), Child = Pic(Sprites.Monster(bossDef.Sprite, bossDef.Hue, bossDef.Sat, bossDef.Light, true), 2.5, open ? 1 : .08), ClipToBounds = true }; ((Image)art.Child).VerticalAlignment = VerticalAlignment.Bottom; ((Image)art.Child).Margin = new Thickness(0, 0, 0, 12);
            var info = V(T(d.Name, 15, open ? B(d.Color) : Dim, true), T(d.Desc, 12, Dim), T("Beute: " + d.Loot, 12, Txt, false, 5)); if (!open) info.Children.Add(T(why!, 13, Bad, true, 8));
            else if (tower) info.Children.Add(T(S.Tower == 0 ? "Noch nie betreten" : $"Rekord: Etage {S.Tower} (+{S.Tower} % Angriff und Leben)", 12, Good, false, 5));
            else { int fl = Math.Min(5, 2 + _level[i] / 4); var ls = H(Btn("−", () => Do(() => _level[k]--), false, _level[i] > 1), Pad(T($"Stufe {_level[i]}", 14, Txt, true), 10, 0, 5), Pad(Btn("+", () => Do(() => _level[k]++), false, _level[i] < max), 10), Pad(T($"{fl} Etagen, Gegner wie {Data.StageName(Run.StageOf(i, _level[i]))}", 11, Dim), 12, 150, 1)); ls.Margin = new Thickness(0, 7, 0, 0); info.Children.Add(ls); }
            if (open) { var bt = H(Btn(run ? "Läuft gerade" : "Betreten (1 Schlüssel)", () => Do(() => { if (G.Enter(k, _level[k])) Hide(); }), why == null, why == null)); if (S.Has("autodun")) { var au = Btn(S.AutoDungeon == i ? "Automatisch: an" : "Automatisch", () => Do(() => S.AutoDungeon = S.AutoDungeon == k ? -1 : k), S.AutoDungeon == i); au.Margin = new Thickness(6, 0, 0, 0); bt.Children.Add(au); } bt.Margin = new Thickness(0, 9, 0, 0); info.Children.Add(bt); if (why != null && !run) info.Children.Add(T(why, 11, Dim, false, 4)); }
            var bx = Box(Cols(13, (Px(188), art), (Star(), info)), 11, open ? B(run ? d.Color : Sprites.Mix(Ui.Card, d.Color, .6)) : null); bx.Margin = new Thickness(0, 0, 9, 9); g.Children.Add(bx);
        }
        p.Children.Add(g); p.Children.Add(T("In Dungeons heilt ihr kaum. Schreine geben Segen für den ganzen Lauf, Quellen heilen, Fallen kosten Leben. Am Ende der letzten Etage wartet ein Boss. Je höher die Stufe, desto besser die Beute.", 12, Dim, false, 2)); return Scroll(p);
    }
    // ---------- Aufträge ----------
    /// <summary>Waren des fahrenden Händlers, solange er in der Nähe ist</summary>
    UIElement ShopBox()
    {
        if (S.Shop.Count == 0) return T(S.BestStage < Game.EventStage ? "" : "Zurzeit ist kein Händler in der Nähe. Ab und zu trefft ihr unterwegs einen.", 12, Dim); var left = T("", 12, Dim); void U() => left.Text = $"Zieht in {Math.Max(1, (int)Math.Ceiling(S.ShopLeft / 60))} Minuten weiter"; U(); _live.Add(U);
        var row = new UniformGrid { Rows = 1, Margin = new Thickness(0, 10, 0, 0) }; foreach (var of in S.Shop)
        {
            var o = of; string[] n = ["", "Schlüssel", $"Edelstein St. {o.Amount}", $"{Fmt.N(o.Amount)} Staub", "Wundertüte"], ds = ["", "Für einen Dungeon", "Zufällige Sorte", "Zum Würfeln und Veredeln", "Tier, Legendäres, Gold … oder nur eine Socke"];
            FrameworkElement pic = o.Item != null ? ItemPic(o.Item, 3) : Pic(o.Kind switch { 0 => Sprites.Icon(6 + 3, 3), 1 => Sprites.Misc("key"), 2 => Sprites.GemIcon(3), 3 => Sprites.Misc("dust"), _ => Sprites.Misc("sack") }, o.Kind == 2 ? 4 : 3, o.Sold ? .25 : 1); pic.Height = 72;
            uint col = o.Item != null ? Data.RarityColor[o.Item.Rarity] : 0xFFFFE27A; var name = T(o.Sold ? "Verkauft" : o.Item != null ? Data.ItemName(o.Item) : n[o.Kind], 13, o.Sold ? Dim : B(col), true); name.TextAlignment = TextAlignment.Center; name.Height = 38; var sub = T(o.Sold ? "" : o.Item != null ? $"{Data.Rarities[o.Item.Rarity]} · Stufe {o.Item.Level}" : ds[o.Kind], 11, Dim); sub.TextAlignment = TextAlignment.Center; sub.Height = 32;
            var b = Btn(o.Sold ? "–" : Fmt.N(o.Price) + " Gold", () => Do(() => { if (G.BuyOffer(o) is { } m) _note = m; }), false, !o.Sold && S.Gold >= o.Price); if (!o.Sold) _live.Add(() => b.IsEnabled = S.Gold >= o.Price); var card = new Border { Child = V(pic, name, sub, b), Padding = new Thickness(10), Margin = new Thickness(0, 0, 8, 0), Background = B(0x70000000), BorderBrush = B(o.Sold ? Ui.Edge : Sprites.Mix(col, 0xFF000000, .4)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3) }; if (o.Item != null) { card.ToolTip = Tip(o.Item); ToolTipService.SetInitialShowDelay(card, 250); } row.Children.Add(card);
        }
        var face = Pic(Sprites.Mob("haendler", 0, .6, .5, 0), 3); _anim.Add(f => face.Source = Bmp(Sprites.Mob("haendler", 0, .6, .5, f % 8), 3)); face.VerticalAlignment = VerticalAlignment.Center;
        var x = Box(Cols(14, (Px(132), face), (Star(), V(T("Fahrender Händler", 18, null, true), left, row, T(_note, 13, Good, false, 8)))), 12, B(0xFFFFD75E)); x.Margin = new Thickness(0, 0, 9, 16); return x;
    }
    FrameworkElement QuestPage()
    {
        var p = V(GuideBox()); if (S.ShopLeft > 0) p.Children.Add(new Border { Child = ShopBox(), Margin = new Thickness(0, 14, 0, 0) }); foreach (var x in new[] { T("Aufträge am Brett", 18, Txt, true, 18), T(S.BestStage < 3 ? $"Ab Stufe {Data.StageName(3).Split(' ')[0]} hängen hier zusätzlich Aufträge, die nie ausgehen." : "Sobald du einen abholst, hängt ein neuer am Brett. Jeder fünfte bringt zusätzlich 1 Ruhm.", 13, Dim) }) p.Children.Add(x); foreach (var q in S.Quests)
        {
            var qq = q; var c = new ContentControl { Focusable = false }; bool done = G.QuestProgress(q) >= q.Goal; void U() => c.Content = V(T(string.Format(Data.QuestTypes[qq.Type].Text, Fmt.N(qq.Goal)).Replace("ße 1 Dungeons", "ße 1 Dungeon"), 15, Txt, true), T("Belohnung: " + G.QuestReward(qq), 13, B(0xFFFFE27A)), T($"{Fmt.N(G.QuestProgress(qq))} von {Fmt.N(qq.Goal)}", 12, Dim, false, 4), Progress(G.QuestProgress(qq) / qq.Goal, done ? Good : Accent)); U(); _live.Add(() => { U(); if (!done && G.QuestProgress(qq) >= qq.Goal) { done = true; Dispatcher.BeginInvoke(Refresh); } });
            var b = Btn("Abholen", () => Do(() => G.Claim(qq)), done, done); b.VerticalAlignment = VerticalAlignment.Center; b.Margin = new Thickness(16, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); var ri = new Border { Child = Pic(q.Reward switch { 0 => Sprites.Misc("key"), 1 => Sprites.GemIcon(q.Type % 6), 2 => Sprites.Misc("dust"), _ => Sprites.Misc("coin") }, q.Reward == 3 ? 6 : 3), Width = 66, Height = 66, Margin = new Thickness(0, 0, 14, 0), Background = B(Ui.Pit) }; DockPanel.SetDock(ri, Dock.Left); var d = new DockPanel(); d.Children.Add(b); d.Children.Add(ri); d.Children.Add(c); var bx = Box(d, 10, done ? Good : null); bx.Margin = new Thickness(0, 10, 9, 0); p.Children.Add(bx);
        }
        p.Children.Add(T($"Bisher erfüllt: {Fmt.N(S.QuestsDone)}", 12, Dim, false, 12)); if (S.ShopLeft <= 0) p.Children.Add(ShopBox()); return Scroll(p);
    }
    // ---------- Ruhm ----------
    FrameworkElement FamePage()
    {
        var g = new UniformGrid { Columns = 3 };
        foreach (var u in Data.Unlocks.OrderBy(u => S.Has(u.Id)))
        {
            bool has = S.Has(u.Id), st = S.BestStage >= u.Stage; var b = Btn(has ? "Freigeschaltet" : st ? $"{u.Cost} Ruhm" : $"Ab Stufe {Data.StageName(u.Stage)}", () => Do(() => G.Buy(u)), !has && st && S.Fame >= u.Cost, !has && st && S.Fame >= u.Cost); b.Margin = new Thickness(0, 9, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Left;
            var tx = V(T(u.Name, 14, has ? Good : st ? Txt : Dim, true), T(u.Desc, 12, Dim), b); var bx = Box(u.Skin >= 0 ? Cols(10, (Star(), tx), (Px(76), HeroPic(u.Skin % 3, u.Skin, 2, 10, 38, has || st ? 1 : .3))) : tx, 12, has ? B(0xFF35503A) : null); bx.Margin = new Thickness(0, 0, 9, 9); g.Children.Add(bx);
        }
        return Scroll(V(T($"{Fmt.N(S.Fame)} Ruhm", 18, B(0xFFFFE27A), true), T("Ruhm bekommst du für erste Bosssiege, neue Dungeon-Stufen, Turmrekorde, Erfolge und Aufträge. Freischaltungen bleiben für immer, auch nach einem Systemneustart.", 13, Dim, false, 2), Pad(g, 0, 0, 12)));
    }

    // ---------- Welt ----------
    FrameworkElement World()
    {
        if (_diff < 0) _diff = S.Stage / 80; int maxD = Math.Max(4, S.MaxStage / 80); var ds = new WrapPanel(); for (int d = 0; d <= maxD; d++) { int k = d; var b = Btn(d < 5 ? Data.Difficulties[d] : $"Endlos {d - 4}", () => Do(() => _diff = k), _diff == d, d * 80 <= S.MaxStage); b.Margin = new Thickness(0, 0, 6, 6); ds.Children.Add(b); }
        var auto = Btn(S.AutoAdvance ? "Vorrücken: an" : "Vorrücken: aus", () => Do(() => { S.AutoAdvance = !S.AutoAdvance; S.HoldClears = 0; }), S.AutoAdvance); DockPanel.SetDock(auto, Dock.Right); auto.VerticalAlignment = VerticalAlignment.Top; var top = new DockPanel { Margin = new Thickness(0, 0, 0, 6) }; top.Children.Add(auto); top.Children.Add(ds); var p = V(top);
        for (int a = 0; a < 8; a++)
        {
            var act = Data.Acts[a]; var row = new UniformGrid { Rows = 1, Margin = new Thickness(0, 10, 0, 0) };
            for (int s = 0; s < 10; s++) { int g = _diff * 80 + a * 10 + s; bool boss = s is 4 or 9; var b = Btn(boss ? $"Boss {s + 1}" : $"{s + 1}", () => Do(() => G.GoTo(g)), S.Stage == g, g <= S.MaxStage, 10); b.Margin = new Thickness(0, 0, 6, 0); b.Padding = new Thickness(4, 7, 4, 7); if (S.Stage != g && g <= S.MaxStage) b.Background = Grad(Sprites.Mix(Ui.Ink, boss ? 0xFFFF5A60 : Tone(a), .55), Sprites.Mix(Ui.Ink, boss ? 0xFFFF5A60 : Tone(a), .36)); if (boss && S.BestStage >= a * 10) { b.ToolTip = BossMoves.Tip(s == 4 ? act.MidBoss : act.Boss); ToolTipService.SetShowOnDisabled(b, true); } row.Children.Add(b); }
            var mobs = new UniformGrid { Rows = 2, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(14, 0, 0, 0) }; foreach (var m in act.Mobs) mobs.Children.Add(Pad(Pic(Sprites.Monster(m.Sprite, m.Hue, m.Sat, m.Light, false), 2, S.Bestiary.ContainsKey(m.Name) ? 1 : .18), 5)); DockPanel.SetDock(mobs, Dock.Right); var hd = new DockPanel(); hd.Children.Add(mobs);
            hd.Children.Add(V(T(S.BestStage >= a * 10 ? $"Akt {a + 1}: {act.Name}" : $"Akt {a + 1}: ???", 15, Txt, true), T(S.BestStage >= a * 10 ? Data.Story[a] : "Noch unerforscht.", 12, Dim), T(S.BestStage >= a * 10 ? $"Bosse: {act.MidBoss.Name}; {act.Boss.Name}" : "", 12, B(0xFFFF9A92), false, 2))); bool seen = S.BestStage >= a * 10; var ban = new Border { Child = new Border { Child = hd, Padding = new Thickness(12, 9, 12, 9), Background = new LinearGradientBrush(new GradientStopCollection { new(C(0xB0080510), 0), new(C(0x70080510), .45), new(C(0x00080510), 1) }, new Point(0, 0), new Point(1, 0)) }, Background = seen ? Vista(1140, 118, a, null, a + 20, .1) : B(Ui.Pit), BorderBrush = B(Ui.Edge2), BorderThickness = new Thickness(1) }; foreach (var e in hd.Children) if (e is StackPanel sp) foreach (TextBlock tb in sp.Children) tb.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Opacity = 1 }; if (seen) foreach (var e in hd.Children) if (e is StackPanel sp) ((TextBlock)sp.Children[1]).Foreground = Txt; var bx = Box(V(ban, row), 9); bx.Margin = new Thickness(0, 0, 9, 9); p.Children.Add(bx);
        }
        return Scroll(p);
    }

    // ---------- Haustiere ----------
    FrameworkElement PetsPage()
    {
        var g = new UniformGrid { Columns = 3 };
        for (int i = 0; i < Data.Pets.Length; i++)
        {
            int k = i, lv = S.Pets[i]; var d = Data.Pets[i]; bool on = S.Pet == i; var b = Btn(on ? "Begleitet dich" : "Mitnehmen", () => Do(() => G.ChoosePet(on ? -1 : k)), on, lv > 0); b.Margin = new Thickness(0, 12, 0, 0); System.Windows.Automation.AutomationProperties.SetName(b, d.Name + (on ? " wegschicken" : " mitnehmen"));
            uint pc = Sprites.Hsl(d.Hue, .7, .6); var pim = Pic(Sprites.Monster(d.Sprite, d.Hue, d.Sat, d.Light, false), 4, lv > 0 ? 1 : .15); pim.VerticalAlignment = VerticalAlignment.Bottom; pim.Margin = new Thickness(0, 0, 0, 14); var pic = new Border { Child = pim, Height = 142, Margin = new Thickness(0, 0, 0, 8), Background = lv > 0 ? Vista(390, 142, new[] { 1, 0, 2, 6, 5, 3 }[i], null, i + 3, .2) : B(Ui.Pit) };
            var bx = Box(V(pic, T(d.Name, 15, lv > 0 ? Txt : Dim, true), T(lv > 0 ? $"Stufe {lv} von {Data.MaxPetLevel}" : "Noch nicht gefunden", 12, lv > 0 ? Accent : Dim), T($"+{Num(Data.PetBonus(i, Math.Max(1, lv)))} % {Data.Stats[(int)d.Stat].Name}", 13, lv > 0 ? Good : Dim, false, 4), b), 10, on ? Accent : lv > 0 ? B(Sprites.Mix(Ui.Card, pc, .55)) : null); bx.Margin = new Thickness(0, 0, 9, 9); g.Children.Add(bx);
        }
        return Scroll(V(T("Haustiere findest du bei Bossen und Fokus-Expeditionen. Doppelte Funde erhöhen die Stufe. Dein Begleiter stärkt die ganze Gruppe und öffnet liegen gebliebene Truhen.", 13, Dim), Pad(g, 0, 0, 12)));
    }

    // ---------- Training ----------
    FrameworkElement Training()
    {
        var g = new UniformGrid { Columns = 2 };
        for (int i = 0; i < 6; i++)
        {
            int k = i; var u = Data.Upgrades[i]; double c = G.UpgradeCostOf(i); var one = Btn($"{Fmt.N(c)} Gold", () => Do(() => G.BuyUpgrade(k))); var ten = Btn("Max", () => Do(() => { for (int n = 0; n < 500 && G.BuyUpgrade(k); n++) ; })); ten.Margin = new Thickness(6, 0, 0, 0); void En() => one.IsEnabled = ten.IsEnabled = S.Gold >= G.UpgradeCostOf(k); En(); _live.Add(En);
            var r = H(one, ten); r.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(r, Dock.Right); var d = new DockPanel(); d.Children.Add(r); (Stat s, uint c) tc = i switch { 0 => (Stat.Atk, 0xFFFF6B5E), 1 => (Stat.Hp, 0xFFFF7FB0), 2 => (Stat.Def, 0xFF6FB4FF), 3 => (Stat.Gold, 0xFFFFD040), 4 => (Stat.Magic, 0xFF8CE868), _ => (Stat.Xp, 0xFFC78BFF) }; var ti = new Border { Child = Pic(Tree.StatIcon(tc.s, tc.c), 4), Width = 52, Height = 52, Margin = new Thickness(0, 0, 12, 0), Background = B(Sprites.Mix(Ui.Ink, tc.c, .3)) }; DockPanel.SetDock(ti, Dock.Left); d.Children.Add(ti); d.Children.Add(V(H(T(u.Name, 14, Txt, true), Pad(T($"Stufe {S.Upgrades[i]}", 12, Accent), 8, 0, 2)), T(u.Desc, 12, Dim))); var b = Box(d, 12, B(Sprites.Mix(Ui.Card, tc.c, .5))); b.Margin = new Thickness(0, 0, 9, 9); g.Children.Add(b);
        }
        double ker = G.KernelsOnRebirth; var reb = Btn(_confirmRebirth ? "Wirklich neu starten" : "Systemneustart", () => Do(() => { if (_confirmRebirth) { G.Rebirth(); _confirmRebirth = false; } else _confirmRebirth = true; }), _confirmRebirth, ker > 0); reb.HorizontalAlignment = HorizontalAlignment.Left; reb.Margin = new Thickness(0, 10, 0, 0);
        var rb = Box(V(T("Systemneustart", 15, Txt, true), T("Beginne von vorn und erhalte Kerne. Jeder Kern gibt dauerhaft +5 % Angriff und Leben sowie +3 % Gold. Stufen, Level, Gold, Training und nicht gesperrte Gegenstände gehen verloren. Staub, Material, Schmiederang, Erfolge und freigeschaltete Helden bleiben.", 13, Dim, false, 4), T(ker > 0 ? $"Du würdest {Fmt.N(ker)} Kerne erhalten." : $"Verfügbar ab Stufe {Data.StageName(30)}.", 13, ker > 0 ? Good : Dim, true, 8), reb)); rb.Margin = new Thickness(0, 4, 9, 0);
        return Scroll(V(g, rb));
    }

    // ---------- Fokus & Puls ----------
    FrameworkElement Focus_()
    {
        var clock = T("", 40, Txt, true); void Clock() => clock.Text = S.FocusLeft > 0 ? TimeSpan.FromSeconds(S.FocusLeft).ToString(@"mm\:ss") : "Bereit"; Clock(); _live.Add(Clock); bool was = S.FocusLeft > 0; _live.Add(() => { if (was != S.FocusLeft > 0) Dispatcher.BeginInvoke(Refresh); });
        var w = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; if (was) w.Children.Add(Btn("Abbrechen", () => Do(G.CancelFocus))); else foreach (var (m, r) in new[] { (15, "2 Gegenstände, mind. 1 Seltener"), (25, "3 Gegenstände, mind. 1 Epischer"), (50, "4 Gegenstände, mind. 1 Legendärer") }) { var b = Btn(V(T($"{m} Minuten", 15, Txt, true), T(r, 12, Dim)), () => Do(() => G.StartFocus(m)), false, true, 12); b.Margin = new Thickness(0, 0, 8, 8); b.Padding = new Thickness(14, 10, 14, 10); w.Children.Add(b); }
        var f = Box(V(T("Fokus-Expedition", 15, Txt, true), T("Arbeite konzentriert, während deine Helden auf Expedition gehen. Der Countdown läuft in der Leiste mit. Wer durchhält, bekommt garantierte Beute.", 13, Dim, false, 4), Pad(clock, 0, 0, 10), w));
        FrameworkElement Pulse(string n, string d, Func<double> v, Func<string> val, Func<bool> on) { var c = new ContentControl { Focusable = false }; void U() => c.Content = V(Row(n, val(), on() ? Good : Txt), Progress(v(), on() ? Good : Accent), T((on() ? "Aktiv: " : "") + d, 12, on() ? Good : Dim, false, 5)); U(); _live.Add(U); c.Margin = new Thickness(0, 12, 0, 0); return c; }
        var pu = G.Pulse; var q = Box(V(T("System-Puls", 15, Txt, true), T("Dein PC beeinflusst das Spiel. Alles wird nur lokal gelesen.", 13, Dim, false, 4), Pulse("CPU-Auslastung", "Ab 60 % überhitzen die Dungeons: +50 % Gold und mehr Elitegegner.", () => pu.Cpu / 100, () => $"{pu.Cpu:0} %", () => pu.Hot),
            Pulse("Abwesenheit", "Nach 3 Minuten ohne Eingabe: +25 % Erfahrung.", () => pu.Idle / 180, () => pu.Idle < 60 ? "Du bist da" : $"{pu.Idle / 60:0} min", () => pu.Away), Pulse("Tageszeit", "Zwischen 20 und 6 Uhr: +20 % Beuteglück.", () => DateTime.Now.TimeOfDay.TotalHours / 24, () => DateTime.Now.ToString("HH:mm"), () => pu.Night)));
        q.Margin = new Thickness(0, 12, 0, 0); return Scroll(V(f, q));
    }
    // ---------- Erfolge ----------
    FrameworkElement Achievements()
    {
        var g = new UniformGrid { Columns = 3 };
        foreach (var a in Data.Achievements.OrderBy(a => S.Achieved.Contains(a.Id)).ThenByDescending(a => a.Value(S) / a.Goal)) { bool ok = S.Achieved.Contains(a.Id); int rank = a.Name.EndsWith("III") || a.Name.Contains(" I") && !a.Name.EndsWith(" I") && !a.Name.EndsWith(" II") ? 2 : a.Name.EndsWith(" II") ? 1 : 0; uint cup = new[] { 0xFFD08A50u, 0xFFC8D4E4u, 0xFFFFD040u }[a.Name.Contains(" V") ? 2 : rank]; var cp = new Border { Child = Pic(Sprites.Small("11111111|1w1111.1|1w1111.1|.w11111.|..1111..|...11...|...11...|..1111..", cup), 3, ok ? 1 : .4), Width = 44, Height = 44, Background = B(Sprites.Mix(Ui.Ink, cup, ok ? .35 : .1)), VerticalAlignment = VerticalAlignment.Center }; var b = Box(Cols(10, (Px(44), cp), (Star(), V(T(a.Name, 13, ok ? Good : Txt, true), T(a.Desc, 12, Dim), Progress(ok ? 1 : a.Value(S) / a.Goal, ok ? Good : Accent, 4)))), 7, ok ? B(Sprites.Mix(Ui.Card, cup, .6)) : null); b.Margin = new Thickness(0, 0, 8, 8); g.Children.Add(b); }
        return Scroll(V(Pad(T($"{S.Achieved.Count} von {Data.Achievements.Length} Erfolgen: +{S.Achieved.Count} % Angriff    ·    {S.Bestiary.Count} von {Data.MonsterTypes} Monsterarten    ·    {Fmt.N(S.Kills)} Siege    ·    {TimeSpan.FromSeconds(S.PlaySeconds).TotalHours:0.0} Stunden gespielt", 13, Dim), 0), Pad(g, 0, 0, 10)));
    }
    // ---------- Updates ----------
    /// <summary>Für die Testbilder, dort gibt es keinen Host</summary>
    public Updater? UpTest; Updater? Up => _host?.Up ?? UpTest;
    public void UpdateChanged() { if (!IsVisible) return; if (_tab == 10 && Up!.State != UpState.Loading || _upShown != Up!.State) Refresh(); else if (_upText != null) _upText.Text = UpText(); }
    UpState _upShown; TextBlock? _upText;
    string UpText() => Up == null ? "" : Up.State switch
    {
        UpState.Checking => "Ich schaue auf GitHub nach ...", UpState.Current => $"Du hast mit {Updater.Mine} die neueste Version.", UpState.Loading => Up.Percent < 100 ? $"Version {Up.New!.Version} wird geladen: {Up.Percent} %" : "Geladen. Kurzer Probelauf, dann startet das Spiel neu ...",
        UpState.Found => $"Version {Up.New!.Version} ist da, du hast {Updater.Mine}. Das Spiel startet dabei kurz neu, dein Spielstand wird vorher gesichert.", UpState.Failed => Up.Error, _ => $"Du hast Version {Updater.Mine}."
    };
    void UpdateRows(Action<string, string, (string, bool, Action)[]> row)
    {
        if (Up is not { } u) return; _upShown = u.State; var look = ("Jetzt suchen", false, (Action)(() => _ = u.Check())); var notes = ("Was ist neu?", false, (Action)(() => Updater.Browse(u.New!.Page)));
        row("Version", UpText(), u.State switch { UpState.Found => [("Installieren", true, () => _ = u.Install()), notes], UpState.Failed when u.New != null => [("Noch einmal", true, () => _ = u.Install()), notes], UpState.Checking or UpState.Loading => [], _ => [look] });
        row("Automatisch nach Updates suchen", "Fragt GitHub beim Start und alle zwölf Stunden. Installiert wird erst, wenn du es sagst", [("An", S.Set.AutoUpdate, () => S.Set.AutoUpdate = true), ("Aus", !S.Set.AutoUpdate, () => S.Set.AutoUpdate = false)]);
    }
    // ---------- Optionen ----------
    FrameworkElement Options()
    {
        var left = new StackPanel(); var right = new StackPanel { Margin = new Thickness(6, 0, 0, 0) }; var p = left; var o = S.Set; void Part(StackPanel to, string n) { p = to; to.Children.Add(T(n, 17, null, true, to.Children.Count > 0 ? 10 : 0)); to.Children.Add(new Border { Height = 7 }); }
        void O(string n, string d, params (string t, bool on, Action a)[] c) { var r = H(); foreach (var (t, on, a) in c) { var b = Btn(t, () => Do(() => { a(); G.Rev++; }), on); b.Margin = new Thickness(6, 0, 0, 0); r.Children.Add(b); } r.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(r, Dock.Right); var dp = new DockPanel(); dp.Children.Add(r); var dt = T(d, 12, Dim); if (n == "Version") _upText = dt; dp.Children.Add(V(T(n, 13, Txt, true), dt)); var b2 = Box(dp, 10); b2.Margin = new Thickness(0, 0, 9, 7); p.Children.Add(b2); }
        (string, bool, Action)[] YN(bool v, Action<bool> set) => [("An", v, () => set(true)), ("Aus", !v, () => set(false))];
        void Re(Action a) { a(); _host?.Rescan(); }
        Part(left, "Anzeige"); O("Größe", "Pixelgröße der Figuren", ("Klein", o.Scale == 2, () => Re(() => o.Scale = 2)), ("Normal", o.Scale == 3, () => Re(() => o.Scale = 3)), ("Groß", o.Scale == 4, () => Re(() => o.Scale = 4)));
        int n = System.Windows.Forms.Screen.AllScreens.Length; if (n > 1) O("Bildschirm", "Auf welcher Leiste gespielt wird", Enumerable.Range(0, n).Select(i => (i == 0 ? "Haupt" : $"{i + 1}", o.Monitor == i, (Action)(() => Re(() => o.Monitor = i)))).ToArray());
        O("Position der Spielpille", "Wo in der Leiste Stufe und Gold stehen", ("Links", !o.HudRight, () => Re(() => o.HudRight = false)), ("Rechts", o.HudRight, () => Re(() => o.HudRight = true)));
        O("Landschaft", "Kulisse und Bewuchs je nach Akt. Verblasst, wenn ein Fenster dahinterliegt", ("Aus", !o.Decor, () => o.Decor = false), ("Nur Bewuchs", o.Decor && o.Landscape == 1, () => { o.Decor = true; o.Landscape = 1; }), ("Voll", o.Decor && o.Landscape == 2, () => { o.Decor = true; o.Landscape = 2; })); O("Effekte", "Dezent: wenig Leuchten und keine schwebenden Partikel", ("Dezent", !o.FullFx, () => o.FullFx = false), ("Voll", o.FullFx, () => o.FullFx = true)); O("Effektsymbole", "Kleine Zeichen über Helden, Gegnern und der Gruppe", YN(o.Icons, v => o.Icons = v)); O("Bei Vollbild ausblenden", "Das Spiel läuft unsichtbar weiter", YN(o.HideFullscreen, v => o.HideFullscreen = v));
        O("Töne", "Wichtiges: Bosse, seltene Funde, Haustiere und Fokus-Ende", ("Aus", o.Sound == 0, () => o.Sound = 0), ("Wichtiges", o.Sound == 1, () => { o.Sound = 1; Audio.Play(Sfx.Rare, 1); }), ("Alles", o.Sound == 2, () => { o.Sound = 2; Audio.Play(Sfx.Level, 2); }));
        Part(right, "Automatik"); O("Automatisch anlegen", "Die Gruppe sucht sich ihre Ausrüstung selbst aus", YN(o.AutoEquip, v => o.AutoEquip = v)); O("Edelsteine automatisch einsetzen", "Neue Edelsteine wandern von selbst in die Fassungen", YN(o.AutoGem, v => o.AutoGem = v)); O("Automatisch Punkte verteilen", "Fähigkeiten gleichmäßig steigern", YN(o.AutoSkill, v => { o.AutoSkill = v; if (v) G.AutoSkillAll(); }));
        O("Automatisch zerlegen", "Bis zu dieser Seltenheit", ("Nichts", o.SalvageBelow == 0, () => o.SalvageBelow = 0), ("Gewöhnlich", o.SalvageBelow == 1, () => o.SalvageBelow = 1), ("Ungewöhnlich", o.SalvageBelow == 2, () => o.SalvageBelow = 2), ("Selten", o.SalvageBelow == 3, () => o.SalvageBelow = 3));
        if (S.BestStage >= Game.EventStage) O("Verfluchte Schreine", "Mehr Gefahr und doppelte Beute bis zum Ende der Stufe", ("Nur auf Klick", !o.AutoShrine, () => o.AutoShrine = false), ("Immer annehmen", o.AutoShrine, () => o.AutoShrine = true));
        Part(left, "Updates"); UpdateRows((n, d, c) => O(n, d, c)); Part(right, "Programm und Spielstand"); O("Mit Windows starten", "Öffnet das Spiel nach der Anmeldung", YN(Host.Autostart, v => Host.Autostart = v));
        void Fresh(bool ok) { _confirmReset = false; _sel = null; _hero = _sub = 0; _filter = _diff = -1; _note = ok ? "" : "Das hat nicht geklappt, dein Spielstand ist unverändert."; if (ok) _tab = 0; }
        if (_confirmReset) O("Wirklich ganz von vorn beginnen?", "Helden, Ausrüstung, Sterne, Ruhm und Erfolge beginnen bei null. Dein jetziger Stand wird gesichert, du kannst ihn hier zurückholen.", ("Ja, neu anfangen", true, () => Fresh(G.Restart())), ("Abbrechen", false, () => _confirmReset = false));
        else O("Neu anfangen", _note != "" ? _note : "Beginnt das ganze Spiel von vorn. Deine Einstellungen bleiben", ("Neu anfangen", false, () => { _confirmReset = true; _note = ""; }));
        if (Save.Backups().FirstOrDefault() is { } bk) O("Gesicherter Spielstand", $"Vom {System.IO.File.GetLastWriteTime(bk):dd.MM.yyyy, HH:mm} Uhr. Dein jetziger Stand wird dafür gesichert", ("Zurückholen", false, () => Fresh(G.Restore())));
        O("Erkannte Leiste", $"{G.T.Source}, {G.T.Gates.Count} Symbole als Monstertore. Spielstand: {Save.Dir}", ("Neu erkennen", false, () => _host?.Rescan()), ("Spiel beenden", false, () => _host?.Quit()));
        Part(right, "Was die Effektsymbole bedeuten"); var leg = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        for (int i = 0; i < Status.All.Length; i++) { var d = Status.All[i]; var pc = Pic(Sprites.Cond((Cond)i), 3); pc.VerticalAlignment = VerticalAlignment.Center; var tx = V(T(d.Name, 13, B(d.Color), true), T(d.Text, 11, Dim)); tx.Margin = new Thickness(8, 0, 4, 0); var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) }; DockPanel.SetDock(pc, Dock.Left); row.Children.Add(pc); row.Children.Add(tx); leg.Children.Add(row); }
        var lb = Box(leg, 10); lb.Margin = new Thickness(0, 0, 9, 7); right.Children.Add(lb); return Scroll(Cols(6, (Star(), left), (Star(), right)));
    }
}
