using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion;

// DV2053-DV2055: a breach empties a room in seconds, its wind goes straight to the hole and carries out who and what is in the room.
public class DecompressionTests
{
    private const int West = 3, East = 9, South = 3, North = 9, Middle = 6;

    // A room of 7 x 7 tiles with a hull round it, in space.
    private static T2Room Hull(int levels = 1)
    {
        var r = new T2Room(5521, levels);
        r.In(() =>
        {
            for (int z = 1; z <= levels; z++)
                for (int x = 1; x <= T2Room.Size; x++)
                    for (int y = 1; y <= T2Room.Size; y++)
                    {
                        bool inside = x >= West && x <= East && y >= South && y <= North, hull = x >= West - 1 && x <= East + 1 && y >= South - 1 && y <= North + 1;
                        if (!inside)
                            Waiting.NoSleep(locate(x, y, z).ChangeTurf(hull ? typeof(turf_closed_wall) : typeof(turf_open_space)));
                        else if (z > 1)
                        {
                            Waiting.NoSleep(locate(x, y, z).ChangeTurf(typeof(turf_open_openspace)));
                            ((turf_open)locate(x, y, z)).air.copy_from(((turf_open)locate(x, y, 1)).air);
                        }
                    }
        });
        r.Step(30);
        return r;
    }

    // Takes a tile of the hull away.
    private static void Breach(T2Room r, int x = East + 1, int y = Middle, int z = 1) => r.In(() =>
    {
        Waiting.NoSleep(locate(x, y, z).ChangeTurf(z == 1 ? typeof(turf_open_floor_plating_airless) : typeof(turf_open_openspace_airless)));
    });

    private static float Pressure(T2Room r, int z = 1) => r.In(() =>
    {
        float sum = 0;
        for (int x = West; x <= East; x++)
            for (int y = South; y <= North; y++)
                sum += Dm.num(((turf_open)locate(x, y, z)).air.return_pressure());
        return sum / 49;
    });

    // Where a thing is, in tiles, and its level (0 when it is gone).
    private static (double X, double Y, int Z, double Up) At(T2Room r, atom_movable a) => r.In(() =>
    {
        if (QDELETED(a) || a.loc is not turf on)
            return (0, 0, 0, 0d);
        if (LocomotionSeam.TryGetState(r.World, a.dm_id, out MotionState s, out _))
            return (s.X / 256.0, s.Y / 256.0, s.Z, s.Height / 256.0);
        FlightArc arc = a.dm_flight;
        if (arc.IsNone)
            return ((double)on.x, (double)on.y, (int)on.z, 0d);
        (double x, double y, double up) = arc.At(r.World.Tick);
        return (x, y, (int)on.z, up / 32);
    });

    private static bool IsOut(T2Room r, atom_movable a) => At(r, a) is var at && (at.Z == 0 || at.X > East + 1.5);

    private static void Feel(T2Room r, AirFeel feel) => r.In(() => Decompression.Of(r.World).Set(feel));

    private sealed class Winds : IAirflowSink
    {
        public Dictionary<(int X, int Y, int Z), AirWind> Now = new();
        private Dictionary<(int X, int Y, int Z), AirWind> _next = new();
        public void Flow(turf_open turf, AirWind wind) => _next[((int)turf.x, (int)turf.y, (int)turf.z)] = wind;
        public void Vent(turf_open turf, float kpa) { }
        public void CycleEnd() => (Now, _next) = (_next, new());
    }

