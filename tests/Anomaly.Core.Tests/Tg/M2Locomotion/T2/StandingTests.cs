using System.Numerics;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Shapes;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion.T2;

/// <summary>What a body stands on: on top of whatever tg elevates one on, at the height that thing really has; and what furniture holds up though people walk through it.</summary>
public class StandingTests
{
    private const sbyte Full = MotionInput.MaxMove;

    private static T Place<T>(T2Room r, int x, int y, float dir = 0) where T : atom_movable => r.In(() =>
    {
        var thing = Dm.@new<T>(locate(x, y, 1));
        if (dir != 0)
            Waiting.NoSleep(thing.setDir(dir));
        return thing;
    });

    // What a ray from above meets in the middle of the thing's tile, subunits over the floor.
    private static int TopOf(T2Room r, atom_movable thing) => r.In(() =>
    {
        float top = 0f;
        foreach (ShapePart part in ShapeIndex.Of(r.World).Find(thing).Hit)
            if (part.Hit(new Vector3(thing.x * 2 - 1, 100, 1 - thing.y * 2), -Vector3.UnitY, 100f, out float down, out _))
                top = Math.Max(top, 100f - down);
        return (int)MathF.Round(top * 128);
    });

    private static void Put(T2Room r, mob_living who, int x, int y)
    {
        r.In(() => Waiting.NoSleep(who.forceMove(locate(x, y, 1))));
        r.Step(2);
    }

    public static TheoryData<Type, int> Things => new()
    {
        { typeof(obj_structure_closet_crate), 80 },
        { typeof(obj_structure_table), 96 },
        { typeof(obj_structure_rack), 88 },
        { typeof(obj_structure_barricade_sandbags), 96 },
        { typeof(obj_structure_safe), 167 },
        { typeof(obj_structure_reagent_dispensers_watertank), 175 },
        { typeof(obj_machinery_portable_atmospherics_canister), 218 },
        { typeof(obj_structure_bed), 72 },
        { typeof(obj_machinery_stasis), 72 },
    };

    [Theory]
    [MemberData(nameof(Things))]
    public void Who_is_put_onto_a_thing_stands_on_its_top(Type type, int height)
    {
        var r = new T2Room(3);
        mob_living_carbon_human who = r.Join(5, 8, "alice");
        var thing = r.In(() => (atom_movable)Dm.@new(type, locate(8, 8, 1)));
        r.Step(2);
        Assert.Equal(height, TopOf(r, thing));

        Put(r, who, 8, 8);
        Assert.Equal(height, r.State(who).Height);
        r.In(() => Assert.Equal((0f, 0f), (who.pixel_z, who.pixel_y))); // nothing is drawn higher than it stands
        r.Step(20);
        Assert.Equal(height, r.State(who).Height);

        r.In(() => qdel(thing));
        r.Step(20);
        Assert.Equal(0, r.State(who).Height);
        r.AssertNoRuntimes();
    }

    /// <summary>A shot, a blow or a throw meets a flat picture as large as it is drawn: a palm higher than a room, the Christmas tree at 0.66 of its picture and half a metre lower.</summary>
    [Theory]
    [InlineData(typeof(obj_structure_flora_tree_palm), 3.375f, 1.9375f, 0f)]
    [InlineData(typeof(obj_structure_flora_tree_pine_xmas), 0.66f * 6f, 0.66f * 3.6875f, -0.511f)]
    public void A_flat_picture_is_as_large_as_it_is_drawn(Type type, float height, float width, float foot)
    {
        var r = new T2Room(3);
        var tree = r.In(() => (atom_movable)Dm.@new(type, locate(8, 8, 1)));
        r.Step(2);
        BodyPicture seen = r.In(() => ShapeIndex.Of(r.World).Find(tree).Picture);
        Assert.Equal((height, width, foot), (seen.Height, seen.Width, seen.Foot));
    }

