using System.Linq;
using System.Numerics;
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

        // Whether bodies meet the same as they met of another.
        internal bool StandsLike(Solid other)
            => Rise == (other?.Rise ?? 0) && (Stops != Stops.Everybody ? other == null || other.Stops != Stops.Everybody
                : other != null && other.Stops == Stops.Everybody && Passes == other.Passes && Boxes == other.Boxes && Walk.SequenceEqual(other.Walk));

        /// <summary>The model it is drawn as, else null.</summary>
        internal ModelEntry Model => Drawn != DrawnAs.Model ? null : _model ??= ThingShapes.ModelOf(AtomShapes.LookOf(Thing));

        /// <summary>The drawn pixels of a furniture or a machine drawn as a flat picture, as large as the client draws it; null for any other thing.</summary>
        internal BodyPicture Picture => _picture ??= Drawn == DrawnAs.Picture && Thing is obj_structure or obj_machinery ? AtomShapes.PictureOf(Thing, (byte)Dm.num(Thing.dir), fitted: true) : null;

        private ModelEntry _model;
        private BodyPicture _picture;
        internal RenderKind Kind;
        internal turf On;
        internal float Density;
        internal bool? TileWasSolid; // for a door whose picture does not say whether it is shut
        internal (int X, int Y, int Z)[] Tiles = [];
    }

    /// <summary>What is in the way of bodies on a tile, and whose it is: a box's <see cref="WalkBox.Thing"/> n is the n-th of the things.</summary>
    public sealed record Ground(WalkTile Boxes, IReadOnlyList<atom_movable> Things)
    {
        public static readonly Ground Empty = new(WalkTile.Empty, []), Wall = new(WalkTile.Wall, []);
    }

    private static readonly IReadOnlyList<Solid> Nothing = [];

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
    private Hints _hints;
    private long _newest;

    public ShapeIndex(World world)
    {
        _world = world;
        _around = AtomShapes.Around(world);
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

    /// <summary>What is in the way of bodies on a tile.</summary>
    public Ground WalkAt(int x, int y, int z)
    {
        if (MapView.TurfAt(_world, x, y, z) is not { } cell || Dm.truthy(cell.density))
            return Ground.Wall;
        IReadOnlyList<Solid> there = At(x, y, z);
        if (there.Count == 0 && cell is not turf_open_openspace)
            return Ground.Empty;
        if (!_grounds.TryGetValue((x, y, z), out Ground ground))
            _grounds.Add((x, y, z), ground = GroundOf(x, y, there, IsHole(cell, x, y, z)));
        return ground;
    }

    // Whether one who comes onto the tile falls to the level below (tg's can_z_move down: zPassOut of the one tile, zPassIn of the other).
    private bool IsHole(turf cell, int x, int y, int z)
        => cell is turf_open_openspace && !Dm.truthy(cell.force_no_gravity) && MapView.LinkedBelow(_world, z) && MapView.TurfAt(_world, x, y, z - 1) is turf_open below
            && !Holds(cell, Defines.BLOCK_Z_OUT_DOWN) && !Holds(below, Defines.BLOCK_Z_IN_DOWN);

    private static bool Holds(turf cell, int flag)
    {
        foreach (atom thing in cell.dm_held)
            if (thing is obj holder && ((int)Dm.num(holder.obj_flags) & flag) != 0)
                return true;
        return false;
    }

    /// <summary>The tiles on which bodies may meet something else than when this was last asked (the server sends those to the clients).</summary>
    public (int X, int Y, int Z)[] TakeReshaped()
    {
        Refresh();
        (int X, int Y, int Z)[] tiles = _reshaped.Count == 0 ? [] : _reshaped.ToArray();
        _reshaped.Clear();
        return tiles;
    }

    private static Ground GroundOf(int x, int y, IReadOnlyList<Solid> there, bool hole)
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
            if (solid.Stops != Stops.Everybody)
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
            return rise == 0 && !hole ? Ground.Empty : new Ground(new WalkTile([], hole, rise), []);
        // tiles that look alike are to be alike, whatever came first
        (WalkBox Box, atom_movable Thing)[] sorted = boxes.OrderBy(b => b.Box.West).ThenBy(b => b.Box.South).ThenBy(b => b.Box.East).ThenBy(b => b.Box.North)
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
        return new Ground(new WalkTile(all, hole, rise), things);
    }

    // (a pile of a hundred crates on one tile is as solid as its first ones)
    internal const int MostBoxes = 64;

    /// <summary>The shape of one thing; null for a thing without one (a picture nobody bumps into, a mob, a thing in a bag).</summary>
    public Solid Find(atom_movable thing)
    {
        Refresh();
        if (_things.TryGetValue(thing.dm_id, out Solid solid))
            CheckDensity(solid);
        if (_changed.Count > 0)
            Refresh();
        return _things.GetValueOrDefault(thing.dm_id);
    }

    // Density has no change notice of its own.
    private void CheckDensity(Solid solid)
    {
        if (solid.Density != solid.Thing.density || solid.TileWasSolid is { } was && was != LocomotionSeam.IsSolid(_world, (int)solid.On.x, (int)solid.On.y, (int)solid.On.z))
            _changed.Add(solid.Thing.dm_id);
    }

    /// <summary>Takes the shapes of what changed since the last question. The first time it looks at every thing of the map.</summary>
    public void Refresh()
    {
        PresentationSinks sinks = PresentationSinks.Of(_world);
        if (_hints == null || !ReferenceEquals(sinks.Replication, _hints)) // the first time, or a replicator was attached since: what it missed is unknown
        {
            sinks.Replication = _hints = new Hints(this, sinks.Replication);
            _things.Clear();
            _tiles.Clear();
            _grounds.Clear();
            _holders.Clear();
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
        PlanProbe probe = AtomShapes.ProbeOf(_world);
        var beside = new HashSet<long>();
        foreach (long id in _changed)
            Take(id, probe, beside);
        // A door's facing, a lamp's mount and a window's joints come from what stands around them.
        foreach ((int x, int y, int z) in _rebuilt)
        {
            NoteAround(x, y, z, beside);
            Reopen((x, y, z));
        }
        foreach (long id in beside)
            if (!_changed.Contains(id))
                Take(id, probe, null);
        _changed.Clear();
        _rebuilt.Clear();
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

    // A tile and the one above it may have a floor now, or none.
    private void Reopen((int X, int Y, int Z) tile)
    {
        for (int z = tile.Z; z <= tile.Z + 1; z++)
            if (MapView.TurfAt(_world, tile.X, tile.Y, z) != null)
            {
                _grounds.Remove((tile.X, tile.Y, z));
                _reshaped.Add((tile.X, tile.Y, z));
            }
    }

    // A thing that keeps one over a hole came, went or moved.
    private void TakeHolder(long id, object known)
    {
        const int holds = Defines.BLOCK_Z_OUT_DOWN | Defines.BLOCK_Z_IN_DOWN;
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
            foreach ((int, int, int) tile in before.Tiles)
            {
                if (_tiles.TryGetValue(tile, out List<Solid> there) && there.Remove(before) && there.Count == 0)
                    _tiles.Remove(tile);
                _grounds.Remove(tile);
            }
        Solid now = _world.Objects.TryGet(id, out object known) && known is atom_movable thing ? Shape(thing, probe) : null;
        TakeHolder(id, known);
        if (LocomotionSeam.RidesFree(known))
            _rides.Add(id);
        else
            _rides.Remove(id);
        if (now != null)
        {
            _things[id] = now;
            foreach ((int, int, int) tile in now.Tiles)
            {
                if (!_tiles.TryGetValue(tile, out List<Solid> there))
                    _tiles[tile] = there = new List<Solid>();
                there.Add(now);
                _grounds.Remove(tile);
            }
        }
        if (now == null ? before is { Stops: Stops.Everybody } or { Rise: not 0 } : !now.StandsLike(before))
        {
            _reshaped.UnionWith(before?.Tiles ?? []);
            _reshaped.UnionWith(now?.Tiles ?? []);
        }
        if (beside == null || before?.Kind == now?.Kind && ReferenceEquals(before?.On, now?.On))
            return;
        foreach (Solid piece in new[] { before, now })
            if (piece is { Kind: not RenderKind.Billboard, On: { } on })
                NoteAround((int)on.x, (int)on.y, (int)on.z, beside);
    }

    private Solid Shape(atom_movable thing, PlanProbe probe)
    {
        if (thing is not obj || thing is obj_vehicle_sealed_mecha || LocomotionSeam.RidesFree(thing) || thing.dm_loc_raw is not turf on)
            return null;
        var solid = new Solid(thing) { On = on, Density = thing.density };
        var hit = new List<ShapePart>();
        if (AtomShapes.IsSeen(thing))
        {
            string state = AtomShapes.StateOf(thing);
            solid.Kind = PropKinds.Classify(AtomShapes.PathOf(thing), state);
            solid.Drawn = AtomShapes.Hit(_world, thing, probe, _around, hit);
            if (solid.Drawn == DrawnAs.Piece && PropKinds.Is(AtomShapes.PathOf(thing), "/obj/machinery/door") && DoorAnimation.OwnSolid(state) == null)
                solid.TileWasSolid = LocomotionSeam.IsSolid(_world, (int)on.x, (int)on.y, (int)on.z);
        }
        var walk = new List<ShapeBox>();
        solid.Stops = AtomShapes.Walk(thing, on, probe, solid.Drawn, hit, walk);
        solid.Rise = thing is obj_structure_stairs stairs ? RiseOf(stairs, on) : (byte)0;
        if (hit.Count == 0 && walk.Count == 0 && solid.Rise == 0)
            return null;
        if (solid.Stops == Stops.Everybody)
        {
            solid.Boxes = LocomotionSeam.KindOf(thing);
            solid.Passes = (ushort)((int)thing.pass_flags_self & ~((int)Defines.LETPASSTHROW | (int)Defines.LETPASSCLICKS));
        }
        (solid.Hit, solid.Walk) = (hit.ToArray(), walk.ToArray());
        var tiles = new HashSet<(int, int, int)>();
        if (solid.Rise != 0)
            tiles.Add(((int)on.x, (int)on.y, (int)on.z));
        foreach (ShapePart part in solid.Hit)
        {
            (Vector3 min, Vector3 max) = part.Bounds();
            Cover(tiles, min.X, -max.Z, max.X, -min.Z, (int)on.z);
        }
        foreach (ShapeBox box in solid.Walk)
            Cover(tiles, box.Min.X, -box.Max.Z, box.Max.X, -box.Min.Z, (int)on.z);
        solid.Tiles = tiles.ToArray();
        return solid;
    }

    // The side a flight leads up to: the last of its row does (tg's isTerminator). Without a level over it, it is a flat picture.
    private byte RiseOf(obj_structure_stairs stairs, turf on)
    {
        if (!MapView.LinkedBelow(_world, (int)on.z + 1))
            return 0;
        byte dir = (byte)Dm.num(stairs.dir);
        if (stairs.terminator_mode != obj_structure_stairs.STAIR_TERMINATOR_AUTOMATIC)
            return stairs.terminator_mode == obj_structure_stairs.STAIR_TERMINATOR_YES ? dir : (byte)0;
        (int nx, int ny) = TileFaces.Neighbour((int)on.x, (int)on.y, dir);
        if (MapView.TurfAt(_world, nx, ny, (int)on.z) is not { } next)
            return 0;
        foreach (atom thing in next.dm_held)
            if (thing is obj_structure_stairs more && (byte)Dm.num(more.dir) == dir)
                return 0;
        return dir;
    }

    // The tiles between two corners in metres (east, north). A shape that only touches a tile's edge, or stands a hair over it, is not in that tile.
    private static void Cover(HashSet<(int, int, int)> tiles, float west, float south, float east, float north, int z)
    {
        const float hair = 0.005f;
        for (int x = TileSpace.TileAt(west + hair); x <= TileSpace.TileAt(east - hair); x++)
            for (int y = TileSpace.TileAt(south + hair); y <= TileSpace.TileAt(north - hair); y++)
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
