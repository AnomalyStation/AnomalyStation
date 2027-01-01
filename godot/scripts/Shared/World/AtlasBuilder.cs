using Anomaly.Client.Shared.Icons;

namespace Anomaly.Client.Shared.World;

// Owner: M3 P6. Engine-free. The shared picture atlas of the static-prop batch (scope 2i): billboards, wall decals and the shaped
// pieces sample one texture, and a metrics table (per entry: its rectangle and its quad's size and offset) tells the shader what to
// draw, so a chunk's props are one MultiMesh and one material however many different pictures they show.

/// <summary>One picture in the atlas.</summary>
/// <param name="Id">The entry's number (what an instance carries; frames of one picture are consecutive).</param>
/// <param name="X">Left edge of the stored rectangle in atlas pixels.</param>
/// <param name="Y">Top edge in atlas pixels.</param>
/// <param name="Width">Stored width in pixels (0: the picture is empty and draws nothing).</param>
/// <param name="Height">Stored height in pixels.</param>
/// <param name="QuadWidth">The quad's width in metres.</param>
/// <param name="QuadHeight">The quad's height in metres.</param>
/// <param name="CenterX">Metres from the feet's centre to the quad's horizontal centre.</param>
/// <param name="BottomY">Metres from the floor to the quad's bottom edge.</param>
public readonly record struct AtlasEntry(int Id, int X, int Y, int Width, int Height, float QuadWidth, float QuadHeight, float CenterX, float BottomY);

/// <summary>
/// Packs pictures into one growing RGBA atlas with shelves (rows of equal-ish height) and keeps the metrics table. The atlas is
/// <see cref="AtlasWidth"/> wide and made of pages <see cref="PageHeight"/> tall, added as needed, so entries never move when it grows.
/// A shelf never crosses a page, so every picture lies in one page: the renderer keeps the pages as the layers of a texture array and
/// uploads only the pages that changed (a whole 2048 x 8192 atlas is 64 MB; a page is 16 MB, and a new picture mid-game, a blast's
/// debris, touches one). Pictures are stored with a one pixel border of their own edge colour so that nearest filtering at a distance
/// does not pull in a neighbour. Pictures (and masks) of the same pixels share one place, each entry with its own number and quad.
/// Nothing leaves the atlas: once its pages are used up it takes no new picture (<see cref="AddAll"/> says so) and keeps the ones it has.
/// </summary>
public sealed class AtlasBuilder
{
    /// <summary>The atlas width in pixels.</summary>
    public const int AtlasWidth = 2048;

    /// <summary>The height of one page in pixels (the tallest picture with its border).</summary>
    public const int PageHeight = 2048;

    /// <summary>The most pages the atlas grows to (16 MB each; Meta's map needs 3 or 4, every new picture of a round adds to them).</summary>
    public const int MaxPages = 16;

    /// <summary>Texels per entry in <see cref="Metrics"/> (prop_atlas.gdshaderinc's metric()).</summary>
    public const int MetricTexels = 3;

    /// <summary>Alpha at or above which a pixel counts as drawn when trimming.</summary>
    public const int TrimAlpha = 8;

    private readonly List<AtlasEntry> _entries = new();
    private readonly List<(int X, int Y)> _masks = new(); // per entry, its emission mask's place; default: none
    private readonly List<Shelf> _shelves = new();
    private readonly List<int> _shelved = new() { 0 }; // per page, the rows its shelves take from its top
    private readonly List<Raster> _pages = new() { new Raster(AtlasWidth, PageHeight) };
    private readonly HashSet<int> _dirtyPages = new() { 0 };
    // the rectangles drawn since the last TakeDirtyRects, one per shelf (a shelf's pictures side by side): the renderer uploads just them
    private readonly Dictionary<(int Page, int Y), (int X0, int X1, int Y1)> _dirtyRects = new();
    // where the stored pictures lie, by a hash of their pixels: one that comes again is compared with them and takes their place
    private readonly Dictionary<int, List<(int X, int Y, int Width, int Height, int Place)>> _stored = new();
    private readonly List<(AtlasKind Kind, int Pixels)> _places = new();
    private readonly List<(int First, int Picture, int Mask)> _of = new(); // per entry: the first one added with it, and its places
    private readonly int _maxPages;

