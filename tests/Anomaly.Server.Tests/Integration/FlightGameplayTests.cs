using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using System.IO;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV416 (D328) through the real server with a headless client, on the fixture tests/fixtures/maps/t2/multiz (two linked levels, a 3 x 3
/// room each, open space at (3, 3, 2)): a player throws a wrench at the open space beside her with the crosshair on it; it flies an arc
/// the client draws from the server's own segments, drops through the hole and lands on the floor below, and no drawn frame jumps.
/// </summary>
public class FlightGameplayTests(ITestOutputHelper output)
{
    private static string Fixture()
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string candidate = Path.Combine(dir, "tests", "fixtures", "maps", "t2", "multiz");
            if (Directory.Exists(candidate)) return candidate;
        }
        throw new InvalidOperationException("tests/fixtures/maps/t2/multiz not found");
    }

    [Fact]
    public void AThrownWrenchArcsIntoTheOpenSpaceAndFallsSmoothlyToTheFloorBelow()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var aliceMob = (mob_living_carbon_human)w.MobOf(alice);
        long wrenchId;
        using (w.World.Enter())
        {
            Waiting.NoSleep(aliceMob.forceMove(locate(2, 3, 2)));
            obj_item_wrench wrench = Dm.@new<obj_item_wrench>((turf)locate(2, 3, 2));
            Waiting.NoSleep(aliceMob.put_in_active_hand(wrench));
            wrenchId = wrench.dm_id;
        }
        w.Run(40);
        alice.Session.Keybinding(KeybindingCode.ToggleThrowMode);
        w.Run(5);

        // the crosshair from her eye on the floor of the open space's tile
        (float ox, float oy, int z) = alice.Session.Prediction.RenderPosition();
        double eastE = (ox - 0.5) * 2, northE = (oy - 0.5) * 2, upE = WorldScale.DefaultEyeHeight;
        double dx = (3 - 0.5) * 2 - eastE, dy = (3 - 0.5) * 2 - northE, dz = -upE, length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        ShotAim aim = PlaySession.AimOf(new PickRay(eastE, northE, upE, z, dx / length, dy / length, dz / length, 10));
        Assert.True(alice.Session.Throw(new ClickTarget(TargetKind.Turf, 0, 3, 3, 2, 16, 16), aim)); // throw mode toggled on before: the throw turns it off as tg's

        ReplicaWorld replica = alice.Client.Replica;
        bool sawArc = false;
        double last = double.NaN;
        var drawn = new List<double>();
        for (int i = 0; i < 80; i++)
        {
            w.Run(1);
            if (!replica.TryGet(wrenchId, out ReplicaEntity e))
                continue;
            sawArc |= e.State.Flight.IsMoving;
            if (!alice.Session.Poses.TryGetPose(e, out RenderPose pose))
                continue;
            // the drawn height in levels, its east and north in tiles
            double h = pose.Z + pose.Rise / TileSpace.LevelHeight;
            drawn.Add(h);
            if (!double.IsNaN(last))
                Assert.True(Math.Abs(h - last) < 0.45, $"the drawn height jumps from {last} to {h} at tick {i}");
            last = h;
        }
        output.WriteLine("drawn heights: " + string.Join(" ", drawn.Select(v => v.ToString("0.00"))));
        Assert.True(sawArc, "the client got the server's arc");
        Assert.Contains(drawn, v => v > 2.2); // it left her hand above the upper floor
        Assert.Equal(1, last, 2); // and lies on the lower floor
        using (w.World.Enter())
        {
            w.World.Objects.TryGet(wrenchId, out object found);
            var wrench = (obj_item)found;
            Assert.Equal(1f, Dm.num(wrench.z));
            Assert.Null(wrench.throwing);
            Assert.False(wrench.dm_flight.IsMoving);
        }
    }

    // The owner (2026-11-13): R throws at once where the crosshair points: one Throw action with the camera's aim (protocol 81,
    // GameScene.ThrowAtCrosshair), whatever the throw mode is. Alice on (2, 4, 2) aims at the floor near (4, 4, 2)'s west edge.
    [Fact]
    public void OneKeyThrowsTheHeldItemWhereTheCrosshairMeetsTheFloorAndLeavesThrowModeOff()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 8, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var aliceMob = (mob_living_carbon_human)w.MobOf(alice);
        obj_item_wrench wrench;
        using (w.World.Enter())
        {
            Waiting.NoSleep(aliceMob.forceMove(locate(2, 4, 2)));
            wrench = Dm.@new<obj_item_wrench>((turf)locate(2, 4, 2));
            Waiting.NoSleep(aliceMob.put_in_active_hand(wrench));
        }
        w.Run(40);
        (float ox, float oy, int z) = alice.Session.Prediction.RenderPosition();
        double eastE = (ox - 0.5) * 2, northE = (oy - 0.5) * 2, upE = WorldScale.DefaultEyeHeight;
        double dx = (3.7 - 0.5) * 2 - eastE, dy = (4 - 0.5) * 2 - northE, dz = -upE, length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        ShotAim aim = PlaySession.AimOf(new PickRay(eastE, northE, upE, z, dx / length, dy / length, dz / length, 10));

        Assert.True(alice.Session.Throw(new ClickTarget(TargetKind.Turf, 0, 4, 4, 2, 16, 16), aim));
        w.Run(60);
        using (w.World.Enter())
        {
            Assert.Null(aliceMob.get_active_held_item());
            Assert.Equal(THROW_MODE_DISABLED, aliceMob.throw_mode);
            Assert.Same(locate(4, 4, 2), wrench.loc);
            Assert.Equal(3.7, wrench.dm_flight.X0, 1); // where the crosshair met the floor, not the tile's middle
            Assert.False(wrench.dm_flight.IsMoving);
        }
    }

    // The owner (2026-11-20): on a loaded server R sometimes did not throw (the item flashed back into the hand, or hit what was in reach).
    // An overloaded tick (tick usage at 95 or more) makes tg's client/Click queue the click for SSinput's next run; the throw mode must
    // still be on when it runs there.
    /// <summary>The own body is drawn ahead of where the server has it: what one throws while walking still leaves one's own middle, and flies straight to where one aimed.</summary>
    [Theory]
    [InlineData(MoveKeys.None)]
    [InlineData(MoveKeys.Left)]
    [InlineData(MoveKeys.Right)]
    public void WhatAWalkingPlayerThrowsLeavesTheirDrawnBodyAndFliesStraightToTheAim(MoveKeys keys)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 11, TimeoutSteps = 6000 },
            new ServerConfig { Seed = 11, RoomWidth = 48, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 0.5f }, framesPerTick: 3);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var mob = (mob_living_carbon_human)w.MobOf(alice);
        obj_item_wrench wrench;
        using (w.World.Enter())
        {
            Waiting.NoSleep(mob.forceMove(locate(12, 15, 1)));
            wrench = Dm.@new<obj_item_wrench>((turf)locate(12, 15, 1));
            Waiting.NoSleep(mob.put_in_active_hand(wrench));
        }
        w.Run(20);
        alice.Yaw = -Math.PI / 2; // east
        alice.Keys = keys;
        w.Run(6);

        // aimed at the floor five tiles ahead
        (float ownX, float ownY, int z) = alice.Session.Prediction.RenderPosition();
        double eye = WorldScale.DefaultEyeHeight, length = Math.Sqrt(100 + eye * eye);
        (double X, double Y) to = (ownX + 5, ownY), from = default;
        ShotAim aim = PlaySession.AimOf(new PickRay((ownX - 0.5) * 2, (ownY - 0.5) * 2, eye, z, 10 / length, 0, -eye / length, 20));
        FlightArc flight = default;
        (int held, int flown, double worst) = (0, 0, 0);
        var trace = new System.Text.StringBuilder();
        w.AfterFrame = () =>
        {
            if (!alice.Client.Replica.TryGet(wrench.dm_id, out ReplicaEntity e) || !e.State.Flight.IsMoving || !alice.Session.Poses.TryGetPose(e, out RenderPose pose))
                return;
            if (flight.IsNone)
                flight = e.State.Flight;
            else if (flight != e.State.Flight)
                return; // (it is down)
            bool flies = alice.Session.RenderTick > flight.StartTick;
            if (!flies || flown == 0)
            {
                (float x, float y, _) = alice.Session.Prediction.RenderPosition();
                from = (x, y);
            }
            (double dx, double dy) = (to.X - from.X, to.Y - from.Y);
            double off = flies ? Math.Abs((pose.X - from.X) * dy - (pose.Y - from.Y) * dx) / Math.Sqrt(dx * dx + dy * dy) : Math.Max(Math.Abs(pose.X - from.X), Math.Abs(pose.Y - from.Y));
            (held, flown, worst) = (held + (flies ? 0 : 1), flown + (flies ? 1 : 0), Math.Max(worst, off));
            trace.AppendLine($"{alice.Session.RenderTick - flight.StartTick,6:F2}: {pose.X:F2} {pose.Y:F2} up {pose.Rise:F2}, body {from.X:F2} {from.Y:F2}, off {off:F2}");
        };
        Assert.True(alice.Session.Throw(new ClickTarget(TargetKind.Turf, 0, (int)Math.Round(to.X), (int)Math.Round(to.Y), z, 16, 16), aim));
        w.Run(20);

        output.WriteLine(trace.ToString());
        Assert.True(held >= 1 && flown >= 10, $"{held} frames in the hand, {flown} in flight\n{trace}");
        Assert.True(worst < 0.1, $"{worst:F2} tiles off the way from the body to the aim (the server's flight began at {flight.X0:F2} {flight.Y0:F2})\n{trace}");
        if (keys != MoveKeys.None)
            Assert.True(Math.Abs(flight.Y0 - from.Y) > 0.2, $"the server had the body at {flight.Y0:F2}, the client drew it at {from.Y:F2}");
    }

    [Fact]
    public void AThrowWhoseClickAnOverloadedTickQueuesStillThrows()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 10, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var aliceMob = (mob_living_carbon_human)w.MobOf(alice);
        obj_item_wrench wrench;
        using (w.World.Enter())
        {
            Waiting.NoSleep(aliceMob.forceMove(locate(2, 4, 2)));
            wrench = Dm.@new<obj_item_wrench>((turf)locate(2, 4, 2));
            Waiting.NoSleep(aliceMob.put_in_active_hand(wrench));
        }
        w.Run(40);
        using (w.World.Enter())
        {
            DmWorldState.Current.ChargeTick(w.World, 100);
            float queued = GlobalProcs.SSinput.verb_queue.len;
            ClientSeam.Throw(aliceMob.client, locate(4, 4, 2), ClientSeam.ClickParams(LEFT_CLICK, false, false, false, 16, 16));
            Assert.Equal(queued + 2, GlobalProcs.SSinput.verb_queue.len); // the click, then the mode's restore
            Assert.Same(wrench, aliceMob.get_active_held_item());
            Assert.Equal(THROW_MODE_HOLD, aliceMob.throw_mode);
        }
        w.Run(60);
        using (w.World.Enter())
        {
            Assert.Null(aliceMob.get_active_held_item());
            Assert.Equal(THROW_MODE_DISABLED, aliceMob.throw_mode);
            Assert.IsAssignableFrom<turf>(wrench.loc);
        }
    }

    // Stage 2: Alice herself is thrown into the open space (as a blast or a grab's throw would): her own view rides the server's arc down
    // to the floor below with no jump, her capsule takes no wish in the air, and after the landing her prediction agrees with the server.
    [Fact]
    public void AThrownPlayerSeesHerOwnArcDownThroughTheOpenSpaceAndLandsWithoutACorrection()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 9, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var aliceMob = (mob_living_carbon_human)w.MobOf(alice);
        using (w.World.Enter())
            Waiting.NoSleep(aliceMob.forceMove(locate(2, 3, 2)));
        w.Run(40);
        using (w.World.Enter())
            Waiting.Detach(aliceMob.throw_at(locate(3, 3, 2), 3, 1));
        alice.Keys = MoveKeys.Forward; // held all through: no wish moves a body in the air
        Assert.True(alice.Client.Replica.TryGet(alice.Client.OwnEntity, out ReplicaEntity own));
        double Drawn() => alice.Session.Poses.TryGetPose(own, out RenderPose pose) ? pose.Z + pose.Rise / TileSpace.LevelHeight : double.NaN;
        double last = Drawn();
        bool flew = false;
        for (int i = 0; i < 60; i++)
        {
            w.Run(1);
            flew |= own.State.Flight.IsMoving;
            double h = Drawn();
            Assert.True(Math.Abs(h - last) < 0.45, $"the own drawn height jumps from {last} to {h} at tick {i}");
            last = h;
            if (!own.State.Flight.IsMoving && i > 30)
                alice.Keys = MoveKeys.None;
        }
        Assert.True(flew, "the own body flew the server's arc");
        Assert.Equal(1, last, 2);
        w.Run(20);
        MotionState server = w.ServerState(alice);
        Assert.Equal(1, server.Z);
        Assert.Equal((server.X, server.Y, server.Z), (alice.Session.Prediction.Predicted.X, alice.Session.Prediction.Predicted.Y, alice.Session.Prediction.Predicted.Z));
    }
}
