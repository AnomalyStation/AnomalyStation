using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Light;

// Engine-free: LightLayer uploads what this names. docs/ai/specs/light-grid.md sections 2 to 4 and 7.

/// <summary>
/// tg's corner light round the viewer, computed from the sources' replicated state: per corner of a tile the sum of every source's <c>falloff * light_power * colour</c>
/// (<c>lighting_source.dm</c> <c>update_corners</c>, <c>APPLY_CORNER</c>), the corners being those of the non-opaque turfs in the source's <c>view()</c>
/// (<c>impacted_corners</c>, <see cref="ByondView"/>).
/// <para>
/// It is kept in pages: one for each block of 16 x 16 tiles near the viewer in which something stands. So a map without edges costs no more than what stands round the viewer, and a
/// change costs the pages it reaches. A page has all that a point of its block reads, with the first tiles and corners of the blocks beside it. The index says which page is
/// which block's: it is as big as the window round the viewer and wraps round, so a step of the viewer changes only the entries of the blocks that come and go.
/// </para>
/// <para>
/// The sums are in fixed point (2^-16), so adding and removing is exact: the light after any changes is bit for bit the light computed anew. Corner (i, j) is the south-west corner of
/// tile (i + 1, j + 1), tg's corner at (i + 0.5, j + 0.5).
/// </para>
/// </summary>
public sealed class LightPages
{
    /// <summary>The corners of a page each way: those of its tiles.</summary>
    public const int Corners = BlockAt.Tiles + 1;

    /// <summary>The tiles of a page each way: its block's, and one more on every side.</summary>
    public const int Tiles = BlockAt.Tiles + 2;

    /// <summary>The index: so many blocks each way and so many levels, wrapping round.</summary>
    public const int IndexBlocks = 32, IndexLevels = 256;

    /// <summary>The most pages there are at once: the nearest blocks have them.</summary>
    public const int MostPages = 1024;

    /// <summary>What the index has for a block of nothing but open space, and for one in which something stands that has no page (yet); a page's number plus one otherwise.</summary>
    public const int NothingThere = 0, NoPage = -1;

    // How far the viewer goes up or down before the window's levels follow.
    private const int LevelStep = 16;
    private const int MaxUnder = 32; // levels with something under a tile that follow a change of it
    private const float Fixed = 65536f;
    private const int ParallelPages = 12;

    private sealed class Source
    {
        public int X, Y, Z;
        public LightState State;
        public float R, G, B;
        public int Reach;        // how far (tiles) an opaque tile matters to it, and which pages it is noted in
        public int View;         // the radius of its view
        public float[] Effect;   // of the corners of its view's square, row by row from the south; null until a page needs it
    }

    private sealed class Page
    {
        public BlockAt At;
        public int Number;
        public Page Above, Below;
        public readonly int[] Sum = new int[Corners * Corners * 3];
        public readonly bool[] Opaque = new bool[Tiles * Tiles];
        public readonly uint[] BaseLight = new uint[Tiles * Tiles];
        public readonly bool[] Opening = new bool[Corners * Corners]; // whether the corner touches a tile that opens into the level below
        public readonly byte[] Own = new byte[Corners * Corners * 8]; // the level's own light
        public byte[] Light = new byte[Corners * Corners * 8];        // that with the light of the other levels of its tall rooms
        public byte[] Tile = new byte[Tiles * Tiles * 2];
        public bool HasOpening;
        public bool Touched, Relit; // its tiles are to be read again; its light is to be added up again
        public bool Reopened;       // its openings changed
        public bool Fresh = true;   // nothing of it was uploaded yet
    }

    private readonly ILightCells _cells;
    private readonly Func<int, int, int, byte> _doorFace;
    private readonly Dictionary<long, Source> _sources = new();
    private readonly Dictionary<BlockAt, Source[]> _stars = new();        // the starlit tiles of the blocks read so far
    private readonly Dictionary<BlockAt, List<Source>> _reaching = new(); // the sources that may reach a block's page
    private readonly ConcurrentDictionary<(float, int, float, float, int, float, float), float[]> _sheets = new(); // read and filled from several threads
    private readonly ByondView _view = new();

