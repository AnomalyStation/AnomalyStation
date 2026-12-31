using System.Linq;
using System.Runtime.InteropServices;
using Anomaly.Core.DmShim;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Replication;

// M10 slice C (D23, D37, D40; docs/ai/specs/multiplayer.md section 6): interest management. With ReplicatorOptions.Interest set, the shared
// Delta body carries no entity: every entity goes through each session's private block (the lists the observer layer has used since
// version 22), and a session's client holds only the entities its eye is interested in:
// - the chunks (8 by 8 tiles) next to the eye's chunk (InterestOptions.NearChunks), whatever the walls;
// - within the far radius (InterestOptions.FarTiles): the entities of the rooms the eye sees, tg's areas linked through a transparent
//   boundary (two tiles of different areas side by side, neither opaque: a window, an open door, a glass airlock), up to
//   InterestOptions.RoomDepth rooms away, every light source that is not a mob (the client lights the map from them, D24) and
//   every door (the cell-polled types: airlocks, firelocks, windoors, flaps; seen far down a corridor, they must not pop in);
// - the own mob always; a layer entity (a ghost) only within the mob's see_invisible, as before; DEVIATION(DV382): the mob that is the
//   session's client.eye (a camera eye, tg's /mob/eye, INVISIBILITY_OBSERVER) always, as the own mob: the client looks from it.
// An entity it no longer wants is despawned after InterestOptions.HoldTicks, so walking along an edge does not spawn and despawn it.
// Sounds, hearing and radio do not depend on it (D23); the map's cells stay whole.
// The performance plan (docs/ai/specs/performance.md P3.7, P3.8): an entity the sets bring in is queued and spawned nearest the eye first,
// InterestOptions.SpawnBudget a tick (the own mob, the mobs, the near doors, the visuals and what the world made this tick at once); and
// the sets are left past a margin (NearLeaveChunks, FarLeaveTiles, RoomHoldTicks), so walking to and fro over a chunk's border or a
// door's cycle does not send the same things again.
public sealed partial class Replicator
{
    private const int ChunkTiles = 1 << ChunkShift, ChunkShift = 3;

    private readonly InterestOptions _interest;

    // The tick's entity events for the sessions' interest (both layers); the tick's change records are in _layerChanged.
    private readonly List<long> _tickSpawned = new();
    private readonly List<long> _tickMoved = new();

    // Those of them that came to another chunk or area (a visual goes with its host): whether a session wants an entity depends on its tile only for the tiles that a map view shows.
    private readonly List<long> _tickCrossed = new();
    private readonly List<long> _tickDespawned = new();

    // Space: the area of every tile as it was when the indexes were built (open space that nobody needed then: the area that all of it is in), the entities by chunk and by
    // area, and the areas' transparent boundaries.
    private bool _spaceBuilt;
    private Cells<int> _tileArea;
    private int _plainArea = -1;
    private readonly Dictionary<area, int> _areaIndex = new(ReferenceEqualityComparer.Instance);
    private readonly List<HashSet<long>> _areaEntities = new();
    private readonly List<Dictionary<int, int>> _portals = new(); // per area: a neighbour area -> its transparent tile pairs
    private readonly Dictionary<long, SortedList<int, HashSet<long>>> _columns = new(); // the entities of the chunks: by the column of chunks that lie on each other, then by level
    private long _roomsVersion; // grows whenever two areas become linked or unlinked

    /// <summary>True when the replicator filters entities by each session's interest (<see cref="ReplicatorOptions.Interest"/>).</summary>
    public bool InterestOn => _interest != null;

    /// <summary>The areas tg's map has, as the interest indexes them (tests and diagnostics).</summary>
    public int AreaCount => _areaEntities.Count;

    /// <summary>Diagnostics: true when the area of the tile is among the rooms the session's eye sees.</summary>
    public bool SeesArea(int session, int x, int y, int z)
        => _spaceBuilt && _sessions.TryGetValue(session, out SessionState s) && s.SeesArea(AreaAt(x, y, z));

    /// <summary>Diagnostics: true when the session's client holds the entity.</summary>
    public bool Holds(int session, long id) => _sessions.TryGetValue(session, out SessionState s) && s.Holds(id);

    /// <inheritdoc />
    public bool Shows(int session, long id) => !InterestOn || Holds(session, id);

    /// <summary>Diagnostics: the entities the session's client wants and does not have yet (P3.7's queue; tests wait for a join's stream).</summary>
    public int QueuedCount(int session) => _sessions.TryGetValue(session, out SessionState s) ? s.QueuedCount : 0;

    private static long KeyOf(turf t) => TileKey.Of((int)t.x, (int)t.y, (int)t.z);

    private static long ChunkOf(int x, int y, int z) => TileKey.Of((x - 1) >> ChunkShift, (y - 1) >> ChunkShift, z);

