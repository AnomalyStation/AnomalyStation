using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2045): inertia. In tg a push without weight takes the place of the one before it, or does nothing to what goes that way as fast already, and the weakest one sends a
// body off at two thirds of the speed that a whole newton does. Here every push adds its own speed to what a body or a thing has, a weak one little of it, so it goes faster and
// faster the more it is pushed, and it takes as much to stop it. A step it makes by itself is no such push: that is all the motion it has from there on.
public static partial class LocomotionSeam
{
    /// <summary>How much of tg's force a shot pushes the shooter with: small enough that one feels each round and flies off only after some.</summary>
    internal const float RecoilShare = 0.1f;

    /// <summary>The same for a rocket or grenade launcher: one rocket stops a flight at a jetpack's full speed.</summary>
    internal const float LauncherShare = 2;

    /// <summary>The same for the jet of a fire extinguisher.</summary>
    internal const float SprayShare = 0.3f;

    /// <summary>How much of a push of the same force a jet gives in a tick: a jetpack takes about a second to its full speed.</summary>
    internal const float JetShare = 1f / 16;

    /// <summary>The force that a round pushes the shooter with.</summary>
    internal static float RecoilForce(obj_item_ammo_casing round)
        => round.newtonian_force * (round is obj_item_ammo_casing_rocket or obj_item_ammo_casing_a40mm ? LauncherShare : RecoilShare);

    /// <summary>
    /// The force that throwing something pushes with, both who throws it and whom it hits: tg's, by the size of an item, and one newton for what is as heavy as a body. A small
    /// item stops whoever drifts off from a wall.
    /// </summary>
    internal static float ThrowForce(atom_movable thrown) => thrown is obj_item item ? (0.2f + item.w_class * 0.4f) * NEWTONS : 1 * NEWTONS;

    /// <summary>
    /// The speed that a push of so many newtons surely adds to this player's body where nothing to hold on to is in reach, 1/<see cref="Flow.Unit"/> subunit a tick: what the
    /// client foresees a push by. 0 when it has weight, or stabilizers that hold it.
    /// </summary>
    internal static int PushOf(mob_living mob, float newtons)
        => CapsuleOf(mob) != null && UsesZeroG(mob) && PushDrifts(mob)
            ? (int)Math.Round(PaceOf(Math.Clamp(newtons / mob.inertia_force_weight, 0, INERTIA_FORCE_CAP)) * NewtonPace(mob)) : 0;

    // The speed that a force gives from rest, as a multiple of what one newton gives: tg's from there on, evenly less below it.
    internal static float PaceOf(float newtons) => newtons < 1 ? newtons : 1 + (newtons - 1) * INERTIA_SPEED_COEF;

    // The force that gives that speed from rest.
    internal static float NewtonsFor(double pace) => (float)(pace < 1 ? pace : 1 + (pace - 1) / INERTIA_SPEED_COEF);

    /// <summary>
    /// The velocity <paramref name="v"/> after a push of <paramref name="newtons"/> along <paramref name="way"/> (of length 1), which does not make it go faster that way than
    /// <paramref name="most"/> newtons would; no push makes anything faster than tg's strongest does. <paramref name="unit"/>: the speed that one newton gives from rest.
    /// </summary>
    internal static (double X, double Y, double Z) Pushed((double X, double Y, double Z) v, (double X, double Y, double Z) way, float newtons, float? most, double unit = 1)
    {
        double top = PaceOf(INERTIA_FORCE_CAP) * unit, limit = Math.Min(PaceOf(most ?? INERTIA_FORCE_CAP) * unit, top);
        double gain = Math.Clamp(limit - v.X * way.X - v.Y * way.Y - v.Z * way.Z, 0, PaceOf(newtons) * unit);
        (double x, double y, double z) = (v.X + way.X * gain, v.Y + way.Y * gain, v.Z + way.Z * gain);
        double share = top / Math.Max(top, Length(x, y, z));
        return (x * share, y * share, z * share);
    }

    /// <summary>
    /// tg's push at the end of a Move without weight: a step leaves what made it as fast along its way as one newton does, whatever it weighs, and no faster however many steps
    /// follow. A body's own step goes the way the body really went.
    /// </summary>
    internal static DmTask<object> SendOff(atom_movable moving, object direction)
    {
        Capsule c = CapsuleOf(moving);
        if (c?.CrossingPush is { } push)
            return SendOff(moving, push, own: true);
        if (dir2angle(direction) is not { } angle)
            return DmTask<object>.FromResult(FALSE); // (up or down)
        return SendOff(moving, new Thrust(Dm.num(angle), 0), c?.Bridging ?? IsBridging(moving));
    }

