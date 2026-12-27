using Triforge.Api;

namespace FarmingSim;

/// <summary>Digging, filling in, sowing, growing, harvesting.</summary>
internal sealed class Farm
{
    private const int Hole = 0xDC9;             // the game's own "dug hole" map tile
    private const byte Shovelling = 1;          // link_position_mode while the shovel swings
    private const int PowderLevel = 2;          // the mushroom slot: 1 mushroom, 2 powder
    private const int SowDelay = 24;            // frames from using the powder to the seed appearing
    private const int Reach = 26;               // pixels

    private readonly Plots _plots;

    // the swing going on
    private bool _swinging, _struck;
    private (int Area, int X, int Y) _target;
    private int _before;

    // the sowing going on
    private Plot? _sowing;
    private int _sowFrames, _magic;

    public Farm(Plots plots) => _plots = plots;

    private static bool Outdoors =>
        Game.World.ModWorld == null && Game.World.Area is AreaId a && (int)a < 0x80;

    private static bool Walking => Outdoors && Game.Memory.main_module_index == 9 && Game.Memory.submodule_index == 0;

    private static bool Showing => Outdoors &&      // walking, or a text box open over the game
        (Game.Memory.main_module_index == 9 || (Game.Memory.main_module_index == 14 && Game.Memory.submodule_index == 2));

    private static (int X, int Y) Origin(int area) => ((area & 7) * 512, ((area & 0x3F) >> 3) * 512);

    private static int Today => Game.Time.Day;

    // ------------------------------------------------------------------ digging

    private void Digging()
    {
        bool swinging = Outdoors && Game.Memory.link_position_mode == Shovelling
                        && Game.Memory.is_archer_or_shovel_game == 0;
        if (swinging && !_swinging) Aim();
        if (swinging && Game.Memory.link_var30d >= 1) _struck = true;
        if (!swinging && _swinging && _struck && Outdoors) Struck();
        _swinging = swinging;
    }

    /// <summary>The tile the swing will hit (the same spot the game and Keep the Shovel use).</summary>
    private void Aim()
    {
        _struck = false;
        int x = Game.Link.X, y = Game.Link.Y;
        var (px, py) = Game.Link.Facing switch
        {
            Facing.Up => (x + 8, y - 4),
            Facing.Down => (x + 8, y + 32),
            Facing.Left => (x, y + 22),
            _ => (x + 19, y + 22),
        };
        int area = (int)Game.World.Area;
        var (ox, oy) = Origin(area);
        _target = (area, (px - ox) >> 4, (py - oy) >> 4);
        _before = OnGrid(_target.X, _target.Y) ? Game.World.Overworld.GetTile(_target.X, _target.Y) : -1;
    }

    private static bool OnGrid(int x, int y) => (uint)x < 64 && (uint)y < 64;

    private void Struck()
    {
        var (area, x, y) = _target;
        if (_before < 0 || area != (int)Game.World.Area) return;

        if (_plots.At(area, x, y) is Plot old)          // dug again: filled in (a crop in it is lost)
        {
            Game.World.Overworld.ShowTile(x, y, old.Ground);
            _plots.Remove(old);
        }
        else if (_before == Hole)                       // a hole the mod does not know of
        {
            Game.World.Overworld.ShowTile(x, y, Game.World.Areas[(AreaId)area].Tile(x, y));
        }
        else if (Game.World.Overworld.GetTile(x, y) == Hole)
        {
            _plots.Put(new Plot(area, x, y, _before, -1, 0));
        }
    }

    // ------------------------------------------------------------------ sowing and harvesting

    /// <summary>The nearest plot in front of Link that passes the test.</summary>
    private Plot? InFront(Func<Plot, bool> test)
    {
        var (dx, dy) = Game.Link.Facing switch
        {
            Facing.Up => (0, -14), Facing.Down => (0, 14), Facing.Left => (-14, 0), _ => (14, 0),
        };
        int area = (int)Game.World.Area;
        var (ox, oy) = Origin(area);
        int px = Game.Link.X + 8 + dx, py = Game.Link.Y + 12 + dy;

        Plot? best = null;
        int nearest = Reach * Reach;
        foreach (var p in _plots.All)
        {
            if (p.Area != area || !test(p)) continue;
            int ex = ox + p.X * 16 + 8 - px, ey = oy + p.Y * 16 + 8 - py;
            int d = ex * ex + ey * ey;
            if (d < nearest) (best, nearest) = (p, d);
        }
        return best;
    }

    public void ItemUsing(ItemUsingArgs e)
    {
        if (e.Item != ItemId.Mushroom || Game.Items[ItemId.Mushroom].Level != PowderLevel) return;
        if (!Walking || _sowing != null || Game.Link.Magic <= 0) return;
        if (InFront(p => p.Crop < 0) is not Plot empty) return;
        _sowing = empty with { Crop = Game.Random.Next(Crop.All.Length) };
        _sowFrames = SowDelay;
        _magic = Game.Link.Magic;       // the powder is free when it sows
    }

    private void Sowing()
    {
        if (_sowing is not Plot seed) return;
        if (Game.Link.Magic < _magic) Game.Link.Magic = _magic;
        if (--_sowFrames > 0) return;
        _sowing = null;
        if (_plots.At(seed.Area, seed.X, seed.Y) != null) _plots.Put(seed with { Sown = Today });
    }

    public void Input(InputArgs e)
    {
        if ((e.Pressed & Buttons.A) == 0 || !Walking) return;
        if (InFront(p => p.Crop >= 0 && Ripe(p)) is not Plot ripe) return;
        e.Held &= ~Buttons.A;
        Game.Link.Rupees += Crop.All[ripe.Crop].Rupees;
        Game.Sound.PlayEffect(SoundEffect.Pop);
        _plots.Put(ripe with { Crop = -1, Sown = 0 });
    }

    private static bool Ripe(Plot p) => Today - p.Sown >= Crop.All[p.Crop].Days;

    // ------------------------------------------------------------------ every frame

    public void Update()
    {
        Digging();
        Sowing();
        if (!Showing) return;

        int area = (int)Game.World.Area;
        var (ox, oy) = Origin(area);
        foreach (var p in _plots.All)
        {
            if (p.Area != area) continue;
            // the game forgets holes when Link leaves: show them again
            if (Walking && !_swinging && Game.World.Overworld.GetTile(p.X, p.Y) != Hole)
                Game.World.Overworld.ShowTile(p.X, p.Y, Hole);
            if (p.Crop < 0) continue;
            var crop = Crop.All[p.Crop];
            Game.Graphics.DrawWorld(crop.Pictures, crop.Stage(Today - p.Sown), ox + p.X * 16, oy + p.Y * 16 - 2, 2);
        }
    }
}
