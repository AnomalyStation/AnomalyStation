using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;

namespace Anomaly.Core.Tg;

/// <summary>
/// What reaches into each tile (docs/ai/specs/real-3d.md, section 5.1): an alarm stands on one tile and hangs over another, so a shot, a hand or a body asks a tile for
/// everything whose shape is there. Mobs, mechs and ridden vehicles are bodies and not in it. It is kept up to date as things move, turn, open and break: the engine
/// names what changed (<see cref="IReplicationHintSink"/>), and the next question takes the shapes of those things anew.
/// </summary>
public sealed class ShapeIndex
{
    /// <summary>A thing with a shape, or a dense one without (which fills its tiles).</summary>
    public sealed class Solid
    {
        internal Solid(atom_movable thing) => Thing = thing;

        public atom_movable Thing { get; }

        public DrawnAs Drawn { get; internal set; }

        /// <summary>The hit shape; empty for a flat picture.</summary>
        public IReadOnlyList<ShapePart> Hit { get; internal set; } = [];

        /// <summary>What moving bodies bump into, and whom it stops (<see cref="WalkShapes"/>).</summary>
        public IReadOnlyList<ShapeBox> Walk { get; internal set; } = [];

        public Stops Stops { get; internal set; }

        /// <summary>What a body has to know of its boxes (<see cref="WalkBox.Passes"/>, <see cref="WalkBox.Kind"/>).</summary>
        internal ushort Passes;
        internal BoxKind Boxes;

        /// <summary>The side a flight of stairs leads up to (<see cref="WalkTile.Rise"/>), 0 for anything else.</summary>
        internal byte Rise;

        // Whether its boxes are among those of its tiles: it stops bodies or things, or it carries them. Those of a loose thing are not, it has one of its own (Loose).
        internal bool Counts => !IsLoose && (Stops == Stops.Everybody || Boxes != BoxKind.None);

        /// <summary>How a thing that nobody bolted down moves (<see cref="MotionParams.Cargo"/>); null for a fixed one.</summary>
        internal MotionParams? Loose
        {
            get => (MotionParams?)_loose;
            set => _loose = value;
        }

        internal bool IsLoose => _loose != null;

        // Boxed: the numbers are many, and nearly every thing is a fixed one without them.
        private object _loose;

        // Where its shapes are: in the middle of its tile, but for a loose one.
        internal MotionState At;

        // Whether bodies meet the same as they met of another.
        internal bool StandsLike(Solid other)
            => Rise == (other?.Rise ?? 0) && Counts == (other?.Counts ?? false)
                && (!Counts || Stops == other.Stops && Passes == other.Passes && Boxes == other.Boxes && Walk.SequenceEqual(other.Walk));

        /// <summary>Its hit shape as bodies and thrown things meet it: of a table on its feet the room between the legs too (<see cref="ThingShapes.TableBlock"/>).</summary>
        internal IReadOnlyList<ShapePart> Filled => Kind == RenderKind.Table && Drawn == DrawnAs.Piece ? _filled ??= [ThingShapes.TableBlock((int)On.x, (int)On.y)] : Hit;

        /// <summary>The model it is drawn as, else null.</summary>
        internal ModelEntry Model => Drawn != DrawnAs.Model ? null : _model ??= ThingShapes.ModelOf(AtomShapes.LookOf(Thing));

        /// <summary>Whether it hangs on a wall as a 3D model (an APC, an extinguisher cabinet).</summary>
        internal bool Hangs => Model?.Rule == ModelRule.Wall && Dm.truthy(Thing.anchored);

        /// <summary>The drawn pixels of a furniture or a machine drawn as a flat picture, as large as the client draws it; null for any other thing.</summary>
        internal BodyPicture Picture => _picture ??= Drawn == DrawnAs.Picture && Thing is obj_structure or obj_machinery ? AtomShapes.PictureOf(Thing, (byte)Dm.num(Thing.dir)) : null;

        private ShapePart[] _filled;
        private ModelEntry _model;
        private BodyPicture _picture;
        internal RenderKind Kind;
        internal turf On;
        internal float Density;
        internal bool Bolted;
        internal bool? TileWasSolid; // for a door whose picture does not say whether it is shut
        internal (int X, int Y, int Z)[] Tiles = [];
    }

    /// <summary>What is in the way of bodies on a tile, and whose it is: a box's <see cref="WalkBox.Thing"/> n is the n-th of the things.</summary>
    public sealed record Ground(WalkTile Boxes, IReadOnlyList<atom_movable> Things)
    {
        public static readonly Ground Empty = new(WalkTile.Empty, []), Wall = new(WalkTile.Wall, []), Space = new(WalkTile.Space, []);
    }

    private static IReadOnlyList<Solid> Nothing => [];

