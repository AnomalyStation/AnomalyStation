using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tests.Tg.M4aHands.P2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Flight;

/// <summary>What is on a table's tile lies on its top, and falls to the floor when the table goes from under it: flipped over, taken apart, broken.</summary>
public class TableTopTests
{
    private const double Top = FlightSeam.TableTopPixels;

    // A table with a rock on it, a hand's breadth beside its middle.
    private static (T2Room R, obj_structure_table Table, obj_item Rock) Room(ulong seed)
    {
        var r = new T2Room(seed);
        var table = r.In(() => Dm.@new<obj_structure_table>(locate(8, 8, 1)));
        obj_item rock = HandsTests.Item(r, 8, 8, "rock");
        r.In(() => (rock.pixel_x, rock.pixel_y) = (8, -4));
        r.Step(2);
        return (r, table, rock);
    }

    // How high a thing is after each tick.
    private static List<double> Lifts(T2Room r, atom_movable thing, int ticks)
    {
        var lifts = new List<double>();
        for (int i = 0; i < ticks; i++)
        {
            r.Step();
            lifts.Add(r.In(() => thing.dm_flight.IsNone ? FlightSeam.LiesAt(r.World, thing).Lift : thing.dm_flight.At(r.World.Tick).Lift));
        }
        return lifts;
    }

    private static string Text(IEnumerable<double> lifts) => string.Join(" ", lifts.Select(l => l.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void WhatLiesOnATableThatIsTakenApartFallsToTheFloorWhereItLay()
    {
        (T2Room r, obj_structure_table table, obj_item rock) = Room(4420);
        Assert.Equal(Top, r.In(() => FlightSeam.LiesAt(r.World, rock).Lift));
        r.In(() => qdel(table));
        List<double> lifts = Lifts(r, rock, 20);
        Assert.True(lifts[0] > Top - 3 && lifts[0] <= Top, Text(lifts)); // from the top on
        Assert.True(lifts[5] > 1, Text(lifts)); // 0.75 m take 0.4 s
        Assert.Equal(0, lifts[^1], 3);
        r.In(() =>
        {
            Assert.Same(locate(8, 8, 1), rock.loc);
            Assert.False(rock.dm_flight.IsMoving);
            Assert.Equal(8.25, rock.dm_flight.X0, 2);
            Assert.Equal(7.875, rock.dm_flight.Y0, 2);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatLiesOnATableThatIsFlippedFliesOffItsTopAndNothingLiesOnItUntilItStandsAgain()
    {
        (T2Room r, obj_structure_table table, obj_item rock) = Room(4421);
        r.In(() => Waiting.NoSleep(table.flip_table(EAST)));
        List<double> lifts = Lifts(r, rock, 30);
        Assert.True(lifts[0] > Top - 3, Text(lifts));
        Assert.Equal(0, lifts[^1], 3);
        r.In(() =>
        {
            Assert.Same(locate(9, 8, 1), rock.loc);
            Assert.Equal(0, FlightSeam.FloorLift((turf)table.loc));
        });

        // what comes down on its tile now lies on the floor
        obj_item stone = HandsTests.Item(r, 8, 8, "stone");
        r.In(() => FlightSeam.LetFall(stone, 14f));
        Assert.Equal(0, Lifts(r, stone, 25)[^1], 3);

        r.In(() => Waiting.NoSleep(table.unflip_table()));
        r.Step(2);
        r.In(() =>
        {
            Assert.Equal(Top, FlightSeam.FloorLift((turf)table.loc));
            Assert.Equal(Top, stone.dm_flight.Lift0); // tg's picture goes up with the table
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatTheWindBlowsOverATableFallsToo()
    {
        (T2Room r, obj_structure_table table, obj_item rock) = Room(4424);
        r.In(() => rock.experience_pressure_difference(200f, WEST));
        Assert.Equal(Top, Lifts(r, rock, 2)[^1]); // it slides along the top
        r.In(() => qdel(table));
        List<double> lifts = Lifts(r, rock, 40);
        Assert.Contains(lifts, l => l > 1 && l < Top - 1);
        Assert.Equal(0, lifts[^1], 3);
        r.AssertNoRuntimes();
    }

    // What a black hole tears out moves from the height it stood at, not from the top of the table on its tile, least of all its own.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATableAndADesksWindoorFlyOffAlongTheFloor(bool windoor)
    {
        var r = new T2Room(4427);
        obj thing = r.In<obj>(() => Dm.@new<obj_structure_table>(locate(8, 8, 1)));
        if (windoor)
            thing = r.In<obj>(() => Dm.@new<obj_machinery_door_window>(locate(8, 8, 1)));
        r.Step(2);
        r.In(() => Waiting.Detach(LocomotionSeam.PullOrStep(thing, (turf)locate(12, 8, 1), 20)));
        Assert.All(Lifts(r, thing, 40), lift => Assert.Equal(0, lift, 3));
        r.In(() => Assert.True(thing.x > 8, "it did not move"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WithoutGravityWhatLayOnATableHangsWhereItsTopWas()
    {
        (T2Room r, obj_structure_table table, obj_item rock) = Room(4422);
        r.In(() =>
        {
            foreach (area place in Dm.each<area>(GLOB.areas))
                place.default_gravity = 0f;
            qdel(table);
        });
        Assert.All(Lifts(r, rock, 20), lift => Assert.Equal(Top, lift, 3));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALooseMachineStandsOnTheTableUntilItIsDraggedOverTheEdgeOrTheTableGoes(bool dragged)
    {
        var r = new T2Room(4423);
        var table = r.In(() => Dm.@new<obj_structure_table>(locate(8, 8, 1)));
        var oven = r.In(() => Dm.@new<obj_machinery_microwave>(locate(8, 8, 1)));
        r.In(() => Waiting.NoSleep(oven.set_anchored(FALSE)));
        mob_living_carbon_human bob = r.Join(9, 8, "Bob", name: "bob");
        r.Step(2);
        MotionState Where() => r.In(() => LocomotionSeam.WhereIs(r.World, oven, (turf)oven.loc));
        const int top = 96; // 0.75 m
        Assert.Equal((8 * 256, 8 * 256, top), (Where().X, Where().Y, Where().Height));
        Assert.False(r.In(() => LocomotionSeam.HasPlace(r.World, oven)));

        if (dragged)
        {
            r.In(() =>
            {
                Waiting.NoSleep(bob.start_pulling(oven));
                Assert.Same(oven, bob.pulling);
            });
            var way = new List<MotionState>();
            for (int i = 0; i < 25; i++)
            {
                r.Go(bob, 127, 0, T2Room.Yaw(EAST));
                way.Add(Where());
            }
            string trace = string.Join("\n", way.Select(s => $"{s.X / 256.0:F2}, {s.Height}"));
            Assert.All(way, s => Assert.True(s.X >= 8.5 * 256 || s.Height == top, trace)); // over the table it stands on it
            Assert.True(way[^1].X > 9 * 256 && way[^1].Height == 0, trace);
            Assert.Contains(way, s => s.Height is > 0 and < top); // it falls, it does not jump
        }
        else
        {
            r.In(() => qdel(table));
            var heights = new List<int>();
            for (int i = 0; i < 20; i++)
            {
                r.Step();
                heights.Add(Where().Height);
            }
            Assert.Contains(heights, h => h is > 0 and < top);
            Assert.Equal(0, heights[^1]);
            Assert.False(r.In(() => LocomotionSeam.HasPlace(r.World, oven))); // at rest in the middle of its tile it needs none
        }
        r.AssertNoRuntimes();
    }
}