    // The column of a chunk: the key of it without its level.
    private static long ColumnOf(long chunk) => chunk & 0xFFFFFFFF;

    private bool Transparent(int cell) => (_tiles[cell].Flags & CellFlags.Opaque) == 0;

    private int AreaAt(int x, int y, int z) => _cells.IndexOf(x, y, z) is >= 0 and var i ? _tileArea[i] : _cells.IsOpen(x, y, z) ? _plainArea : -1;

    private HashSet<long> EntitiesIn(long chunk) => _columns.TryGetValue(ColumnOf(chunk), out var levels) && levels.TryGetValue((int)(chunk >> 32), out HashSet<long> ids) ? ids : null;

    // Builds the indexes once the cells exist (and again after the map's size changed: BuildCells clears _spaceBuilt).
    private void EnsureSpace()
    {
        if (_spaceBuilt || _tiles == null)
            return;
        _spaceBuilt = true;
        _areaIndex.Clear();
        _areaEntities.Clear();
        _portals.Clear();
        _columns.Clear();
        _tileArea = new Cells<int>(_cells);
        int all = _tiles.Count;
        for (int row = 0; row < all; row++)
        {
            int i = _cells.IndexAt(row);
            (int x, int y, int z) = _cells.At(i);
            _tileArea[i] = AreaIndexOf(MapView.Ask(_world, x, y, z)?.loc as area);
        }
        _plainArea = _cells.Grids.Count == 0 ? -1 : AreaIndexOf(MapView.PlainSpace(_world).loc as area);
        for (int row = 0; row < all; row++)
        {
            int i = _cells.IndexAt(row);
            if (!Transparent(i)) continue;
            // every pair of tiles once: with the ones east and north, and with those west and south that the tables do not have
            (int x, int y, int z) = _cells.At(i);
            int area = _tileArea[i];
            LinkIfTransparent(area, x + 1, y, z, +1);
            LinkIfTransparent(area, x, y + 1, z, +1);
            if (_cells.IndexOf(x - 1, y, z) < 0) LinkIfTransparent(area, x - 1, y, z, +1);
            if (_cells.IndexOf(x, y - 1, z) < 0) LinkIfTransparent(area, x, y - 1, z, +1);
        }
        for (int slot = 0; slot < _slotCount; slot++)
            if (_slots[slot].Id != 0) Place(ref _slots[slot]);
        BuildStacks();
        _roomsVersion++;
    }

    // D325: each level's multi-z stack (tg's ZTRAIT_DOWN links a level to the one below it), lowest and highest level, read raw as
    // ReadMapGrid reads the traits; a session holds the chunks round its eye on the levels of the eye's stack that are within reach.
    private int[] _stackLow = Array.Empty<int>(), _stackHigh = Array.Empty<int>();

    private void BuildStacks()
    {
        int top = _cells.Levels;
        _stackLow = new int[top + 1];
        _stackHigh = new int[top + 1];
        DmList levels = MapView.LevelsOf(_world);
        bool LinkedBelow(int z) => MapView.LinkedBelow(levels, z);
        for (int z = 1; z <= top; z++)
            _stackLow[z] = LinkedBelow(z) ? _stackLow[z - 1] : z;
        for (int z = top; z >= 1; z--)
            _stackHigh[z] = z < top && LinkedBelow(z + 1) ? _stackHigh[z + 1] : z;
    }

    private int StackLow(int z) => z >= 1 && z < _stackLow.Length ? _stackLow[z] : z;

    private int StackHigh(int z) => z >= 1 && z < _stackHigh.Length ? _stackHigh[z] : z;

    // How many levels are as high as so many tiles are wide.
    private int LevelsIn(int tiles)
    {
        int level = MotionMath.LevelHeight(LevelHeight.Of(_world).Millimetres);
        return (tiles * MotionMath.SubunitsPerTile + level - 1) / level;
    }

    private int AreaIndexOf(area a)
    {
        if (a == null) return -1;
        if (_areaIndex.TryGetValue(a, out int index)) return index;
        index = _areaEntities.Count;
        _areaIndex.Add(a, index);
        _areaEntities.Add(new HashSet<long>());
        _portals.Add(new Dictionary<int, int>());
        return index;
    }

    // A transparent tile of area a next to another of a different area adds (or removes) one to the two areas' link.
    private void LinkIfTransparent(int a, int x, int y, int z, int delta)
    {
        int other = _cells.IndexOf(x, y, z);
        int b = other >= 0 ? _tileArea[other] : _cells.IsOpen(x, y, z) ? _plainArea : -1;
        if (a < 0 || b < 0 || a == b || other >= 0 && !Transparent(other)) return;
        Link(a, b, delta);
        Link(b, a, delta);
    }

    private void Link(int a, int b, int delta)
    {
        Dictionary<int, int> links = _portals[a];
        links.TryGetValue(b, out int count);
        int now = count + delta;
        if (now <= 0) links.Remove(b);
        else links[b] = now;
        if ((count > 0) != (now > 0)) _roomsVersion++;
    }