    /// <summary>
    /// Asked before a page is added, with the pages there would be then: whether what draws the atlas has room for so many. A picture that needs the page
    /// is refused as in a full atlas when not. Null: always.
    /// </summary>
    public Func<int, bool> RoomForPages { get; set; }

    /// <summary>An empty atlas of at most <paramref name="maxPages"/> pages.</summary>
    public AtlasBuilder(int maxPages = MaxPages) => _maxPages = maxPages;

    private struct Shelf
    {
        public int Y;
        public int Height;
        public int NextX;
    }

    /// <summary>Entries so far.</summary>
    public IReadOnlyList<AtlasEntry> Entries => _entries;

    /// <summary>The stored pictures and masks: what each is and the pixels it takes, with its border.</summary>
    public IReadOnlyList<(AtlasKind Kind, int Pixels)> Places => _places;

    /// <summary>The first id of the pictures entry <paramref name="id"/> was added with.</summary>
    public int FirstOf(int id) => _of[id].First;

    /// <summary>The indices in <see cref="Places"/> of entry <paramref name="id"/>'s picture and emission mask; -1: it has none.</summary>
    public (int Picture, int Mask) PlacesOf(int id) => (_of[id].Picture, _of[id].Mask);

    /// <summary>The pages, top to bottom: atlas row y is row <c>y % PageHeight</c> of page <c>y / PageHeight</c>.</summary>
    public IReadOnlyList<Raster> Pages => _pages;

    /// <summary>The atlas height in pixels (all its pages).</summary>
    public int Height => _pages.Count * PageHeight;

    /// <summary>The atlas pixel at (<paramref name="x"/>, <paramref name="y"/>) (<c>0xRRGGBBAA</c>).</summary>
    public uint Get(int x, int y) => _pages[y / PageHeight].Get(x, y % PageHeight);

    /// <summary>The pages changed since the last <see cref="TakeDirtyPages"/>, and clears the set (the renderer uploads them).</summary>
    public List<int> TakeDirtyPages()
    {
        var pages = new List<int>(_dirtyPages);
        pages.Sort();
        _dirtyPages.Clear();
        _dirtyRects.Clear();
        return pages;
    }

    /// <summary>
    /// The rectangles drawn since the last call (page, x, y within the page, width, height), one per shelf that took pictures, and clears them
    /// with the dirty pages (the renderer that uploads rectangles does not need the pages).
    /// </summary>
    public List<(int Page, int X, int Y, int Width, int Height)> TakeDirtyRects()
    {
        var rects = new List<(int Page, int X, int Y, int Width, int Height)>(_dirtyRects.Count);
        foreach (var ((page, y), (x0, x1, y1)) in _dirtyRects)
            rects.Add((page, x0, y, x1 - x0, y1 - y));
        rects.Sort();
        _dirtyRects.Clear();
        _dirtyPages.Clear();
        return rects;
    }

    /// <summary>Incremented whenever the atlas picture or the table changed (the renderer re-uploads when it moves).</summary>
    public int Version { get; private set; }

    /// <summary>
    /// Adds the picture of a standing or wall-mounted thing: <paramref name="image"/> with its icon square's lower-left corner at
    /// (<paramref name="originX"/>, <paramref name="originY"/> from the bottom) as the compositor gives it. With <paramref name="trim"/> only the
    /// drawn pixels are stored and the quad covers just them (billboards); without it the whole picture is stored (pieces map it on faces).
    /// <paramref name="mask"/> (the picture's emission mask, the same size; null: nothing glows) is stored cut as the picture is, its rectangle in
    /// <see cref="MaskOf"/>; it takes no id, so a picture's direction frames keep consecutive ids. Returns the entry's id, -1 when there is no room.
    /// </summary>
    public int Add(Raster image, int originX, int originY, bool trim = true, Raster mask = null) => AddAll([(image, originX, originY, mask)], trim);

