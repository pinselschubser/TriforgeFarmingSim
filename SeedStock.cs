using Triforge.Api;

namespace FarmingSim;

/// <summary>How many seeds of each crop the game file holds.</summary>
internal sealed class SeedStock
{
    public const int Most = 99;
    private readonly ModFileData _file;

    public SeedStock(ModFileData file) => _file = file;

    public int this[int crop]
    {
        get => _file.Get("stock" + crop, 0);
        set => _file.Set("stock" + crop, Math.Clamp(value, 0, Most));
    }

    /// <summary>A seed costs half of what its grown crop pays.</summary>
    public static int Price(int crop) => Crop.All[crop].Rupees / 2;
}