    private readonly World _world;
    private readonly ModelPose.Surroundings _around;
    private readonly Dictionary<long, Solid> _things = new();
    private readonly Dictionary<(int X, int Y, int Z), List<Solid>> _tiles = new();
    private readonly Dictionary<(int X, int Y, int Z), Ground> _grounds = new(); // of tiles with something on them
    private readonly HashSet<(int X, int Y, int Z)> _reshaped = new();
    private readonly HashSet<long> _changed = new();
    private readonly HashSet<long> _rides = new();
    private readonly HashSet<(int X, int Y, int Z)> _rebuilt = new(); // tiles whose floor or wall is a new one
    private readonly Dictionary<long, (int X, int Y, int Z)> _holders = new(); // what keeps one over a hole (a lattice, a ladder, a lift), and on which tile
    private readonly Dictionary<(int X, int Y, int Z), (WalkTile Shape, long Tick)> _coming = new(); // what tiles are about to be, and from which tick on
    private readonly HashSet<long> _gateways = new(); // each as high as the room over it
    private LooseThings _loose;
    private readonly HashSet<long> _stirred = new(); // the loose things that moved or changed since the replicator last asked
    private readonly List<(int, int, int)> _reached = new(); // (of PlaceAt)
    private readonly List<ShapePart> _parts = new(); // (of Shape, as the next)
    private readonly List<ShapeBox> _boxes = new();
    private readonly HashSet<long> _beside = new(); // (of Refresh, as the next)
    private readonly PlanProbe _probe;
    private readonly Action _forgetProbed;
    private Hints _hints;
    private datum_controller_subsystem_mapping _mapping;
    private long _newest;
    private WayGrid _ways;

    public ShapeIndex(World world)
    {
        _world = world;
        _around = AtomShapes.Around(world);
        (_probe, _forgetProbed) = AtomShapes.LastingProbeOf(world);
        CeilingSystem.Of(world).Changed += (x, y, z) =>
        {
            if (_hints == null)
                return;
            NoteGateways(x, y, z, _changed);
            if (MapView.Ask(_world, x, y, z + 1) is turf_open_space)
                Reopen((x, y, z)); // (the roof under open space)
        };
    }

    /// <summary>The world's index, filled at the first question (a server asks when joins open).</summary>
    public static ShapeIndex Of(World world) => world.GetExtension(static w => new ShapeIndex(w));

    /// <summary>The vehicles one rides, wherever they are: bodies, which are in no tile here (<see cref="Bodies"/>).</summary>
    internal IReadOnlyCollection<long> Rides
    {
        get
        {
            Refresh();
            return _rides;
        }
    }

    /// <summary>The loose things that stand on the levels, or that somebody drags, where they are now: their boxes come on top of those of the tiles (<see cref="WalkAt"/>).</summary>
    internal LooseThings Loose
    {
        get
        {
            Refresh();
            return _loose;
        }
    }

    /// <summary>A loose thing is somewhere else now, with all its shapes.</summary>
    internal void Shift(atom_movable thing, in MotionState state)
    {
        Refresh();
        if (!_things.TryGetValue(thing.dm_id, out Solid solid) || solid.Loose is not { } loose)
            return;
        Move(solid, in state);
        _loose.Put(thing.dm_id, in state, in loose);
        _stirred.Add(thing.dm_id);
    }

    /// <summary>
    /// A thing went some tiles and levels away along with the tile it is on (<see cref="FarDrift"/>): what is known of its shape stays, only the place is another. A loose
    /// thing's is told by <see cref="Shift"/>.
    /// </summary>
    /// <param name="tell">Whether the replicator is to hear of it.</param>
    internal void WentAlong(atom_movable thing, int east, int north, int levels, bool tell)
    {
        Refresh();
        if (_things.TryGetValue(thing.dm_id, out Solid solid) && !solid.IsLoose)
        {
            if (solid.Counts || solid.Rise != 0)
                _changed.Add(thing.dm_id); // (it is part of what bodies meet on its tiles)
            MotionState at = solid.At;
            (at.X, at.Y, at.Z) = (at.X + east * MotionMath.SubunitsPerTile, at.Y + north * MotionMath.SubunitsPerTile, at.Z + levels);
            Move(solid, in at);
        }
        if (tell)
            _hints.Tell(thing);
    }

    private void Move(Solid solid, in MotionState to)
    {
        (int, int, int)[] before = solid.Tiles;
        PlaceAt(solid, in to);
        if (ReferenceEquals(before, solid.Tiles))
            return;
        Leave(solid, before);
        Enter(solid);
    }

    /// <summary>Where a thing is that moves when somebody drags it or walks against it, and how it does; false for one that stays.</summary>
    public bool TryGetLoose(long id, out MotionState at, out MotionParams body) => Loose.TryGet(id, out at, out body);

    /// <summary>The things that are loose, or were, and that moved or changed since this was last asked.</summary>
    public long[] TakeStirred()
    {
        Refresh();
        long[] ids = _stirred.Count == 0 ? [] : _stirred.ToArray();
        Empty(_stirred);
        return ids;
    }