    private readonly Dictionary<BlockAt, Page> _pages = new();
    private readonly Page[] _numbers;
    private readonly Stack<int> _free = new();
    private readonly Dictionary<BlockAt, bool> _stands = new(); // whether something stands in a block, as last asked
    private readonly HashSet<BlockAt> _waiting = new();         // the blocks of the window in which something stands that have no page
    private readonly List<BlockAt> _next = new();               // the ones to get one, the nearest last
    private readonly HashSet<BlockAt> _built = new();           // blocks without a page where something changed
    private readonly HashSet<(int X, int Y, int Z)> _touched = new();
    private readonly HashSet<Source> _blocked = new(); // whose view a changed tile is in
    private readonly HashSet<Page> _changed = new(), _redrawn = new();
    private readonly List<Page> _now = new(); // the changed ones an update reads
    private readonly byte[][] _index = new byte[IndexLevels][];
    private readonly HashSet<int> _indexChanged = new();
    private readonly List<int> _light = new(), _tile = new(), _layers = new();
    private readonly byte[] _none = new byte[IndexBlocks * IndexBlocks * 2];

    private BlockAt _middle;
    private bool _looking;
    private int _low, _high, _radius = 9;
    private byte[] _spareLight = new byte[Corners * Corners * 8], _spareTile = new byte[Tiles * Tiles * 2];
    private LightState _star;

    /// <param name="cells">The map.</param>
    /// <param name="doorFace">The face of the door at a tile (<see cref="World.DoorAxis"/>: NORTH, EAST, 0 for no door); read from several threads at once.</param>
    /// <param name="pages">How many pages there are room for.</param>
    public LightPages(ILightCells cells, Func<int, int, int, byte> doorFace = null, int pages = MostPages)
    {
        _cells = cells;
        _doorFace = doorFace ?? ((_, _, _) => 0);
        _numbers = new Page[pages];
        for (int n = pages - 1; n >= 0; n--)
            _free.Push(n);
    }

    /// <summary>How far (blocks) from the viewer's own block there are pages.</summary>
    public int Radius
    {
        get => _radius;
        set
        {
            if (_radius == value)
                return;
            _radius = Math.Clamp(value, 1, IndexBlocks / 2 - 1);
            if (_looking)
                Gather();
        }
    }

    /// <summary>The number of live sources, without the starlit tiles.</summary>
    public int SourceCount => _sources.Count;

    /// <summary>How many blocks have a page, and how many wait for one.</summary>
    public (int Made, int Waiting) Count => (_pages.Count, _waiting.Count);

    // ---- the sources ----

    /// <summary>
    /// Adds the source <paramref name="key"/> at a tile, or changes it, or removes it when <paramref name="state"/> has no light, is off, has no power, or is none of tg's
    /// light systems (<see cref="TgLightMath.OnGrid"/>: the corner light and the overlay lights, DV61).
    /// </summary>
    public void SetSource(long key, int x, int y, int z, in LightState state)
    {
        if (state.IsNone || !state.On || state.Power == 0f || !TgLightMath.OnGrid(state.System))
        {
            RemoveSource(key);
            return;
        }
        if (_sources.TryGetValue(key, out Source s))
        {
            if (s.X == x && s.Y == y && s.Z == z && s.State == state)
                return;
            Forget(s);
        }
        _sources[key] = Note(x, y, z, state);
    }

    /// <summary>Removes a source; false when there was none.</summary>
    public bool RemoveSource(long key)
    {
        if (!_sources.Remove(key, out Source s))
            return false;
        Forget(s);
        return true;
    }

    /// <summary>The light of a starlit tile (<see cref="ILightCells.IsStarlit"/>).</summary>
    public LightState Star
    {
        get => _star;
        set
        {
            if (_star == value)
                return;
            _star = value;
            BlockAt[] read = [.. _stars.Keys];
            foreach (BlockAt block in read)
                foreach (Source s in _stars[block])
                    if (s != null)
                        Forget(s);
            _stars.Clear();
            foreach (BlockAt block in read)
                ReadStars(block);
        }
    }

    private Source Note(int x, int y, int z, in LightState state)
    {
        int offset = TgLightMath.VisualOffset(state.OffsetX, state.OffsetY);
        int view = TgLightMath.WorkingRange(state.Range, offset);
        var s = new Source
        {
            X = x, Y = y, Z = z, State = state, View = view, Reach = Math.Max(TgLightMath.BoundRange(state.Range, offset), view),
            R = ((state.Rgba >> 24) & 255) / 255f, G = ((state.Rgba >> 16) & 255) / 255f, B = ((state.Rgba >> 8) & 255) / 255f,
        };
        foreach (BlockAt block in Reached(s))
        {
            if (!_reaching.TryGetValue(block, out List<Source> list))
                _reaching.Add(block, list = new List<Source>());
            list.Add(s);
        }
        Apply(s);
        return s;
    }

