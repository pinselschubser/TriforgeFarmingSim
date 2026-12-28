using Triforge.Api;

namespace FarmingSim;

/// <summary>Pulling a ripe crop: Link lifts it as he lifts a pot, holds it up, it sparkles away and pays.</summary>
internal sealed class Harvest
{
    // the game's own lift of a small thing: three pictures of 6, 7 and 7 frames
    private const int Step1 = 6, Step2 = 13, Up = 20, Vanish = 40, Done = 90;

    private Crop _crop;
    private int _frame, _fromX, _fromY;
    private ModImage _amount;

    /// <summary>Link is busy lifting: the buttons wait.</summary>
    public bool Busy => _crop != null && _frame < Vanish;

    /// <summary>A new harvest may start.</summary>
    public bool Free => _crop == null;

    public void Start(Crop crop, int x, int y)
    {
        (_crop, _frame, _fromX, _fromY) = (crop, 0, x, y);
        _amount = Pictures.Number("+" + crop.Rupees);
        Game.Link.Pose = BodyPose.Lifting;
        Game.Sound.PlayEffect(SoundEffect.Lift);
    }

    /// <summary>One frame. <paramref name="picked"/> runs when the crop leaves the ground.</summary>
    public void Update(bool walking, Action picked)
    {
        if (_crop == null) return;
        if (!walking || (Busy && Game.Link.State != LinkState.Ground))
        {
            Stop();
            return;
        }
        int x = Game.Link.X, y = Game.Link.Y;
        _frame++;

        if (_frame < Up)
        {
            Game.Link.PoseStep = _frame < Step1 ? 0 : _frame < Step2 ? 1 : 2;
            // the crop comes out of the ground and up over his head
            Draw(_fromX + (x - _fromX) * _frame / Up, _fromY + (y - 12 - _fromY) * _frame / Up);
        }
        else if (_frame < Vanish)
        {
            if (_frame == Up)
            {
                Game.Link.Pose = BodyPose.Carrying;
                picked();
            }
            Draw(x, y - 12);
        }
        else if (_frame < Done)
        {
            if (_frame == Vanish)
            {
                Game.Link.Pose = null;
                Game.Sound.PlayEffect(SoundEffect.RupeePickup);
            }
            int age = _frame - Vanish;
            if (age < 24) Sparkles(x + 8, y - 4, age);
            int left = x + 8 - (_amount.Width + Coins.Picture.Width + 1) / 2, top = y - 14 - Math.Min(age / 3, 10);
            Game.Graphics.DrawWorld(_amount, 0, left, top, 3);
            Game.Graphics.DrawWorld(Coins.Picture, 0, left + _amount.Width + 1, top, 3);
        }
        else
            _crop = null;
    }

    private void Stop()
    {
        if (Busy) Game.Link.Pose = null;
        _crop = null;
    }

    private void Draw(int x, int y) => Game.Graphics.DrawWorld(_crop.Pictures, 3, x, y, 3);

    // ------------------------------------------------------------------ pictures

    private static readonly ModImage[] Twinkles =
    {
        Picture(".......", ".......", "...y...", "..ywy..", "...y...", ".......", "......."),
        Picture(".......", "...y...", "...w...", ".ywwwy.", "...w...", "...y...", "......."),
        Picture("...y...", ".......", "...w...", "y.w.w.y", "...w...", ".......", "...y..."),
    };

    private static void Sparkles(int x, int y, int age)
    {
        int spread = 4 + age / 3;
        var places = new[] { (-1, -1), (1, -1), (-1, 1), (1, 1), (0, 0) };
        for (int i = 0; i < places.Length; i++)
        {
            var (dx, dy) = places[i];
            Game.Graphics.DrawWorld(Twinkles[(age / 4 + i) % Twinkles.Length], 0, x + dx * spread - 3, y + dy * spread - 3, 3);
        }
    }

    private static ModImage Picture(params string[] rows)
    {
        int w = rows[0].Length, h = rows.Length;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = rows[y][x] switch      // 0xAABBGGRR
                {
                    'w' => 0xfff8f8f8, 'y' => 0xff50d8f8, 'k' => 0xff201818, _ => 0u,
                };
        return new ModImage(w, h, px);
    }
}
