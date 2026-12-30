using System.IO;
using System.Linq;
using System.Text.Json;
using Anomaly.Client.Shared.Icons;
using Anomaly.Shapes;

namespace Anomaly.Tools.Shapes;

/// <summary>Reads the converted icons (godot/assets/tg/icons, made by tools/Anomaly.Tools.Icons) and writes the table of their drawn pixels.</summary>
public static class PictureMaker
{
    // What nobody aims at in the world as a flat picture: people are hit by their body parts, floors and walls by their tile.
    private static readonly string[] Left = { "area", "blanks", "hud", "map_icons", "mob/actions", "mob/augmentation", "mob/clothing", "mob/huds", "mob/human", "mob/inhands", "runtime", "testing", "turf", "ui", "ui_icons" };

    /// <summary>The table for the icons under <paramref name="folder"/> (godot/assets/tg) and for the pictures that greyscale configs make of them (a carp, a pony).</summary>
    public static byte[] MakeTable(string folder)
    {
        List<(string Icon, int Width, int Height, IReadOnlyList<(string State, PictureMask Mask)> States)> icons = Directory.EnumerateFiles(Path.Combine(folder, "icons"), "*.json", SearchOption.AllDirectories)
            .Select(file => (File: file, Icon: Path.GetRelativePath(folder, file).Replace('\\', '/')))
            .Where(f => !Left.Any(l => f.Icon.StartsWith($"icons/{l}/", StringComparison.Ordinal)))
            .OrderBy(f => f.Icon, StringComparer.Ordinal)
            .AsParallel().AsOrdered()
            .Select(f => Read(f.File, Path.ChangeExtension(f.Icon, ".dmi")))
            .ToList();
        var known = icons.ToDictionary(i => i.Icon, StringComparer.Ordinal);
        foreach (string file in Directory.EnumerateFiles(Path.Combine(folder, "gags"), "*.json").Order(StringComparer.Ordinal)) // (its subfolders: what is worn and held)
        {
            using JsonDocument config = JsonDocument.Parse(File.ReadAllText(file));
            if (config.RootElement.ValueKind != JsonValueKind.Object || !known.TryGetValue(config.RootElement.GetProperty("icon_file").GetString(), out var icon))
                continue;
            var parts = icon.States.ToDictionary(s => s.State, s => s.Mask, StringComparer.Ordinal);
            var states = config.RootElement.GetProperty("states").EnumerateObject()
                .Select(s => (s.Name, Over(LayersOf(s.Value).Select(l => parts.GetValueOrDefault(l)).Where(m => m != null).ToList()))).Where(s => s.Item2 != null).ToList();
            icons.Add((PictureTable.Composed + config.RootElement.GetProperty("type").GetString(), icon.Width, icon.Height, states));
        }
        return PictureTable.Write(icons);
    }

    // The icon states a composed one lays over each other, groups included.
    private static IEnumerable<string> LayersOf(JsonElement layers)
        => layers.EnumerateArray().SelectMany(l => l.ValueKind == JsonValueKind.Array ? LayersOf(l) : l.TryGetProperty("icon_state", out JsonElement state) ? [state.GetString()] : []);

    private static PictureMask Over(List<PictureMask> masks)
    {
        if (masks.Count == 0)
            return null;
        PictureMask first = masks[0];
        var bits = new byte[(first.Dirs * first.Width * first.Height + 7) / 8];
        for (int dir = 0; dir < first.Dirs; dir++)
            for (int y = 0; y < first.Height; y++)
                for (int x = 0; x < first.Width; x++)
                    if (masks.Any(m => m.Seen(Math.Min(dir, m.Dirs - 1), x, y)))
                    {
                        int bit = (dir * first.Height + y) * first.Width + x;
                        bits[bit >> 3] |= (byte)(1 << (bit & 7));
                    }
        return new PictureMask(first.Width, first.Height, first.Dirs, bits);
    }

    private static (string, int, int, IReadOnlyList<(string, PictureMask)>) Read(string file, string icon)
    {
        IconSheet sheet = IconSheet.Parse(File.ReadAllText(file), PngDecoder.Decode(File.ReadAllBytes(Path.ChangeExtension(file, ".png"))));
        return (icon, sheet.Width, sheet.Height, sheet.States.Select(s => s.Name).Distinct().Select(name => (name, MaskOf(sheet, name))).ToList());
    }

    private static PictureMask MaskOf(IconSheet sheet, string name)
    {
        sheet.TryGetState(name, out IIconState state);
        var bits = new byte[(state.Dirs * sheet.Width * sheet.Height + 7) / 8];
        for (int dir = 0; dir < state.Dirs; dir++)
            for (int frame = 0; frame < state.Frames; frame++)
            {
                Raster picture = state.Get(dir, frame);
                for (int y = 0; y < picture.Height; y++)
                    for (int x = 0; x < picture.Width; x++)
                        if (BoxMaker.Alpha(picture, x, y) >= BoxMaker.Seen)
                        {
                            int bit = (dir * sheet.Height + y) * sheet.Width + x;
                            bits[bit >> 3] |= (byte)(1 << (bit & 7));
                        }
            }
        return new PictureMask(sheet.Width, sheet.Height, state.Dirs, bits);
    }
}
