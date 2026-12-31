using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Ein Held von der Ersatzbank ist unterwegs und holt Material. Läuft nach echter Uhr, also auch, wenn das Spiel aus ist</summary>
sealed class Trip { public int Cls, Mat, Amount, Hours; public DateTime End; public bool Told; }

sealed partial class Game
{
    /// <summary>So viele dürfen gleichzeitig weg sein, und so lange. Kurze Wege bringen je Stunde etwas mehr, dafür muss man öfter hinsehen.</summary>
    public const int TripMax = 2; public static readonly (int Hours, double Rate)[] TripTimes = [(2, 1), (4, .9), (8, .8)];
    public Func<DateTime> Clock = () => DateTime.UtcNow;
    public Trip? TripOf(int cls) => S.Trips.Find(t => t.Cls == cls); public bool Back(Trip t) => Clock() >= t.End; public TimeSpan Remaining(Trip t) => t.End - Clock() is { Ticks: > 0 } l ? l : TimeSpan.Zero;
    /// <summary>Erfahrene Helden schleppen mehr</summary>
    public int TripPay(int cls, int hours) => (int)Math.Round((5 + S.Heroes[cls].Level * .15) * hours * TripTimes.First(t => t.Hours == hours).Rate);
    public IEnumerable<int> Bench => Enumerable.Range(0, Data.Classes.Length).Where(c => !S.Party.Contains(c) && Data.Classes[c].UnlockStage <= S.BestStage);
    public bool CanSend(int cls, int mat) => S.Trips.Count < TripMax && TripOf(cls) == null && Knows(mat) && Bench.Contains(cls);
    public bool Send(int cls, int mat, int hours) { if (!CanSend(cls, mat) || !TripTimes.Any(t => t.Hours == hours)) return false; S.Trips.Add(new Trip { Cls = cls, Mat = mat, Amount = TripPay(cls, hours), Hours = hours, End = Clock().AddHours(hours) }); Rev++; return true; }
    /// <summary>Zurückgekehrt: Material nehmen. Vorher zurückrufen geht auch, dann kommt der Held mit leeren Händen.</summary>
    public int Welcome(Trip t) { if (!S.Trips.Contains(t)) return 0; int n = Back(t) ? t.Amount : 0; S.Trips.Remove(t); S.Mats[t.Mat] += n; if (n > 0 && Visual) Play(Sfx.Chest); Rev++; return n; }
    void TellTrips() { foreach (var t in S.Trips) if (!t.Told && Back(t)) { t.Told = true; Say($"{Data.Classes[t.Cls].Name} ist mit {t.Amount} {Smithy.All[t.Mat].Name} zurück", Smithy.All[t.Mat].Color); Rev++; } }
}

sealed partial class Panel
{
    int _tripMat = -1;
    static string Left(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours} Std. {t.Minutes} Min." : $"{Math.Max(1, (int)Math.Ceiling(t.TotalMinutes))} Min.";
    /// <summary>Botengänge: Bankhelden holen, was fehlt</summary>
    FrameworkElement TripPage()
    {
        var bench = G.Bench.Concat(S.Trips.Select(t => t.Cls)).Distinct().Order().ToList(); if (bench.Count == 0) return Box(T("Sobald du mehr Helden hast, als aufs Feld passen, kannst du die übrigen Material holen lassen.", 14, Txt), 14); int want = _tripMat >= 0 && G.Knows(_tripMat) ? _tripMat : Enumerable.Range(0, 8).Where(G.Knows).MinBy(m => S.Mats[m]); bool full = S.Trips.Count >= Game.TripMax;
        var p = V(T("Wer holt was?", 20, null, true), T($"Wer auf der Ersatzbank sitzt, kann Material holen. Höchstens {Game.TripMax} zugleich, und es läuft weiter, wenn das Spiel aus ist.", 13, Dim)); if (!full)
        {
            var row = new WrapPanel { Margin = new Thickness(0, 7, 0, 0) }; var cap = T("Was fehlt?", 13, Txt, true); cap.VerticalAlignment = VerticalAlignment.Center; cap.Margin = new Thickness(0, 0, 10, 0); row.Children.Add(cap);
            for (int m = 0; m < 8; m++) if (G.Knows(m)) { int k = m; var n = T(Fmt.N(S.Mats[m]), 13, null, true); n.VerticalAlignment = VerticalAlignment.Center; var b = Btn(H(Pic(Smithy.Pic(m), 2), Pad(n, 5)), () => Do(() => _tripMat = k), m == want); b.Padding = new Thickness(8, 3, 9, 3); b.Margin = new Thickness(0, 0, 5, 0); b.ToolTip = $"{Smithy.All[m].Name}, du hast {Fmt.N(S.Mats[m])}"; AutomationProperties.SetName(b, "Holen: " + Smithy.All[m].Name); row.Children.Add(b); }
            p.Children.Add(row);
        }
        foreach (int c in bench)
        {
            int k = c; var name = T(Data.Classes[c].Name, 15, Txt, true); FrameworkElement mid, right; if (G.TripOf(c) is { } t)
            {
                var st = new ContentControl { Focusable = false }; bool back = G.Back(t); double all = Math.Max(1, t.Hours) * 3600.0; void U() => st.Content = back ? T($"Zurück mit {t.Amount} {Smithy.All[t.Mat].Name}", 13, Good, true) : V(T($"Holt {t.Amount} {Smithy.All[t.Mat].Name}, noch {Left(G.Remaining(t))}", 13, Dim), Progress(1 - G.Remaining(t).TotalSeconds / all, B(Smithy.All[t.Mat].Color))); U(); _live.Add(() => { U(); if (!back && G.Back(t)) { back = true; Dispatcher.BeginInvoke(Refresh); } });
                mid = V(name, st); var b = Btn(back ? "Abholen" : "Zurückrufen", () => Do(() => G.Welcome(t)), back); AutomationProperties.SetName(b, (back ? "Material abholen: " : "Zurückrufen: ") + Data.Classes[c].Name); if (!back) b.ToolTip = "Kommt sofort heim, aber mit leeren Händen"; right = b;
            }
            else
            {
                mid = V(name, T(full ? "Wartet, bis wieder jemand losziehen kann" : $"Level {S.Heroes[c].Level}, bereit", 13, Dim)); var r = H(); foreach (var (h, _) in Game.TripTimes) { int hh = h; var b = Btn($"{h} Std.  +{G.TripPay(c, h)}", () => Do(() => G.Send(k, want, hh)), false, G.CanSend(c, want)); b.Margin = new Thickness(5, 0, 0, 0); b.ToolTip = $"Bringt {G.TripPay(c, h)} {Smithy.All[want].Name}. Solange kann {Data.Classes[c].Name} nicht mitkämpfen."; AutomationProperties.SetName(b, $"Losschicken: {Data.Classes[c].Name} {h}"); r.Children.Add(b); } right = r;
            }
            right.VerticalAlignment = VerticalAlignment.Center; mid.VerticalAlignment = VerticalAlignment.Center; var f = Face(c, 2, 44, 14); f.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(new Border { Child = Cols(12, (Px(48), f), (Star(), mid), (GridLength.Auto, right)), Background = B(Ui.Row), Padding = new Thickness(9, 4, 9, 5), Margin = new Thickness(0, 6, 0, 0) });
        }
        return Box(Scroll(p), 14);
    }
}
