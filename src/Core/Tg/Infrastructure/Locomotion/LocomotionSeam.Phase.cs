using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Owner: M2 P4 (docs/ai/specs/locomotion.md section 4). The locomotion phase: one step per registered capsule mob in dm_id
// order, and the application of its events as tg calls (DV15, DV16).

public static partial class LocomotionSeam
{
    // ---- the phases ----

    // Each capsule's step is its own call, detached as BYOND starts a client's Move: an isolation boundary (a runtime in
    // one mob's Move does not stop the others), run with usr the mob, as BYOND runs client/Move. A step that sleeps (no tg
    // proc on the M2 path does) finishes later; its capsule is skipped until it has.
    private static void RunPhase(World world)
    {
        Seam seam = Seam.Of(world);
        RunGhosts(world, seam);
        EmbodyAll(seam);
        seam.SortIntoSquares();
        FollowThings(world, seam);
        CoastThings(world, seam);
        RunMechs(world, seam);
        SeekOn(world, seam);
        var ids = new List<long>(seam.Capsules.Keys); // a step may register or unregister mobs
        foreach (long id in ids)
        {
            if (!seam.Capsules.TryGetValue(id, out Capsule c))
                continue;
            if (QDELETED(c.Mob))
            {
                seam.Capsules.Remove(id);
                continue;
            }
            if (c.Busy || Rests(world, c))
                continue;
            object caller_usr = world.usr;
            try
            {
                world.usr = c.Mob;
                Waiting.Detach(StepCapsule(world, seam, c));
            }
            finally
            {
                world.usr = caller_usr;
            }
        }
        seam.ForgetSquares();
        RunAiEyes(world, seam); // DV423: after the AIs' gates granted their eyes' flights
    }

    // After the drain that follows the locomotion phase: every capsule follows its mob's loc (no tg code runs).
    private static void RunFollowPhase(World world)
    {
        Seam seam = Seam.Of(world);
        FollowGhosts(seam);
        FollowMechs(seam);
        FollowAiEyes(seam);
        FollowThings(world, seam);
        foreach (LoosePlace place in seam.Awake.Values)
            Tell(world, place);
        if (seam.Capsules.Count == 0)
            return;
        var ids = new List<long>(seam.Capsules.Keys);
        foreach (long id in ids)
        {
            Capsule c = seam.Capsules[id];
            if (QDELETED(c.Mob))
            {
                seam.Capsules.Remove(id);
                continue;
            }
            if (c.Busy || Rests(world, c))
                continue;
            SyncPosture(c);
            Follow(seam, c);
        }
        FollowRides(seam); // DV1719: after its driver's capsule followed
    }

    // ---- one capsule ----

