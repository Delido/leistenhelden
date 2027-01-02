using System;
using System.Collections.Generic;

namespace Leistenhelden;

/// <summary>Software-Zeichenfläche, vormultipliziertes BGRA.</summary>
sealed unsafe partial class Canvas
{
    public readonly int W, H; public readonly uint* _p;
    public Canvas(IntPtr bits, int w, int h) { _p = (uint*)bits; W = w; H = h; }
    public double LightLevel = 1;
    /// <summary>Der Bereich, der sich gegenüber dem vorigen Bild geändert hat; merkt sich dabei das neue. Leer, wenn alles gleich blieb</summary>
    public Native.RECT Changed(uint[] old)
    {
        int l = W, t = -1, r = 0, b = 0; var now = new Span<uint>(_p, W * H);
        for (int y = 0; y < H; y++)
        {
            var n = now.Slice(y * W, W); var o = old.AsSpan(y * W, W); int a = n.CommonPrefixLength(o); if (a == W) continue;
            int z = W; while (n[z - 1] == o[z - 1]) z--; n[a..z].CopyTo(o[a..z]); if (t < 0) t = y; b = y + 1; l = Math.Min(l, a); r = Math.Max(r, z);
        }
        return t < 0 ? default : new Native.RECT { L = l, T = t, R = r, B = b };
    }
    public void Clear() => new Span<uint>(_p, W * H).Clear();

    public static uint Premul(uint argb, double a = 1)
    {
        uint al = (uint)Math.Clamp((argb >> 24) * a, 0, 255);
        return al << 24 | ((argb >> 16 & 255) * al / 255) << 16 | ((argb >> 8 & 255) * al / 255) << 8 | (argb & 255) * al / 255;
    }
    public static uint Over(uint s, uint d)
    {
        uint ia = 255 - (s >> 24);
        if (ia == 0) return s;
        uint rb = (d & 0xFF00FF) * ia + 0x800080; rb = (rb + (rb >> 8 & 0xFF00FF)) >> 8 & 0xFF00FF;
        uint ag = (d >> 8 & 0xFF00FF) * ia + 0x800080; ag = (ag + (ag >> 8 & 0xFF00FF)) & 0xFF00FF00;
        return s + (rb | ag);
    }
    public void Rect(int x, int y, int w, int h, uint argb, double a = 1)
    {
        uint c = Premul(argb, a); if (c >> 24 == 0) return;
        int x0 = Math.Max(0, x), x1 = Math.Min(W, x + w), y0 = Math.Max(0, y), y1 = Math.Min(H, y + h);
        for (int yy = y0; yy < y1; yy++) { uint* r = _p + yy * W; for (int xx = x0; xx < x1; xx++) r[xx] = Over(c, r[xx]); }
    }
    /// <summary>Additives Licht: Alpha bleibt unverändert, dadurch hellt es auch den Desktop dahinter auf.</summary>
    public void Light(int x, int y, int w, int h, uint argb, double a)
    {
        a *= LightLevel; if (a <= .004) return; uint r = (uint)((argb >> 16 & 255) * a), g = (uint)((argb >> 8 & 255) * a), b = (uint)((argb & 255) * a);
        int x0 = Math.Max(0, x), x1 = Math.Min(W, x + w), y0 = Math.Max(0, y), y1 = Math.Min(H, y + h);
        for (int yy = y0; yy < y1; yy++) { uint* q = _p + yy * W; for (int xx = x0; xx < x1; xx++) { uint d = q[xx]; q[xx] = d & 0xFF000000 | Math.Min(255, (d >> 16 & 255) + r) << 16 | Math.Min(255, (d >> 8 & 255) + g) << 8 | Math.Min(255, (d & 255) + b); } }
    }
    /// <summary>Weicher Lichtschein in Kunst-Pixeln, in Stufen wie bei Pixel-Art.</summary>
    public void Glow(int cx, int cy, double rx, double ry, int s, uint col, double a)
    {
        int nx = (int)rx, ny = (int)ry; if (nx < 1 || ny < 1 || a <= 0) return;
        for (int y = -ny; y <= ny; y++) for (int x = -nx; x <= nx; x++)
            { double d = x * x / (rx * rx) + y * y / (ry * ry); if (d < 1) Light(cx + x * s, cy + y * s, s, s, col, a * Math.Ceiling((1 - d) * (1 - d) * 7) / 7); }
    }
    /// <param name="flash">0..1 Anteil Weiß</param>
    public void Sprite(Sprite s, int x, int y, int scale, bool flip = false, double alpha = 1, double flash = 0, bool flipY = false, int clipBottom = int.MaxValue, int skipRow = -1)
    {
        if (s.Box(scale, true) is { } box)
        {
            int w = s.W * scale, h = s.H * scale;
            for (int by = 0; by < box.H; by++)
            {
                int sy = box.Y + by, py = y + (flipY ? h - 1 - sy : sy); if (py < 0 || py >= H || py >= clipBottom) continue; uint* row = _p + py * W; int line = by * box.W;
                for (int bx = 0; bx < box.W; bx++) { uint c = box.Px[line + bx]; if (c == 0) continue; int sx = box.X + bx, px = flip ? x + w - 1 - sx : x + sx; if (px < 0 || px >= W) continue; if (flash > 0) c = Sprites.Mix(c, 0xFFFFFFFF, flash); row[px] = Over(Premul(c, alpha), row[px]); }
            }
            return;
        }
        if (s.Flat && s.Hi(1) is { } raw && skipRow < 0)
        {
            int w = s.W * scale, h = s.H * scale, from = Math.Max(0, flip ? x + w - W : -x), to = Math.Min(w, flip ? x + w : W - x);
            for (int sy = 0; sy < h; sy++)
            {
                int py = y + (flipY ? h - 1 - sy : sy); if (py < 0 || py >= H || py >= clipBottom) continue; uint* row = _p + py * W; int line = sy / scale * s.W;
                for (int sx = from; sx < to;) { int gx = sx / scale, end = Math.Min(to, (gx + 1) * scale); uint c = raw[line + gx]; if (c == 0) { sx = end; continue; } if (flash > 0) c = Sprites.Mix(c, 0xFFFFFFFF, flash); uint q = Premul(c, alpha); for (; sx < end; sx++) { int px = flip ? x + w - 1 - sx : x + sx; row[px] = Over(q, row[px]); } }
            }
            return;
        }
        if (s.Hi(scale) is { } hi)
        {
            int w = s.W * scale, h = s.H * scale, cut = skipRow < 0 ? -1 : skipRow * scale, half = scale / 2;   // Atmen: eine halbe Kunstzeile weniger
            for (int sy = 0; sy < h; sy++)
            {
                if (cut >= 0 && sy >= cut && sy < cut + half) continue; int py = y + (sy < cut ? half : 0) + (flipY ? h - 1 - sy : sy); if (py < 0 || py >= H || py >= clipBottom) continue; uint* row = _p + py * W;
                for (int sx = Math.Max(0, flip ? x + w - W : -x), e = Math.Min(w, flip ? x + w : W - x); sx < e; sx++) { uint c = hi[sy * w + sx]; if (c == 0) continue; if (flash > 0) c = Sprites.Mix(c, 0xFFFFFFFF, flash); int px = flip ? x + w - 1 - sx : x + sx; row[px] = Over(Premul(c, alpha), row[px]); }
            }
            return;
        }
        for (int sy = 0; sy < s.H; sy++)
        {
            if (sy == skipRow) continue;
            int py = y + (sy < skipRow ? scale : 0) + (flipY ? s.H - 1 - sy : sy) * scale; if (py >= H || py + scale <= 0 || py >= clipBottom) continue;
            for (int sx = 0; sx < s.W; sx++)
            {
                uint c = s.Px[sy * s.W + sx]; if (c == 0) continue;
                if (flash > 0) c = Sprites.Mix(c, 0xFFFFFFFF, flash);
                Rect(x + (flip ? s.W - 1 - sx : sx) * scale, py, scale, scale, c, alpha);
            }
        }
    }
    public void Bitmap(uint[] premul, int bw, int bh, int x, int y)
    {
        for (int yy = Math.Max(0, -y); yy < bh && y + yy < H; yy++)
            for (int xx = Math.Max(0, -x); xx < bw && x + xx < W; xx++)
            {
                uint c = premul[yy * bw + xx]; if (c == 0) continue;
                uint* d = _p + (y + yy) * W + x + xx; *d = Over(c, *d);
            }
    }

