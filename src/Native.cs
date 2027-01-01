using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Leistenhelden;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; public int W => R - L; public int H => B - T; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFO
    {
        public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant; public int Colors;
    }
    [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public uint Size, Time; }
    [StructLayout(LayoutKind.Sequential)]
    public struct MEMSTATUS { public uint Length, Load; public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirt, AvailVirt, AvailExt; }

    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p); [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pos, ref SIZE size, IntPtr src, ref POINT srcPos, int key, ref BLEND blend, int flags);
    /// <summary>Wie UpdateLayeredWindow, sagt Windows aber, welcher Teil des Bildes neu ist</summary>
    [StructLayout(LayoutKind.Sequential)] public unsafe struct LAYERINFO { public int Size; public IntPtr Dst; public POINT* Pos; public SIZE* Area; public IntPtr Src; public POINT* SrcPos; public int Key; public BLEND* Blend; public int Flags; public RECT* Dirty; }
    [DllImport("user32.dll")] public static extern unsafe bool UpdateLayeredWindowIndirect(IntPtr h, LAYERINFO* info);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT i);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint usage, out IntPtr bits, IntPtr sec, uint off);
    [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMSTATUS m);

    public static readonly IntPtr TOPMOST = new(-1);
    public const uint NOSIZE = 1, NOMOVE = 2, NOACTIVATE = 0x10;
    public const int EX_TRANSPARENT = 0x20, EX_TOOL = 0x80, EX_LAYERED = 0x80000, EX_NOACT = 0x8000000, EX_TOPMOST = 8;

    public static string ClassOf(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
    public static double IdleSeconds()
    {
        var i = new LASTINPUT { Size = 8 };
        return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) / 1000.0 : 0;
    }
}

/// <summary>Liest nur lokale Systemwerte (CPU, RAM, Leerlauf, Uhrzeit). Keine Tasteneingaben, nichts verlässt den PC.</summary>
sealed class SystemPulse
{
    long _idle, _total;
    public double Cpu, Ram, Idle;
    public bool Hot => Cpu >= 60;
    public bool Away => Idle >= 180;
    public bool Night { get { int h = DateTime.Now.Hour; return h >= 20 || h < 6; } }
    public void Sample()
    {
        if (Native.GetSystemTimes(out long i, out long k, out long u))
        {
            long t = k + u, dt = t - _total, di = i - _idle;
            if (_total != 0 && dt > 0) Cpu += (100.0 * (dt - di) / dt - Cpu) * 0.4;
            _idle = i; _total = t;
        }
        var m = new Native.MEMSTATUS { Length = (uint)Marshal.SizeOf<Native.MEMSTATUS>() };
        if (Native.GlobalMemoryStatusEx(ref m)) Ram = m.Load;
        Idle = Native.IdleSeconds();
    }
}
