using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Leistenhelden;

sealed partial class Renderer
{
    readonly Game G; public bool HudHover, PanelOpen; public Drop? HoverChest; public bool HoverEvent; public Unit? HoverHero;
    /// <summary>Liegt hinter der Kulisse ein Fenster? Dann verblasst sie, damit dessen Text lesbar bleibt.</summary>
    public bool Behind, Clear; double _veil = 1;
    uint[]? _hud; string _hudKey = ""; uint[]? _toast; int _tw, _th; readonly Queue<(string, uint)> _toasts = new(); double _toastT;
    public Renderer(Game g) { G = g; g.Toast += (m, c) => { if (_toasts.Count < 6) _toasts.Enqueue((m, c)); }; g.Heralded += h => { if (_heralds.Count < 8) _heralds.Enqueue(h); }; }
    public void Tick(double dt)
    {
        if (_herald != null && (_heraldT += dt) > HeraldTime) _herald = null; if (_herald == null && G.Entrance == null && _heralds.Count > 0) { _herald = _heralds.Dequeue(); _heraldT = 0; if (G.T.Stage != null) { Notify(_herald.Title, _herald.Color); _herald = null; } }
        if ((_toastT -= dt) > 0) return;
        if (_toasts.Count > 0) { var (m, c) = _toasts.Dequeue(); _toast = MakeToast(m, c); _toastT = _toasts.Count > 2 ? 2 : 3.6; } else _toast = null;
    }
    public void Notify(string m, uint c) => _toasts.Enqueue((m, c));
    readonly Landscape _land = new();

