using Triforge.Api;

namespace FarmingSim;

public sealed class FarmingSimMod : Mod
{
    public override string Id => "FarmingSim";          // never change once shared: saves are stored under it
    public override string Name => "Farming Sim";
    public override Version Version => new(0, 6, 2);
    public override string Author => "pinselschubser";
    public override string Website => "https://github.com/pinselschubser/TriforgeFarmingSim";
    public override string Description =>
        "Grow crops in holes you dig. After rescuing Zelda, get tools and seeds from the farmer in the West Woods, " +
        "farm your uncle's estate for harvest coins.";
    public override string[] Dependencies => new[] { "LivingWorld>=2.1.1" };

    // Nothing is decided by the server: each player's farm lives in that player's game file.
    public override void LoadServer(ModServer server) { }

    // Plots are written to the file data as soon as they change, so there is nothing to add here.
    public override void OnSaving(ModFileData data) { }

    public override void Load(ModContext context)
    {
        MapChanges.Apply();

        var plots = new Plots(context.FileData);
        var stock = new SeedStock(context.FileData);
        var coins = new Coins(context.FileData);
        var farm = new Farm(plots, stock, coins, context.Log);
        var shovel = context.RegisterItem(new FarmShovel(farm.Dig));
        var seeds = Seeds.Register(context, stock, farm.Sow);
        var farmer = new Farmer(context, shovel, seeds, stock);

        Game.Events.Input.Read.Subscribe(farm.Input);
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            farm.Update();
            farmer.Update();
            MenuFix.Update();
            coins.Draw(Game.Items.Mods.Has(shovel));
            MapChanges.Update(context.Log);
        });
    }
}
