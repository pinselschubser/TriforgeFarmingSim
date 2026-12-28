using Triforge.Api;

namespace FarmingSim;

/// <summary>Digging, filling in, sowing, growing, harvesting.</summary>
internal sealed class Farm
{
    private const int Hole = 0xDC9;             // the game's own "dug hole" map tile
    private const byte Shovelling = 1;          // link_position_mode while the game's shovel swings
    private const int Reach = 26;               // pixels
    private const int Solid = 13;               // how close Link's feet get to a ripe crop

    private readonly Harvest _harvest = new();
    private Plot? _pulling;
    private readonly HashSet<(int, int, int)> _solid = new();

    // Link's sprinkling: how long the game shows each step of it
    private static readonly int[] SprinkleFrames = { 2, 1, 1, 3, 2, 2, 2, 2, 6 };

    private readonly Plots _plots;
    private readonly SeedStock _stock;
    private readonly Coins _coins;
    private readonly Action<string> _log;

    // the farm shovel's swing
    private int _starting;                      // frames left for it to begin
    private bool _swinging, _struck;
    private Plot? _filling;                     // the hole this swing fills in
    private (int X, int Y) _target;             // the tile it strikes
    private int _before;

    private bool Digs => _starting > 0 || _swinging;
    // the sowing going on
    private Plot? _sowing;
    private int _sprinkle = -1;                 // frames into the sprinkling, -1 when not
    private Facing _sprinkleWay;
    private static readonly ModImage SeedGrain = new(2, 2, new uint[] { 0xff88c8e8, 0xff6098c0, 0xff386890, 0xff285070 });

    public Farm(Plots plots, SeedStock stock, Coins coins, Action<string> log) =>
        (_plots, _stock, _coins, _log) = (plots, stock, coins, log);

    private static bool Outdoors =>
        Game.World.ModWorld == null && Game.World.Area is AreaId a && (int)a < 0x80;

    private static bool Walking => Outdoors && Game.Memory.main_module_index == 9 && Game.Memory.submodule_index == 0;

    private static bool Showing => Outdoors &&      // walking, or a text box open over the game
        (Game.Memory.main_module_index == 9 || (Game.Memory.main_module_index == 14 && Game.Memory.submodule_index == 2));

    private static (int X, int Y) Origin(int area) => ((area & 7) * 512, ((area & 0x3F) >> 3) * 512);

    private static int Today => Game.Time.Day;

    // ------------------------------------------------------------------ digging

    private static bool OnFarmland => Outdoors && Game.World.Area == FarmShovel.Farmland;

    private static bool OnGrid(int x, int y) => (uint)x < 64 && (uint)y < 64;

    /// <summary>The farm shovel used: it works on the farmland only.</summary>
    public void Dig(Facing way)
    {
        if (!Walking || Digs || _sprinkle >= 0 || !_harvest.Free) return;
        if (!OnFarmland)
        {
            Game.Sound.PlayEffect(SoundEffect.Error);
            return;
        }
        // the game's shovel strikes to the left or to the right, whichever way Link faces
        int x = Game.Link.X + (way == Facing.Left ? 0 : 19), y = Game.Link.Y + 22;
        var (ox, oy) = Origin((int)FarmShovel.Farmland);
        _target = ((x - ox) >> 4, (y - oy) >> 4);
        if (!OnGrid(_target.X, _target.Y)) return;
        _before = Game.World.Overworld.GetTile(_target.X, _target.Y);
        (_starting, _struck) = (3, false);
        _filling = _plots.At((int)FarmShovel.Farmland, _target.X, _target.Y);
        FarmShovel.Swing();
    }

    /// <summary>
    /// Follows the swings of the game's shovel: ours are tinted and remembered, any other is stopped on the
    /// farmland before it strikes.
    /// </summary>
    private void Digging()
    {
        var m = Game.Memory;
        bool swinging = m.link_position_mode == Shovelling;
        if (swinging && !Digs && OnFarmland)
        {
            m.link_position_mode = 0;
            m.link_var30d = 0;
            m.player_handler_timer = 0;
            m.button_mask_b_y &= 0x80;
            m.link_cant_change_direction &= 0xFE;
            Game.Sound.PlayEffect(SoundEffect.Error);
            return;
        }
        if (_starting > 0)
        {
            if (swinging) (_starting, _swinging) = (0, true);
            else _starting--;
        }
        if (!_swinging) return;

        if (swinging)
        {
            // An open hole counts as hard ground to the game. The soft ground is put back a frame before the
            // shovel strikes, so that it digs there as usual; once it has, the ground is put back to stay.
            if (_filling is Plot hole)
            {
                if (!_struck && m.link_var30d == 0 && m.link_delay_timer_spin_attack == 0)
                    Show(hole.X, hole.Y, hole.Ground);
                else if (!_struck && m.link_var30d >= 1)
                {
                    Show(hole.X, hole.Y, hole.Ground);
                    _plots.Remove(hole);
                }
            }
            if (m.link_var30d >= 1) _struck = true;
            if (OnFarmland) FarmShovel.Tint();
            return;
        }
        _swinging = false;
        if (_struck && _filling == null && OnFarmland) Struck();
    }

    /// <summary>After a swing into the ground: the new hole is remembered.</summary>
    private void Struck()
    {
        int area = (int)FarmShovel.Farmland;
        var (x, y) = _target;
        if (Game.World.Overworld.GetTile(x, y) == Hole && _before != Hole)
            _plots.Put(new Plot(area, x, y, _before, -1, 0));
    }