    private static async DmTask StepCapsule(World world, Seam seam, Capsule c)
    {
        c.Busy = true;
        try
        {
            mob_living mob = c.Mob;
            ForgetOldContacts(c, world.Tick);
            SyncPosture(c);
            Follow(seam, c); // a loc change tg made since the last phase: a shove, forceMove, a teleport, PushAM's follow
            bool through = IsNoClip(mob);
            if (c.Through && !through && c.OnGrid)
                await StandWhereItLooks(world, seam, c);
            c.Through = through;
            if (QDELETED(mob))
                return;
            if (!c.Stood && c.OnGrid)
                (c.Stood, c.State.Height) = (true, MotionStep.RestHeight(seam.View, c.State.X, c.State.Y, c.State.Z, BodyOf(c), c.State.Posture == Posture.Lying)); // (a cat on a table)
            while (c.Recoils is { Count: > 0 } recoils && recoils.Peek().Tick <= world.Tick)
            {
                (long due, Thrust way, float newtons) = recoils.Dequeue();
                if (due == world.Tick) // (not one from before the body was put away somewhere)
                    await mob.newtonian_move(way.Angle, drift_force: newtons, dm_rise: way.Rise);
            }

            // DEVIATION(DV416): a thrown capsule flies the flight seam's arc; no wish moves it in the air (its client's prediction is told it cannot move)
            // DEVIATION(DV2006): a mob without a player steers its body itself, along its walk
            bool creature = mob.client == null;
            if (FlightSeam.Of(world).IsFlying(mob))
            {
                Treads(world, c, inAir: true);
                // DV435: a fall's landing is known ahead, so the prediction walks on from the same frame as the server
                if (!creature)
                    c.NextParams = NextParamsOf(c, c.Scaled(seam.SpeedScale)) with { CanMove = false, UnblockTicks = FlightSeam.Of(world).FallLandsIn(mob) };
                return;
            }

            RadiusOf(c);
            if (!creature)
                (c.Walk, c.Look, c.DirSeen) = (null, c.Frame.Yaw, (byte)Dm.num(mob.dir));
            MotionInput frame = creature ? Steer(world, seam, c) : c.Frame;
            byte wishDir = WishDir(in frame, FliesItself(seam, mob));
            // tg's client/calculate_move_dir (bindings_atom.dm:40): the held movement keys as the client's
            // intended_direction, which keyLoop moves by and the jetpack, the mob swap and the scope read
            // (components/jetpack.dm:136, :192; living.dm:310; components/scope.dm:66). DEVIATION(DV15): the wish's BYOND
            // direction stands for the held keys; keyLoop leaves capsule mobs to the bridge (bindings_atom.cs).
            if (mob.client != null)
                mob.client.intended_direction = wishDir;
            if (!c.OnGrid)
            {
                c.Feet = default(FootPlace); // (it steps onto what lies where it comes out)
                // In a locker, a mech, a body bag (or nullspace): no capsule step; a wish is relayed as tg's client/Move does.
                // The slide of the carrier's move goes on (Follow), as the client's replay of the frame steps it.
                if (c.State.Slide.Active)
                    MotionStep.Step(ref c.State, in frame, c.NextParams, seam.View, null, c.Id);
                // DV358: an exosuit with a capsule reads its driver's frame itself (RunMechs); tg's relaymove would step it a tile
                bool driven = mob.loc is obj_vehicle_sealed_mecha mech && seam.Mechs.ContainsKey(mech.dm_id);
                if (!driven && wishDir != MotionDir.None && mob.client != null && mob.loc != null)
                    await mob.client.capsule_move_gate(StepToward(mob, wishDir), (float)wishDir);
                if (!QDELETED(mob))
                {
                    Follow(seam, c);
                    if (!creature)
                        c.NextParams = NextParamsOf(c, c.Scaled(seam.SpeedScale));
                }
                return;
            }

            if (c.Lean.Leans)
            {
                if (MayStandUnder(world, mob, in c.State, c.Lean, out turf under, out byte side) && await BridgeMove(c, under, side, c.Scaled(seam.SpeedScale), null))
                    c.Lean = default;
                if (QDELETED(mob) || !c.OnGrid)
                    return;
            }

            // Facing (scope 2b): the yaw quantized to 4 directions with 5 degree hysteresis gives dir; setDir only on a
            // change. A mob that never got a frame keeps the dir tg gave it (a dummy); one tg would not let turn (CanFace)
            // keeps its dir too.
            // DEVIATION(DV48): while the mob pulls a dense object, client/Move's pull turn (capsule_move_tail) owns dir: tg's
            // puller faces what it drags after every step and keeps that dir standing still.
            if (c.Framed && CanFace(mob, wishDir) && !PullTurnsAround(mob))
            {
                byte current = (byte)Dm.num(mob.dir);
                byte facing = MotionFacing.DirOf(frame.Yaw, current);
                if (facing != current)
                    await mob.setDir((float)facing);
                c.DirSeen = facing;
            }

            // DEVIATION(DV69): zero gravity moves the capsule continuously too (the owner, 2026-10-19, amending D146): the wish as on a floor
            // while tg's gate lets it (Process_Spacemove: something to push off, a jetpack), else tg's drift (DriftOf); every crossing is still
            // tg's Move, whose Moved starts or turns the drift (newtonian_move), and a drift's crossings are its loop's moves.
            CheckBoots(mob);
            bool weightless = UsesZeroG(mob);
            if (weightless)
                c.State.Driver = MotionDriver.ZeroG;
            else if (c.State.Driver == MotionDriver.ZeroG)
            {
                c.State.Driver = MotionDriver.Grounded;
                SyncPosture(c);
            }

            // DEVIATION(DV2051): with nothing in reach to hold on to, a floor or a ceiling that it touches is something to kick off
            c.Kicks = false;
            if (weightless && !creature && wishDir != MotionDir.None && SteersByHandhold(mob) && Waiting.NoSleep(mob.get_spacemove_backup((float)wishDir, FALSE)) == null)
            {
                (short kx, short ky, short kz) = DriftOf(mob);
                c.Kicks = MotionStep.Kicks(in c.State, c.NextParams with { DriftX = kx, DriftY = ky, DriftZ = kz, Tall = TallOf(c) }, seam.View, ref frame);
            }

            // The gate (client/Move's checks, DV15) runs each tick the wish is not zero; tg's speed is read every tick.
            bool canMove;
            byte direct = MotionDir.None; // the direction client/Move's direct holds after the gate's PRE_MOVE handlers
            // DEVIATION(DV1719): a driver's capsule drives its ridden vehicle: handle_ride's head is the gate (its relaymove would step a tile)
            RideCapsule ride = DrivenRide(seam, mob);
            if (ride != null)
            {
                canMove = wishDir != MotionDir.None ? await RideGate(world, ride, mob, wishDir) : RidePreview(ride, mob);
                if (!QDELETED(mob) && DrivenRide(seam, mob) != ride) // the gate threw the rider off (an incapacitated rider, a crash)
                {
                    ride = null;
                    canMove = false;
                }
            }
            else if (creature)
                canMove = wishDir != MotionDir.None; // (Steer asked)
            else if (wishDir != MotionDir.None && weightless && world.Tick < c.GateAgainTick)
            {
                canMove = c.GateAnswer && PreviewCanMove(mob, wishDir); // a cached grant cannot outlive its fuel or handhold
                direct = c.GateDir;
            }
            else if (wishDir != MotionDir.None)
            {
                client player = mob.client;
                if (player != null)
                    player.dm_capsule_direct = null;
                canMove = player != null && Dm.truthy(await player.capsule_move_gate(StepToward(mob, wishDir), (float)wishDir));
                if (canMove && player.dm_capsule_direct != null)
                    direct = (byte)Dm.num(player.dm_capsule_direct);
                if (weightless && !QDELETED(mob))
                {
                    // tg's client/Move waits its move delay only after a step it let; a refused one is tried again the next tick
                    c.GateAgainTick = world.Tick + (canMove ? MoveDelayTicks(Dm.num(mob.cached_multiplicative_slowdown)) : 1);
                    c.GateAnswer = canMove;
                    c.GateDir = direct != wishDir ? direct : MotionDir.None;
                }
            }
            else
            {
                canMove = PreviewCanMove(mob);
            }
            // (with nothing in reach to push off the client foresees the refusal itself: SteersByHandhold)
            bool refused = wishDir != MotionDir.None && !canMove
                && !(weightless && !QDELETED(mob) && SteersByHandhold(mob) && Waiting.NoSleep(mob.get_spacemove_backup((float)wishDir, FALSE)) == null);
            // DEVIATION(DV15): the capsule moves the way client/Move's direct points after its COMSIG_MOB_CLIENT_PRE_MOVE (a confusion's
            // scramble, through move_args): the wish vector turned to it, its length kept. tg's client/Move runs once a move delay, so the
            // direction a step takes is the one of the gate at the step's start, held for that move delay (a confusion rolls its scramble
            // once a tg step, though the gate's checks and signals still run each tick); only a mob with a PRE_MOVE handler keeps steps.
            byte moveDir = wishDir;
            if (weightless)
            {
                if (canMove && c.GateDir != MotionDir.None)
                    moveDir = c.GateDir;
            }
            // DEVIATION(DV1436): an unsteady player's capsule weaves by its motion parameters instead of taking tg's turned steps
            else if (ride == null && !creature && canMove && wishDir != MotionDir.None && Dm.truthy(mob._listen_lookup?[COMSIG_MOB_CLIENT_PRE_MOVE]) && ViewEffects.StaggerOf(mob as mob_living) == 0)
            {
                if (world.Tick >= c.TurnAgainTick || wishDir != c.TurnWish)
                {
                    c.TurnDir = direct != MotionDir.None && direct != wishDir ? direct : MotionDir.None;
                    c.TurnWish = wishDir;
                    c.TurnAgainTick = world.Tick + MoveDelayTicks(Dm.num(mob.cached_multiplicative_slowdown));
                }
                if (c.TurnDir != MotionDir.None)
                    moveDir = c.TurnDir;
            }
            if (moveDir != wishDir)
                frame = TurnWish(frame, wishDir, moveDir);
            if (QDELETED(mob) || !ReferenceEquals(seam.Capsules.GetValueOrDefault(c.Id), c))
                return;
            SyncPosture(c);
            Follow(seam, c); // a relay or a signal handler may have moved the mob
            // DEVIATION(DV48): tg's living/Move refreshes the pull slowdown before every tile step (living.dm:1061,
            // update_pull_movespeed, so a pull's first step is already slowed); the capsule's step is each tick, so it is
            // refreshed before each step, and a pull started standing still changes the speed before the first move.
            if (Dm.truthy(mob.pulling))
                await mob.update_pull_movespeed();
            c.Slowdown = creature && c.Walk is { } walk ? walk.Delay : Dm.num(mob.cached_multiplicative_slowdown);
            // DV357: (what one sits on is pushed itself)
            c.State.Flow = ride == null && Dm.truthy(mob.buckled) ? default : await FlowOf(world, seam, ride != null ? ride.Vehicle : mob, c.Force, c.State, weightless);
            (short driftX, short driftY, short driftZ) = weightless ? DriftOf(mob) : default;
            bool charges = creature && c.Walk is { Kind: WalkKind.Charge };
            MoveFeel feel = !creature ? seam.Feel : charges ? default : seam.Feel with { BackSlow = 0f, StrafeSlow = 0f };
            // DEVIATION(DV2048): a player without boots or a jet pulls themself along by hand
            float pace = weightless && !creature && SteersByHandhold(mob) ? MotionStep.HandPace : 1f;
            var parameters = ViewEffects.Unsteady(new MotionParams(MotionMath.TilesPerTickFor(c.Slowdown, charges ? 1f : c.Scaled(seam.SpeedScale) * pace), c.Radius, canMove, MoveDelayTicks(c.Slowdown), IsNoClip(mob), driftX, driftY, Floats(mob),
                Feel: feel, Belt: creature && !StandsOnBelt(mob) ? default : BeltsAround(c), PassesFlaps: PassesFlaps(mob), Passes: PassesOf(mob), DriftZ: driftZ, Tall: TallOf(c),
                Jet: weightless ? JetOf(mob) : default), mob); // DEVIATION(DV1436)
            ICollisionView view = creature ? seam.Sees(c) : seam.View;
            if (ride != null)
                parameters = RideParams(ride, mob, parameters, canMove, seam.SpeedScale);
            c.Jets = MotionStep.Jets(in c.State, in parameters);
            if (c.Jets)
                parameters = MotionStep.Jetting(in frame, in parameters); // DEVIATION(DV2046)

            var events = new MotionEvents();
            int fromX = c.State.X, fromY = c.State.Y;
            // the owner (2026-10-26): a mob tg will not let turn (unconscious, dead, buckled) keeps its replicated yaw, so the others
            // see a still body however its player looks around
            // DV1719: a driver steps by its view, as its client predicts (the walk feel's slower sides are the view's); its wire yaw is its dir anyway
            MotionInput stepFrame = c.Framed && !CanFace(mob, wishDir) && ride == null ? frame with { Yaw = c.State.Yaw } : frame;
            // DV534: a step that starts with a handhold in reach may leave it behind: tg's push off (Moved's newtonian_move) follows it
            bool heldAtStart = weightless && !c.Jets && canMove && wishDir != MotionDir.None && Waiting.NoSleep(mob.get_spacemove_backup(0, FALSE)) != null;
            MotionState before = c.State;
            c.Pushed = c.Kicks = false;
            MotionStep.Step(ref c.State, in stepFrame, in parameters, view, events, c.Id);
            (short X, short Y, short Z) flies = c.Jets ? MotionStep.DriftAfter(in before, in c.State, in parameters, view.LevelHeight) : default;
            if (c.Jets)
                DriftOn(mob, flies);
            int dx = c.State.X - fromX, dy = c.State.Y - fromY;
            Thrust? push = Thrust.Along(dx, dy, events.Flies ? c.State.Height - before.Height + (c.State.Z - before.Z) * view.LevelHeight : 0);
            await ApplyEvents(world, seam, c, events, parameters, push, before.Z);
            if (ride != null && canMove && wishDir != MotionDir.None && !QDELETED(mob) && DrivenRide(seam, mob) == ride)
                await RideFace(ride, dx, dy);
            // DEVIATION(DV2023): the loose things in its way go along, as far as they get
            // DEVIATION(DV535): what pushed freed the way within this step: the step is taken again, so the press costs no time (the predictor
            // takes it again on its guess of the push)
            bool gave = !QDELETED(mob) && c.OnGrid && await PushAlong(world, seam, c, events, parameters, before);
            if ((gave || c.Pushed && MotionStep.WalksOnAfterPush(in c.State, events)) && !QDELETED(mob) && StandsOn(mob, c.Tile.X, c.Tile.Y, c.State.Z))
            {
                var again = new MotionEvents();
                MotionStep.StepAgain(ref c.State, in before, in stepFrame, in parameters, creature ? seam.Sees(c) : seam.View, again, c.Id);
                await ApplyEvents(world, seam, c, again, parameters, push, before.Z);
                dx = c.State.X - fromX;
                dy = c.State.Y - fromY;
            }
            c.Pushed = false;
            if (events.Drifting && !events.Flows && !QDELETED(mob) && UsesZeroG(mob))
            {
                if (MotionStep.Bounces(in before, in c.State, in parameters, view.LevelHeight, out (short X, short Y, short Z) back))
                    DriftOn(mob, back);
                else if (!MotionStep.IsTooFastToHold(in parameters))
                    await HaltInReach(c);
            }
            if (c.Jets && !QDELETED(mob))
            {
                // the step may have gone another way after all: tg refused a tile, what was in the way gave
                (short X, short Y, short Z) left = UsesZeroG(mob) ? MotionStep.DriftAfter(in before, in c.State, in parameters, view.LevelHeight) : default;
                if (left != flies) // (else it keeps what pushed it in the meantime)
                    DriftOn(mob, left);
                if (wishDir == MotionDir.None && !parameters.Jet.Steadies && !MotionStep.IsTooFastToHold(in parameters) && UsesZeroG(mob))
                    await HaltInReach(c); // (it only drifts)
            }
            else if (before is { Driver: MotionDriver.Grounded, Slide.Active: false, Flow.Active: false } && !c.State.Slide.Active && ride == null && (dx, dy) != (0, 0)
                && !QDELETED(mob) && JetOf(mob).Thrust > 0 && UsesZeroG(mob))
            {
                // who walks off a floor with a lit jet flies on as fast as they went
                c.Jets = true;
                DriftOn(mob, MotionStep.DriftOnFrom(in before, in c.State, view.LevelHeight));
            }
            if (!events.Drifting && !(c.Jets && wishDir == MotionDir.None) && !parameters.NoClip && !c.State.Slide.Active && ride == null)
                Stride(seam, c, dx, dy);

            // DV177: thrust within a tile is still an impulse. Waiting for Moved would discard a short tap's
            // direction on release. Keep tg's newtonian checks/force and leave the loop's own timer alone.
            if (!QDELETED(mob) && !c.Jets && canMove && wishDir != MotionDir.None && !events.Drifting
                && !parameters.NoClip && !c.State.Slide.Active && push is { } thrust && UsesZeroG(mob) && (heldAtStart || PreviewCanMove(mob)))
            {
                // what it holds on to at the end of the step ends the drift that went on beneath it, as tg's handle_move does on each tile
                if (!Dm.truthy(await SendOff(mob, thrust, own: true, force_loop: FALSE)) && !QDELETED(mob) && mob.drift_handler is { drifting_loop: not null } drift)
                    drift.handle_move(mob);
            }

            if (events.Flies)
                c.Fall.Clear();
            else if (!QDELETED(mob))
                await Falls(world, seam, c.Fall, ride != null ? ride.Vehicle : mob, c.State);
            if (!QDELETED(mob))
            {
                SyncPosture(c);
                Follow(seam, c); // the invariant: the centre's tile (a slide's target while sliding) is loc
                if (Treads(world, c))
                {
                    if (QDELETED(mob))
                        return;
                    SyncPosture(c);
                    Follow(seam, c);
                }
                if (seam.Takers.Count > 0 && (dx, dy) != (0, 0) && mob.pulledby == null && !MotionStep.Falls(in c.State))
                    seam.Takers.Remove(WhatOf(seam, c).dm_id); // (it goes its own way again: no longer the prediction's of who dragged it)
                await DragAlong(world, seam, c, before, parameters);
                if (QDELETED(mob))
                    return;
                c.NextParams = creature ? parameters : NextParamsOf(c, c.Scaled(seam.SpeedScale), refused);
            }
        }
        finally
        {
            c.Busy = false;
        }
    }

    // Whether this capsule mob is weightless (DV69: its capsule pushes off, flies by a jetpack and drifts): a mob on a turf without
    // gravity whose own movement depends on pushing off or a jetpack, so that newtonian drift may follow its steps. A mob tg lets move freely without gravity (TRAIT_SPACEWALK, FLYING,
    // TRAIT_FREE_FLOAT_MOVEMENT: Process_Spacemove is TRUE and newtonian_move never drifts it, mob_movement.dm:266-275), the
    // dev noclip (DV29) and a buckled mob (client/Move relays its moves) keep the capsule's continuous movement (DV15).
    internal static bool UsesZeroG(mob_living mob)
    {
        if (mob.loc is not turf || IsNoClip(mob) || Dm.truthy(mob.buckled))
            return false;
        if (HAS_TRAIT(mob, TRAIT_SPACEWALK) || Dm.truthy(Dm.bitand(mob.movement_type, FLYING)) || HAS_TRAIT(mob, TRAIT_FREE_FLOAT_MOVEMENT))
            return false;
        return !Dm.truthy(mob.has_gravity());
    }