    private void Forget(Source s)
    {
        TakeBack(s);
        foreach (BlockAt block in Reached(s))
        {
            List<Source> list = _reaching[block];
            int at = list.IndexOf(s);
            list[at] = list[^1];
            list.RemoveAt(list.Count - 1);
            if (list.Count == 0)
                _reaching.Remove(block);
        }
    }

    // The blocks whose pages have a corner the source may light.
    private static IEnumerable<BlockAt> Reached(Source s)
    {
        for (int y = (s.Y - s.Reach - 2) >> 4; y <= (s.Y + s.Reach) >> 4; y++)
            for (int x = (s.X - s.Reach - 2) >> 4; x <= (s.X + s.Reach) >> 4; x++)
                yield return new BlockAt(x, y, s.Z);
    }

    // Adds the source to the pages there are.
    private void Apply(Source s)
    {
        foreach (BlockAt block in Reached(s))
            if (_pages.TryGetValue(block, out Page page))
            {
                if (s.Effect == null)
                    Measure(s, _view);
                Add(page, s, 1);
                Relight(page);
            }
    }

    // Takes it off them again: nothing is known of what it lights any more.
    private void TakeBack(Source s)
    {
        if (s.Effect == null)
            return;
        foreach (BlockAt block in Reached(s))
            if (_pages.TryGetValue(block, out Page page))
            {
                Add(page, s, -1);
                Relight(page);
            }
        s.Effect = null;
    }

    private static void Add(Page page, Source s, int sign)
    {
        int west = s.X - s.View - 1, south = s.Y - s.View - 1, side = 2 * s.View + 2; // the square's corners
        int left = page.At.X * BlockAt.Tiles, bottom = page.At.Y * BlockAt.Tiles;
        for (int j = Math.Max(south, bottom); j < Math.Min(south + side, bottom + Corners); j++)
        {
            for (int i = Math.Max(west, left); i < Math.Min(west + side, left + Corners); i++)
            {
                float e = s.Effect[(j - south) * side + i - west];
                if (e == 0f)
                    continue;
                int o = ((j - bottom) * Corners + i - left) * 3;
                page.Sum[o] += sign * (int)MathF.Round(e * s.R * Fixed);
                page.Sum[o + 1] += sign * (int)MathF.Round(e * s.G * Fixed);
                page.Sum[o + 2] += sign * (int)MathF.Round(e * s.B * Fixed);
            }
        }
    }

    // tg: /datum/light_source/proc/update_corners (lighting_source.dm:491-): the corners of the non-opaque visible turfs, each getting falloff * light_power. Written into the
    // source alone: several are measured at once.
    private void Measure(Source s, ByondView view)
    {
        LightState state = s.State;
        int offset = TgLightMath.VisualOffset(state.OffsetX, state.OffsetY), bound = TgLightMath.BoundRange(state.Range, offset);
        float[] sheet = GetSheet(state, offset, bound, out int sheetSide);
        view.Compute(_cells, s.X, s.Y, s.Z, s.View);
        int side = view.Side + 1;
        var effect = new float[side * side];
        for (int y = 0; y < view.Side; y++)
        {
            for (int x = 0; x < view.Side; x++)
            {
                if (!view.IsVisible(x, y) || view.IsOpaque(x, y))
                    continue;
                for (int n = 0; n < 4; n++)
                {
                    int i = x + n % 2, j = y + n / 2;
                    // lighting_source.dm:196: LUM_FALLOFF reads the sheet at (corner - source) + the range offset
                    int k = i - s.View + bound, l = j - s.View + bound;
                    if (k >= 0 && l >= 0 && k < sheetSide && l < sheetSide)
                        effect[j * side + i] = sheet[k * sheetSide + l] * state.Power;
                }
            }
        }
        s.Effect = effect;
    }

    // tg: get_sheet / generate_sheet (lighting_source.dm:227-258), cached by the same key. Entry [k * side + l] is falloff_at_coord at x = -bound + offset_x - 0.5 + k,
    // y = -bound + offset_y - 0.5 + l.
    private float[] GetSheet(in LightState st, int offset, int bound, out int side)
    {
        side = 2 * bound + 2;
        float range = MathF.Max(1f, st.Range);
        var key = (range, offset, st.OffsetX, st.OffsetY, (int)st.Dir, st.Angle, st.Height);
        if (_sheets.TryGetValue(key, out float[] sheet))
            return sheet;
        sheet = new float[side * side];
        for (int k = 0; k < side; k++)
            for (int l = 0; l < side; l++)
                sheet[k * side + l] = TgLightMath.FalloffAtCoord(-bound + st.OffsetX - 0.5f + k, -bound + st.OffsetY - 0.5f + l, 0f, range, st.Dir, st.Angle, st.Height);
        return _sheets.GetOrAdd(key, sheet); // (two threads may make the same sheet: both are equal, one is kept)
    }

