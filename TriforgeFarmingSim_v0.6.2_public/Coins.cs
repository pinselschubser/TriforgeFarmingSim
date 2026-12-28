using Triforge.Api;

namespace FarmingSim;

/// <summary>Harvest coins: the farm's own money, earned only by harvesting.</summary>
internal sealed class Coins
{
    private const int Most = 9999;
    private readonly ModFileData _file;
    private ModImage _number;
    private int _shown = -1;

    public Coins(ModFileData file) => _file = file;

    public int Amount
    {
        get => _file.Get("coins", 0);
        set => _file.Set("coins", Math.Clamp(value, 0, Most));
    }

    /// <summary>A gold coin with a sprout on it.</summary>
    public static readonly ModImage Picture = Pictures.From(
        "..kkkkk..",
        ".kwwyyyk.",
        "kwyyGyyok",
        "kwgGyGgok",
        "kyyggGyok",
        "kyyyGyyok",
        "kyyyGyyok",
        ".kyyyyok.",
        "..kkkkk..");

    /// <summary>The counter under the magic meter, once there is anything to count.</summary>
    public void Draw(bool farming)
    {
        if ((!farming && Amount == 0) || !Game.Graphics.IsHudShown) return;
        if (Amount != _shown) (_number, _shown) = (Pictures.Number(Amount.ToString()), Amount);
        Game.Graphics.DrawHud(Picture, 0, 18, 64);
        Game.Graphics.DrawHud(_number, 0, 29, 64);
    }
}