    /// <summary>Everything whose shape reaches into the tile, in no order that means anything.</summary>
    public IReadOnlyList<Solid> At(int x, int y, int z)
    {
        Refresh();
        if (!_tiles.TryGetValue((x, y, z), out List<Solid> there))
            return Nothing;
        foreach (Solid solid in there)
            CheckDensity(solid);
        if (_changed.Count == 0)
            return there;
        Refresh();
        return _tiles.TryGetValue((x, y, z), out there) ? there : Nothing;
    }

    /// <summary>What is in the way of bodies on a tile, without the loose things (<see cref="Loose"/>).</summary>
    public Ground WalkAt(int x, int y, int z)
    {
        if (MapView.Ask(_world, x, y, z) is not { } cell || Dm.truthy(cell.density))
            return Ground.Wall;
        IReadOnlyList<Solid> there = At(x, y, z);
        if (there.Count == 0 && cell is not turf_open_openspace)
            return IsThrough(cell, x, y, z) ? Ground.Space : Ground.Empty;
        if (!_grounds.TryGetValue((x, y, z), out Ground ground))
            _grounds.Add((x, y, z), ground = GroundOf(x, y, there, IsHole(cell, x, y, z), IsThrough(cell, x, y, z)));
        return ground;
    }

    /// <summary>Whether level <paramref name="z"/> stands right on the one below (<see cref="MapView.LinkedBelow(World, int)"/>, without a look at every subsystem).</summary>
    internal bool LinkedBelow(int z)
        => MapView.LinkedBelow((_mapping ??= Dm.each<datum_controller_subsystem_mapping>(TgState.Of(_world).Master?.subsystems).FirstOrDefault())?.z_list, z);

    // Whether one who comes onto the tile falls to the level below (tg's can_z_move down: zPassOut of the one tile, zPassIn of the other).
    private bool IsHole(turf cell, int x, int y, int z)
        => cell is turf_open_openspace && !Dm.truthy(cell.force_no_gravity) && LinkedBelow(z) && MapView.Ask(_world, x, y, z - 1) is turf_open below
            && !Holds(cell, Defines.BLOCK_Z_OUT_DOWN) && !Holds(below, Defines.BLOCK_Z_IN_DOWN);

    // Whether one who flies gets through the tile to the level below, and back up: tg's zPassOut of the one tile and zPassIn of the other, both ways at once.
    private bool IsThrough(turf cell, int x, int y, int z)
        => cell is turf_open_openspace or turf_open_space && LinkedBelow(z) && MapView.Ask(_world, x, y, z - 1) is turf_open below
            && (cell is turf_open_openspace or turf_open_space_openspace || !Roofed(_world, below, x, y, z - 1))
            && !Holds(cell, Defines.BLOCK_Z_OUT_DOWN | Defines.BLOCK_Z_IN_UP) && !Holds(below, Defines.BLOCK_Z_IN_DOWN | Defines.BLOCK_Z_OUT_UP);

    /// <summary>Whether a turf under plain space has a roof over it (a room of the station), which keeps the levels apart. Space has none.</summary>
    internal static bool Roofed(World world, turf below) => Roofed(world, below, (int)below.x, (int)below.y, (int)below.z);

    private static bool Roofed(World world, turf below, int x, int y, int z)
        => below is not turf_open_space && CeilingSystem.Of(world) is not { Initialized: true } || CeilingSystem.Of(world).At(x, y, z).Exists;

    internal static bool Holds(turf cell, int flag)
    {
        foreach (atom thing in cell.dm_held)
            if (thing is obj holder && ((int)Dm.num(holder.obj_flags) & flag) != 0)
                return true;
        return false;
    }

    /// <summary>Where creatures find room between the shapes: kept up from the first time one looks for a way.</summary>
    internal WayGrid Ways => _ways ??= new WayGrid(LocomotionSeam.CollisionView(_world));

    private void Reshape((int X, int Y, int Z) tile)
    {
        _reshaped.Add(tile);
        _ways?.Forget(tile.X, tile.Y, tile.Z);
    }

    /// <summary>The tiles on which bodies may meet something else than when this was last asked (the server sends those to the clients).</summary>
    public (int X, int Y, int Z)[] TakeReshaped()
    {
        Refresh();
        (int X, int Y, int Z)[] tiles = _reshaped.Count == 0 ? [] : _reshaped.ToArray();
        Empty(_reshaped);
        return tiles;
    }

    /// <summary>
    /// A door begins to open or to shut, and after these waits of its own (tg's sleeps, in tenths of a second) it lets bodies through or stops them. How its tiles will be
    /// then is worked out now: the server tells the clients ahead (<see cref="TakeComing"/>), so that one's own body goes through it in the same tick on both sides.
    /// </summary>
    internal static void Foretell(obj_machinery_door door, bool shut, params ReadOnlySpan<float> waits)
    {
        World world = World.Current;
        long tick = world.Tick;
        foreach (float wait in waits)
            tick += Scheduler.TicksFromDeciseconds(wait);
        ShapeIndex index = Of(world);
        if (tick > world.Tick && index._hints != null) // (null: nobody has asked for shapes yet)
            index.Foretell(door, shut, tick);
    }