    [Theory]
    [InlineData(10)]
    [InlineData(4)]
    public void ARoomIsNearlyEmptyInTheTimeThatIsSet(int seconds)
    {
        T2Room r = Hull();
        Feel(r, AirFeel.Default with { Seconds = seconds });
        Breach(r);
        r.Step(seconds * 5);
        Assert.InRange(Pressure(r), 25f, 65f); // a quarter of the time: it goes evenly, not at once
        r.Step(seconds * 15);
        Assert.InRange(Pressure(r), 2f, 10f);
        // what is left is the same mix, and as cold as air that thins out gets
        r.In(() =>
        {
            for (int x = West; x <= East; x++)
            {
                datum_gas_mixture air = ((turf_open)locate(x, Middle, 1)).air;
                Assert.InRange(Dm.num(air.temperature), 90, 170);
                Assert.True(Dm.num(air.total_moles()) > 0);
            }
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AtTgsOwnPaceNothingRushes()
    {
        T2Room r = Hull();
        Feel(r, AirFeel.Default with { Seconds = 0 });
        Breach(r);
        r.Step(200);
        Assert.True(Pressure(r) > 20f, $"{Pressure(r)} kPa are left after ten seconds");
        Assert.Equal(0, r.In(() => Decompression.Of(r.World).Count));
    }

    [Fact]
    public void TheWindOfEveryTileLeadsToTheHoleAndOutOfIt()
    {
        T2Room r = Hull();
        var winds = new Winds();
        AirflowSeam.Install(r.World, winds);
        Breach(r);
        for (int i = 0; i < 40 && !winds.Now.ContainsKey((West, North, 1)); i++)
            r.Step(1);
        for (int x = West; x <= East; x++)
            for (int y = South; y <= North; y++)
            {
                AirWind wind = winds.Now[(x, y, 1)];
                double east = East + 1 - x, north = Middle - y;
                double along = (wind.X * east + wind.Y * north) / wind.Strength / Math.Sqrt(east * east + north * north);
                Assert.True(along > 0.8, $"at {x}, {y} the air goes {wind.X:F1}, {wind.Y:F1}");
            }
        Assert.True(winds.Now[(East, Middle, 1)].Strength > 4 * winds.Now[(West, Middle, 1)].Strength);
        Assert.True(winds.Now[(East + 2, Middle, 1)] is { X: > 20, Rush: true }); // a jet goes on into space
    }

    [Fact]
    public void PeopleAndThingsNearTheHoleFlyOutAndWhoHoldsOnStays()
    {
        T2Room r = Hull();
        mob_living_carbon_human near = r.Join(8, 6, "near"), side = r.Join(7, 9, "side"), runs = r.Join(6, 4, "runs"), boots = r.Join(8, 8, "boots");
        obj crate = null, farCrate = null;
        obj_item wrench = null, farWrench = null;
        r.In(() =>
        {
            ADD_TRAIT(boots, TRAIT_NEGATES_GRAVITY, "test");
            crate = Dm.@new<obj_structure_closet_crate>(locate(7, 5, 1));
            farCrate = Dm.@new<obj_structure_closet_crate>(locate(4, 6, 1));
            wrench = Dm.@new<obj_item_wrench>(locate(8, 7, 1));
            farWrench = Dm.@new<obj_item_wrench>(locate(5, 5, 1));
        });
        r.Step(10);
        Breach(r);
        bool fell = false;
        for (int i = 0; i < 40; i++)
        {
            r.Go(runs, -127, 0, 0);
            fell |= r.In(() => near.body_position == LYING_DOWN);
        }
        Assert.True(fell, "who is swept off the feet falls");
        Assert.True(IsOut(r, near), $"who stood 4 m from the hole is at {At(r, near)}");
        Assert.True(IsOut(r, crate), $"the crate 6 m from the hole is at {At(r, crate)}");
        Assert.True(IsOut(r, wrench), $"the wrench is at {At(r, wrench)}");
        for (int i = 0; i < 160; i++)
            r.Go(runs, -127, 0, 0);
        Assert.True(IsOut(r, farWrench), $"the wrench 10 m from the hole is at {At(r, farWrench)}");
        Assert.True(At(r, runs).X < 5, $"who runs away is at {At(r, runs)}");
        Assert.InRange(At(r, boots).X, 7.4, 8.6);
        Assert.True(IsOut(r, farCrate) || At(r, farCrate).X > East, $"the crate 12 m from the hole is at {At(r, farCrate)}");
        r.AssertNoRuntimes();
    }

    // tg's thresholds ended the pull two tiles from the hole after half of the time, while the air still went out
    [Fact]
    public void TheWindPullsForAsLongAsItBlows()
    {
        T2Room r = Hull();
        mob_living_carbon_human stands = r.Join(8, 6, "stands"), walks = r.Join(6, 9, "walks");
        obj crate = null;
        obj_item wrench = null;
        r.In(() =>
        {
            ADD_TRAIT(stands, TRAIT_NEGATES_GRAVITY, "test"); // (they hold on until the air is thin)
            ADD_TRAIT(walks, TRAIT_NEGATES_GRAVITY, "test");
        });
        Breach(r);
        r.Step(160);
        Assert.InRange(Pressure(r), 6f, 12f);
        r.In(() =>
        {
            crate = Dm.@new<obj_structure_closet_crate>(locate(7, 5, 1));
            wrench = Dm.@new<obj_item_wrench>(locate(7, 7, 1));
            REMOVE_TRAIT(stands, TRAIT_NEGATES_GRAVITY, "test");
            REMOVE_TRAIT(walks, TRAIT_NEGATES_GRAVITY, "test");
        });
        var last = new[] { At(r, stands).X, At(r, crate).X, At(r, wrench).X };
        for (int second = 1; second <= 3; second++)
        {
            for (int i = 0; i < 20; i++)
                r.Go(walks, 0, 127, 0); // against the wall
            var now = new[] { At(r, stands).X, At(r, crate).X, At(r, wrench).X };
            for (int k = 0; k < now.Length; k++)
                Assert.True(now[k] > last[k] + 0.08 || now[k] == 0 || now[k] > East, $"thing {k} went from {last[k]:F2} to {now[k]:F2} in second {second}");
            last = now;
        }
        Assert.True(At(r, walks).X > 6.1, $"who walks is at {At(r, walks)}");
        r.AssertNoRuntimes();
    }

    // A new window is loose until it is screwed down, and a vent goes on blowing air into the room meanwhile
    [Fact]
    public void AWindowStaysInTheHoleThatItIsToClose()
    {
        T2Room r = Hull();
        obj_structure_window window = null;
        obj canister = null;
        var winds = new Winds();
        AirflowSeam.Install(r.World, winds);
        int windy = 0;
        void Vents(int seconds)
        {
            for (int pass = 0; pass < seconds * 2; pass++)
            {
                r.In(() => Waiting.NoSleep(((turf_open)locate(East, Middle, 1)).assume_air((datum_gas_mixture)SSair.parse_gas_string("o2=2;n2=8;TEMP=293.15"))));
                r.Step(10);
                windy += winds.Now.TryGetValue((East + 1, Middle, 1), out AirWind wind) && wind is { X: > 1, Rush: true } ? 1 : 0;
            }
        }
        Breach(r);
        r.Step(200); // (the first rush takes everything along)
        r.In(() =>
        {
            window = Dm.@new<obj_structure_window_fulltile_unanchored>(locate(East + 1, Middle, 1));
            canister = Dm.@new<obj_machinery_portable_atmospherics_canister>(locate(East, Middle + 1, 1));
        });
        Vents(10);
        Assert.True(windy > 15, $"the air went out past the window in {windy} of 20 passes");
        Assert.Equal((East + 1.0, (double)Middle), (At(r, window).X, At(r, window).Y));
        Assert.Equal((double)East, At(r, canister).X);
        r.In(() => Waiting.NoSleep(window.set_anchored(TRUE)));
        r.Step(20);
        float thin = Pressure(r);
        Vents(5);
        Assert.True(Pressure(r) > thin + 1, $"the closed room went from {thin} to {Pressure(r)} kPa");
        r.AssertNoRuntimes();
    }

    // Air that came to the hole from the side pressed what it carried past the hole, into the corner beside it, and held it there
    [Fact]
    public void WhatIsBesideTheHoleDoesNotGetStuckInTheCorner()
    {
        T2Room r = Hull();
        r.In(() =>
        {
            // the way to the hole leads along the hull from the south; north of the hole is a nook
            foreach ((int x, int y) in new[] { (East - 1, Middle), (East - 1, Middle + 1), (East, Middle + 2) })
                Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_closed_wall)));
        });
        mob_living_carbon_human comes = r.Join(East, Middle - 2, "comes"), nook = r.Join(East, Middle + 1, "nook");
        obj crate = null;
        obj_item wrench = null, inNook = null;
        r.In(() =>
        {
            crate = Dm.@new<obj_structure_closet_crate>(locate(East, Middle - 3, 1));
            wrench = Dm.@new<obj_item_wrench>(locate(East - 1, Middle - 2, 1));
            inNook = Dm.@new<obj_item_wrench>(locate(East, Middle + 1, 1));
        });
        r.Step(20);
        Breach(r);
        r.Step(60);
        Assert.True(IsOut(r, comes), $"who was dragged along the hull is at {At(r, comes)}");
        Assert.True(IsOut(r, nook), $"who stood in the nook is at {At(r, nook)}");
        Assert.True(IsOut(r, crate), $"the crate is at {At(r, crate)}");
        Assert.True(IsOut(r, wrench), $"the wrench is at {At(r, wrench)}");
        Assert.True(IsOut(r, inNook), $"the wrench of the nook is at {At(r, inNook)}");
        r.AssertNoRuntimes();
    }

