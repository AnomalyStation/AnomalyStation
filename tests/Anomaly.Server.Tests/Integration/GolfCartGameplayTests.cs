using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What the golf cart's body (DV1747) reads of a real cart, through the real server into the client's replica: the load on its bed as an overlay of
/// the cart, the open hood, the hotrod's icon, the bed one tile behind the cart, and its riders on the tiles of the half they ride.
/// </summary>
public class GolfCartGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    [Fact]
    public void The_client_finds_the_load_the_hood_and_the_riders_of_a_cart_in_every_direction()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 17470, TimeoutSteps = 4000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(p);
        w.World.RuntimeErrorSink = e => output.WriteLine("RUNTIME: " + e);
        w.Run(10);
        T In<T>(Func<T> f)
        {
            using (w.World.Enter())
                return f();
        }

        obj_vehicle_ridden_golfcart cart = In(() => Dm.@new<obj_vehicle_ridden_golfcart>(get_turf(me)));
        obj_golfcart_rear bed = In(() => cart.child);
        obj_structure_closet_crate crate = In(() => Dm.@new<obj_structure_closet_crate>(get_turf(me)));
        ReplicaWorld replica = p.Session.Replica;
        var tables = new ReplicaTables(replica);
        w.Run(Second); // the new cart, its bed and the crate reach the client

        AppearanceEntry Look(out EntityState front)
        {
            front = replica.Entities.Single(e => e.Id == cart.dm_id).State;
            Assert.True(replica.TryGetAppearance(front.Appearance, out AppearanceEntry look));
            return look;
        }

        void Face(float dir)
        {
            In(() =>
            {
                Waiting.NoSleep(cart.setDir(dir));
                cart.update_appearance();
                return Waiting.NoSleep(bed.move_from_parent(get_step(cart, Dm.turn(dir, 180)))); // as the cart's own Move takes the bed and its riders along
            });
            w.Run(Second);
        }

        Assert.True(GolfCart.Load(tables, Look(out _)).IsNone);
        Assert.False(GolfCart.HoodOpen(tables, Look(out _)));
        In(() => { Waiting.NoSleep(bed.load(crate)); return 0; });
        foreach (float dir in new[] { NORTH, EAST, SOUTH, WEST })
        {
            Face(dir);
            AppearanceEntry look = Look(out EntityState front);
            EntityState behind = replica.Entities.Single(e => e.Id == bed.dm_id).State;
            (int aheadX, int aheadY) = GolfCart.Ahead(front.Dir);
            Assert.Equal((byte)dir, front.Dir);
            Assert.Equal((front.X - aheadX, front.Y - aheadY, front.Z), (behind.X, behind.Y, behind.Z));
            Assert.True(replica.TryGetAppearance(GolfCart.Load(tables, look), out AppearanceEntry load), $"no load found facing {dir}");
            Assert.Equal((In(() => Dm.str(crate.icon)), In(() => Dm.str(crate.icon_state))), (replica.ResolveResource(load.Icon), replica.ResolveString(load.IconState)));
        }

        In(() => { cart.toggle_hood(); return 0; });
        w.Run(Second);
        Assert.True(GolfCart.HoodOpen(tables, Look(out _)));
        Assert.False(GolfCart.Load(tables, Look(out _)).IsNone);
        In(() => { cart.toggle_hood(); Waiting.NoSleep(bed.unload()); return 0; });
        w.Run(Second);
        Assert.False(GolfCart.HoodOpen(tables, Look(out _)));
        Assert.True(GolfCart.Load(tables, Look(out _)).IsNone);

        // a passenger stands on the bed's tile, on the left of its middle line whichever way it faces; a driver sits on the cart's
        // (Alice stood where the cart was made, and its body has pushed her out: back to the bed first)
        In(() => { Waiting.NoSleep(me.forceMove(get_turf(bed))); return 0; });
        Assert.True(In(() => Dm.truthy(Waiting.NoSleep(bed.buckle_mob(me, force: TRUE)))));
        foreach (float dir in new[] { NORTH, EAST, SOUTH, WEST })
        {
            Face(dir);
            EntityState rider = replica.Entities.Single(e => e.Id == me.dm_id).State, behind = replica.Entities.Single(e => e.Id == bed.dm_id).State;
            Assert.True(PostureBits.IsBuckled(rider.Posture));
            Assert.Equal((behind.X, behind.Y, behind.Z), (rider.X, rider.Y, rider.Z));
            Assert.True(replica.TryGetAppearance(rider.Appearance, out AppearanceEntry body));
            Assert.Equal(-1, GolfCart.PassengerSide((byte)dir, body.PixelX));
        }
        In(() => { Waiting.NoSleep(bed.unbuckle_mob(me, force: TRUE)); return 0; });
        Assert.True(In(() => Dm.truthy(Waiting.NoSleep(cart.buckle_mob(me, force: TRUE)))));
        w.Run(Second);
        EntityState driver = replica.Entities.Single(e => e.Id == me.dm_id).State;
        Look(out EntityState under);
        Assert.True(PostureBits.IsBuckled(driver.Posture));
        Assert.Equal((under.X, under.Y, under.Z), (driver.X, driver.Y, driver.Z));

        // the hotrod's pictures are another icon with the same states
        In(() => { cart.set_engine_state(2); return 0; }); // ENGINE_WELDED
        w.Run(Second);
        Assert.Equal("icons/obj/toys/golfcart_hotrod_split.dmi", replica.ResolveResource(Look(out _).Icon));
    }
}