    /// <summary>
    /// Adds pictures that belong together (a thing's directions, an animation's frames), each as <see cref="Add"/> does, with consecutive ids: returns
    /// the first one's id. When one of them finds no room none is added, and -1 is returned. <paramref name="kind"/> is for the figures (<see cref="AtlasUse"/>).
    /// </summary>
    public int AddAll(IReadOnlyList<(Raster Image, int OriginX, int OriginY, Raster Mask)> pictures, bool trim, AtlasKind kind = AtlasKind.Flat)
    {
        int first = _entries.Count;
        var entries = new List<AtlasEntry>(pictures.Count);
        var masks = new List<(int X, int Y)>(pictures.Count);
        var places = new List<(int First, int Picture, int Mask)>(pictures.Count);
        foreach ((Raster image, int originX, int originY, Raster mask) in pictures)
        {
            int id = first + entries.Count, tx = 0, ty = 0, tw = image.Width, th = image.Height;
            if (trim)
                TrimBounds(image, out tx, out ty, out tw, out th);
            if (tw <= 0 || th <= 0)
            {
                entries.Add(new AtlasEntry(id, 0, 0, 0, 0, 0f, 0f, 0f, 0f));
                masks.Add(default);
                places.Add((first, -1, -1));
                continue;
            }
            (int X, int Y) maskAt = default;
            int maskPlace = -1;
            // what was stored before one found no room stays, for the next time these are asked for
            if (!TryStore(image, tx, ty, tw, th, kind, out (int X, int Y) at, out int place)
                || (mask != null && !TryStore(mask, tx, ty, tw, th, AtlasKind.Glow, out maskAt, out maskPlace)))
                return -1;
            masks.Add(maskAt);
            places.Add((first, place, maskPlace));
            SpriteRect full = SpriteRect.Of(image.Width, image.Height, originX, originY);
            double ps = SpriteRect.MetresPerPixel;
            double left = full.Left + tx * ps, top = full.Top - ty * ps;
            entries.Add(new AtlasEntry(id, at.X, at.Y, tw, th, (float)(tw * ps), (float)(th * ps), (float)(left + tw * ps / 2), (float)(top - th * ps)));
        }
        _entries.AddRange(entries);
        _masks.AddRange(masks);
        _of.AddRange(places);
        Version++;
        return first;
    }

    /// <summary>Where entry <paramref name="id"/>'s emission mask lies in the atlas (its size is the entry's); null when the entry has none.</summary>
    public (int X, int Y)? MaskOf(int id) => id >= 0 && id < _masks.Count && _masks[id] != default ? _masks[id] : null;

