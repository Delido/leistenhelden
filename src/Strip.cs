using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Leistenhelden;

/// <summary>Transparentes Overlay über der Leiste. Klicks gehen durch, außer über HUD-Pille und Truhen.</summary>
sealed unsafe class Strip : NativeWindow, IDisposable
{
    readonly Game G; public readonly Renderer R; IntPtr _dc, _bmp, _old; Canvas? _c; int _w, _h; bool _through = true, _shown; double _z; uint[] _was = []; bool _whole = true; Native.POINT _at; public static readonly bool Partly = Environment.GetEnvironmentVariable("TD_TEIL") != "0"; public double Sent;   // Sent: übertragener Anteil, für Messungen
    public event Action? HudClick, HudMenu, ShopClick; public IntPtr Panel;
    public Strip(Game g)
    {
        G = g; R = new Renderer(g);
        CreateHandle(new CreateParams { Caption = "Leistenhelden", Style = unchecked((int)0x80000000), ExStyle = Native.EX_LAYERED | Native.EX_TOOL | Native.EX_NOACT | Native.EX_TOPMOST | Native.EX_TRANSPARENT, X = 0, Y = 0, Width = 10, Height = 10 });
    }
    void Alloc(int w, int h)
    {
        if (w == _w && h == _h) return; Free(); _w = w; _h = h; _dc = Native.CreateCompatibleDC(IntPtr.Zero);
        var bi = new Native.BITMAPINFO { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 }; _bmp = Native.CreateDIBSection(_dc, ref bi, 0, out var bits, IntPtr.Zero, 0); _old = Native.SelectObject(_dc, _bmp); _c = new Canvas(bits, w, h); _was = new uint[w * h]; _whole = true;
    }
    void Free() { if (_dc == IntPtr.Zero) return; Native.SelectObject(_dc, _old); Native.DeleteObject(_bmp); Native.DeleteDC(_dc); _dc = IntPtr.Zero; _c = null; _w = _h = 0; }