    /// <summary>Changes a tile and has the screen redraw it (ShowTile alone leaves the old picture).</summary>
    private static void Show(int x, int y, int tile)
    {
        Game.World.Overworld.ShowTile(x, y, tile);
        Game.Memory.nmi_load_bg_from_vram = 1;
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

    /// <summary>The seed bag used: Link sprinkles, and the empty hole in front of him is sown.</summary>
    public void Sow(Facing way, int crop)
    {
        if (!Walking || _sprinkle >= 0 || Digs || !_harvest.Free) return;
        _sowing = InFront(p => p.Crop < 0) is Plot empty ? empty with { Crop = crop } : null;
        (_sprinkle, _sprinkleWay) = (0, way);
        Game.Link.Pose = BodyPose.SprinklingPowder;
        Game.Sound.PlayEffect(SoundEffect.GrassRustle);
    }

    private void Sprinkling()
    {
        if (_sprinkle < 0) return;
        if (!Walking || Game.Link.State != LinkState.Ground)
        {
            Game.Link.Pose = null;
            (_sprinkle, _sowing) = (-1, null);
            return;
        }
        int step = 0, until = SprinkleFrames[0];
        while (step < SprinkleFrames.Length - 1 && _sprinkle >= until) until += SprinkleFrames[++step];
        Game.Link.PoseStep = step;          // held at the pose's last picture if it has fewer
        Grains();

        if (++_sprinkle < SprinkleFrames.Sum()) return;
        Game.Link.Pose = null;
        _sprinkle = -1;
        if (_sowing is Plot seed && _plots.At(seed.Area, seed.X, seed.Y) != null)
        {
            _plots.Put(seed with { Sown = Today });
            _stock[seed.Crop]--;            // only a seed that lands in a hole is spent
        }
        _sowing = null;
    }

    /// <summary>Seeds falling from Link's hand to the ground in front of him.</summary>
    private void Grains()
    {
        var (dx, dy) = _sprinkleWay switch
        {
            Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0),
        };
        for (int i = 0; i < 6; i++)
        {
            int age = _sprinkle - i * 2;
            if (age < 0 || age > 10) continue;
            int spread = (i % 3 - 1) * 4;
            int x = Game.Link.X + 7 + dx * (6 + age) + (dx == 0 ? spread : 0);
            int y = Game.Link.Y + 8 + dy * (6 + age) + (dy == 0 ? spread / 2 : 0) + age * age / 8;
            Game.Graphics.DrawWorld(SeedGrain, 0, x, y, 3);
        }
    }

    public void Input(InputArgs e)
    {
        if (_harvest.Busy || _sprinkle >= 0)
        {
            e.Held = default;               // Link finishes what he is doing first
            return;
        }
        if ((e.Pressed & Buttons.A) == 0 || !Walking || !_harvest.Free) return;
        if (InFront(p => p.Crop >= 0 && Ripe(p)) is not Plot ripe) return;
        e.Held &= ~Buttons.A;
        var (ox, oy) = Origin(ripe.Area);
        _pulling = ripe;
        _harvest.Start(Crop.All[ripe.Crop], ox + ripe.X * 16, oy + ripe.Y * 16 - 2);
    }

    private void Picked()
    {
        if (_pulling is not Plot p) return;
        _pulling = null;
        _coins.Amount += Crop.All[p.Crop].Rupees;
        _plots.Put(p with { Crop = -1, Sown = 0 });
    }

    /// <summary>A ripe crop stands in Link's way, as a pot does.</summary>
    private void Block(Plot p, int x, int y)
    {
        var key = (p.Area, p.X, p.Y);
        int dx = Game.Link.X - x, dy = Game.Link.Y + 8 - y;
        if (Math.Abs(dx) >= Solid || Math.Abs(dy) >= Solid)
        {
            _solid.Add(key);                // only once he is clear of it: never shoved as it ripens
            return;
        }
        if (!_solid.Contains(key)) return;
        if (Math.Abs(dx) > Math.Abs(dy)) Game.Link.X = x + (dx < 0 ? -Solid : Solid);
        else Game.Link.Y = y - 8 + (dy < 0 ? -Solid : Solid);
    }

    private static bool Ripe(Plot p) => Today - p.Sown >= Crop.All[p.Crop].Days;

    // ------------------------------------------------------------------ every frame

    public void Update()
    {
        Digging();
        Sprinkling();
        _harvest.Update(Walking, Picked);
        if (_harvest.Free) _pulling = null;
        if (!Showing) return;

        int area = (int)Game.World.Area;
        var (ox, oy) = Origin(area);
        int redraws = 4;                    // the game's upload buffer is small
        foreach (var p in _plots.All)
        {
            if (p.Area != area) continue;
            // the game forgets holes when Link leaves: show them again
            if (Walking && !_swinging && redraws > 0 && Game.World.Overworld.GetTile(p.X, p.Y) != Hole)
            {
                Show(p.X, p.Y, Hole);
                redraws--;
            }
            if (p.Crop < 0 || !Ripe(p)) _solid.Remove((p.Area, p.X, p.Y));
            if (p.Crop < 0) continue;
            if (p == _pulling) continue;    // on its way up: the harvest draws it
            if (Walking && Ripe(p)) Block(p, ox + p.X * 16, oy + p.Y * 16);
            var crop = Crop.All[p.Crop];
            Game.Graphics.DrawWorld(crop.Pictures, crop.Stage(Today - p.Sown), ox + p.X * 16, oy + p.Y * 16 - 2, 2);
        }
    }
}
