using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Der Held mit seinen sieben Plätzen drumherum, und die Gegenüberstellung zweier Teile</summary>
sealed partial class Panel
{
    FrameworkElement Doll(HeroSave h, bool open, Func<Slot, FrameworkElement> tile, double side)
    {
        uint rim = Chibi.RimOf(h.Cls); var mid = new Grid(); mid.Children.Add(new System.Windows.Shapes.Ellipse { Width = 300, Height = 300, Fill = new RadialGradientBrush(C(0x90000000 | rim & 0xFFFFFF), Colors.Transparent), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(-60, 0, -60, 0) });
        mid.Children.Add(new System.Windows.Shapes.Ellipse { Width = 190, Height = 30, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 92), Fill = B(0x70000000) });
        var big = HeroPic(h.Cls, h.Look, 6, 8, 44, open ? 1 : .2); big.VerticalAlignment = VerticalAlignment.Bottom; big.Margin = new Thickness(-40, 0, -40, 104); mid.Children.Add(big);
        var am = tile(Slot.Amulett); am.HorizontalAlignment = HorizontalAlignment.Center; am.VerticalAlignment = VerticalAlignment.Bottom; am.Margin = new Thickness(0); mid.Children.Add(am);
        FrameworkElement Side(params Slot[] l) { var p = V(l.Select(x => { var t = tile(x); t.Margin = new Thickness(0, 0, 0, 12); return (UIElement)t; }).ToArray()); p.VerticalAlignment = VerticalAlignment.Bottom; return p; }
        return Cols(0, (Px(side), Side(Slot.Waffe, Slot.Handschuhe, Slot.Ring)), (Star(), mid), (Px(side), Side(Slot.Helm, Slot.Rüstung, Slot.Stiefel)));
    }
    static TextBlock Center(TextBlock t) { t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
    /// <summary>Werte zweier Teile Zeile für Zeile, links a, rechts b. Das Urteil steht darüber</summary>
    static Border Table(Item? a, Item? b)
    {
        List<(string n, string v)> Vals(Item? x) { var l = new List<(string, string)>(); if (x == null) return l; if (x.Atk > 0) l.Add(("Angriff", Fmt.N(x.Atk))); if (x.Hp > 0) l.Add(("Leben", Fmt.N(x.Hp))); if (x.Def > 0) l.Add(("Rüstung", Fmt.N(x.Def))); foreach (var q in x.Affixes.OrderBy(q => q.Stat)) l.Add((Data.Stats[(int)q.Stat].Name + " in %", "+" + Num(q.Value))); return l; }
        var va = Vals(a); var vb = Vals(b); var cmp = new StackPanel(); foreach (var n in va.Concat(vb).Select(x => x.n).Distinct().OrderBy(n => n.EndsWith("%")))
        {
            TextBlock V1(List<(string n, string v)> l) { int k = l.FindIndex(x => x.n == n); return Center(T(k < 0 ? "–" : l[k].v, 13, k < 0 ? Dim : Txt, true)); }
            cmp.Children.Add(new Border { Child = Cols(4, (Px(Ui.Tip ? 98 : 78), V1(va)), (Star(), Center(T(n, 13, Dim))), (Px(Ui.Tip ? 98 : 78), V1(vb))), Padding = new Thickness(0, 2, 0, 3), BorderBrush = B(Ui.Edge), BorderThickness = new Thickness(0, 0, 0, 1) });
        }
        return new Border { Child = cmp, Background = B(Ui.Row), CornerRadius = new CornerRadius(3), Padding = new Thickness(8, 4, 8, 5), Margin = new Thickness(0, 8, 0, 0) };
    }
    /// <summary>Für Prüfbilder: beide Hinweise zu einem Teil nebeneinander</summary>
    public FrameworkElement Tips(Item i) { FrameworkElement Out(object t) { var tip = (ToolTip)t; var e = (FrameworkElement)tip.Content; tip.Content = null; return e; } var row = H(Out(CompareTip(i, S.Heroes[0])), Out(Tip(i))); row.Background = B(Ui.Ink); System.Windows.Documents.TextElement.SetFontFamily(row, FontFamily); return row; }
    /// <summary>Beim Drüberfahren: links das angelegte Teil des Helden, rechts das Teil unter der Maus</summary>
    ToolTip CompareTip(Item i, HeroSave h)
    {
        using var _ = new Ui.Mode(false, true);
        var worn = h.Gear[(int)i.Slot]; UIElement Head(string title, Item? x)
        {
            uint c = x != null ? Data.RarityColor[x.Rarity] : Ui.Edge2; var pic = new Border { Child = x != null ? ItemPic(x, 3) : Pic(Sprites.Icon(i.Slot == Slot.Waffe ? h.Cls : 8 + (int)i.Slot, 3), 3, .2), Width = 80, Height = 80, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 5, 0, 0), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Card, c, .6)), C(Sprites.Mix(Ui.Card, c, .1))), BorderBrush = B(c), BorderThickness = new Thickness(1) };
            return V(Center(T(title, 13, Txt, true)), pic, Center(T(x != null ? Data.ItemName(x) : "Nichts", 14, x != null ? B(c) : Dim, true, 5)), Center(T(x != null ? $"{Data.Rarities[x.Rarity]} · Stufe {x.Level}" : "", 12, Dim)));
        }
        var p = V(Cols(12, (Star(), Head($"{Data.Classes[h.Cls].Name} trägt", worn)), (Star(), Head("Dieses Teil", i))), Table(worn, i)); p.Width = 500;
        void Extra(string t, Item? x) { if (x == null || x.Power < 0 && x.Set < 0 && x.Gems.Count == 0) return; p.Children.Add(T(t, 12, Dim, true, 8)); GemLines(p, x); if (x.Power >= 0) p.Children.Add(T($"{Data.Powers[x.Power].Name}: {Data.Powers[x.Power].Desc}", 12, Shine)); if (x.Set >= 0) p.Children.Add(T("Set: " + Data.Sets[x.Set].Name, 12, Good, true)); }
        Extra("Angelegt", worn); Extra("Dieses Teil", i);
        return new ToolTip { Content = new Border { Child = p, Background = B(Ui.Deep), BorderBrush = B(Data.RarityColor[i.Rarity]), BorderThickness = new Thickness(2), Padding = new Thickness(12) }, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), HasDropShadow = false, Foreground = Txt };
    }
}
