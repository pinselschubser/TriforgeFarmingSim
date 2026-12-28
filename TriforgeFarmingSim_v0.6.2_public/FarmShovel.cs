using Triforge.Api;

namespace FarmingSim;

/// <summary>The golden shovel: digs and fills farm holes on Uncle's estate, and nowhere else.</summary>
internal sealed class FarmShovel : ModItemType
{
    public const AreaId Farmland = AreaId.LinksHouseWest;   // Uncle's Estate West

    private readonly Action<Facing> _dig;
    private ModImage _icon;

    public FarmShovel(Action<Facing> dig) => _dig = dig;

    public override string Id => "FarmShovel";
    public override string Name => "FARM".PadRight(8) + "SHOVEL";   // two lines of 8 letters
    public override int Cooldown => 0;      // the swing itself keeps Link busy

    // the game's own shovel icon from the player's game data, turned to gold
    public override ModImage Icon => _icon ??= Game.Items[ItemId.Flute].IconAt(1, fromGameData: true).Recolor(Gold);

    public override void Use(ItemUse use)
    {
        if (use.Button == Buttons.Y) _dig(use.Facing);
    }

    private static uint Gold(uint c)     // 0xAABBGGRR
    {
        uint light = ((c & 0xff) * 3 + (c >> 8 & 0xff) * 6 + (c >> 16 & 0xff)) / 10;
        return light < 48 ? c : light < 112 ? 0xff1878b0 : light < 184 ? 0xff30c0f0 : 0xffa8f0f8;
    }

    // ------------------------------------------------------------------ the shovel in Link's hands

    private const int GameShovel = 21;              // the game's number for using its shovel
    private const int Chars = 0x09, Palette = 1;    // the tile and colours the game draws the shovel with

    /// <summary>Starts the game's own swing: its animation, sounds and dirt.</summary>
    public static void Swing() => Game.Memory.current_item_active = GameShovel;

    /// <summary>Draws a golden copy over the shovel the game has just drawn.</summary>
    public static void Tint()
    {
        var m = Game.Memory;
        for (int e = 0; e < 128; e++)
        {
            int at = 0x800 + e * 4;
            int flags = m.Byte(at + 3), size = m.Get_bytewise_extended_oam(e);
            if (m.Byte(at) == 0 && m.Byte(at + 1) == 0) continue;
            if (m.Byte(at + 2) != Chars || (flags & 1) != 0 || (flags >> 1 & 7) != Palette) continue;
            int x = m.Byte(at) | (size & 1) << 8, y = m.Byte(at + 1);
            if (x >= 256) x -= 512;
            if (y >= 0xF0) continue;
            int left = Game.Camera.X + x, top = Game.Camera.Y + y;
            if (Math.Abs(left - Game.Link.X) > 24 || Math.Abs(top - Game.Link.Y) > 32) continue;

            var picture = Game.Graphics.SpriteChars(Chars, (size & 2) != 0 ? 16 : 8, Palette, (flags & 0x40) != 0);
            Game.Graphics.DrawWorldInFront(picture.Recolor(Gold), 0, left, top);
        }
    }
}
