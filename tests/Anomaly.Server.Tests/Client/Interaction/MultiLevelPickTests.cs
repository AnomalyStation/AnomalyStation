using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Interaction;

/// <summary>
/// D325 (the owner, 2026-11-10: the hover name showed the own turf when looking at a wall on another level, and the dev tools and pointing could not reach there):
/// the world pick goes on through open space into the level under it, and into the level over a cell whose ceiling is that level's turf.
/// </summary>
public sealed class MultiLevelPickTests
{
    // Two levels; the eye at the middle of tile (3, 5) of level z, 1.7 m over its floor, looking east and down (or up) one metre per two.
    private static PickRay Ray(int z, bool up) => new(PickFixture.CentreOf(3), PickFixture.CentreOf(5), 1.7, z, 2 / Math.Sqrt(5), 0, (up ? 1 : -1) / Math.Sqrt(5), 30);

    [Fact]
    public void LookingDownThroughOpenSpacePicksTheMobOnTheLevelBelow()
    {
        var world = new PickFixture { Levels = 2 };
        world.Open.Add((5, 5, 2)); // the ray reaches level 2's floor at 8.4 m east, in tile 5
        world.Moving.Add(PickShape.StandingPicture(7, PickSurface.Billboard, 5, 5, 1, PickFixture.CentreOf(5), PickFixture.CentreOf(5), 0,
            SpriteRect.Of(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0));
        PickHit hit = new WorldPicker(world).Pick(Ray(2, up: false), exclude: 0);
        Assert.Equal(TargetKind.Entity, hit.Kind);
        Assert.Equal(7, hit.Id);
        Assert.Equal(1, hit.Z);
    }

    [Fact]
    public void ALookThroughManyLevelsOfSpaceAsksOnceForWhatMoves()
    {
        var world = new PickFixture { Levels = 60 };
        for (int z = 2; z <= 60; z++)
            world.Open.Add((5, 5, z));
        PickShape Mob(long id, int z) => PickShape.StandingPicture(id, PickSurface.Billboard, 5, 5, z, PickFixture.CentreOf(5), PickFixture.CentreOf(5), 0,
            SpriteRect.Of(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0);
        world.Moving.Add(Mob(9, 3));
        world.Moving.Add(Mob(7, 12));
        world.Moving.Add(Mob(1, 60)); // the viewer
        // from the topmost level nearly straight down: the picture of the one on level 12 stands in the way, that of level 3 behind it
        var picker = new WorldPicker(world);
        double drop = 48 * 2.0 + 1.2 - 1.0; // from the eye to the middle of the picture on level 12
        var ray = new PickRay(PickFixture.CentreOf(5) - 0.4, PickFixture.CentreOf(5) - 0.4, 1.2, 60, 0.4 / drop, 0.4 / drop, -1, WorldPicker.Range);
        PickHit hit = picker.Pick(ray, exclude: 1);
        Assert.Equal((7L, 12), (hit.Id, hit.Z));
        Assert.Equal(1, world.Collected);
        world.Moving.RemoveAt(1);
        PickHit past = picker.Pick(ray, exclude: 1);
        Assert.Equal((PickSurface.Floor, 1), (past.Surface, past.Z));
        Assert.Equal(2, world.Collected);
    }

    [Fact]
    public void ALookUpIntoEmptySpaceGoesThroughEachLevelTwiceAtMost()
    {
        const int levels = 64;
        var world = new PickFixture { Levels = levels };
        for (int z = 1; z <= levels; z++)
        {
            world.NoCeiling.Add((5, 5, z));
            world.Open.Add((5, 5, z));
        }
        var ray = new PickRay(PickFixture.CentreOf(5), PickFixture.CentreOf(5), 1.2, 1, 0, 0, 1, WorldPicker.Range);
        var picker = new WorldPicker(world) { EmptyCeilingsYield = true };
        Assert.False(picker.Pick(ray, exclude: 0).IsHit);
        Assert.InRange(world.LevelsLookedAt, levels, 2 * levels); // once for the things up there, once for what closes the way
        world.Moving.Add(PickShape.StandingPicture(7, PickSurface.Billboard, 5, 5, 50, PickFixture.CentreOf(5), PickFixture.CentreOf(5), 0,
            SpriteRect.Of(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0));
        ray = ray with { OriginNorth = ray.OriginNorth - 0.4, DirNorth = 0.4 / 98 }; // a picture that stands upright is met from its side
        Assert.Equal((7L, 50), (picker.Pick(ray, exclude: 0).Id, picker.Pick(ray, exclude: 0).Z));
    }

    [Fact]
    public void LookingDownThroughOpenSpacePicksTheFloorOfTheLevelBelowAndWithoutItTheOwnFloor()
    {
        var world = new PickFixture { Levels = 2 };
        world.Open.Add((5, 5, 2));
        PickHit below = new WorldPicker(world).Pick(Ray(2, up: false), exclude: 0);
        Assert.Equal((PickSurface.Floor, 7, 5, 1), (below.Surface, below.X, below.Y, below.Z)); // 3.7 m over level 1's floor: 12.4 m east
        world.Open.Clear();
        PickHit own = new WorldPicker(world).Pick(Ray(2, up: false), exclude: 0);
        Assert.Equal((PickSurface.Floor, 5, 5, 2), (own.Surface, own.X, own.Y, own.Z));
    }

    [Fact]
    public void ARoofSeenFromAboveIsTheHitAndNotTheRoomUnderIt()
    {
        var world = new PickFixture { Levels = 2 };
        world.Open.Add((5, 5, 2));
        world.Roofs.Add((5, 5, 1));
        world.Moving.Add(PickShape.StandingPicture(7, PickSurface.Billboard, 5, 5, 1, PickFixture.CentreOf(5), PickFixture.CentreOf(5), 0,
            SpriteRect.Of(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0));
        var picker = new WorldPicker(world);
        PickHit roof = picker.Pick(Ray(2, up: false), exclude: 0);
        Assert.Equal((TargetKind.Ceiling, PickSurface.Ceiling, 5, 5, 1), (roof.Kind, roof.Surface, roof.X, roof.Y, roof.Z));
        Assert.False(picker.Pick(Ray(2, up: false), exclude: 0, entitiesOnly: true).IsHit);
        picker.CeilingsHidden = true; // the far camera looks into the room
        Assert.Equal(7, picker.Pick(Ray(2, up: false), exclude: 0).Id);
    }

    [Fact]
    public void LookingUpUnderALevelPicksItsTurfAndThroughItsOpenSpaceItsWall()
    {
        var world = new PickFixture { Levels = 2 };
        world.NoCeiling.Add((3, 5, 1)); // the floor of level 2 is the ceiling (the ray reaches 2 m at 5.6 m east, in tile 3)
        PickHit floor = new WorldPicker(world).Pick(Ray(1, up: true), exclude: 0);
        Assert.Equal((TargetKind.Turf, PickSurface.Floor, 3, 5, 2), (floor.Kind, floor.Surface, floor.X, floor.Y, floor.Z));
        world.Open.Add((3, 5, 2));
        world.Walls.Add((4, 5, 2)); // entered at 6 m east, 0.2 m over level 2's floor
        PickHit wall = new WorldPicker(world).Pick(Ray(1, up: true), exclude: 0);
        Assert.Equal((PickSurface.Wall, 4, 5, 2), (wall.Surface, wall.X, wall.Y, wall.Z));
    }

    [Fact]
    public void InOpenSpaceARayGoesOnPastTheFieldAndBelowZero()
    {
        // a wall at -6 on a level whose field starts at 1, seen from tile 3 looking west
        var world = new PickFixture { Levels = 2, OpenTo = (-40, -40, 60, 60) };
        world.Walls.Add((-6, 5, 1));
        var west = new PickRay(PickFixture.CentreOf(3), PickFixture.CentreOf(5), 1.5, 1, -1, 0, 0, 30);
        PickHit wall = new WorldPicker(world).Pick(west, exclude: 0);
        Assert.Equal((PickSurface.Wall, -6, 5, 1), (wall.Surface, wall.X, wall.Y, wall.Z));
        Assert.Equal(17, wall.Distance, 6); // half of tile 3 and the eight tiles 2 to -5
        // the same from a place below zero, down onto the floor beside the wall
        var down = new PickRay(PickFixture.CentreOf(-4), PickFixture.CentreOf(-2), 1.7, 1, 0.28, 0, -0.96, 30);
        PickHit floor = new WorldPicker(world).Pick(down, exclude: 0);
        Assert.Equal((PickSurface.Floor, -4, -2, 1), (floor.Surface, floor.X, floor.Y, floor.Z));
        // nothing is hit out there: the click still has a turf, as far as tg's view
        var up = new PickRay(PickFixture.CentreOf(-4), PickFixture.CentreOf(-2), 1.7, 2, -1, 0, 0, 30);
        PickHit far = new WorldPicker(world).PickOrCell(up, exclude: 0);
        Assert.Equal((PickSurface.Floor, -11, -2, 2), (far.Surface, far.X, far.Y, far.Z));
    }

    [Fact]
    public void ARayComeUpFromBelowPassesUnderTheWallsBeforeTheOpenSpace()
    {
        var world = new PickFixture { Levels = 2 };
        // from 0.2 m over the floor of tile 1 the ray reaches 2 m at 4.6 m east (tile 3) and rises through the open space there; it passed 1.3 m under level 2's
        // wall in tile 2, and enters the one in tile 4 0.7 m up
        var ray = new PickRay(1.0, PickFixture.CentreOf(5), 0.2, 1, 2 / Math.Sqrt(5), 0, 1 / Math.Sqrt(5), 30);
        world.NoCeiling.Add((3, 5, 1));
        world.Open.Add((3, 5, 2));
        world.Walls.Add((2, 5, 2));
        world.Walls.Add((4, 5, 2));
        PickHit hit = new WorldPicker(world).Pick(ray, exclude: 0);
        Assert.Equal((PickSurface.Wall, 4, 5, 2), (hit.Surface, hit.X, hit.Y, hit.Z));
    }

    [Fact]
    public void AnEyeOverTheOwnLevelsCeilingPicksFromTheLevelItIsIn()
    {
        // the third-person camera 5 m over the floor of the mob's level 1 (1 m into level 3) looks east and down at a stack of two walls in tile 4: the ray
        // goes down through level 3's open space and hits the top of the upper wall (from level 1 it passed under that wall and over the lower one)
        var world = new PickFixture { Levels = 3 };
        world.Walls.Add((4, 5, 1));
        world.Walls.Add((4, 5, 2));
        world.Open.Add((4, 5, 3));
        var ray = new PickRay(PickFixture.CentreOf(3), PickFixture.CentreOf(5), 5.0, 1, 2 / Math.Sqrt(5), 0, -1 / Math.Sqrt(5), 30);
        PickHit hit = new WorldPicker(world).Pick(ray, exclude: 0);
        Assert.Equal((PickSurface.Wall, 4, 5, 2), (hit.Surface, hit.X, hit.Y, hit.Z));
        Assert.Equal(2.0, hit.HitUp, 6); // its top
    }

    [Fact]
    public void TheFarCameraPicksTheItemUnderAHiddenRoof()
    {
        // the camera 5 m over level 1's floor, over level 2's roof, looks straight down at an item in the room
        var world = new PickFixture { Levels = 2 };
        world.AddStatic(PickShape.BoxOf(7, PickSurface.StaticProp, 5, 5, 1, 8.5, 8.5, 0, 9.5, 9.5, 0.3, 2.0));
        var ray = new PickRay(PickFixture.CentreOf(5), PickFixture.CentreOf(5), 5.0, 1, 0, 0, -1, 30);
        PickHit roof = new WorldPicker(world).Pick(ray, exclude: 0);
        Assert.Equal((TargetKind.Turf, 2), (roof.Kind, roof.Z)); // a drawn roof takes the click
        world.Hidden.Add((5, 5, 2));
        PickHit item = new WorldPicker(world).Pick(ray, exclude: 0);
        Assert.Equal((TargetKind.Entity, 7L, 1), (item.Kind, item.Id, item.Z));
    }

    [Fact]
    public void LookingDownFromTheTopOfAStepladderPicksItThroughTheOpenSpace()
    {
        // DV1700: a mob stands on the open space over a stepladder whose platform (its model box, grown a hand's thickness) reaches the upper floor's
        // plane; looking almost straight down (pitch -85, facing south) it aims at the ladder under its feet to climb down
        var world = new PickFixture { Levels = 2 };
        world.Open.Add((5, 5, 2));
        PickShape ladder = PickShape.BoxOf(9, PickSurface.StaticProp, 5, 5, 1, 8.04 - 0.04, 8.4 - 0.04, -0.04, 9.96 + 0.04, 9.6 + 0.04, 2.0 + 0.04, 2.0);
        ladder.Yields = true;
        world.AddStatic(ladder);
        double p = -85 * Math.PI / 180;
        var ray = new PickRay(PickFixture.CentreOf(5), PickFixture.CentreOf(5), 1.7, 2, 0, -Math.Cos(p), Math.Sin(p), WorldPicker.Range);
        PickHit hit = new WorldPicker(world).Pick(ray, exclude: 0);
        Assert.Equal((TargetKind.Entity, 9L, 1), (hit.Kind, hit.Id, hit.Z));
    }
}
