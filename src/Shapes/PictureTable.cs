using System.Collections.Concurrent;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Anomaly.Shapes;

/// <summary>The pixels of an icon state that are drawn in any of its frames, for each of its directions: the hit shape of a thing drawn as a flat picture.</summary>
public sealed class PictureMask(int width, int height, int dirs, byte[] bits)
{
    public int Width { get; } = width;

    public int Height { get; } = height;

    /// <summary>1, 4 or 8, in a dmi's own order (south, north, east, west, then the diagonals).</summary>
    public int Dirs { get; } = dirs;

    internal byte[] Bits { get; } = bits;

    private readonly (int First, int Last)?[] _rows = new (int, int)?[dirs], _columns = new (int, int)?[dirs];

    /// <summary>The lowest and the highest row with a drawn pixel, counted from the bottom; -1 and -1 for a picture with none.</summary>
    public (int First, int Last) Rows(int dir)
    {
        if (_rows[dir] is { } known)
            return known;
        int first = -1, last = -1;
        for (int row = 0; row < Height; row++)
            for (int x = 0; x < Width; x++)
                if (Seen(dir, x, Height - 1 - row))
                {
                    first = first < 0 ? row : first;
                    last = row;
                    break;
                }
        _rows[dir] = (first, last);
        return (first, last);
    }

    /// <summary>The leftmost and the rightmost column with a drawn pixel; -1 and -1 for a picture with none.</summary>
    public (int First, int Last) Columns(int dir)
    {
        if (_columns[dir] is { } known)
            return known;
        int first = -1, last = -1;
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (Seen(dir, x, y))
                {
                    first = first < 0 ? x : first;
                    last = x;
                    break;
                }
        _columns[dir] = (first, last);
        return (first, last);
    }

    /// <summary>Whether a pixel is drawn; <paramref name="y"/> counts from the top, and outside the picture nothing is.</summary>
    public bool Seen(int dir, int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
            return false;
        int bit = (dir * Height + y) * Width + x;
        return (Bits[bit >> 3] & 1 << (bit & 7)) != 0;
    }
}

/// <summary>
/// The drawn pixels of tg's icons (Generated/PictureShapes.bin, made by tools/Anomaly.Tools.Shapes): the server reads no picture while it runs (D104), but must know
/// what a shot at a flat picture meets and how high and wide a creature is. Clothes, things in hands, floors and the interface are not in it. An icon is unpacked when
/// it is first asked for.
/// </summary>
public sealed class PictureTable
{
    private readonly Dictionary<string, ArraySegment<byte>> _packed = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Dictionary<string, PictureMask>> _icons = new(StringComparer.Ordinal);

    private static readonly Lazy<PictureTable> Embedded = new(() =>
    {
        using Stream stream = typeof(PictureTable).Assembly.GetManifestResourceStream("Anomaly.Shapes.PictureShapes.bin");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return new PictureTable(bytes);
    });

    /// <summary>The table built into the library.</summary>
    public static PictureTable Default => Embedded.Value;

    public PictureTable(byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        for (int left = reader.ReadInt32(); left > 0; left--)
        {
            string icon = reader.ReadString();
            int length = reader.ReadInt32();
            _packed.Add(icon, new ArraySegment<byte>(bytes, (int)reader.BaseStream.Position, length));
            reader.BaseStream.Position += length;
        }
    }

    public IReadOnlyCollection<string> Icons => _packed.Keys;

    /// <summary>What the name of a picture begins with that a greyscale config makes (<c>gags:&lt;config type&gt;|&lt;colours&gt;</c>): the table holds it without the colours.</summary>
    public const string Composed = "gags:";

    /// <summary>A state's drawn pixels; null for an icon or a state the table does not hold.</summary>
    public PictureMask Find(string icon, string state)
    {
        if (icon != null && icon.StartsWith(Composed, StringComparison.Ordinal) && icon.IndexOf('|') is > 0 and int colours)
            icon = icon[..colours];
        return icon != null && _packed.ContainsKey(icon) ? _icons.GetOrAdd(icon, Unpack).GetValueOrDefault(state ?? "") : null;
    }

    private Dictionary<string, PictureMask> Unpack(string icon)
    {
        ArraySegment<byte> packed = _packed[icon];
        using var reader = new BinaryReader(new DeflateStream(new MemoryStream(packed.Array, packed.Offset, packed.Count), CompressionMode.Decompress));
        int width = reader.ReadUInt16(), height = reader.ReadUInt16(), states = reader.ReadUInt16();
        var masks = new Dictionary<string, PictureMask>(states, StringComparer.Ordinal);
        for (int i = 0; i < states; i++)
        {
            string name = reader.ReadString();
            int dirs = reader.ReadByte();
            masks.Add(name, new PictureMask(width, height, dirs, reader.ReadBytes((dirs * width * height + 7) / 8)));
        }
        return masks;
    }

    /// <summary>The table's bytes, for the tool that makes it.</summary>
    public static byte[] Write(IReadOnlyList<(string Icon, int Width, int Height, IReadOnlyList<(string State, PictureMask Mask)> States)> icons)
    {
        var bytes = new MemoryStream();
        using var writer = new BinaryWriter(bytes);
        writer.Write(icons.Count);
        foreach ((string icon, int width, int height, IReadOnlyList<(string, PictureMask)> states) in icons)
        {
            var packed = new MemoryStream();
            using (var inner = new BinaryWriter(new DeflateStream(packed, CompressionLevel.SmallestSize), Encoding.UTF8))
            {
                inner.Write((ushort)width);
                inner.Write((ushort)height);
                inner.Write((ushort)states.Count);
                foreach ((string state, PictureMask mask) in states)
                {
                    inner.Write(state);
                    inner.Write((byte)mask.Dirs);
                    inner.Write(mask.Bits);
                }
            }
            writer.Write(icon);
            writer.Write((int)packed.ToArray().Length);
            writer.Write(packed.ToArray());
        }
        return bytes.ToArray();
    }
}
