using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Leistenhelden;

/// <summary>Teile mit der Maus ziehen: Beutel → Platz oder Held, Platz → Beutel oder anderer Held</summary>
sealed partial class Panel
{
    /// <summary>Ziel zum Ablegen. Take nimmt das Teil an, Lit wird beim Drüberfahren hervorgehoben</summary>
    sealed record Spot(FrameworkElement Area, Func<Item, bool> Fits, Action<Item> Take, Func<Item, Border?> Lit);
    readonly System.Windows.Controls.Canvas _over = new() { IsHitTestVisible = false }; readonly List<Spot> _spots = new();
    Item? _drag; Border? _lit; Brush? _litOld; FrameworkElement? _ghost;
    void Draggable(Button tile, Item it)
    {
        Point from = default; bool down = false;
        tile.PreviewMouseLeftButtonDown += (_, e) => { from = e.GetPosition(_over); down = true; };
        tile.PreviewMouseMove += (_, e) =>
        {
            if (!down || e.LeftButton != MouseButtonState.Pressed) { down = false; return; } var p = e.GetPosition(_over);
            if (_drag == null) { if ((p - from).Length < 6) return; ToolTipService.SetIsEnabled(tile, false); tile.CaptureMouse(); tile.Opacity = .35; Grab(it); } MoveTo(p);
        };
        tile.PreviewMouseLeftButtonUp += (_, e) => { down = false; if (_drag == null) return; e.Handled = true; MoveTo(e.GetPosition(_over)); Release(); };
        tile.LostMouseCapture += (_, _) => { down = false; if (_drag != null) { EndDrag(); Dispatcher.BeginInvoke(Refresh); } };
    }
    public void Grab(Item it)
    {
        _drag = it; uint c = Data.RarityColor[it.Rarity]; _ghost = new Border { Child = ItemPic(it, 3), Width = 80, Height = 80, Opacity = .92, Background = new RadialGradientBrush(C(0xC0000000 | c & 0xFFFFFF), C(0x20000000 | c & 0xFFFFFF)), BorderBrush = B(c), BorderThickness = new Thickness(2) }; _over.Children.Add(_ghost);
    }
    Spot? Under(Point p) => _drag is not { } it ? null : _spots.FirstOrDefault(s => s.Area.IsDescendantOf(_over.Parent as Visual ?? _over) && new Rect(s.Area.TranslatePoint(new Point(), _over), s.Area.RenderSize).Contains(p) && s.Fits(it));
    public void MoveTo(Point p)
    {
        if (_drag == null || _ghost == null) return; System.Windows.Controls.Canvas.SetLeft(_ghost, p.X - 40); System.Windows.Controls.Canvas.SetTop(_ghost, p.Y - 40);
        var lit = Under(p)?.Lit(_drag); if (lit == _lit) return; if (_lit != null) _lit.Background = _litOld; _lit = lit; if (lit != null) { _litOld = lit.Background; lit.Background = B(Sprites.Mix(Ui.Card, Ui.Accent, .5)); }
    }
    public void Release(Point? at = null)
    {
        if (_drag is not { } it || _ghost == null) return; var p = at ?? new Point(System.Windows.Controls.Canvas.GetLeft(_ghost) + 40, System.Windows.Controls.Canvas.GetTop(_ghost) + 40); var s = Under(p); EndDrag();
        Do(() => { if (s != null) s.Take(it); else if (!S.Bag.Contains(it)) return; else if (it.Slot == Slot.Waffe && !Game.Fits(S.Heroes[_hero], it)) _note = $"Diese Waffe kann nur {Data.Classes[it.Cls].Name} tragen."; });
    }
    void EndDrag() { _drag = null; if (_lit != null) _lit.Background = _litOld; _lit = null; _ghost = null; _over.Children.Clear(); }
    /// <summary>Teil einem Helden geben, auch wenn es gerade ein anderer trägt</summary>
    void Give(HeroSave to, Item it)
    {
        if (!Game.Fits(to, it) || to.Gear[(int)it.Slot] == it) return; if (S.Heroes.FirstOrDefault(h => h.Gear.Contains(it)) is { } from) G.Unequip(from, it.Slot);
        G.Equip(to, it); _sel = it; _note = $"{Data.Classes[to.Cls].Name} trägt jetzt {Data.ItemName(it)}.";
    }
}