    private void Foretell(obj_machinery_door door, bool shut, long tick)
    {
        Solid now = Find(door), then = Shape(door, AtomShapes.ProbeOf(_world), shut ? 1f : 0f);
        foreach ((int x, int y, int z) in (now?.Tiles ?? []).Union(then?.Tiles ?? []))
        {
            if (MapView.Ask(_world, x, y, z) is not { } cell || Dm.truthy(cell.density))
                continue;
            List<Solid> there = At(x, y, z).Where(s => s.Thing != door).ToList();
            if (then != null)
                there.Add(then);
            _coming[(x, y, z)] = (GroundOf(x, y, there, IsHole(cell, x, y, z), IsThrough(cell, x, y, z)).Boxes, tick);
        }
    }

    /// <summary>What doors said since this was last asked (<see cref="Foretell(obj_machinery_door, bool, ReadOnlySpan{float})"/>): how a tile will be, and from which tick on.</summary>
    public (int X, int Y, int Z, WalkTile Shape, long Tick)[] TakeComing()
    {
        if (_coming.Count == 0)
            return [];
        var coming = _coming.Select(c => (c.Key.X, c.Key.Y, c.Key.Z, c.Value.Shape, c.Value.Tick)).ToArray();
        _coming.Clear();
        return coming;
    }

    private static Ground GroundOf(int x, int y, IReadOnlyList<Solid> there, bool hole, bool through)
    {
        const int half = MotionMath.SubunitsPerTile / 2;
        // a level's shapes count from the west and south edges of its first tile, bodies from the middles
        int west = (x - 1) * MotionMath.SubunitsPerTile + half, south = (y - 1) * MotionMath.SubunitsPerTile + half;
        var boxes = new List<(WalkBox Box, atom_movable Thing)>();
        byte rise = 0;
        foreach (Solid solid in there)
        {
            if (solid.Rise != 0 && ((int)solid.On.x, (int)solid.On.y) == (x, y))
                rise = solid.Rise;
            if (!solid.Counts)
                continue;
            foreach (ShapeBox box in solid.Walk)
            {
                (int w, int e) = (Math.Max(-half, box.X0 - west), Math.Min(half, box.X1 - west));
                (int s, int n) = (Math.Max(-half, -box.Z1 - south), Math.Min(half, -box.Z0 - south));
                if (w < e && s < n)
                    boxes.Add((new WalkBox((short)w, (short)s, (short)e, (short)n, (short)Math.Max(0, box.Y0), (short)Math.Max(0, box.Y1), solid.Passes, solid.Boxes), solid.Thing));
            }
        }
        if (boxes.Count == 0)
            return rise != 0 || hole ? new Ground(new WalkTile([], hole, rise, through), []) : through ? Ground.Space : Ground.Empty;
        // tiles that look alike are to be alike, whatever came first (what is in a body's way is not to be cut off)
        (WalkBox Box, atom_movable Thing)[] sorted = boxes.OrderBy(b => (b.Box.Kind & (BoxKind.Low | BoxKind.Things)) != 0).ThenBy(b => b.Box.West).ThenBy(b => b.Box.South).ThenBy(b => b.Box.East).ThenBy(b => b.Box.North)
            .ThenBy(b => b.Box.Bottom).ThenBy(b => b.Box.Top).ThenBy(b => b.Box.Passes).ThenBy(b => b.Box.Kind).ToArray();
        var things = new List<atom_movable>();
        var all = new WalkBox[Math.Min(sorted.Length, MostBoxes)];
        for (int i = 0; i < all.Length; i++)
        {
            int number = things.IndexOf(sorted[i].Thing);
            if (number < 0)
            {
                number = things.Count;
                things.Add(sorted[i].Thing);
            }
            all[i] = sorted[i].Box with { Thing = (byte)(number + 1) };
        }
        return new Ground(new WalkTile(all, hole, rise, through), things);
    }

    // (a pile of a hundred crates on one tile is as solid as its first ones)
    internal const int MostBoxes = 64;

    /// <summary>The shape of one thing; null for a thing without one (a picture nobody bumps into, dragged or not, a mob, a thing in a bag).</summary>
    public Solid Find(atom_movable thing)
    {
        Refresh();
        if (_things.TryGetValue(thing.dm_id, out Solid solid))
            CheckDensity(solid);
        if (_changed.Count > 0)
            Refresh();
        return _things.GetValueOrDefault(thing.dm_id) is { } found && (found.Hit.Count > 0 || found.Walk.Count > 0 || found.Rise != 0) ? found : null;
    }

    /// <summary>Something of a thing changed that has no notice of its own (whether one stands on it).</summary>
    internal void Changed(atom_movable thing) => _changed.Add(thing.dm_id);

