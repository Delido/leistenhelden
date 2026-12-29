using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Farbe des Level-Rahmens: alle 25 Level wird er edler</summary>
static class Rank
{
    static readonly uint[] Cols = [0xFFE0965A, 0xFFD4DEEE, 0xFFFFD048, 0xFFCF8CFF, 0xFFFF5A6E]; static readonly string[] Names = ["Bronze", "Silber", "Gold", "Amethyst", "Rubin"];
    public static uint Of(int level) => Cols[Math.Clamp(level / 25, 0, 4)];
    public static string Tip(int level) { int t = Math.Clamp(level / 25, 0, 4); return $"Level {level}, Rahmen: {Names[t]}" + (t < 4 ? $"\nAb Level {(t + 1) * 25}: {Names[t + 1]}" : ""); }
}

sealed partial class Panel
{
    readonly int[] _lvWas = new int[9], _lvFlash = new int[9];
    /// <summary>Kleine Plakette mit der Levelzahl, sitzt unten auf einem Heldenbild</summary>
    static Border LvPlate(int n, double size) => new() { Background = B(Ui.Ink), BorderBrush = B(Rank.Of(n)), BorderThickness = new Thickness(2), Padding = new Thickness(5, 0, 5, 0), MinWidth = size * 1.9, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false, Child = new TextBlock { Text = n.ToString(), FontFamily = Head, FontSize = size, FontWeight = FontWeights.Bold, Foreground = B(Sprites.Mix(Rank.Of(n), 0xFFFFFFFF, .35)), TextAlignment = TextAlignment.Center, Margin = new Thickness(0, -2, 0, -1) } };
    /// <summary>Heldenbild mit Levelplakette</summary>
    FrameworkElement Face(int cls, int k, double w, double plate, double opacity = 1)
    {
        uint rim = Chibi.RimOf(cls); var g = new Grid { Width = w, Height = w + plate * .45, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(new Border { Child = Bust(cls, S.Heroes[cls].Look, k, opacity), Width = w, Height = w, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Top, BorderBrush = B(Sprites.Mix(rim, Ui.Deep, .35)), BorderThickness = new Thickness(1), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Deep, rim, opacity < 1 ? .05 : .45)), C(Ui.Pit)) }); if (opacity == 1) g.Children.Add(LvPlate(S.Heroes[cls].Level, plate)); return g;
    }
    /// <summary>Großes Wappen mit dem Level</summary>
    static FrameworkElement Emblem(int n, double w)
    {
        uint c = Rank.Of(n); PointCollection P(double i) { double r = w - i, m = w / 2, h = w * 1.12 - i; return [new(m, i * .7), new(r, w * .2 + i * .2), new(r, h * .66), new(m, h), new(i, h * .66), new(i, w * .2 + i * .2)]; }
        var g = new Grid { Width = w, Height = w * 1.14, ToolTip = Rank.Tip(n), Background = Brushes.Transparent }; g.Children.Add(new System.Windows.Shapes.Polygon { Points = P(0), Fill = B(Ui.Ink) }); g.Children.Add(new System.Windows.Shapes.Polygon { Points = P(3), Fill = new LinearGradientBrush(C(Sprites.Mix(c, 0xFFFFFFFF, .55)), C(Sprites.Mix(c, 0xFF000000, .45)), 70) }); g.Children.Add(new System.Windows.Shapes.Polygon { Points = P(8), Fill = new LinearGradientBrush(C(Sprites.Mix(Ui.Ink, c, .42)), C(Sprites.Mix(Ui.Ink, c, .12)), 90) });
        var t = V(Center(new TextBlock { Text = "LEVEL", FontFamily = Body, FontSize = Math.Max(10, w * .125), FontWeight = FontWeights.Bold, Foreground = B(Sprites.Mix(c, 0xFFFFFFFF, .3)) }), Center(new TextBlock { Text = n.ToString(), FontFamily = Head, FontSize = w * (n > 99 ? .37 : .47), FontWeight = FontWeights.Bold, Foreground = B(0xFFFFFFFF), Margin = new Thickness(0, -w * .09, 0, 0) })); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 0, w * .04); g.Children.Add(t); return g;
    }
    /// <summary>Name, Wappen und Weg zum nächsten Level</summary>
    FrameworkElement HeroHead(HeroSave h, string sub, double size)
    {
        var xp = new ContentControl { Focusable = false }; void Xp() => xp.Content = V(Progress(h.Xp / Game.XpNeed(h.Level), B(Rank.Of(h.Level)), 9), T($"Noch {Fmt.N(Math.Max(0, Game.XpNeed(h.Level) - h.Xp))} Erfahrung bis Level {h.Level + 1}", 12, Txt, false, 3)); Xp(); _live.Add(Xp);
        var tx = V(T(h.Path > 0 ? Ways.Name(h.Cls, h.Path) : Data.Classes[h.Cls].Name, size, null, true), T(sub, 13, Txt), xp); tx.VerticalAlignment = VerticalAlignment.Center; return Cols(12, (GridLength.Auto, Emblem(h.Level, 84)), (Star(), tx));
    }
    /// <summary>Die Gruppe links in der Leiste, auf jeder Seite zu sehen</summary>
    FrameworkElement PartyBox()
    {
        var p = new StackPanel { Margin = new Thickness(0, 2, 0, 0) }; foreach (int c in S.Party)
        {
            int k = c; var h = S.Heroes[k]; if (_lvWas[k] > 0 && h.Level > _lvWas[k]) _lvFlash[k] = _frame + 16; _lvWas[k] = h.Level;
            var num = new TextBlock { FontFamily = Head, FontSize = 25, FontWeight = FontWeights.Bold, Margin = new Thickness(5, -8, 0, -3) }; var fill = new Border { HorizontalAlignment = HorizontalAlignment.Left, Height = 5 }; var trough = new Border { Background = B(Ui.Pit), Width = 98, Height = 5, HorizontalAlignment = HorizontalAlignment.Left, Child = fill };
            void U() { num.Text = h.Level.ToString(); num.Foreground = B(Sprites.Mix(Rank.Of(h.Level), 0xFFFFFFFF, .25)); fill.Background = B(Rank.Of(h.Level)); fill.Width = 98 * Math.Clamp(h.Xp / Game.XpNeed(h.Level), 0, 1); } U(); _live.Add(U);
            var lv = T("Level", 12, Dim, true); lv.VerticalAlignment = VerticalAlignment.Bottom; var tx = V(T(Data.Classes[k].Name, 12, Txt, true), H(lv, num), trough); tx.Margin = new Thickness(8, 0, 0, 0); tx.VerticalAlignment = VerticalAlignment.Center;
            var face = new Border { Child = Bust(k, h.Look, 2), Width = 40, Height = 48, ClipToBounds = true, Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Deep, Chibi.RimOf(k), .5)), C(Ui.Pit)), BorderBrush = B(Rank.Of(h.Level)), BorderThickness = new Thickness(2) };
            var b = Btn(H(face, tx), () => { _hero = k; _sub = 0; _node = -1; ShowTab(0); }, false, true, 10); b.Width = 168; b.Height = 66; b.Padding = new Thickness(5, 0, 2, 0); b.Margin = new Thickness(0, 0, 0, 3); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Background = Grad(Sprites.Mix(Ui.Ink, Chibi.RimOf(k), .2), Sprites.Mix(Ui.Ink, Chibi.RimOf(k), .08)); b.ToolTip = Rank.Tip(h.Level); AutomationProperties.SetName(b, $"Gruppe: {Data.Classes[k].Name}, Level {h.Level}");
            if (_lvFlash[k] > _frame) { var still = b.Background; _anim.Add(n => b.Background = n < _lvFlash[k] && n % 2 == 0 ? B(Rank.Of(h.Level)) : still); } p.Children.Add(b);
        }
        return p;
    }
}
