using System.Runtime.CompilerServices;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Client.Shared.World;

// DEVIATION(DV1103): settle loose pictures only. Positions are deltas from this frame's authored placement.
internal sealed class GroundSettling
{
    public const float Contact = 0.001f;
    public readonly record struct Offset(long Id, float East, float North, float Lift);
    private readonly record struct Item(long Id, (int, int, int) Cell, float Support, float East, float North,
        SpriteRect Bounds, float Depth, float Layer);
    private readonly record struct Patch(float Top, int Count);
    private sealed record Trim(int X, int Y, int Width, int Height);

    private readonly List<Item> _items = new();
    private readonly List<Offset> _offsets = new();
    private readonly Dictionary<(int, int, int), float> _floor = new();
    private static readonly ConditionalWeakTable<Raster, Trim> Trims = new();

    // One occupancy grid reused for every crowded support. One cell per map pixel, no item-pair searches.
    private const int Side = 32;
    private readonly Patch[] _grid = new Patch[Side * Side];

    public void Clear()
    {
        _items.Clear();
        _offsets.Clear();
        _floor.Clear();
    }

    // Zero-depth picks sample the original pixels, so omit a completely faded layer before emitting its shape.
    public static bool LayerVisible(byte alpha, float opacity) => alpha > 0 && opacity > 0f;

    // PickShape.FloorDecal's hit plane sits 4 mm above its quad. The prop shader stores 1 - alpha in basis X.z.
    public static float StaticDecalTop(in Placed placed, byte alpha, float fade)
        => placed.Kind == PlacedKind.FloorDecal && LayerVisible(alpha, 1f - fade) ? placed.Height + 0.004f : 0f;

    private static Trim BoundsOf(Raster image) => Trims.GetValue(image, static pixels =>
    {
        AtlasBuilder.TrimBounds(pixels, out int x, out int y, out int w, out int h);
        return new Trim(x, y, w, h);
    });

    public void NoteFloor((int, int, int) cell, float height, Raster image)
    {
        if (height > _floor.GetValueOrDefault(cell) && BoundsOf(image).Width > 0)
            _floor[cell] = height;
    }

    public void Add(long id, (int, int, int) cell, float support, float east, float north,
        SpriteRect rect, Raster image, float depth, float layer)
    {
        // Use the occupied part of the icon, so two ID cards at opposite ends of a desk stay put.
        Trim trim = BoundsOf(image);
        if (trim.Width == 0 || trim.Height == 0)
            return;
        double left = rect.Left + trim.X * rect.PixelSize, top = rect.Top - trim.Y * rect.PixelSize;
        var bounds = new SpriteRect(left, left + trim.Width * rect.PixelSize, top - trim.Height * rect.PixelSize, top, rect.PixelSize);
        _items.Add(new Item(id, cell, support, east, north, bounds, depth, layer));
    }

    public List<Offset> Resolve(Func<(int, int, int), float> decalHeight = null)
    {
        // Thicker objects go underneath so a sheet can still be seen above a bin. Peers follow tg layer, then stable id.
        _items.Sort(static (a, b) => (a.Cell, a.Support, -a.Depth, a.Layer, a.Id).CompareTo((b.Cell, b.Support, -b.Depth, b.Layer, b.Id)));
        _offsets.Clear();
        for (int start = 0; start < _items.Count;)
        {
            Item first = _items[start];
            int end = start + 1;
            while (end < _items.Count && _items[end].Cell == first.Cell && _items[end].Support == first.Support)
                end++;
            float floor = first.Support == 0f ? Math.Max(_floor.GetValueOrDefault(first.Cell), decalHeight?.Invoke(first.Cell) ?? 0f) : 0f;
            if (end == start + 1)
                _offsets.Add(new Offset(first.Id, 0f, 0f, floor + Contact));
            else
            {
                Array.Clear(_grid);
                float step = Math.Min(0.00075f, 0.008f / (end - start));
                for (int i = start; i < end; i++)
                    Place(_items[i], floor, step);
            }
            start = end;
        }
        return _offsets;
    }

    private void Place(Item item, float floor, float step)
    {
        Patch below = Footprint(item, 0f, 0f);
        // Different fractions of a pixel on both axes separate the vertical faces as well as spreading the caps.
        float pixel = (float)Math.Min(item.Bounds.PixelSize, SpriteRect.MetresPerPixel);
        float east = Spread(item.East, pixel, below.Count * 1.414214f);
        float north = Spread(item.North, pixel, below.Count * 1.732051f);
        if (below.Count > 0)
        {
            Patch shifted = Footprint(item, east, north);
            if (shifted.Top > below.Top)
                below = shifted;
        }
        // Separate whole volumes in ordinary piles. In deep piles (especially bins) only separate the caps,
        // keeping the whole pile below 10 cm above its support even for hundreds of objects.
        float top = below.Top + Contact + item.Depth;
        if (top > 0.09f)
            top = below.Top + step;
        Footprint(item, east, north, new Patch(top, below.Count + 1));
        _offsets.Add(new Offset(item.Id, east, north, floor + top - item.Depth));
    }

    private static float Spread(float origin, float pixel, float phase)
    {
        float shift = pixel * MathF.IEEERemainder(phase, 3f);
        // Reflect near the edge instead of clamping several items to the same edge. Leave off-tile artwork alone.
        if (Math.Abs(origin) > TileSpace.TileSize / 2)
            return 0f;
        return Math.Abs(origin + shift) < TileSpace.TileSize / 2 ? shift : -shift;
    }

    private Patch Footprint(Item item, float east, float north, Patch write = default)
    {
        static int Cell(double metres) => Math.Clamp((int)Math.Floor(Side * (0.5 + metres / TileSpace.TileSize)), 0, Side - 1);
        int left = Cell(item.East + east + item.Bounds.Left), right = Cell(item.East + east + item.Bounds.Right - 1e-6);
        int bottom = Cell(item.North + north + item.Bounds.Bottom), top = Cell(item.North + north + item.Bounds.Top - 1e-6);
        Patch highest = default;
        for (int y = bottom; y <= top; y++)
            for (int x = left; x <= right; x++)
            {
                ref Patch patch = ref _grid[y * Side + x];
                if (write.Count > 0)
                    patch = write;
                else if (patch.Top > highest.Top)
                    highest = patch;
            }
        return highest;
    }
}