    // Density has no change notice of its own, nor has whether a thing is bolted down.
    private void CheckDensity(Solid solid)
    {
        if (solid.Density != solid.Thing.density || solid.Bolted != Dm.truthy(solid.Thing.anchored) || solid.TileWasSolid is { } was && was != LocomotionSeam.IsSolidByFixed(_world, (int)solid.On.x, (int)solid.On.y, (int)solid.On.z))
            _changed.Add(solid.Thing.dm_id);
    }

    /// <summary>Takes the shapes of what changed since the last question. The first time it looks at every thing of the map.</summary>
    public void Refresh()
    {
        PresentationSinks sinks = PresentationSinks.Of(_world);
        if (_hints == null || !ReferenceEquals(sinks.Replication, _hints)) // the first time, or a replicator was attached since: what it missed is unknown
        {
            sinks.Replication = _hints = new Hints(this, sinks.Replication);
            _loose = new LooseThings { Changed = (x, y, z) => _ways?.Forget(x, y, z) };
            _things.Clear();
            _tiles.Clear();
            _grounds.Clear();
            _holders.Clear();
            _gateways.Clear();
            _newest = 0;
        }
        for (long high = _world.Objects.HighestId; _newest < high;)
        {
            if (!_world.Objects.TryGetNextLive(_newest, out long id, out object made))
                (id, made) = (high, null);
            if (made is obj)
                _changed.Add(id);
            _newest = id;
        }
        if (_changed.Count == 0 && _rebuilt.Count == 0)
            return;
        // a visual held in view is drawn as a part of its holder (a solar panel's head)
        var visuals = new Queue<long>(_changed);
        while (visuals.TryDequeue(out long id))
            if (_world.Objects.TryGet(id, out object known) && known is obj { dm_loc_raw: not turf } visual && visual.dm_current_vis_holders() is { } holders)
                foreach (atom holder in holders)
                    if (holder is obj && _changed.Add(holder.dm_id))
                        visuals.Enqueue(holder.dm_id);
        PlanProbe probe = _probe;
        _forgetProbed(); // (what it saw holds while nothing changes)
        HashSet<long> beside = _beside;
        foreach (long id in _changed)
            Take(id, probe, beside);
        // A door's facing, a lamp's mount and a window's joints come from what stands around them.
        foreach ((int x, int y, int z) in _rebuilt)
        {
            NoteAround(x, y, z, beside);
            NoteGateways(x, y, z, beside);
            Reopen((x, y, z));
        }
        foreach (long id in beside)
            if (!_changed.Contains(id))
                Take(id, probe, null);
        Empty(_changed);
        Empty(_rebuilt);
        Empty(beside);
    }

    // Empties a set. One that held the whole map (the first question) gives its room back: every later emptying would wipe all of it.
    private static void Empty<T>(HashSet<T> set)
    {
        bool grown = set.Count > 10_000;
        set.Clear();
        if (grown)
            set.TrimExcess();
    }

    private void NoteAround(int x, int y, int z, HashSet<long> beside)
    {
        void Note(int nx, int ny, int nz)
        {
            if (MapView.TurfAt(_world, nx, ny, nz) is { } cell)
                foreach (atom thing in cell.dm_held)
                    if (_things.ContainsKey(thing.dm_id))
                        beside.Add(thing.dm_id);
        }
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                Note(x + dx, y + dy, z);
        Note(x, y, z - 1);
        Note(x, y, z + 1);
    }

    // A floor or a roof that comes or goes over a gateway makes it lower or higher (ModelMesh.GatewayScale).
    private void NoteGateways(int x, int y, int z, HashSet<long> changed)
    {
        foreach (long id in _gateways)
            if (_things.TryGetValue(id, out Solid gate) && z >= gate.On.z && z <= gate.On.z + 2 && Math.Abs(x - gate.On.x) <= 2 && Math.Abs(y - gate.On.y) <= 2)
                changed.Add(id);
    }

    /// <summary>An opening has weight now, so that one falls through it, or none any more.</summary>
    internal void Reopened(turf opening) => _rebuilt.Add(((int)opening.x, (int)opening.y, (int)opening.z));

    // A tile and the one above it may have a floor now, or none.
    private void Reopen((int X, int Y, int Z) tile)
    {
        for (int z = tile.Z; z <= tile.Z + 1; z++)
            if (MapView.Ask(_world, tile.X, tile.Y, z) != null)
            {
                _grounds.Remove((tile.X, tile.Y, z));
                Reshape((tile.X, tile.Y, z));
            }
    }