    // `own`: its own step, from a handhold or with its thrusters, not one that something else gave it. What it drifted at before that is gone.
    private static DmTask<object> SendOff(atom_movable moving, Thrust way, bool own, float? force_loop = null)
    {
        if (own && moving.drift_handler != null)
            moving.drift_handler.drift_force = 0;
        return moving.newtonian_move(way.Angle, drift_force: moving.inertia_force_weight, controlled_cap: 1 * NEWTONS, force_loop: force_loop, dm_rise: way.Rise);
    }

    private static Capsule CapsuleOf(atom_movable moving)
        => World.CurrentOrNull is { } world && moving is mob_living mob && Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) && ReferenceEquals(c.Mob, mob) ? c : null;

    // ---- jets ----

    // DEVIATION(DV2046): in tg a lit jetpack makes one step through space as one walks on a floor, and stop as one does. Here it gives speed: the longer a key is held, the faster
    // one flies that way (MotionStep.Jetting). The speed is tg's drift, so whatever else pushes adds to it, and it stays when the jet goes out. The client is told of the jet in
    // the parameters of its motion and foretells the flight.

    /// <summary>
    /// What flies this mob by its keys where it has no weight: its lit jetpack, or what else works like one, while that has fuel. Nothing does while somebody pulls it, it is thrown,
    /// or nobody plays it.
    /// </summary>
    // tg: code/datums/components/jetpack.dm:158 (should_trigger)
    internal static Jet JetOf(mob_living mob)
    {
        if (mob.client == null || mob.pulledby != null || mob.throwing != null)
            return default;
        float newtons = 0;
        bool steadies = false;
        void Add(datum_component_jetpack jet)
        {
            if (jet != null && jet.preview_thrust())
                (newtons, steadies) = (newtons + Dm.num(jet.drift_force), steadies | Dm.truthy(jet.stabilize));
        }
        object listeners = mob._listen_lookup?[COMSIG_MOVABLE_SPACEMOVE];
        Add(listeners as datum_component_jetpack);
        foreach (datum_component_jetpack jet in Dm.each<datum_component_jetpack>(listeners as DmList))
            Add(jet);
        if (mob is mob_living_silicon_robot borg && Dm.truthy(borg.ionpulse_on) && Dm.num(borg.cell__obj?.charge) >= 0.01f * STANDARD_CELL_CHARGE) // tg: code/modules/mob/living/silicon/robot/robot.dm:238
            (newtons, steadies) = (newtons + 1 * NEWTONS, true);
        return newtons > 0 ? new Jet((short)Math.Clamp(MathF.Round(newtons * JetShare * (float)NewtonPace(mob)), 1, short.MaxValue), steadies) : default;
    }

    /// <summary>Whether a lit jet flies this body, so that no check of tg's drift ends the flight.</summary>
    internal static bool Jets(atom_movable moving) => CapsuleOf(moving) is { } c && JetOf(c.Mob).Thrust > 0;

    /// <summary>Whether a body without weight goes where its player wants, by a key and a jet with stabilizers: it walks, so to say, and does not drift.</summary>
    internal static bool SteersItself(atom_movable moving) => CapsuleOf(moving) is { } c && WishDir(in c.Frame, true) != MotionDir.None && JetOf(c.Mob).Steadies;

    // The speed that one newton gives this body from rest, 1/Flow.Unit subunit a tick.
    private static double NewtonPace(atom_movable body) => MotionMath.TickDeciseconds / InertiaDelayFromRest(body) * MotionMath.SubunitsPerTile * Flow.Unit;

    // Gives a body without weight this drift, as DriftOf reads it; none: it hangs still.
    internal static void DriftOn(mob_living mob, (short X, short Y, short Z) speed)
    {
        if (speed == DriftOf(mob))
            return;
        datum_drift_handler drift = mob.drift_handler;
        Thrust? way = Thrust.Along(speed.X, speed.Y, speed.Z);
        if (drift != null && (way == null || drift.drifting_loop == null))
        {
            qdel(drift);
            drift = null;
        }
        if (way is not { } toward)
            return;
        float newtons = NewtonsFor(Length(speed.X, speed.Y, speed.Z) / NewtonPace(mob));
        if (drift != null)
            drift.dm_go(toward, newtons);
        else
            Dm.@new<datum_drift_handler>(mob, toward.Angle, FALSE, 0, newtons, toward.Rise);
    }
}
