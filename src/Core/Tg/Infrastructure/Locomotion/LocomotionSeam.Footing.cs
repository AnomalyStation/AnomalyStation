using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Where tg has a body (docs/ai/specs/real-3d-bodies.md, part A). A body collides with boxes and tg's mob with whole tiles, so the middle of a body can come over a tile
// that tg does not let its mob onto: beside a machine that does not fill its tile, in the niche before a shut door.
// DEVIATION(DV2008): it leans over that tile then. Its mob stays on the tile it came from, always one beside the middle of the body, until the body comes to one that tg
// lets it onto, or this one opens to it. So tg's doors close, crush and stay airtight as they do. Between two rows of machines it may find no such tile: its mob is put under it
// then, onto the tile of a machine, as tg puts there who climbs one.
public static partial class LocomotionSeam
{
    /// <summary>The tile the mob of a leaning body stands on; none for a body whose mob is under it.</summary>
    internal readonly record struct Footing(int X, int Y)
    {
        internal bool Leans => X != 0;

        /// <summary>The mob's tile when the middle of its body is over (x, y).</summary>
        internal (int X, int Y) Of(int x, int y) => Leans ? (X, Y) : (x, y);
    }

    /// <summary>The tile a body stands for: a slide's target while it slides (tg already moved the mob there), else the one its mob is on.</summary>
    private static (int X, int Y, int Z) TileOf(in MotionState state, Footing on)
    {
        if (state.Slide.Active)
            return (MotionMath.TileOf(state.Slide.TargetX), MotionMath.TileOf(state.Slide.TargetY), state.Z);
        (int x, int y) = on.Of(state.TileX, state.TileY);
        return (x, y, state.Z);
    }

    /// <summary>What a body's step over a tile's border is for its mob.</summary>
    private enum Passage : byte
    {
        /// <summary>Its mob stays where it is.</summary>
        Stays,

        /// <summary>tg's Move takes its mob to another tile.</summary>
        Moves,

        /// <summary>The body fits between two rows of machines, with no tile beside it that its mob may stand on: its mob comes under it.</summary>
        Squeezes,

        /// <summary>The body gets no farther.</summary>
        Stops,
    }

    /// <summary>
    /// What a crossing is for the mob of a body that stands on <paramref name="on"/>: with <see cref="Passage.Moves"/> tg moves it <paramref name="to"/> a tile, in
    /// the cardinal direction <paramref name="dir"/> (tg would take a diagonal one for two steps). <paramref name="then"/> is where it stands afterwards.
    /// </summary>
    private static Passage Cross(World world, atom_movable body, Footing on, int toX, int toY, int z, byte way, out turf to, out byte dir, out Footing then)
    {
        (int x, int y) = (on.X, on.Y);
        (to, dir, then) = (locate(toX, toY, z), way, default);
        if ((toX, toY) == (x, y))
            return Passage.Stays; // back over its own tile
        if (LeadsUp(world, x, y, z, way) && (toX, toY) == TileFaces.Neighbour(x, y, way))
            return Passage.Moves; // off the upper end of its stairs, which take it up whatever is before them here
        dir = SideToward(world, x, y, toX, toY, z, way);
        if (!Refuses(world, body, to, way))
            return Passage.Moves;
        if (Math.Abs(toX - x) + Math.Abs(toY - y) == 1)
        {
            then = on;
            return Passage.Stays;
        }
        // along a row of machines its mob goes beside it
        (int bx, int by) = TileFaces.Neighbour(x, y, way);
        then = new Footing(bx, by);
        dir = way;
        to = locate(then.X, then.Y, z);
        if (IsOpen(world, body, x, y, z, to, way))
            return Passage.Moves;
        then = on;
        if (Math.Max(Math.Abs(toX - x), Math.Abs(toY - y)) <= 1)
            return Passage.Stays;
        (to, then) = (locate(toX, toY, z), default);
        return body is mob && !Dm.truthy(to.density) && !HoldsDoor(to) ? Passage.Squeezes : Passage.Stops;
    }

    private static bool HoldsDoor(turf at)
    {
        foreach (atom thing in at.dm_held)
            if (thing is obj_machinery_door)
                return true;
        return false;
    }

    // Whether the stairs on a tile lead up over its side `way`, to the level above.
    private static bool LeadsUp(World world, int x, int y, int z, byte way)
        => ShapeIndex.Of(world).WalkAt(x, y, z).Boxes.Rise == way && ShapeIndex.Of(world).WalkAt(x, y, z + 1).Boxes.Open;

