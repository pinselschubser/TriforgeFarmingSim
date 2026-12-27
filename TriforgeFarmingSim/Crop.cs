using Triforge.Api;

namespace FarmingSim;

/// <summary>The crops: days to ripen, rupees paid, and four pictures each (original pixel art).</summary>
internal sealed record Crop(int Days, int Rupees, ModImage Pictures)
{
    public static readonly Crop[] All =
    {
        new(2, 10, Draw(Radish)),
        new(4, 30, Draw(Carrot)),
        new(6, 60, Draw(Pumpkin)),
    };

    /// <summary>0 seed, 1 sprout, 2 growing, 3 ripe.</summary>
    public int Stage(int age) => age >= Days ? 3 : age <= 0 ? 0 : age * 2 < Days ? 1 : 2;

    // Each picture: 8 rows, drawn in the lower middle of the hole at double width (see Draw).
    private static string[] Seed => new[] {
        "........", "........", "........", "........", "..s..s..", "........", "...s....", "........" };
    private static string[] Sprout => new[] {
        "........", "........", "........", "........", "..g..g..", "...gg...", "...d....", "........" };
    private static string[] Leaves => new[] {
        "........", "........", "..g..g..", ".gGggGg.", "..gGGg..", "...dd...", "...dd...", "........" };
    private static string[] Radish => new[] {
        "..g..g..", "..gGGg..", "...GG...", "..rrrr..", ".rwrrrr.", ".rrrrrr.", "..rrrr..", "...rr..." };
    private static string[] Carrot => new[] {
        ".g.gg.g.", "..gGGg..", "...GG...", ".oooooo.", ".owoooo.", "..oooo..", "...oo...", "...oo..." };
    private static string[] Pumpkin => new[] {
        "....G...", "...GG...", ".oOooOo.", "oOooooOo", "oOwoooOo", "oOooooOo", "oOooooOo", ".oOooOo." };

    private static ModImage Draw(string[] ripe)
    {
        var stages = new[] { Seed, Sprout, Leaves, ripe };
        var frames = stages.Select(rows =>
        {
            var px = new uint[16 * 16];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    uint color = rows[y][x] switch      // 0xAABBGGRR
                    {
                        's' => 0xff90d8f8, 'g' => 0xff40c060, 'G' => 0xff208038, 'd' => 0xff205070,
                        'r' => 0xff4030d8, 'o' => 0xff2090f0, 'O' => 0xff1868c0, 'w' => 0xfff8f8f8, _ => 0u,
                    };
                    for (int dy = 0; dy < 2; dy++)      // each letter is a 2 x 2 block
                        for (int dx = 0; dx < 2; dx++)
                            px[(y * 2 + dy) * 16 + x * 2 + dx] = color;
                }
            return new ModImage(16, 16, px);
        }).ToArray();
        return ModImage.Strip(frames);
    }
}