    // The place of the (tx, ty, tw, th) part of an image, where its first pixel lies: that of a stored picture with the same pixels, else a new one it
    // is copied into with a one pixel border. False when it needs a new one and there is no room.
    private bool TryStore(Raster image, int tx, int ty, int tw, int th, AtlasKind kind, out (int X, int Y) at, out int place)
    {
        int hash = HashOf(image, tx, ty, tw, th);
        if (_stored.TryGetValue(hash, out var alike))
            foreach ((int x, int y, int width, int height, int known) in alike)
                if (width == tw && height == th && Holds(x, y, image, tx, ty, tw, th))
                {
                    (at, place) = ((x, y), known);
                    return true;
                }
        (at, place) = (default, -1);
        if (!TryPlaceRect(tw + 2, th + 2, out int px, out int py))
            return false;
        int pageIndex = py / PageHeight;
        byte[] page = _pages[pageIndex].Pixels;
        int pageY = py - pageIndex * PageHeight;
        _dirtyPages.Add(pageIndex);
        var shelf = (pageIndex, pageY);
        _dirtyRects[shelf] = _dirtyRects.TryGetValue(shelf, out var had)
            ? (Math.Min(had.X0, px), Math.Max(had.X1, px + tw + 2), Math.Max(had.Y1, pageY + th + 2))
            : (px, px + tw + 2, pageY + th + 2);
        // Copy with a one pixel border of the nearest edge pixel, a row at a time (a model's 1-2k texture pixel by pixel stalled the frame).
        // The border keeps the colour but not the alpha: a picture's edge must not grow a halo.
        for (int y = -1; y <= th; y++)
        {
            int sy = Math.Clamp(ty + y, ty, ty + th - 1);
            int s = (sy * image.Width + tx) * 4;
            int d = ((pageY + 1 + y) * AtlasWidth + px + 1) * 4;
            Span<byte> row = page.AsSpan(d, tw * 4);
            image.Pixels.AsSpan(s, tw * 4).CopyTo(row);
            if (y < 0 || y >= th)
                for (int a = 3; a < row.Length; a += 4)
                    row[a] = 0;
            Edge(d - 4, s);
            Edge(d + tw * 4, s + (tw - 1) * 4);
        }

        void Edge(int at, int from)
        {
            image.Pixels.AsSpan(from, 3).CopyTo(page.AsSpan(at, 3));
            page[at + 3] = 0;
        }
        at = (px + 1, py + 1);
        if (alike == null)
            _stored[hash] = alike = new(1);
        place = _places.Count;
        _places.Add((kind, (tw + 2) * (th + 2)));
        alike.Add((at.X, at.Y, tw, th, place));
        return true;
    }

    private static int HashOf(Raster image, int tx, int ty, int tw, int th)
    {
        var hash = new HashCode();
        for (int y = 0; y < th; y++)
            hash.AddBytes(image.Pixels.AsSpan(((ty + y) * image.Width + tx) * 4, tw * 4));
        return hash.ToHashCode();
    }

    // Whether the atlas has the same pixels at (x, y) as the part of the image.
    private bool Holds(int x, int y, Raster image, int tx, int ty, int tw, int th)
    {
        byte[] page = _pages[y / PageHeight].Pixels;
        for (int row = 0; row < th; row++)
            if (!page.AsSpan(((y % PageHeight + row) * AtlasWidth + x) * 4, tw * 4).SequenceEqual(image.Pixels.AsSpan(((ty + row) * image.Width + tx) * 4, tw * 4)))
                return false;
        return true;
    }

    /// <summary>Adds a one colour swatch (a light fixture's emissive colour, a bar's metal): <paramref name="rgba"/> is <c>0xRRGGBBAA</c>; -1 when there is no room.</summary>
    public int AddSwatch(uint rgba) => Add(Raster.Solid(2, 2, rgba), 0, 0, trim: false);

    /// <summary>
    /// The metrics table for the shader: three texels (RGBA, 12 floats) per entry, entry after entry: the stored rectangle (x, y, w, h in pixels),
    /// the quad (width, height, centre x, bottom y in metres), then the emission mask's rectangle (all 0 when it has none).
    /// </summary>
    public float[] Metrics()
    {
        var table = new float[_entries.Count * MetricTexels * 4];
        for (int i = 0; i < _entries.Count; i++)
        {
            AtlasEntry e = _entries[i];
            int o = i * MetricTexels * 4;
            table[o] = e.X;
            table[o + 1] = e.Y;
            table[o + 2] = e.Width;
            table[o + 3] = e.Height;
            table[o + 4] = e.QuadWidth;
            table[o + 5] = e.QuadHeight;
            table[o + 6] = e.CenterX;
            table[o + 7] = e.BottomY;
            if (MaskOf(i) is (int mx, int my))
            {
                table[o + 8] = mx;
                table[o + 9] = my;
                table[o + 10] = e.Width;
                table[o + 11] = e.Height;
            }
        }
        return table;
    }

