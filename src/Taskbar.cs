using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;

namespace Leistenhelden;

record Gate(float X, string Name);

/// <summary>Das Gelände: Höhe (in Kunst-Pixeln) über dem Boden je Spalte, abgeleitet aus der echten Leiste.</summary>
sealed partial class Terrain
{
    public float[] H = new float[853];
    public List<Gate> Gates = new();
    public int Left, Top, Width = 2560, Height = 230, GroundY = 220, BarTop = 172;   // physische Pixel; GroundY/BarTop relativ zum Fenster
    public int Scale = 3;
    public int HudX = 10, HudY = 172, HudW = 236, HudH = 45;
    public IntPtr Bar;
    public uint BarPid;
    public string Source = "Demo";
    public float W => H.Length;
    /// <summary>Wie weit die Inselkante an dieser Spalte durch die Rundung abfällt (physische Pixel); NaN = überbrückte Lücke</summary>
    public float[]? Drop; public float DropAt(int x) => Drop == null || (uint)x >= Drop.Length ? 0 : Drop[x];
    public float At(float x) => H[Math.Clamp((int)x, 0, H.Length - 1)];
    public bool SameLayout(Terrain o) => Left == o.Left && Top == o.Top && Width == o.Width && Height == o.Height && Scale == o.Scale
        && FreeX == o.FreeX && FreeW == o.FreeW && Edge == o.Edge && HudX == o.HudX && HudY == o.HudY && H.AsSpan().SequenceEqual(o.H) && Gates.SequenceEqual(o.Gates);
}