    // A tile's opacity changed (a door opened or closed, a wall fell): its links to the next tiles of other areas follow.
    private void OnOpacityChanged(int x, int y, int z, int cell)
    {
        if (!_spaceBuilt) return;
        int delta = Transparent(cell) ? +1 : -1, area = _tileArea[cell];
        LinkIfTransparent(area, x - 1, y, z, delta);
        LinkIfTransparent(area, x + 1, y, z, delta);
        LinkIfTransparent(area, x, y - 1, z, delta);
        LinkIfTransparent(area, x, y + 1, z, delta);
    }

    private void Place(ref Shadow s)
    {
        if (!_cells.Holds(s.X, s.Y, s.Z))
        {
            s.Area = -1;
            s.Chunk = -1;
            return;
        }
        s.Area = AreaAt(s.X, s.Y, s.Z);
        s.Chunk = ChunkOf(s.X, s.Y, s.Z);
        if (s.Area >= 0) _areaEntities[s.Area].Add(s.Id);
        if (!_columns.TryGetValue(ColumnOf(s.Chunk), out var levels)) _columns[ColumnOf(s.Chunk)] = levels = new SortedList<int, HashSet<long>>();
        if (!levels.TryGetValue(s.Z, out HashSet<long> ids)) levels[s.Z] = ids = new HashSet<long>();
        ids.Add(s.Id);
    }

    private void Unplace(ref Shadow s)
    {
        if (s.Area >= 0) _areaEntities[s.Area].Remove(s.Id);
        if (s.Chunk < 0 || EntitiesIn(s.Chunk) is not { } ids) return;
        ids.Remove(s.Id);
        // (nothing stays behind of who only passes through open space)
        int z = (int)(s.Chunk >> 32);
        long column = ColumnOf(s.Chunk);
        if (ids.Count > 0 || _cells.HasField(z)) return;
        _columns[column].Remove(z);
        if (_columns[column].Count == 0) _columns.Remove(column);
    }

    // The interest's part of a spawn, a move and a despawn (Spawn, Examine, Despawn).
    private void NoteSpawned(ref Shadow s)
    {
        if (_spaceBuilt) Place(ref s);
        if (_interest != null) _tickSpawned.Add(s.Id);
    }

    private void NoteMoved(ref Shadow s)
    {
        (long chunk, int area) = (s.Chunk, s.Area);
        if (_spaceBuilt)
        {
            Unplace(ref s);
            Place(ref s);
        }
        if (_interest == null) return;
        _tickMoved.Add(s.Id);
        if (!_spaceBuilt || (s.Chunk, s.Area) != (chunk, area) || s.IsVisual) _tickCrossed.Add(s.Id);
    }

    private void NoteDespawned(ref Shadow s)
    {
        if (_spaceBuilt) Unplace(ref s);
        if (_interest != null) _tickDespawned.Add(s.Id);
    }

    // The turf of an atom: itself or the first turf up its loc chain (tg's get_turf, read without calling tg code).
    private static turf TurfOf(atom a)
    {
        for (int depth = 0; a != null && depth < 64; depth++)
        {
            if (a is turf t) return t;
            a = a.loc;
        }
        return null;
    }

    private sealed partial class SessionState
    {
        private readonly HashSet<long> _held = new();
        private readonly Dictionary<long, long> _unwanted = new(); // held, no longer wanted: id -> the tick it stopped being wanted
        private HashSet<long> _near = new(), _far = new(), _nearWas = new(), _farWas = new(); // columns of chunks (ColumnOf)
        private (int Low, int High) _nearLevels = None, _farLevels = None; // the levels of them
        private HashSet<int> _rooms = new(), _roomsWas = new();
        // P3.8: a room the eye stopped seeing -> the tick it stopped; for RoomHoldTicks its entities the client holds stay, but its mobs (a
        // player behind a shut door leaves after HoldTicks, as before, D40) and nothing new of it is sent (a teleport's old rooms, space
        // through the windows, reach far past what the client ever had)
        private readonly Dictionary<int, long> _roomLeft = new();
        private readonly List<int> _roomsGone = new();
        // A list, not a set: HashSet.Clear zeroes its whole bucket array, which grows to the thousands of a chunk change and then cost
        // every session milliseconds a tick (M10 slice J); an id checked twice is harmless.
        private readonly List<long> _check = new();
        private HashSet<long> _spawnedNow = new();
        private readonly List<long> _expired = new();
        // P3.7: the wanted entities the client does not have yet, spawned nearest the eye first within InterestOptions.SpawnBudget a tick
        // (a step into a new part of the map wanted 400-700 at once: one reliable Delta of 8-26 fragments, built by the client in a burst);
        // their order, consumed from _orderAt and sorted again when the queue gains an entity.
        private readonly HashSet<long> _queued = new();
        private readonly List<Queued> _order = new();
        private int _orderAt;
        private bool _orderStale;
        private readonly HashSet<long> _doorCells = new(); // the tiles of the doors spawned this tick: what lies on them comes with them
        private readonly Queue<(int Area, int Depth)> _bfs = new();
        private HashSet<long> _viewTiles = new(), _viewTilesWas = new(); // M10 slice D: the cells of the map views on the client's screen
        private readonly HashSet<long> _viewChunks = new();
        private bool _hasEye;
        private long _eyeChunk = long.MinValue;
        private int _eyeArea = int.MinValue;
        private int _eyeX, _eyeY, _eyeZ;
        private long _roomsSeen = -1;
        private int _farTiles = -1; // the far radius the sets were last made with (it grows while the view is zoomed, D361)
        internal int ObjectTiles; // version 117: the client's object distance in tiles (0: the server's FarTiles), at most FarTiles
        private float _seeWas = float.NaN, _see;
        private long _own;
        private long _eyeMob, _eyeMobWas; // DV382: the session's client.eye when it is a mob other than its own (a camera eye)

