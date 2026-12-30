using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Shapes = System.Windows.Shapes;

namespace Leistenhelden;

/// <summary>Der Skillbaum: drei Pfade wachsen vom Helden aus nach oben</summary>
sealed partial class Panel
{
    public void PickTree(int cls) { if (_hero != cls) _node = -1; _hero = cls; _sub = 1; }
    int _treeOf = -1; bool _treeJump; int _node = -1; const double TreeW = 846, TreeH = 1232, Low = 566;
    static Point NodeAt(int n) { double x = 141 + n / Tree.PerPath * 282; return (n % Tree.PerPath) switch { 0 => new(x, Low + 520), 1 => new(x - 58, Low + 440), 2 => new(x + 58, Low + 440), 3 => new(x, Low + 354), 4 => new(x - 58, Low + 262), 5 => new(x + 58, Low + 262), 6 => new(x - 62, Low + 168), 7 => new(x + 62, Low + 168), 8 => new(x, Low + 72), 9 => new(x - 58, 536), 10 => new(x + 58, 536), 11 => new(x, 450), 12 => new(x - 58, 358), 13 => new(x + 58, 358), 14 => new(x - 62, 262), 15 => new(x + 62, 262), 16 => new(x, 164), _ => new(x, 58) }; }
    static double NodeSize(int n) => (n % Tree.PerPath) switch { 8 or 16 or 17 => 66, _ => Tree.Big(n) ? 58 : 44 };

