using System.IO;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>The view through a worn helmet: the table of the looks, how a visor goes on and off, and the compass's ball.</summary>
public class VisorLooksTests
{
    private const string Space = "/obj/item/clothing/head/helmet/space";
    private static readonly VisorLook Sliding = new("a.png", VisorMove.SlideDown, VisorMove.SlideUp, 0.5f, true, 1.5f);
    private static readonly VisorLook Fading = new("b.png", VisorMove.Fade, VisorMove.None, 0.5f, false);

    private static string Assets()
    {
        string dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir) ?? throw new InvalidOperationException("no AnomalyStation.sln above the tests");
        return Path.Combine(dir, "godot", "assets");
    }

    [Fact]
    public void The_shipped_table_reads_without_errors_and_its_pictures_exist()
    {
        var errors = new List<string>();
        VisorLooks looks = VisorLooks.Parse(File.ReadAllText(Path.Combine(Assets(), "visor_looks.json")), errors);
        Assert.Empty(errors);
        Assert.NotEmpty(looks.Pictures);
        Assert.All(looks.Pictures, p => Assert.True(File.Exists(Path.Combine(Assets(), "ui", "visors", p)), p));

        Assert.True(looks.Find(Space).Compass);
        Assert.NotNull(looks.Find(Space + "/plasmaman/security"));
        Assert.NotNull(looks.Find("/obj/item/clothing/head/mod/engineering"));
        Assert.Null(looks.Find(Space + "/santahat/beardless")); // a hat that is a space helmet to the rules only
        Assert.Null(looks.Find("/obj/item/clothing/head/helmet/sec"));
        Assert.Equal("welding.png", looks.Find("/obj/item/clothing/head/utility/hardhat/welding/orange").Picture);
        Assert.Null(looks.Find("/obj/item/clothing/head/utility/hardhat/welding/atmos")); // covers the eyes with its visor up too
        Assert.Null(looks.Find(null));
    }

    [Fact]
    public void What_is_wrong_in_the_table_is_told_and_the_rest_is_kept()
    {
        var errors = new List<string>();
        VisorLooks looks = VisorLooks.Parse("""{ "looks": { "a": { "picture": "a.png", "on": "spin", "seconds": 1 } }, "items": { "/x": "a", "/y": "b" } }""", errors);
        Assert.Equal(2, errors.Count);
        Assert.Equal(new VisorLook("a.png", VisorMove.None, VisorMove.None, 1f, false), looks.Find("/x"));
        Assert.Null(looks.Find("/y"));

        errors.Clear();
        Assert.Null(VisorLooks.Parse("{ broken", errors).Find("/x"));
        Assert.Single(errors);
    }

    [Fact]
    public void A_helmet_slides_down_from_above_and_back_up()
    {
        var view = new VisorView();
        var worn = new VisorLook[] { null, null, Sliding };
        view.Step(worn, 0.05f);
        float first = view.Slots[2].Offset;
        Assert.InRange(first, -1.25f, -1f); // the picture is half again as large as the view
        view.Step(worn, 0.2f);
        Assert.Equal(-0.3125f, view.Slots[2].Offset, 3); // three quarters of the way in half the time
        view.Step(worn, 1f);
        Assert.Equal((0f, 1f), (view.Slots[2].Offset, view.Slots[2].Shown));
        view.Step(worn, 1f);
        Assert.Equal((1f, 1f, 1f, 1f), view.Compass);

        view.Step(new VisorLook[3], 0.25f);
        Assert.Equal(-0.3125f, view.Slots[2].Offset, 3); // up again, not on through the floor
        view.Step(new VisorLook[3], 0.25f);
        Assert.Null(view.Slots[2].Look);
        Assert.Equal(0f, view.Compass.A);
    }

    [Fact]
    public void The_compass_flickers_on_once_the_helmet_is_in_place_and_goes_out_as_it_leaves()
    {
        var view = new VisorView();
        var worn = new VisorLook[] { null, null, Sliding };
        view.Step(worn, 0.4f);
        Assert.Equal(0f, view.Compass.A); // still coming down
        int dimmed = 0;
        float last = 0f;
        for (int i = 0; i < 60; i++)
        {
            view.Step(worn, 1f / 60f);
            if (view.Compass.A < last)
                dimmed++;
            last = view.Compass.A;
        }
        Assert.Equal((2, 1f), (dimmed, last));
        view.Step(new VisorLook[3], 1f / 60f);
        Assert.Equal(0f, view.Compass.A);

        view.Step(worn, 0f, atOnce: true); // a new body: no show
        Assert.Equal(1f, view.Compass.A);
    }

    [Fact]
    public void One_visor_goes_off_before_the_next_comes_on_and_a_new_body_has_its_own_at_once()
    {
        var view = new VisorView();
        view.Step(new[] { null, null, Sliding }, 0f, atOnce: true);
        Assert.Equal(1f, view.Slots[2].Shown);

        var next = new[] { null, null, Fading };
        view.Step(next, 0.25f);
        Assert.Same(Sliding, view.Slots[2].Look);
        view.Step(next, 0.25f);
        view.Step(next, 0.25f);
        Assert.Same(Fading, view.Slots[2].Look);
        Assert.Equal((0f, 0.75f), (view.Slots[2].Offset, view.Slots[2].Alpha));
    }

    [Fact]
    public void A_mask_is_not_seen_under_a_helmet_that_is_in_place()
    {
        var view = new VisorView();
        view.Step(new[] { null, Fading, null }, 1f);
        Assert.Equal(1, view.Outermost);
        var both = new[] { null, Fading, Sliding };
        view.Step(both, 0.25f);
        Assert.Equal(1, view.Outermost); // the helmet is still coming down over the mask
        view.Step(both, 0.25f);
        Assert.Equal(2, view.Outermost);
        view.Step(new[] { null, Fading, null }, 0.1f);
        Assert.Equal(1, view.Outermost); // and the mask is there again as it rises
    }

    [Fact]
    public void The_held_things_rise_with_a_visor_that_has_a_lower_edge()
    {
        VisorLook welding = VisorLooks.Parse(File.ReadAllText(Path.Combine(Assets(), "visor_looks.json")), new()).Find("/obj/item/clothing/mask/gas/welding");
        Assert.True(welding.Hands > 0f);
        var view = new VisorView();
        view.Step(new[] { null, welding, null }, welding.Seconds / 2f);
        Assert.InRange(view.Hands, 0.001f, welding.Hands - 0.001f);
        view.Step(new[] { null, welding, null }, welding.Seconds);
        Assert.Equal(welding.Hands, view.Hands);
        view.Step(new[] { null, welding, Sliding }, Sliding.Seconds); // hidden under the helmet, its edge is not there
        Assert.Equal(0f, view.Hands);
    }

    [Fact]
    public void A_visor_lags_behind_a_turn_and_comes_back()
    {
        var sway = new VisorSway();
        float yaw = 3.1f;
        for (int i = 0; i < 60; i++)
            sway.Update(yaw -= 0.02f, 0f, 1f / 60f); // turning right
        Assert.InRange(sway.X, -VisorSway.Furthest, -0.005f);
        Assert.Equal(0f, sway.Y);
        for (int i = 0; i < 60; i++)
            sway.Update(yaw, 0f, 1f / 60f);
        Assert.Equal(0f, sway.X, 3);

        sway.Update(yaw + MathF.Tau, 0f, 1f / 60f); // a full turn of the number is no turn of the head
        Assert.Equal(0f, sway.X, 3);
    }

    [Theory]
    [InlineData(0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f)] // looking north: north in the middle
    [InlineData(1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f)] // east at the right rim
    [InlineData(-1f, 0f, 0f, 90f, 0f, 0f, 0f, 1f)] // turned left by a quarter: west in the middle
    [InlineData(0f, 1f, 0f, 90f, 0f, 1f, 0f, 0f)] // and north at the right
    [InlineData(0f, 0f, 1f, 0f, 90f, 0f, 0f, 1f)] // looking straight up
    [InlineData(0f, 1f, 0f, 0f, 90f, 0f, -1f, 0f)] // north is then at the bottom
    public void The_ball_turns_with_the_view(float east, float north, float up, float yaw, float pitch, float right, float above, float ahead)
    {
        NavCompass.Spot at = NavCompass.Project(east, north, up, yaw * MathF.PI / 180f, pitch * MathF.PI / 180f);
        Assert.Equal((right, above, ahead), (MathF.Round(at.Right, 4) + 0f, MathF.Round(at.Up, 4) + 0f, MathF.Round(at.Ahead, 4) + 0f));
    }

    private static NavCompass.View Looking(float bearing, float pitch) => NavCompass.View.Of(-bearing * MathF.PI / 180f, pitch * MathF.PI / 180f);

    private static (float, float, float) Rounded((float A, float B, float C) at) => (MathF.Round(at.A, 3) + 0f, MathF.Round(at.B, 3) + 0f, MathF.Round(at.C, 3) + 0f);

    private static (float, float, float) Rounded(NavCompass.Spot at) => Rounded((at.Right, at.Up, at.Ahead));

    /// <summary>A flight of five metres a second, seen by one who looks somewhere.</summary>
    private static NavCompass Flying(float bearing, float pitch, NavCompass.View view)
    {
        System.Numerics.Vector3 way = Looking(bearing, pitch).Ahead * 5f;
        var compass = new NavCompass();
        compass.Take(way.X, way.Y, way.Z);
        compass.Look(view);
        return compass;
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(202f, 0f)]
    [InlineData(202f, 35f)]
    [InlineData(-70f, -80f)]
    public void The_middle_of_the_ball_is_where_one_looks(float bearing, float pitch)
    {
        NavCompass.View view = Looking(bearing, pitch);
        Assert.Equal((0f, 0f, 1f), Rounded(NavCompass.Project(view.Ahead.X, view.Ahead.Y, view.Ahead.Z, view)));
        NavCompass compass = Flying(bearing, pitch, view);
        Assert.Equal((0f, 0f, 1f), Rounded(compass.Flight.Value)); // so who flies there has the ring in the middle
        Assert.Equal((true, false, false), (compass.OnCourse, compass.AgainstCourse, compass.Backwards));
        compass.Look(Looking(bearing + 180f, -pitch));
        Assert.Equal((false, true, true), (compass.OnCourse, compass.AgainstCourse, compass.Backwards)); // turned about, one looks straight against the flight
    }

    [Theory]
    [InlineData(90f, 0f, 1f, 0f, 0f, false)] // to the right: at the right rim, and that is not backwards
    [InlineData(-90f, 0f, -1f, 0f, 0f, false)]
    [InlineData(0f, 90f, 0f, 1f, 0f, false)] // straight up: at the top
    [InlineData(30f, 0f, 0.5f, 0f, 0.866f, false)]
    [InlineData(-150f, 0f, -0.5f, 0f, -0.866f, true)]
    [InlineData(172f, 0f, 0.139f, 0f, -0.99f, true)] // nearly against it, but not quite
    public void The_flight_stands_on_the_ball_where_it_leads(float right, float pitch, float atRight, float atUp, float ahead, bool backwards)
    {
        NavCompass compass = Flying(202f + right, pitch, Looking(202f, 0f));
        Assert.Equal((atRight, atUp, ahead), Rounded(compass.Flight.Value));
        Assert.Equal((false, false, backwards), (compass.OnCourse, compass.AgainstCourse, compass.Backwards));
    }

    [Fact]
    public void Who_stands_still_flies_nowhere()
    {
        NavCompass.View view = Looking(0f, 0f);
        NavCompass compass = Flying(0f, 0f, view);
        compass.Take(0f, NavCompass.StillBelow * 0.9f, 0f);
        compass.Look(view);
        Assert.Equal((false, false, false, false), (compass.Flight.HasValue, compass.OnCourse, compass.AgainstCourse, compass.Backwards));
    }

    [Fact]
    public void The_marks_do_not_flicker_at_their_bounds()
    {
        NavCompass compass = Flying(7f, 0f, Looking(0f, 0f));
        bool OnCourseAt(float bearing) { compass.Look(Looking(bearing, 0f)); return compass.OnCourse; }
        bool AgainstCourseAt(float bearing) { compass.Look(Looking(bearing, 0f)); return compass.AgainstCourse; }
        bool BackwardsAt(float bearing) { compass.Look(Looking(bearing, 0f)); return compass.Backwards; }

        Assert.False(compass.OnCourse);
        Assert.True(OnCourseAt(2f)); // within 5 degrees of the flight
        Assert.True(OnCourseAt(-1f)); // 8 degrees: once on course it stays so
        Assert.False(OnCourseAt(-3f));
        Assert.False(OnCourseAt(-1f)); // and does not come back at the same place

        Assert.False(BackwardsAt(7f - 99f)); // a little behind the side
        Assert.True(BackwardsAt(7f - 103f));
        Assert.True(BackwardsAt(7f - 99f));
        Assert.False(BackwardsAt(7f - 92f));

        Assert.False(AgainstCourseAt(179f)); // against the flight the same: 8 degrees, 5, 8 and 10
        Assert.True(AgainstCourseAt(182f));
        Assert.True(AgainstCourseAt(179f));
        Assert.False(AgainstCourseAt(177f));
    }

    [Fact]
    public void The_ball_rolls_with_a_ship()
    {
        NavCompass.View level = Looking(75f, 0f), side = level with { Right = -level.Up, Up = level.Right }; // leaned to the right by a quarter
        Assert.Equal((-1f, 0f, 0f), Rounded(NavCompass.Project(0f, 0f, 1f, side))); // up is then at the left
        NavCompass compass = Flying(75f, 90f, side);
        Assert.Equal((-1f, 0f, 0f), Rounded(compass.Flight.Value));
        Assert.True(Flying(75f, 0f, side).OnCourse); // and where it looks is in the middle as before
    }

    [Theory]
    [InlineData(0.6f, 0f, -0.8f, 1f, 0f, 1f)] // behind at the right: turn to the right
    [InlineData(0f, -0.6f, -0.8f, 0f, -1f, 1f)]
    [InlineData(0.05f, 0f, -0.9987f, 1f, 0f, 0f)] // nearly straight behind: no way is shorter
    [InlineData(0f, 0f, -1f, 0f, 0f, 0f)]
    public void What_lies_behind_has_its_place_at_the_rim(float right, float up, float ahead, float edgeRight, float edgeUp, float plain) =>
        Assert.Equal((edgeRight, edgeUp, plain), Rounded(NavCompass.Edge(new NavCompass.Spot(right, up, ahead))));

    [Fact]
    public void The_speed_settles_on_the_bodys_own_and_a_teleport_is_no_speed()
    {
        var compass = new NavCompass();
        float x = 10f;
        for (int i = 0; i < 120; i++)
            compass.Observe(1, x += 3f / 60f, 5f, 1, 1f / 60f); // three tiles a second east
        Assert.Equal(3f * TileSpace.TileSize, compass.Speed, 1);
        Assert.True(compass.Velocity.East > 0f);

        compass.Observe(1, 200f, 5f, 1, 1f / 60f);
        Assert.Equal(3f * TileSpace.TileSize, compass.Speed, 1);
        for (int i = 0; i < 120; i++)
            compass.Observe(1, 200f, 5f, 1, 1f / 60f);
        Assert.True(compass.Speed < NavCompass.StillBelow);
    }

    [Fact]
    public void The_speed_counts_the_way_up_through_the_levels_but_not_a_ladder()
    {
        var compass = new NavCompass();
        float height = TileSpace.WorldY(2002);
        for (int i = 0; i < 120; i++)
            compass.Observe(1, 10f, 5f, height += 4f / 60f, 1f / 60f); // four metres a second, through four levels
        Assert.Equal(4f, compass.Velocity.Up, 1);
        Assert.Equal(4f, compass.Speed, 1);

        for (int i = 0; i < 120; i++)
            compass.Observe(1, 10f, 5f, height, 1f / 60f);
        compass.Observe(1, 10f, 5f, height - TileSpace.WorldY(2) + TileSpace.WorldY(1), 1f / 60f);
        Assert.True(compass.Speed < NavCompass.StillBelow);
    }

    [Fact]
    public void The_compass_settings_are_saved()
    {
        Assert.Equal((true, 100), (new PlayOptions().Compass, new PlayOptions().CompassSizePercent));
        PlayOptions saved = PlayOptions.Parse(new PlayOptions { Compass = false, CompassSizePercent = 170 }.ToText());
        Assert.Equal((false, 170), (saved.Compass, saved.CompassSizePercent));
        Assert.Equal(100, PlayOptions.Parse("compass_size=900\n").CompassSizePercent);
    }
}
