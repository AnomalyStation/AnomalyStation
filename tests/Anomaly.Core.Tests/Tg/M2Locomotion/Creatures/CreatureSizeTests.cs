using System.Numerics;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Anomaly.Shapes;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Tg.M2Locomotion.Creatures.CreatureBodyTests;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion.Creatures;

/// <summary>DV2031: a body is as large as it is drawn. Whatever makes the picture larger, smaller or flat makes the body so, and where the ceiling is too low both are smaller.</summary>
public class CreatureSizeTests
{
    private const int Low = MotionMath.SubunitsPerTile - MotionStep.HeadGap;

    // Half its width and its height by nature, metres.
    private static (double Wide, double Tall) SizeOf(AudioRoom r, atom_movable who)
        => r.In(() => (LocomotionSeam.WidthOf(r.World, who) * 2.0, LocomotionSeam.BodyTall(r.World, who.dm_id) / 128.0));

    // The middle of a room of one level is at (6, 8), that of a hall of two levels at (18, 8).
    private static AudioRoom House()
    {
        var r = new AudioRoom(24, 16, levels: 2);
        r.In(() =>
        {
            TgToyRoom.LinkLevels(2);
            LocomotionSeam.Install(r.World);
            for (int x = 12; x <= 24; x++)
                for (int y = 1; y <= 16; y++)
                    Waiting.NoSleep(((turf)locate(x, y, 2)).ChangeTurf(typeof(turf_open_openspace)));
        });
        r.Step(2);
        return r;
    }

    private static void Put(AudioRoom r, atom_movable who, int x)
    {
        r.In(() => Waiting.NoSleep(who.forceMove(locate(x, 8, 1))));
        r.Step(3);
    }

