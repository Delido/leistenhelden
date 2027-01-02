using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Die Heldenseite: der Held auf dem Podest, seine Ausrüstung darum herum, rechts sein Blatt, unten alle anderen</summary>
sealed partial class Panel
{
    FrameworkElement? Heroes()
    {
        var c = Data.Classes[_hero]; var h = S.Heroes[_hero]; bool open = c.UnlockStage <= S.BestStage; int pos = S.Party.IndexOf(_hero); var bench = Lineup(); if (_sub == 1) return TreePage(h, c, open, bench);
        // Ausrüstung links und rechts vom Helden
        if (_for != _hero) { Shut(); _for = _hero; } void Gear(Slot sl, double x, double y) { var it = h.Gear[(int)sl]; var b = Tile(it, sl, _hero, () => Do(() => Show(h.Gear[(int)sl], sl)), _sub == 6 && _slot == (int)sl, 123); b.Margin = new Thickness(0); if (it == null) b.ToolTip = sl + ": leer. Klick zeigt, was im Beutel passt."; else Draggable(b, it); AutomationProperties.SetName(b, $"{sl}: {(it != null ? Data.ItemName(it) : "leer")}"); var spot = new Border { Child = b }; _spots.Add(new(spot, i => i.Slot == sl && Game.Fits(h, i), i => { Give(h, i); Show(i, sl); }, _ => spot)); Place(_field, spot, x, y); }
        Gear(Slot.Waffe, 72, 150); Gear(Slot.Handschuhe, 40, 300); Gear(Slot.Ring, 72, 450); Gear(Slot.Helm, 696, 92); Gear(Slot.Amulett, 728, 234); Gear(Slot.Rüstung, 728, 376); Gear(Slot.Stiefel, 696, 518); if (open && Data.Open(S, "Edelsteine")) HeroSockets(h);
        var party = H(); void PB(string n, string tip, Action a, bool en) { var b = Btn(n, () => Do(() => { a(); G.LeaveRun(); G.StartStage(); }), false, en); b.Margin = new Thickness(4, 0, 4, 0); b.ToolTip = tip; party.Children.Add(b); }
        if (pos >= 0) { PB("‹  Weiter nach hinten", "Die Stufe beginnt dabei von vorn", () => { S.Party.RemoveAt(pos); S.Party.Insert(pos + 1, _hero); }, pos < S.Party.Count - 1); PB("Weiter nach vorne  ›", "Wer vorne steht, steckt die Schläge ein. Die Stufe beginnt dabei von vorn", () => { S.Party.RemoveAt(pos); S.Party.Insert(pos - 1, _hero); }, pos > 0); }
        else if (!open) party.Children.Add(Px10($"Wird auf Stufe {Data.StageName(c.UnlockStage)} freigeschaltet", 26, B(0xFFFFE9B8), true)); else if (_send == _hero) party.Children.Add(Px10("Klick unten auf den Helden, den er ablösen soll", 26, B(0xFFFFE27A), true));
        else if (G.TripOf(_hero) is { } trip) { var go = Btn(G.Back(trip) ? "Zurück vom Botengang  ›" : "Unterwegs, holt Material  ›", () => ShowTab(17)); go.FontSize = 26; go.Padding = new Thickness(18, 4, 18, 6); AutomationProperties.SetName(go, "Zum Botengang"); party.Children.Add(go); }
        else { var go = Look(Btn("Aufs Feld schicken", () => Do(() => _send = _hero)), Green, IcUp); go.FontSize = 26; go.Padding = new Thickness(18, 4, 18, 6); AutomationProperties.SetName(go, "Aufs Feld schicken"); party.Children.Add(go); }
        var mid = new Border { Width = 700, Child = party }; party.HorizontalAlignment = HorizontalAlignment.Center; Place(_field, mid, 98, 658);
        var sheet = HeroSheet(h, c, open); _spots.Add(new(sheet, i => h.Gear.Contains(i), i => { G.Unequip(h, i.Slot); Shut(); }, _ => null)); sheet.Width = 548; sheet.Height = 618; Place(_field, sheet, 872, 80); bench.Width = 1400; Place(_field, bench, 20, 706); return null;
    }
    /// <summary>Das Pergament: Name, Level, die drei wichtigsten Werte und darunter Beutel, Können oder Mehr. Ein angeklicktes Teil füllt das ganze Blatt</summary>
    FrameworkElement HeroSheet(HeroSave h, ClassDef c, bool open)
    {
        using var _ = new Ui.Mode(true); if (_sub == 6 && HeroCard(h) is { } card) return new Plate { Child = card, Padding = new Thickness(24, 20, 22, 20), Unit = 4 }; var st = HeroStats.Of(S, h); var top = new DockPanel(); var lv = Px10(h.Level.ToString(), h.Level > 99 ? 36 : 44, B(0xFFFFFFFF), true); lv.HorizontalAlignment = HorizontalAlignment.Center; lv.Margin = new Thickness(0, -14, 0, 0); var ll = Px10("Level", 20, B(0xFFFFE0D0)); ll.HorizontalAlignment = HorizontalAlignment.Center; var lt = V(ll, lv); lt.VerticalAlignment = VerticalAlignment.Center;
        var seal = new Border { Width = 104, Height = 104, Child = lt, ToolTip = Rank.Tip(h.Level), Margin = new Thickness(10, -4, -6, 0) }; Skin(seal, Scene.Seal(h.Level < 25 ? 0xFFC83A44 : Rank.Of(h.Level))); if (h.Level >= 25 && lt.Children[0] is TextBlock cap) { cap.Foreground = B(Ui.Ink); cap.Effect = null; } DockPanel.SetDock(seal, Dock.Right); top.Children.Add(seal);
        var xp = new ContentControl { Focusable = false }; void Xp() { xp.Content = Progress(h.Xp / Game.XpNeed(h.Level), B(0xFFE8A030), 10); xp.ToolTip = $"Noch {Fmt.N(Math.Max(0, Game.XpNeed(h.Level) - h.Xp))} Erfahrung bis Level {h.Level + 1}"; } Xp(); _live.Add(Xp);
        top.Children.Add(V(T(h.Path > 0 ? Ways.Name(h.Cls, h.Path) : c.Name, 28, null, true), T(h.Path > 0 ? $"{c.Name} · {Ways.Of(_hero, h.Path).Motto}" : c.Role, 13, Dim), T("Kampfkraft " + Fmt.N(Strength.Of(S, [h])), 15, Txt, true), xp));
        FrameworkElement Main(Stat s, uint col, string v, string n) { var t = V(T(v, 21, Txt, true), T(n, 12, Dim)); ((TextBlock)t.Children[0]).Margin = new Thickness(0, 0, 0, -4); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(9, 0, 0, 0); return H(Pic(Tree.StatIcon(s, col), 6), t); }
        var three = new UniformGrid { Rows = 1, Margin = new Thickness(0, 8, 0, 8) }; three.Children.Add(Main(Stat.Atk, 0xFFD04838, Fmt.N(st.Atk), "Schaden")); three.Children.Add(Main(Stat.Hp, 0xFFD84878, Fmt.N(st.Hp), "Leben")); three.Children.Add(Main(Stat.Def, 0xFF3C70B8, Fmt.N(st.Def), "Rüstung"));
        var icons = H(); for (int p = 0; p < 3; p++) icons.Children.Add(Pad(Pic(Tree.Icon(_hero, p * Tree.PerPath + 3, Sprites.Mix(c.Skills[p].Color, 0xFFFFFFFF, .2)), 3), 0)); foreach (FrameworkElement e in icons.Children) e.Margin = new Thickness(0, 0, 8, 0);
        var tt = Px10(h.TreePoints > 0 ? $"Skillbaum: {(h.TreePoints == 1 ? "1 Punkt frei" : $"{h.TreePoints} Punkte frei")}" : "Skillbaum", 26, B(h.TreePoints > 0 ? 0xFFFFE27A : 0xFFFFF2CC)); tt.VerticalAlignment = VerticalAlignment.Center; var tree = Btn("", () => Do(() => _sub = 1), false, open); tree.Content = H(icons, tt); tree.Height = 46; AutomationProperties.SetName(tree, "Skillbaum öffnen"); tree.ToolTip = string.Join("  ·  ", Tree.Paths[_hero].Select(p => p.Name));
        var subs = H(); foreach (var (n, k) in new[] { ("Beutel", 6), ("Können", 0), ("Mehr", 5) }) { bool more = k == 5, on = more ? _sub is 3 or 4 or 5 : _sub == k; var b = Btn(n, () => Do(() => { _sub = more && TodoN(_hero, 4) > 0 ? 4 : k; Shut(); }), on); b.FontSize = 24; b.Width = 161; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(k == 6 ? 0 : 8, 0, 0, 0); b.ToolTip = k switch { 6 => "Was dieser Held tragen kann", 0 => "Fähigkeiten und Skillbaum", _ => "Werte, Spezialisierung und Aussehen" }; AutomationProperties.SetName(b, "Blatt: " + n); subs.Children.Add(Badge(b, k == 0 ? TodoN(_hero, 0) + TodoN(_hero, 1) : more ? TodoN(_hero, 4) : 0)); } subs.Margin = new Thickness(0, 10, 0, 8);
        FrameworkElement More() { var r = H(); foreach (var (n, k) in new[] { ("Werte", 5), ("Spezialisierung", 4), ("Aussehen", 3) }) { var b = Btn(n, () => Do(() => _sub = k), _sub == k); b.Padding = new Thickness(10, 1, 10, 2); b.Margin = new Thickness(0, 0, 5, 0); AutomationProperties.SetName(b, "Blatt: " + n); r.Children.Add(Badge(b, TodoN(_hero, k))); } r.Margin = new Thickness(0, 0, 0, 8); return V(r, _sub switch { 4 => WayPage(h, c, open), 3 => Skins(h), _ => Numbers(h, st, open) }); }
        FrameworkElement Know() { var reset = Btn("Zurücksetzen", () => Do(() => { S.Set.AutoSkill = false; h.Skills = [1, 0, 0, 0]; G.Changed(); }), false, h.Skills.Sum() > 1); reset.ToolTip = "Nimmt alle Punkte aus den vier Fähigkeiten zurück"; var r = Cols(8, (Star(), Badge(tree, TodoN(_hero, 1))), (GridLength.Auto, reset)); r.Margin = new Thickness(0, 0, 4, 9); return V(r, Skills(h, c, open)); }
        FrameworkElement low = _sub == 6 ? HeroBag(h) : new ScrollViewer { Content = _sub == 0 ? Know() : More(), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        var d = new DockPanel(); foreach (var e in new[] { top, three, BetterBtn(), subs }) { DockPanel.SetDock(e, Dock.Top); d.Children.Add(e); } if (_note.Length > 0) { var nt = T(_note, 13, Good, true, 4); DockPanel.SetDock(nt, Dock.Bottom); d.Children.Add(nt); } d.Children.Add(low); return new Plate { Child = d, Padding = new Thickness(24, 18, 22, 20), Unit = 4 };
    }
    /// <summary>Alle Werte, besondere Kräfte, Sets und Verbindungen</summary>
    FrameworkElement Numbers(HeroSave h, HeroStats st, bool open)
    {
        var bits = new UniformGrid { Columns = 3 }; void Bit(Stat s, uint col, string v, string n) => bits.Children.Add(StatBit(s, col, v, n));
        Bit(Stat.Speed, 0xFFFFD75E, Num(st.Speed) + "/s", "Tempo"); Bit(Stat.Crit, 0xFFFF9A4A, Num(st.Crit) + " %", "Krit-Chance"); Bit(Stat.CritDmg, 0xFFFFB84A, "+" + Num(st.CritDmg) + " %", "Krit-Schaden"); Bit(Stat.Dodge, 0xFF7DE8D8, Num(st.Dodge) + " %", "Ausweichen"); Bit(Stat.Leech, 0xFFE84A6A, Num(st.Leech) + " %", "Lebensraub"); Bit(Stat.Boss, 0xFFC78BFF, "+" + Num(st.Boss) + " %", "Gegen Bosse"); Bit(Stat.Cdr, 0xFF8FD0FF, "+" + Num(st.Cdr) + " %", "Fähigkeitstempo"); Bit(Stat.Gold, 0xFFFFD040, "+" + Num(st.Gold) + " %", "Goldfund"); Bit(Stat.Magic, 0xFF8CE868, "+" + Num(st.Magic) + " %", "Beuteglück");
        ((FrameworkElement)bits.Children[4]).ToolTip = $"Teil des Schadens, der als Leben zurückkommt. Höchstens {Num(Game.LeechRate * 100)} % des Lebens je Sekunde."; var extra = new WrapPanel(); void Chip(string s, string tip, uint col) => extra.Children.Add(new Border { Child = T(s, 13, B(Ui.Lit(col)), true), Background = B(Sprites.Mix(Ui.Row, col, .3)), Padding = new Thickness(8, 0, 8, 2), Margin = new Thickness(0, 2, 6, 4), ToolTip = tip });
        foreach (int q in st.Powers) Chip(Data.Powers[q].Name, Data.Powers[q].Desc, 0xFFE0A030); foreach (var q in h.Gear.Where(i => i?.Set >= 0).GroupBy(i => i!.Set)) Chip($"{Data.Sets[q.Key].Name} {q.Count()}/6", SetText(Data.Sets[q.Key], q.Count()), 0xFF6FCF6A);
        var p = V(bits); int feet = (int)Math.Round((Game.Feet[_hero] - 1) * 100); p.Children.Add(T(feet == 0 ? "Zu Fuß so schnell wie der Durchschnitt" : $"Zu Fuß {Math.Abs(feet)} % {(feet > 0 ? "schneller" : "langsamer")} als der Durchschnitt", 13, Dim)); if (extra.Children.Count > 0) { p.Children.Add(T("Besondere Kräfte und Sets", 14, null, true, 4)); p.Children.Add(extra); } if (open) { p.Children.Add(T("Verbindungen", 14, null, true, 4)); foreach (int i in Bonds.Of(_hero)) p.Children.Add(BondRow(i, S.Party.Contains(_hero) && S.Party.Contains(Bonds.Other(i, _hero)), _hero)); } return p;
    }
    FrameworkElement Skills(HeroSave h, ClassDef c, bool open)
    {
        var sk = new StackPanel(); for (int i = 0; i < 4; i++)
        {
            int k = i; var s = c.Skills[i]; int lv = h.Skills[i]; double pw = Data.SkillPower(s, lv); int max = Data.SkillMax(s.Kind); string val = s.Kind switch { Kind.Passive => $"+{Num(pw)} % {Data.Stats[(int)s.Stat].Name}", Kind.BuffAtk or Kind.BuffSpeed => $"+{Num(pw * 100)} % für {s.Extra} s", Kind.BuffDef => $"-{Num(Math.Min(.6, pw) * 100)} % Schaden für {s.Extra} s", Kind.Heal => $"{Num(Math.Min(Data.HealCap, pw) * 100)} % Leben", _ => $"{Num(pw * 100)} % Angriff" };
            var plus = Btn("+", () => Do(() => { int n = Ui.Shift ? 10 : 1; while (n-- > 0 && h.Points > 0 && h.Skills[k] < max) h.Skills[k]++; G.Changed(); }), false, h.Points > 0 && lv < max && open); AutomationProperties.SetName(plus, s.Name + " verbessern"); plus.VerticalAlignment = VerticalAlignment.Center; plus.ToolTip = "1 Punkt einsetzen, mit Umschalt 10";
            var ic = new Border { Child = Pic(Sprites.SkillIcon(s.Kind, s.Color), 3), Width = 52, Height = 52, Opacity = lv > 0 ? 1 : .6, Margin = new Thickness(0, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center };
            Skin(ic, Scene.Round(s.Color, lv > 0)); var tx = V(H(T(s.Name, 15, Txt, true), Pad(T($"Rang {lv} von {max}", 12, Dim), 9, 0, 4)), T(lv == 0 ? "Noch nicht gelernt" : val + (s.Cd > 0 ? $", alle {s.Cd:0} s" : ""), 13, Txt)); tx.VerticalAlignment = VerticalAlignment.Center; var d = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 4, 5), ToolTip = s.Desc + (max > 25 && lv < 100 && s.Kind is not (Kind.BuffAtk or Kind.BuffSpeed) ? $"\nSchub bei Rang {(lv / 25 + 1) * 25}" : "") }; DockPanel.SetDock(plus, Dock.Right); d.Children.Add(plus); DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic); d.Children.Add(tx); sk.Children.Add(d);
        }
        if (h.Points > 0) sk.Children.Insert(0, T(Count(h.Points, "Punkt", "Punkte") + " frei, mit + verteilen", 14, Good, true)); return sk;
    }
}