    // A room two levels high has doorways of one. What hung higher than that was pressed against the wall over the doorway for as long as the air went out.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(8, 0)]
    [InlineData(16, 0)]
    [InlineData(28, 0)]
    [InlineData(8, 0.3)]
    [InlineData(8, 1)]
    public void WhatHangsHigherThanTheDoorwayGoesOutUnderItsTop(float pixels, double aside)
    {
        T2Room r = Hull(2);
        obj locker = null, crate = null;
        mob_living_carbon_human person = r.Join(6, Middle - 2, "person");
        r.In(() =>
        {
            foreach (area place in Dm.each<area>(GLOB.areas))
                place.default_gravity = 0f;
            locker = Dm.@new<obj_structure_closet>(locate(8, Middle, 1));
            crate = Dm.@new<obj_structure_closet_crate>(locate(6, Middle, 1));
        });
        r.Step(10);
        r.In(() => Waiting.NoSleep(LocomotionSeam.Land(locker, 8, Middle + aside, pixels, 0, 0, null, null)));
        r.In(() => Waiting.NoSleep(LocomotionSeam.Land(crate, 6, Middle + aside, pixels, 0, 0, null, null)));
        r.Step(5);
        string way = $"{At(r, locker)} {At(r, crate)}";
        Assert.Equal(pixels / 32, At(r, locker).Up, 2);
        if (pixels > 0) // (the person floats up too)
            r.In(() => Waiting.NoSleep(person.newtonian_move(0f, drift_force: 1f, dm_rise: 1f)));
        r.Step(6);
        way += $" {At(r, person)}";
        Breach(r);
        for (int i = 0; i < 20; i++)
        {
            r.Step(10);
            way += $"\n{At(r, locker)} {At(r, crate)} {At(r, person)}";
        }
        Assert.True(IsOut(r, locker), $"the locker is at {At(r, locker)}\n{way}");
        Assert.True(IsOut(r, crate), $"the crate is at {At(r, crate)}\n{way}");
        Assert.True(IsOut(r, person), $"the person is at {At(r, person)}\n{way}");
        r.AssertNoRuntimes();
    }

