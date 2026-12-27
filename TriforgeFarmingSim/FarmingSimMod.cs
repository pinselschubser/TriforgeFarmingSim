using Triforge.Api;

namespace FarmingSim;

public sealed class FarmingSimMod : Mod
{
    public override string Id => "FarmingSim";          // never change once shared: saves are stored under it
    public override string Name => "Farming Sim";
    public override Version Version => new(0, 1, 0);
    public override string Author => "pinselschubser";
    public override string Website => "https://github.com/pinselschubser/TriforgeFarmingSim";
    public override string Description =>
        "Grow crops in holes you dig. After rescuing Zelda, get a shovel from the man by Link's house, " +
        "sow with magic powder, then harvest for rupees.";
    public override string[] Dependencies => new[] { "LivingWorld>=2.1.1", "KeepTheShovel>=1.1.1" };

    // Nothing is decided by the server: each player's farm lives in that player's game file.
    public override void LoadServer(ModServer server) { }

    // Plots are written to the file data as soon as they change, so there is nothing to add here.
    public override void OnSaving(ModFileData data) { }

    public override void Load(ModContext context)
    {
        var plots = new Plots(context.FileData);
        var farm = new Farm(plots);
        var farmer = new Farmer(context.FileData);

        Game.Events.Input.Read.Subscribe(farm.Input);
        Game.Events.Player.ItemUsing.Subscribe(farm.ItemUsing);
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            farm.Update();
            farmer.Update();
        });
    }
}
