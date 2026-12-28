using Triforge.Api;

namespace FarmingSim;

/// <summary>The crops: days to ripen, rupees paid, and four 16 x 16 pictures each (original pixel art).</summary>
internal sealed record Crop(int Days, int Rupees, ModImage Pictures)
{
    /// <summary>0 seed, 1 sprout, 2 growing, 3 ripe.</summary>
    public int Stage(int age) => age >= Days ? 3 : age <= 0 ? 0 : age * 2 < Days ? 1 : 2;

    private static readonly string[] Seed =
    {
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "....kk..........",
        "...kttk...kk....",
        "...ktbk..kttk...",
        "..ddkkdd.kbbk...",
        "..dd...kkdkkdd..",
        "......kttk.dd...",
        ".....dktbkd.....",
        "....ddddkkdd....",
        "......dddd......",
        "................",
    };

    private static readonly string[] Sprout =
    {
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        ".....kk..kk.....",
        "..kkklGkkGlkkk..",
        "..kllgkGGkgllk..",
        "..klggGkkGgglk..",
        "...kgGGkkGGgk...",
        "....kkkggkkk....",
        ".....dkggkd.....",
        "...ddddggdddd...",
        "..dddddddddddd..",
        "....dddddddd....",
    };

    private static readonly string[] RadishGrowing =
    {
        "................",
        "................",
        "................",
        "................",
        "...kk......kk...",
        "..kllk.kk.kllk..",
        "..klggkllkgglk..",
        "...kgGkggkGgk...",
        "..kkkgGggGgkkk..",
        ".klggkGggGkgglk.",
        ".kggGGkggkGGggk.",
        "..kkkkGggGkkkk..",
        "....kkrrrrkk....",
        "...ddrrRRrrdd...",
        "..dddddddddddd..",
        "....dddddddd....",
    };

    private static readonly string[] Radish =
    {
        "..kk........kk..",
        ".kllk......kggk.",
        ".klggk....kgGGk.",
        "..kgggk..kgGGk..",
        "...kkgGkkGGkk...",
        "..kpppkgGkrrrk..",
        ".kpwwpprrrrrrrk.",
        "kppwppprrrrrrrRk",
        "kpppprrrrrrrrRRk",
        "kprrrrrrrrrrRRRk",
        "krrrrrrrrrrRRRRk",
        ".krrrrrrrRRRRRk.",
        "..kRRrrRRRRRRk..",
        "...kkRRRRRRkk...",
        ".....kkwwkk.....",
        ".......kk.......",
    };

    private static readonly string[] CarrotGrowing =
    {
        "................",
        "................",
        "................",
        "................",
        "..k..k....k..k..",
        ".klkklk..klkklk.",
        ".kgklgkkkkglkgk.",
        "..kgkgkllkgkgk..",
        "..kggkGggGkggk..",
        "...kggGggGggk...",
        "....kgGggGgk....",
        ".....kGggGk.....",
        "....kkvuuvkk....",
        "...ddkuuuukdd...",
        "..dddddddddddd..",
        "....dddddddd....",
    };

    private static readonly string[] Carrot =
    {
        ".kk..kk..kk.....",
        ".klk.klk.kGk.kk.",
        "..klkklkkgGkkGk.",
        "...kglkgkgGkGk..",
        "....kggggGGGk...",
        "...kkkkgGGkkk...",
        "..kvvvvkkuuuuk..",
        ".kvwvvvuuuuuuUk.",
        ".kvvvuuuuuuuUUk.",
        ".kUuuuuuuuUUUUk.",
        "..kvuUUuuuuUUk..",
        "..kvuuuuUUuUk...",
        "...kvuuuuuUUk...",
        "....kvUUuUUk....",
        ".....kvuUUk.....",
        "......kkkk......",
    };

    private static readonly string[] PumpkinGrowing =
    {
        "................",
        "................",
        "..kkk......kkk..",
        ".klllk....klllk.",
        "klggggk..kgggglk",
        "kggGGgkkkkgGGggk",
        ".kkkGGkGGkGGkkk.",
        "...kkkkggkkkk...",
        "....klgkkglk....",
        "..kkkkGkkGkkkk..",
        ".kllggkkkkggllk.",
        ".klgggGkkGggglk.",
        "..kgGGGkkGGGgk..",
        "...kkkkkkkkkk...",
        "..dddddddddddd..",
        "....dddddddd....",
    };

    private static readonly string[] Pumpkin =
    {
        "................",
        ".......kkk......",
        "......klGGk.....",
        "....kkkgGkkkk...",
        "..kkyyOkkOooOkk.",
        ".kyyyOyyooOooOk.",
        ".kywOyyooooOooOk",
        "kyyyOyoooooOoook",
        "kyyOyyoooooooOok",
        "kyoOyooOooOooOok",
        "koooOooOooOoOOOk",
        "koooOooOooOoOOOk",
        ".koooOoOooOOOOk.",
        ".kOooOOOOOOOOOk.",
        "..kkOOOkkOOOkk..",
        "....kkk..kkk....",
    };

    // after the pictures: static fields are set in the order they are written
    public static readonly Crop[] All =
    {
        new(2, 10, Draw(RadishGrowing, Radish)),
        new(4, 30, Draw(CarrotGrowing, Carrot)),
        new(6, 60, Draw(PumpkinGrowing, Pumpkin)),
    };

    private static ModImage Draw(string[] growing, string[] ripe)
    {
        var frames = new[] { Seed, Sprout, growing, ripe }.Select(rows =>
        {
            var px = new uint[16 * 16];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    px[y * 16 + x] = rows[y][x] switch      // 0xAABBGGRR
                    {
                        'k' => 0xff202818,
                        'G' => 0xff386820,
                        'g' => 0xff48a838,
                        'l' => 0xff60e090,
                        'R' => 0xff381890,
                        'r' => 0xff4030d8,
                        'p' => 0xff8880f8,
                        'w' => 0xfff8f8f8,
                        'O' => 0xff1850b8,
                        'o' => 0xff2088f0,
                        'y' => 0xff50c8f8,
                        'd' => 0xff284870,
                        'b' => 0xff386898,
                        't' => 0xff88c8e8,
                        'U' => 0xff702048,
                        'u' => 0xffb04080,
                        'v' => 0xffe480bc,
                        _ => 0u,
                    };
            return new ModImage(16, 16, px);
        }).ToArray();
        return ModImage.Strip(frames);
    }
}
