using Triforge.Api;

namespace FarmingSim;

/// <summary>The farmer before his house in the West Woods: tools on the first visit, then seeds for sale.</summary>
internal sealed class Farmer
{
    private const string Given = "shovelFromFarmer", Starter = "starterSeeds";
    private const int StarterRadishes = 3;
    // grass beside the path to his door (16-pixel tiles from the area's top left)
    private const int TileX = 12, TileY = 23;
    private static readonly string[] Kinds = { "Radish", "Carrot", "Pumpkin" };

    private readonly ModContext _context;
    private readonly ModFileData _file;
    private readonly Seeds[] _seeds;
    private readonly SeedStock _stock;
    private readonly FarmShovel _shovel;
    private string _lastState = "";
    private Func<bool> _next;       // the next thing he says, once the box can open
    private Person _man;

    public Farmer(ModContext context, FarmShovel shovel, Seeds[] seeds, SeedStock stock) =>
        (_context, _file, _shovel, _seeds, _stock) = (context, context.FileData, shovel, seeds, stock);

    public void Update()
    {
        if (Game.World.IsIndoors || Game.World.ModWorld != null) return;
        TakeBackEarlyShovel();
        if (Game.World.Area != AreaId.WestWoods)
        {
            _next = null;
            return;
        }
        if (Game.Memory.main_module_index != 9 || Game.Memory.submodule_index != 0) return;
        if (_next is { } say && say() && _next == say) _next = null;
        if (Game.Story.Progress < StoryProgress.ZeldaRescued)
        {
            Report($"farmer waits: story step is {Game.Story.Progress}, needs ZeldaRescued");
            return;
        }
        if (_man is { Exists: true }) return;

        int area = (int)AreaId.WestWoods;
        int x = (area & 7) * 512 + TileX * 16, y = ((area & 0x3F) >> 3) * 512 + TileY * 16;
        _man = Game.Actors.Spawn(PersonId.BottleVendor, x, y);
        if (_man == null)
        {
            Report("farmer not placed: the game had no free sprite slot");
            return;                         // tried again next frame
        }
        _man.LooksAtLink = true;
        _man.Talked.Subscribe(Talk);
        Report($"farmer placed at {x},{y}");
    }

    /// <summary>Writes to mods.log, once per change.</summary>
    private void Report(string state)
    {
        if (state == _lastState) return;
        _lastState = state;
        _context.Log(state);
    }

    private void Talk()
    {
        _man.FaceLink();
        if (_next != null) return;

        bool newShovel = !Game.Items.Mods.Has(_shovel);
        if (newShovel) Game.Items.Mods.Give(_shovel);
        var missing = _seeds.Where(s => !Game.Items.Mods.Has(s)).ToList();
        missing.ForEach(Game.Items.Mods.Give);
        bool starter = !_file.Get(Starter, false);
        if (starter)
        {
            _file.Set(Starter, true);
            _stock[0] += StarterRadishes;
        }

        if (newShovel || starter || missing.Count > 0)
        {
            Game.Sound.PlayEffect(SoundEffect.ItemGet);
            Game.Texts.Show("Take this farm shovel and some radish seeds! Dig on your uncle's estate to the west.");
        }
        else
            Ask("Seeds! Radish 5, carrot 15, pumpkin 30 rupees. Want some?", new[] { "Buy", "No thanks" }, a =>
            {
                if (a == 0) Ask("Which seeds?", Kinds, HowMany);
            });
    }

    private void HowMany(int crop) =>
        Ask($"{Kinds[crop]} seeds, {SeedStock.Price(crop)} rupees each.", new[] { "One", "Five", "None" }, a =>
        {
            if (a < 2) Buy(crop, a == 0 ? 1 : 5);
        });

    private void Buy(int crop, int count)
    {
        int cost = SeedStock.Price(crop) * count;
        string answer;
        if (_stock[crop] + count > SeedStock.Most)
            answer = "You cannot carry that many.";
        else if (Game.Link.Rupees < cost)
            answer = $"That costs {cost} rupees. You do not have enough.";
        else
        {
            Game.Link.Rupees -= cost;
            _stock[crop] += count;
            Game.Sound.PlayEffect(SoundEffect.ItemGet);
            answer = "Here you go. Happy farming!";
        }
        _next = () =>
        {
            Game.Texts.Show(answer);
            return true;
        };
    }

    private void Ask(string question, string[] answers, Action<int> answered) =>
        _next = () => Game.Texts.Ask(question, answers, answered);

    /// <summary>Earlier versions handed out the game's own shovel: given back, so the flute quest runs as it should.</summary>
    private void TakeBackEarlyShovel()
    {
        if (!_file.Get(Given, false) || !Game.World.IsPlaying) return;
        _file.Set(Given, false);
        if (Game.Items[ItemId.Flute].Level == 1 && !Game.Story.SideQuests.HasFlag(SideQuests.ShovelGiven))
            Game.Items[ItemId.Flute].Level = 0;
    }
}