    // The events in order, as tg calls (D105): a crossing is tg's real Move with PASSMOB for that call (DV16) and
    // update_dir FALSE (DV15), followed by client/Move's tail; a refused one clamps the capsule back into its tile and
    // ends the movement of this step; a press is tg's Bump of the thing whose box stopped the body, at tg's move delay; a contact
    // runs MobBump's signal part, at most once per move delay per pair. When tg's code put the mob somewhere else the
    // remaining movement events are dropped (the capsule follows loc instead). z: the level the step began on.
    private static async DmTask ApplyEvents(World world, Seam seam, Capsule c, MotionEvents events, MotionParams parameters, Thrust? push, int z)
    {
        mob_living mob = c.Mob;
        bool moving = true;
        RideCapsule ride = DrivenRide(seam, mob); // DV1719: its crossings and presses move the vehicle, which carries it
        atom_movable body = ride != null ? ride.Vehicle : mob;
        atom_movable[] pressed = PressedThings(world, events, z);
        for (int i = 0; i < events.Count; i++)
        {
            if (QDELETED(mob))
                return;
            MotionEvent e = events[i];
            switch (e.Kind)
            {
                case MotionEventKind.Crossed:
                {
                    if (!moving)
                        break;
                    (int x, int y) = c.Lean.Of(e.FromX, e.FromY);
                    if (!StandsOn(mob, x, y, z))
                    {
                        moving = false; // tg moved it elsewhere: Follow
                        break;
                    }
                    turf to = locate(e.ToX, e.ToY, z);
                    byte dir = e.Dir;
                    Footing then = default;
                    Passage passage = parameters.NoClip ? Passage.Moves : Cross(world, body, new Footing(x, y), e.ToX, e.ToY, z, e.Dir, out to, out dir, out then);
                    if (passage == Passage.Stays)
                        c.Lean = then;
                    else if (passage == Passage.Squeezes && !WalksIntoHarm(c, to, events, parameters) && await Squeeze(c, to, push))
                        c.Lean = default;
                    else if (passage == Passage.Moves && !WalksIntoHarm(c, to, events, parameters) && (ride != null ? await RideMove(ride, mob, to, dir, seam.SpeedScale) && ReferenceEquals(mob.loc, to)
                        : parameters.NoClip ? await IncorporealMove(mob, to, dir) : events.Drifting ? await DriftMove(mob, to, dir, events.Flows) : await BridgeMove(c, to, dir, c.Scaled(seam.SpeedScale), push)))
                        c.Lean = then;
                    else
                    {
                        moving = false;
                        if (StandsOn(mob, x, y, z))
                            MotionStep.ClampToTile(ref c.State, e.FromX, e.FromY, c.Lean.Leans ? 0f : WidthHere(seam, c)); // (one that leans is held at the border)
                    }
                    break;
                }
                case MotionEventKind.Level:
                {
                    if (!moving)
                        break;
                    (int x, int y) = c.Lean.Of(e.FromX, e.FromY);
                    int next = LevelBeyond(z, e.Dir);
                    moving = StandsOn(mob, x, y, z);
                    if (moving && await LevelMove(c, body, locate(e.FromX, e.FromY, z), locate(e.FromX, e.FromY, next), e.Dir, parameters.NoClip, events))
                        (z, c.Lean) = (next, default); // (one that is held on its level goes on along it)
                    break;
                }
                case MotionEventKind.Pressing when e.Thing < WalkTile.Loose: // (loose things: PushAlong)
                {
                    (int x, int y) = c.Lean.Of(e.FromX, e.FromY);
                    if (!moving || !StandsOn(mob, x, y, z) || Pressed(world, body, in e, pressed?[i], z, out turf through) is not { } thing)
                        break;
                    if (through == null)
                        await (ride != null ? RideBump(ride, thing, x, y, e, seam.SpeedScale) : BridgeBump(c, thing, x, y, e, c.Scaled(seam.SpeedScale), events.Drifting));
                    else if (ride != null ? await RideMove(ride, mob, through, e.Dir, seam.SpeedScale)
                        : events.Drifting ? await DriftMove(mob, through, e.Dir, events.Flows) : await BridgeMove(c, through, e.Dir, c.Scaled(seam.SpeedScale), push))
                        moving = false; // tg lets it through: the capsule follows loc
                    break;
                }
                case MotionEventKind.Contact:
                {
                    if (seam.Rides.TryGetValue(e.OtherId, out RideCapsule hit) && !QDELETED(hit.Vehicle))
                    {
                        // DV1719: a ridden vehicle's place is an obstacle, not a solid tile: walking into it is tg's Bump of it (living/Bump pushes it,
                        // PushAM), driving into it the vehicle's Bump; once a move delay, as a press into a solid tile is
                        if (c.ContactReady.TryGetValue(hit.Id, out long hitReady) && world.Tick < hitReady)
                            break;
                        c.ContactReady[hit.Id] = world.Tick + parameters.MoveDelayTicks;
                        if (ride != null)
                            await ride.Vehicle.Bump(hit.Vehicle);
                        else
                        {
                            // the push's own step after the pushed thing (PushAM) is the capsule's to walk, as after a press (DV535): its
                            // centre may already be on the vehicle's tile, and tg's step would put it onto the vehicle's new one
                            c.Bridging = true;
                            try { await mob.Bump(hit.Vehicle); }
                            finally { c.Bridging = false; }
                        }
                        break;
                    }
                    if (mob.client == null && seam.Mechs.TryGetValue(e.OtherId, out MechCapsule met) && !QDELETED(met.Mech))
                    {
                        if (c.ContactReady.TryGetValue(met.Id, out long metReady) && world.Tick < metReady)
                            break;
                        c.ContactReady[met.Id] = world.Tick + parameters.MoveDelayTicks;
                        await mob.Bump(met.Mech);
                        break;
                    }
                    if (!seam.Capsules.TryGetValue(e.OtherId, out Capsule other) || QDELETED(other.Mob))
                        break;
                    long tick = world.Tick;
                    if (ride == null)
                        GiveWay(world, seam, c, other);
                    if (c.ContactReady.TryGetValue(other.Id, out long ready) && tick < ready)
                        break;
                    c.ContactReady[other.Id] = tick + parameters.MoveDelayTicks;
                    if (ride != null)
                        await ride.Vehicle.Bump(other.Mob); // tg's dense vehicle meets the body in its way
                    else if (mob.client != null)
                        mob.capsule_mob_bump(other.Mob);
                    else
                    {
                        // DEVIATION(DV2006): a creature's own Bump runs (a charge hits what it meets), without tg's swap and push (IsTouching)
                        c.Touching = true;
                        try { await mob.Bump(other.Mob); }
                        finally { c.Touching = false; }
                    }
                    break;
                }
            }
        }
        HoldOnLevel(seam, ref c.State, mob, z);
    }

    // Holds a body on the level where tg kept its mob though it flew to the next one.
    private static void HoldOnLevel(Seam seam, ref MotionState state, atom_movable mover, int z)
    {
        if (state.Z != z && mover.loc is turf here && (int)here.z == z)
            MotionStep.HoldOnLevel(ref state, z, seam.View.LevelHeight);
    }

    // tg's Move of the capsule mob into a neighbouring turf: PASSMOB for this call (DEVIATION(DV16): tg's own mob-swap
    // trick, living.dm:232-245, so a turf with a standing mob is entered, not bumped), update_dir FALSE (DEVIATION(DV15): dir
    // follows the view, as tg's move loops pass it), no glide override; then client/Move's tail when it moved. True when
    // the mob is on that turf after it.
    private static async DmTask<bool> BridgeMove(Capsule c, turf to, byte dir, float speedScale, Thrust? push)
    {
        if (to == null)
            return false;
        mob_living mob = c.Mob;
        object old_dir = mob.dir;
        atom old_loc = mob.loc;
        // tg: code/modules/mob/mob_movement.dm:132  mob.set_glide_size(DELAY_TO_GLIDE_SIZE(glide_delay)) // set it now in case of
        // pulled objects. DEVIATION(DV48): the capsule's delay for a tile (its slowdown over the speed scale) stands for tg's
        // glide_delay, so a pulled thing glides behind the capsule at its speed (move_from_pull passes the puller's glide_size).
        // (a creature's walk has a delay of its own)
        mob.set_glide_size(DELAY_TO_GLIDE_SIZE((mob.client == null ? c.Slowdown : Dm.num(mob.cached_multiplicative_slowdown)) / speedScale));
        bool had_passmob = Dm.truthy(Dm.bitand(mob.pass_flags, PASSMOB));
        object moved;
        Dm.combine(ref mob.pass_flags, PASSMOB);
        Thrust? previous = c.CrossingPush;
        c.CrossingPush = push;
        c.Bridging = true;
        if (c.Jets)
            mob.inertia_moving = TRUE; // DV2046: (tg's Moved neither starts a drift nor ends the one that it flies by)
        try
        {
            moved = await mob.Move(to, (float)dir, 0, FALSE);
        }
        finally
        {
            c.Bridging = false;
            if (c.Jets)
                mob.inertia_moving = FALSE;
            c.CrossingPush = previous;
            if (!had_passmob)
                Dm.mask(ref mob.pass_flags, Dm.bitnot(PASSMOB));
        }
        bool arrived = Dm.truthy(moved) && ReferenceEquals(mob.loc, to);
        client player = mob.client;
        if (arrived && player != null)
            await player.capsule_move_tail((float)dir, old_dir, old_loc);
        return arrived;
    }

    // DEVIATION(DV2008): puts the mob under its body, which got between two rows of machines, onto a tile that tg's Move refuses. True when it is there after it.
    private static async DmTask<bool> Squeeze(Capsule c, turf to, Thrust? push)
    {
        mob_living mob = c.Mob;
        Thrust? previous = c.CrossingPush;
        c.CrossingPush = push;
        c.Bridging = true;
        if (c.Jets)
            mob.inertia_moving = TRUE; // (as in BridgeMove)
        try
        {
            await mob.forceMove(to);
        }
        finally
        {
            c.Bridging = false;
            if (c.Jets)
                mob.inertia_moving = FALSE;
            c.CrossingPush = previous;
        }
        return ReferenceEquals(mob.loc, to);
    }

    // DEVIATION(DV2020): tg's move of a body that flew to the level over or under it: its zMove, with those who sit on it and what it pulls, without the key's messages.
    // For a drift it is a move of its loop, as in DriftMove. True when the mob is on that turf after it.
    private static async DmTask<bool> LevelMove(Capsule c, atom_movable body, turf from, turf to, byte dir, bool noclip, MotionEvents events)
    {
        mob_living mob = c.Mob;
        if (noclip)
            return to != null && await IncorporealMove(mob, to, dir);
        datum_drift_handler drift = events.Drifting && !events.Flows ? mob.drift_handler : null;
        drift?.before_move(null);
        if (events.Drifting || c.Jets)
            mob.inertia_moving = TRUE;
        c.Bridging = !events.Drifting;
        bool arrived;
        try
        {
            arrived = await FlyLevel(body, from, to, dir) && ReferenceEquals(mob.loc, to);
        }
        finally
        {
            c.Bridging = false;
            if (events.Drifting || c.Jets)
                mob.inertia_moving = FALSE;
        }
        if (drift != null && !QDELETED(drift) && drift.drifting_loop != null)
            drift.after_move(null, arrived ? MOVELOOP_SUCCESS : MOVELOOP_FAILURE, drift.drifting_loop.delay);
        return arrived;
    }