    [Fact]
    public void AMimicIsAsLargeAsTheCrateItPlays()
    {
        AudioRoom r = House();
        var crate = r.In(() => Dm.@new<obj_structure_closet_crate>(locate(4, 4, 1)));
        var mimic = Make<mob_living_basic_mimic_crate>(r, 6, 8, 1);
        r.Step(3);
        (Vector3 low, Vector3 high) = r.In(() => ShapePart.BoundsOf(ShapeIndex.Of(r.World).Find(crate).Hit));
        (double wide, double tall) = SizeOf(r, mimic);
        Assert.Equal(high.Y, tall, 0.01);
        Assert.Equal(Math.Sqrt((high.X - low.X) * (high.Z - low.Z)) / 2, wide, 0.01);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhateverChangesThePictureChangesTheBody(bool person)
    {
        AudioRoom r = Room();
        mob_living who = person ? r.Dummy(12, 5) : Make<mob_living_basic_cow>(r, 12, 5);
        r.Step();
        (double Wide, double Tall) nature = SizeOf(r, who);
        void Is(double across, double up)
        {
            (double wide, double tall) = SizeOf(r, who);
            Assert.Equal(nature.Wide * across, wide, 0.01);
            Assert.Equal(nature.Tall * up, tall, 0.01);
        }
        foreach (float times in new[] { 1.25f, 2f, 0.5f })
        {
            r.In(() => Waiting.NoSleep(who.update_transform(times)));
            Is(times, times);
            r.In(() => Waiting.NoSleep(who.update_transform(1 / times)));
            Is(1, 1);
        }
        r.In(() => Waiting.NoSleep(who.AddComponent(typeof(datum_component_shrink), -1f))); // the shrink ray
        Is(0.5, 0.5);
        r.In(() => qdel((datum)who.GetComponent(typeof(datum_component_shrink))));
        Is(1, 1);
        r.In(() => Waiting.NoSleep(who.AddElement(typeof(datum_element_squish), 1 * SECONDS))); // a vending machine fell on it
        Is(1.4, 5 / 7.0);
        r.Step(40);
        Is(1, 1);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnotherPictureIsAnotherBody()
    {
        AudioRoom r = Room();
        var slime = Make<mob_living_basic_slime>(r, 12, 5);
        void Grow(string stage) => r.In(() =>
        {
            slime.set_life_stage(stage);
            Waiting.NoSleep(slime.regenerate_icons());
        });
        Grow(SLIME_LIFE_STAGE_BABY);
        (double Wide, double Tall) small = SizeOf(r, slime);
        Grow(SLIME_LIFE_STAGE_ADULT);
        (double Wide, double Tall) grown = SizeOf(r, slime);
        Assert.True(grown.Wide > small.Wide * 1.1 && grown.Tall > small.Tall * 1.1, $"{small} grew to {grown}");
        Grow(SLIME_LIFE_STAGE_BABY);
        Assert.Equal(small, SizeOf(r, slime));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void InALowRoomAHighBodyIsSmallerWithItsPictureAndItsHitShape()
    {
        AudioRoom r = House();
        mob_living queen = Make<mob_living_carbon_alien_adult_royal_queen>(r, 18, 8);
        mob_living_carbon_human man = r.Dummy(18, 4);
        r.Step();
        (int Tall, float Wide, float Drawn, float Scale) Look(atom_movable who) => r.In(() =>
        {
            CapsuleObstacle here = LocomotionSeam.BodyAt(r.World, who, out _, out _);
            return (here.Tall, here.Radius, Bodies.PictureOf(who, MotionDir.South)?.Height ?? 0f, ShotGeometry.ScaleOf(who, out _));
        });
        var hall = Look(queen);
        Assert.Equal((384, 3.0), (hall.Tall, Math.Round(hall.Drawn, 2)));
        var above = r.In(() => Dm.@new<obj_structure_lattice_catwalk>(locate(18, 8, 2)));
        Assert.Equal(Low, Look(queen).Tall); // a catwalk over the hall is as low as a floor
        r.In(() => qdel(above));
        Assert.Equal(hall, Look(queen));
        var person = Look(man);
        Put(r, queen, 6);
        Put(r, man, 5);
        var tunnel = Look(queen);
        const float share = Low / 384f;
        Assert.Equal(Low, tunnel.Tall);
        Assert.Equal(hall.Wide * share, tunnel.Wide, 1f / MotionMath.SubunitsPerTile);
        Assert.Equal(hall.Drawn * share, tunnel.Drawn, 3);
        Assert.Equal(hall.Scale * share, tunnel.Scale, 4);
        Assert.Equal(person, Look(man)); // one who fits in stays as they are
        Assert.Equal(384, r.In(() => LocomotionSeam.BodyTall(r.World, queen.dm_id))); // by nature she is as high as ever

        // on her side she takes as much less room, there and in the hall
        r.In(() => Waiting.NoSleep(queen.set_resting(TRUE, TRUE, TRUE)));
        r.Step(5);
        (float Length, float Width, float Height) low = r.In(() => Bodies.LyingSize(r.World, queen));
        Put(r, queen, 18);
        (float Length, float Width, float Height) wide = r.In(() => Bodies.LyingSize(r.World, queen));
        Assert.Equal((1.4, 0.5, 1.0), (Math.Round(wide.Length, 3), Math.Round(wide.Width, 3), Math.Round(wide.Height, 3)));
        Assert.Equal((wide.Length * share, wide.Width * share, wide.Height * share), low, new Close());

        // one who goes through walls goes through ceilings too
        r.In(() =>
        {
            Waiting.NoSleep(queen.set_resting(FALSE, TRUE, TRUE));
            DevCommands.NoClip(queen);
        });
        Put(r, queen, 6);
        Assert.Equal(384, Look(queen).Tall);
        r.AssertNoRuntimes();
    }

    private sealed class Close : IEqualityComparer<(float, float, float)>
    {
        public bool Equals((float, float, float) a, (float, float, float) b)
            => Math.Abs(a.Item1 - b.Item1) < 1e-3 && Math.Abs(a.Item2 - b.Item2) < 1e-3 && Math.Abs(a.Item3 - b.Item3) < 1e-3;

        public int GetHashCode((float, float, float) of) => 0;
    }

    [Fact]
    public void InALowRoomALargeOneFindsAWayThroughGapsThatAreTooNarrowForItElsewhere()
    {
        AudioRoom r = House();
        int Edge(atom_movable thing, bool north) => r.In(() => ShapeIndex.Of(r.World).Find(thing).Walk).Select(box => north ? -box.Z0 : -box.Z1).Aggregate(north ? Math.Max : Math.Min);
        foreach (int wall in new[] { 6, 18 }) // in the low room and in the hall: a wall with two canisters in it, somewhat over a metre from each other
        {
            var canisters = r.In(() => Enumerable.Range(1, 16).Select(y =>
            {
                if (y is not (8 or 9))
                {
                    Waiting.NoSleep(((turf)locate(wall, y, 1)).ChangeTurf(typeof(turf_closed_wall)));
                    return null;
                }
                var canister = Dm.@new<obj_machinery_portable_atmospherics_canister>(locate(wall, y, 1));
                canister.anchored = TRUE;
                return canister;
            }).OfType<atom_movable>().ToList());
            r.Step(5);
            Assert.InRange((Edge(canisters[1], north: false) - Edge(canisters[0], north: true)) / 128.0, 1.12, 1.7);

            mob_living queen = Make<mob_living_carbon_alien_adult_royal_queen>(r, wall - 3, 8);
            mob_living_carbon_human man = r.Dummy(wall + 3, 8);
            r.In(() => GLOB.move_manager.jps_move(queen, man, 4f, minimum_distance: 1f));
            r.Step(300);
            MotionState at = StateOf(r, queen);
            if (wall == 18)
                Assert.True(at.TileX < wall, $"she came to {at.X / 256.0:0.00}, {at.Y / 256.0:0.00}");
            else
                Assert.InRange(Apart(r, queen, man) * 128, 70 + 45, 70 + 45 + 50); // and as near to him as she is narrow there
            r.In(() => { qdel(queen); qdel(man); });
        }
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(typeof(obj_machinery_door_airlock))]
    [InlineData(typeof(obj_machinery_door_firedoor))]
    [InlineData(typeof(obj_machinery_door_window))]
    public void TheWidestBodiesGetThroughADoorOfOneTile(Type kind)
    {
        AudioRoom r = House();
        Func<int, mob_living>[] widest =
        [
            x => Make<mob_living_simple_animal_hostile_megafauna_dragon>(r, x, 8), x => Make<mob_living_basic_raptor_red>(r, x, 8), x => Make<mob_living_basic_clown_mutant_glutton>(r, x, 8),
        ];
        foreach (int wall in new[] { 6, 18 }) // in the low room and in the hall
        {
            r.In(() =>
            {
                for (int y = 1; y <= 16; y++)
                    if (y != 8)
                        Waiting.NoSleep(((turf)locate(wall, y, 1)).ChangeTurf(typeof(turf_closed_wall)));
                Waiting.Detach(((obj_machinery_door)Dm.@new(kind, locate(wall, 8, 1))).open(BYPASS_DOOR_CHECKS));
            });
            r.Step(40);
            foreach (Func<int, mob_living> make in widest)
            {
                mob_living who = make(wall - 3);
                r.In(() =>
                {
                    (who as mob_living_simple_animal)?.toggle_ai(AI_OFF); // the test tells it where to go
                    GLOB.move_manager.move_to(who, locate(wall + 3, 8, 1), 0f, 4f);
                });
                for (int i = 0; i < 200 && StateOf(r, who).TileX < wall + 2; i++)
                    r.Step();
                MotionState at = StateOf(r, who);
                Assert.True(at.TileX >= wall + 2, $"{who.type} came to {at.X / 256.0:0.00}, {at.Y / 256.0:0.00}, the door is at {wall}, 8");
                r.In(() => qdel(who));
            }
        }
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnExosuitIsAsHighAsItsPictureAndAGrownOneFitsIntoALowRoom()
    {
        AudioRoom r = House();
        mob_living_carbon_human bob = r.Join(18, 9, "Bob");
        var mech = r.In(() => Dm.@new<obj_vehicle_sealed_mecha_ripley_mk2>(locate(18, 8, 1)));
        r.Step(20);
        Assert.True(r.In(() => truthy(Waiting.NoSleep(mech.mob_enter(bob)))));
        r.Step(2);
        int nature = r.In(() => LocomotionSeam.BodyTall(r.World, mech.dm_id));
        Assert.InRange(nature, 1.4 * 128, 2.0 * 128);
        int There() => r.In(() => LocomotionSeam.BodyAt(r.World, mech, out _, out _).Tall);
        Put(r, mech, 6);
        Assert.Equal(nature, There());
        r.In(() => mech.transform = Dm.matrix(mech.transform).Scale(2f, 2f));
        r.Step();
        Assert.Equal(2.0 * nature, r.In(() => LocomotionSeam.BodyTall(r.World, mech.dm_id)), 20.0); // (from the lowest drawn row on, as every body that something grew)
        Assert.Equal(Low, There());
        Put(r, mech, 18);
        Assert.True(There() > MotionMath.SubunitsPerTile, "it is large in the hall");
        r.AssertNoRuntimes();
    }
}
