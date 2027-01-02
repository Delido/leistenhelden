using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Leistenhelden;

static class Program
{
    public static void Log(string m) { try { Directory.CreateDirectory(Save.Dir); File.AppendAllText(Path.Combine(Save.Dir, "log.txt"), $"{DateTime.Now:s} {m}\n"); } catch { } }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "--sim") return Dev.Sim(a);
        if (a.Length > 1 && a[0] == "--speicher") return Measure.Memory(a[1]);
        if (a.Length > 1 && a[0] == "--fest") return Measure.Party(a[1]);
        if (a.Length > 1 && a[0] == "--werte") return Measure.Worth(a);
        if (a.Length > 1 && a[0] == "--gruppen") return Measure.Teams(a[1]);
        if (a.Length > 1 && a[0] == "--riesen") return Measure.Giants(a);
        if (a.Length > 1 && a[0] == "--klein") return Measure.Little(a[1]);
        if (a.Length > 3 && a[0] == "--seite") return Measure.Page(a[1], int.Parse(a[2]), a[3], a[4..]);
        if (a.Length > 1 && a[0] == "--weiter") return Measure.Onward(a);
        if (a.Length > 1 && a[0] == "--kampf") return Measure.Run(a);
        if (a.Length > 0 && a[0] == "--shot") return Dev.Shot(a[1]);
        if (a.Length > 1 && a[0] == "--sprites") return Dev.Export(a[1]);
        if (a.Length > 1 && a[0] == "--wiki") return Wiki.Write(a[1]); if (a.Length > 1 && a[0] == "--film") return Wiki.Film(a[1], a.Length > 2 ? a[2] : null);
        if (a.Length > 1 && a[0] == "--lauf") return Dev.Gaits(a[1]);
        if (a.Length > 1 && a[0] == "--kulisse") return Dev.Backdrops(a[1]);
        if (a.Length > 1 && a[0] == "--probe") return Dev.Probe(a[1]);
        string id = Save.Test ? "Leistenhelden.Test." + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Save.Dir)))[..12] + "." : "Leistenhelden.";   // Tests laufen neben dem echten Spiel
        using var mutex = new Mutex(true, id + "Einzelinstanz", out bool first);
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + "Zeigen");
        using var quit = new EventWaitHandle(false, EventResetMode.AutoReset, id + "Beenden");
        if (a.Contains("--quit")) { if (!first) quit.Set(); return 0; }
        if (!first && a.Contains("--updated")) try { first = mutex.WaitOne(30000); } catch (AbandonedMutexException) { first = true; }   // die alte Version beendet sich gerade
        if (!first) { show.Set(); return 0; }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log("Absturz: " + e.ExceptionObject);
        Forms.Application.EnableVisualStyles();
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (_, e) => { Log("Fehler: " + e.Exception); e.Handled = true; };
        using var host = new Host(app, a.Contains("--updated"));
        ThreadPool.RegisterWaitForSingleObject(show, (_, _) => app.Dispatcher.BeginInvoke(() => host.OpenPanel()), null, -1, false);
        ThreadPool.RegisterWaitForSingleObject(quit, (_, _) => app.Dispatcher.BeginInvoke(() => host.Quit()), null, -1, true);
        return app.Run();
    }
}