        private static readonly (int Low, int High) None = (0, -1);

        private readonly record struct Queued(int Distance, long Cell, long Id);

        /// <summary>True when the session's client holds the entity (interest on: every entity; off: the observer layer's).</summary>
        public bool Holds(long id) => _held.Contains(id) || _layerHeld.Contains(id);

        public bool SeesArea(int area) => area >= 0 && _rooms.Contains(area);

        /// <summary>Whether a tile is within so many tiles of the session's eye, on its level.</summary>
        public bool IsNear(int x, int y, int z, int tiles) => _hasEye && z == _eyeZ && Math.Abs(x - _eyeX) <= tiles && Math.Abs(y - _eyeY) <= tiles;

        public int QueuedCount => _queued.Count;

        /// <summary>The entities the session's client holds (interest on; tests and diagnostics).</summary>
        public IReadOnlyCollection<long> Held => _held;

        // Fills the block's entity lists: what the session wants now against what its client has.
        private void UpdateInterest(Replicator owner, client player, long ownEntity, long tick, bool full)
        {
            OwnBlock block = Block;
            block.LayerTick = tick;
            block.LayerSpawned.Clear();
            block.LayerChanged.Clear();
            block.LayerDespawned.Clear();
            owner.EnsureSpace();
            InterestOptions options = owner._interest;
            mob viewer = player?.mob;
            _see = viewer == null || viewer.gc_destroyed != null ? -1 : viewer.see_invisible;
            _own = ownEntity;
            _check.Clear();
            _eyeMob = player?.eye is mob eyeMob && eyeMob != viewer && eyeMob.dm_id != 0 ? eyeMob.dm_id : 0;
            if (_eyeMob != _eyeMobWas)
            {
                if (_eyeMobWas != 0) _check.Add(_eyeMobWas);
                _eyeMobWas = _eyeMob;
            }
            _doorCells.Clear();
            if (_spawnedNow.Count > 256) _spawnedNow = new(); // a burst's capacity would be zeroed tick after tick
            else _spawnedNow.Clear();
            if (_see != _seeWas)
            {
                foreach (long id in owner._layerIds) _check.Add(id);
                _seeWas = _see;
            }

            // The eye: tg's client.eye, else the mob; its chunk and area decide the sets.
            turf at = TurfOf(player?.eye ?? viewer);
            bool hasEye = at != null && owner._spaceBuilt && owner._cells.Holds((int)at.x, (int)at.y, (int)at.z);
            long chunk = hasEye ? ChunkOf((int)at.x, (int)at.y, (int)at.z) : long.MinValue;
            int areaNow = hasEye ? owner.AreaAt((int)at.x, (int)at.y, (int)at.z) : int.MinValue;
            // D361: a zoomed first-person view (a scope, binoculars, farsight) draws its fog back by the zoom: the far radius grows by as much
            int farTiles = FarTilesFor(ObjectTiles > 0 ? Math.Min(ObjectTiles, options.FarTiles) : options.FarTiles, viewer);
            if (full || hasEye != _hasEye || chunk != _eyeChunk || areaNow != _eyeArea || owner._roomsVersion != _roomsSeen || farTiles != _farTiles)
            {
                (_nearWas, _near) = (_near, _nearWas);
                (_farWas, _far) = (_far, _farWas);
                (_roomsWas, _rooms) = (_rooms, _roomsWas);
                (var nearLevelsWas, var farLevelsWas) = (_nearLevels, _farLevels);
                _near.Clear();
                _far.Clear();
                _rooms.Clear();
                (_nearLevels, _farLevels) = (None, None);
                if (hasEye)
                {
                    int eyeZ = (int)at.z, cx = ((int)at.x - 1) >> ChunkShift, cy = ((int)at.y - 1) >> ChunkShift;
                    int farChunks = (farTiles + ChunkTiles - 1) / ChunkTiles;
                    for (int dy = -farChunks; dy <= farChunks; dy++)
                        for (int dx = -farChunks; dx <= farChunks; dx++)
                        {
                            long column = TileKey.Of(cx + dx, cy + dy, 0);
                            _far.Add(column);
                            if (Math.Abs(dx) <= options.NearChunks && Math.Abs(dy) <= options.NearChunks) _near.Add(column);
                        }
                    // D325: the levels of the eye's multi-z stack, seen through open space, as far up and down as the tiles go sideways
                    bool same = _hasEye && owner.StackLow(eyeZ) == owner.StackLow(_eyeZ);
                    _nearLevels = LevelsRound(owner, eyeZ, options.NearChunks * ChunkTiles + ChunkTiles, options.NearLeaveChunks * ChunkTiles, same ? nearLevelsWas : None);
                    _farLevels = LevelsRound(owner, eyeZ, farTiles, options.FarLeaveTiles, same ? farLevelsWas : None);
                    // P3.8: a chunk is left only past a margin, so walking to and fro over a chunk's border does not send its column again
                    if (same)
                    {
                        Keep(_near, _nearWas, cx, cy, options.NearChunks + options.NearLeaveChunks);
                        Keep(_far, _farWas, cx, cy, (farTiles + options.FarLeaveTiles + ChunkTiles - 1) / ChunkTiles);
                    }
                    Rooms(owner, areaNow, options.RoomDepth);
                    // P3.8: a room no longer seen (its door shut) is kept for RoomHoldTicks, so the door's next opening does not send it again
                    if (_roomLeft.Count > 0)
                        foreach (int a in _rooms) _roomLeft.Remove(a);
                    if (options.RoomHoldTicks > 0)
                        foreach (int a in _roomsWas)
                            if (!_rooms.Contains(a)) _roomLeft.TryAdd(a, tick);
                }
                else
                {
                    _roomLeft.Clear();
                }
                AddChanged(owner, _near, _nearLevels, _nearWas, nearLevelsWas);
                AddChanged(owner, _far, _farLevels, _farWas, farLevelsWas);
                foreach (int a in _rooms)
                    if (!_roomsWas.Contains(a)) _check.AddRange(owner._areaEntities[a]);
                foreach (int a in _roomsWas)
                    if (!_rooms.Contains(a)) _check.AddRange(owner._areaEntities[a]);
                _hasEye = hasEye;
                _eyeChunk = chunk;
                _eyeArea = areaNow;
                _roomsSeen = owner._roomsVersion;
                _farTiles = farTiles;
            }
            if (hasEye) (_eyeX, _eyeY, _eyeZ) = ((int)at.x, (int)at.y, (int)at.z);
            if (_roomLeft.Count > 0)
            {
                _roomsGone.Clear();
                foreach (KeyValuePair<int, long> pair in _roomLeft)
                    if (tick - pair.Value >= options.RoomHoldTicks) _roomsGone.Add(pair.Key);
                foreach (int a in _roomsGone)
                {
                    _roomLeft.Remove(a);
                    _check.AddRange(owner._areaEntities[a]);
                }
            }

            // M10 slice D (D23, D268): the second eyes, the turfs a map view on the client's screen shows (tg's camera console's
            // cam_screen.vis_contents); an entity on one of them is wanted wherever the eye is.
            (_viewTilesWas, _viewTiles) = (_viewTiles, _viewTilesWas);
            _viewTiles.Clear();
            if (player != null && owner._spaceBuilt)
            {
                DmList screen = player.screen;
                for (int i = 1; i <= screen.Count; i++)
                {
                    // silicons SI4 (DV387): an AI's multicamera window shows the turfs in its vis_contents as a map view does
                    if (screen[(float)i] is not (atom_movable_screen_map_view or atom_movable_screen_movable_pic_in_pic) || screen[(float)i] is not atom_movable_screen view) continue;
                    DmList shown = view.vis_contents;
                    for (int k = 1; k <= shown.Count; k++)
                        if (shown[(float)k] is turf t) _viewTiles.Add(KeyOf(t));
                    if (view.FeedTurfs != null)
                        foreach (turf t in view.FeedTurfs)
                            _viewTiles.Add(KeyOf(t));
                }
            }
            if (!_viewTiles.SetEquals(_viewTilesWas))
            {
                _viewChunks.Clear();
                foreach (long tile in _viewTiles.Concat(_viewTilesWas))
                    if (TileKey.PlaceOf(tile) is var (x, y, z)) _viewChunks.Add(ChunkOf(x, y, z));
                foreach (long key in _viewChunks)
                    if (owner.EntitiesIn(key) is { } ids) _check.AddRange(ids);
            }

            // The tick's events, then every entity whose wanting may have changed; what the world made this tick (a shot, a spark, a
            // dropped item, an opened crate's things) comes at once, what the sets brought in waits in the queue (P3.7).
            _check.AddRange(_viewTiles.Count > 0 || _viewTilesWas.Count > 0 ? owner._tickMoved : owner._tickCrossed);
            if (ownEntity != 0) _check.Add(ownEntity);
            if (_eyeMob != 0) _check.Add(_eyeMob);
            foreach (long id in owner._tickSpawned) Consider(owner, id, tick, true);
            foreach (long id in _check) Consider(owner, id, tick, false);
            if (_queued.Count > 0) SpawnQueued(owner, full ? options.JoinSpawnBudget : options.SpawnBudget);

            // The held entities' changes (a queued one has none: its spawn carries its state then), the despawns, and the unwanted ones
            // whose hold ran out.
            // (By id first: a record is some hundred bytes, and most of the world's changes are not this player's.)
            foreach (long id in owner._layerChangedIds)
                if (_held.Contains(id) && !_spawnedNow.Contains(id)) block.LayerChanged.Add(CollectionsMarshal.GetValueRefOrNullRef(owner._layerChanged, id));
            foreach (long id in owner._tickDespawned)
            {
                if (!_held.Remove(id))
                {
                    _queued.Remove(id);
                    continue;
                }
                _unwanted.Remove(id);
                block.LayerDespawned.Add(id);
            }
            _expired.Clear();
            foreach (KeyValuePair<long, long> pair in _unwanted)
                if (tick - pair.Value >= options.HoldTicks) _expired.Add(pair.Key);
            int despawned = 0;
            foreach (long id in _expired)
            {
                if (despawned >= options.DespawnBudget) break; // the rest stay in _unwanted, expired, for the next ticks
                _unwanted.Remove(id);
                if (owner._index.TryGetValue(id, out int slot) && Wanted(owner, ref owner._slots[slot])) continue;
                if (_held.Remove(id))
                {
                    block.LayerDespawned.Add(id);
                    despawned++;
                }
            }

            block.LayerSpawned.Sort(static (a, b) => a.Id.CompareTo(b.Id));
            block.LayerDespawned.Sort();
        }