    FrameworkElement TreePage(HeroSave h, ClassDef c, bool open, FrameworkElement bench)
    {
        using var _ = new Ui.Mode(true); var cv = new System.Windows.Controls.Canvas { Width = TreeW, Height = TreeH, ClipToBounds = true }; var info = new ContentControl { Focusable = false };
        void Put(FrameworkElement e, double x, double y) { System.Windows.Controls.Canvas.SetLeft(e, x); System.Windows.Controls.Canvas.SetTop(e, y); cv.Children.Add(e); }
        void Line(Point a, Point b, uint col, bool on) { if (on) cv.Children.Add(new Shapes.Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = B(0x50000000 | col & 0xFFFFFF), StrokeThickness = 9 }); cv.Children.Add(new Shapes.Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = on ? B(Ui.Lit(col)) : B(Ui.Edge2), StrokeThickness = on ? 3 : 2 }); }
        uint ColOf(int p) => c.Skills[p].Color; var root = new Point(TreeW / 2, Low + 594); bool ends(int n) => n % Tree.PerPath is 8 or 17;
        // Schein und Namen der Pfade
        var names = H(); names.Margin = new Thickness(0, 0, 0, 6);
        for (int p = 0; p < 3; p++)
        {
            int sp = Tree.Spent(h, p); uint k = ColOf(p); Put(new Shapes.Ellipse { Width = 330, Height = TreeH, Fill = new RadialGradientBrush(C((uint)(28 + Math.Min(60, sp * 2)) << 24 | k & 0xFFFFFF), Colors.Transparent), IsHitTestVisible = false }, p * 282 - 24, -20);
            var t = T(Tree.Paths[_hero][p].Name, 17, B(Ui.Lit(k)), true); t.Width = 282; t.TextAlignment = TextAlignment.Center; names.Children.Add(t);
        }
        for (int n = 0; n < Tree.Count; n++) { if (n % Tree.PerPath == 0) Line(root, NodeAt(n), ColOf(n / Tree.PerPath), h.Tree[n] > 0); foreach (int q in Tree.ParentsOf(n)) Line(NodeAt(q), NodeAt(n), ColOf(n / Tree.PerPath), h.Tree[n] > 0 && h.Tree[q] >= Tree.Max(q)); }
        for (int p = 0; p < 3; p++) { var t = T("oder", 12, Dim); t.Width = 60; t.TextAlignment = TextAlignment.Center; Put(t, p * 282 + 111, Low + 160); var u = T("oder", 12, Dim); u.Width = 60; u.TextAlignment = TextAlignment.Center; Put(u, p * 282 + 111, 254); }
        var face = new Border { Child = Bust(_hero, h.Look, 4), Width = 66, Height = 66, ClipToBounds = true, CornerRadius = new CornerRadius(33), BorderBrush = OnLine, BorderThickness = new Thickness(2), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Deep, Chibi.RimOf(_hero), .5)), C(Ui.Pit)) }; Put(face, root.X - 33, root.Y - 33);

        void Show(int n)
        {
            using var _ = new Ui.Mode(true);
            if (n < 0) { info.Content = V(T("So geht es", 17, null, true), T("Jeder der drei Pfade gehört zu einer Fähigkeit. Die großen Knoten verändern sie sichtbar im Kampf.", 13, Txt, false, 6), T("Fahr über einen Knoten, um zu lesen, was er macht. Klick lernt ihn, mit Umschalt gleich ganz. Rechtsklick nimmt ihn wieder zurück. Das kostet nichts, probier also ruhig herum.", 13, Dim, false, 10), T("Weiter hinauf geht es, sobald ein Knoten darunter voll ist. Über dem Meister beginnt der obere Baum, und ganz oben wartet ein Knoten ohne Ende.", 13, Dim, false, 10)); return; }
            int p = n / Tree.PerPath, r = n % Tree.PerPath; uint k = ends(n) ? 0xFFFFD75E : ColOf(p); string kind = r switch { 3 or 11 => "Verändert die Fähigkeit", 6 or 7 or 14 or 15 => "Verändert die Fähigkeit · nur einer von beiden", 8 => "Meisterknoten", 16 => "Großmeister", 17 => "Endlos", 5 or 10 => "Fähigkeit", _ => "Werte" }; bool full = h.Tree[n] >= Tree.Max(n), can = open && Tree.Can(h, n); int ot = Tree.Other(n);
            string st = !open ? "Dieser Held ist noch nicht frei." : full ? "Gelernt. Rechtsklick nimmt ihn zurück." : can ? "Klick zum Lernen (1 Punkt)." : ot >= 0 && h.Tree[ot] > 0 ? $"Du hast dich hier für „{Tree.Name(_hero, ot)}“ entschieden." : !Tree.Open(h.Tree, n) ? "Braucht zuerst: " + string.Join(" oder ", Tree.ParentsOf(n).Select(q => Tree.Name(_hero, q)).Distinct()) + "." : "Gerade kein Punkt frei.";
            var pic = new Border { Child = Pic(Tree.Icon(_hero, n, k), 5), Width = 74, Height = 74, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(4), Background = new RadialGradientBrush(C(Sprites.Mix(Ui.Card, k, .45)), C(Ui.Pit)), BorderBrush = B(k), BorderThickness = new Thickness(1) };
            info.Content = V(pic, T(Tree.Name(_hero, n), 18, B(Ui.Lit(k)), true, 10), T($"{Tree.Paths[_hero][p].Name} · {kind}", 12, Dim), T(Tree.Desc(_hero, n), 14, Txt, false, 12), T(r == 17 ? $"Rang {h.Tree[n]}" : $"Rang {h.Tree[n]} von {Tree.Max(n)}", 13, Accent, true, 12), T(st, 13, can ? Accent : Dim, false, 4));
        }
        for (int n = 0; n < Tree.Count; n++)
        {
            int k = n, r = n % Tree.PerPath; bool has = h.Tree[n] > 0, full = h.Tree[n] >= Tree.Max(n), can = open && Tree.Can(h, n), way = Tree.Open(h.Tree, n); uint col = ends(n) ? 0xFFFFD75E : ColOf(n / Tree.PerPath); double z = NodeSize(n); var at = NodeAt(n);
            if (has || can) { var halo = new Shapes.Ellipse { Width = z * 1.9, Height = z * 1.9, Fill = new RadialGradientBrush(C(0xB0000000 | col & 0xFFFFFF), Colors.Transparent), IsHitTestVisible = false, Opacity = has ? .75 : .5 }; Put(halo, at.X - z * .95, at.Y - z * .95); if (can) _anim.Add(f => halo.Opacity = .55 + .4 * Math.Sin(f * .7)); }
            var b = Btn(Pic(Tree.Icon(_hero, n, has || can || way ? col : 0xFF8A8078), z > 60 ? 5 : z > 50 ? 4 : 3, has ? 1 : can ? .95 : way ? .7 : .4), () => Do(() => { _node = k; int m = Ui.Shift ? 10 : 1; bool any = false; while (open && m-- > 0 && Tree.Learn(h, k)) any = true; if (any) G.Changed(); }), false, true, 8);
            b.Width = b.Height = z; b.Padding = new Thickness(0); b.Background = has ? new RadialGradientBrush(C(Sprites.Mix(Ui.Card, col, .6)), C(Sprites.Mix(Ui.Pit, col, .2))) : Grad(Ui.Row, Ui.Pit); b.BorderBrush = has ? B(Sprites.Mix(col, 0xFFFFFFFF, .4)) : can ? B(col) : B(Ui.Edge2); b.BorderThickness = new Thickness(full || z > 60 ? 3 : 2);
            b.MouseEnter += (_, _) => Show(k); b.MouseLeave += (_, _) => Show(_node); b.MouseRightButtonUp += (_, e) => { e.Handled = true; Do(() => { _node = k; int m = Ui.Shift ? 10 : 1; bool any = false; while (m-- > 0 && Tree.Undo(h, k)) any = true; if (any) { S.KeepBag(); G.Changed(); } }); }; AutomationProperties.SetName(b, $"Knoten {n}: {Tree.Name(_hero, n)}"); Put(b, at.X - z / 2, at.Y - z / 2);
            int ot = Tree.Other(n); string how = !open ? "Dieser Held ist noch nicht frei." : can ? "Klick: 1 Punkt einsetzen" + (has ? "  ·  Rechtsklick: zurücknehmen" : "") : full ? "Gelernt  ·  Rechtsklick: zurücknehmen" : ot >= 0 && h.Tree[ot] > 0 ? $"Du hast dich hier für „{Tree.Name(_hero, ot)}“ entschieden." : !way ? "Braucht zuerst: " + string.Join(" oder ", Tree.ParentsOf(n).Select(q => Tree.Name(_hero, q)).Distinct()) + "." : "Gerade kein Punkt frei.";
            string sum = has && Tree.StatOf(_hero, n) is { } sv0 ? $"Jetzt: +{(Tree.PerRank(sv0) * h.Tree[n]).ToString("0.##", Fmt.De)} % {Data.Stats[(int)sv0].Name}" : has && (r is 5 or 10) ? $"Jetzt: {Tree.Boost * 100 * h.Tree[n]:0} % stärker" : "";
            SetHint(b, Hint(Tree.Name(_hero, n), Tree.Paths[_hero][n / Tree.PerPath].Name, col, r == 17 ? $"Rang {h.Tree[n]}" : $"Rang {h.Tree[n]} von {Tree.Max(n)}", (Tree.Desc(_hero, n), null), (sum, B(0xFF8CE868)), (how, can ? B(0xFFFFE27A) : B(0xFFA8A4BC))));
            bool big = z > 50; var lab = T(r == 17 && has ? $"{Tree.Name(_hero, n)} {h.Tree[n]}" : big ? Tree.Name(_hero, n) : $"{h.Tree[n]}/{Tree.Max(n)}", big ? 12 : 11, has ? Txt : Dim, has && big); lab.Width = 124; lab.TextAlignment = TextAlignment.Center; lab.TextWrapping = TextWrapping.NoWrap; lab.IsHitTestVisible = false; if (r == 0) { lab.TextAlignment = TextAlignment.Left; Put(lab, at.X + z / 2 + 6, at.Y - 8); } else Put(lab, at.X - 62, at.Y + z / 2 + 1);
        }
        Show(_node);
        var pts = V(T(h.TreePoints.ToString(), 32, null, true), T(h.TreePoints == 1 ? "Punkt frei" : "Punkte frei", 13, h.TreePoints > 0 ? Accent : Dim), T($"{h.Tree.Sum()} verteilt. Jedes Level bringt einen.", 12, Dim, false, 2));
        var reset = Btn("Alles zurücknehmen", () => Do(() => { h.Tree = new int[Tree.Count]; _node = -1; S.KeepBag(); G.Changed(); }), false, h.Tree.Sum() > 0); reset.HorizontalAlignment = HorizontalAlignment.Left; var side = new DockPanel(); DockPanel.SetDock(pts, Dock.Top); side.Children.Add(pts); DockPanel.SetDock(reset, Dock.Bottom); side.Children.Add(reset); info.Margin = new Thickness(0, 16, 0, 10); side.Children.Add(info);
        var sv = new ScrollViewer { Content = cv, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; int high = Enumerable.Range(0, Tree.Count).Where(q => h.Tree[q] > 0).DefaultIfEmpty(0).MinBy(q => NodeAt(q).Y); if (_scroll == null || _treeOf != _hero) sv.ScrollToVerticalOffset(Math.Max(0, NodeAt(high).Y - 260)); if (_treeOf != _hero) _treeJump = true; _treeOf = _hero; _scroll = sv;
        var field = new DockPanel(); DockPanel.SetDock(names, Dock.Top); field.Children.Add(names); field.Children.Add(sv); var back = Btn("‹  Zurück zum Helden", () => Do(() => _sub = 0)); back.Margin = new Thickness(0, 0, 0, 12); bench.Margin = new Thickness(0, 0, 0, 8);
        DockPanel.SetDock(back, Dock.Top); side.Children.Insert(0, back); var top = bench; var d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(new Plate { Child = Cols(74, (Px(TreeW + 16), field), (Star(), side)), Padding = new Thickness(26, 16, 26, 20), Spine = (int)TreeW + 68, Unit = 4 }); return d;
    }
}