/// <summary>Verbindet Spiel, Overlay, Fenster, Infobereich und Desktop-Beobachtung.</summary>
sealed class Host : IDisposable
{
    readonly System.Windows.Application _app; public readonly Game G; readonly Strip _strip; readonly Panel _panel; readonly Forms.NotifyIcon _tray; readonly DispatcherTimer _timer; readonly CancellationTokenSource _stop = new(); public readonly Updater Up;
    readonly Stopwatch _sw = Stopwatch.StartNew(); double _last, _acc, _save, _fs; bool _fullscreen; volatile bool _rescan; static readonly bool Perf = Environment.GetEnvironmentVariable("TD_PERF") == "1"; double _pf, _p0; int _pn;
    Welcome? _welcome;
    public Host(System.Windows.Application app, bool updated = false)
    {
        _app = app; G = new Game(Save.Load()); var set = G.S.Set; try { G.T = _full = TaskbarScanner.Scan(set.Monitor, set.Scale, set.HudRight); } catch (Exception e) { Program.Log("Scan: " + e.Message); }
        Up = new Updater(() => G.S.Set, () => G.S.Write(), Quit); _strip = new Strip(G); _panel = new Panel(this); _strip.HudClick += TogglePanel; _strip.ShopClick += () => { OpenPanel(); _panel.ShowTab(4); }; G.Sound += s => { if (s == Sfx.Focus || G.S.Set.Visible && !_fullscreen) Audio.Play(s, G.S.Set.Sound); };
        G.StartStage(); _welcome = G.Offline(); if (_welcome != null) _strip.R.Notify("Willkommen zurück!", 0xFF7ED957); else if (G.S.PlaySeconds < 5) _strip.R.Notify("Klicke auf diese Pille, um deine Helden zu verwalten", 0xFFB57BF5);
        if (Environment.GetEnvironmentVariable("TD_DEMO") == "1") { G.S.Pets[0] = 1; G.ChoosePet(0); G.Drops.Add(new Drop { Chest = true, X = 60, Y = 40, Life = 60, Quality = 1 }); }
        if (Environment.GetEnvironmentVariable("TD_DEMO") == "dungeon") G.Enter(0, 1);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Öffnen", null, (_, _) => OpenPanel()); var vis = new Forms.ToolStripMenuItem("Spiel anzeigen") { Checked = set.Visible, CheckOnClick = true }; vis.Click += (_, _) => { set.Visible = vis.Checked; }; menu.Opening += (_, _) => vis.Checked = set.Visible; menu.Items.Add(vis);
        var upd = new Forms.ToolStripMenuItem("Nach Updates suchen", null, (_, _) => { if (Up.State != UpState.Found) _ = Up.Check(); _panel.ShowTab(10); OpenPanel(false); }); menu.Opening += (_, _) => upd.Text = Up.State == UpState.Found ? $"Version {Up.New!.Version} ist da" : "Nach Updates suchen"; menu.Items.Add(upd);
        if (updated) _strip.R.Notify($"Willkommen in Version {Updater.Mine}", 0xFF7ED957); Up.Found += r => _strip.R.Notify($"Version {r.Version} ist da. Du findest sie in den Optionen", 0xFFFFC94A); Up.Changed += _panel.UpdateChanged; if (Save.Test && Environment.GetEnvironmentVariable("TD_DEMO") == "update") Up.Found += r => { _ = Up.Install(); }; _ = Up.Watch();
        menu.Items.Add(new Forms.ToolStripSeparator()); menu.Items.Add("Beenden", null, (_, _) => Quit());
        _tray = new Forms.NotifyIcon { Text = "Leistenhelden", Icon = MakeIcon(), ContextMenuStrip = menu, Visible = true }; _tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) OpenPanel(); };
        _strip.HudMenu += () => menu.Show(Forms.Cursor.Position);
        Task.Run(ScanLoop); SystemEvents.DisplaySettingsChanged += OnDisplay; SystemEvents.SessionEnding += OnEnd;
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) }; _timer.Tick += (_, _) => Frame(); _timer.Start();
    }
    void OnDisplay(object? s, EventArgs e) => _rescan = true;
    void OnEnd(object s, SessionEndingEventArgs e) => G.S.Write();
    public void Rescan() => _rescan = true;
    async Task ScanLoop()
    {
        int empty = 0;
        while (!_stop.IsCancellationRequested)
        {
            for (int i = 0; i < 10 && !_rescan; i++) await Task.Delay(200); _rescan = false; var s = G.S.Set; if (_strip.Popup) continue;
            try { var t = TaskbarScanner.Scan(s.Monitor, s.Scale, s.HudRight); if (t.Gates.Count == 0 && G.T.Gates.Count > 0 && ++empty < 4) continue; empty = 0; if (!_strip.Popup && !Strip.PopupOpen(t) && (!t.SameLayout(_full) || t.Bar != _full.Bar)) _ = _app.Dispatcher.BeginInvoke(() => Apply(t)); } catch (Exception e) { Program.Log("Scan: " + e.Message); }
        }
    }
    void Apply(Terrain t)
    {
        _full = t; float f = t.W / G.T.W; G.T = Fit(); if (Math.Abs(f - 1) < .001f) return;
        G.Rescale(f);
    }
    volatile Terrain _full = new(); Cover _cover = Cover.Stay; bool _big;
    /// <summary>Das Gelände, wie es gerade gezeigt wird: normal, als kleine Bühne oder nur mit Pille</summary>
    Terrain Fit() => _cover switch { Cover.Small => _full.Small(true), Cover.Hide => _full.Small(false), _ => _full };
    /// <summary>Weicht aus, sobald ein maximiertes Fenster hinter den Figuren liegt, und kommt zurück, wenn es weg ist. Zwei gleiche Blicke hintereinander, damit nichts flackert.</summary>
    void Yield()
    {
        bool big = Maximized(), sure = big == _big; _big = big; if (!sure) return; var want = big ? G.S.Set.Covered : Cover.Stay;
        _strip.R.Clear = want == Cover.Clear; if (want == _cover || _strip.Popup) return; _cover = want; G.T = Fit();
    }
    bool Maximized()
    {
        for (int i = 1; i <= 7; i++) { var h = Native.GetAncestor(Native.WindowFromPoint(new Native.POINT { X = _full.Left + _full.Width * i / 8, Y = _full.Top + _full.Edge - 14 * _full.Scale }), 2); if (h != IntPtr.Zero && h != _panel.Hwnd && h != _strip.Handle && Native.IsZoomed(h)) return true; }
        return false;
    }
    int _pace = 30; bool _thrift; public static bool Thrifty(Saver s, bool battery) => s == Saver.On || s == Saver.Battery && battery;
    void Frame()
    {
        double now = _sw.Elapsed.TotalSeconds, dt = Math.Min(now - _last, 300); _last = now;   // nach Standby höchstens 5 Minuten nachholen
        bool vis = G.S.Set.Visible && !_fullscreen; G.Visual = vis || dt < .5; _acc += dt; if (dt > 1) G.Visual = false; const double st = 1 / 30.0; while (_acc >= st) { if (_acc < 2 * st) G.Mark(); G.Tick(st); _acc -= st; }
        G.Visual = true; if ((_fs -= dt) <= 0) { _fs = .5; _fullscreen = G.S.Set.HideFullscreen && IsFullscreen(); _strip.R.Behind = WindowBehind(); _thrift = Thrifty(G.S.Set.Saver, Forms.SystemInformation.PowerStatus.PowerLineStatus == Forms.PowerLineStatus.Offline); if (!_fullscreen) Yield(); }
        if ((_save += dt) > 30) { _save = 0; G.S.Write(); }
        if (_welcome is { } w && now > 1.5 && !_fullscreen) { _welcome = null; if (w.Away.TotalMinutes >= 10) _panel.Greet(w); }   // im Vollbild wartet die Karte
        _strip.R.PanelOpen = _panel.IsVisible; _strip.Panel = _panel.IsVisible ? _panel.Hwnd : IntPtr.Zero; bool smooth = G.S.Set.Smooth; if (vis && smooth) G.Glide(_acc / st, st, () => _strip.Frame(dt, true)); else if (vis) G.Between(_acc / st, () => _strip.Frame(dt, true)); else _strip.Frame(dt, false); _panel.Live(dt);
        int pace = vis && !_thrift && (smooth ? G.Lively : G.Busy) ? 15 : 30; if (_pace != pace) { _pace = pace; _timer.Interval = TimeSpan.FromMilliseconds(pace); }   // doppelt so viele Bilder, solange sich etwas bewegt
        if (Perf) { _pf += _sw.Elapsed.TotalSeconds - now; if (++_pn == 300) { Program.Log($"Leistung: {_pf / 300 * 1000:0.00} ms je Bild, {300 / (now - _p0):0} Bilder/s, übertragen {_strip.Sent / 3:0} %"); _strip.Sent = 0; _pn = 0; _pf = 0; _p0 = now; } }
    }
    /// <summary>Ist auf dem Spielbildschirm gerade ein Vollbildfenster zu sehen? Der Fokus darf dabei auf einem anderen Bildschirm liegen.</summary>
    /// <summary>Ist direkt über der Leiste etwas anderes als der Desktop zu sehen?</summary>
    bool WindowBehind()
    {
        for (int i = 1; i <= 7; i++)
        {
            var h = Native.GetAncestor(Native.WindowFromPoint(new Native.POINT { X = G.T.Left + G.T.Width * i / 8, Y = G.T.Top + G.T.BarTop - 14 * G.T.Scale }), 2); if (h == IntPtr.Zero || h == _panel.Hwnd) continue;
            if (Native.ClassOf(h) is not ("Progman" or "WorkerW" or "SmoothShell" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")) return true;
        }
        return false;
    }
    bool IsFullscreen()
    {
        if (Covers(Native.GetForegroundWindow())) return true;
        int bottom = G.T.Top + G.T.Height, height = Forms.Screen.FromPoint(new System.Drawing.Point(G.T.Left + G.T.Width / 2, bottom - 5)).Bounds.Height;
        for (int i = 1; i <= 3; i++)
            if (Covers(Native.GetAncestor(Native.WindowFromPoint(new Native.POINT { X = G.T.Left + G.T.Width * i / 4, Y = bottom - height * i / 4 }), 2))) return true;
        return false;
    }
    bool Covers(IntPtr h)
    {
        if (h == IntPtr.Zero || h == _strip.Handle || h == _panel.Hwnd || Native.ClassOf(h) is "Progman" or "WorkerW" or "SmoothShell" or "Shell_TrayWnd" or "XamlExplorerHostIslandWindow" or "ForegroundStaging") return false;
        Native.GetWindowThreadProcessId(h, out uint pid); if (pid == G.T.BarPid && pid != 0) return false;
        const long captionMax = 0xC00000 | 0x1000000; if (((long)Native.GetWindowLongPtr(h, -16) & captionMax) == captionMax) return false;   // nur maximiert, kein Vollbild
        Native.GetWindowRect(h, out var r); var b = Forms.Screen.FromHandle(h).Bounds;
        return b.Left == G.T.Left && b.Bottom == G.T.Top + G.T.Height && r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
    }
    public void TogglePanel() { if (_panel.IsVisible) _panel.Hide(); else OpenPanel(); }
    public void OpenPanel(bool home = true) { if (home) _panel.ShowTab(Ui.Camp); _panel.Open(); }
    public void Quit() { G.S.Write(); _app.Shutdown(); }
    static System.Drawing.Icon MakeIcon()
    {
        using var b = new System.Drawing.Bitmap(32, 32); var s = Sprites.Icon(0, 4); for (int i = 0; i < s.Px.Length; i++) if (s.Px[i] != 0) b.SetPixel(4 + i % s.GW, 4 + i / s.GW, System.Drawing.Color.FromArgb((int)s.Px[i])); return System.Drawing.Icon.FromHandle(b.GetHicon());
    }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Autostart
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("Leistenhelden") != null; }
        set { using var k = Registry.CurrentUser.CreateSubKey(RunKey); if (value) k.SetValue("Leistenhelden", $"\"{Environment.ProcessPath}\""); else k.DeleteValue("Leistenhelden", false); }
    }
    public void Dispose() { _stop.Cancel(); Up.Dispose(); _timer.Stop(); SystemEvents.DisplaySettingsChanged -= OnDisplay; SystemEvents.SessionEnding -= OnEnd; _tray.Visible = false; _tray.Dispose(); _strip.Dispose(); }
}
