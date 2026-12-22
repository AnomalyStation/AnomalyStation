using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The clown car through the real server on MetaStation with headless clients: a clown climbs into the car and holds the forward key;
/// the car drives (a bike horn is its key) with a second crewman kidnapped inside, who cannot steer it, until a crash dumps them both.
/// </summary>
public class ClownCarGameplayTests
{
    private const int Second = 20;

    [MetaServerFact]
    public void A_clown_drives_the_clown_car_with_a_kidnapped_passenger_inside()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 96, TimeoutSteps = 20000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var aliceMob = (mob_living_carbon_human)w.MobOf(alice);
        var bobMob = (mob_living_carbon_human)w.MobOf(bob);
        w.Run(4 * Second);
        int bootRuntimes = w.World.RuntimeErrorCount;

        obj_vehicle_sealed_car_clowncar car;
        float startX, startY;
        using (w.World.Enter())
        {
            if (aliceMob.mind == null)
                Waiting.NoSleep(aliceMob.mind_initialize());
            aliceMob.mind.assigned_role = Dm.@new<datum_job_clown>();
            // the car goes on Alice's own tile: she is on open floor
            car = Dm.@new<obj_vehicle_sealed_car_clowncar>(get_turf(aliceMob));
            car.inserted_key = Dm.@new<obj_item_bikehorn>(car);
            (startX, startY) = (Dm.num(car.x), Dm.num(car.y));
            Waiting.NoSleep(car.mob_enter(aliceMob));
            Waiting.NoSleep(car.mob_enter(bobMob));
            Assert.True(car.is_driver(aliceMob));
            Assert.False(car.is_driver(bobMob));
            Assert.True(Dm.truthy(Dm.bitand(car.occupants[bobMob], VEHICLE_CONTROL_KIDNAPPED)));
        }

        // Forward at yaw 90 drives the car south along the room; a short push moves it one tile with both inside.
        w.Run(Second);
        alice.Yaw = 90;
        alice.Keys = MoveKeys.Forward;
        w.Run(2);
        alice.Keys = MoveKeys.None;
        w.Run(Second);
        using (w.World.Enter())
        {
            Assert.True(Dm.num(car.y) < startY, $"the car stayed at {startX},{startY}");
            Assert.True(car.is_driver(aliceMob));
            Assert.Same(car, aliceMob.loc);
            Assert.Same(car, bobMob.loc);
        }

        // The wall ends the ride: tg's clown car crashes and dumps everyone.
        alice.Keys = MoveKeys.Forward;
        w.Run(3 * Second);
        alice.Keys = MoveKeys.None;
        w.Run(Second);
        using (w.World.Enter())
        {
            Assert.IsAssignableFrom<turf>(aliceMob.loc);
            Assert.IsAssignableFrom<turf>(bobMob.loc);
        }

        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