        // An entity whose wanting may have changed: held ones start or stop their hold, a new one is spawned at once or queued.
        private void Consider(Replicator owner, long id, long tick, bool made)
        {
            if (!owner._index.TryGetValue(id, out int slot)) return;
            ref Shadow s = ref owner._slots[slot];
            if (!Wanted(owner, ref s))
            {
                if (_held.Contains(id)) _unwanted.TryAdd(id, tick);
                else _queued.Remove(id); // its client never had it: it just leaves the queue
                return;
            }
            _unwanted.Remove(id);
            if (_held.Contains(id)) return;
            // These skip the queue: the own mob, the mobs (they move and act), the doors in the near chunks (the map's shape round the eye,
            // and the client's guess of them, DV179; a far one is queued, nearest first), and a visual, which the client draws on its host,
            // with that host.
            if (made || s.Id == _own || s.IsMob || s.CellPollIndex >= 0 && IsIn(_near, _nearLevels, s.Chunk) || s.IsVisual)
            {
                if (s.IsVisual && s.VisHost != 0 && !_held.Contains(s.VisHost) && owner._index.TryGetValue(s.VisHost, out int host))
                    Spawn(owner, s.VisHost, host);
                if (s.CellPollIndex >= 0) _doorCells.Add(TileKey.Of(s.X, s.Y, s.Z));
                Spawn(owner, id, slot);
            }
            else if (_queued.Add(id))
            {
                _orderStale = true;
            }
        }