    // The starlit tiles of a block become sources, once somebody needs them.
    private void ReadStars(BlockAt block)
    {
        if (_stars.ContainsKey(block))
            return;
        var stars = new Source[BlockAt.Cells];
        _stars.Add(block, stars);
        for (int cell = 0; cell < stars.Length; cell++)
        {
            (int x, int y, int z) = block.At(cell);
            stars[cell] = StarAt(x, y, z);
        }
    }

    private Source StarAt(int x, int y, int z)
        => !_star.IsNone && _star.On && _star.Power != 0f && _cells.Holds(x, y, z) && _cells.IsStarlit(x, y, z) ? Note(x, y, z, _star) : null;

    private void StarChanged(int x, int y, int z)
    {
        if (!_stars.TryGetValue(BlockAt.Of(x, y, z), out Source[] stars))
            return;
        ref Source star = ref stars[BlockAt.CellOf(x, y)];
        if (_cells.IsStarlit(x, y, z) == (star != null))
            return;
        if (star != null)
            Forget(star);
        star = StarAt(x, y, z);
    }

    // ---- the map ----

    /// <summary>
    /// What stands at a tile, its door, its ceiling or its area's light may have changed. It is read again at the next <see cref="Update"/>, when the whole message that
    /// changed it is applied.
    /// </summary>
    public void CellChanged(int x, int y, int z) => _touched.Add((x, y, z));

    private void ReadTouched()
    {
        foreach ((int x, int y, int z) in _touched)
        {
            var block = BlockAt.Of(x, y, z);
            _stands.Remove(block);
            if (!_pages.TryGetValue(block, out Page page))
                _built.Add(block);
            // (without a page nobody knows what it was)
            if ((page == null || page.Opaque[TileIn(page, x, y)] != _cells.IsOpaque(x, y, z)) && _reaching.TryGetValue(block, out List<Source> near))
                foreach (Source s in near)
                    if (s.Effect != null && Math.Abs(s.X - x) <= s.Reach && Math.Abs(s.Y - y) <= s.Reach)
                        _blocked.Add(s);
            Touch(x, y, z);
            Touch(x, y, z + 1); // its ceiling is the floor of the tile over it
            StarChanged(x, y, z);
            for (int under = _cells.NextUnder(x, y, z), n = 0; under > 0 && n < MaxUnder; under = _cells.NextUnder(x, y, under), n++)
            {
                Touch(x, y, under); // it may keep the light of the sky from them
                StarChanged(x, y, under);
            }
        }
        _touched.Clear();
        foreach (Source s in _blocked)
        {
            TakeBack(s);
            Apply(s);
        }
        _blocked.Clear();
    }

    private static int TileIn(Page page, int x, int y) => (y - page.At.South + 1) * Tiles + x - page.At.West + 1;

    // The pages that have the tile or one beside it (a shut thing's plane goes by its neighbours: DoorCellLight.Face).
    private void Touch(int x, int y, int z)
    {
        for (int by = (y - 3) >> 4; by <= (y + 1) >> 4; by++)
            for (int bx = (x - 3) >> 4; bx <= (x + 1) >> 4; bx++)
                if (_pages.TryGetValue(new BlockAt(bx, by, z), out Page page))
                {
                    page.Touched = true;
                    _changed.Add(page);
                }
    }

    private void Relight(Page page)
    {
        page.Relit = true;
        _changed.Add(page);
    }

    // ---- the window round the viewer ----

    /// <summary>
    /// The viewer is at a tile of a level; levels <paramref name="low"/> to <paramref name="high"/> are its stack: pages are kept for these alone (another stack's levels are drawn at
    /// the same heights, by a map view). True when it is no step away from where it was last, so the blocks round it have no pages yet.
    /// </summary>
    public bool Look(int x, int y, int z, int low, int high)
    {
        var middle = new BlockAt(BlockAt.Of(x), BlockAt.Of(y), (z + LevelStep / 2) & -LevelStep);
        if (_looking && middle == _middle && low == _low && high == _high)
            return false;
        bool jumped = !_looking || low != _low || high != _high || Math.Abs(middle.X - _middle.X) > 1 || Math.Abs(middle.Y - _middle.Y) > 1 || Math.Abs(middle.Z - _middle.Z) > LevelStep;
        (_middle, _low, _high, _looking) = (middle, low, high, true);
        Gather();
        return jumped;
    }