    // tg's zMove of what flew over the edge of its level, with what it pulls, if tg lets it. True when it is there after it.
    private static async DmTask<bool> FlyLevel(atom_movable body, turf from, turf to, byte dir)
    {
        // (what one has on the rope goes there by itself)
        bool rope = IsOnRope(body, body.pulling);
        foreach (mob_living rider in Dm.each<mob_living>(body.buckled_mobs))
            rope |= IsOnRope(rider, rider.pulling);
        float flags = Dm.bitor(Dm.bitor(ZMOVE_CHECK_PULLS, ZMOVE_ALLOW_BUCKLED), rope ? 0 : ZMOVE_INCLUDE_PULLED);
        if (to == null || !Dm.truthy(body.can_z_move((float)dir, from, to, flags)))
            return false;
        await body.zMove((float)dir, to, flags);
        return ReferenceEquals(body.loc, to);
    }

    // tg's Bump of what a capsule presses, as its refused Move into it would: at the capsule's glide, which a push gives the pushed thing; for a drift also the end of
    // its loop's move (DriftMove).
    private static async DmTask BridgeBump(Capsule c, atom thing, int x, int y, MotionEvent press, float speedScale, bool drifts)
    {
        mob_living mob = c.Mob;
        datum_drift_handler drift = drifts ? mob.drift_handler : null;
        if (drift != null && !QDELETED(drift))
            drift.before_move(null);
        else
            mob.set_glide_size(DELAY_TO_GLIDE_SIZE((mob.client == null ? c.Slowdown : Dm.num(mob.cached_multiplicative_slowdown)) / speedScale));
        (c.Bridging, c.PressSide) = (!drifts, press.Dir);
        try
        {
            await Attempt(mob, thing, x, y, press);
        }
        finally
        {
            (c.Bridging, c.PressSide) = (false, MotionDir.None);
            if (drifts)
                mob.inertia_moving = FALSE;
        }
        if (drift != null && !QDELETED(drift) && drift.drifting_loop != null)
            drift.after_move(null, MOVELOOP_FAILURE, drift.drifting_loop.delay);
    }

    // DEVIATION(DV233): a capsule's footsteps follow the distance it walks, not its tile crossings: each half tile of travel is one of
    // tg's footstep Moves for the footstep element (which still sounds every other one: a step a tile, where tg's is every second tile;
    // the owner, 2026-10-31: more often, as a real stride, then 30 % less often than that, and set apart for running and walking in the
    // dev menu), so the rhythm stays even along a tile's edge, on a diagonal and when turning. The bridge's own Move plays none (IsBridging).
    internal const int DefaultStride = 183; // half a tile over 0.7: a step every 1.43 tiles

    /// <summary>The dev command <c>footstride</c>: the tiles walked per footstep stride (two strides a step), running or walking.</summary>
    public static void SetFootstride(World world, bool walk, float tiles)
    {
        if (!(tiles > 0f) || tiles > MaxFootstride)
            throw new ArgumentOutOfRangeException(nameof(tiles), tiles, "A stride is a positive number of tiles up to 4.");
        int subunits = Math.Max(1, (int)MathF.Round(tiles * MotionMath.SubunitsPerTile));
        Seam seam = Seam.Of(world);
        if (walk)
            seam.WalkStride = subunits;
        else
            seam.RunStride = subunits;
    }

    public const float MaxFootstride = 4f;

    private static void Stride(Seam seam, Capsule c, int dx, int dy)
    {
        mob_living mob = c.Mob;
        if (dx == 0 && dy == 0)
        {
            // the owner (2026-10-31): stopping lands the foot in the air (COMSIG_LIVING_CAPSULE_HALT); the next walk starts a new stride
            if (c.Striding && !QDELETED(mob) && mob.loc is turf && Dm.truthy(mob._listen_lookup?[COMSIG_LIVING_CAPSULE_HALT])) // SEND_SIGNAL: a mob without footsteps has no listener
                mob._SendSignal(COMSIG_LIVING_CAPSULE_HALT, Dm.list(mob));
            c.Striding = false;
            c.StrideTravel = 0;
            return;
        }
        c.Striding = true;
        c.StrideTravel += (int)Math.Sqrt((double)dx * dx + (double)dy * dy);
        int stride = mob.move_intent == MOVE_INTENT_WALK ? seam.WalkStride : seam.RunStride;
        if (c.StrideTravel < stride)
            return;
        c.StrideTravel %= stride;
        if (!QDELETED(mob) && mob.loc is turf && Dm.truthy(mob._listen_lookup?[COMSIG_LIVING_CAPSULE_STRIDE])) // SEND_SIGNAL: a mob without footsteps has no listener
            mob._SendSignal(COMSIG_LIVING_CAPSULE_STRIDE, Dm.list(mob, mob.loc, mob.dir, FALSE, null, TRUE));
    }

