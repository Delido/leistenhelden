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
}