    // What lay on a table was pressed onto it again as soon as it rose, hundreds of times a tick, and never left it
    [Fact]
    public void WhatLiesOnATableFliesOutTooAndIsLookedAtNowAndThen()
    {
        T2Room r = Hull();
        var things = new List<obj_item>();
        r.In(() =>
        {
            for (int y = Middle - 1; y <= Middle + 1; y++)
            {
                Dm.@new<obj_structure_table>(locate(East - 1, y, 1));
                for (int i = 0; i < 5; i++) // (each of five flies at another height)
                    things.Add(Dm.@new<obj_item_wrench>(locate(East - 1, y, 1)));
            }
        });
        r.Step(20);
        Breach(r);
        long before = r.In(() => UpdateBudget.Of(r.World).Done(UpdateBudget.Work.ItemInWind));
        const int ticks = 100;
        r.Step(ticks);
        long looks = r.In(() => UpdateBudget.Of(r.World).Done(UpdateBudget.Work.ItemInWind)) - before;
        foreach (obj_item thing in things)
            Assert.True(IsOut(r, thing), $"one is at {At(r, thing)}");
        Assert.InRange(looks, 1, things.Count * ticks);
        r.AssertNoRuntimes();
    }

    // Air that rushed down through the hole under a table pressed on what lies on it, which landed and took off again without an end
    [Fact]
    public void WhatLiesOnATableOverAHoleIsLookedAtNowAndThen()
    {
        T2Room r = Hull(2);
        var things = new List<obj_item>();
        r.In(() =>
        {
            foreach (int z in new[] { 1, 2 }) // (with weight the table would fall)
                if (locate(East, Middle, z).loc is area around)
                    around.area_flags = Dm.bitor(around.area_flags, NO_GRAVITY);
            for (int y = Middle - 1; y <= Middle + 1; y++)
                for (int x = East - 1; x <= East; x++)
                {
                    Dm.@new<obj_structure_table>(locate(x, y, 2));
                    for (int i = 0; i < 5; i++)
                        things.Add(Dm.@new<obj_item_wrench>(locate(x, y, 2)));
                }
        });
        r.Step(5);
        Assert.All(things, thing => Assert.Equal(2, At(r, thing).Z));
        Breach(r);
        long Looks() => r.In(() => UpdateBudget.Of(r.World).Done(UpdateBudget.Work.ItemInWind));
        long most = 0, first = Looks();
        for (int i = 0; i < 100; i++)
        {
            long before = Looks();
            r.Step();
            most = Math.Max(most, Looks() - before);
        }
        Assert.True(Looks() > first, "no wind came to them");
        Assert.InRange(most, 1, things.Count * 2);
        r.AssertNoRuntimes();
    }

