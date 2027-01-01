using System.Globalization;
using System.Linq;

namespace Anomaly.Client.Shared.World;

/// <summary>What a picture stored in the props' atlas is, for its figures.</summary>
public enum AtlasKind : byte
{
    /// <summary>A thing's picture, one of its directions, or a plain colour.</summary>
    Flat,

    /// <summary>A frame of an animation, a flick or a door's move.</summary>
    Frame,

    /// <summary>A 3D model's own texture, or the frame cut from it.</summary>
    Model,

    /// <summary>A copy of a model's texture in another colour.</summary>
    ModelColored,

    /// <summary>An emission mask.</summary>
    Glow,
}

/// <summary>
/// How full the props' atlas is, and how much of it is in use. The renderer marks what its batches show (<see cref="Mark"/>), a batch a frame; pictures that
/// were added together (a thing's directions, an animation's frames) are in use together.
/// </summary>
public sealed class AtlasUse(AtlasBuilder atlas)
{
    /// <summary>How long after it was last seen in a batch a picture counts as in use, in seconds.</summary>
    public const double Window = 300;

    private static readonly string[] Names = { "flat pictures", "animation frames", "model textures", "colored copies", "glow masks" };

    private double[] _seen = Array.Empty<double>(); // by the first id of what was added together

    /// <summary>A batch shows picture <paramref name="id"/> at <paramref name="now"/> (seconds).</summary>
    public void Mark(int id, double now)
    {
        if (id < 0 || id >= atlas.Entries.Count)
            return;
        int first = atlas.FirstOf(id), had = _seen.Length;
        if (first >= had)
        {
            Array.Resize(ref _seen, Math.Max(first + 1, had * 2));
            Array.Fill(_seen, double.NegativeInfinity, had, _seen.Length - had);
        }
        _seen[first] = now;
    }

    /// <summary>
    /// By <see cref="AtlasKind"/>: how many pictures are stored and how many pages they cover, with their borders, and how much of that was seen at
    /// <paramref name="since"/> or later. Pictures of the same pixels are one, of the kind that came first.
    /// </summary>
    public (int Stored, double Pages, int Used, double UsedPages)[] Count(double since)
    {
        var used = new bool[atlas.Places.Count];
        for (int id = 0; id < atlas.Entries.Count; id++)
        {
            int first = atlas.FirstOf(id);
            if (first >= _seen.Length || _seen[first] < since)
                continue;
            (int picture, int mask) = atlas.PlacesOf(id);
            if (picture >= 0)
                used[picture] = true;
            if (mask >= 0)
                used[mask] = true;
        }
        var counts = new (int Stored, double Pages, int Used, double UsedPages)[Names.Length];
        for (int i = 0; i < used.Length; i++)
        {
            (AtlasKind kind, int pixels) = atlas.Places[i];
            double pages = pixels / ((double)AtlasBuilder.AtlasWidth * AtlasBuilder.PageHeight);
            ref var count = ref counts[(int)kind];
            count.Stored++;
            count.Pages += pages;
            if (used[i])
            {
                count.Used++;
                count.UsedPages += pages;
            }
        }
        return counts;
    }

    /// <summary>The figures at <paramref name="now"/> in two lines: the whole atlas, and by kind.</summary>
    public (string Whole, string Kinds) Lines(double now, int maxPages)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        var counts = Count(now - Window);
        string whole = string.Create(c, $"atlas {atlas.Pages.Count} of {maxPages} pages, {counts.Sum(k => k.Pages):0.00} covered   pictures {counts.Sum(k => k.Stored)} (ids {atlas.Entries.Count})   ")
            + string.Create(c, $"used in the last {Window / 60:0} min {counts.Sum(k => k.Used)}, {counts.Sum(k => k.UsedPages):0.00} pages");
        string kinds = string.Join("   ", counts.Select((k, i) => string.Create(c, $"{Names[i]} {k.Used}/{k.Stored} ({k.UsedPages:0.00}/{k.Pages:0.00})")));
        return (whole, kinds);
    }
}
