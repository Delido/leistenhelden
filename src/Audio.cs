using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace Leistenhelden;

/// <summary>Leise Retro-Töne, im Speicher erzeugt.</summary>
static class Audio
{
    static readonly Dictionary<Sfx, SoundPlayer> Cache = new();
    static readonly Dictionary<Sfx, (double sec, double[] hz)> Notes = new()
    {
        [Sfx.Level] = (.08, [523, 659, 784]), [Sfx.Chest] = (.06, [880, 1175]), [Sfx.Rare] = (.10, [659, 784, 988, 1319]), [Sfx.Boss] = (.18, [147, 139, 110]),
        [Sfx.Roar] = (.13, [110, 82, 98, 65, 55, 49]), [Sfx.Unlock] = (.09, [523, 659, 784, 1047, 1319, 1568]), [Sfx.Wipe] = (.16, [330, 262, 196]), [Sfx.Focus] = (.20, [523, 659, 784, 1047]), [Sfx.Pet] = (.09, [784, 1047, 784, 1319]),
    };
    /// <param name="mode">0 aus, 1 nur Wichtiges, 2 alles</param>
    public static void Play(Sfx s, int mode)
    {
        if (mode == 0 || mode == 1 && s is (Sfx.Level or Sfx.Wipe or Sfx.Chest)) return;
        try { if (!Cache.TryGetValue(s, out var p)) { p = new SoundPlayer(new MemoryStream(Wav(s))); p.Load(); Cache[s] = p; } p.Play(); }
        catch (Exception e) { Program.Log("Ton: " + e.Message); }
    }
    public static byte[] Wav(Sfx s)
    {
        const int rate = 22050; var (sec, hz) = Notes[s]; int step = (int)(sec * rate), n = step * hz.Length + rate / 3; var mix = new double[n];
        for (int k = 0; k < hz.Length; k++)
            for (int i = k * step; i < n; i++)
            {
                double t = (i - k * step) / (double)rate, ph = t * hz[k] % 1, tri = 4 * Math.Abs(ph - .5) - 1;
                mix[i] += tri * Math.Min(1, t * 200) * Math.Exp(-t * 11);
            }
        using var m = new MemoryStream(); using var w = new BinaryWriter(m);
        w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n * 2);
        for (int i = 0; i < n; i++) w.Write((short)(Math.Clamp(mix[i] * .09 * Math.Min(1, (n - i) / 400.0), -1, 1) * 32767));
        w.Flush(); return m.ToArray();
    }
}