        private void Spawn(Replicator owner, long id, int slot)
        {
            _held.Add(id);
            _queued.Remove(id);
            Block.LayerSpawned.Add(StateOf(in owner._slots[slot]));
            _spawnedNow.Add(id);
        }

        // P3.7: the queue, nearest the eye first, at most budget a tick; what lies on the tile of a door spawned this tick comes with it
        // whatever the budget (the client draws a door across a window block, or shutters over a window, from what its tile holds when
        // the door arrives: MapRenderer.AcrossGlass). A tile sorts as one run (distance, then cell), so a queued door's tile follows it
        // at once; a door spawned at once may have its tile anywhere in the order, which is then read to its end. Any other tile cut by
        // the budget is harmless: the client builds its arrivals over frames anyway (EntityLayer.AddPending) and redraws a grille or a
        // neighbour when a window or a wall piece joins later (MapRenderer.Rejoin).
        private void SpawnQueued(Replicator owner, int budget)
        {
            if (_orderStale)
            {
                _order.Clear();
                _orderAt = 0;
                foreach (long id in _queued)
                {
                    if (!owner._index.TryGetValue(id, out int slot)) continue;
                    ref Shadow s = ref owner._slots[slot];
                    int dx = s.X - _eyeX, dy = s.Y - _eyeY;
                    _order.Add(new Queued(s.Z == _eyeZ ? dx * dx + dy * dy : int.MaxValue, TileKey.Of(s.X, s.Y, s.Z), id));
                }
                _order.Sort(static (a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Cell != b.Cell ? a.Cell.CompareTo(b.Cell) : a.Id.CompareTo(b.Id));
                _orderStale = false;
            }
            int spawned = 0;
            bool doorAtOnce = _doorCells.Count > 0;
            for (int i = _orderAt; i < _order.Count; i++)
            {
                Queued q = _order[i];
                if (spawned >= budget && !_doorCells.Contains(q.Cell))
                {
                    if (!doorAtOnce) break;
                    continue;
                }
                if (!_queued.Remove(q.Id)) continue; // spawned at once since, or no longer wanted
                if (!owner._index.TryGetValue(q.Id, out int slot) || !Wanted(owner, ref owner._slots[slot])) continue;
                Spawn(owner, q.Id, slot);
                spawned++;
                if (owner._slots[slot].CellPollIndex >= 0) _doorCells.Add(q.Cell);
            }
            while (_orderAt < _order.Count && !_queued.Contains(_order[_orderAt].Id)) _orderAt++;
            if (_orderAt == _order.Count)
            {
                _order.Clear();
                _orderAt = 0;
            }
        }

        // Whether a chunk is one of a set's.
        private static bool IsIn(HashSet<long> columns, (int Low, int High) levels, long chunk)
            => chunk >= 0 && (int)(chunk >> 32) is var z && z >= levels.Low && z <= levels.High && columns.Contains(ColumnOf(chunk));

        // The levels of the eye's stack within so many tiles over and under it, and of those it had (was) the ones within `leave` tiles more.
        private static (int Low, int High) LevelsRound(Replicator owner, int z, int tiles, int leave, (int Low, int High) was)
        {
            int reach = owner.LevelsIn(tiles), margin = owner.LevelsIn(leave), low = z - reach, high = z + reach;
            if (was != None)
                (low, high) = (Math.Clamp(was.Low, low - margin, low), Math.Clamp(was.High, high, high + margin));
            return (Math.Max(low, owner.StackLow(z)), Math.Min(high, owner.StackHigh(z)));
        }

        // The columns of was within leave chunks of the eye's (cx, cy) stay in now.
        private static void Keep(HashSet<long> now, HashSet<long> was, int cx, int cy, int leave)
        {
            foreach (long column in was)
                if (TileKey.PlaceOf(column) is var (x, y, _) && Math.Abs(x - cx) <= leave && Math.Abs(y - cy) <= leave)
                    now.Add(column);
        }

        // The entities in what a set has now and had not, and in what it had and has no more, are to be looked at again.
        private void AddChanged(Replicator owner, HashSet<long> now, (int Low, int High) levels, HashSet<long> was, (int Low, int High) levelsWas)
        {
            foreach (long column in now)
                AddIn(owner, column, levels, was.Contains(column) ? levelsWas : None);
            foreach (long column in was)
                AddIn(owner, column, levelsWas, now.Contains(column) ? levels : None);
        }

        private void AddIn(Replicator owner, long column, (int Low, int High) levels, (int Low, int High) without)
        {
            if (levels == without || !owner._columns.TryGetValue(column, out var chunks)) return;
            for (int k = 0; k < chunks.Count; k++)
            {
                int z = chunks.GetKeyAtIndex(k);
                if (z >= levels.Low && z <= levels.High && (z < without.Low || z > without.High)) _check.AddRange(chunks.GetValueAtIndex(k));
            }
        }

        // The rooms the eye sees: its area and the areas linked to it, up to depth links away.
        private void Rooms(Replicator owner, int start, int depth)
        {
            if (start < 0) return;
            _rooms.Add(start);
            _bfs.Clear();
            _bfs.Enqueue((start, 0));
            while (_bfs.Count > 0)
            {
                (int area, int d) = _bfs.Dequeue();
                if (d >= depth) continue;
                foreach (int next in owner._portals[area].Keys)
                    if (_rooms.Add(next)) _bfs.Enqueue((next, d + 1));
            }
        }

        /// <summary>The far radius in tiles for the viewer: <paramref name="farTiles"/> times the reach of its view's zoom (ViewZoom).</summary>
        internal static int FarTilesFor(int farTiles, mob viewer)
        {
            float zoom = viewer == null || viewer.gc_destroyed != null ? 1f : ViewZoom.Of(viewer);
            return zoom <= 1f ? farTiles : (int)Math.Ceiling(farTiles * ViewZoom.Reach(zoom));
        }

        private bool Wanted(Replicator owner, ref Shadow s)
        {
            if (s.Id == _eyeMob && s.Chunk >= 0) return true; // DV382: the camera eye the client looks from
            if (s.Id == _own) return true; // even above its own see_invisible (an invisimin mob): the client plays from it
            if (s.Layer != 0 && s.Invisibility > _see) return false;
            if (s.IsVisual && s.VisHost != 0 && owner._index.TryGetValue(s.VisHost, out int host))
                return Wanted(owner, ref owner._slots[host]); // a flick visual goes with its host
            if (s.Chunk < 0) return false;
            if (_viewTiles.Count > 0 && _viewTiles.Contains(TileKey.Of(s.X, s.Y, s.Z))) return true; // M10 slice D
            if (!_hasEye) return false;
            if (IsIn(_near, _nearLevels, s.Chunk)) return true;
            if (!IsIn(_far, _farLevels, s.Chunk)) return false;
            if (!s.IsMob && !s.Light.IsNone) return true;
            if (s.CellPollIndex >= 0) return true; // doors are part of the map's shape: seen down a long corridor, they must not pop in
            return s.Area >= 0 && (_rooms.Contains(s.Area) || !s.IsMob && _roomLeft.ContainsKey(s.Area) && _held.Contains(s.Id));
        }
    }
}

/// <summary>M10 slice C: the interest settings (docs/ai/specs/multiplayer.md section 6).</summary>
public sealed class InterestOptions
{
    /// <summary>The chunks around the eye's chunk a session always holds, whatever the walls (1: the 3 by 3 chunks, at least 8 tiles each way).</summary>
    public int NearChunks { get; init; } = 1;

