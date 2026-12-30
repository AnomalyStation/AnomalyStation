using System;
using System.Collections.Generic;
using System.Numerics;
using Anomaly.Client.Shared.World;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// What feet step on (docs/ai/specs/real-3d-bodies.md, part D). DEVIATION(DV2014): in tg a banana peel, a mine or a mouse reacts to everybody who comes into its tile. Here
// it reacts when the feet of a body come over it, as it is drawn: not to one who walks past it, nor to one who flies over it. What fills its tile (a wet floor, fire, a
// belt) keeps tg's rule, and so does who has no feet of his own there: one who rides or sits, an exosuit, a thing.
public static partial class LocomotionSeam
{
    // How wide the feet of one who stands are at the most, metres to each side of the body's middle; one who lies is as wide as the body.
    private const float FootRadius = 0.15f;

    // How far over its tile's edge a thing may be stepped on, subunits: half of a loose picture that lies at the edge, and the feet.
    private const int FootReach = 80;

    /// <summary>Where the feet of a body are: subunits, their height over the level's floor; level 0 is nowhere (in the air, in a locker).</summary>
    internal readonly record struct FootPlace(int X, int Y, int Z, int Height)
    {
        internal Vector3 Metres => ShotGeometry.ToMetres(X / 8.0, Y / 8.0, Height / 8.0);
    }

    /// <summary>What a thing covers of the floor, as it is drawn: its shape, a mob's body, or a loose picture as wide as it is drawn, from whichever side it is looked at.</summary>
    private readonly struct Footprint
    {
        private readonly List<ShapePart> _parts;
        private readonly Vector3 _spot;
        private readonly float _half;

        internal Footprint(World world, atom_movable thing)
        {
            (_parts, _spot, _half) = (null, default, 0f);
            if (thing is mob || ShapeIndex.Of(world).Find(thing) != null)
            {
                _parts = Reach.Volume(world, thing, null);
                return;
            }
            BodyPicture picture = AtomShapes.PictureOf(thing, (byte)Dm.num(thing.dir), thing is obj_item ? PropKinds.ItemPictureScale(AtomShapes.PathOf(thing)) : 1f);
            (_spot, _half) = (Reach.SpotOf(world, thing), picture is { Width: > 0f } ? picture.Width / 2 : 0.25f);
        }

        internal bool IsUnder(Vector3 foot, float wide)
        {
            if (_parts == null)
                return Touches(_spot, foot, _half + wide);
            foreach (ShapePart part in _parts)
                if (Touches(part.Nearest(foot) with { Y = part.Bounds().Min.Y }, foot, wide))
                    return true;
            return false;
        }

        private static bool Touches(Vector3 at, Vector3 foot, float most)
        {
            (float east, float up, float south) = (at.X - foot.X, at.Y - foot.Y, at.Z - foot.Z);
            return MathF.Abs(up) <= MotionStep.StepUp / 128f && east * east + south * south <= most * most;
        }
    }

    /// <summary>
    /// tg's signal of a tile that something came into it or left it. What one steps on is not told of a body that has feet: <see cref="Treads"/> finds out where they are.
    /// </summary>
    internal static void SendCrossing(atom at, string signal, atom_movable who, DmList arguments)
    {
        if (at is not turf cell || who is not mob_living mob || !HasFeet(mob))
        {
            at._SendSignal(signal, arguments);
            return;
        }
        foreach ((datum listener, string proc, _) in Listeners(cell, signal, steppedOn: false) ?? [])
            Tell(listener, proc, arguments);
    }