    // The side a mob leaves its tile by for another one: toward it, and round a corner by the side that is open.
    private static byte SideToward(World world, int x, int y, int toX, int toY, int z, byte way)
    {
        byte eastWest = toX > x ? MotionDir.East : toX < x ? MotionDir.West : MotionDir.None, northSouth = toY > y ? MotionDir.North : toY < y ? MotionDir.South : MotionDir.None;
        if (eastWest == 0 || northSouth == 0)
            return (byte)(eastWest | northSouth);
        byte first = way == northSouth ? northSouth : eastWest, second = first == eastWest ? northSouth : eastWest;
        return IsFaceBlocked(world, x, y, z, first) ? second : first;
    }

    /// <summary>Whether the tile a body leans over opened to it (the door before which it stands, a crate that was pushed off): its mob may come there, by the side <paramref name="dir"/>.</summary>
    private static bool MayStandUnder(World world, atom_movable body, in MotionState state, Footing on, out turf to, out byte dir)
    {
        (to, dir) = (null, MotionDir.None);
        if (!on.Leans || state.Slide.Active)
            return false;
        to = locate(state.TileX, state.TileY, state.Z);
        dir = SideToward(world, on.X, on.Y, state.TileX, state.TileY, state.Z, MotionDir.None);
        return IsOpen(world, body, on.X, on.Y, state.Z, to, dir);
    }

    // Whether nothing that stands still keeps a mob from going onto a tile by a side of its own.
    private static bool IsOpen(World world, atom_movable body, int x, int y, int z, turf to, byte dir)
        => to != null && !Dm.truthy(to.density) && !IsFaceBlocked(world, x, y, z, dir) && !Refuses(world, body, to, dir);

    // Whether something that does not fill the tile keeps a mob off it, a loose thing too. (The middle of a body never gets over a full tile, and for the rest tg's Move answers.)
    private static bool Refuses(World world, atom_movable body, turf to, byte way)
    {
        if (to == null)
            return false;
        foreach (atom_movable thing in ShapeIndex.Of(world).WalkAt((int)to.x, (int)to.y, (int)to.z).Things)
            if (thing is obj_structure_table table && BlocksFace(table) ? IsBefore(body, table) : !BlocksFace(thing) && !Lets(thing, body, Opposite(way)))
                return true;
        foreach (atom held in to.dm_held)
            if (held is obj loose && !ReferenceEquals(loose, body) && IsLoose(world, loose) && !Lets(loose, body, Opposite(way)))
                return true;
        return false;
    }

    /// <summary>
    /// DEVIATION(DV2032): whether a body is on the far side of a flipped table's top. For tg the top is the edge of the table's tile and all on the tile is behind it; here it
    /// stands a third of a metre from the middle, and a body before it leans over the tile.
    /// </summary>
    internal static bool IsBefore(atom_movable body, atom_movable table)
    {
        if (World.CurrentOrNull is not World world || body?.dm_loc_raw is not turf on)
            return false;
        MotionState state = TryGetState(world, body.dm_id, out MotionState own, out _) ? own : WhereIs(world, body, on);
        (int east, int north) = (state.X - (int)Dm.num(table.x) * MotionMath.SubunitsPerTile, state.Y - (int)Dm.num(table.y) * MotionMath.SubunitsPerTile);
        const int top = 40; // the middle of the board, 0.31 m
        return state.Z == (int)Dm.num(table.z) && (int)table.dir switch
        {
            MotionDir.North => north > top,
            MotionDir.South => north < -top,
            MotionDir.East => east > top,
            _ => east < -top,
        };
    }

    private static byte Opposite(byte dir) => (byte)TileFaces.Opposite((TileEdges)dir);

    // tg's CanPass; `from` is the side the mover comes from.
    private static bool Lets(atom thing, atom_movable mover, byte from) => Dm.truthy(Waiting.NoSleep(thing.CanPass(mover, (float)from)));