    /// <summary>How far, in tiles, a session holds the rooms it sees and the light sources (64 tiles, 128 m: past the client's medium view distance).</summary>
    public int FarTiles { get; init; } = 64;

    /// <summary>How many transparent links away from the eye's area a room is seen (2: through a window into a room and its window beyond).</summary>
    public int RoomDepth { get; init; } = 2;

    /// <summary>How long an entity a session no longer wants stays with its client before it is despawned (40 ticks, 2 s).</summary>
    public int HoldTicks { get; init; } = 40;

    /// <summary>P3.8: a near chunk is left only this many chunks beyond <see cref="NearChunks"/> (1: entered in the 3 by 3, left outside the 5 by 5).</summary>
    public int NearLeaveChunks { get; init; } = 1;

    /// <summary>P3.8: the far radius is left only this many tiles beyond <see cref="FarTiles"/> (8: one chunk).</summary>
    public int FarLeaveTiles { get; init; } = 8;

    /// <summary>P3.8: a room the eye no longer sees (its door shut) keeps what the client holds of it this long (100 ticks, 5 s; not its mobs), so a door's cycle does not send the room again.</summary>
    public int RoomHoldTicks { get; init; } = 100;

    /// <summary>P3.7: the queued entities a session's block spawns in a tick, nearest the eye first (150: 4-8 KB a Delta on MetaStation, within 8 fragments).</summary>
    public int SpawnBudget { get; init; } = 150;