    /// <summary>The map grew: what stands round the viewer is looked for again.</summary>
    public void Grown()
    {
        _stands.Clear();
        if (_looking)
            Gather();
    }

    /// <summary>The first block each way and the first level of the window that the index is for.</summary>
    public (int X, int Y, int Z) Window => (_middle.X - IndexBlocks / 2, _middle.Y - IndexBlocks / 2, _middle.Z - IndexLevels / 2);

    /// <summary>The levels of the viewer's stack.</summary>
    public (int Low, int High) Stack => (_low, _high);

    private (int Low, int High) Levels => (Math.Max(_low, _middle.Z - IndexLevels / 2), Math.Min(_high, _middle.Z + IndexLevels / 2 - 1));

    private bool InWindow(BlockAt block)
    {
        (int low, int high) = Levels;
        return Math.Abs(block.X - _middle.X) <= Radius && Math.Abs(block.Y - _middle.Y) <= Radius && block.Z >= low && block.Z <= high;
    }

    private bool Stands(BlockAt block)
    {
        if (!_stands.TryGetValue(block, out bool stands))
            _stands.Add(block, stands = _cells.Stands(block));
        return stands;
    }

    private int Distance(BlockAt block)
    {
        int x = block.X - _middle.X, y = block.Y - _middle.Y, z = (block.Z - _middle.Z) / BlockAt.Tiles;
        return x * x + y * y + z * z;
    }

    // Which blocks of the window shall have a page: those out of it lose theirs, the others get one in the next updates.
    private void Gather()
    {
        var wanted = new HashSet<BlockAt>();
        (int low, int high) = Levels;
        foreach (BlockAt block in _cells.BlocksOn(low, high, _middle.X - Radius, _middle.Y - Radius, _middle.X + Radius, _middle.Y + Radius))
            if (Stands(block))
                wanted.Add(block);
        var order = new List<BlockAt>(wanted);
        order.Sort((a, b) => Distance(a) != Distance(b) ? Distance(a).CompareTo(Distance(b)) : (a.Z, a.Y, a.X).CompareTo((b.Z, b.Y, b.X)));
        if (order.Count > _numbers.Length)
            order.RemoveRange(_numbers.Length, order.Count - _numbers.Length);
        var kept = new HashSet<BlockAt>(order);
        foreach (Page page in new List<Page>(_pages.Values))
            if (!kept.Contains(page.At))
                Drop(page);
        foreach (BlockAt block in _waiting)
            if (!wanted.Contains(block))
                SetIndex(block, NothingThere);
        _waiting.Clear();
        foreach (BlockAt block in wanted)
            if (!_pages.ContainsKey(block))
            {
                _waiting.Add(block);
                SetIndex(block, NoPage);
            }
        _next.Clear();
        for (int n = order.Count - 1; n >= 0; n--)
            if (!_pages.ContainsKey(order[n]))
                _next.Add(order[n]);
        _built.Clear();
    }

    // Something was built where there was nothing: the block gets a page.
    private void TakeBuilt()
    {
        foreach (BlockAt block in _built)
        {
            if (_waiting.Contains(block) || !_looking || !InWindow(block) || !Stands(block))
                continue;
            _waiting.Add(block);
            SetIndex(block, NoPage);
            _next.Add(block);
        }
        _built.Clear();
    }

    private void SetIndex(BlockAt block, int value)
    {
        int layer = block.Z & (IndexLevels - 1);
        byte[] index = _index[layer] ??= new byte[IndexBlocks * IndexBlocks * 2];
        BitConverter.TryWriteBytes(index.AsSpan(((block.Y & (IndexBlocks - 1)) * IndexBlocks + (block.X & (IndexBlocks - 1))) * 2), (Half)value);
        _indexChanged.Add(layer);
    }

    private void Drop(Page page)
    {
        _pages.Remove(page.At);
        _changed.Remove(page);
        _numbers[page.Number] = null;
        _free.Push(page.Number);
        if (page.Above != null)
        {
            page.Above.Below = null;
            _redrawn.Add(page.Above);
        }
        if (page.Below != null)
        {
            page.Below.Above = null;
            _redrawn.Add(page.Below);
        }
        _redrawn.Remove(page);
        SetIndex(page.At, NothingThere);
        // (the sources stay measured: they are the map's, not the page's)
    }

    // ---- the pages ----