    /// <summary>
    /// The rectangle a billboard draws a composed picture in, standing or lying, at <paramref name="scale"/> of the tile scale. At the tile scale
    /// standing it is <see cref="SpriteRect.Of"/> unless <paramref name="restAtTileScale"/> is set. Otherwise its drawn pixels rest on their support (<see cref="SpriteRect.AsItem"/>),
    /// <paramref name="trimBottomRows"/> clear rows under them dropped. <paramref name="hostTrimBottomRows"/> drops the host's instead: an image that
    /// hangs on a mob (a data HUD's bar, tg's icon rows over the head) keeps its rows in the mob's icon square, as tg draws it in the mob's cell.
    /// </summary>
    public static SpriteRect PictureRect(ComposedRaster raster, bool lying, double scale, int? hostTrimBottomRows, out int trimBottomRows, bool restAtTileScale = false)
    {
        int width = raster.Image.Width, height = raster.Image.Height;
        SpriteRect rect = SpriteRect.Of(width, height, raster.OriginX, raster.OriginY);
        trimBottomRows = 0;
        if (!lying && scale == 1 && !restAtTileScale)
            return rect;
        if (hostTrimBottomRows is int host)
            trimBottomRows = host;
        else
        {
            TrimBounds(raster.Image, out _, out int trimY, out _, out int trimHeight);
            trimBottomRows = trimHeight > 0 ? height - (trimY + trimHeight) : 0;
        }
        return rect.AsItem(scale, trimBottomRows);
    }

    /// <summary>The smallest rectangle (left, top, width, height; rows from the top) that holds every pixel of alpha at least <see cref="TrimAlpha"/>; empty (0 wide) when there is none.</summary>
    public static void TrimBounds(Raster image, out int x, out int y, out int width, out int height)
    {
        int minX = image.Width, minY = image.Height, maxX = -1, maxY = -1;
        for (int row = 0; row < image.Height; row++)
        {
            for (int col = 0; col < image.Width; col++)
            {
                if (image.Pixels[(row * image.Width + col) * 4 + 3] >= TrimAlpha)
                {
                    if (col < minX) minX = col;
                    if (col > maxX) maxX = col;
                    if (row < minY) minY = row;
                    if (row > maxY) maxY = row;
                }
            }
        }
        if (maxX < 0)
        {
            x = y = width = height = 0;
            return;
        }
        x = minX;
        y = minY;
        width = maxX - minX + 1;
        height = maxY - minY + 1;
    }

    // A free place of the size; false when the pages are used up.
    private bool TryPlaceRect(int w, int h, out int x, out int y)
    {
        if (w > AtlasWidth || h > PageHeight)
            throw new ArgumentOutOfRangeException(nameof(w), "a picture of " + w + " x " + h + " pixels does not fit the atlas");
        for (int i = 0; i < _shelves.Count; i++)
        {
            Shelf shelf = _shelves[i];
            // A shelf takes pictures up to its height and at most 25% shorter than it, so thin pictures do not waste a tall shelf.
            if (h <= shelf.Height && h * 4 >= shelf.Height * 3 && shelf.NextX + w <= AtlasWidth)
            {
                x = shelf.NextX;
                y = shelf.Y;
                shelf.NextX += w;
                _shelves[i] = shelf;
                return true;
            }
        }
        // A new shelf goes on the first page with room under its last one: a tall one that starts a page leaves the rest of the page before to lower ones.
        x = y = 0;
        int page = _shelved.FindIndex(rows => rows + h <= PageHeight);
        if (page < 0)
        {
            if (_pages.Count >= _maxPages || RoomForPages?.Invoke(_pages.Count + 1) == false)
                return false;
            page = _pages.Count;
            _dirtyPages.Add(page);
            _pages.Add(new Raster(AtlasWidth, PageHeight));
            _shelved.Add(0);
        }
        y = page * PageHeight + _shelved[page];
        _shelves.Add(new Shelf { Y = y, Height = h, NextX = w });
        _shelved[page] += h;
        return true;
    }
}
