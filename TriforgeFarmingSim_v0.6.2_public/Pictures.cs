using Triforge.Api;

namespace FarmingSim;

/// <summary>Small pictures written as rows of letters, and outlined numbers.</summary>
internal static class Pictures
{
    public static ModImage From(params string[] rows)
    {
        int w = rows[0].Length, h = rows.Length;
        var px = new uint[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = rows[y][x] switch      // 0xAABBGGRR
                {
                    'W' => 0xfff8f8f8, 'w' => 0xffa8f0f8, 'y' => 0xff30c0f0, 'o' => 0xff1878b0,
                    'g' => 0xff48b058, 'G' => 0xff287038, 'k' => 0xff181418, _ => 0u,
                };
        return new ModImage(w, h, px);
    }

    // 5 x 7 figures, '#' inked
    private static readonly Dictionary<char, string> Glyphs = new()
    {
        ['+'] = "..... ..#.. ..#.. ##### ..#.. ..#.. .....",
        ['0'] = ".###. #...# #...# #...# #...# #...# .###.",
        ['1'] = "..#.. .##.. ..#.. ..#.. ..#.. ..#.. .###.",
        ['2'] = ".###. #...# ....# ...#. ..#.. .#... #####",
        ['3'] = "####. ....# ....# .###. ....# ....# ####.",
        ['4'] = "...#. ..##. .#.#. #..#. ##### ...#. ...#.",
        ['5'] = "##### #.... ####. ....# ....# #...# .###.",
        ['6'] = ".###. #.... #.... ####. #...# #...# .###.",
        ['7'] = "##### ....# ...#. ..#.. .#... .#... .#...",
        ['8'] = ".###. #...# #...# .###. #...# #...# .###.",
        ['9'] = ".###. #...# #...# .#### ....# ....# .###.",
    };

    /// <summary>A number in white with a dark outline.</summary>
    public static ModImage Number(string text)
    {
        int w = text.Length * 6 + 1, h = 9;
        var rows = Enumerable.Range(0, h).Select(_ => new string('.', w).ToCharArray()).ToArray();
        for (int i = 0; i < text.Length; i++)
        {
            var glyph = Glyphs[text[i]].Split(' ');
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 5; x++)
                    if (glyph[y][x] == '#') rows[y + 1][i * 6 + x + 1] = 'W';
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (rows[y][x] != '.') continue;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (y + dy >= 0 && y + dy < h && x + dx >= 0 && x + dx < w && rows[y + dy][x + dx] == 'W')
                            rows[y][x] = 'k';
            }
        return From(rows.Select(r => new string(r)).ToArray());
    }
}