    /// <summary>
    /// Brings the pages up to date with everything said since the last call. At most <paramref name="made"/> new ones are made and <paramref name="changed"/> others read again, the
    /// nearest first; the rest waits for the next call. Many at once go across the cores.
    /// </summary>
    public void Update(int made = int.MaxValue, int changed = int.MaxValue)
    {
        _light.Clear();
        _tile.Clear();
        _layers.Clear();
        ReadTouched();
        TakeBuilt();
        MakePages(made);
        _now.Clear();
        _now.AddRange(_changed);
        if (_now.Count > changed)
        {
            _now.Sort((a, b) => Distance(a.At) != Distance(b.At) ? Distance(a.At).CompareTo(Distance(b.At)) : a.Number.CompareTo(b.Number));
            _now.RemoveRange(changed, _now.Count - changed);
        }
        foreach (Page page in _now)
        {
            _changed.Remove(page);
            if (page.Touched)
            {
                ReadTiles(page, _spareTile);
                if (!_spareTile.AsSpan().SequenceEqual(page.Tile))
                {
                    (page.Tile, _spareTile) = (_spareTile, page.Tile);
                    _tile.Add(page.Number);
                }
            }
            if (page.Relit)
                ReadLight(page);
            Redraw(page);
        }
        foreach (Page page in _redrawn)
            if (Draw(page) || page.Fresh)
            {
                page.Fresh = false;
                _light.Add(page.Number);
            }
        _redrawn.Clear();
        _layers.AddRange(_indexChanged);
        _indexChanged.Clear();
    }

    /// <summary>The pages whose light changed in the last <see cref="Update"/> (<see cref="LightOf"/>).</summary>
    public IReadOnlyList<int> LightChanged => _light;

    /// <summary>The pages whose tiles changed in it (<see cref="TilesOf"/>).</summary>
    public IReadOnlyList<int> TilesChanged => _tile;

    /// <summary>The layers of the index that changed in it (<see cref="IndexOf"/>).</summary>
    public IReadOnlyList<int> IndexChanged => _layers;

    /// <summary>A page's light, RGBA16F: <see cref="Corners"/> rows of as many, from the south-west.</summary>
    public byte[] LightOf(int page) => _numbers[page].Light;

    /// <summary>A page's tiles, RG8: <see cref="Tiles"/> rows of as many, from the south-west; how a shut door's tile is read (<see cref="DoorCellLight.Texel"/>), and the sky over it: 0 for none, 128 through a glass roof, 255 for nothing between.</summary>
    public byte[] TilesOf(int page) => _numbers[page].Tile;

    /// <summary>A layer of the index, R16F: <see cref="IndexBlocks"/> rows of as many blocks; the layer of level z is z modulo <see cref="IndexLevels"/>.</summary>
    public byte[] IndexOf(int layer) => _index[layer] ?? _none;

    /// <summary>The block a page is of.</summary>
    public BlockAt BlockOf(int page) => _numbers[page].At;

    /// <summary>Every page there is.</summary>
    public IEnumerable<int> All
    {
        get
        {
            foreach (Page page in _pages.Values)
                yield return page.Number;
        }
    }

    /// <summary>The pages of a level.</summary>
    public IEnumerable<int> PagesOn(int z)
    {
        foreach (Page page in _pages.Values)
            if (page.At.Z == z)
                yield return page.Number;
    }

    // The next blocks of the window get their pages: the sources that reach them, each measured once, and their tiles.
    private void MakePages(int most)
    {
        var blocks = new List<BlockAt>();
        while (blocks.Count < most && _next.Count > 0 && _free.Count > blocks.Count)
        {
            if (_waiting.Remove(_next[^1]))
                blocks.Add(_next[^1]);
            _next.RemoveAt(_next.Count - 1);
        }
        if (blocks.Count == 0)
            return;
        // (before there are the pages: a source is added to those there are)
        int far = _star.IsNone ? 0 : (TgLightMath.BoundRange(_star.Range, TgLightMath.VisualOffset(_star.OffsetX, _star.OffsetY)) + BlockAt.Tiles) / BlockAt.Tiles;
        foreach (BlockAt block in blocks)
            for (int y = -far; y <= far; y++)
                for (int x = -far; x <= far; x++)
                    ReadStars(block with { X = block.X + x, Y = block.Y + y });
        var unmeasured = new HashSet<Source>();
        foreach (BlockAt block in blocks)
            if (_reaching.TryGetValue(block, out List<Source> near))
                foreach (Source s in near)
                    if (s.Effect == null)
                        unmeasured.Add(s);
        ForEach([.. unmeasured], 16, Measure);
        List<Page> made = blocks.ConvertAll(NewPage);
        ForEach(made, 4, (page, _) =>
        {
            if (_reaching.TryGetValue(page.At, out List<Source> near))
                foreach (Source s in near)
                    Add(page, s, 1);
            ReadTiles(page, page.Tile);
            ReadLight(page);
        });
        foreach (Page page in made)
        {
            _tile.Add(page.Number);
            Redraw(page);
        }
    }