    public void Draw(Canvas c)
    { Sprite.Spent = 0;
        if (G.T.Stage != null) { DrawSmall(c); return; } var t = G.T; int s = t.Scale; _veil = Math.Clamp(Math.Round(_veil + (Behind ? -.1 : .1), 1), .2, 1); World(c, _land, _veil); if (Clear) c.Thin(t.Edge, .3); Hud(c, t);
        int PX(double x) => (int)Math.Round(x * s); int PY(double y) => t.GroundY - (int)Math.Round(y * s);
        if (G.Entrance is { } boss) BossName(c, boss, t, s, PX(boss.X), PY(t.At(boss.X))); UltName(c, t, s); Proclaim(c, t, s); if (_fell.Count > 12) _fell.Clear();
        if (_toast != null) { int x = Math.Clamp(t.HudX + t.HudW / 2 - _tw / 2, 6, Math.Max(6, t.Width - _tw - 6)); c.Bitmap(_toast, _tw, _th, x, Math.Max(2, t.HudY - _th - 20 * s)); }
    }
    /// <summary>Alles, was in der Welt steht, ohne Pille und Meldungen</summary>
    void World(Canvas c, Landscape ground, double veil)
    {
        c.LightLevel = G.S.Set.FullFx ? 1 : .3; var t = G.T; int land = G.S.Set.Decor ? G.S.Set.Landscape : 0; ground.Load(c, t, G.Act, G.Run?.Def_, land, veil, G.Scroll); int s = t.Scale;
        int PX(double x) => (int)Math.Round(x * s); int PY(double y) => t.GroundY - (int)Math.Round(y * s);
        double ll = c.LightLevel; c.LightLevel *= .3 + .7 * veil; Landscape.Lights(c, t, G.Act, G.Run?.Def_, land, G.Time, G.Scroll); c.LightLevel = ll; if (G.Feast is { } feast && G.S.Set.Feasts && G.Run == null) Festive.Draw(c, t, feast, G.Now, G.Time, .25 + .75 * veil, G.S.Set.FullFx, G.Scroll); if (G.Run != null) Rooms(c, t, s);
        if (G.ExitOpen > 0 && G.Exit < t.W + 30) Portal(c, PX(G.Exit), PY(t.At(G.Exit) + 18), s, G.ExitOpen);
        if (G.EntryOpen > 0) Portal(c, PX(G.Entry), PY(t.At(G.Entry) + 18), s, G.EntryOpen);

        bool icons = G.S.Set.Icons; _rows.Clear(); if (G.Event is { } ev) Wayside(c, ev, PX(ev.X), PY(t.At(ev.X)), s);
        foreach (var d in G.Drops)
        {
            int x = PX(d.X), y = PY(d.Y);
            if (d.Chest)
            {
                var sp = Sprites.Misc("chest"); double p = .5 + .5 * Math.Sin(G.Time * 5); c.Glow(x, y - 4 * s, 13, 10, s, 0xFFFFC040, .22 + .16 * p);
                c.Sprite(sp, x - sp.W * s / 2, y - (sp.H - 1) * s - (HoverChest == d ? s : 0), s, flash: HoverChest == d ? .35 : d.Life < 5 ? .25 * p : 0);
            }
            else if (d.Mat >= 0) { var sp = Smithy.Pic(d.Mat); double a = Math.Min(1, d.Life * 3); c.Glow(x, y - 4 * s, 8, 7, s, Smithy.All[d.Mat].Color, .3 * a); c.Sprite(sp, x - sp.W * s / 2, y - sp.H * s, s, alpha: a); }
            else
            {
                uint rc = Data.RarityColor[d.Item!.Rarity]; int hh = (10 + d.Item.Rarity * 4) * s; for (int i = 0; i < 6; i++) c.Light(x - s, y - hh * (i + 1) / 6, 2 * s, hh / 6, rc, .8 * (1 - i / 6.0)); c.Glow(x, y - 5 * s, 9 + d.Item.Rarity, 8, s, rc, .25 + .08 * Math.Sin(G.Time * 6) + d.Item.Rarity * .03);
                var sp = Sprites.Icon(d.Item, d.Item.Rarity >= 2 && (int)(G.Time * 7) % 18 is < 8 and var gl ? gl : 0); int k = Math.Max(1, s - 1); c.Sprite(sp, x - sp.W * k / 2, y - sp.H * k, k); if (d.Item.Rarity >= 2) c.Sprite(Sprites.Twinkle(d.Item.Rarity, 1, (int)(G.Time * 9) % 16), x - sp.W * k / 2, y - sp.H * k, k);
            }
        }
        if (G.Entrance is { } big) Loom(c, big, t, s, PX(big.X), PY(t.At(big.X)));
        foreach (var m in G.Mobs)
        {
            if (m == G.Entrance) { Arrive(c, m, PX(m.X), PY(m.Y), s, m.Giant ? s + s / 2 : s); continue; }
            var d = m.Mob!; string id = d.Sprite; bool fine = G.S.Set.Smooth; double sa = m.SwingAt; int hitF = m.Casting != null ? 8 : m.Swing <= 0 ? -1 : fine ? sa switch { < .16 => Fluent.Code(8, sa / .16), < .4 => Fluent.Code(9, (sa - .16) / .24), < .75 => 10, _ => Fluent.Code(11, (sa - .75) / .25) } : 8 + (sa switch { < .16 => 0, < .4 => 1, < .75 => 2, _ => 3 }), own = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(m) & 7; bool go = m.Moving || m.Walk > 0;
            var sp = m.Boss ? Sprites.Boss(id, d.Hue, d.Sat, d.Light, hitF >= 0 ? hitF : Fluent.Loop(G.Time * (m.Raging ? 11 : 7), 8, fine)) : Sprites.Mob(id, d.Hue, d.Sat, d.Light, hitF >= 0 ? hitF : m.Stun > 0 ? 0 : (go ? 12 : 0) + Fluent.Loop(Puppet.Foe(id) ? go ? (20000 - m.X) * Life.Rate(id == "imp" ? 5 : 0) : G.Time * Life.Tense + own : G.Time * (go ? 11 : 7) + own, 8, fine, go ? 4 : 2));
            double bob = m.Boss ? 0 : Mobs.Flies(id) ? 2.5 + Math.Sin(G.Time * 4 + own) * 1.5 : go && !Puppet.Foe(id) ? Math.Abs(Math.Sin(m.Walk)) : 0;
            double lunge = m.Lunge, rise = Math.Min(1, m.Spawn / .55); int surf = PY(m.Y);
            var tgt = G.Heroes.FirstOrDefault(h => h.Alive); bool flip = tgt != null && tgt.X > m.X || m.Goblin; if (m.Goblin && HoverEvent) c.Glow(PX(m.X), surf - 12 * s, 18, 16, s, 0xFFFFE27A, .5);
            int ms = m.Giant ? s + s / 2 : s; if (m.Giant) { double gp = .5 + .5 * Math.Sin(G.Time * 3); c.Glow(PX(m.X), surf - 30 * s, 62, 48, s, G.Run?.World?.Color ?? 0xFFFF6040, .2 + .1 * gp); if (m.Spawn > 0) for (int i = 0; i < 5; i++) c.Light(PX(m.X) - 40 * s, surf - i * 9 * s, 80 * s, 4 * s, 0xFFFFFFFF, .14); }
            int x = PX(m.X - (flip ? -lunge : lunge)) - sp.W * ms / 2, y = surf - (sp.H - 1) * ms - (int)(bob * s) + (int)(rise * sp.H * ms);
            if (m.Spawn > 0) { c.Rect(PX(m.X) - 8 * s, surf - s, 16 * s, s, 0xFFB57BF5, .8); c.Rect(PX(m.X) - 6 * s, surf - 2 * s, 12 * s, s, 0xFFE0C0FF, .5); }
            if (m.Dying > 0) { if (m.Fell > 0) Perish(c, m, sp, x, y, PX(m.X), surf, ms, flip, 1 - m.Dying / m.Fell, own); else Dust(c, sp, x, y, ms, flip, Math.Clamp(1 - m.Dying / .5, 0, 1), 0xFFB090E0); continue; }
            Shadow(c, PX(m.X), PY(t.At(m.X)), m.Giant ? 36 : m.Boss ? 22 : 10, s, bob);
            if (m.Boss) c.Glow(PX(m.X), y + sp.H * s / 2, 26, 22, s, 0xFFFF3A48, .16 + .05 * Math.Sin(G.Time * 4)); else if (m.Elite) c.Glow(PX(m.X), y + sp.H * s * 2 / 3, 17, 15, s, m.Affix >= 0 ? Unit.AffixColors[m.Affix] : 0xFFFFC850, .3 + .1 * Math.Sin(G.Time * 6)); else if (d.Sprite == "flame") c.Glow(PX(m.X), y + sp.H * s * 2 / 3, 16, 15, s, Sprites.Ramp(d.Hue, d.Sat, d.Light)[1], .25 + .06 * Math.Sin(G.Time * 11 + m.X));
            c.Sprite(sp, x, y, ms, flip, m.Dying > 0 ? m.Dying / .35 : 1, m.Dying > 0 ? .7 : m.Flash * (m.Boss ? .2 : .32), false, m.Spawn > 0 ? surf : int.MaxValue);
            if (m.Alive && m.Spawn <= 0) foreach (var (ex, ey, ec) in sp.Eyes) { int gx = x + (int)((flip ? sp.W - ex : ex) * ms), gy = y + (int)(ey * ms); c.Glow(gx, gy, 5, 4, ms, ec, .42 + .14 * Math.Sin(G.Time * 5 + own)); }
            if (m.Shield > 0) Bubble(c, PX(m.X), y + sp.H * s * 6 / 10, 30, 25, s, BossMoves.Of(d.Sprite).First(v => v.Kind == Move.Shield).Color, m.Shield / m.ShieldMax);
            y += sp.Top * ms; if (m.Giant && m.Alive && m.Spawn <= 0) GiantBar(c, m, PX(m.X), Math.Max(12 * s, y - 5 * s), s); 
            if (m.Alive && m.Spawn <= 0 && !m.Giant && (m.Hp < m.MaxHp || m.Boss || m.Elite)) Bar(c, PX(m.X), y - 3 * s, m.Boss ? 34 : 12, s, m.Hp / m.MaxHp, m.Boss ? 0xFFE8505B : m.Elite ? 0xFFFFD75E : 0xFFE04A55);
            if (m.Boss && !m.Giant && m.Alive && m.Shield > 0) c.Rect(PX(m.X) - 17 * s, y - 3 * s, (int)(34 * s * m.Shield / m.ShieldMax), s, 0xFFB8F0FF);
            if (icons)
            {
                Status.Of(m, _cond); bool bar = m.Hp < m.MaxHp || m.Boss || m.Elite;
                if (m.Giant) { int gw = 104 * s; Conds(c, Math.Clamp(PX(m.X) - gw / 2, 4 * s, Math.Max(4 * s, t.Width - gw - 4 * s)), Math.Max(12 * s, y - 5 * s) + 6 * s, s, 9, -1); }
                else if (m.Casting != null) Conds(c, PX(m.X) + 20 * s, y - 6 * s, s, 6, -1); else Conds(c, PX(m.X), y - (bar ? 11 : 7) * s, s, m.Boss ? 6 : 3, 0);
            }
            if (m.Casting is { } mv && m.Alive) Cast(c, m, mv, PX(m.X), Math.Max(12 * s, y - 5 * s) + (m.Giant ? 13 : -3) * s, s, PX, PY);
        }
        foreach (var m in G.Mobs) if (m.Mark > 0 && m.Alive) { int mx = PX(m.X), my = PY(m.Y) + 3 * s; for (int k = 0; k < 3; k++) { c.Rect(mx - (10 - k) * s, my - k * s - 4 * s, s, s, 0xFFFF6070, .9); c.Rect(mx + (9 - k) * s, my - k * s - 4 * s, s, s, 0xFFFF6070, .9); } c.Rect(mx - 8 * s, my - s, 16 * s, s, 0xFFFF6070, .7); }
        foreach (var z in G.Zones) Effects.Ground(c, z, t, v => PX((float)v), v => PY((float)v), s, G.Time);
        if (G.Pet is { Ghost: false } pet)
        {
            var d = Data.Pets[pet.Cls]; var sp = Sprites.Mob(d.Sprite, d.Hue, d.Sat, d.Light, (pet.Walk > 0 ? 12 : 0) + Fluent.Loop(G.Time * (pet.Walk > 0 ? 11 : 6), 8, G.S.Set.Smooth, pet.Walk > 0 ? 4 : 2)); double hop = pet.Walk > 0 ? Math.Abs(Math.Sin(pet.Walk)) : 0;
            int ps = Math.Max(1, (int)Math.Round(s * .62)); c.Sprite(sp, PX(pet.X) - sp.W * ps / 2, PY(pet.Y + hop) - (sp.H - 1) * ps, ps);   // Tiere eine Stufe feiner, damit sie klar kleiner als die Helden sind
        }
        foreach (var e in G.Vfxs) if (e.Kind == Vfx.Explosion) Effects.Draw(c, e, t, PX(e.X), PY(e.Y), s);   // hinter den Helden, sonst verschwinden sie im Feuerball
        for (int i = G.Heroes.Count - 1; i >= 0; i--)
        {
            var h = G.Heroes[i]; if (h.Ghost) continue; bool dead = !h.Alive; if (dead) { Fallen(c, h, PX(h.X), PY(h.Y), s); continue; } if (_fell.Remove(h)) _rose[h] = G.Time; if (_rose.TryGetValue(h, out double ro)) Risen(c, h, PX(h.X), PY(h.Y), s, G.Time - ro);
            double idle = G.Time + i * 1.3; bool joy = G.Phase == Phase.Walk && G.Encounter > 0 && G.PhaseT < Life.CheerTime + i * .08; int fr = h.Vy > 5 ? 9 : h.Walk > 0 ? (h.Fly && !joy ? Life.Fly : h.Fast ? joy ? Life.RunCheer : Life.Run : joy ? Life.Cheer : 8) + Fluent.Loop(h.Walk, 8, G.S.Set.Smooth, joy ? 2 : 4) : h.Stun > 0 ? 0 : Wince(h) is >= 0 and var ow ? Life.At(Life.Flinch, 4, ow, G.S.Set.Smooth) : G.Phase == Phase.Fight ? Fluent.Loop(idle * Life.Tense, 8, G.S.Set.Smooth, 2) : Life.Idle(G.Time, h.Cls, G.S.Set.Smooth, i); bool flip = G.Phase == Phase.Dead && G.TooSlow || G.Phase == Phase.Fight && G.Mobs.FirstOrDefault(m => m.Alive) is { } nm && nm.X < h.X - 4 || G.Event is { Kind: Road.Camp, Used: false } fire && h.Walk == 0 && h.X > fire.X; int fwd = flip ? -1 : 1; var play = Playing(h, fwd); if (play is { } pl) { fr = pl.Frame; if (pl.Turn) flip = !flip; }
            var gear = h.Save!.Gear[0]; uint aura = gear is { Rarity: >= 3 } ? Data.RarityColor[gear.Rarity] : 0; var sp = Wear.Hero(h.Cls, fr, h.Save.Look, Kit.Of(G.S, h.Save));
            int dir = flip ? -1 : 1; double lunge = (play?.Dx ?? 0) * fwd * dir, rise = play?.Dy ?? 0;
            int hs = h.Big > 0 ? s + s / 2 : s, x = PX(h.X + dir * lunge) - sp.W * hs / 2, y = PY(h.Y + rise) - (sp.H - 1) * hs; double a = h.Spawn > 0 ? Math.Max(0, 1 - h.Spawn * 2) : play?.Alpha ?? 1; a *= G.Passing(h.X); if (h.Act == 3 && h.Save.Path > 0) Spotlight(c, h, s);
            if (!dead) { Shadow(c, PX(h.X + dir * lunge), PY(t.At(h.X)), 9, s, h.Y + rise - t.At(h.X)); if (aura != 0) c.Glow(PX(h.X + dir * (lunge + 15)), y + 26 * s, 12, 11, s, aura, .16 + .06 * Math.Sin(G.Time * 5 + i)); }
            if (h.Veil > 0) a *= .45; double full = h.Save.Path > 0 ? G.Charge[h.Cls] / 100 : 0; if (HoverHero == h) c.Glow(PX(h.X), PY(h.Y) - 9 * s, 22, 22, s, 0xFFFFE27A, .9); else if (!dead && full >= 1) c.Glow(PX(h.X), PY(h.Y) - 9 * s, 15, 15, s, Ways.Of(h.Cls, h.Save.Path).Color, .3 + .15 * Math.Sin(G.Time * 9));
            if (play is { Echo: > 0 } ec && G.S.Set.FullFx) for (int k = ec.Echo; k > 0; k--) c.Sprite(sp, x - fwd * k * 7 * hs, y, hs, flip, .3 / k * a, .5);
            if (h.Cls == Life.Ghost && h.Fast && h.Walk > 0 && play == null && !dead) c.Glow(PX(h.X), PY(h.Y) - s, 11, 4, s, 0xFF7CFF6A, .45);   // schwebt auf Seelenlicht
            if (h.Fly && h.Walk > 0 && play == null && !dead && G.S.Set.FullFx)   // Nachbilder und Fahrtwind
            {
                c.Sprite(sp, x - dir * 7 * hs, y, hs, flip, .09 * a, .35);   // nur ein Hauch, sonst verschwimmen die Beine
                for (int k = 0; k < 4; k++) { double f = (G.Time * 2.6 + k * .37 + i * .21) % 1; int len = (int)((6 + k % 3 * 4) * (1 - f) * hs); if (len > 0) c.Light(PX(h.X) - dir * (int)((8 + f * 20) * hs) - (dir > 0 ? len : 0), PY(h.Y) - (4 + (k * 7 + i * 5) % 24) * hs, len, hs, 0xFFE8F4FF, .3 * (1 - f)); }
            }
            c.Sprite(sp, x, y, hs, flip, a, HoverHero == h ? .45 : h.Flash * .32); if (play is { } fl) Flourish(c, h, fl, x + sp.W * hs / 2, PY(h.Y + rise), hs, dir); if (!dead && h.Spawn <= 0 && gear is { Rarity: >= 2 }) Glint(c, gear.Rarity, x + sp.W * hs / 2 + dir * 10 * hs, y + 28 * hs, dir, hs, i); y += 9 * hs; if (!dead && h.Save.Path > 0 && G.Phase == Phase.Fight) { uint uc = Ways.Of(h.Cls, h.Save.Path).Color; int bx = PX(h.X) - 6 * s, by = PY(h.Y) + s; c.Rect(bx - s, by, 14 * s, s, 0xFF120E1A, .8); c.Rect(bx, by, (int)(12 * s * full), s, full >= 1 || G.Ready(h) && G.Time % .5 < .25 ? 0xFFFFFFFF : uc); } if (!dead && h.Stun > 0) Held(c, h, PX(h.X), PY(h.Y), s);
            if (!dead && h.Hp < h.MaxHp * .995) Bar(c, PX(h.X), y - 3 * s, 12, s, h.Hp / h.MaxHp, 0xFF6FCF6A);
            if (!dead && h.Ward > 0) { Bar(c, PX(h.X), y - 6 * s, 12, s, h.Ward / Math.Max(1, h.WardMax), 0xFF9CE8FF); c.Glow(PX(h.X), PY(h.Y) - 9 * s, 12, 13, s, 0xFF9CE8FF, .28 + .06 * Math.Sin(G.Time * 6)); }
            if (icons && !dead) { Status.Of(h, _cond); Conds(c, PX(h.X), y - (h.Ward > 0 ? 14 : h.Hp < h.MaxHp * .995 ? 11 : 7) * s, s, 2, 0); }
        }
        Warm(s); Countdown(c, t, s);
        if (icons && G.Phase != Phase.Dead && G.Heroes.Any(h => h.Alive && !h.Ghost))   // was für alle gilt, steht einmal über der Mitte der Gruppe
        {
            var up = G.Heroes.Where(h => h.Alive && !h.Ghost).ToList(); float mid = (up.Min(h => h.X) + up.Max(h => h.X)) / 2; Status.Team(G, _cond); int w = (_cond.Count * 8 + 1) * s, gx = Math.Clamp(PX(mid), w / 2, Math.Max(w / 2, t.Width - w / 2)), gy = PY(t.At(mid)) - 57 * s; foreach (var q in _rows) if (q.L < gx + w / 2 && q.R > gx - w / 2) gy = Math.Min(gy, q.Y - 10 * s); gy = Math.Max(s, gy);
            if (_cond.Count > 0) { c.Rect(gx - w / 2, gy - s, w, 9 * s, 0xFF120E1A, .7); c.Rect(gx - w / 2, gy + 8 * s, w, s, 0xFFC9973A, .9); Conds(c, gx, gy, s, 9, 0); }
        }
        foreach (var q in G.Shots)
            if (q.Arrow) { int dir = q.Target.X > q.X ? 1 : -1; c.Rect(PX(q.X) - 3 * s, PY(q.Y), 6 * s, s, 0xFFA0673C); c.Rect(PX(q.X) + dir * 3 * s, PY(q.Y), s, s, 0xFFF8F5EE); c.Light(PX(q.X) - dir * 9 * s - (dir < 0 ? 6 * s : 0), PY(q.Y), 8 * s, s, 0xFFFFF0C0, .35); }
            else { c.Glow(PX(q.X), PY(q.Y), 8, 8, s, q.Color, .5); c.Rect(PX(q.X) - 2 * s, PY(q.Y) - s, 4 * s, 3 * s, q.Color, .6); c.Rect(PX(q.X) - s, PY(q.Y) - s, 2 * s, 3 * s, 0xFFFFFFFF, .9); }
        foreach (var e in G.Vfxs) if (e.Kind != Vfx.Explosion && e.Life <= e.Max) Effects.Draw(c, e, t, PX(e.X), PY(e.Y), s);
        foreach (var p in G.Fx)
        {
            double a = Math.Min(1, p.Life / p.Max * 1.6); int x = PX(p.X), y = PY(p.Y);
            if (p.Coin) { int w = (int)(p.Life * 9) % 3 == 0 ? 1 : 2; c.Rect(x, y - 2 * s, w * s, 2 * s, 0xFFFFD75E); c.Rect(x, y - s, w * s, s, 0xFFD99A2B); c.Glow(x + s, y - s, 4, 4, s, 0xFFFFC040, .22); }
            else if (p.Lit) { double q = Math.Min(a, (p.Max - p.Life) * 2) * (.7 + .3 * Math.Sin(p.Life * 5)); c.Rect(x, y, s, s, p.Color, q); c.Glow(x, y, 4, 4, s, p.Color, .3 * q); }
            else c.Rect(x, y - s, s * p.Size, s * p.Size, p.Color, a);
        }
        foreach (var f in G.Texts) { int px = s == 1 ? 1 + (f.Size > 1 && f.Life > .9 ? 1 : 0) : Math.Max(2, s - 1) + (f.Size > 1 ? 1 : 0) + (f.Life > .9 ? 1 : 0); c.Text(f.Text, PX(f.X) - Canvas.TextW(f.Text, px) / 2, PY(f.Y), px, f.Color, Math.Min(1, f.Life * 2.5)); }
    }
    readonly Dictionary<Unit, (double Hp, double At)> _pain = new(); int _warm, _warmFor;
    /// <summary>Zeichnet Laufbilder und Kulissen schon vorab, höchstens ein neues Bild auf einmal. Sonst gleitet ein Held nach dem Start oder mit neuer Rüstung in starrer Haltung dahin.</summary>
    void Warm(int s)
    {
        bool fine = G.S.Set.Smooth; int part = fine ? 4 : 1, n = G.Heroes.Count * 16 * part; if (n == 0) return;
        var now = new HashCode(); now.Add((s, fine, G.S.Set.Landscape, G.Act, G.Run?.Def_.Theme ?? -1)); foreach (var h in G.Heroes) if (h.Save != null) now.Add((h.Cls, h.Save.Look, Kit.Of(G.S, h.Save))); int key = now.ToHashCode();
        if (key != _warmFor) { _warmFor = key; _warm = 0; } if (_warm >= n + 6) return;   // einmal genügt, sonst würde nach jedem Aufräumen alles neu gezeichnet
        for (int k = 0; k < 8 && Sprite.Spent < 1; k++)
        {
            if (_warm >= n + 6) return; int i = _warm++; long t0 = Stopwatch.GetTimestamp(); if (i >= n) { if (G.S.Set.Landscape == 2) { if (G.Run != null) Scenery.Get(true, G.Run.Def_.Theme, (i - n) % Scenery.Kinds); else Scenery.Get(false, G.Act, (i - n) % Scenery.Marks); } }
            else if (s <= 3 && G.Heroes[i % G.Heroes.Count] is { Save: { } sv } h) { int step = i / G.Heroes.Count, f = (step < 8 * part ? Life.Fly : Life.Run) + step / part % 8; Wear.Hero(h.Cls, fine ? Fluent.Code(f, step % part / (double)part) : f, sv.Look, Kit.Of(G.S, sv)).Box(s); }
            Sprite.Spent += Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        }
    }
    /// <summary>Zuckt der Held gerade vor einem kräftigen Treffer zurück? 0 bis 1, sonst -1</summary>
    double Wince(Unit h)
    {
        if (_pain.Count > 20) _pain.Clear(); if (!_pain.TryGetValue(h, out var p)) p = (h.Hp, -9); if (h.Hp < p.Hp - h.MaxHp * .05 && G.Time - p.At > 1.2) p.At = G.Time; p.Hp = h.Hp; _pain[h] = p; double u = (G.Time - p.At) / Life.FlinchTime; return u is >= 0 and < 1 ? u : -1;
    }
    /// <summary>Gute Waffen blitzen auch auf der Leiste: Sterne laufen über die Klinge, je seltener, desto öfter</summary>
    void Glint(Canvas c, int rarity, int x, int y, int dir, int s, int seed)
    {
        int n = rarity >= 6 ? 3 : rarity >= 4 ? 2 : 1; double every = rarity >= 4 ? 1.1 : rarity == 3 ? 1.6 : 2.4; uint col = Data.RarityColor[rarity];
        for (int k = 0; k < n; k++)
        {
            double t = G.Time / every + seed * .37 + k / (double)n, f = t % 1 * every / .5; if (f >= 1) continue; double u = Sculpt.Hash((int)t * 7 + k, seed + 3); int gx = x + (int)((2 + u * 12) * dir) * s, gy = y - (int)(1 + u * 11) * s, r = (int)Math.Round(Math.Sin(f * Math.PI) * 3); double a = Math.Sin(f * Math.PI);
            c.Glow(gx, gy, 5, 5, s, col, .5 * a); for (int q = 1; q <= r; q++) { uint z = q == 1 ? 0xFFFFFFFF : Sprites.Mix(col, 0xFFFFFFFF, .4); c.Rect(gx - q * s, gy, s, s, z, a); c.Rect(gx + q * s, gy, s, s, z, a); c.Rect(gx, gy - q * s, s, s, z, a); c.Rect(gx, gy + q * s, s, s, z, a); } c.Rect(gx, gy, s, s, 0xFFFFFFFF, a);
        }
    }
    /// <summary>Lagerfeuer: Steine, Holz und Flammen aus Pixeln</summary>
    void Fire(Canvas c, RoadEvent e, int x, int y, int s)
    {
        double a = Math.Clamp(e.Used ? 0 : e.Age * 2, 0, 1), f = .85 + .15 * Math.Sin(G.Time * 11) * Math.Sin(G.Time * 7.3); c.Glow(x, y - 7 * s, 46, 26, s, 0xFFFF9030, .22 * f * a); c.Glow(x, y - 5 * s, 16, 13, s, 0xFFFFC060, .28 * f * a);
        for (int i = -3; i <= 3; i++) c.Rect(x + (i * 3 - 1) * s, y - (Math.Abs(i) == 3 ? 2 : 1) * s, 2 * s, (Math.Abs(i) == 3 ? 2 : 1) * s, i % 2 == 0 ? 0xFF7A7488 : 0xFF565064); for (int i = -5; i <= 5; i++) { c.Rect(x + i * s, y - (3 + i / 3) * s, s, 2 * s, 0xFF6A4224); c.Rect(x + i * s, y - (3 - i / 3) * s, s, s, 0xFF8A5A30); }
        for (int i = -4; i <= 4; i++) { double n = Math.Sin(G.Time * 9 + i * 1.9) * .5 + Math.Sin(G.Time * 14.7 + i * 3.1) * .5; int h = (int)((16 - Math.Abs(i) * 3 + n * 3.4) * a); for (int k = 0; k < h; k++) { double q = (double)k / h + Math.Abs(i) * .12; c.Rect(x + i * s, y - (4 + k) * s, s, s, q < .28 ? 0xFFFFF2B0 : q < .55 ? 0xFFFFC040 : q < .82 ? 0xFFFF8A2A : 0xFFE0482A, .95); } }
    }
    /// <summary>Händler, Schrein oder Schmied am Wegrand</summary>
    void Wayside(Canvas c, RoadEvent e, int x, int y, int s)
    {
        if (e.Kind == Road.Camp) { Fire(c, e, x, y, s); return; } var sp = e.Kind == Road.Smith ? Sprites.Mob(e.Sprite, 0, .6, .5, Fluent.Loop(e.Age * 7, Mobs.SmithRound, G.S.Set.Smooth, 2)) : Sprites.Mob(e.Sprite, e.Kind == Road.Shrine ? 275 : 0, .6, .5, (int)(e.Age * 7) % 8 + (e.Kind == Road.Shrine && e.Used ? 12 : 0)); double a = Math.Min(1, e.Age * 3); bool can = e.Kind == Road.Merchant && G.S.Shop.Count > 0 || e.Kind == Road.Shrine && !e.Used, hot = HoverEvent && can;
        uint col = e.Kind switch { Road.Merchant => 0xFFFFD75E, Road.Shrine => 0xFFC070FF, _ => 0xFFFFA050 }; Shadow(c, x, y, 12, s, 0); c.Glow(x, y - 12 * s, 22, 18, s, col, (hot ? .5 : .2 + .06 * Math.Sin(e.Age * 4)) * a); c.Sprite(sp, x - sp.W * s / 2, y - (sp.H - 1) * s, s, false, a, hot ? .2 : 0);
        if (e.Age > 9 && !hot) return; int k = s == 1 ? 1 : Math.Max(2, s - 1), ty = y - (sp.H + 4) * s; void L(string z, int yy, uint q, double al) { int w = Canvas.TextW(z, k); c.Text(z, Math.Clamp(x - w / 2, 4, Math.Max(4, G.T.Width - w - 4)), yy, k, q, al); }
        L(e.Title, ty - 7 * k, col, a); if (can) L(e.Kind == Road.Merchant ? "KLICK: WAREN ANSEHEN" : "KLICK: MEHR GEFAHR, MEHR BEUTE", ty, 0xFFFFFFFF, a * (.65 + .35 * Math.Sin(e.Age * 6)));
    }
    /// <summary>Name und Fortschritt einer Boss-Fähigkeit, dazu Markierungen unter den Zielen</summary>
    void Cast(Canvas c, Unit m, MoveDef v, int x, int y, int s, Func<double, int> px, Func<double, int> py)
    {
        double f = 1 - m.CastLeft / m.CastMax, p = .5 + .5 * Math.Sin(G.Time * 16); string n = v.Name.ToUpperInvariant(); int k = Math.Max(2, s - 1), w = Canvas.TextW(n, k); c.Glow(px(m.X), py(m.Y + 16), 18 + 14 * f, 16 + 12 * f, s, v.Color, .2 + .35 * f);
        x = Math.Clamp(x, w / 2 + 4, Math.Max(w / 2 + 4, G.T.Width - w / 2 - 4)); c.Text(n, x - w / 2, y - 7 * k, k, Sprites.Mix(v.Color, 0xFFFFFFFF, .35)); Bar(c, x, y + s, 34, s, f, v.Color);
        foreach (var h in m.Targets) { if (!h.Alive) continue; int hx = px(h.X), hy = py(G.T.At(h.X)); double r = 13 - 4 * f; for (int i = 0; i < 28; i++) { double a = i * Math.Tau / 28 + G.Time * 2; if (i % 7 > 4) continue; c.Rect(hx + (int)(Math.Cos(a) * r) * s, hy + (int)(Math.Sin(a) * r * .3) * s, s, s, v.Color, .55 + .45 * p); } c.Glow(hx, hy, 12, 5, s, v.Color, .2 + .3 * f); }
    }
    void Bubble(Canvas c, int x, int y, int rx, int ry, int s, uint col, double f)
    {
        c.Glow(x, y, rx, ry, s, col, .3); for (int i = 0; i < 150; i++) { double a = i * Math.Tau / 150; bool shine = Math.Sin(a * 3 + G.Time * 3) > .7; if (f < .5 && i % 11 == 0 || f < .25 && i % 7 < 2) continue; c.Rect(x + (int)(Math.Cos(a) * rx) * s, y + (int)(Math.Sin(a) * ry) * s, s, s, shine ? 0xFFFFFFFF : col, shine ? .95 : .8); if (Math.Cos(a + .6) < -.2) c.Rect(x + (int)(Math.Cos(a) * (rx - 1)) * s, y + (int)(Math.Sin(a) * (ry - 1)) * s, s, s, 0xFFFFFFFF, .35); }
    }
    /// <summary>Hülle um einen festgehaltenen Helden: x Mitte, y Boden</summary>
    void Held(Canvas c, Unit h, int x, int y, int s)
    {
        void P(int a, int b, int w, int hh, uint col, double al = 1) => c.Rect(x + a * s, y - (b + hh) * s, w * s, hh * s, col, al); int q = (int)(G.Time * 6);
        switch (h.Hold)
        {
            case Hold.Ice: P(-10, 0, 21, 25, 0xFF5AB8F0, .45); P(-8, 25, 17, 3, 0xFF5AB8F0, .45); P(-11, 0, 1, 25, 0xFFD8F8FF, .9); P(11, 0, 1, 25, 0xFF3A80C0, .9); P(-9, 28, 19, 1, 0xFFFFFFFF, .9); P(-10, 25, 1, 3, 0xFFFFFFFF, .9); P(10, 25, 1, 3, 0xFF9AD8F8, .9); for (int i = 0; i < 6; i++) { P(-6 + i, 12 + i, 2, 1, 0xFFFFFFFF, .7); P(1 + i, 4 + i, 1, 1, 0xFFFFFFFF, .6); } break;
            case Hold.Web: for (int i = 0; i < 10; i++) { int w = i is 0 or 9 ? 11 : 17; P(-w / 2, i * 2 + 1, w, 1, 0xFFFFFFFF, .85); P(-w / 2 + (i * 5 + 3) % w, i * 2 + 2, 3, 1, 0xFFC8C8DC, .8); } P(0, 21, 1, 14, 0xFFE8E8F8, .6); break;
            case Hold.Roots: for (int i = 0; i < 12; i++) { int o = (int)Math.Round(Math.Sin(i * .8) * 3); P(-7 + o, i, 2, 1, 0xFF3E8A34); P(-8 + o, i, 1, 1, 0xFF17101F); P(6 - o, i, 2, 1, 0xFF5CB83C); P(8 - o, i, 1, 1, 0xFF17101F); } P(-9, 5, 19, 2, 0xFF3E8A34); P(-9, 7, 19, 1, 0xFF8CE050); for (int i = 0; i < 4; i++) P(-7 + i * 5, 8, 1, 2, 0xFF8CE050); break;
            case Hold.Tentacle: for (int i = 0; i < 15; i++) { int o = (int)Math.Round(Math.Sin(i * .5 + G.Time * 3) * 2); P(8 + o, i, 3, 1, 0xFF8A4AC0); P(11 + o, i, 1, 1, 0xFF17101F); if (i % 3 == 0) P(8 + o, i, 1, 1, 0xFFF0C0FF); } P(-9, 6, 19, 3, 0xFF8A4AC0); P(-9, 9, 19, 1, 0xFFC888F0); P(-9, 5, 19, 1, 0xFF17101F); for (int i = 0; i < 5; i++) P(-7 + i * 4, 7, 1, 1, 0xFFF0C0FF); break;
            case Hold.Blue: P(-12, 0, 25, 29, 0xFF1E6AE0, .82); P(-12, 28, 25, 1, 0xFF9AC8FF); P(-7, 15, 2, 2, 0xFFFFFFFF); P(-7, 10, 2, 2, 0xFFFFFFFF); P(-1, 17, 2, 2, 0xFFFFFFFF); P(-2, 9, 1, 8, 0xFFFFFFFF); P(-1, 7, 2, 2, 0xFFFFFFFF); P(-7, 3, (int)(15 * Math.Min(1, (G.Time * .6) % 1.2)), 1, 0xFFFFFFFF); break;
            default: for (int i = 0; i < 3; i++) { double a = G.Time * 5 + i * 2.1; int sx = (int)(Math.Cos(a) * 8), sy = 30 + (int)(Math.Sin(a) * 2); P(sx - 1, sy, 3, 1, 0xFFFFD75E); P(sx, sy - 1, 1, 3, 0xFFFFF0A0); } break;
        }
    }
    static void Shadow(Canvas c, int cx, int gy, int r, int s, double lift)
    {
        double a = .38 / (1 + Math.Max(0, lift) * .12); c.Rect(cx - r * s, gy, 2 * r * s, s, 0xFF000000, a); c.Rect(cx - (r - 2) * s, gy + s, 2 * (r - 2) * s, s, 0xFF000000, a * .6);
    }
    /// <summary>Großer Lebensbalken des Weltbosses mit Beutemarken, Name und Restzeit</summary>
    void GiantBar(Canvas c, Unit m, int cx, int y, int s)
    {
        int w = 104 * s, x = Math.Clamp(cx - w / 2, 4 * s, Math.Max(4 * s, G.T.Width - w - 4 * s)); uint col = G.Run?.World?.Color ?? 0xFFFF6040; double f = Math.Clamp(m.Hp / m.MaxHp, 0, 1); c.Rect(x - s, y - s, w + 2 * s, 6 * s, 0xFF120E1A, .92); c.Rect(x, y, (int)(w * f), 4 * s, col); c.Rect(x, y, (int)(w * f), s, 0xFFFFFFFF, .45); for (int i = 1; i < 4; i++) c.Rect(x + w * i / 4, y - s, s, 6 * s, 0xFF120E1A);
        if (m.Shield > 0) c.Rect(x, y + 3 * s, (int)(w * m.Shield / m.ShieldMax), s, 0xFFB8F0FF); int k = Math.Max(2, s - 1); string n = m.Name.ToUpperInvariant(), t = $"{(int)Math.Ceiling(G.WorldSec)}"; c.Rect(x - s, y - 9 * k, w + 2 * s, 9 * k - s, 0xFF120E1A, .72); c.Text(n, x, y - 8 * k, k, col); c.Text(t, x + w - Canvas.TextW(t, k), y - 8 * k, k, G.WorldSec < 10 ? 0xFFFF5A5A : 0xFFFFFFFF);
    }
    readonly List<(Cond C, double Left)> _cond = new(); readonly List<(int L, int R, int Y)> _rows = new();
    /// <summary>Reihe von Effektsymbolen aus _cond; side 0 = um x zentriert, -1 = ab x nach rechts. Kurz vor dem Ende blinkt ein Symbol.</summary>
    void Conds(Canvas c, int x, int y, int s, int max, int side)
    {
        int n = Math.Min(max, _cond.Count); if (n == 0) return; if (side == 0) x -= (n * 8 - 1) * s / 2; int r = x + (n * 8 - 1) * s; if (side == 0) for (int k = 0; k < 3 && _rows.FindIndex(q => q.L < r + s && q.R > x - s && Math.Abs(q.Y - y) < 8 * s) is >= 0 and var hit && _rows[hit].Y - 8 * s >= 0; k++) y = _rows[hit].Y - 8 * s;   // stehen Gegner dicht, rutscht die Reihe über die andere
        y = Math.Max(0, y); _rows.Add((x, r, y));
        for (int i = 0; i < n; i++) c.Sprite(Sprites.Cond(_cond[i].C), x + i * 8 * s, y, s, alpha: _cond[i].Left < 1.2 && G.Time * 5 % 1 < .45 ? .3 : 1);
    }
    static void Bar(Canvas c, int cx, int y, int w, int s, double f, uint col)
    {
        c.Rect(cx - (w / 2 + 1) * s, y - s, (w + 2) * s, 3 * s, 0xFF120E1A, .85); c.Rect(cx - w / 2 * s, y, (int)(w * s * Math.Clamp(f, 0, 1)), s, col);
    }
    /// <summary>Kommende Dungeon-Räume auf der Strecke</summary>
    void Rooms(Canvas c, Terrain t, int s)
    {
        var run = G.Run!; for (int i = G.Encounter; i < run.Rooms.Length; i++)
        {
            float ax = G.EncAt(i) + 14; int x = (int)(ax * s), y = t.GroundY - (int)(t.At(ax) * s); double p = Math.Sin(G.Time * 3 + i); if (G.Phase == Phase.Fight && i == G.Encounter || ax < -20 || ax > t.W + 20) continue;
            switch (run.Rooms[i])
            {
                case Room.Schatz: var ch = Sprites.Misc("chest"); c.Glow(x, y - 4 * s, 11, 9, s, 0xFFFFC040, .2 + .06 * p); c.Sprite(ch, x - ch.W * s / 2, y - (ch.H - 1) * s, s, alpha: .75); break;
                case Room.Schrein: var cr = Sprites.Prop(7, 1); c.Glow(x, y - 6 * s, 13, 12, s, 0xFFC070FF, .35 + .1 * p); c.Rect(x - 5 * s, y - 2 * s, 10 * s, 2 * s, 0xFF6C6480); c.Sprite(cr, x - cr.W * s / 2, y - (cr.H + 2) * s + (int)(p * s), s); break;
                case Room.Quelle: c.Rect(x - 6 * s, y - 3 * s, 12 * s, 3 * s, 0xFF6C6480); c.Rect(x - 5 * s, y - 4 * s, 10 * s, 2 * s, 0xFF4FC8F0); c.Glow(x, y - 5 * s, 12, 9, s, 0xFF50D0FF, .35 + .08 * p); for (int k = 0; k < 4; k++) { double q = (G.Time * .8 + k * .25) % 1; c.Rect(x + (k * 3 - 5) * s, y - (int)(5 + q * 9) * s, s, s, 0xFFC0F4FF, 1 - q); } break;
                case Room.Falle: for (int k = -2; k <= 2; k++) { int h = 2 + (int)((p + 1) * 1.5); c.Rect(x + k * 3 * s, y - h * s, s, h * s, 0xFFC8D0E0); c.Rect(x + k * 3 * s, y - s, 2 * s, s, 0xFF5D6579); } break;
                case Room.Boss: c.Glow(x, y - 8 * s, 15, 14, s, 0xFFFF3040, .28 + .08 * p); c.Text("BOSS", x - Canvas.TextW("BOSS", 2) / 2, y - 14 * s, 2, 0xFFFF7078, .8); break;
                case Room.Elite: c.Text("ELITE", x - Canvas.TextW("ELITE", 2) / 2, y - 9 * s, 2, 0xFFFFD75E, .45); break;
            }
        }
    }
    void Portal(Canvas c, int cx, int cy, int s, double a)
    {
        c.Glow(cx, cy, 28, 32, s, 0xFF9A50FF, a * (.42 + .08 * Math.Sin(G.Time * 5)));
        for (int i = 0; i < 14; i++) { double q = (G.Time * .7 + i / 14.0) % 1, an = i * 2.4 + G.Time * 2; c.Rect(cx + (int)(Math.Cos(an) * (1 - q) * 20) * s, cy + (int)(Math.Sin(an) * (1 - q) * 26) * s, s, s, 0xFFE0C0FF, a * q); }
        double ow = 11 * Math.Min(1, a * 1.2); for (int y = -19; y <= 18; y++) for (int x = -11; x <= 11; x++)   // höher als ein Held, geht von der Mitte her auf
            {
                double d = Math.Sqrt(x * x / (ow * ow + .01) + y * y / 361.0); if (d > 1) continue; double w = Math.Sin(d * 11 - G.Time * 7 + Math.Atan2(y * .6, x) * 2);
                c.Rect(cx + x * s, cy + y * s, s, s, d > .9 ? 0xFFF0DCFF : d > .8 ? 0xFFC890FF : w > .3 ? 0xFFB57BF5 : w > -.4 ? 0xFF6B3FB5 : 0xFF2A1650, a * (d > .82 ? .95 : .85));
            }
    }