    public void Frame(double dt, bool visible)
    {
        if (visible != _shown) { _shown = visible; _whole = true; Native.ShowWindow(Handle, visible ? 8 : 0); }
        R.Tick(dt); if (!visible) return;
        var t = G.T; Alloc(t.Width, t.Height); Pointer(t); R.Draw(_c!);
        var pos = new Native.POINT { X = t.Left, Y = t.Top }; if (G.Shake > 0 && t.Stage == null) pos.Y += (int)(Math.Sin(G.Time * 70) * G.Shake * 5);
        var size = new Native.SIZE { W = _w, H = _h }; var src = new Native.POINT(); var bl = new Native.BLEND { Alpha = 255, Format = 1 };
        var dirty = _c!.Changed(_was); if (_whole || !Partly) dirty = new() { R = _w, B = _h }; bool moved = pos.X != _at.X || pos.Y != _at.Y; Sent += dirty.W * (double)dirty.H / (_w * _h);
        if (dirty.W > 0 || moved)   // nur was sich geändert hat, das spart dem Desktop Arbeit; steht alles still, gibt es nichts zu tun
        {
            var info = new Native.LAYERINFO { Size = sizeof(Native.LAYERINFO), Pos = &pos, Area = &size, Src = _dc, SrcPos = &src, Blend = &bl, Flags = 2, Dirty = &dirty };
            if (Native.UpdateLayeredWindowIndirect(Handle, &info) || Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, _dc, ref src, 0, ref bl, 2)) { _whole = false; _at = pos; } else _whole = true;
        }
        bool open = PopupOpen(t); if (open) _calm = .8; else _calm -= dt; Popup = _calm > 0;
        if (open != _under) { _under = open; _z = 0; } if ((_z -= dt) <= 0) { _z = open ? .1 : .3; if (open) GoUnder(t); else KeepOnTop(t); }
    }
    /// <summary>Ein Menü von Smooth ist offen oder gerade erst zugegangen: das Gelände bleibt so lange, wie es war</summary>
    public volatile bool Popup; bool _under; double _calm;
    /// <summary>Smooth zieht sein Eingabefenster nach oben auf, sobald über der Leiste etwas offen ist</summary>
    public static bool PopupOpen(Terrain t) => t.Bar != IntPtr.Zero && Native.ClassOf(t.Bar) == "SmoothShell" && Native.GetWindowRect(t.Bar, out var r) && r.T < t.Top + t.Height - 100;
    /// <summary>Hinter die Zeichenebene von Smooth gehen, damit das Menü vor dem Spiel liegt</summary>
    void GoUnder(Terrain t)
    {
        for (IntPtr h = Native.GetWindow(Handle, 2); h != IntPtr.Zero; h = Native.GetWindow(h, 2))
        {
            if (!Native.IsWindowVisible(h) || Native.GetWindowThreadProcessId(h, out uint p) == 0 || p != t.BarPid || Native.ClassOf(h) != "SmoothShell" || ((long)Native.GetWindowLongPtr(h, -20) & Native.EX_TRANSPARENT) == 0) continue;
            Native.GetWindowRect(h, out var r); if (r.L != t.Left || r.W < t.Width) continue; Native.SetWindowPos(Handle, h, 0, 0, 0, 0, Native.NOMOVE | Native.NOSIZE | Native.NOACTIVATE); return;
        }
    }
    void KeepOnTop(Terrain t)
    {
        // Nur eingreifen, wenn sich die Leiste vor uns geschoben hat
        for (IntPtr h = Native.GetWindow(Handle, 3); h != IntPtr.Zero; h = Native.GetWindow(h, 3))
        {
            if (h != t.Bar && !(t.BarPid != 0 && Native.IsWindowVisible(h) && Native.GetWindowThreadProcessId(h, out uint p) != 0 && p == t.BarPid && Native.ClassOf(h) == "SmoothShell")) continue;
            Native.SetWindowPos(Handle, Native.TOPMOST, 0, 0, 0, 0, Native.NOMOVE | Native.NOSIZE | Native.NOACTIVATE);
            if (Panel != IntPtr.Zero) Native.SetWindowPos(Panel, Native.TOPMOST, 0, 0, 0, 0, Native.NOMOVE | Native.NOSIZE | Native.NOACTIVATE);
            return;
        }
    }
    bool OverHud(Terrain t, int x, int y) => x >= t.HudX && x < t.HudX + t.HudW && y >= t.HudY && y < t.HudY + t.HudH;
    void Pointer(Terrain t)
    {
        Native.GetCursorPos(out var p); int x = p.X - t.Left, y = p.Y - t.Top; bool inside = x >= 0 && y >= 0 && x < t.Width && y < t.Height;
        float ax = x / (float)t.Scale, ay = (t.GroundY - y) / (float)t.Scale; if (t.Stage is { } st) { bool on = t.Show && x >= t.StageX && x < t.StageX + t.StageW && y >= t.StageY && y < t.StageY + st.Height; ax = on ? x - t.StageX + R.Cam : -999; ay = on ? st.GroundY - (y - t.StageY) : -999; }
        R.HudHover = inside && OverHud(t, x, y); R.HoverChest = inside && !R.HudHover ? G.ChestAt(ax, ay) : null;
        R.HoverEvent = inside && !R.HudHover && R.HoverChest == null && G.EventAt(ax, ay);
        R.HoverHero = inside && !R.HudHover && R.HoverChest == null && !R.HoverEvent ? G.ReadyAt(ax, ay) : null;
        bool through = !(R.HudHover || R.HoverChest != null || R.HoverEvent || R.HoverHero != null); if (through == _through) return; _through = through;
        long ex = Native.GetWindowLongPtr(Handle, -20); Native.SetWindowLongPtr(Handle, -20, (IntPtr)(through ? ex | Native.EX_TRANSPARENT : ex & ~Native.EX_TRANSPARENT));
    }
    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case 0x21: m.Result = 3; return;                                   // WM_MOUSEACTIVATE: nie den Fokus stehlen
            case 0x20: Cursor.Current = Cursors.Hand; m.Result = 1; return;
            case 0x201: if (R.HudHover) HudClick?.Invoke(); else if (R.HoverChest is { } d) G.OpenChest(d, true); else if (R.HoverEvent) { if (G.ClickEvent()) ShopClick?.Invoke(); } else if (R.HoverHero is { } hero) G.Call(hero); return;
            case 0x205: if (R.HudHover) HudMenu?.Invoke(); return;
        }
        base.WndProc(ref m);
    }
    public void Dispose() { Free(); DestroyHandle(); }
}