    private Page NewPage(BlockAt block)
    {
        var page = new Page { At = block, Number = _free.Pop() };
        _numbers[page.Number] = page;
        _pages.Add(block, page);
        if (_pages.TryGetValue(block with { Z = block.Z + 1 }, out page.Above))
            page.Above.Below = page;
        if (_pages.TryGetValue(block with { Z = block.Z - 1 }, out page.Below))
            page.Below.Above = page;
        SetIndex(block, page.Number + 1);
        return page;
    }

    private void ForEach<T>(IReadOnlyList<T> items, int share, Action<T, ByondView> work)
    {
        if (items.Count < ParallelPages)
        {
            foreach (T item in items)
                work(item, _view);
            return;
        }
        Parallel.ForEach(Partitioner.Create(0, items.Count, share), range =>
        {
            var view = new ByondView();
            for (int n = range.Item1; n < range.Item2; n++)
                work(items[n], view);
        });
    }

    // What the page has of its tiles and those beside them; texels: what is uploaded of it.
    private void ReadTiles(Page page, byte[] texels)
    {
        page.Touched = false;
        Array.Clear(texels);
        Span<bool> open = stackalloc bool[Tiles * Tiles];
        open.Clear();
        bool opens = false;
        int z = page.At.Z;
        for (int row = 0, i = 0; row < Tiles; row++)
        {
            for (int column = 0; column < Tiles; column++, i++)
            {
                int x = page.At.West - 1 + column, y = page.At.South - 1 + row;
                uint light = 0u;
                bool there = _cells.Holds(x, y, z);
                if (there)
                {
                    texels[i * 2] = DoorCellLight.Texel(_cells, x, y, z, _doorFace);
                    texels[i * 2 + 1] = _cells.SkyOver(x, y, z) switch { Sky.None => 0, Sky.Glass => 128, _ => 255 };
                    open[i] = _cells.OpensBelow(x, y, z);
                    opens |= open[i];
                    light = _cells.BaseLight(x, y, z);
                    // DEVIATION(DV22): no base light on /turf/open/space cells (tg's /area/space is fullbright, areas/misc.dm:7-9)
                    if (light != 0u && _cells.IsSpaceTurf(x, y, z))
                        light = 0u;
                }
                page.Opaque[i] = there && _cells.IsOpaque(x, y, z);
                page.Relit |= page.BaseLight[i] != light;
                page.BaseLight[i] = light;
            }
        }
        page.Reopened = false;
        if (!opens && !page.HasOpening)
            return;
        page.HasOpening = opens;
        for (int j = 0, n = 0; j < Corners; j++)
        {
            for (int i = 0; i < Corners; i++, n++)
            {
                int tile = j * Tiles + i;
                bool opening = open[tile] || open[tile + 1] || open[tile + Tiles] || open[tile + Tiles + 1];
                page.Reopened |= page.Opening[n] != opening;
                page.Opening[n] = opening;
            }
        }
    }

    // The level's own light at the page's corners: tg's normalised, rounded sums (TgLightMath.Normalize) and the light of the areas, never below 0.
    private static void ReadLight(Page page)
    {
        page.Relit = false;
        Span<Half> texels = MemoryMarshal.Cast<byte, Half>(page.Own.AsSpan());
        for (int n = 0; n < Corners * Corners; n++)
        {
            (float r, float g, float b) = CornerLight(page, n);
            (texels[n * 4], texels[n * 4 + 1], texels[n * 4 + 2]) = ((Half)r, (Half)g, (Half)b);
        }
    }