    // ---------- HUD ----------
    static GraphicsPath Round(RectangleF r, float rad) { var p = new GraphicsPath(); float d = rad * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    static uint[] Paint(int w, int h, Action<Graphics> f)
    {
        using var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; f(g); }
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var r = new int[w * h]; for (int y = 0; y < h; y++) Marshal.Copy(d.Scan0 + y * d.Stride, r, y * w, w); b.UnlockBits(d);
        return MemoryMarshal.Cast<int, uint>(r).ToArray();
    }
    static void Pix(Graphics g, Sprite s, float x, float y, int k) { g.SmoothingMode = SmoothingMode.None; for (int i = 0; i < s.Px.Length; i++) if (s.Px[i] != 0) { using var b = new SolidBrush(Color.FromArgb((int)s.Px[i])); g.FillRectangle(b, x + i % s.GW * k, y + i / s.GW * k, k, k); } g.SmoothingMode = SmoothingMode.AntiAlias; }
    void Hud(Canvas c, Terrain t)
    {
        var s = G.S; double prog = Math.Min(1, G.Encounter / (double)G.Encounters); string stage = G.Run is { } run ? $"{(run.Tower || run.Trial != null ? $"{run.Floor}" : $"{run.Floor}/{run.Floors}")} {run.Def_.Name}" : Data.StageName(s.Stage); int sp = stage.IndexOf(' '); bool boss = G.Mobs.Any(m => m.Boss && m.Alive); var wb = G.Run?.World;
        string l2 = s.FocusLeft > 0 ? $"Fokus {TimeSpan.FromSeconds(s.FocusLeft):mm\\:ss}" : wb != null ? $"Noch {Math.Ceiling(s.WorldHp * 100)} %" : G.ShowClock ? (boss ? "BOSS, noch " : "Kampf, noch ") + G.Clock_ : boss ? "BOSS" : G.Phase == Phase.Dead ? G.TooSlow ? "Zeit abgelaufen" : "Besiegt" : (stage.Length - sp > 20 ? stage[(sp + 1)..(sp + 18)] + "…" : stage[(sp + 1)..]) + (G.Cursed ? " · Verflucht" : s.HoldClears > 0 && G.Run == null ? " · Training" : ""); string gold = Fmt.N(s.Gold); bool fresh = s.Bag.Any(b => b.New && b.Rarity >= 3) || G.QuestReady;
        string key = $"{prog:0.00}{stage}{l2}{gold}{HudHover}{PanelOpen}{fresh}{t.HudW}x{t.HudH}{s.Party[0]}.{s.Heroes[s.Party[0]].Level}";
        if (key != _hudKey)
        {
            _hudKey = key;
            _hud = Paint(t.HudW, t.HudH, g =>
            {
                float w = t.HudW - 1, h = t.HudH - 1; using var path = Round(new RectangleF(.5f, .5f, w - .5f, h - .5f), h / 2 - .5f);
                using var bg = new SolidBrush(HudHover || PanelOpen ? Color.FromArgb(245, 30, 25, 44) : Color.FromArgb(236, 13, 11, 19)); g.FillPath(bg, path);
                using var pen = new Pen(PanelOpen ? Color.FromArgb(200, 155, 123, 224) : Color.FromArgb(46, 255, 255, 255)); g.DrawPath(pen, path);
                float cy = t.HudH / 2f; using var ring = new Pen(Color.FromArgb(50, 255, 255, 255), 3); using var ring2 = new Pen(boss ? Color.FromArgb(232, 80, 91) : Color.FromArgb(155, 130, 230), 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                var rr = new RectangleF(9, cy - 14, 28, 28); g.DrawEllipse(ring, rr); if (prog > 0) g.DrawArc(ring2, rr, -90, (float)(360 * prog)); Pix(g, Sprites.Icon(s.Party[0], 3), 11, cy - 12, 1); { int lv = s.Heroes[s.Party[0]].Level; using var lf = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel); string ls = lv.ToString(); float lw = g.MeasureString(ls, lf).Width; using var lb = new SolidBrush(Color.FromArgb(255, 13, 11, 19)); using var lc = new SolidBrush(Color.FromArgb((int)Rank.Of(lv))); using var lp = Round(new RectangleF(40 - lw, cy + 4, lw, 13), 4); g.FillPath(lb, lp); g.DrawString(ls, lf, lc, 40 - lw, cy + 3.5f); }
                using var f1 = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel); using var f2 = new Font("Segoe UI", 11, FontStyle.Regular, GraphicsUnit.Pixel); using var white = new SolidBrush(Color.FromArgb(245, 243, 250)); using var dim = new SolidBrush(boss || G.TimeLeft is >= 0 and <= Game.Hurry && l2.Contains("noch") ? Color.FromArgb(240, 110, 120) : s.FocusLeft > 0 ? Color.FromArgb(181, 150, 245) : Color.FromArgb(160, 154, 178));
                g.DrawString(wb != null ? "Weltboss" : (G.Run != null ? "Etage " : "Stufe ") + stage[..sp], f1, white, 43, cy - 19); 
                using (var fit = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
                    g.DrawString(l2, f2, dim, new RectangleF(43.5f, cy + 1, Math.Max(20, w - 43.5f - (t.HudW >= 210 ? g.MeasureString(gold, f1).Width + 30 : 14)), f2.GetHeight(g) + 2), fit);
                if (t.HudW >= 210) { float gw = g.MeasureString(gold, f1).Width; g.DrawString(gold, f1, white, w - gw - 12, cy - 10); Pix(g, Sprites.Misc("coin"), w - gw - 27, cy - 7, 2); }
                if (fresh) { using var o = new SolidBrush(Color.FromArgb(181, 123, 245)); g.FillEllipse(o, w - 15, 5, 7, 7); }
            });
        }
        c.Bitmap(_hud!, t.HudW, t.HudH, t.HudX, t.HudY); if (G.HudPulse > 0 && t.HudW >= 210) c.Glow(t.HudX + t.HudW - 40, t.HudY + t.HudH / 2, 15, 7, t.Scale, 0xFFFFC040, .4 * G.HudPulse);
    }
    uint[] MakeToast(string m, uint col)
    {
        using var f = new Font("Segoe UI Semibold", 13, GraphicsUnit.Pixel); using (var tmp = new Bitmap(1, 1)) using (var g0 = Graphics.FromImage(tmp)) _tw = (int)g0.MeasureString(m, f).Width + 36; _th = 30;
        return Paint(_tw, _th, g =>
        {
            using var p = Round(new RectangleF(.5f, .5f, _tw - 2, _th - 2), 14); using var bg = new SolidBrush(Color.FromArgb(240, 13, 11, 19)); g.FillPath(bg, p); using var pen = new Pen(Color.FromArgb(120, Color.FromArgb((int)col))); g.DrawPath(pen, p);
            using var b = new SolidBrush(Color.FromArgb((int)col)); g.FillEllipse(b, 12, 11, 7, 7); using var w = new SolidBrush(Color.FromArgb(240, 238, 248)); g.DrawString(m, f, w, 23, 6);
        });
    }
}
