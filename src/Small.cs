using System;
using System.Linq;

namespace Leistenhelden;

/// <summary>Was geschieht, wenn ein Fenster maximiert ist und die Figuren es sonst verdecken würden</summary>
enum Cover { Small, Hide, Clear, Stay }

sealed partial class Terrain
{
    /// <summary>Größte freie Lücke der Leiste neben der Spielpille, und bis wohin maximierte Fenster reichen (physische Pixel im Overlay)</summary>
    public int FreeX, FreeW, Edge = 172;
    /// <summary>Gesetzt, solange die Gruppe auf der kleinen Bühne in der Leiste spielt. Show = false: es bleibt nur die Pille.</summary>
    public Terrain? Stage; public int StageX, StageY, StageW; public bool Show; public const int StageMin = 150;
    /// <summary>Dieselbe Welt, gleich breit und eben, aber ein Kunst-Pixel ist nur einen echten groß. Gezeigt wird ein Ausschnitt.</summary>
    public Terrain Small(bool show)
    {
        var t = (Terrain)MemberwiseClone(); t.H = new float[H.Length]; t.Drop = null; int top = Math.Min(Edge, HudY), bottom = Math.Min(Height, HudY + HudH), h = bottom - top; t.Show = show && FreeW >= StageMin && h >= 34; t.StageW = Math.Min(FreeW, H.Length); t.StageX = HudX < FreeX ? FreeX : FreeX + FreeW - t.StageW; t.StageY = top;
        t.Stage = new Terrain { H = t.H, Gates = Gates, Left = Left, Top = Top, Width = H.Length, Height = h, GroundY = h - 3, BarTop = h - 3, Edge = h - 3, Scale = 1, HudX = -999, HudY = 9999, Source = Source }; return t;
    }
}

sealed unsafe partial class Renderer
{
    uint[]? _mini; readonly Landscape _miniLand = new(); double _cam = -1, _camAt, _mid; public int Cam => (int)Math.Round(Math.Max(0, _cam));
    /// <summary>Kleine Bühne: die ganze Welt einmal klein malen und den Ausschnitt um die Gruppe in die Lücke setzen</summary>
    void DrawSmall(Canvas c)
    {
        c.Clear(); var t = G.T; var st = t.Stage!; if (t.Show)
        {
            if (_mini == null || _mini.Length != st.Width * st.Height) _mini = new uint[st.Width * st.Height]; int room = st.Width - t.StageW; var on = G.Heroes.Where(h => h.Alive && !h.Ghost).ToList(); double want = Math.Clamp(on.Count > 0 ? (on.Min(h => h.X) + on.Max(h => h.X)) / 2 - t.StageW * .4 : Math.Max(0, _cam), 0, room), dt = Math.Clamp(G.Time - _camAt, 0, .2); _camAt = G.Time;
            if (_cam < 0 || Math.Abs(want - _cam) > t.StageW) _cam = want; _cam = Math.Clamp(_cam + (want - _cam) * Math.Min(1, dt * 3), 0, Math.Max(0, room)); if (on.Count > 0) _mid = (on.Min(h => h.X) + on.Max(h => h.X)) / 2 - _cam;
            fixed (uint* p = _mini)
            {
                var m = new Canvas((IntPtr)p, st.Width, st.Height); G.T = st; try { World(m, _miniLand, 1); } finally { G.T = t; }
                const int soft = 18; for (int y = 0; y < st.Height && y + t.StageY < c.H; y++) for (int x = 0; x < t.StageW; x++) { uint q = p[y * st.Width + x + Cam]; if (q == 0) continue; int e = Math.Min(x, t.StageW - 1 - x); c._p[(y + t.StageY) * c.W + x + t.StageX] = e >= soft ? q : Canvas.Dim(q, (uint)(256 * (e + 1) / soft)); }   // weiche Ränder links und rechts
            }
        }
        Hud(c, t); if (_toast == null) return; int w = Math.Min(_tw, Math.Max(StageRoom(t), 0)); bool right = !t.Show || _mid < t.StageW / 2.0; int left = t.Show ? t.StageX : t.FreeX, wide = t.Show ? t.StageW : t.FreeW;   // Meldungen stehen dort, wo die Gruppe gerade nicht ist
        if (w > 60) c.Fade(_toast, _tw, _th, right ? left + wide - w - 4 : left + 4, t.HudY + (t.HudH - _th) / 2, 1, 0, w);
    }
    static int StageRoom(Terrain t) => t.FreeW - 8;
}

sealed unsafe partial class Canvas
{
    /// <summary>Vormultiplizierten Pixel abschwächen, k = 0 bis 256</summary>
    public static uint Dim(uint q, uint k) => ((q & 0xFF00FF) * k >> 8 & 0xFF00FF) | ((q >> 8 & 0xFF00FF) * k & 0xFF00FF00);
    /// <summary>Alles in den obersten Zeilen durchscheinend machen</summary>
    public void Thin(int rows, double a) { uint k = (uint)(a * 256); for (int i = 0, n = Math.Min(rows, H) * W; i < n; i++) if (_p[i] != 0) _p[i] = Dim(_p[i], k); }
}