    private static bool HasFeet(mob_living mob)
        => World.CurrentOrNull is { } world && Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) && ReferenceEquals(c.Mob, mob) && HasFeet(c);

    private static bool HasFeet(Capsule c) => c.OnGrid && !IsNoClip(c.Mob) && !Dm.truthy(c.Mob.buckled);

    /// <summary>
    /// A body's feet after its step: what they came onto reacts, and what they left (a mine). <paramref name="inAir"/>: it is thrown, so they are nowhere until it lands.
    /// True when something reacted.
    /// </summary>
    private static bool Treads(World world, Capsule c, bool inAir = false)
    {
        MotionState s = c.State;
        FootPlace now = inAir ? default : new FootPlace(s.X, s.Y, s.Z, s.Height);
        FootPlace? before = c.Feet;
        c.Feet = HasFeet(c) ? now : null;
        if (before is not { } was || c.Feet == null || was == now)
            return false;
        if (was.Z == now.Z && Math.Abs(now.X - was.X) <= MotionMath.SubunitsPerTile && Math.Abs(now.Y - was.Y) <= MotionMath.SubunitsPerTile)
            return Tread(world, c, was, now);
        return (was.Z != 0 && Tread(world, c, was, null)) | (now.Z != 0 && Tread(world, c, null, now)); // (a teleport passes over nothing)
    }

    private static bool Tread(World world, Capsule c, FootPlace? from, FootPlace? to)
    {
        FootPlace a = (from ?? to).Value, b = (to ?? from).Value;
        Vector3 start = a.Metres, way = b.Metres - start;
        float wide = SizeOf(c).Radius * TileSpace.TileSize;
        if (c.State.Posture != Posture.Lying)
            wide = Math.Min(wide, FootRadius);
        int looks = (int)(way.Length() / FootRadius) + 1;
        bool reacted = false;
        for (int y = MotionMath.TileOf(Math.Min(a.Y, b.Y) - FootReach); y <= MotionMath.TileOf(Math.Max(a.Y, b.Y) + FootReach); y++)
            for (int x = MotionMath.TileOf(Math.Min(a.X, b.X) - FootReach); x <= MotionMath.TileOf(Math.Max(a.X, b.X) + FootReach); x++)
            {
                if (MapView.TurfAt(world, x, y, a.Z) is not { _listen_lookup: not null } cell)
                    continue;
                Look(cell, COMSIG_ATOM_ENTERED);
                Look(cell, COMSIG_ATOM_EXITED);
            }
        return reacted;

        void Look(turf cell, string signal)
        {
            foreach ((datum listener, string proc, atom_movable thing) in Listeners(cell, signal, steppedOn: true) ?? [])
            {
                if (thing == c.Mob || QDELETED(thing))
                    continue;
                var print = new Footprint(world, thing);
                bool before = from != null && print.IsUnder(start, wide), after = to != null && print.IsUnder(start + way, wide), over = before || after;
                for (int i = 1; i < looks && !over; i++)
                    over = print.IsUnder(start + way * i / looks, wide);
                if (!over || (signal == COMSIG_ATOM_ENTERED ? before : after))
                    continue;
                Tell(listener, proc, signal == COMSIG_ATOM_ENTERED ? Dm.list(cell, c.Mob, cell, null) : Dm.list(cell, c.Mob, c.Mob.dir));
                reacted = true;
            }
        }
    }

    // Who listens to a signal of a tile: those of its things that one steps on, with the thing, or all others. Null when there are none.
    private static List<(datum Listener, string Proc, atom_movable Thing)> Listeners(turf cell, string signal, bool steppedOn)
    {
        List<(datum, string, atom_movable)> found = null;
        object listeners = cell._listen_lookup?[signal];
        for (int i = 1, last = listeners is DmList all ? all.Count : 1; i <= last; i++)
        {
            if ((listeners is DmList several ? several[i] : listeners) is not datum listener)
                continue;
            atom_movable thing = Underfoot(listener, cell);
            if (thing != null == steppedOn)
                (found ??= []).Add((listener, (string)((DmList)listener._signal_procs[cell])[signal], thing));
        }
        return found;
    }

    // The thing on a tile that a listener reacts for when somebody steps on it: a component's own, the wearer of a worn one. Null for all else, the floor itself too.
    private static atom_movable Underfoot(datum listener, turf cell)
        => listener is ISteppedOn && (listener is datum_component part ? part.parent : listener) is atom_movable thing
           && Reach.Outermost(thing) is atom_movable outer && outer.loc == cell ? outer : null;

    // One listener's reaction, in tg's _SendSignal's own boundary: a runtime in it does not stop the others.
    private static void Tell(datum listener, string proc, DmList arguments)
    {
        try
        {
            Waiting.NoSleep(Dm.Call(listener, proc, Dm.arglist(arguments)));
        }
        catch (Exception e)
        {
            World.Current.ReportRuntime(e);
        }
    }
}

/// <summary>What listens on a tile for somebody who steps on its thing, not for whoever comes into the tile.</summary>
internal interface ISteppedOn;

public partial class datum_component_caltrop : ISteppedOn;
public partial class datum_component_edible : ISteppedOn;
public partial class datum_component_infective : ISteppedOn;
public partial class datum_component_slippery : ISteppedOn;
public partial class datum_component_squashable : ISteppedOn;
public partial class datum_component_squeak : ISteppedOn;
public partial class mob_living_basic_frog : ISteppedOn;
public partial class mob_living_basic_mouse : ISteppedOn;
public partial class obj_effect_mine : ISteppedOn;
public partial class obj_effect_powerup : ISteppedOn;
public partial class obj_item_assembly_mousetrap : ISteppedOn;
public partial class obj_item_clothing_glasses_regular : ISteppedOn;
public partial class obj_item_cultivator_rake : ISteppedOn;
public partial class obj_item_light : ISteppedOn;
public partial class obj_item_pressure_plate : ISteppedOn;
public partial class obj_item_restraints_legcuffs_beartrap : ISteppedOn;
public partial class obj_item_rupee : ISteppedOn;
public partial class obj_item_shard : ISteppedOn;
public partial class obj_item_toy_snappop : ISteppedOn;
public partial class obj_structure_trap : ISteppedOn;
