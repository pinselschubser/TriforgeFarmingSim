using Triforge.Api;

namespace FarmingSim;

/// <summary>The man by Link's house who hands out the shovel, once Zelda is safe.</summary>
internal sealed class Farmer
{
    private const string Given = "shovelFromFarmer";
    private readonly ModFileData _file;
    private Person _man;

    public Farmer(ModFileData file) => _file = file;

    public void Update()
    {
        if (Game.World.IsIndoors || Game.World.ModWorld != null) return;
        KeepTheFluteBuried();
        if (Game.World.Area != AreaId.LinksHouse || Game.Story.Progress < StoryProgress.ZeldaRescued) return;
        if (Game.Memory.main_module_index != 9 || Game.Memory.submodule_index != 0) return;
        if (_man is { Exists: true }) return;

        var (x, y) = Spot();
        _man = Game.Actors.Spawn(PersonId.BottleVendor, x, y);
        if (_man == null) return;           // no free slot: tried again next frame
        _man.LooksAtLink = true;
        _man.Talked.Subscribe(Talk);
    }

    /// <summary>Open floor a few steps from where Link comes out of his house.</summary>
    private static (int X, int Y) Spot()
    {
        var door = Game.World.Exits[RoomId.LinksHouse].Values;    // [4] Link's y, [5] Link's x, world pixels
        int area = (int)AreaId.LinksHouse;
        int doorX = (door[5] - (area & 7) * 512) >> 4, doorY = (door[4] - ((area & 0x3F) >> 3) * 512) >> 4;
        var map = Game.World.Overworld;
        foreach (var (dx, dy) in new[] { (3, 1), (-3, 1), (3, 2), (-3, 2), (4, 1), (-4, 1), (2, 3), (-2, 3) })
        {
            int tx = doorX + dx, ty = doorY + dy;
            if ((uint)tx >= 64 || (uint)ty >= 64) continue;
            if (map.Map16Behaviors(map.GetTile(tx, ty)).Any(b => b != 0)) continue;
            return At(tx, ty);
        }
        return At(doorX + 3, doorY + 1);    // no plain floor found: better there than nowhere

        (int, int) At(int tx, int ty) => ((area & 7) * 512 + tx * 16, ((area & 0x3F) >> 3) * 512 + ty * 16);
    }

    private void Talk()
    {
        _man.FaceLink();
        if (!Game.Items[ItemId.Flute].Has)
        {
            Game.Items[ItemId.Flute].Give(1);       // level 1 of this slot is the shovel
            _file.Set(Given, true);
            Game.Sound.PlayEffect(SoundEffect.Pop);
            Game.Texts.Show("Take my shovel! Dig soft ground, then sow magic powder in the hole.");
        }
        else
            Game.Texts.Show("Sow magic powder in a hole and press A when it is ripe. Dig a hole again to fill it.");
    }

    /// <summary>With an early shovel the flute could be dug up before its boy asks for it: it stays buried until then.</summary>
    private void KeepTheFluteBuried()
    {
        if (Game.World.Area != AreaId.HauntedGrove || !_file.Get(Given, false)) return;
        if (Game.Story.SideQuests.HasFlag(SideQuests.ShovelGiven)) return;
        foreach (var flute in Game.Actors.Ancillas.Where(a => a.Id == AncillaId.Flute).ToList())
            flute.Remove();
    }
}