    // A thing that keeps one over a hole came, went or moved.
    private void TakeHolder(long id, object known)
    {
        const int holds = Defines.BLOCK_Z_OUT_DOWN | Defines.BLOCK_Z_IN_DOWN | Defines.BLOCK_Z_OUT_UP | Defines.BLOCK_Z_IN_UP;
        (int X, int Y, int Z)? now = known is obj { dm_loc_raw: turf on } thing && ((int)Dm.num(thing.obj_flags) & holds) != 0 ? ((int)on.x, (int)on.y, (int)on.z) : null;
        (int X, int Y, int Z)? before = _holders.TryGetValue(id, out (int, int, int) at) ? at : null;
        if (now == before)
            return;
        if (before is { } left)
            Reopen(left);
        if (now is not { } tile)
        {
            _holders.Remove(id);
            return;
        }
        _holders[id] = tile;
        Reopen(tile);
    }

    // Takes a thing's shape anew. A shaped piece that came, went or became another tells its neighbours.
    private void Take(long id, PlanProbe probe, HashSet<long> beside)
    {
        _things.Remove(id, out Solid before);
        if (before != null)
            Leave(before, before.Tiles);
        Solid now = _world.Objects.TryGet(id, out object known) && known is atom_movable thing ? Shape(thing, probe) : null;
        TakeHolder(id, known);
        if (LocomotionSeam.RidesFree(known))
            _rides.Add(id);
        else
            _rides.Remove(id);
        if (now?.Thing is obj_machinery_gateway)
            _gateways.Add(id);
        else
            _gateways.Remove(id);
        if (now != null)
        {
            _things[id] = now;
            Enter(now);
        }
        if (now?.Loose is { } loose)
            _loose.Put(id, in now.At, in loose);
        else
            _loose.Remove(id);
        if (now is { IsLoose: true } || before is { IsLoose: true })
            _stirred.Add(id);
        if (now == null ? before is { Counts: true } or { Rise: not 0 } : !now.StandsLike(before))
        {
            Array.ForEach(before?.Tiles ?? [], Reshape);
            Array.ForEach(now?.Tiles ?? [], Reshape);
        }
        if (beside == null || before?.Kind == now?.Kind && ReferenceEquals(before?.On, now?.On))
            return;
        foreach (Solid piece in new[] { before, now })
            if (piece is { Kind: not RenderKind.Billboard, On: { } on })
                NoteAround((int)on.x, (int)on.y, (int)on.z, beside);
    }

    private void Leave(Solid solid, (int, int, int)[] tiles)
    {
        foreach ((int, int, int) tile in tiles)
        {
            if (_tiles.TryGetValue(tile, out List<Solid> there) && there.Remove(solid) && there.Count == 0)
                _tiles.Remove(tile);
            if (!solid.IsLoose)
                _grounds.Remove(tile);
        }
    }

    private void Enter(Solid solid)
    {
        foreach ((int, int, int) tile in solid.Tiles)
        {
            if (!_tiles.TryGetValue(tile, out List<Solid> there))
                _tiles[tile] = there = new List<Solid>();
            there.Add(solid);
            if (!solid.IsLoose)
                _grounds.Remove(tile);
        }
    }

    // (density: as if it were that)
    private Solid Shape(atom_movable thing, PlanProbe probe, float? density = null)
    {
        if (thing is not obj || thing is obj_vehicle_sealed_mecha || LocomotionSeam.RidesFree(thing) || thing.dm_loc_raw is not turf on)
            return null;
        var solid = new Solid(thing) { On = on, Density = density ?? thing.density, Bolted = Dm.truthy(thing.anchored), At = LocomotionSeam.RestsAt(thing, on) };
        List<ShapePart> hit = _parts;
        hit.Clear();
        if (AtomShapes.IsSeen(thing))
        {
            string state = AtomShapes.StateOf(thing);
            solid.Kind = PropKinds.Classify(AtomShapes.PathOf(thing), state);
            solid.Drawn = AtomShapes.Hit(_world, thing, probe, _around, hit);
            if (solid.Drawn == DrawnAs.Piece && PropKinds.Is(AtomShapes.PathOf(thing), "/obj/machinery/door") && DoorAnimation.OwnSolid(state) == null)
                solid.TileWasSolid = LocomotionSeam.IsSolidByFixed(_world, (int)on.x, (int)on.y, (int)on.z);
        }
        solid.Hit = hit.ToArray();
        List<ShapeBox> walk = _boxes;
        walk.Clear();
        solid.Stops = AtomShapes.Walk(solid, probe, _around, walk);
        solid.Rise = thing is obj_structure_stairs stairs ? RiseOf(stairs, on) : (byte)0;
        if (hit.Count == 0 && walk.Count == 0 && solid.Rise == 0 && !IsHandled(thing))
            return null;
        bool carries = walk.Count > 0 && LocomotionSeam.IsStoodOn(thing);
        solid.Boxes = solid.Stops switch
        {
            Stops.Everybody => (thing is obj_machinery_door && solid.Density == 0 ? GateOf(thing, walk) : LocomotionSeam.KindOf(thing)) | (carries ? BoxKind.Climbed : 0),
            Stops.Things => BoxKind.Things | (carries ? BoxKind.Low : 0),
            _ => carries ? BoxKind.Low : BoxKind.None,
        };
        if (solid.Counts)
            solid.Passes = (ushort)((int)thing.pass_flags_self & ~((int)Defines.LETPASSTHROW | (int)Defines.LETPASSCLICKS));
        solid.Walk = walk.ToArray();
        solid.Loose = LooseOf((obj)thing, solid);
        PlaceAt(solid, !solid.IsLoose ? solid.At : LocomotionSeam.WhereIs(_world, thing, on));
        return solid;
    }