    /// <summary>P3.7: the queued entities the join's Snapshot spawns; the rest follow at <see cref="SpawnBudget"/> a tick.</summary>
    public int JoinSpawnBudget { get; init; } = 1000;

    /// <summary>
    /// P3.8: the held entities whose hold ran out a session's block despawns in a tick; the rest stay held for the next ticks (a room set
    /// left whole is thousands at once, 119 ms of the client's frame; 300 still took 18 ms). What the world deleted is despawned at once whatever the budget.
    /// </summary>
    public int DespawnBudget { get; init; } = 100;

    internal void Validate()
    {
        if (NearChunks < 0) throw new ArgumentOutOfRangeException(nameof(NearChunks), NearChunks, "not negative");
        if (FarTiles < 0) throw new ArgumentOutOfRangeException(nameof(FarTiles), FarTiles, "not negative");
        if (RoomDepth < 0) throw new ArgumentOutOfRangeException(nameof(RoomDepth), RoomDepth, "not negative");
        if (HoldTicks < 0) throw new ArgumentOutOfRangeException(nameof(HoldTicks), HoldTicks, "not negative");
        if (NearLeaveChunks < 0) throw new ArgumentOutOfRangeException(nameof(NearLeaveChunks), NearLeaveChunks, "not negative");
        if (FarLeaveTiles < 0) throw new ArgumentOutOfRangeException(nameof(FarLeaveTiles), FarLeaveTiles, "not negative");
        if (RoomHoldTicks < 0) throw new ArgumentOutOfRangeException(nameof(RoomHoldTicks), RoomHoldTicks, "not negative");
        if (SpawnBudget < 1) throw new ArgumentOutOfRangeException(nameof(SpawnBudget), SpawnBudget, "at least 1");
        if (JoinSpawnBudget < 1) throw new ArgumentOutOfRangeException(nameof(JoinSpawnBudget), JoinSpawnBudget, "at least 1");
        if (DespawnBudget < 1) throw new ArgumentOutOfRangeException(nameof(DespawnBudget), DespawnBudget, "at least 1");
    }
}
