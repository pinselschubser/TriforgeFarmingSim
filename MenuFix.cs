using Triforge.Api;

namespace FarmingSim;

/// <summary>
/// With a bottle as the game's own selected item, opening the menu on its second page draws the bottle on top of it.
/// While a second-page item is in use, another first-page item is selected behind it.
/// </summary>
internal static class MenuFix
{
    public static void Update()
    {
        var m = Game.Memory;
        if (Game.Items.Mods.Equipped == null || m.submodule_index != 0 || m.main_module_index is not (7 or 9)) return;
        if (m.hud_cur_item != (int)ItemId.Bottle) return;

        var other = new[] { ItemId.Lamp, ItemId.Mushroom, ItemId.Flute, ItemId.Bow, ItemId.Boomerang, ItemId.Bombs }
            .FirstOrDefault(i => Game.Items[i].Has);
        if (other != default) m.hud_cur_item = (byte)other;
    }
}
