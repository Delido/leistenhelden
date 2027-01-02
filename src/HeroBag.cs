using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Leistenhelden;

sealed partial class Game
{
    /// <summary>Was „Alles verbessern“ gerade zu tun hätte</summary>
    public (int Parts, int Gems, int Points) Waiting() => (Outfit(false).Wear.Count, S.Gems.Count == 0 ? 0 : Math.Min(S.Gems.Values.Sum(), S.Party.Sum(c => Seats(c).Count(q => Pick(q) > 0))), S.Party.Sum(c => Free(S.Heroes[c])));
    static int Free(HeroSave h) => (Enumerable.Range(0, Tree.Count).Any(q => Tree.Can(h, q)) ? h.TreePoints : 0) + (Enumerable.Range(0, 4).Any(q => h.Skills[q] < Data.SkillMax(Data.Classes[h.Cls].Skills[q].Kind)) ? h.Points : 0);
    /// <summary>Bessere Teile aus dem Beutel, passende Edelsteine, freie Punkte. Kostet nichts und gilt für alle auf dem Feld.</summary>
    public (int Parts, int Gems, int Points, double Gain) Improve()
    {
        double was = Strength.Of(S); int parts = OutfitNow(false).Wear.Count, gems = AutoGems(), points = 0;
        foreach (int c in S.Party)
        {
            var h = S.Heroes[c]; int before = Free(h); SpendPoints(h);   // wer schon einen Pfad begonnen hat, bleibt darauf
            int first = Enumerable.Range(0, 3).MaxBy(p => Tree.Spent(h, p)); if (Tree.Spent(h, first) == 0) first = c is 0 or 5 ? 1 : 0; Tree.Auto(h, first, h.Tree[first * Tree.PerPath + 7] + h.Tree[first * Tree.PerPath + 15] > 0); points += before - Free(h);
        }
        Changed(); return (parts, gems, points, Strength.Of(S) / was - 1);
    }
}

/// <summary>Der Beutel gleich neben dem Helden: Teil anklicken, vergleichen, anlegen. Edelsteine setzt man dort ein, wo die Fassung ist.</summary>
sealed partial class Panel
{
    Item? _look; int _slot = -1, _for = -1; Seat? _seat; bool _deep, _tidyUp;
    void Shut() { _look = null; _slot = -1; _seat = null; _deep = false; }
    void Show(Item? i, Slot s) { _look = i; _slot = (int)s; _seat = null; _deep = false; _note = ""; if (i != null) i.New = false; _sub = 6; }

