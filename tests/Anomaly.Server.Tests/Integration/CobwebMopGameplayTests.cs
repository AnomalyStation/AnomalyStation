using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Interaction;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tg.Builtins;

namespace Anomaly.Server.Tests.Integration;

public sealed class CobwebMopGameplayTests
{
    private const int Second = 20;

    private static obj_item_mop WetMop(atom loc)
    {
        var mop = Dm.@new<obj_item_mop>(loc);
        Waiting.NoSleep(((datum_reagents)mop.reagents).add_reagent(typeof(datum_reagent_water), 10));
        return mop;
    }

    [Fact]
    public void A_mop_cleans_the_raised_web_selected_through_the_open_deck()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 9301, TimeoutSteps = 2000 },
            MapJoinTests.MapConfig("multiz", MultiZGameplayTests.Fixture()), strict: false);
        RealHeadlessWorld.Player player = w.Join("Cleaner");
        var me = (mob_living_carbon_human)w.MobOf(player);
        obj_effect_decal_cleanable_cobweb web;
        using (w.World.Enter())
        {
            Waiting.NoSleep(me.forceMove(locate(2, 3, 1)));
            Waiting.NoSleep(me.drop_all_held_items());
            Waiting.NoSleep(me.put_in_active_hand(WetMop(me.loc)));
            me.set_combat_mode(Dm.FALSE);
            web = Dm.@new<obj_effect_decal_cleanable_cobweb>(locate(3, 3, 1));
        }
        w.Run(2 * Second);

        ReplicaWorld replica = player.Session.Replica;
        Assert.True(replica.IsLinkedBelow(2));
        Assert.Equal(TurfKind.Void, TurfStyle.Classify(replica.TurfTypeAt(3, 3, 2)));
        Assert.True(replica.TryGet(web.dm_id, out ReplicaEntity entity));
        EntityState state = entity.State;
        Assert.True(replica.TryGetAppearance(state.Appearance, out AppearanceEntry appearance));
        var planEntity = new PlanEntity(entity.Id, entity.TypePath, state.X, state.Y, state.Z, state.Dir, state.Appearance,
            appearance.PixelX, appearance.PixelY, state.Light, replica.ResolveString(appearance.IconState), appearance.Plane, appearance.Layer);
        var probe = new PlanProbe { IsWall = (_, _, _) => false, OverOpenSpace = (x, y, z) => z == 2 && TurfStyle.Classify(replica.TurfTypeAt(x, y, z)) == TurfKind.Void };
        Assert.True(ChunkPlanner.TryPlace(planEntity, probe, out Placed placed));
        Assert.Equal(TileSpace.LevelHeight, placed.Height);

        // Run the engine-free pick against the open deck with the picture placed by the same code the renderer uses.
        var world = new PickFixture { Levels = 2 };
        world.NoCeiling.Add((3, 3, 1));
        world.Open.Add((3, 3, 2));
        PickShape shape = LiftedPickTests.WebPicture(placed);
        world.AddStatic(shape);
        PickRay ray = PickFixture.RayTo(2, 3, shape.East, shape.North, TileSpace.LevelHeight + 0.5, eye: WorldScale.DefaultEyeHeight);
        // The client picks so while the hand holds anything but a gun, the mop here (GameScene.HoldsACeilingTool).
        PickHit hit = new WorldPicker(world) { PickEmptyCeilings = true, EmptyCeilingsYield = true }.Pick(ray, exclude: player.Client.OwnEntity);
        Assert.Equal((TargetKind.Entity, web.dm_id, 2), (hit.Kind, hit.Id, hit.Z));
        PickHit reachHit = LiftedPick.ForReach(hit, replica);
        float hand = player.Session.Replica.Own.HandReach;
        Assert.True(WorldPicker.InReach(hand, 3, 5, WorldScale.DefaultEyeHeight, 1, reachHit, shape));
        Assert.False(WorldPicker.InReach(hand, 1, 5, WorldScale.DefaultEyeHeight, 1, reachHit, shape));

        Assert.True(player.Session.Click(ClickTarget.Of(hit), ClickButton.Left, ClickModifiers.None));
        w.Run(5 * Second);
        using (w.World.Enter())
            Assert.True(QDELETED(web), "the mop scrubbed the web on the reachable lower turf");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_wet_mop_cannot_clean_the_selected_web_outside_reach()
    {
        var bench = FloorPuddleGameplayTests.Bench.Start(9302, pen: false);
        using var w = bench.World;
        obj_effect_decal_cleanable_cobweb web;
        using (w.World.Enter())
        {
            web = Dm.@new<obj_effect_decal_cleanable_cobweb>(bench.Floor);
            Waiting.NoSleep(bench.Me.forceMove(locate(14, 10, 1)));
            bench.Me.set_combat_mode(Dm.FALSE);
        }
        bench.Hold(WetMop);
        w.Run(Second);
        Assert.True(bench.Player.Session.Replica.TryGet(web.dm_id, out _));
        Assert.True(bench.Player.Session.Click(new ClickTarget(TargetKind.Entity, web.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(5 * Second);
        using (w.World.Enter())
            Assert.False(QDELETED(web), "the web should remain outside the mop's reach");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