    // DV233: whether this movable's Moved is a capsule's bridge crossing (its footstep comes from Stride instead).
    public static bool IsBridging(atom_movable moving)
    {
        World world = World.CurrentOrNull;
        if (world != null && moving is obj_vehicle_sealed_mecha mech)
            return Seam.Of(world).Mechs.TryGetValue(mech.dm_id, out MechCapsule m) && m.Bridging;
        if (world != null && moving is obj_vehicle_ridden vehicle)
            return Seam.Of(world).Rides.TryGetValue(vehicle.dm_id, out RideCapsule ride) && ride.Bridging;
        return world != null && moving is mob_living mob && Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c)
            && ReferenceEquals(c.Mob, mob) && c.Bridging;
    }

    // DV535: PushAM of a capsule's press pushed what it pressed: true when the capsule walks on into the freed tile itself (noted, so its
    // step is taken again through that tile), false when tg's own step after the push should run.
    public static bool WalksOnAfterPush(mob_living mob)
    {
        World world = World.CurrentOrNull;
        if (world == null || !Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) || !ReferenceEquals(c.Mob, mob) || !c.Bridging)
            return false;
        c.Pushed = true;
        return true;
    }

    /// <summary>
    /// DEVIATION(DV2020): the push that one gets from what one shoots, throws or sprays: tg's goes away from the target along the floor, ours straight back from where the
    /// click aims (its <paramref name="modifiers"/>, or the one made this tick), up or down as well.
    /// </summary>
    internal static Thrust RecoilOf(atom who, atom target, DmList modifiers = null)
        => ClientSeam.TryReadAim(modifiers, out _, out _, out _, out double yaw, out double pitch) || who is mob clicker && FlightSeam.TryAimOf(clicker, out yaw, out pitch)
            ? new Thrust((float)((yaw + 180) % 360), (float)-Math.Sin(pitch * Math.PI / 180)) : new Thrust(Dm.num(get_angle(target, who)), 0);

    /// <summary>
    /// The push itself (<see cref="RecoilOf"/>), of <paramref name="newtons"/>: a shot of one newton if nothing is said. <paramref name="foreseen"/>: a player's client foresees it
    /// (<see cref="GunReady"/>), so it acts some steps later (<see cref="MotionPredictor.PushSteps"/>), before which the client can show it.
    /// </summary>
    internal static DmTask<object> Kick(atom_movable who, atom target, DmList modifiers = null, float newtons = RecoilShare, bool foreseen = false)
    {
        Thrust recoil = RecoilOf(who, target, modifiers);
        if (!foreseen || who is not mob_living { client: not null } player || CapsuleOf(player) is not { } c || !UsesZeroG(player))
            return who.newtonian_move(recoil.Angle, drift_force: newtons, dm_rise: recoil.Rise);
        (c.Recoils ??= new()).Enqueue((World.Current.Tick + MotionPredictor.PushSteps, recoil, newtons));
        return DmTask<object>.FromResult(TRUE);
    }

    /// <summary>The way a body went: BYOND's angle over the floor (clockwise from north), and how steeply it went up (the sine; negative: down).</summary>
    internal readonly record struct Thrust(float Angle, float Rise)
    {
        internal static Thrust? Along(double east, double north, double up)
            => east == 0 && north == 0 && up == 0 ? null : new Thrust((float)((Math.Atan2(east, north) * 180 / Math.PI + 360) % 360), (float)(up / Length(east, north, up)));

        /// <summary>That way as a vector of this length: east, north, up.</summary>
        internal (double X, double Y, double Z) Way(double length)
        {
            double radians = Angle * Math.PI / 180, flat = Math.Sqrt(1 - (double)Rise * Rise) * length;
            return (Math.Sin(radians) * flat, Math.Cos(radians) * flat, Rise * length);
        }
    }

    // DEVIATION(DV29): an incorporeal capsule's crossing (the dev noclip): tg's Process_Incorpmove's INCORPOREAL_MOVE_BASIC
    // branch (mob_movement.dm:186-190), `forceMove(get_step(L, direct))`, without its setDir (DV15: dir follows the view).
    // True when the mob is on that turf after it.
    // A jaunting mob (the revenant, tg's INCORPOREAL_MOVE_JAUNT) crosses through the jaunt's step (mob_movement.dm:234-251): salt,
    // a NOJAUNT turf and a blessed one refuse it, as they refuse tg's tile step.
    private static async DmTask<bool> IncorporealMove(mob_living mob, turf to, byte dir)
    {
        if (to == null)
            return false;
        if (Dm.eq(mob.incorporeal_move, INCORPOREAL_MOVE_JAUNT))
            return await client.jaunt_step(mob, to) && ReferenceEquals(mob.loc, to);
        await mob.forceMove(to);
        return ReferenceEquals(mob.loc, to);
    }

    // DEVIATION(DV69): a drifting capsule's crossing is its drift loop's move (smooth_move's move, movement_types.dm:1038, with the
    // drift handler's pre- and post-process around it, drift_handler.dm): inertia_moving while tg's Move runs (so its Moved does not
    // push again), then after_move: a failed move ends the drift (a wall), and one that leaves the mob where it can grab something
    // halts it (Process_Spacemove's continuous check). A flow (DV357) has no loop: its crossing only starts no drift. True when the mob is on that turf after it.
    private static async DmTask<bool> DriftMove(mob_living mob, turf to, byte dir, bool flows)
    {
        datum_drift_handler drift = flows ? null : mob.drift_handler;
        if (to == null || !flows && (drift == null || QDELETED(drift)))
            return false;
        drift?.before_move(null);
        mob.inertia_moving = TRUE;
        atom old_loc = mob.loc;
        bool arrived;
        try
        {
            object moved = await mob.Move(to, (float)dir, FALSE, FALSE);
            arrived = Dm.truthy(moved) && ReferenceEquals(mob.loc, to);
        }
        finally
        {
            mob.inertia_moving = FALSE;
        }
        // tg's after_move is the loop's own signal (drift_handler.dm:143): a loop that died in the step sends none. smooth_move fails
        // only when the mob did not leave its loc (movement_types.dm:1058), so a move the space level's edge carried to the
        // neighbouring level keeps drifting there.
        if (drift != null && !QDELETED(drift) && drift.drifting_loop != null)
            drift.after_move(null, ReferenceEquals(mob.loc, old_loc) ? MOVELOOP_FAILURE : MOVELOOP_SUCCESS, drift.drifting_loop.delay);
        return arrived;
    }

    /// <summary>
    /// DEVIATION(DV534): whether the capsule of <paramref name="mob"/> is near enough to <paramref name="candidate"/> to hold on to it (<see cref="MotionStep.CanHold"/>), so
    /// that tg's <c>get_spacemove_backup</c> may take it; a mob without a capsule on a turf reaches its range 1, as in tg.
    /// </summary>
    public static bool CanHold(mob mob, atom candidate)
    {
        World world = World.CurrentOrNull;
        if (world == null || mob is not mob_living living || mob.loc is not turf || get_turf(candidate) is not turf t
            || !Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) || !ReferenceEquals(c.Mob, living) || !c.OnGrid)
            return true;
        if (c.Drifts && DriftOf(living) is var drift && MotionStep.IsTooFastToHold(default(MotionParams) with { DriftX = drift.X, DriftY = drift.Y, DriftZ = drift.Z }))
            return false; // (DV2066)
        bool lattice = candidate is obj_structure_lattice;
        // shortcut: another mob counts by its whole tile, until a play test shows one held on to from too far
        WalkTile shape = lattice || candidate is mob ? WalkTile.Empty : Seam.Of(world).View.ShapeAt((int)t.x, (int)t.y, (int)t.z);
        return MotionStep.CanHold(in c.State, c.NextParams with { Radius = RadiusOf(c), Tall = TallOf(c) }, shape, lattice, (int)t.x, (int)t.y, c.Drifts);
    }

    /// <summary>DEVIATION(DV2051): whether the capsule of <paramref name="mob"/> kicks itself off the floor or the ceiling right now.</summary>
    public static bool Kicks(mob mob) => CapsuleOf(mob) is { Kicks: true };

    /// <summary>tg's question after a move of a drift (<c>Process_Spacemove</c>'s continuous check): whether it ends here. A capsule's ends only at what it touches, not at all that an arm reaches.</summary>
    internal static bool EndsDrift(atom_movable body, float dir)
    {
        Capsule c = World.CurrentOrNull is { } world && Seam.Of(world).Capsules.TryGetValue(body.dm_id, out Capsule its) && ReferenceEquals(its.Mob, body) ? its : null;
        if (c != null)
            c.Drifts = true;
        try
        {
            return Dm.truthy(Waiting.NoSleep(body.Process_Spacemove(dir, continuous_move: TRUE)));
        }
        finally
        {
            if (c != null)
                c.Drifts = false;
        }
    }

    // DEVIATION(DV534): tg checks a drift's halt after each of its loop's moves (drift_handler.dm:153 after_move); the capsule drifts a
    // little each tick, so the halt is checked each drifting tick: once it touches a handhold, Process_Spacemove's continuous check holds the mob there.
    private static async DmTask HaltInReach(Capsule c)
    {
        mob_living mob = c.Mob;
        datum_drift_handler drift = mob.drift_handler;
        datum_move_loop_smooth_move loop = drift?.drifting_loop;
        if (drift == null || QDELETED(drift) || loop == null || QDELETED(loop) || !Dm.truthy(Dm.bitand(loop.status, MOVELOOP_STATUS_RUNNING)))
            return;
        float dir = Dm.num(angle2dir(Dm.num(loop.angle)));
        c.Drifts = true;
        try
        {
            if (await mob.get_spacemove_backup(dir, TRUE) == null)
                return; // nothing in reach: no signals sent for it
        }
        finally
        {
            c.Drifts = false;
        }
        if (!EndsDrift(mob, dir) || QDELETED(drift) || drift.drifting_loop == null)
            return;
        drift.delayed = FALSE; // (each tick is a move of the loop, whose before_move says so)
        drift.glide_to_halt(loop.delay);
    }

    // DEVIATION(DV69): tg's drift of a weightless mob or thing as a velocity, 1/Flow.Unit subunit a tick: its drift loop's angle (BYOND's: clockwise
    // from north) at a tile per loop delay (smooth_move goes a tile a delay along its angle, a diagonal tile 1.4 delays). None without a
    // drift, or while the loop does not run.
    // DEVIATION(DV2020): it rises or sinks as steeply as the push did (datum_drift_handler.dm_rise).
    internal static (short X, short Y, short Z) DriftOf(atom_movable moving)
    {
        datum_drift_handler drift = moving.drift_handler;
        datum_move_loop_smooth_move loop = drift?.drifting_loop;
        if (drift == null || QDELETED(drift) || loop == null || QDELETED(loop))
            return default;
        if (!Dm.truthy(Dm.bitand(loop.status, MOVELOOP_STATUS_RUNNING)))
            return default;
        float delay = Dm.num(drift.get_loop_delay(moving)); // (the loop's own is rounded to whole ticks once a push turns the drift)
        if (!(delay > 0f))
            return default;
        float tiles = MotionMath.TickDeciseconds / delay;
        double radians = (loop.angle ?? 0f) * Math.PI / 180.0;
        double flat = Math.Sqrt(1 - (double)drift.dm_rise * drift.dm_rise) * tiles;
        static short Part(double way) => (short)Math.Clamp(Math.Round(way * MotionMath.SubunitsPerTile * Flow.Unit), short.MinValue, short.MaxValue);
        return (Part(Math.Sin(radians) * flat), Part(Math.Cos(radians) * flat), Part(drift.dm_rise * tiles));
    }

    /// <summary>
    /// DV69: whether the locomotion bridge moves <paramref name="moving"/>'s drift itself (a registered weightless capsule mob on a turf):
    /// its drift loop then keeps its timing and checks but does not move it (smooth_move's move).
    /// </summary>
    public static bool DriftsContinuously(atom_movable moving)
    {
        if (moving is not mob_living mob)
            return false;
        World world = World.CurrentOrNull;
        if (world == null || !Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) || !ReferenceEquals(c.Mob, mob) || !c.OnGrid || !UsesZeroG(mob))
            return false;
        c.WakeUntil = world.Tick + WakeTicks;
        return true;
    }

    // DEVIATION(DV29): the capsule of a mob with tg's INCORPOREAL_MOVE_BASIC ignores everything but the map's edge, as tg's
    // incorporeal step goes through walls; DEVIATION(DV1449): so does a jaunting one's (the revenant), whose crossings the jaunt's
    // own step refuses on salt, NOJAUNT and blessed tiles (IncorporealMove). The shadow walk keeps the gate's refusal.
    internal static bool IsNoClip(mob_living mob) => (Dm.eq(mob.incorporeal_move, INCORPOREAL_MOVE_BASIC) || Dm.eq(mob.incorporeal_move, INCORPOREAL_MOVE_JAUNT))
        && !Dm.truthy(is_secret_level(mob.z));

    // ---- following tg ----

    // tg's body position into the state: a lying capsule is prone (no capsule collisions, D51). The reserved drivers are
    // left alone. DEVIATION(DV1082): a dead basic mob lying on its side is prone too (DeadBasicLying.Lies, as the wire says).
    internal static void SyncPosture(Capsule c)
    {
        bool lying = DeadBasicLying.Lies(c.Mob);
        c.State.Posture = lying ? Posture.Lying : Posture.Standing;
        if (c.State.Driver == MotionDriver.Grounded || c.State.Driver == MotionDriver.Prone)
            c.State.Driver = lying ? MotionDriver.Prone : MotionDriver.Grounded;
    }

    // The capsule follows a loc change it did not make (MotionStep.Displace): a neighbouring turf slides over the mob's
    // glide time, anything else snaps; inside an object the capsule stands on the outer turf, and slides with the object
    // that carries it (a transit tube pod, a pulled locker) over that object's glide time.
    internal static void Follow(Seam seam, Capsule c)
    {
        mob_living mob = c.Mob;
        turf here = mob.loc as turf;
        if (here == null)
        {
            atom_movable carrier = mob;
            while (carrier.loc is atom_movable outerMovable)
                carrier = outerMovable;
            if (carrier.loc is turf outer && !SitsOn(seam, c, carrier, outer))
                MotionStep.Displace(ref c.State, (int)outer.x, (int)outer.y, (int)outer.z, GlideTicks(carrier.glide_size), seam.View, BodyOf(c));
            c.Fall.Clear();
            (c.State.Lurch, c.State.Flow) = (default, default);
            return;
        }
        if (World.CurrentOrNull is World flightWorld && FlightSeam.Of(flightWorld).IsFlying(mob))
            return; // DV416: the flight seam places it (PlaceInFlight)
        if (SitsOn(seam, c, mob.buckled, here))
            return;
        (int tx, int ty, int tz) = c.Tile;
        int x = (int)here.x;
        int y = (int)here.y;
        int z = (int)here.z;
        bool falls = c.Fall.New;
        c.Fall.New = false;
        if (z != tz && !falls)
            c.Fall.Clear(); // tg took it to another level: no impact waits for it
        if (x == tx && y == ty && z == tz && !falls)
        {
            // DEVIATION(DV187): a buckled mob sits at its tile's centre, where tg draws it; buckle_mob's Move(loc) onto the
            // tile it already stands on does not move the capsule, so it glides there.
            int cx = x * MotionMath.SubunitsPerTile, cy = y * MotionMath.SubunitsPerTile;
            // DEVIATION(DV1719): on a ridden vehicle it sits at the vehicle's place: its driver's capsule is that place once it got there
            if (RideOf(seam, mob) is RideCapsule ride)
            {
                if (ride.DriverId == c.Id)
                    return;
                if (ride.DriverId != 0)
                {
                    c.State.X = ride.State.X; // a passenger: the client draws it on the vehicle (DV573)
                    c.State.Y = ride.State.Y;
                    c.State.Height = ride.State.Height;
                    return;
                }
                (cx, cy) = (ride.State.X, ride.State.Y);
            }
            if (Dm.truthy(mob.buckled) && !c.State.Slide.Active && (c.State.X != cx || c.State.Y != cy))
                c.State.Slide = new Slide(cx, cy, Math.Max((ushort)1, GlideTicks(mob.glide_size)));
            return;
        }
        // M4c slice 7: a weightless capsule slides two tiles too (a client/Move step and a drift step in one tick, glided by BYOND
        // from where the mob is drawn), and one that leaned over the next tile a tile more; anything else keeps one.
        MotionStep.Displace(ref c.State, x, y, z, GlideTicks(mob.glide_size), seam.View, BodyOf(c), (c.State.Driver == MotionDriver.ZeroG ? 2 : 1) + (c.Lean.Leans ? 1 : 0), falls);
        c.Lean = default;
        // DEVIATION(DV397): a climber arrives before the ladder of the other level, where the client drew the climb (LadderPull); a level change
        // onto a ladder's tile is a climb (a ladder holds what stands above it: no fall ends there)
        if (z != tz && World.CurrentOrNull is World world && LadderAt(world, x, y, z))
            (c.State.X, c.State.Y) = LadderBody.Front(x, y, MotionMath.Quantize(RadiusOf(c)));
        // DEVIATION(DV1700): a stepladder's climber arrives on the middle of its platform going up (from its edge the capsule slid off into
        // the open space beside it and fell), and against its step side going down, where the client drew the climb (LadderPull)
        else if (z == tz + 1 && World.CurrentOrNull is World up && StepladderAt(up, x, y, tz))
            (c.State.X, c.State.Y) = (x * MotionMath.SubunitsPerTile, y * MotionMath.SubunitsPerTile);
        else if (z == tz - 1 && Math.Abs(x - tx) + Math.Abs(y - ty) == 1 && World.CurrentOrNull is World down && StepladderAt(down, tx, ty, z))
        {
            int edge = MotionMath.SubunitsPerTile / 2 - MotionMath.Quantize(RadiusOf(c));
            (c.State.X, c.State.Y) = (x * MotionMath.SubunitsPerTile + (tx - x) * edge, y * MotionMath.SubunitsPerTile + (ty - y) * edge);
        }
    }

    private static bool StepladderAt(World world, int x, int y, int z)
        => MapView.TurfAt(world, x, y, z) is turf cell && Dm.locate<obj_structure_stepladder>(cell) != null;

    // tg's glide time of one tile in ticks: ICON_SIZE_ALL pixels at glide_size pixels per tick (8 by default: 4 ticks).
    internal static ushort GlideTicks(float glide_size)
    {
        if (!(glide_size > 0f))
            return 0;
        float ticks = MathF.Ceiling(ICON_SIZE_ALL / glide_size);
        return (ushort)Math.Clamp((int)ticks, 1, ICON_SIZE_ALL);
    }

    private static bool StandsOn(mob_living mob, int x, int y, int z)
        => mob.loc is turf t && (int)t.x == x && (int)t.y == y && (int)t.z == z;

    private static void ForgetOldContacts(Walker w, long tick)
    {
        if (w.ContactReady.Count == 0)
            return;
        List<long> done = null;
        foreach (KeyValuePair<long, long> pair in w.ContactReady)
        {
            if (pair.Value <= tick)
                (done ??= new List<long>()).Add(pair.Key);
        }
        if (done != null)
        {
            foreach (long id in done)
            {
                w.ContactReady.Remove(id);
                w.Shoves.Remove(id);
            }
        }
    }

    // ---- parameters ----

    // The BYOND direction of a wish vector, as keyLoop would hold keys: a component counts when it is more than 22.5
    // degrees away from the other axis (tan 22.5 is 0.414).
    public static byte WishDir(sbyte moveX, sbyte moveY) => SectorDir(moveX, moveY);

    // Of one who flies: up or down too.
    private static byte WishDir(in MotionInput wish, bool flies) => flies ? MotionFacing.FlightDir(in wish) : SectorDir(wish.MoveX, wish.MoveY);

    // Whether a player's keys take the mob itself, the eye it looks through, or what it jaunts in or drives up and down too.
    private static bool FliesItself(Seam seam, mob_living mob)
        => isAI(mob) || mob.remote_control is mob_eye_camera_remote || mob.loc is obj_effect_dummy_phased_mob || DrivenRide(seam, mob) is { } ride && Floats(ride.Vehicle)
            || mob.loc is turf && !Dm.truthy(mob.buckled) && (IsNoClip(mob) || Floats(mob) || UsesZeroG(mob));

    // The turf a step in a direction of WishDir leads to: its own at the edge of the map and where there is no level over or under it (client/Move wants a turf).
    internal static object StepToward(atom_movable mover, byte dir)
        => ((dir & (MotionDir.Up | MotionDir.Down)) != 0 ? get_step_multiz(mover, (float)dir) : get_step(mover, dir)) ?? get_turf(mover);

    // DV15: the frame's wish vector (x east, y north) turned clockwise by the BYOND angle from one direction to another (dir2angle:
    // north 0, east 90), its length kept; the rest of the frame unchanged. From up or down, or to them, it points exactly that way.
    internal static MotionInput TurnWish(in MotionInput frame, byte from, byte to)
    {
        static sbyte Clamp(double v) => (sbyte)Math.Clamp((int)Math.Round(v), -MotionInput.MaxMove, MotionInput.MaxMove);
        if (((from | to) & (MotionDir.Up | MotionDir.Down)) != 0)
        {
            double length = Math.Sqrt(frame.MoveX * frame.MoveX + frame.MoveY * frame.MoveY + frame.MoveZ * frame.MoveZ);
            if ((to & (MotionDir.Up | MotionDir.Down)) != 0)
                return frame with { MoveX = 0, MoveY = 0, MoveZ = Clamp(to == MotionDir.Up ? length : -length) };
            double angle = Dm.num(dir2angle((float)to)) * Math.PI / 180.0;
            return frame with { MoveX = Clamp(Math.Sin(angle) * length), MoveY = Clamp(Math.Cos(angle) * length), MoveZ = 0 };
        }
        double degrees = Dm.num(dir2angle((float)to)) - Dm.num(dir2angle((float)from));
        double r = degrees * Math.PI / 180.0;
        double cos = Math.Cos(r), sin = Math.Sin(r);
        double x = frame.MoveX * cos + frame.MoveY * sin;
        double y = -frame.MoveX * sin + frame.MoveY * cos;
        return frame with { MoveX = Clamp(x), MoveY = Clamp(y) };
    }

    // The bridge's 8-sector rule (MotionFacing.SectorDir): WishDir and the shove direction of two capsule mobs (DV17) use it.
    internal static byte SectorDir(long x, long y) => MotionFacing.SectorDir(x, y);

    // tg's move delay in ticks: the delay rule of waiting-model.md section 8 (floor with a relative epsilon, at least 1).
    internal static short MoveDelayTicks(float slowdown)
    {
        float ticks = MathF.Floor(slowdown / MotionMath.TickDeciseconds * (1f + 1e-6f));
        return (short)Math.Clamp((int)ticks, 1, short.MaxValue);
    }

    // The gate's answer without running it (no signal is sent, nothing is rolled): what the private block tells the
    // predictor (with the gate's own refusal of the tick, NextParamsOf). The gate itself decides each tick a key is held.
    // A weightless capsule mob (UsesZeroG) moves by tg's client/Move, whose own steps push move_delay: its preview leaves that
    // test out, so CanMove says whether a held key would step once the cadence allows. Without holding, it may have nothing in reach to push off.
    internal static bool PreviewCanMove(mob_living mob, byte dir = MotionDir.None, bool holding = true)
    {
        client player = mob.client;
        if (player == null || !Dm.truthy(mob.loc))
            return false;
        if (world.time < player.move_delay && !UsesZeroG(mob))
            return false; // client/Move's first test (:47): tg's stops (Process_Grab, a failed resist_grab) hold the capsule
        if (HAS_TRAIT(mob, TRAIT_NO_TRANSFORM) || mob.stat == DEAD)
            return false;
        if (IsNoClip(mob))
            return true; // client/Move moves an incorporeal mob before its other checks (:70), DV29
        if (Dm.truthy(mob.incorporeal_move) || Dm.truthy(mob.remote_control))
            return false;
        // tg: code/modules/mob/mob_movement.dm:77: an AI's keys fly its eye (DV423); its own mob never moves
        if (isAI(mob))
            return false;
        if (PreviewGrabHolds(mob))
            return false;
        if (Dm.truthy(mob.buckled))
            return false;
        if (!Dm.truthy(Dm.bitand(mob.mobility_flags, MOBILITY_MOVE)))
            return false;
        if (mob.loc is not turf)
            return false;
        return PreviewSpacemove(mob, dir, holding);
    }

    // Process_Spacemove's answer without its signals (atoms_movable.dm:1287, mob_movement.dm:264), so that a weightless mob's
    // predictor does not walk where the gate refuses every step (the owner's play test 2026-10-09: the view jerked forward and
    // back in space). The checks with side effects or signals are left out: the push off itself (newtonian_move of a loose
    // backup, the halt signal); COMSIG_MOVABLE_SPACEMOVE is asked without being sent (JetOf, M4c slice 6:
    // a lit jetpack lets its wearer move). M4b slice 1: tg's get_spacemove_backup is
    // translated, so a weightless mob next to something it can push off may step, as the gate lets it.
    internal static bool PreviewSpacemove(mob_living mob, byte dir, bool holding)
    {
        if (Dm.truthy(mob.has_gravity()))
            return true;
        if (JetOf(mob).Thrust > 0)
            return true;
        if (Dm.truthy(mob.pulledby) && (mob.pulledby.pulledby != mob || Dm.truthy(mob.moving_from_pull)))
            return true;
        if (Dm.truthy(mob.throwing))
            return true;
        if (HAS_TRAIT(mob, TRAIT_SPACEWALK))
            return true;
        if (Dm.truthy(Dm.bitand(mob.movement_type, FLYING)) || HAS_TRAIT(mob, TRAIT_FREE_FLOAT_MOVEMENT))
            return true;
        if (HAS_TRAIT(mob, TRAIT_NOGRAV_ALWAYS_DRIFT))
            return false;
        return !holding || Waiting.NoSleep(mob.get_spacemove_backup((float)dir, FALSE)) != null;
    }

    // Process_Grab's answer without its effects (mob_movement.dm:152-164): true where it would stop the move. A grab the
    // mob is held in while incapacitated or restrained stops it; any other grab is resisted (resist_grab, living.dm:1183),
    // which breaks a passive one at once but rolls against an aggressive one (its effective state, here without the
    // COMSIG_MOVABLE_GRABBED_RESISTING handlers): the predictor is told no until the roll succeeds.
    internal static bool PreviewGrabHolds(mob_living mob)
    {
        mob puller = mob.pulledby;
        if (puller == null)
            return false;
        if (ReferenceEquals(puller, mob.pulling) && puller.grab_state == GRAB_PASSIVE)
            return false; // :155, a mutual passive pull is not resisted
        if (HAS_TRAIT(mob, TRAIT_INCAPACITATED) || HAS_TRAIT(mob, TRAIT_RESTRAINED))
            return true; // :157-163
        float effective_grab_state = puller.grab_state; // living.dm:1190-1227
        if (Dm.num(mob.body_position) == LYING_DOWN)
            effective_grab_state++;
        if (HAS_TRAIT(mob, TRAIT_GRABWEAKNESS))
            effective_grab_state++;
        if (Dm.truthy(mob.get_timed_status_effect_duration(typeof(datum_status_effect_staggered))) && (Dm.num(mob.get_fire_loss()) + Dm.num(mob.get_brute_loss())) >= 40)
            effective_grab_state++;
        if (HAS_TRAIT(mob, TRAIT_GRABRESISTANCE))
            effective_grab_state--;
        if (puller is mob_living_carbon_human human_puller && human_puller.get_active_hand() is obj_item_bodypart grabbing_bodypart)
            effective_grab_state += grabbing_bodypart.unarmed_grab_state_bonus;
        return effective_grab_state >= GRAB_AGGRESSIVE;
    }

    // client/Move's pull turn (mob_movement.dm:143-144): a mob pulling a dense object that is not a mob is turned to face it
    // after each step (capsule_move_tail). DEVIATION(DV48): while that holds, the view's yaw does not turn the mob.
    internal static bool PullTurnsAround(mob_living mob)
    {
        atom_movable P = mob.pulling;
        return P != null && !ismob(P) && Dm.truthy(P.density);
    }

    // Whether the yaw may turn the mob (setDir). tg turns a player's mob two ways: client/Move's Move (the gate passes and
    // the mob steps) and face_atom on a click, which refuses a buckled mob and one unconscious or in crit
    // (_onclick/click.dm:426, IS_UNCONSCIOUS_OR_CRIT). So a dead, unconscious or critical body keeps its dir, a buckled one
    // keeps the dir its chair gives it, and a soft crit mob turns only while it crawls. A mob that steers a remote_control (a
    // camera eye) keeps its dir too: client/Move relays its keys before any step (mob_movement.dm:107); so does an AI, whose keys and view are its eye's.
    internal static bool CanFace(mob_living mob, byte wishDir)
    {
        if (mob.remote_control != null || isAI(mob))
            return false;
        // DEVIATION(DV421): a leaning mob standing still keeps its back to the wall while the player looks around (tg's lean ends on a
        // turn, and the view turns a player's mob, DV15); a step (COMSIG_MOB_CLIENT_PRE_MOVE) ends the lean as in tg
        if (wishDir == MotionDir.None && HAS_TRAIT_FROM(mob, TRAIT_UNDENSE, LEANING_TRAIT))
            return false;
        if (!Dm.truthy(mob.buckled) && !IS_UNCONSCIOUS_OR_CRIT(mob))
            return true;
        return wishDir != MotionDir.None && PreviewCanMove(mob);
    }

    // DEVIATION(DV703): the radial's Turn around: after three seconds of the user's do_after a standing body faces him, or turns its back to
    // him when it faced him already (a lying body has DV690's Turn over, mob_living.radial_turn_over). A body its player steers
    // (CanFace, a client) turns by its player's view: the own motion parameters ask his client to turn the camera (TurnSeq, TurnYaw), and
    // his frames bring the yaw and dir back as any turn of the view does. Any other body is turned here, its yaw swept over a few ticks:
    // the capsule's and the frame it repeats (a mob without a player keeps its last one), its dir set on the way (a buckled mob's wire
    // yaw is its dir, DV126).
    internal const int TurnAroundTicks = 5;

    internal static async DmTask TurnAround(World world, mob_living user, mob_living mob)
    {
        if (QDELETED(mob) || QDELETED(user) || mob.body_position == LYING_DOWN || !Dm.truthy(await do_after(user, 3 * SECONDS, mob)) || QDELETED(mob) || QDELETED(user))
            return;
        Seam seam = Seam.Of(world);
        seam.Capsules.TryGetValue(mob.dm_id, out Capsule c);
        seam.Capsules.TryGetValue(user.dm_id, out Capsule u);
        // free movement lets two capsules share a tile, where get_dir is 0: the positions say where he stands
        (int mx, int my) = c != null ? (c.State.X, c.State.Y) : ((int)Dm.num(mob.x) * MotionMath.SubunitsPerTile, (int)Dm.num(mob.y) * MotionMath.SubunitsPerTile);
        (int ux, int uy) = u != null ? (u.State.X, u.State.Y) : ((int)Dm.num(user.x) * MotionMath.SubunitsPerTile, (int)Dm.num(user.y) * MotionMath.SubunitsPerTile);
        if (mob.body_position == LYING_DOWN)
            return; // lay down during the wait: the radial offers it Turn over now
        if (mx == ux && my == uy)
            return; // on one spot: no side to face
        ushort yaw = YawToward(ux - mx, uy - my);
        ushort facing = c?.State.Yaw ?? MotionFacing.YawOf((byte)Dm.num(mob.dir));
        if (Math.Abs((int)(short)(ushort)(yaw - facing)) < 0x4000) // (int: a half turn is short.MinValue)
            yaw = (ushort)(yaw + 0x8000); // it faces him already: its back is turned to him
        if (c != null && mob.client != null && CanFace(mob, MotionDir.None))
        {
            c.TurnSeq = (byte)(c.TurnSeq == byte.MaxValue ? 1 : c.TurnSeq + 1);
            c.TurnYaw = yaw;
            return;
        }
        await mob.setDir(MotionFacing.Nearest(yaw));
        if (c == null)
            return;
        ushort from = c.State.Yaw;
        int turn = (short)(ushort)(yaw - from); // the short way round, -32768 to 32767
        for (int i = 1; i <= TurnAroundTicks && !QDELETED(mob); i++)
        {
            var now = (ushort)(from + turn * i / TurnAroundTicks);
            c.State.Yaw = now;
            c.Frame = c.Frame with { Yaw = now };
            (c.Look, c.DirSeen) = (now, (byte)Dm.num(mob.dir));
            if (i < TurnAroundTicks)
                await sleep(Dm.world.tick_lag);
        }
    }

    // The compass yaw (north 0, clockwise, 65536 a turn) of the direction (dx east, dy north).
    internal static ushort YawToward(long dx, long dy)
        => (ushort)((int)Math.Round(Math.Atan2(dx, dy) / (2 * Math.PI) * 65536.0) & 0xFFFF);

    // The next tick's parameters. CanMove is the preview's after this tick's step, and false where the gate refused the held
    // wish this tick (a COMSIG_MOB_CLIENT_PRE_LIVING_MOVE blocker such as a slip's force_move, a direction Process_Spacemove
    // refuses, a failed grab resist): the predictor follows the server's own answer, not only the preview's.
    internal static MotionParams NextParamsOf(Capsule c, float speedScale, bool gateRefused = false)
    {
        MotionParams walk = NextWalkParamsOf(c, speedScale, gateRefused);
        // DV1719: a driver's capsule takes its ridden vehicle's speed and bulk
        Seam seam = Seam.Of(World.Current);
        return DrivenRide(seam, c.Mob) is RideCapsule ride ? RideParams(ride, c.Mob, walk, !gateRefused && RidePreview(ride, c.Mob), seam.SpeedScale) : walk;
    }

    private static MotionParams NextWalkParamsOf(Capsule c, float speedScale, bool gateRefused)
    {
        c.Slowdown = Dm.num(c.Mob.cached_multiplicative_slowdown);
        bool weightless = c.OnGrid && UsesZeroG(c.Mob), byHandhold = weightless && SteersByHandhold(c.Mob);
        bool able = PreviewCanMove(c.Mob, holding: !byHandhold);
        (short driftX, short driftY, short driftZ) = weightless ? DriftOf(c.Mob) : default;
        (ulong mask, ulong weightBelow, float otherSlowdown) = c.OnGrid && c.Mob.client != null ? GravityAround(c) : (0UL, 0UL, 0f);
        ulong things = c.OnGrid && c.Mob.client != null ? WeightlessAround(c) : 0UL;
        bool centred = mask != 0 || things is not (0 or MotionParams.GravityMaskAll);
        var here = c.Mob.loc as turf;
        float? intentSlowdown = SlowdownAfterIntentToggle(c.Mob, c.Slowdown);
        // (tg's FLOATING of one without weight ends where the floor has weight, which the client sees before this could tell it: its ZeroG driver flies it)
        bool floats = !weightless && Floats(c.Mob) || c.Mob.loc is obj_effect_dummy_phased_mob;
        // DEVIATION(DV2048): without weight a player without a jet pulls themself along by hand
        float byHand = speedScale * (c.Mob.client != null && SteersByHandhold(c.Mob) ? MotionStep.HandPace : 1f);
        (float pace, float otherPace) = weightless ? (byHand, speedScale) : (speedScale, byHand);
        return ViewEffects.Unsteady(new MotionParams(MotionMath.TilesPerTickFor(c.Slowdown, pace), RadiusOf(c), able && !gateRefused, MoveDelayTicks(c.Slowdown), IsNoClip(c.Mob), driftX, driftY,
            floats, mask, centred ? (int)here.x : 0, centred ? (int)here.y : 0, mask == 0 ? 0f : MotionMath.TilesPerTickFor(otherSlowdown, otherPace),
            intentSlowdown is float s ? MotionMath.TilesPerTickFor(s, pace) : 0f, intentSlowdown is float d ? MoveDelayTicks(d) : (short)0,
            mask != 0 && SteersWithoutBackup(c.Mob), (weightless || mask != 0) && PushDrifts(c.Mob) ? MotionMath.TickDeciseconds / InertiaDelayFromRest(c.Mob) : 0f, 0,
            Seam.Of(World.Current).Feel, BeltsAround(c), PassesFlaps: PassesFlaps(c.Mob), Passes: PassesOf(c.Mob),
            HaltsAtHandhold: (weightless || mask != 0) && HaltsAtHandhold(c.Mob), SteersByHandhold: byHandhold,
            Pulling: DraggedOf(World.Current, Seam.Of(World.Current), c.Mob) is not 0 and long dragged ? dragged : c.Mob.pulling?.dm_id ?? 0, TurnSeq: c.TurnSeq, TurnYaw: c.TurnYaw, DriftZ: driftZ, Tall: TallOf(c),
            Jet: weightless || mask != 0 ? JetOf(c.Mob) : default, WeightBelow: weightBelow, GravityZ: weightBelow == 0 ? 0 : (int)here.z, Weightless: things), c.Mob);
    }

    // Protocol version 89: whether tg's drift of this mob, or the one its next push starts, halts where it can grab something (drift_handler.dm:153
    // after_move's Process_Spacemove, then glide_to_halt with its client): not a lit jetpack's TRAIT_NOGRAV_ALWAYS_DRIFT, nor DV412's blow.
    // shortcut: a COMSIG_MOB_ATTEMPT_HALT_SPACEMOVE blocker and a delayed loop are not looked at; the server corrects them.
    private static bool HaltsAtHandhold(mob_living mob)
        => mob.client != null && !HAS_TRAIT(mob, TRAIT_NOGRAV_ALWAYS_DRIFT)
            && !(mob.drift_handler is { } drift ? drift.dm_blown : Dm.num(Dm.world.time) - mob.dm_blown_at <= atom_movable.BlownWindow);

    // DEVIATION(DV347): the running belts around a capsule mob that rides them (RidesBelts), for its capsule to ride continuously on the
    // server and in its client's prediction: every belt of tg's GLOB.conveyors_by_id within the field with its movedir while it operates,
    // at the speed of the belt under the mob (else the nearest's). shortcut: one speed for the field, so a rider crossing onto a belt of
    // another speed is corrected once, and of two belts on one tile the last listed wins (tg's should_move reads the first, locate() in
    // loc); per-tile speeds and tg's order when a map mixes them.
    internal static BeltField BeltsAround(Capsule c)
    {
        if (!RidesBelts(c) || c.Mob.loc is not turf here || GLOB?.conveyors_by_id is not DmList byId)
            return default;
        int x0 = (int)here.x, y0 = (int)here.y, z = (int)here.z;
        var field = new BeltField(0, 0, 0, 0, x0, y0, 0);
        float speed = 0f;
        int nearest = int.MaxValue;
        foreach (object key in Dm.each(byId))
        {
            if (byId[key] is not DmList members)
                continue;
            foreach (obj_machinery_conveyor belt in Dm.each<obj_machinery_conveyor>(members))
            {
                if (belt.loc is not turf t || (int)t.z != z || Dm.eq(belt.operating, obj_machinery_conveyor.CONVEYOR_OFF))
                    continue;
                int dx = (int)t.x - x0, dy = (int)t.y - y0;
                byte dir = (byte)Dm.num(belt.movedir);
                if (Math.Abs(dx) > BeltField.Reach || Math.Abs(dy) > BeltField.Reach
                    || (dir != MotionDir.North && dir != MotionDir.South && dir != MotionDir.East && dir != MotionDir.West))
                    continue;
                field = field.With(dx, dy, dir);
                int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
                if (distance < nearest)
                {
                    nearest = distance;
                    speed = belt.speed;
                }
            }
        }
        if (nearest == int.MaxValue || !(speed > 0f))
            return default;
        // tg's delay, speed * 1 SECONDS deciseconds a tile (conveyor.dm:280), as subunits a tick, times MOVE_SPEED_SCALE (D106) as a mob's own
        // speed is: running stays faster than a belt by tg's ratio
        short subunits = (short)Math.Clamp(MotionMath.Quantize(MotionMath.TickDeciseconds / (speed * 10f) * Seam.Of(World.Current).SpeedScale), 1, short.MaxValue);
        return field with { Speed = subunits };
    }

    // DV347: whether tg's convey component would carry this capsule mob (its should_move, conveyor_movement.dm:25-31: on the ground or out
    // cold, not anchored, with gravity) while its capsule walks on a grid: not weightless (DV69), buckled (what it is buckled to rides) or
    // through the dev noclip (DV29), which tg's convey loop keeps moving.
    internal static bool RidesBelts(Capsule c)
    {
        mob_living mob = c.Mob;
        if (!c.OnGrid || mob.loc is not turf || IsNoClip(mob) || Dm.truthy(mob.buckled) || UsesZeroG(mob))
            return false;
        if (Dm.truthy(Dm.bitand(mob.movement_type, MOVETYPES_NOT_TOUCHING_GROUND)) && !IS_UNCONSCIOUS_OR_CRIT(mob))
            return false;
        return !Dm.truthy(mob.anchored) && Dm.truthy(mob.has_gravity());
    }

    /// <summary>
    /// DV347: whether the locomotion bridge rides <paramref name="moving"/> along the belts itself (a registered capsule mob that
    /// <see cref="RidesBelts"/>): its convey loop then keeps its timing and its enter and exit checks but does not move it.
    /// </summary>
    public static bool RidesBeltsContinuously(atom_movable moving)
    {
        if (moving is not mob_living mob)
            return false;
        World world = World.CurrentOrNull;
        if (world == null || !Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) || !ReferenceEquals(c.Mob, mob) || !RidesBelts(c))
            return false;
        c.WakeUntil = world.Tick + WakeTicks;
        return true;
    }

    // DEVIATION(DV177): whether a push without weight surely starts a drift whatever its direction, so the client may predict
    // it at InertiaDelayFromRest's speed: newtonian_move's Process_Spacemove(continuous) answers no (atoms_movable.dm:1287, mob_movement.dm:264)
    // without a backup, or with a lit jetpack's TRAIT_NOGRAV_ALWAYS_DRIFT (jetpack.dm:59). DV534: a backup is only one in the hand's reach,
    // which the client tells for itself (SteersByHandhold): a step that leaves the last one behind drifts.
    internal static bool PushDrifts(mob_living mob)
        => !(JetOf(mob).Steadies || (Dm.truthy(mob.pulledby) && (mob.pulledby.pulledby != mob || Dm.truthy(mob.moving_from_pull))) || Dm.truthy(mob.throwing)
            || HAS_TRAIT(mob, TRAIT_SPACEWALK) || Dm.truthy(mob.buckled) || Dm.truthy(Dm.bitand(mob.movement_type, FLYING)) || HAS_TRAIT(mob, TRAIT_FREE_FLOAT_MOVEMENT));

    // Protocol version 50: PreviewSpacemove's answers that need no gravity and nothing to push off (a lit jetpack's stabilizer, a pull, a
    // throw, spacewalking), in its order, so the predictor knows whether a step off a floor into space still steers.
    private static bool SteersWithoutBackup(mob_living mob)
        => JetOf(mob).Thrust > 0 || (Dm.truthy(mob.pulledby) && (mob.pulledby.pulledby != mob || Dm.truthy(mob.moving_from_pull)))
           || Dm.truthy(mob.throwing) || HAS_TRAIT(mob, TRAIT_SPACEWALK);

    // Whether a weightless mob steers only by something to push off.
    private static bool SteersByHandhold(mob_living mob) => !SteersWithoutBackup(mob) && !HAS_TRAIT(mob, TRAIT_NOGRAV_ALWAYS_DRIFT);

    // Protocol version 50: tg's drift_handler/get_loop_delay (drift_handler.dm:225), here of a new drift of 1 newton, the one a step off a floor starts.
    internal static float InertiaDelayFromRest(atom_movable body, float newtons = 1)
        => DEFAULT_INERTIA_SPEED / PaceOf(newtons) * Math.Min(Dm.num(body.inertia_move_multiplier_passive), Dm.num(body.inertia_move_multiplier_active));

    // Protocol version 49: tg's slowdown after toggle_move_intent (update_move_intent_slowdown puts the other config_walk_run modifier under
    // the same id): the current one's slowdown taken out and the cached other one's put in; null when the mob has neither.
    private static float? SlowdownAfterIntentToggle(mob_living mob, float slowdown)
    {
        if (mob.movespeed_modification?[MOVESPEED_ID_MOB_WALK_RUN] is not datum_movespeed_modifier_config_walk_run current)
            return null;
        Type other = current is datum_movespeed_modifier_config_walk_run_walk ? typeof(datum_movespeed_modifier_config_walk_run_run) : typeof(datum_movespeed_modifier_config_walk_run_walk);
        if (GLOB.movespeed_modification_cache[other] is not datum_movespeed_modifier_config_walk_run next)
            return null;
        bool applies = Dm.truthy(Dm.bitand(current.movetypes, mob.movement_type)) && !Dm.truthy(Dm.bitand(current.blacklisted_movetypes, mob.movement_type));
        return applies ? slowdown - Dm.num(current.multiplicative_slowdown) + Dm.num(next.multiplicative_slowdown) : slowdown;
    }

    // Protocol version 48: where around the mob it would be weightless (UsesZeroG on that tile; bit (dy + 3) * 7 + dx + 3), so that its
    // client predicts the step off a floor into space and back, and its slowdown on the other kind (tg's update_movespeed with FLOATING
    // flipped, which the jetpack's full speed hangs on). Nothing (0) when the 7 x 7 tiles are all alike.
    // M10 slice J: the mask's 48 has_gravity calls were a third of the server's allocation with 100 players, so it is kept while the
    // mob stays on its tile and that tile's gravity holds, for at most GravityReuseTicks (a floor breached beside it shows in half a second).
    // Protocol version 149: of one without weight also the tiles of the level below that give it weight (WeightBelow), for its landing.
    internal static (ulong Mask, ulong WeightBelow, float OtherSlowdown) GravityAround(Capsule c)
    {
        mob_living mob = c.Mob;
        if (mob.loc is not turf here || IsNoClip(mob) || Dm.truthy(mob.buckled)
            || HAS_TRAIT(mob, TRAIT_SPACEWALK) || Dm.truthy(Dm.bitand(mob.movement_type, FLYING)) || HAS_TRAIT(mob, TRAIT_FREE_FLOAT_MOVEMENT))
            return (0UL, 0UL, 0f);
        bool centre = !Dm.truthy(mob.has_gravity(here));
        bool boots = HAS_TRAIT(mob, TRAIT_NEGATES_GRAVITY);
        long tick = World.CurrentOrNull?.Tick ?? 0;
        if (!ReferenceEquals(here, c.GravityTile) || boots != c.GravityBoots || centre != c.GravityWeightless || tick < c.GravityTick || tick - c.GravityTick >= GravityReuseTicks)
        {
            int z = (int)here.z;
            c.GravityMask = GravityMask(mob, here, z, centre);
            c.WeightBelow = centre && ShapeIndex.Of(World.Current).LinkedBelow(z) ? ~GravityMask(mob, here, z - 1, centre) & MotionParams.GravityMaskAll : 0UL;
            c.GravityBoots = boots;
            c.GravityTile = here;
            c.GravityWeightless = centre;
            c.GravityTick = tick;
        }
        ulong mask = c.GravityMask;
        // (where weight began or ended with this step the state goes out with the old driver: the client is told, or its next steps would keep it)
        bool turned = centre ? c.State.Driver == MotionDriver.Grounded : c.State.Driver == MotionDriver.ZeroG;
        if (!turned && (mask == 0 || mask == MotionParams.GravityMaskAll && c.WeightBelow == 0))
            return (0UL, 0UL, 0f);
        if (mask == 0)
            mask = MotionParams.AllWeigh;
        object floating = centre ? Dm.bitand(mob.movement_type, ~(int)FLOATING) : Dm.bitor(mob.movement_type, FLOATING);
        return (mask, c.WeightBelow, SlowdownAs(mob, floating));
    }

    // Protocol version 150: where around the mob a thing weighs nothing, for its client to push it and see it drift. Mostly that is where the mob does not either (GravityAround was asked just before);
    // not for who wears magboots, has gravity of their own, sits on something or flies.
    private static ulong WeightlessAround(Capsule c)
    {
        mob_living mob = c.Mob;
        if (mob.loc is not turf here || IsNoClip(mob))
            return 0UL;
        if (!Dm.truthy(mob.buckled) && !HAS_TRAIT(mob, TRAIT_NEGATES_GRAVITY) && !HAS_TRAIT(mob, TRAIT_SPACEWALK) && !HAS_TRAIT(mob, TRAIT_FREE_FLOAT_MOVEMENT)
            && !Dm.truthy(Dm.bitand(mob.movement_type, FLYING)) && !Dm.truthy(mob._listen_lookup?[COMSIG_ATOM_HAS_GRAVITY]))
            return c.GravityMask;
        World world = World.Current;
        bool none = !Dm.truthy(here.has_gravity(here));
        if (ReferenceEquals(here, c.WeightlessTile) && none == c.WeightlessHere && world.Tick >= c.WeightlessTick && world.Tick - c.WeightlessTick < GravityReuseTicks)
            return c.Weightless;
        ulong mask = 0;
        for (int bit = 0; bit < 49; bit++)
            if (MapView.TurfAt(world, (int)here.x + bit % 7 - 3, (int)here.y + bit / 7 - 3, (int)here.z) is { } turf ? !Dm.truthy(turf.has_gravity(turf)) : MapView.IsUnmade(world, (int)here.x + bit % 7 - 3, (int)here.y + bit / 7 - 3, (int)here.z) || none)
                mask |= 1UL << bit;
        (c.Weightless, c.WeightlessTile, c.WeightlessHere, c.WeightlessTick) = (mask, here, none, world.Tick);
        return mask;
    }

    private const int GravityReuseTicks = 10;

    private static ulong GravityMask(mob_living mob, turf here, int z, bool centre)
    {
        ulong mask = 0;
        for (int dy = -3; dy <= 3; dy++)
        {
            for (int dx = -3; dx <= 3; dx++)
            {
                if (dx == 0 && dy == 0 && z == (int)here.z ? centre : !HasWeightAt(mob, (int)here.x + dx, (int)here.y + dy, z, !centre))
                    mask |= 1UL << ((dy + 3) * 7 + dx + 3);
            }
        }
        return mask;
    }

    // Whether the mob would have weight on a tile. Magboots hold by the tile that they come onto, not by the one that they are on (DV2065).
    private static bool HasWeightAt(mob_living mob, int x, int y, int z, bool now)
    {
        World world = World.Current;
        bool boots = HAS_TRAIT(mob, TRAIT_NEGATES_GRAVITY);
        if (boots && BootsHold(world, x, y, z))
            return true;
        if (MapView.TurfAt(world, x, y, z) is { } turf)
            return Dm.truthy(boots ? mob.place_has_gravity(turf) : mob.has_gravity(turf));
        return now && (!MapView.IsUnmade(world, x, y, z) || Dm.truthy(mob._listen_lookup?[COMSIG_ATOM_HAS_GRAVITY])); // (open space that nobody needed yet has none, but for who carries their own)
    }

    // tg's update_movespeed (_movespeed_modifier.dm:175) for another movement_type, without setting anything or sending its signal.
    private static float SlowdownAs(mob_living mob, object movementType)
    {
        float slowdown = 0;
        DmList conflicts = Dm.list();
        foreach (object key in Dm.each(mob.get_movespeed_modifiers()))
        {
            if (mob.movespeed_modification[key] is not datum_movespeed_modifier m)
                continue;
            if (!Dm.truthy(Dm.bitand(m.movetypes, movementType)) || Dm.truthy(Dm.bitand(m.blacklisted_movetypes, movementType)))
                continue;
            if (Dm.truthy(m.conflicts_with))
            {
                if (abs(Dm.num(conflicts[m.conflicts_with])) < abs(Dm.num(m.multiplicative_slowdown)))
                    conflicts[m.conflicts_with] = m.multiplicative_slowdown;
                else
                    continue;
            }
            slowdown += Dm.num(m.multiplicative_slowdown);
        }
        return slowdown;
    }
}
