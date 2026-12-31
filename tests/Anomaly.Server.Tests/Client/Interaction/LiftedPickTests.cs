using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Interaction;

public sealed class LiftedPickTests
{
    internal static PickShape WebPicture(in Placed placed)
    {
        var raster = new ComposedRaster { Image = Raster.Solid(32, 32, 0xFFFFFFFF) };
        return LiftedPick.StandingPicture(placed, LiftedPick.Levels(placed, ChunkPlanner.CobwebType),
            PickFixture.CentreOf(placed.X) + placed.OffsetX, PickFixture.CentreOf(placed.Y) + placed.OffsetY,
            placed.Height, SpriteRect.Of(32, 32, 0, 0).Times(placed.Scale), raster);
    }

    private static Placed WebAt(bool openAbove)
    {
        var web = new PlanEntity(41, ChunkPlanner.CobwebType, 4, 5, 1, 2, TableRef.Public(1), 0, 0, LightState.None, "cobweb1", Plane: FloorLayers.GamePlane, Layer: 3.2f);
        var probe = new PlanProbe { IsWall = (_, _, _) => false, OverOpenSpace = (_, _, z) => z == 2 && openAbove };
        Assert.True(ChunkPlanner.TryPlace(web, probe, out Placed placed));
        Assert.Equal(PlacedKind.Billboard, placed.Kind);
        return placed;
    }

    [Theory]
    [InlineData(1, 0)] // a ceiling right over the web's own tile, and space over that
    [InlineData(3, 2)] // a hall of three levels
    [InlineData(0, 0)] // no ceiling anywhere: the sky
    public void AWebHangsUnderTheFirstCeilingOverIt(int ceilingOf, int levelsUp)
    {
        int asked = 0;
        var web = new PlanEntity(41, ChunkPlanner.CobwebType, 4, 5, 1, 2, TableRef.Public(1), 0, 0, LightState.None, "cobweb1", Plane: FloorLayers.GamePlane, Layer: 3.2f);
        var probe = new PlanProbe { IsWall = (_, _, _) => false, OverOpenSpace = (_, _, _) => ++asked > 0, HasCeiling = (_, _, z) => z == ceilingOf };
        Assert.True(ChunkPlanner.TryPlace(web, probe, out Placed placed));
        Assert.Equal(levelsUp * TileSpace.LevelHeight, placed.Height);
        Assert.InRange(asked, 0, 16);
    }

    [Fact]
    public void AStandingWebAcrossASolidFloorIsNotPicked()
    {
        Placed web = WebAt(openAbove: true);
        Assert.Equal(TileSpace.LevelHeight, web.Height);
        PickShape picture = WebPicture(web);
        Assert.Equal(2, picture.TileZ);
        var world = new PickFixture { Levels = 2 };
        world.NoCeiling.Add((3, 5, 1));
        world.NoCeiling.Add((4, 5, 1));
        world.Open.Add((4, 5, 2));
        world.AddStatic(picture);

        // The sightline to the raised sprite passes through the solid deck at (3, 5, 2).
        PickRay ray = PickFixture.RayTo(2, 5, picture.East, picture.North, TileSpace.LevelHeight + 0.5, eye: 1.7);
        PickHit hit = new WorldPicker(world).Pick(ray, exclude: 0);
        Assert.Equal((TargetKind.Turf, 3, 5, 2), (hit.Kind, hit.X, hit.Y, hit.Z));
    }

    // tg's cobweb1: threads in the upper left corner of an otherwise clear square.
    private static ComposedRaster CornerWeb()
    {
        Raster image = Raster.Solid(32, 32, 0u);
        for (int row = 0; row < 16; row++)
            for (int col = 0; col < 16 - row; col++)
                image.Pixels[(row * 32 + col) * 4 + 3] = 50;
        return new ComposedRaster { Image = image };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARaisedWebIsPickedOnItsThreadsWithAnEmptyHandAndWithAToolInHand(bool toolInHand)
    {
        Placed web = WebAt(openAbove: true);
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(5), up = TileSpace.LevelHeight + 1.8;
        var world = new PickFixture { Levels = 2 };
        world.NoCeiling.Add((3, 5, 1));
        world.NoCeiling.Add((4, 5, 1));
        world.Open.Add((3, 5, 2));
        world.Open.Add((4, 5, 2));
        world.AddStatic(LiftedPick.StandingPicture(web, 1, east, north, web.Height, SpriteRect.Of(32, 32, 0, 0), CornerWeb()));
        var picker = new WorldPicker(world) { PickEmptyCeilings = toolInHand, EmptyCeilingsYield = true };

        // Seen from the west, the picture's left is north.
        PickHit threads = picker.Pick(PickFixture.RayTo(3, 5, east, north + 0.7, up, eye: 1.7), exclude: 0);
        Assert.Equal((TargetKind.Entity, web.EntityId, 2), (threads.Kind, threads.Id, threads.Z));
        PickHit clear = picker.Pick(PickFixture.RayTo(3, 5, east, north - 0.7, up, eye: 1.7), exclude: 0);
        Assert.NotEqual(TargetKind.Entity, clear.Kind);
        if (toolInHand)
            Assert.Equal((TargetKind.Ceiling, 3, 5, 1), (clear.Kind, clear.X, clear.Y, clear.Z));
        Assert.Null(picker.LastShape);
    }

    [Fact]
    public void AnOrdinaryCobwebStillPicksOnItsOwnLevel()
    {
        Placed web = WebAt(openAbove: false);
        Assert.Equal(0f, web.Height);
        var world = new PickFixture();
        PickShape picture = WebPicture(web);
        world.AddStatic(picture);
        PickHit hit = new WorldPicker(world).Pick(PickFixture.RayTo(2, 5, picture.East, picture.North, 0.5), exclude: 0);
        Assert.Equal((TargetKind.Entity, web.EntityId, 1), (hit.Kind, hit.Id, hit.Z));
    }
}