    // What nothing can happen to in a tick is passed over: that must not show in anything, also where a wall, a table and a hole come and go under what flies
    [Fact]
    public void LookingOnlyWhenSomethingCanHappenChangesNothing()
    {
        (List<string> Ways, ulong Hash, long Looks) Run(bool always)
        {
            T2Room r = Hull(2);
            var things = new List<obj_item>();
            r.In(() =>
            {
                FlightSeam.Of(r.World).LooksAlways = always;
                for (int x = West; x <= East; x++)
                    for (int y = South; y <= North; y++)
                    {
                        things.Add(Dm.@new<obj_item_wrench>(locate(x, y, 1)));
                        if (x % 3 == 0)
                            things.Add(Dm.@new<obj_item_wrench>(locate(x, y, 2))); // (falls from above)
                    }
                Dm.@new<obj_structure_table>(locate(5, 5, 1));
            });
            var ways = new List<string>();
            void Go(int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    r.Step();
                    ways.Add(string.Join("; ", things.Select(thing => At(r, thing))));
                }
            }
            Go(12);
            Breach(r);
            Go(12);
            r.In(() =>
            {
                Waiting.NoSleep(locate(7, 7, 1).ChangeTurf(typeof(turf_closed_wall)));
                Waiting.NoSleep(locate(8, 5, 1).ChangeTurf(typeof(turf_open_space)));
                Dm.@new<obj_structure_table>(locate(8, 6, 1));
            });
            Go(75);
            r.AssertNoRuntimes();
            return (ways, r.World.ComputeStateHash(), r.In(() => UpdateBudget.Of(r.World).Done(UpdateBudget.Work.Flying)));
        }
        (List<string> all, ulong hash, long every) = Run(true);
        (List<string> some, ulong same, long few) = Run(false);
        Assert.Equal(all, some);
        Assert.Equal(hash, same);
        Assert.True(few < every * 0.7, $"{few} looks instead of {every}");
    }

    // With hardly any looks allowed things turn to the wind late, but what happens to them is never late: no wall is flown through, and all get out
    [Fact]
    public void WithTooManyInTheWindNothingGoesThroughAWallAndTheRoundIsTheSameEachTime()
    {
        (int Out, ulong Hash) Run(int looks)
        {
            T2Room r = Hull();
            var things = new List<obj>();
            r.In(() =>
            {
                UpdateBudget.Of(r.World).Settings = (looks, looks, 20);
                for (int y = South; y <= North; y++)
                    for (int x = West; x <= East; x++)
                        things.Add((x + y) % 4 == 0 ? Dm.@new<obj_structure_closet_crate>(locate(x, y, 1)) : Dm.@new<obj_item_wrench>(locate(x, y, 1)));
            });
            r.Step(5);
            Breach(r);
            bool waited = false;
            for (int i = 0; i < 160; i++)
            {
                r.Step();
                waited |= r.In(() => UpdateBudget.Of(r.World) is { Items.IsOver: true, Things.IsOver: true });
                foreach (obj thing in things)
                {
                    (double x, double y, int z, _) = At(r, thing);
                    bool inside = Math.Abs(x - Math.Round(x)) < 0.4 && Math.Abs(y - Math.Round(y)) < 0.4; // (a diagonal step may graze a corner)
                    Assert.False(z != 0 && inside && r.In(() => locate((int)Math.Round(x), (int)Math.Round(y), z) is turf_closed), $"one is in the wall at {x}, {y}");
                }
            }
            Assert.Equal(looks == 1, waited);
            r.AssertNoRuntimes();
            return (things.Count(thing => IsOut(r, thing)), r.World.ComputeStateHash());
        }
        (int Out, ulong Hash) late = Run(1);
        Assert.Equal(late, Run(1));
        Assert.InRange(late.Out, Run(UpdateBudget.MostLooks).Out * 0.8, 49);
    }

    [Fact]
    public void WhatWaitsInTheWindFeelsAPullAtOnce()
    {
        T2Room r = Hull();
        var things = new List<obj_item>();
        r.In(() =>
        {
            UpdateBudget.Of(r.World).Settings = (1, 1, 0);
            for (int y = South; y <= North; y++)
                for (int x = West; x <= East; x++)
                    things.Add(Dm.@new<obj_item_wrench>(locate(x, y, 1)));
        });
        Breach(r);
        for (int i = 0; i < 60 && !r.In(() => UpdateBudget.Of(r.World).Items.IsOver); i++)
            r.Step();
        r.Step();
        long Looks() => r.In(() => UpdateBudget.Of(r.World) is var work ? work.Done(UpdateBudget.Work.ItemInWind) + work.Done(UpdateBudget.Work.Sliding) : 0);
        long before = Looks();
        r.Step();
        long usual = Looks() - before;
        int pulled = 0;
        r.In(() =>
        {
            foreach (obj_item thing in things)
                if (!QDELETED(thing) && thing.loc is turf)
                {
                    LocomotionSeam.Pull(thing, locate(West, Middle, 1), 1);
                    pulled++;
                }
        });
        before = Looks();
        r.Step();
        Assert.True(pulled > 10, $"only {pulled} are left");
        Assert.True(usual < pulled / 2, $"{usual} of {pulled} looked though they had to wait");
        Assert.True(Looks() - before >= pulled, $"{Looks() - before} of {pulled} looked");
    }

    // With a hole on two sides of its tile it took the one for the other, and was looked at without an end
    [Fact]
    public void WhatSlidesToACornerOverAHoleFallsAndIsLookedAtNowAndThen()
    {
        T2Room r = Hull(2);
        obj_item wrench = null;
        r.In(() =>
        {
            Waiting.NoSleep(locate(7, 5, 2).ChangeTurf(typeof(turf_open_floor_iron)));
            wrench = Dm.@new<obj_item_wrench>(locate(7, 5, 2));
        });
        r.Step(5);
        long Looks() => r.In(() => UpdateBudget.Of(r.World).Done(UpdateBudget.Work.Sliding));
        long most = 0;
        for (int i = 0; i < 80; i++)
        {
            long before = Looks();
            r.In(() => LocomotionSeam.Pull(wrench, locate(4, 7, 2), 10));
            r.Step();
            most = Math.Max(most, Looks() - before);
        }
        Assert.Equal(1f, r.In(() => wrench.z));
        Assert.InRange(most, 1, 8);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APushOfNoneMovesNothing()
    {
        T2Room r = Hull();
        Feel(r, new AirFeel(10, 0, 0, 0, 0));
        mob_living_carbon_human near = r.Join(8, 6, "near");
        obj crate = null, wrench = null;
        r.In(() =>
        {
            crate = Dm.@new<obj_structure_closet_crate>(locate(9, 5, 1));
            wrench = Dm.@new<obj_item_wrench>(locate(9, 7, 1));
        });
        Breach(r);
        r.Step(100);
        Assert.Equal(8, At(r, near).X, 1);
        Assert.Equal(9, At(r, crate).X, 1);
        Assert.Equal(9, At(r, wrench).X, 1);
    }

    [Fact]
    public void ThroughAHoleHighUpThingsFlyOutAndAPersonStaysOnTheFloor()
    {
        T2Room r = Hull(2);
        mob_living_carbon_human near = r.Join(8, 6, "near");
        obj_item wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(8, 7, 1)));
        r.Step(10);
        Breach(r, z: 2);
        double top = 0;
        for (int i = 0; i < 100; i++)
        {
            r.Step(1);
            top = Math.Max(top, At(r, near) is var at ? at.Z - 1 + at.Up : 0);
        }
        Assert.True(IsOut(r, wrench), $"the wrench is at {At(r, wrench)}");
        Assert.True(top < 0.5, $"the person got {top:F2} levels high");
        Assert.InRange(At(r, near).X, 8, East + 0.6);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OutOfAHoleInTheRoofTheWindGoesOnUpward()
    {
        T2Room r = Hull(4);
        r.In(() =>
        {
            for (int x = West; x <= East; x++)
                for (int y = South; y <= North; y++)
                    for (int z = 3; z <= 4; z++) // two levels of room, a roof, and space over it
                        Waiting.NoSleep(locate(x, y, z).ChangeTurf(z == 3 ? typeof(turf_open_floor_plating_airless) : typeof(turf_open_space_openspace)));
        });
        r.Step(30);
        obj_item wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(8, Middle, 1)));
        var winds = new Winds();
        AirflowSeam.Install(r.World, winds);
        r.In(() => Waiting.NoSleep(locate(8, Middle, 3).ChangeTurf(typeof(turf_open_space_openspace))));
        for (int i = 0; i < 40 && !winds.Now.ContainsKey((West, North, 1)); i++)
            r.Step(1);
        Assert.True(winds.Now[(8, Middle, 2)].Z > 20, $"under the hole the air goes {winds.Now[(8, Middle, 2)]}");
        Assert.True(winds.Now[(8, Middle, 3)].Z > 20, $"in the hole the air goes {winds.Now[(8, Middle, 3)]}");
        Assert.True(winds.Now[(8, Middle, 4)].Z > 10, $"over the hole the air goes {winds.Now[(8, Middle, 4)]}");
        r.Step(60);
        Assert.True(At(r, wrench) is var at && (at.Z == 0 || at.Z == 4), $"the wrench is at {At(r, wrench)}");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWallInBetweenEndsItForTheTilesBehindIt()
    {
        T2Room r = Hull();
        Breach(r);
        r.Step(30);
        r.In(() =>
        {
            for (int y = South; y <= North; y++)
                Waiting.NoSleep(locate(Middle, y, 1).ChangeTurf(typeof(turf_closed_wall)));
        });
        float behind = r.In(() => Dm.num(((turf_open)locate(West, Middle, 1)).air.return_pressure()));
        r.Step(200);
        Assert.True(behind > 20);
        Assert.Equal(behind, r.In(() => Dm.num(((turf_open)locate(West, Middle, 1)).air.return_pressure())), 8f);
        Assert.True(r.In(() => Dm.num(((turf_open)locate(East, Middle, 1)).air.return_pressure())) < 5);
    }

    [Fact]
    public void AHoleInTheFloorDrawsTheAirToo()
    {
        T2Room r = Hull();
        r.In(() => Waiting.NoSleep(locate(Middle, Middle, 1).ChangeTurf(typeof(turf_open_space))));
        r.Step(200);
        Assert.InRange(Pressure(r), 0f, 10f);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WithoutABreachNothingIsDoneAndABreachIsTheSameEachTime()
    {
        T2Room calm = Hull();
        calm.Step(100);
        Assert.Equal(0, calm.In(() => Decompression.Of(calm.World).Count));

        ulong Hash()
        {
            T2Room r = Hull();
            r.In(() => Dm.@new<obj_item_wrench>(locate(7, 7, 1)));
            r.Join(8, 5, "one");
            Breach(r);
            r.Step(60);
            return r.In(() => r.World.ComputeStateHash());
        }
        Assert.Equal(Hash(), Hash());
    }
}