    [Fact]
    public void A_crate_that_opens_lets_down_who_stands_on_it_and_lifts_him_when_it_shuts()
    {
        var r = new T2Room(3);
        mob_living_carbon_human who = r.Join(5, 8, "alice");
        var crate = Place<obj_structure_closet_crate>(r, 8, 8);
        r.Step(2);
        Put(r, who, 8, 8);
        Assert.Equal(80, r.State(who).Height);
        r.In(() => Waiting.NoSleep(crate.open(null, TRUE)));
        r.Step(10);
        Assert.Equal(16, r.State(who).Height); // inside, on its bottom
        r.In(() => Assert.Equal(TRUE, crate.opened));

        r.In(() => Waiting.NoSleep(who.forceMove(locate(5, 8, 1)))); // (a crate does not shut on somebody)
        r.In(() => Waiting.NoSleep(crate.close()));
        r.Step(4);
        Put(r, who, 8, 8);
        Assert.Equal(80, r.State(who).Height);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void One_walks_over_a_bed_and_through_a_chair()
    {
        var r = new T2Room(3);
        mob_living_carbon_human who = r.Join(5, 8, "alice", slowdown: 3f);
        Place<obj_structure_bed>(r, 8, 8);
        Place<obj_structure_chair>(r, 10, 8);
        r.Step(2);
        int highest = 0, last = 0;
        for (int i = 0; i < 60 && r.State(who).TileX < 12; i++)
        {
            r.Go(who, Full, 0, T2Room.Yaw(EAST));
            int now = r.State(who).Height;
            Assert.InRange(now - last, -18, 18);
            (highest, last) = (Math.Max(highest, now), now);
        }
        Assert.Equal((12, 0), (r.State(who).TileX, r.State(who).Height));
        Assert.Equal(72, highest);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(EAST)]
    [InlineData(WEST)]
    [InlineData(NORTH)]
    [InlineData(SOUTH)]
    public void The_small_steps_lead_up_to_the_platform_they_face(float dir)
    {
        var r = new T2Room(3);
        (int dx, int dy) = dir switch { EAST => (1, 0), WEST => (-1, 0), NORTH => (0, 1), _ => (0, -1) };
        mob_living_carbon_human who = r.Join(8 - 3 * dx, 8 - 3 * dy, "alice");
        Place<obj_structure_steps>(r, 8, 8, dir);
        for (int i = 1; i <= 2; i++)
            Place<obj_structure_platform>(r, 8 + i * dx, 8 + i * dy);
        r.Step(2);
        for (int i = 0; i < 40 && r.LocOf(who) != (8 + 2 * dx, 8 + 2 * dy, 1); i++)
            r.Go(who, (sbyte)(Full * dx), (sbyte)(Full * dy), T2Room.Yaw(dir));
        Assert.Equal((8 + 2 * dx, 8 + 2 * dy, 1), r.LocOf(who));
        r.Go(who, 0, 0, T2Room.Yaw(dir), 10);
        Assert.Equal(96, r.State(who).Height);
        r.AssertNoRuntimes();
    }

    // On a platform with a railing on its east edge.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void From_a_table_one_steps_over_a_railing_and_from_the_floor_nobody_does(bool table)
    {
        var r = new T2Room(3);
        mob_living_carbon_human who = r.Join(5, 8, "alice");
        if (table)
            Place<obj_structure_table>(r, 8, 8);
        Place<obj_structure_railing>(r, 8, 8, EAST);
        r.Step(2);
        Put(r, who, 8, 8);
        r.Go(who, Full, 0, T2Room.Yaw(EAST), 20);
        Assert.Equal(table, r.LocOf(who).X > 8);
        r.AssertNoRuntimes();
    }

    // From behind one gets onto its tile, up to the top that stands on its edge there; from the other side no farther than to that top.
    [Fact]
    public void A_flipped_table_is_a_board_that_stands_on_its_edge()
    {
        var r = new T2Room(3);
        mob_living_carbon_human behind = r.Join(5, 8, "alice"), before = r.Join(11, 8, "bob");
        var table = Place<obj_structure_table>(r, 8, 8);
        r.Step(2); // (its first picture)
        r.In(() => Waiting.NoSleep(table.flip_table(EAST)));
        for (int i = 0; i < 60; i++)
        {
            r.Frame(behind, Full, 0, T2Room.Yaw(EAST));
            r.Frame(before, -Full, 0, T2Room.Yaw(WEST));
            r.Step();
        }
        const float body = 0.35f, back = 0.25f, front = 0.375f; // metres; the top's two faces, from the middle of the tile
        Assert.Equal(8 + (back - body) / 2, r.State(behind).X / 256f, 0.01f);
        Assert.Equal((8, 8), (r.LocOf(behind).X, r.LocOf(behind).Y));
        Assert.Equal(8 + (front + body) / 2, r.State(before).X / 256f, 0.01f);
        Assert.Equal((9, 8), (r.LocOf(before).X, r.LocOf(before).Y));
        Assert.Equal((0, 0), (r.State(behind).Height, r.State(before).Height));
        r.AssertNoRuntimes();
    }

    public static TheoryData<Type, bool> Furniture => new()
    {
        { typeof(obj_structure_chair), true },
        { typeof(obj_structure_chair_stool), true },
        { typeof(obj_structure_bed), true },
        { typeof(obj_machinery_sleeper), true },
        { typeof(obj_machinery_conveyor), false },
        { typeof(obj_machinery_mass_driver), false },
        { typeof(obj_structure_steps), false },
    };

    [Theory]
    [MemberData(nameof(Furniture))]
    public void A_crate_and_another_chair_stop_at_furniture_and_people_and_loose_things_do_not(Type type, bool stops)
    {
        var r = new T2Room(3);
        var thing = r.In(() => (atom_movable)Dm.@new(type, locate(8, 8, 1)));
        if (thing is obj_machinery_sleeper)
            r.In(() => Waiting.NoSleep(((obj_machinery_sleeper)thing).open_machine()));
        r.Step(4);
        r.In(() => Assert.Equal(FALSE, thing.density));
        foreach (Type mover in new[] { typeof(obj_structure_closet_crate), typeof(obj_structure_closet), typeof(obj_structure_chair), typeof(obj_machinery_vending), typeof(obj_vehicle_ridden_wheelchair) })
            r.In(() =>
            {
                var pushed = (atom_movable)Dm.@new(mover, locate(7, 8, 1));
                pushed.anchored = FALSE;
                bool went = Dm.truthy(Waiting.NoSleep(pushed.Move(locate(8, 8, 1), EAST)));
                Assert.True(went != stops && pushed.x == (stops ? 7f : 8f), $"{mover.Name}: {(went ? "went" : "stopped")}, at {pushed.x}");
                qdel(pushed);
            });
        r.In(() =>
        {
            foreach (atom_movable free in new atom_movable[] { Dm.@new<obj_item_wrench>(locate(7, 8, 1)), Dm.@new<mob_living_carbon_human>(locate(7, 8, 1)) })
            {
                Assert.True(Dm.truthy(Waiting.NoSleep(free.Move(locate(8, 8, 1), EAST))), free.name + " does not get there");
                qdel(free);
            }
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_shares_a_tile_with_a_chair_may_leave_it()
    {
        var r = new T2Room(3);
        Place<obj_structure_chair>(r, 8, 8);
        var crate = Place<obj_structure_closet_crate>(r, 8, 8);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(crate.Move(locate(9, 8, 1), EAST)))));
        r.AssertNoRuntimes();
    }
}