    // 3x5-Schrift, je Zeichen 15 Bit
    static readonly Dictionary<char, string> F = new()
    {
        ['0'] = "111101101101111", ['1'] = "010110010010111", ['2'] = "111001111100111", ['3'] = "111001111001111", ['4'] = "101101111001001",
        ['5'] = "111100111001111", ['6'] = "111100111101111", ['7'] = "111001010010010", ['8'] = "111101111101111", ['9'] = "111101111001111",
        ['A'] = "010101111101101", ['B'] = "110101110101110", ['C'] = "011100100100011", ['D'] = "110101101101110", ['E'] = "111100110100111", ['F'] = "111100110100100",
        ['G'] = "011100101101011", ['H'] = "101101111101101", ['I'] = "111010010010111", ['J'] = "001001001101010", ['K'] = "101101110101101", ['L'] = "100100100100111",
        ['M'] = "101111111101101", ['N'] = "110101101101101", ['O'] = "010101101101010", ['P'] = "110101110100100", ['Q'] = "010101101110011", ['R'] = "110101110101101",
        ['S'] = "011100010001110", ['T'] = "111010010010010", ['U'] = "101101101101111", ['V'] = "101101101101010", ['W'] = "101101111111101", ['X'] = "101101010101101",
        ['Y'] = "101101010010010", ['Z'] = "111001010100111",
        ['.'] = "000000000000010", [','] = "000000000010010", ['!'] = "010010010000010", ['+'] = "000010111010000", ['-'] = "000000111000000", ['%'] = "101001010100101", [':'] = "000010000010000", ['/'] = "001001010100100",
    };
    public static int TextW(string s, int px) => s.Length * 4 * px;
    public void Text(string s, int x, int y, int px, uint col, double a = 1)
    {
        s = s.ToUpperInvariant();
        for (int pass = 0; pass < 2; pass++)
        {
            int cx = x;
            foreach (char ch in s)
            {
                // Umlaute: Grundbuchstabe mit zwei Punkten darüber
                char b = ch switch { 'Ä' => 'A', 'Ö' => 'O', 'Ü' => 'U', _ => ch }; if (b != ch) for (int i = 0; i < 3; i += 2) if (pass == 0) Rect(cx + i * px - px / 2, y - 2 * px - px / 2, 2 * px, 2 * px, 0xFF120E1A, a); else Rect(cx + i * px, y - 2 * px, px, px, col, a);
                if (F.TryGetValue(b, out var g))
                    for (int i = 0; i < 15; i++) if (g[i] == '1')
                        { int gx = cx + i % 3 * px, gy = y + i / 3 * px; if (pass == 0) Rect(gx - px / 2, gy - px / 2, 2 * px, 2 * px, 0xFF120E1A, a); else Rect(gx, gy, px, px, col, a); }
                cx += 4 * px;
            }
        }
    }
}
