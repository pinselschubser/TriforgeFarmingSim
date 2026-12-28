using Triforge.Api;

namespace FarmingSim;

/// <summary>A dug hole, and what grows in it.</summary>
/// <param name="Area">The overworld area.</param>
/// <param name="X">Tile x (16 px) from the area's top left.</param>
/// <param name="Y">Tile y.</param>
/// <param name="Ground">The map tile that was there before digging.</param>
/// <param name="Crop">Index in Crop.All, -1 for an empty hole.</param>
/// <param name="Sown">The day it was sown.</param>
internal readonly record struct Plot(int Area, int X, int Y, int Ground, int Crop, int Sown);

/// <summary>The plots of the game file played, kept as one line of text in the mod's file data.</summary>
internal sealed class Plots
{
    private const string Key = "plots";
    private readonly ModFileData _file;
    private readonly List<Plot> _list = new();
    private string _read = "";

    public Plots(ModFileData file) => _file = file;

    public IReadOnlyList<Plot> All
    {
        get
        {
            var saved = _file.Get(Key, "") ?? "";
            if (saved == _read) return _list;           // another file or a reload changes the text
            _read = saved;
            _list.Clear();
            foreach (var entry in saved.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = entry.Split(',').Select(int.Parse).ToArray();
                if (p[0] != (int)FarmShovel.Farmland) continue;    // farming is on the estate only
                _list.Add(new Plot(p[0], p[1], p[2], p[3], p[4], p[5]));
            }
            return _list;
        }
    }

    public Plot? At(int area, int x, int y)
    {
        foreach (var p in All)
            if (p.Area == area && p.X == x && p.Y == y) return p;
        return null;
    }

    public void Put(Plot plot)
    {
        Drop(plot.Area, plot.X, plot.Y);
        _list.Add(plot);
        Write();
    }

    public void Remove(Plot plot)
    {
        Drop(plot.Area, plot.X, plot.Y);
        Write();
    }

    private void Drop(int area, int x, int y)
    {
        _ = All;
        _list.RemoveAll(p => p.Area == area && p.X == x && p.Y == y);
    }

    private void Write()
    {
        _read = string.Join(';', _list.Select(p => $"{p.Area},{p.X},{p.Y},{p.Ground},{p.Crop},{p.Sown}"));
        _file.Set(Key, _read);
    }
}