    /// <summary>Whether a thing is loose, or would be if somebody took hold of it (an open locker).</summary>
    internal bool MayBeLoose(obj thing) => !Dm.truthy(thing.anchored) && !KeepsToTiles(thing, Find(thing)?.Drawn ?? default);

    /// <summary>Whether a dense thing is a loose one, by itself: the index need not know it yet.</summary>
    public static bool IsLooseKind(atom_movable thing)
        => !Dm.truthy(thing.anchored) && thing is obj and not obj_item
            && !KeepsToTiles((obj)thing, PropKinds.Classify(AtomShapes.PathOf(thing), AtomShapes.StateOf(thing)) is RenderKind.Billboard or RenderKind.LightFixture ? DrawnAs.Model : DrawnAs.Piece);

    // Whether a thing stands on tg's tiles whoever moves it: a piece of the building (a window frame), what is larger than a tile, a vehicle, what nobody sees.
    private static bool KeepsToTiles(obj thing, DrawnAs drawn)
    {
        const int icon = 32;
        return drawn == DrawnAs.Piece || LocomotionSeam.BlocksFace(thing) || thing is obj_vehicle || thing.bound_width > icon || thing.bound_height > icon || !AtomShapes.IsSeen(thing);
    }

    // Whether somebody drags a thing or left it somewhere else than in the middle of its tile.
    private bool IsHandled(atom_movable thing) => thing.pulledby != null || LocomotionSeam.HasPlace(_world, thing);

    // How a thing moves that somebody drags or walks against, with one box around what is in the way of others. Null for what is bolted down, for what keeps to tg's tiles, and for
    // what is in nobody's way while nobody drags it.
    private MotionParams? LooseOf(obj thing, Solid solid)
    {
        const int widest = MotionMath.SubunitsPerTile / 2 - 7; // (two that stand side by side do not touch)
        if (solid.Bolted || KeepsToTiles(thing, solid.Drawn) || !IsHandled(thing) && (thing is obj_item || solid.Walk.Count == 0))
            return null;
        ShapeBox around = default;
        void Add(ShapeBox box) => around = around == default ? box : ShapeBox.Around(around, box);
        foreach (ShapeBox box in solid.Walk)
            Add(box);
        foreach (ShapePart part in solid.Walk.Count == 0 ? solid.Hit : [])
        {
            (Vector3 min, Vector3 max) = part.Bounds();
            (min, max) = (min * ShapeBox.UnitsPerMetre, max * ShapeBox.UnitsPerMetre);
            Add(new ShapeBox((int)min.X, (int)min.Y, (int)min.Z, (int)max.X, (int)max.Y, (int)max.Z));
        }
        (int east, int north) = MiddleOf(in solid.At);
        WalkBox moves = around == default ? new WalkBox(-Unshaped, -Unshaped, Unshaped, Unshaped, 0, Unshaped) : new WalkBox((short)Math.Max(-widest, around.X0 - east), (short)Math.Max(-widest, -around.Z1 - north),
            (short)Math.Min(widest, around.X1 - east), (short)Math.Min(widest, -around.Z0 - north), (short)Math.Max(0, around.Y0 - solid.At.Height), (short)(around.Y1 - solid.At.Height));
        bool light = solid.Stops != Stops.Everybody;
        moves = moves with { Passes = solid.Passes, Kind = light ? solid.Boxes | BoxKind.Things : solid.Boxes };
        // tg's drag_slowdown is in tenths of a second a tile, PushAM pushes what a mob of the default force moves
        var weight = (byte)Math.Clamp(Dm.num(thing.drag_slowdown) * 2 / LocomotionSeam.SpeedScale(_world), 0, sbyte.MaxValue); // (seven bits on the wire)
        bool gives = light || Dm.num(thing.move_resist) * Defines.MOVE_FORCE_PUSH_RATIO <= Defines.MOVE_FORCE_DEFAULT;
        return new MotionParams(0f, MotionStep.CargoRadius, false, 1, PassesFlaps: true, Passes: LocomotionSeam.PassesOf(thing), Cargo: new Cargo(thing.dm_id, moves, weight, gives));
    }

    // Half as wide as a thing is taken for that has no shape: 0.25 m.
    private const short Unshaped = 32;

    // The middle of a place, in the units of the shapes: east, and north.
    private static (int East, int North) MiddleOf(in MotionState at) => (at.X - MotionMath.SubunitsPerTile / 2, at.Y - MotionMath.SubunitsPerTile / 2);

