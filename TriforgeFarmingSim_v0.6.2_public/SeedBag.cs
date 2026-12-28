using Triforge.Api;

namespace FarmingSim;

/// <summary>The seed bag: an item on the mods' page of the item menu, holding the kind of seed chosen there.</summary>
internal sealed class SeedBag : ModItemType
{
    private const string Key = "seed";
    private const int ItemMenu = 14, ItemMenuOpen = 1;      // main module, submodule
    // where the game puts its list of bottles
    private const int PanelX = 168, PanelY = 88, PanelW = 80, PanelH = 82, RowH = 26;

    private static readonly string[] Names = { "RADISH", "CARROT", "PUMPKIN" };

    private readonly ModFileData _file;
    private readonly Action<Facing> _sow;
    private ModImage[] _icons, _panels;
    private Buttons _before;

    public SeedBag(ModFileData file, Action<Facing> sow) => (_file, _sow) = (file, sow);

    public override string Id => "SeedBag";
    public override string Name => Names[Selected].PadRight(8) + "SEEDS";    // two lines of 8 letters
    public override int Cooldown => 30;

    public int Selected
    {
        get => Math.Clamp(_file.Get(Key, 0), 0, Crop.All.Length - 1);
        private set => _file.Set(Key, value);
    }

    private ModImage[] Icons => _icons ??= Crop.All.Select(c => c.Pictures.Crop(48, 0, 16, 16)).ToArray();

    public override ModImage Icon => Icons[Selected];

    public override void Use(ItemUse use) => _sow(use.Facing);

    // ------------------------------------------------------------------ choosing, as with the bottles

    private bool Highlighted =>
        Game.Memory.main_module_index == ItemMenu && Game.Memory.submodule_index == ItemMenuOpen
        && Game.Items.Mods.Equipped == this;

    public void Input(InputArgs e)
    {
        var held = e.Held;
        var pressed = held & ~_before;          // kept here: the buttons are taken from the game below
        _before = held;
        if (!Highlighted) return;

        int step = (pressed & Buttons.Down) != 0 ? 1 : (pressed & Buttons.Up) != 0 ? Crop.All.Length - 1 : 0;
        if (step != 0)
        {
            Selected = (Selected + step) % Crop.All.Length;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        e.Held &= ~(Buttons.Up | Buttons.Down);
    }

    public void DrawMenu()
    {
        if (!Highlighted) return;
        _panels ??= Enumerable.Range(0, Crop.All.Length).Select(Panel).ToArray();
        Game.Graphics.DrawHud(_panels[Selected], 0, PanelX, PanelY);
    }

    /// <summary>The list of crops with one row marked.</summary>
    private ModImage Panel(int marked)
    {
        var px = new uint[PanelW * PanelH];
        for (int y = 0; y < PanelH; y++)
            for (int x = 0; x < PanelW; x++)
            {
                bool edge = x < 2 || y < 2 || x >= PanelW - 2 || y >= PanelH - 2;
                int row = (y - 2) / RowH;
                px[y * PanelW + x] = edge ? 0xfff8f8f8 : row == marked && y >= 2 ? 0xff805830 : 0xff181008;    // 0xAABBGGRR
            }
        for (int i = 0; i < Crop.All.Length; i++)
        {
            Paste(px, Icons[i], 4, 2 + i * RowH + 5);
            Paste(px, ModImage.Text(Names[i], 0xfff8f8f8, false), 21, 2 + i * RowH + 8);
        }
        return new ModImage(PanelW, PanelH, px);
    }

    private static void Paste(uint[] target, ModImage image, int left, int top)
    {
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
            {
                uint c = image.GetPixel(x, y);
                int tx = left + x, ty = top + y;
                if (c != 0 && tx < PanelW && ty < PanelH) target[ty * PanelW + tx] = c;
            }
    }
}
