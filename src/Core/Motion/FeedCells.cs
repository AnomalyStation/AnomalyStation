using System.Globalization;
using System.Linq;
using System.Text;

namespace Anomaly.Core.Motion;

/// <summary>
/// DEVIATION(DV1109): the tiles a camera's screen shows, as the text its window's data carries. Each level is one rectangle of bits:
/// <c>z,x,y,width,height:BASE64;</c>, so 15 tiles of sight on several levels stay well under the byte cap of a window's string.
/// </summary>
public static class FeedCells
{
    public static string Encode(IEnumerable<(int X, int Y, int Z)> cells)
    {
        var text = new StringBuilder();
        foreach (var level in cells.GroupBy(c => c.Z))
        {
            int x1 = level.Min(c => c.X), y1 = level.Min(c => c.Y), w = level.Max(c => c.X) - x1 + 1, h = level.Max(c => c.Y) - y1 + 1;
            var bits = new byte[(w * h + 7) / 8];
            foreach (var (x, y, _) in level)
            {
                int i = (y - y1) * w + x - x1;
                bits[i >> 3] |= (byte)(1 << (i & 7));
            }
            text.Append(CultureInfo.InvariantCulture, $"{level.Key},{x1},{y1},{w},{h}:").Append(Convert.ToBase64String(bits)).Append(';');
        }
        return text.ToString();
    }

    // a screen shows no more tiles each way than this: a text that names more is no server's
    private const int MaxSide = 255;

    /// <summary>The tiles of <paramref name="text"/>; empty for a missing, cut or malformed one, or one that leaves the map.</summary>
    public static HashSet<(int X, int Y, int Z)> Decode(string text, MapCells map)
    {
        var cells = new HashSet<(int, int, int)>();
        if (string.IsNullOrEmpty(text) || text[^1] != ';')
            return cells;
        foreach (string level in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = level.IndexOf(':');
            string[] head = colon < 0 ? Array.Empty<string>() : level[..colon].Split(',');
            var n = new int[5];
            bool good = head.Length == 5;
            for (int i = 0; good && i < 5; i++)
                good = int.TryParse(head[i], i is 1 or 2 ? NumberStyles.AllowLeadingSign : NumberStyles.None, CultureInfo.InvariantCulture, out n[i]) && (i is 1 or 2 || n[i] >= 1);
            (int z, int x1, int y1, int w, int h) = (n[0], n[1], n[2], n[3], n[4]);
            if (!good || w > MaxSide || h > MaxSide || Math.Max(Math.Abs((long)x1), Math.Abs((long)y1)) > int.MaxValue / 2 || !map.Holds(x1, y1, z) || !map.Holds(x1 + w - 1, y1 + h - 1, z))
                return new();
            var bits = new byte[(w * h + 7) / 8];
            if (!Convert.TryFromBase64String(level[(colon + 1)..], bits, out int read) || read != bits.Length)
                return new();
            for (int i = 0; i < w * h; i++)
                if ((bits[i >> 3] & (1 << (i & 7))) != 0)
                    cells.Add((x1 + i % w, y1 + i / w, z));
        }
        return cells;
    }
}