    // Moves the shapes of a thing to a place, and notes the tiles they reach into, in a new array when those are others than before.
    private void PlaceAt(Solid solid, in MotionState at)
    {
        (int dx, int dy, int up) = (at.X - solid.At.X, at.Y - solid.At.Y, at.Height - solid.At.Height);
        if ((dx, dy, up) != (0, 0, 0))
        {
            var way = new Vector3(dx, up, -dy) / ShapeBox.UnitsPerMetre;
            foreach (ref ShapePart part in ((ShapePart[])solid.Hit).AsSpan()) // (they are its own, and what moves does so every tick)
                part = part with { Place = part.Place with { Translation = part.Place.Translation + way } };
            foreach (ref ShapeBox box in ((ShapeBox[])solid.Walk).AsSpan())
                box = new ShapeBox(box.X0 + dx, box.Y0 + up, box.Z0 - dy, box.X1 + dx, box.Y1 + up, box.Z1 - dy);
        }
        solid.At = at;
        List<(int, int, int)> tiles = _reached;
        tiles.Clear();
        if (solid.Rise != 0)
            tiles.Add(((int)solid.On.x, (int)solid.On.y, (int)solid.On.z));
        foreach (ShapePart part in solid.Hit)
        {
            (Vector3 min, Vector3 max) = part.Bounds();
            Cover(tiles, min.X, -max.Z, max.X, -min.Z, at.Z);
        }
        foreach (ShapeBox box in solid.Walk)
            Cover(tiles, box.Min.X, -box.Max.Z, box.Max.X, -box.Min.Z, at.Z);
        if (!CollectionsMarshal.AsSpan(tiles).SequenceEqual(solid.Tiles))
            solid.Tiles = tiles.ToArray();
    }

    // Which way one goes through an open door, by the ends of its leaves: the first two stand across it. An open windoor has one, on the side it faces.
    private static BoxKind GateOf(atom_movable door, List<ShapeBox> ends)
        => (ends.Count > 1 ? ends[0].X0 != ends[1].X0 : Dm.num(door.dir) is Dm.NORTH or Dm.SOUTH) ? BoxKind.GateNorthSouth : BoxKind.GateEastWest;

    // The side a flight leads up to: the last of its row does (tg's isTerminator). Without a level over it, it is a flat picture.
    private byte RiseOf(obj_structure_stairs stairs, turf on)
    {
        if (!MapView.LinkedBelow(_world, (int)on.z + 1))
            return 0;
        byte dir = (byte)Dm.num(stairs.dir);
        if (stairs.terminator_mode != obj_structure_stairs.STAIR_TERMINATOR_AUTOMATIC)
            return stairs.terminator_mode == obj_structure_stairs.STAIR_TERMINATOR_YES ? dir : (byte)0;
        (int nx, int ny) = TileFaces.Neighbour((int)on.x, (int)on.y, dir);
        if (MapView.Ask(_world, nx, ny, (int)on.z) is not { } next)
            return 0;
        foreach (atom thing in next.dm_held)
            if (thing is obj_structure_stairs more && (byte)Dm.num(more.dir) == dir)
                return 0;
        return dir;
    }

    // The tiles between two corners in metres (east, north). A shape that only touches a tile's edge, or stands a hair over it, is not in that tile.
    private static void Cover(List<(int, int, int)> tiles, float west, float south, float east, float north, int z)
    {
        const float hair = 0.005f;
        for (int x = TileSpace.TileAt(west + hair); x <= TileSpace.TileAt(east - hair); x++)
            for (int y = TileSpace.TileAt(south + hair); y <= TileSpace.TileAt(north - hair); y++)
                if (!tiles.Contains((x, y, z)))
                    tiles.Add((x, y, z));
    }

    private sealed class Hints(ShapeIndex index, IReplicationHintSink next) : IReplicationHintSink
    {
        public void Moved(object atom)
        {
            Note(atom);
            if (atom is turf cell)
                index._rebuilt.Add(((int)cell.x, (int)cell.y, (int)cell.z));
            next?.Moved(atom);
        }

        public void AppearanceChanged(object atom, AppearanceAspect aspect)
        {
            if (aspect is not (AppearanceAspect.Name or AppearanceAspect.Glide or AppearanceAspect.Color or AppearanceAspect.Maptext or AppearanceAspect.Filters or AppearanceAspect.Render))
                Note(atom);
            next?.AppearanceChanged(atom, aspect);
        }

        public void VisibilityChanged(object atom)
        {
            Note(atom);
            next?.VisibilityChanged(atom);
        }

        // The replicator alone hears that a thing is somewhere else: nothing about it has to be looked at again here.
        public void Tell(object atom) => next?.Moved(atom);

        public void Deleted(long id)
        {
            if (index._things.ContainsKey(id) || index._holders.ContainsKey(id))
                index._changed.Add(id);
            next?.Deleted(id);
        }

        private void Note(object atom)
        {
            if (atom is obj thing)
                index._changed.Add(thing.dm_id);
        }
    }
}