    /// <summary>Ein Knopf für alles, was sich ohne Nachdenken lohnt</summary>
    ((int, int, int) Key, (int Parts, int Gems, int Points) W) _wait = ((-1, 0, 0), default);
    FrameworkElement BetterBtn()
    {
        var key = (G.Rev, S.Party.Sum(c => S.Heroes[c].Points + S.Heroes[c].TreePoints + S.Heroes[c].Gear.Count(i => i?.Locked == true) * 100000), S.Bag.Count); if (_wait.Key != key) _wait = (key, G.Waiting()); var w = _wait.W;   // rechnet jedes Teil durch, darum nur nach Änderungen
        int n = w.Parts + w.Gems + w.Points; var l = new List<string>(); if (w.Parts > 0) l.Add(Count(w.Parts, "Teil", "Teile")); if (w.Gems > 0) l.Add(Count(w.Gems, "Stein", "Steine")); if (w.Points > 0) l.Add(Count(w.Points, "Punkt", "Punkte"));
        if (n == 0) { var ok = Center(T("Alle auf dem Feld sind bestens ausgerüstet", 15, Good, true)); ok.VerticalAlignment = VerticalAlignment.Center; return new Border { Child = ok, Height = 46, Background = B(Ui.Row) }; }
        var b = Btn($"Alles verbessern  ({string.Join(", ", l)})", () => Do(() =>
        {
            var r = G.Improve(); Shut(); var d = new List<string>(); if (r.Parts > 0) d.Add(Count(r.Parts, "Teil", "Teile") + " angelegt"); if (r.Gems > 0) d.Add(Count(r.Gems, "Stein", "Steine") + " eingesetzt"); if (r.Points > 0) d.Add(Count(r.Points, "Punkt", "Punkte") + " verteilt");
            _note = string.Join(", ", d) + (r.Gain > .001 ? $": +{Num(r.Gain * 100)} % Kampfkraft" : "");
        }), true);
        b.Height = 46; b.FontSize = 26; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.ToolTip = "Für alle auf dem Feld: legt bessere Teile aus dem Beutel an, setzt Edelsteine ein und verteilt freie Punkte.\nKostet nichts. Gesperrte Teile bleiben, wo sie sind."; ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, "Alles verbessern"); return b;
    }

    Button BagTile(HeroSave h, Item it, double gain)
    {
        var t = Tile(it, it.Slot, it.Cls, () => Do(() => Show(it, it.Slot)), _look == it, 58, 1, -1, gain > Game.Worth); t.ToolTipOpening += (_, _) => { if (t.Tag == null) { t.Tag = 1; t.ToolTip = CompareTip(it, h); } }; ToolTipService.SetInitialShowDelay(t, 120); ToolTipService.SetBetweenShowDelay(t, 0); ToolTipService.SetShowDuration(t, 60000); Draggable(t, it); _tiles[it] = t; AutomationProperties.SetName(t, "Beutel: " + Data.ItemName(it));
        void Wear() => Do(() => Wear_(h, it)); t.MouseRightButtonUp += (_, e) => { e.Handled = true; Wear(); }; t.MouseDoubleClick += (_, e) => { if (e.ChangedButton == MouseButton.Left) Dispatcher.BeginInvoke(Wear); }; return t;
    }
    void Wear_(HeroSave h, Item it) { if (!S.Bag.Contains(it)) return; G.Equip(h, it); Show(it, it.Slot); _note = $"{Data.Classes[h.Cls].Name} trägt jetzt {Data.ItemName(it)}."; }

    /// <summary>Alles, was dieser Held tragen kann, das Beste zuerst</summary>
    FrameworkElement HeroBag(HeroSave h)
    {
        var l = S.Bag.Where(i => Game.Fits(h, i)).Select(i => (i, g: Gain(h, i))).OrderByDescending(x => x.g).ToList(); var p = new StackPanel(); void Part(string t, IEnumerable<(Item i, double g)> q) { var w = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) }; foreach (var (i, g) in q) w.Children.Add(BagTile(h, i, g)); if (w.Children.Count == 0) return; p.Children.Add(T(t, 14, null, true)); p.Children.Add(w); }
        Part("Macht stärker", l.Where(x => x.g > Game.Worth)); Part(l.Any(x => x.g > Game.Worth) ? "Der Rest" : "Im Beutel, nichts davon ist besser", l.Where(x => x.g <= Game.Worth)); if (l.Count == 0) p.Children.Add(T("Im Beutel liegt gerade nichts, was hier passt.", 14, Dim));
        var tidy = Btn(_tidyUp ? "Fertig" : "Aufräumen", () => Do(() => { _tidyUp = !_tidyUp; _note = ""; }), _tidyUp); tidy.Padding = new Thickness(10, 1, 10, 2); AutomationProperties.SetName(tidy, "Aufräumen"); tidy.ToolTip = "Teile verschmelzen oder zerlegen"; var full = S.Bag.Count > S.BagSize * .9; var room = T($"{S.Bag.Count} von {S.BagSize} Plätzen belegt", 13, full ? Bad : Dim); room.VerticalAlignment = VerticalAlignment.Center;
        var foot = new DockPanel { Margin = new Thickness(0, 6, 4, 0) }; DockPanel.SetDock(tidy, Dock.Right); foot.Children.Add(tidy); foot.Children.Add(room); var d = new DockPanel(); DockPanel.SetDock(foot, Dock.Bottom); d.Children.Add(foot); if (_tidyUp) { var w = TidyActs(); var big = Btn("Großer Beutel  ›", () => { _filter = -1; _sel = null; ShowTab(1); }); big.Padding = new Thickness(10, 1, 10, 2); big.Margin = new Thickness(0, 0, 6, 6); AutomationProperties.SetName(big, "Großer Beutel"); big.ToolTip = "Alles auf einer Seite, auch Waffen für andere Helden"; w.Children.Add(big); DockPanel.SetDock(w, Dock.Bottom); d.Children.Add(w); } d.Children.Add(Scroll(p)); return d;
    }

    /// <summary>Ein angeklicktes Teil, ein leerer Platz oder eine Fassung füllt das ganze Pergament</summary>
    FrameworkElement? HeroCard(HeroSave h)
    {
        if (_for != h.Cls) { Shut(); _for = h.Cls; } if (_look is { } gone && !S.Bag.Contains(gone) && !h.Gear.Contains(gone)) _look = null; if (_look == null && _slot >= 0 && h.Gear[_slot] is { } on) _look = on;
        if (_seat is { Gear: < 0 } own) return Card(h, $"Fassung {own.At + 1}", T("Steine beim Helden wirken doppelt so stark wie in Ausrüstung.", 13, Dim), Stones(own)); if (_slot < 0) return null; var slot = (Slot)_slot;
        if (_look == null) return Card(h, $"{slot}: noch leer", null, Fitting(h, slot, null)); var i = _look; return S.Bag.Contains(i) ? NewCard(h, i) : WornCard(h, i);
    }
    FrameworkElement Card(HeroSave h, string title, FrameworkElement? sub, params FrameworkElement[] body)
    {
        var back = Btn("‹  Beutel", () => Do(() => { if (_deep) _deep = false; else if (_seat is { Gear: >= 0 }) _seat = null; else Shut(); _sub = 6; })); if (_deep || _seat is { Gear: >= 0 }) back.Content = "‹  Zurück"; back.VerticalAlignment = VerticalAlignment.Top; back.Margin = new Thickness(10, 0, 0, 0); AutomationProperties.SetName(back, "Karte schließen");
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(back, Dock.Right); head.Children.Add(back); var name = T(title, 20, null, true); head.Children.Add(sub != null ? V(name, sub) : name); var d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head);
        if (_note.Length > 0) { var n = T(_note, 13, Good, true, 6); DockPanel.SetDock(n, Dock.Bottom); d.Children.Add(n); } d.Children.Add(Scroll(V(body))); return d;
    }
    Border Framed(Item? x, Slot s, int cls, double z) { uint c = x != null ? Data.RarityColor[x.Rarity] : 0xFF8A7464; return new Border { Child = x != null ? ItemPic(x, z > 90 ? 4 : 3) : Pic(Sprites.Icon(s == Slot.Waffe ? cls : 8 + (int)s, 3), 3, .25), Width = z, Height = z, Background = B(Sprites.Mix(Ui.Ink, c, .3)), BorderBrush = B(c), BorderThickness = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, ToolTip = x != null ? Tip(x) : null }; }
    TextBlock Kind_(Item i) => T($"{Data.Rarities[i.Rarity]} · Stufe {i.Level}" + (i.Fine > 0 ? $" · Güte +{i.Fine} %" : "") + (i.Locked ? " · gesperrt" : ""), 13, B(Ui.Lit(Data.RarityColor[i.Rarity])), true);
    Button Act(string n, string tip, Action a, uint col, string ic, bool en = true) { var b = Look(Btn(n, () => Do(a), false, en), col, ic); b.Padding = new Thickness(7, 4, 8, 6); b.ToolTip = tip; ToolTipService.SetShowOnDisabled(b, true); b.Margin = new Thickness(0, 0, 5, 6); AutomationProperties.SetName(b, n); return b; }
    Button LockBtn(Item i) => Act(i.Locked ? "Entsperren" : "Sperren", "Gesperrte Teile werden nie ersetzt, zerlegt oder verschmolzen", () => i.Locked = !i.Locked, i.Locked ? Gold : Blue, i.Locked ? IcOpen : IcLock);
    static IEnumerable<FrameworkElement> Perks(HeroSave h, Item i)
    {
        if (i.Power >= 0) yield return T($"{Data.Powers[i.Power].Name}: {Data.Powers[i.Power].Desc}", 13, Shine, true, 6); if (i.Set >= 0) { var t = T($"Set {Data.Sets[i.Set].Name}, {h.Gear.Count(g => g?.Set == i.Set)} getragen", 13, Good, true, 4); t.ToolTip = SetText(Data.Sets[i.Set], 0); yield return t; }
    }

    /// <summary>Ein Teil aus dem Beutel gegen das angelegte</summary>
    FrameworkElement NewCard(HeroSave h, Item i)
    {
        var worn = h.Gear[(int)i.Slot]; double gain = Gain(h, i); FrameworkElement Side(string n, Item? x) => V(Center(T(n, 13, Dim)), Framed(x, i.Slot, h.Cls, 84)); var g = V(Center(T(gain > Game.Worth ? $"+{Num(gain * 100)} %" : gain < -Game.Worth ? $"−{Num(-gain * 100)} %" : "gleich", 28, gain > Game.Worth ? Good : gain < -Game.Worth ? Bad : Dim, true)), Center(T("Kampfkraft", 13, Dim))); g.VerticalAlignment = VerticalAlignment.Center;
        var go = Btn("Anlegen", () => Do(() => Wear_(h, i)), true); go.Tag = Bmp(Sprites.Small(IcUp, 0xFF3A2A10), 2); go.Height = 46; go.FontSize = 26; go.Margin = new Thickness(0, 12, 0, 10); AutomationProperties.SetName(go, "Anlegen");
        var w = new WrapPanel(); w.Children.Add(Act($"Zerlegen (+{Fmt.N(i.Dust)} Staub)", "Zerstört das Teil", () => { Smash([i]); Shut(); }, Red, IcSmash, !i.Locked)); w.Children.Add(LockBtn(i)); var p = new StackPanel(); foreach (var e in Perks(h, i)) p.Children.Add(e);
        return Card(h, Data.ItemName(i), Kind_(i), Cols(6, (Star(), Side("Angelegt", worn)), (Px(150), g), (Star(), Side("Neu", i))), Table(worn, i), p, go, w);
    }

    /// <summary>Ein angelegtes Teil: Werte, Fassungen und was sonst noch hierher passt</summary>
    FrameworkElement WornCard(HeroSave h, Item i)
    {
        var slot = i.Slot; if (_seat is { } q) return Card(h, Data.ItemName(i), T($"Fassung {q.At + 1}", 13, Dim), Stones(q));
        if (_deep) { var dice = new StackPanel(); Dice(dice, i, Txt); return Card(h, Data.ItemName(i), Kind_(i), dice); }
        var st = new UniformGrid { Columns = 2 }; void St(string n, string v) { var r = (FrameworkElement)Row(n, v); r.Margin = new Thickness(0, 2, 18, 0); st.Children.Add(r); } if (i.Atk > 0) St("Angriff", "+" + Fmt.N(i.Atk)); if (i.Hp > 0) St("Leben", "+" + Fmt.N(i.Hp)); if (i.Def > 0) St("Rüstung", "+" + Fmt.N(i.Def)); foreach (var a in i.Affixes) St(Data.Stats[(int)a.Stat].Name, $"+{Num(a.Value)} %");
        var right = V(Kind_(i), st); foreach (var e in Perks(h, i)) right.Children.Add(e); var body = new List<FrameworkElement> { Cols(14, (Px(104), Framed(i, slot, h.Cls, 104)), (Star(), right)) };
        int n = Data.Sockets(i.Rarity); if (n > 0 && Data.Open(S, "Edelsteine")) { var row = H(); for (int k = 0; k < n; k++) { var s = new Seat(h.Cls, (int)slot, k); int gem = G.GemAt(s); var b = Btn(gem > 0 ? H(Pic(Sprites.GemIcon(Jewel.Kind(gem)), 2), Pad(T(Jewel.Tell(gem, Jewel.PlaceOf(slot)), 13, Txt), 8, n > 2 ? 100 : 158)) : T("Stein einsetzen", 13, Dim), () => Do(() => { _seat = s; _note = ""; })); b.Padding = new Thickness(8, 4, 8, 5); b.Margin = new Thickness(0, 0, 7, 0); b.ToolTip = gem > 0 ? Jewel.Title(gem) + ", klick zum Tauschen" : null; AutomationProperties.SetName(b, $"Fassung {k + 1}"); row.Children.Add(b); } row.Margin = new Thickness(0, 12, 0, 0); body.Add(row); }
        var w = new WrapPanel { Margin = new Thickness(0, 12, 0, 2) }; if (Data.Open(S, "Würfel")) w.Children.Add(Act("Aufwerten", "Seltener machen oder Zusatzwerte neu auslosen, kostet Staub", () => _deep = true, Violet, IcDie)); if (Data.Open(S, "Schmiede")) { var f = Act("Schmiede", "Auf deine Stufe auffrischen oder ein neues Teil schmieden", () => { }, 0xFF8A5A2C, IcUp); f.Click += (_, _) => { _fSlot = (int)slot; ShowTab(12); }; w.Children.Add(f); }
        w.Children.Add(LockBtn(i)); w.Children.Add(Act("Ablegen", "Zurück in den Beutel", () => { G.Unequip(h, slot); _look = null; }, Blue, IcDown)); body.Add(w); body.Add(Fitting(h, slot, i)); return Card(h, Data.ItemName(i), null, body.ToArray());
    }
    FrameworkElement Fitting(HeroSave h, Slot slot, Item? worn)
    {
        var l = S.Bag.Where(x => x.Slot == slot && Game.Fits(h, x)).Select(x => (x, g: Gain(h, x))).OrderByDescending(x => x.g).ToList(); if (l.Count == 0) return T(worn == null ? "Im Beutel liegt gerade nichts dafür." : "Sonst liegt dafür nichts im Beutel.", 13, Dim, false, 4);
        var w = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) }; foreach (var (x, g) in l) w.Children.Add(BagTile(h, x, g)); return V(T(worn == null ? "Das passt hierher" : l[0].g > Game.Worth ? "Im Beutel liegt Besseres" : "Im Beutel, nichts davon ist besser", 14, null, true, 4), w);
    }

    /// <summary>Steine, die in diese Fassung passen, mit dem, was sie hier bringen</summary>
    FrameworkElement Stones(Seat q)
    {
        var p = new StackPanel(); int now = G.GemAt(q); var at = q.Gear < 0 ? Nook.Hero : Jewel.PlaceOf((Slot)q.Gear); FrameworkElement Face(int k, int n) { var t = V(T(Jewel.Title(k) + (n > 1 ? $"  ×{n}" : ""), 15, Txt, true), T(Jewel.Tell(k, at), 13, Txt)); t.Margin = new Thickness(10, 0, 0, 0); t.MaxWidth = 182; return H(Pic(Sprites.GemIcon(Jewel.Kind(k)), 2), t); }
        if (now > 0) { var off = Act("Herausnehmen", "Kostet nichts", () => G.PullGem(q), Blue, IcDown); off.VerticalAlignment = VerticalAlignment.Center; var d = new DockPanel(); DockPanel.SetDock(off, Dock.Right); d.Children.Add(off); d.Children.Add(Face(now, 1)); p.Children.Add(new Border { Child = d, Background = B(Ui.Row), Padding = new Thickness(10, 7, 4, 7), Margin = new Thickness(0, 0, 0, 10) }); }
        var l = S.Gems.Where(x => x.Value > 0 && x.Key != now && G.Allowed(q, x.Key)).OrderByDescending(x => Jewel.Level(x.Key)).ThenBy(x => x.Key).ToList(); p.Children.Add(T(l.Count == 0 ? "Im Vorrat liegt gerade kein passender Stein." : now > 0 ? "Tauschen gegen" : "Einsetzen", 14, l.Count == 0 ? Dim : null, true)); var g = new UniformGrid { Columns = 2, Margin = new Thickness(0, 5, 0, 0) };
        foreach (var (k, n) in l) { int key = k; var b = Btn(Face(k, n), () => Do(() => G.PutGem(q, key))); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(8, 4, 6, 5); b.Margin = new Thickness(0, 0, 6, 6); AutomationProperties.SetName(b, "Stein: " + Jewel.Title(k)); g.Children.Add(b); } p.Children.Add(g);
        var more = Btn("Alle Steine ansehen und schleifen  ›", () => { _gemHero = q.Cls; _gem = 0; _gemAt = null; ShowTab(18); }); more.HorizontalAlignment = HorizontalAlignment.Left; more.Padding = new Thickness(10, 2, 10, 3); more.Margin = new Thickness(0, 6, 0, 0); p.Children.Add(more); return p;
    }
    static FrameworkElement Amid(FrameworkElement e) { e.VerticalAlignment = VerticalAlignment.Center; return Center2(e); }
    /// <summary>Die vier Fassungen des Helden selbst, links oben</summary>
    void HeroSockets(HeroSave h)
    {
        for (int i = 0; i < 4; i++)
        {
            int q = h.Gems[i]; bool op = i < h.GemSlots; var s = new Seat(h.Cls, -1, i); var b = new Button { Content = q > 0 ? Pic(Sprites.GemIcon(Jewel.Kind(q)), 2) : op ? Amid(T("+", 20, Dim, true)) : Pic(Sprites.Small(IcLock, 0xFF8A7A84), 2), Style = (Style)Resources["slot"], Width = 62, Height = 62, Opacity = op ? 1 : .55, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
            Skin(b, Scene.Socket(q > 0 ? Jewel.Color(Jewel.Kind(q)) : 0xFF6A5A62, _seat == s)); b.ToolTip = q > 0 ? $"{Jewel.Title(q)}: {Jewel.Tell(q, Nook.Hero)}" : op ? "Hier passt ein Edelstein hinein" : $"Öffnet sich mit Level {Data.GemSlots[i]}"; AutomationProperties.SetName(b, $"Heldenfassung {i + 1}"); if (op) b.Click += (_, _) => Do(() => { Shut(); _seat = s; _note = ""; _sub = 6; }); Place(_field, b, 24 + i * 68, 82);
        }
    }
}
