using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Shapes = System.Windows.Shapes;

namespace Leistenhelden;

/// <summary>Die Weltkarte: acht Gebiete auf Pergament, durch einen Weg verbunden. Rechts die Stufen des gewählten Gebiets.</summary>
sealed partial class Panel
{
    int _land = -1; static readonly Point[] Lands = [new(120, 480), new(335, 520), new(555, 465), new(765, 505), new(755, 285), new(540, 250), new(325, 300), new(125, 215)];
    FrameworkElement World()
    {
        if (_diff < 0) { _diff = S.Stage / 80; _land = S.Stage % 80 / 10; } if (_land < 0) _land = S.Stage % 80 / 10; int maxD = Math.Max(4, S.MaxStage / 80); var ds = new WrapPanel(); for (int d = 0; d <= maxD; d++) { int k = d; var b = Btn(d < 5 ? Data.Difficulties[d] : $"Endlos {d - 4}", () => Do(() => _diff = k), _diff == d, d * 80 <= S.MaxStage); b.Margin = new Thickness(0, 0, 6, 0); ds.Children.Add(b); }
        var auto = Btn(S.AutoAdvance ? "Vorrücken: an" : "Vorrücken: aus", () => Do(() => { S.AutoAdvance = !S.AutoAdvance; S.HoldClears = 0; }), S.AutoAdvance); auto.ToolTip = "An: Nach jedem Sieg geht es weiter. Aus: Ihr bleibt auf dieser Stufe."; DockPanel.SetDock(auto, Dock.Right); var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; top.Children.Add(auto); top.Children.Add(ds);
        var d0 = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d0.Children.Add(top); d0.Children.Add(Cols(12, (Px(900), Map()), (Star(), LandBox(_land)))); return d0;
    }
    FrameworkElement Map()
    {
        using var _ = new Ui.Mode(true); var cv = new System.Windows.Controls.Canvas { Width = 880, Height = 620 }; int here = S.Stage % 80 / 10; bool Seen(int a) => S.BestStage >= a * 10;
        var name = T("Die Welt hinter der Leiste", 24, null, true); Place(cv, name, 330, 34); Place(cv, T($"Schwierigkeit: {(_diff < 5 ? Data.Difficulties[_diff] : $"Endlos {_diff - 4}")}", 13, Dim), 332, 70);
        // Kompass
        foreach (var (a, len) in new[] { (0, 46.0), (45, 24.0), (90, 46), (135, 24), (180, 46), (225, 24), (270, 46), (315, 24) }) { double r = a * Math.PI / 180, q = r + .35, w = r - .35; Point P(double an, double l) => new(805 + Math.Sin(an) * l, 90 - Math.Cos(an) * l); cv.Children.Add(new Shapes.Polygon { Points = [P(r, len), P(q, 11), new(805, 90)], Fill = B(0xFF7A5638) }); cv.Children.Add(new Shapes.Polygon { Points = [P(r, len), P(w, 11), new(805, 90)], Fill = B(a == 0 ? 0xFFB0402C : 0xFFC09460) }); }
        // Weg: gelaufene Strecke rot, der Rest blass
        for (int a = 0; a < 7; a++) { var u = Lands[a]; var v = Lands[a + 1]; double l = (v - u).Length; for (double t = 0; t < l; t += 15) { var q = u + (v - u) * (t / l); double bow = Math.Sin(t / l * Math.PI) * (a % 2 == 0 ? 22 : -22); var dot = new Shapes.Rectangle { Width = 9, Height = 5, Fill = B(Seen(a + 1) ? 0xFFA8382E : 0x807A5638), IsHitTestVisible = false }; Place(cv, dot, q.X - 4 + (a == 3 ? bow : 0), q.Y - 2 + (a == 3 ? 0 : bow)); } }
        for (int a = 0; a < 8; a++)
        {
            int k = a; bool seen = Seen(a), on = _land == a; var at = Lands[a]; const double w = 176, h = 104; var pic = new Grid(); if (seen) pic.Children.Add(Low(a, w, h)); else { var q = T("?", 40, B(0xFFC8A870), true); q.HorizontalAlignment = HorizontalAlignment.Center; q.VerticalAlignment = VerticalAlignment.Center; pic.Children.Add(q); }
            var b = new Button { Style = (Style)Resources["slot"], Width = w, Height = h, Background = B(on ? 0xFFFFC94A : 0xFF3A2418), Content = new Border { Child = pic, Margin = new Thickness(on ? 6 : 4), Background = B(0xFF6A4E3A), ClipToBounds = true } }; b.Click += (_, _) => Do(() => _land = k); AutomationProperties.SetName(b, $"Gebiet {a + 1}: {(seen ? Data.Acts[a].Name : "unerforscht")}"); if (seen) { using var dark = new Ui.Mode(false); b.ToolTip = Data.Story[a]; } Place(cv, b, at.X - w / 2, at.Y - h / 2);
            var lab = T(seen ? $"{a + 1}. {Data.Acts[a].Name}" : $"{a + 1}. Unerforscht", 14, seen ? on ? Accent : Txt : Dim, true); lab.Width = 210; lab.TextAlignment = TextAlignment.Center; lab.TextWrapping = TextWrapping.NoWrap; lab.IsHitTestVisible = false; Place(cv, lab, at.X - 105, at.Y + h / 2 - 1);
        }
        // Hier steht die Gruppe gerade
        if (here < 8 && S.Stage / 80 == _diff) { var me = Bust(S.Party[0], S.Heroes[S.Party[0]].Look, 3); me.IsHitTestVisible = false; Place(cv, me, Lands[here].X - 26, Lands[here].Y - 92); _anim.Add(n => System.Windows.Controls.Canvas.SetTop(me, Lands[here].Y - 92 + (n % 6 < 3 ? 0 : 4))); }
        return new Plate { Child = new Viewbox { Child = cv, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly }, Padding = new Thickness(10), Unit = 4 };
        static Border Low(int a, double w, double h) => new() { Background = Vista((int)w, (int)h, a, null, a + 20, .3) };
    }
    /// <summary>Empfohlene Kampfkraft, grün, gelb oder rot, je nachdem, ob die eigene reicht</summary>
    TextBlock Needs(double own, double need, string what, double size) { double q = own / need; var t = T($"{what} {Fmt.N(need)}: {(q >= 1 ? "reicht" : q >= .6 ? "wird knapp" : "noch zu schwach")}", size, q >= 1 ? Good : q >= .6 ? Shine : Bad, true); t.ToolTip = $"Ihr habt {Fmt.N(own)}, also {q * 100:0} %. Grün reicht meistens. Darunter wird es ein Glücksspiel."; return t; }
    FrameworkElement LandBox(int a)
    {
        var act = Data.Acts[a]; bool seen = S.BestStage >= a * 10; var ban = new Plate { Height = 150, Fill = seen ? Vista(460, 150, a, null, a + 20, .24) : B(Ui.Pit), Unit = 3 }; var p = V(ban, T(seen ? $"Akt {a + 1}: {act.Name}" : $"Akt {a + 1}: ???", 20, null, true, 10), T(seen ? Data.Story[a] : "Noch unerforscht. Kämpft euch bis hierher vor.", 13, Txt, false, 2));
        int goal = Math.Clamp(S.MaxStage, _diff * 80 + a * 10, _diff * 80 + a * 10 + 9); double own = Strength.Of(S); p.Children.Add(T($"Eure Kampfkraft: {Fmt.N(own)}", 15, null, true, 10)); p.Children.Add(Needs(own, Strength.Need(goal), $"Stufe {Data.StageName(goal).Split(' ')[0]} verlangt etwa", 13)); if (Game.IsGate(_diff * 80 + a * 10 + 9)) p.Children.Add(T("Der Boss auf Stufe 10 ist eine Hürde: deutlich stärker als alles davor. Hier müsst ihr eine Weile sammeln.", 12, Dim, false, 1));
        p.Children.Add(T("Stufen", 15, null, true, 10)); var row = new UniformGrid { Columns = 5, Margin = new Thickness(0, 5, 0, 0) }; for (int s = 0; s < 10; s++)
        {
            int g = _diff * 80 + a * 10 + s; bool boss = s is 4 or 9; var b = Btn(Game.IsGate(g) ? "Hürde" : boss ? $"Boss {s + 1}" : $"{s + 1}", () => Do(() => G.GoTo(g)), S.Stage == g, g <= S.MaxStage, 10); b.Height = 46; b.Margin = new Thickness(0, 0, 6, 6); b.Padding = new Thickness(2, 0, 2, 2); if (S.Stage != g && g <= S.MaxStage && boss) b.Background = Shade(0xFF9A3440);
            b.ToolTip = $"Empfohlene Kampfkraft: {Fmt.N(Strength.Need(g))}" + (boss && seen ? "\n" + BossMoves.Tip(s == 4 ? act.MidBoss : act.Boss) : ""); ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, $"Stufe {a + 1}-{s + 1}"); row.Children.Add(b);
        }
        p.Children.Add(row); if (seen)
        {
            p.Children.Add(T("Bosse", 15, null, true, 8)); p.Children.Add(T($"{act.MidBoss.Name} und {act.Boss.Name}", 13, B(0xFFFF9A92))); p.Children.Add(T($"Monster ({act.Mobs.Count(m => S.Bestiary.ContainsKey(m.Name))} von {act.Mobs.Length} entdeckt)", 15, null, true, 10)); var mobs = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            foreach (var m in act.Mobs) { bool met = S.Bestiary.ContainsKey(m.Name); var i = Pic(Sprites.Monster(m.Sprite, m.Hue, m.Sat, m.Light, false), 2, met ? 1 : .18); i.Margin = new Thickness(0, 0, 8, 6); i.ToolTip = met ? $"{m.Name}: {Fmt.N(S.Bestiary[m.Name])}-mal besiegt" : "Noch nicht getroffen"; mobs.Children.Add(i); } p.Children.Add(mobs);
        }
        return Box(new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }, 12);
    }
}
