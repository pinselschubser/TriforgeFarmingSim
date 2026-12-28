using Triforge.Api;

namespace FarmingSim;

/// <summary>One kind of seed: its own item on the mods' page of the item menu, the number left on its picture.</summary>
internal sealed class Seeds : ModItemType
{
    private static readonly string[] Ids = { "RadishSeeds", "CarrotSeeds", "PumpkinSeeds" };
    private static readonly string[] Names = { "RADISH", "CARROT", "PUMPKIN" };
    // the grown crops drawn for the item box: at its top, leaving the lower rows free
    private static readonly string[][] Art =
    {
        new[]
        {
            "..kk........kk..",
            ".klgk......kgGk.",
            "..kkgGkkkkGGkk..",
            "..kpppkgGkrrrk..",
            ".kpwwpprrrrrrrk.",
            "kppwppprrrrrrrRk",
            "kpppprrrrrrrrRRk",
            "kprrrrrrrrrrRRRk",
            ".krrrrrrrRRRRRk.",
            "..kRRrrRRRRRRk..",
            "...kkRRRRRRkk...",
            ".....kkwwkk.....",
            ".......kk.......",
        },
        new[]
        {
            "..kk..kk..kk....",
            "..klkkglkkgGk...",
            "...kggggGGGk....",
            "...kkkkgGGkkk...",
            "..kvvvvkkuuuuk..",
            ".kvwvvvuuuuuuUk.",
            ".kvvvuuuuuuuUUk.",
            ".kUuuuuuuuUUUUk.",
            "..kvuuuuUUuUk...",
            "...kvuuuuuUUk...",
            "....kvUUuUUk....",
            ".....kvuUUk.....",
            "......kkkk......",
        },
        new[]
        {
            ".......kkk......",
            "....kkkgGkkkk...",
            "..kkyyOkkOooOkk.",
            ".kyyyOyyooOooOk.",
            "kyywOyoooooOoook",
            "kyyOyyoooooooOok",
            "kyoOyooOooOooOok",
            "koooOooOooOoOOOk",
            ".koooOoOooOOOOk.",
            ".kOooOOOOOOOOOk.",
            "..kkOOOkkOOOkk..",
            "....kkk..kkk....",
        },
    };

    private static readonly string[] Figures =     // 3 x 5
    {
        "####.##.##.####", ".#.##..#..#.###", "###..#####..###", "###..####..####", "#.##.####..#..#",
        "####..###..####", "####..####.####", "###..#..#..#..#", "####.#####.####", "####.####..####",
    };

    private readonly int _crop;
    private readonly SeedStock _stock;
    private readonly Action<Facing, int> _sow;
    private ModImage _icon;
    private int _shown = -1;

    private Seeds(int crop, SeedStock stock, Action<Facing, int> sow) => (_crop, _stock, _sow) = (crop, stock, sow);

    public override string Id => Ids[_crop];
    public override string Name => Names[_crop].PadRight(8) + "SEEDS";      // two lines of 8 letters
    public override int Cooldown => 30;

    public override ModImage Icon
    {
        get
        {
            int count = _stock[_crop];
            if (count != _shown) (_icon, _shown) = (Picture(count), count);
            return _icon;
        }
    }

    public override void Use(ItemUse use)
    {
        if (_stock[_crop] == 0) Game.Sound.PlayEffect(SoundEffect.Error);
        else _sow(use.Facing, _crop);
    }

    public static Seeds[] Register(ModContext context, SeedStock stock, Action<Facing, int> sow) =>
        Enumerable.Range(0, Crop.All.Length).Select(i => context.RegisterItem(new Seeds(i, stock, sow))).ToArray();

    /// <summary>The grown crop (grey with none left) with the count in its lower right corner.</summary>
    private ModImage Picture(int count)
    {
        var px = new uint[16 * 16];
        var rows = Art[_crop];
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 16; x++)
            {
                uint c = Color(rows[y][x]);
                if (count == 0 && c != 0)
                {
                    uint grey = ((c & 0xff) + (c >> 8 & 0xff) + (c >> 16 & 0xff)) / 3;
                    c = 0xff000000 | grey << 16 | grey << 8 | grey;
                }
                px[y * 16 + x] = c;
            }

        var text = count.ToString();
        int left = 16 - text.Length * 4 - 1, top = 9;
        var ink = new List<(int X, int Y)>();
        for (int i = 0; i < text.Length; i++)
            for (int p = 0; p < 15; p++)
                if (Figures[text[i] - '0'][p] == '#') ink.Add((left + 1 + i * 4 + p % 3, top + 1 + p / 3));
        foreach (var (x, y) in ink)             // the dark outline first
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    px[(y + dy) * 16 + x + dx] = 0xff181018;
        foreach (var (x, y) in ink) px[y * 16 + x] = 0xfff8f8f8;
        return new ModImage(16, 16, px);
    }

    private static uint Color(char c) => c switch      // 0xAABBGGRR
    {
        'G' => 0xff386820,
        'O' => 0xff1850b8,
        'R' => 0xff381890,
        'U' => 0xff702048,
        'g' => 0xff48a838,
        'k' => 0xff202818,
        'l' => 0xff60e090,
        'o' => 0xff2088f0,
        'p' => 0xff8880f8,
        'r' => 0xff4030d8,
        'u' => 0xffb04080,
        'v' => 0xffe480bc,
        'w' => 0xfff8f8f8,
        'y' => 0xff50c8f8,
        _ => 0u,
    };
}