    /// <summary>
    /// What a press is for tg: the thing whose box stopped the body, to bump into; null for nothing (the map's edge, the end of a window in line with its wall).
    /// <paramref name="through"/>: where tg lets the body go though the box was in its way (a barrier, for those it is meant for). What is no longer dense lets it go by itself,
    /// and onto what one stands on it gets only from as high as that.
    /// </summary>
    private static atom Pressed(World world, atom_movable body, in MotionEvent e, atom_movable thing, int z, out turf through)
    {
        through = null;
        turf at = locate(e.ToX, e.ToY, z);
        if (at == null || thing != null && QDELETED(thing))
            return null;
        byte from = Opposite(e.Dir);
        if (thing != null && BlocksFace(thing))
        {
            var side = (byte)Dm.num(thing.dir);
            if (side == e.Dir) // out over the border of its own tile
                (at, from) = (get_step(at, e.Dir), side);
            else if (side != from)
                return null;
        }
        atom pressed = (atom)thing ?? at;
        if (at == null || thing != null && IsStoodOn(thing) || !Lets(pressed, body, from))
            return pressed;
        if (thing != null && !Dm.truthy(thing.density))
            return null;
        through = at;
        return pressed;
    }

    /// <summary>
    /// tg's Move into something that stops it, from the tile (x, y): the mover tries to leave its tile first, which the top of a flight of stairs takes for a step up and a
    /// window on that side for a bump into itself. Then it bumps into what it pressed (tg: into the topmost thing of the tile).
    /// </summary>
    private static async DmTask Attempt(atom_movable mover, atom thing, int x, int y, MotionEvent press)
    {
        if ((press.ToX, press.ToY) == TileFaces.Neighbour(x, y, press.Dir) || (press.ToX, press.ToY) == (x, y) && thing is atom_movable own && BlocksFace(own))
        {
            if (Dm.truthy(mover._listen_lookup?[COMSIG_MOVABLE_ATTEMPTED_MOVE]))
                mover._SendSignal(COMSIG_MOVABLE_ATTEMPTED_MOVE, Dm.list(mover, get_step(mover, press.Dir), (float)press.Dir));
            if (!Dm.truthy(await mover.loc.Exit(mover, (float)press.Dir)) || QDELETED(mover) || QDELETED(thing))
                return;
        }
        await mover.Bump(thing);
    }

    // Whose boxes the presses of a step are, by the event's place in the list: asked right after the step, before its crossings change anything. Null when it has none.
    private static atom_movable[] PressedThings(World world, MotionEvents events, int z)
    {
        atom_movable[] things = null;
        for (int i = 0; i < events.Count; i++)
            if (events[i] is { Kind: MotionEventKind.Pressing, Thing: > 0 } e && ShapeIndex.Of(world).WalkAt(e.ToX, e.ToY, z).Things is { } there && e.Thing <= there.Count)
                (things ??= new atom_movable[events.Count])[i] = there[e.Thing - 1];
        return things;
    }

    // How near the middle of a thing one stands to be over it (0.6 m).
    private const int OverReach = 77;

    /// <summary>
    /// DEVIATION(DV2009): whether somebody on a thing's tile stands beside it: the middle of their body is more than 0.6 m from the middle of the thing. A locker or a machine that
    /// closes does not take them, and they are not in the way of a crate's lid. One who lies, or cannot help it, is taken wherever they are on the tile, as in tg.
    /// </summary>
    internal static bool StandsAside(atom_movable body, atom_movable thing)
    {
        if (body is not mob_living mob || mob.stat != STABLE || !Seam.Of(World.Current).Capsules.TryGetValue(mob.dm_id, out Capsule c) || !ReferenceEquals(c.Mob, mob)
            || c.State.Posture != Posture.Standing || c.State.Slide.Active)
            return false;
        // (else tg just put the mob here, a climb into a locker: its body comes to the middle of the tile)
        return c.Tile == ((int)mob.x, (int)mob.y, (int)mob.z) && !IsIn(World.Current, mob, thing);
    }

    // Whether the middle of somebody's body is over the middle of a thing on the same level.
    private static bool IsIn(World world, mob_living mob, atom_movable thing)
    {
        if (thing.loc is not turf on || !Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c))
            return false;
        MotionState at = WhereIs(world, thing, on);
        long dx = c.State.X - at.X, dy = c.State.Y - at.Y;
        return c.State.Z == at.Z && dx * dx + dy * dy <= OverReach * OverReach;
    }

    /// <summary>The side on which a mob's body presses the thing it bumps into, 0 while it presses nothing: <c>get_dir</c> of tg's push, whose mob may stand at a corner of that thing.</summary>
    internal static float PressSideOf(mob_living mob)
        => World.CurrentOrNull is World world && Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) && ReferenceEquals(c.Mob, mob) ? c.PressSide : 0f;
}