static class TaskbarScanner
{
    /// <summary>Findet Smooth-Leisten und normale Windows-Taskleisten, sortiert von links nach rechts.</summary>
    public static List<(IntPtr h, Native.RECT r, string kind)> FindBars()
    {
        var smooth = new List<(IntPtr, Native.RECT, string)>();
        var win = new List<(IntPtr, Native.RECT, string)>();
        Native.EnumWindows((h, _) =>
        {
            if (!Native.IsWindowVisible(h)) return true;
            string c = Native.ClassOf(h);
            if (c is not ("SmoothShell" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")) return true;
            Native.GetWindowRect(h, out var r);
            bool isSmooth = c == "SmoothShell";
            // Smooth vergrößert sein Leistenfenster, solange ein Popup offen ist; die durchklickbare Vollbild-Ebene ist keine Leiste
            if (isSmooth && ((long)Native.GetWindowLongPtr(h, -20) & Native.EX_TRANSPARENT) != 0) return true;
            if (r.H < 20 || !isSmooth && r.H > 220 || r.W < 400) return true;
            (c == "SmoothShell" ? smooth : win).Add((h, r, c == "SmoothShell" ? "Smooth" : "Windows-Taskleiste"));
            return true;
        }, IntPtr.Zero);
        var l = smooth.Count > 0 ? smooth : win;
        l.Sort((a, b) => a.Item2.L.CompareTo(b.Item2.L));
        return l;
    }

    public static Terrain Scan(int monitor, int scale, bool hudRight)
    {
        var bars = FindBars();
        var screens = System.Windows.Forms.Screen.AllScreens.OrderByDescending(s => s.Primary).ThenBy(s => s.Bounds.Left).ToArray();
        var scr = screens[Math.Clamp(monitor, 0, screens.Length - 1)].Bounds;
        var bar = bars.FirstOrDefault(b => { int cx = (b.r.L + b.r.R) / 2, cy = (b.r.T + b.r.B) / 2; return scr.Contains(cx, Math.Min(cy, scr.Bottom - 1)); });
        var rects = new List<Native.RECT>();
        var gates = new List<(int x, string n)>();
        bool flat = bar.kind == "Windows-Taskleiste"; int barTop = scr.Bottom - 48;   // die Windows-Leiste ist ein durchgehender Balken: die Gruppe läuft obendrauf statt zwischen Inseln
        if (bar.h != IntPtr.Zero)
        {
            bool smooth = bar.kind == "Smooth";
            barTop = smooth ? scr.Bottom - 78 : Math.Max(bar.r.T, scr.Bottom - 200);   // darüber liegen bei Smooth nur Popups
            try
            {
                var cond = new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Group));
                var req = new CacheRequest();
                req.Add(AutomationElement.BoundingRectangleProperty); req.Add(AutomationElement.NameProperty); req.Add(AutomationElement.ControlTypeProperty);
                AutomationElementCollection all;
                using (req.Activate()) all = AutomationElement.FromHandle(bar.h).FindAll(TreeScope.Descendants, cond);
                foreach (AutomationElement e in all)
                {
                    var b = e.Cached.BoundingRectangle;
                    if (b.IsEmpty || b.Width < 12 || b.Height < 16 || b.Width > scr.Width * 0.6 || b.Top < barTop - 2 || b.Top >= scr.Bottom) continue;
                    var r = new Native.RECT { L = (int)b.Left - scr.Left, T = (int)b.Top, R = (int)b.Right - scr.Left, B = (int)b.Bottom };
                    rects.Add(r);
                    if (e.Cached.ControlType == ControlType.Button && b.Width < 90) gates.Add(((r.L + r.R) / 2, e.Cached.Name ?? ""));
                }
            }
            catch { /* Leiste gerade neu gestartet: nächster Scan */ }
        }
        if (rects.Count > 0 && !flat) barTop = Math.Max(barTop, rects.Min(r => r.T) - 1);
        // Vereinigen: kleine Lücken zwischen Inseln überbrücken
        rects.Sort((a, b) => a.L.CompareTo(b.L));
        var spans = new List<(int l, int r)>();
        foreach (var r in rects)
            if (spans.Count > 0 && r.L - spans[^1].r <= 30) spans[^1] = (spans[^1].l, Math.Max(spans[^1].r, r.R));
            else spans.Add((r.L, r.R));

        int over = flat ? 220 : 172;
        var t = new Terrain { Left = scr.Left, Top = barTop - over, Width = scr.Width, Height = scr.Bottom - barTop + over, Scale = scale, BarTop = over, Bar = bar.h, Source = bar.kind ?? "Bildschirmrand" };
        Native.GetWindowThreadProcessId(bar.h, out t.BarPid);
        t.GroundY = flat ? over : t.Height - 3 * scale;

        // HUD-Pille in die größte freie Lücke
        int islandTop = rects.Count > 0 ? rects.GroupBy(r => r.T).OrderByDescending(g => g.Sum(r => r.W)).First().Key : barTop + 2;
        int islandH = rects.Count > 0 ? Math.Clamp(rects.Where(r => r.T == islandTop).Max(r => r.H), 30, 60) : 44;
        var free = new List<(int l, int r)>(); int p = 0;
        foreach (var s in spans) { if (s.l - p > 0) free.Add((p, s.l)); p = Math.Max(p, s.r); }
        if (scr.Width > p) free.Add((p, scr.Width));
        var fit = free.Where(f => f.r - f.l >= t.HudW + 16).ToList();
        if (fit.Count == 0)   // schmale Lücke (z. B. Smooth-Benachrichtigung offen): kompakte Pille statt Ortswechsel
        {
            fit = free.Where(f => f.r - f.l >= 140).ToList();
            if (fit.Count > 0) { var f = hudRight ? fit[^1] : fit[0]; t.HudW = Math.Min(t.HudW, f.r - f.l - 16); }
        }
        if (flat) { islandH = Math.Clamp(scr.Bottom - barTop - 6, 30, 42); islandTop = barTop + Math.Max(0, (scr.Bottom - barTop - islandH) / 2); }   // mit Luft nach oben und unten
        t.HudH = islandH; t.HudY = islandTop - t.Top;
        if (fit.Count > 0)
        {
            var f = hudRight ? fit[^1] : fit[0];
            bool leftSide = f.l + f.r < scr.Width;
            t.HudX = leftSide ? f.r - t.HudW - 10 : f.l + 10;
        }
        if (fit.Count == 0 || flat && scr.Bottom - barTop < 30) { t.HudX = hudRight ? scr.Width - t.HudW - 10 : 10; t.HudY = over - islandH - 62; }   // kein Platz oder Leiste ausgeblendet: darüber schweben
        t.Edge = Math.Clamp(screens[Math.Clamp(monitor, 0, screens.Length - 1)].WorkingArea.Bottom - t.Top, over - 30, over + 8); if (!flat || scr.Bottom - barTop >= 30)
            foreach (var (l, r) in free.SelectMany(f => fit.Count == 0 || t.HudX + t.HudW <= f.l || t.HudX >= f.r ? [f] : new[] { (f.l, t.HudX), (t.HudX + t.HudW, f.r) })) if (r - l - 20 > t.FreeW) { t.FreeX = l + 10; t.FreeW = r - l - 20; }
        if (fit.Count > 0) rects.Add(new Native.RECT { L = t.HudX, R = t.HudX + t.HudW, T = islandTop, B = islandTop + islandH });

        int n = scr.Width / scale;
        t.H = new float[n];
        foreach (var r in rects)
        {
            float h = (t.GroundY - (r.T - t.Top)) / (float)scale;
            for (int x = Math.Max(0, r.L / scale); x < Math.Min(n, r.R / scale + 1); x++) t.H[x] = Math.Max(t.H[x], h);
        }
        if (flat) { Array.Fill(t.H, .02f); t.Gates = gates.Select(g => new Gate(g.x / (float)scale, g.n)).ToList(); return t; }
        t.Drop = new float[n]; Array.Fill(t.Drop, float.NaN);
        foreach (var r in rects)
        {
            if (rects.Any(o => o.L <= r.L && o.R >= r.R && o.W > r.W)) continue; bool hud = r.L == t.HudX && r.W == t.HudW; double rad = hud || bar.kind == "Smooth" ? Math.Min(r.H / 2.0, 22) : 0;
            for (int x = Math.Max(0, r.L / scale); x < Math.Min(n, r.R / scale + 1); x++) { double d = Math.Clamp(Math.Min((x + .5) * scale - r.L, r.R - (x + .5) * scale), 0, rad), q = rad - d; float v = (float)(rad - Math.Sqrt(Math.Max(0, rad * rad - q * q))); if (float.IsNaN(t.Drop[x]) || v < t.Drop[x]) t.Drop[x] = v; }
        }
        for (int x = 0; x < n; x++) if (t.H[x] == 0) t.Drop[x] = 0;
        for (int x = 1; x < n; x++)   // Lücken bis 30px überbrücken
            if (t.H[x] == 0 && t.H[x - 1] > 0)
            {
                int e = x; while (e < n && t.H[e] == 0) e++;
                if (e < n && (e - x) * scale <= 30) for (int k = x; k < e; k++) { t.Drop[k] = float.NaN; t.H[k] = Math.Min(t.H[x - 1], t.H[e]); }
                x = e;
            }
        t.Gates = gates.Select(g => new Gate(g.x / (float)scale, g.n)).ToList();
        return t;
    }
}