    private static (float R, float G, float B) CornerLight(Page page, int corner)
    {
        TgLightMath.Normalize(page.Sum[corner * 3] / Fixed, page.Sum[corner * 3 + 1] / Fixed, page.Sum[corner * 3 + 2] / Fixed, out float r, out float g, out float b);
        (r, g, b) = (MathF.Max(r, 0f), MathF.Max(g, 0f), MathF.Max(b, 0f));
        // the areas' light at a corner is the mean of the four tiles round it: tg draws it flat on each tile
        int tile = corner / Corners * Tiles + corner % Corners;
        for (int n = 0; n < 4; n++)
        {
            uint light = page.BaseLight[tile + n % 2 + n / 2 * Tiles];
            if (light == 0u)
                continue;
            float alpha = (light & 255u) / 255f * 0.25f;
            r += ((light >> 24) & 255u) / 255f * alpha;
            g += ((light >> 16) & 255u) / 255f * alpha;
            b += ((light >> 8) & 255u) / 255f * alpha;
        }
        return (r, g, b);
    }

    // ---- tall rooms ----
    // tg lights each level of a stack on its own, so a room two levels high (open space over its floor) would have a dark upper half, and a step in the light at the line between
    // the levels. Where a level's open space goes on from the room below, the corners of both take the brighter light, colour by colour: the room's light is one from its floor to its
    // top, whichever level its lamps hang on.

    // The page's light as drawn is to be made again, and that of the levels it shares light with.
    private void Redraw(Page page)
    {
        _redrawn.Add(page);
        for (Page p = page; (p.HasOpening || p.Reopened) && p.Below != null; p = p.Below)
            _redrawn.Add(p.Below);
        for (Page p = page.Above; p != null && (p.HasOpening || p.Reopened); p = p.Above)
            _redrawn.Add(p);
        if (page.Reopened)
            page.Reopened = false;
    }

    // Whether the page's light as drawn changed.
    private bool Draw(Page page)
    {
        page.Own.CopyTo(_spareLight, 0);
        if (page.HasOpening || page.Above is { HasOpening: true })
        {
            for (int n = 0; n < Corners * Corners; n++)
            {
                for (Page p = page; p.Opening[n] && p.Below != null; p = p.Below)
                    Raise(p.Below, n);
                for (Page p = page.Above; p != null && p.Opening[n]; p = p.Above)
                    Raise(p, n);
            }
        }
        if (_spareLight.AsSpan().SequenceEqual(page.Light))
            return false;
        (page.Light, _spareLight) = (_spareLight, page.Light);
        return true;
    }

    private void Raise(Page other, int corner)
    {
        // R, G and B; a light is never negative, and non-negative halfs order as their bits do
        Span<ushort> texel = MemoryMarshal.Cast<byte, ushort>(_spareLight.AsSpan(corner * 8, 6)), from = MemoryMarshal.Cast<byte, ushort>(other.Own.AsSpan(corner * 8, 6));
        for (int n = 0; n < 3; n++)
            texel[n] = Math.Max(texel[n], from[n]);
    }

    // ---- questions ----

    /// <summary>The light of a level's corner without that of the levels over and under it, 0 where there is no page (for tests).</summary>
    public (float R, float G, float B) LightAt(int i, int j, int z) => PageOf(i, j, z, out int corner) is { } page ? CornerLight(page, corner) : default;

    /// <summary>The corner's sums in units of 2^-16 (for tests).</summary>
    public (int R, int G, int B) RawAt(int i, int j, int z)
        => PageOf(i, j, z, out int corner) is { } page ? (page.Sum[corner * 3], page.Sum[corner * 3 + 1], page.Sum[corner * 3 + 2]) : default;

    private Page PageOf(int i, int j, int z, out int corner)
    {
        corner = (j & (BlockAt.Tiles - 1)) * Corners + (i & (BlockAt.Tiles - 1));
        return _pages.GetValueOrDefault(new BlockAt(i >> 4, j >> 4, z));
    }

    /// <summary>Whether a tile within <paramref name="reach"/> tiles of a tile on its level is open to the sky.</summary>
    public bool SeesSky(int x, int y, int z, int reach)
    {
        for (int by = BlockAt.Of(y - reach); by <= BlockAt.Of(y + reach); by++)
        {
            for (int bx = BlockAt.Of(x - reach); bx <= BlockAt.Of(x + reach); bx++)
            {
                var block = new BlockAt(bx, by, z);
                if (!_pages.TryGetValue(block, out Page page))
                {
                    if (!_waiting.Contains(block) && _cells.Holds(block.West, block.South, z))
                        return true; // nothing but open space
                    continue;
                }
                for (int ty = Math.Max(block.South, y - reach); ty <= Math.Min(block.North, y + reach); ty++)
                    for (int tx = Math.Max(block.West, x - reach); tx <= Math.Min(block.East, x + reach); tx++)
                        if (page.Tile[TileIn(page, tx, ty) * 2 + 1] != 0)
                            return true;
            }
        }
        return false;
    }
}
