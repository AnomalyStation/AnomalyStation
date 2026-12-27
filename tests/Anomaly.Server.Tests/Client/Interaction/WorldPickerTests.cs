using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;
using FlightArc = Anomaly.Core.Motion.FlightArc;

namespace Anomaly.Server.Tests.Client.Interaction;

/// <summary>M4a P7: the world pick over fixtures (docs/ai/specs/interaction.md 4.1-4.3): every surface, walls hiding what is behind them, the table over the floor, icon-x and icon-y.</summary>
public class WorldPickerTests
{
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.6)] // a body on a table, shortened under the ceiling
    public void A_body_drawn_shorter_is_met_on_the_pixel_that_is_drawn_there(double share)
    {
        Raster image = Raster.Solid(32, 32, 0xFFFFFFFF);
        SpriteRect full = SpriteRect.Of(32, 32, 0, 0), rect = full.AtHeight(share);
        Assert.Equal(full.Width, rect.Width);
        PickShape body = PickShape.StandingPicture(1, PickSurface.Billboard, 3, 3, 1, 5, 5, 0.75, rect, image, 0, 0);
        double At(int pixel) => 0.75 + (pixel - 0.5) * full.PixelSize * share;
        foreach (int pixel in new[] { 1, 13, 26, 32 })
        {
            Assert.True(body.TryHit(new PickRay(5.01, 3, At(pixel), 1, 0, 1, 0, 4), 4, out _, out _, out _, out _, out _, out byte y));
            Assert.Equal(pixel, y);
        }
        Assert.False(body.TryHit(new PickRay(5.01, 3, At(33), 1, 0, 1, 0, 4), 4, out _, out _, out _, out _, out _, out _)); // over the head
    }

    private const double Eye = 1.2;

    [Fact]
    public void AiCameraMissThroughTallOpeningDoesNotInventAFloorAtEyeLevel()
    {
        var world = new PickFixture { Levels = 2 };
        world.Open.Add((7, 3, 2));
        // Cross the opening at 12.5 m. The room's floor would be 32.5 m away.
        var ray = new PickRay(1, 5, 1.25, 2, Math.Sqrt(0.99), 0, -0.1, WorldPicker.ViewRange);
        var picker = new WorldPicker(world) { AiCameraTarget = (_, _, _, _) => true };
        Assert.False(picker.PickToRangeFrom(ray, 0, WorldPicker.ViewRange).IsHit);
        Assert.False(picker.PickPoint(ray, 0).IsHit);
        Assert.False(ClickTarget.Of(picker.PickInView(ray, 0)).IsSet);

        picker.AiCameraTarget = null; // other eyes keep the usual ranged click
        PickHit ordinary = picker.PickInView(ray, 0);
        Assert.Equal(PickSurface.Floor, ordinary.Surface);
        Assert.Equal((7, 3, 2), (ordinary.X, ordinary.Y, ordinary.Z));
    }

    [Fact]
    public void AiCameraChecksTheHitLevelAndDoesNotPickPastAnUncoveredBlocker()
    {
        var world = new PickFixture { Levels = 3 };
        world.Open.Add((3, 3, 3));
        world.Open.Add((3, 3, 2));
        world.AddStatic(PickShape.BoxOf(30, PickSurface.StaticProp, 3, 3, 1, 4.2, 4.2, 0, 5.8, 5.8, 1, 2));
        var ray = new PickRay(5, 5, 1, 3, 0, 0, -1, WorldPicker.DefaultRange);
        var covered = new HashSet<(int, int, int)> { (3, 3, 1), (3, 3, 3) };
        var picker = new WorldPicker(world) { AiCameraTarget = (x, y, z, _) => covered.Contains((x, y, z)) };
        Assert.Equal(30L, picker.Pick(ray, 0).Id);
        covered.Remove((3, 3, 1));
        Assert.False(picker.PickInView(ray, 0).IsHit);
        Assert.Null(picker.LastShape);
        covered.Add((3, 3, 1));
        world.Open.Remove((3, 3, 2));
        Assert.False(picker.PickPoint(ray, 0).IsHit);
        covered.Add((3, 3, 2));
        PickHit floor = picker.Pick(ray, 0);
        Assert.Equal(PickSurface.Floor, floor.Surface);
        Assert.Equal(2, floor.Z);
        world.Walls.Add((3, 3, 2));
        Assert.Equal(PickSurface.Wall, picker.Pick(ray, 0).Surface);
    }

    [Fact]
    public void OnlyTheAiWithHiddenCeilingsIgnoresTheCeilingAndAltPlane()
    {
        var world = new PickFixture { Levels = 2 };
        world.Open.Add((3, 3, 2));
        world.AddStatic(PickShape.BoxOf(31, PickSurface.StaticProp, 3, 3, 2, 4.2, 4.2, 0.2, 5.8, 5.8, 1, 2));
        var ray = new PickRay(5, 5, 1, 1, 0, 0, 1, WorldPicker.DefaultRange);
        var picker = new WorldPicker(world) { CeilingsHidden = true, PickEmptyCeilings = true };
        Assert.Equal(PickSurface.Ceiling, picker.Pick(ray, 0).Surface);
        picker.AiCameraTarget = (_, _, _, _) => true;
        Assert.Equal(31L, picker.Pick(ray, 0).Id);
        picker.CeilingsHidden = false;
        Assert.Equal(PickSurface.Ceiling, picker.Pick(ray, 0).Surface);
        world.NoCeiling.Add((3, 3, 1));
        Assert.Equal(31L, picker.Pick(ray, 0).Id);
        picker.AiCameraTarget = null;
        Assert.Equal(PickSurface.Ceiling, picker.Pick(ray, 0).Surface);
    }

    [Theory]
    [InlineData(1.2, 5)] // Captured mouse, level crosshair.
    [InlineData(6.0, 5)] // Camera above the walls, looking down.
    [InlineData(6.0, 7)] // Off-center cursor ray in third person.
    public void ThirdPersonPointingAccountsForTheCameraOffsetAndExcludesTheOwnBody(double cameraHeight, int targetY)
    {
        var world = new PickFixture { Width = 20, Height = 20 };
        world.Moving.Add(PickFixture.Mob(1, 4, 5));
        world.Moving.Add(PickFixture.Mob(20, 10, targetY));
        var picker = new WorldPicker(world);
        PickRay ray = PickFixture.RayTo(1, 5, PickFixture.CentreOf(10), PickFixture.CentreOf(targetY), Eye, eye: cameraHeight);
        double lead = WorldPicker.CameraLead(ray, PickFixture.CentreOf(4), PickFixture.CentreOf(5), Eye);
        Assert.True(lead > 0);
        Assert.NotEqual(20, picker.PickPoint(ray, 1).Id); // Camera-to-target distance exceeds view range.
        Assert.Equal(20, picker.PickPoint(ray, 1, lead).Id);
        world.Walls.Add((9, targetY, 1));
        Assert.NotEqual(20, picker.PickPoint(ray, 1, lead).Id);
    }

    // The map editor's camera stands beside a small map: a ray from outside the map's rectangle meets the walls and the things of the map as one from
    // inside does (it left the walk of the cells at its own cell, and passed through them to the floor behind).
    [Theory]
    [InlineData(-13.0, 12.0, 3.0, 1.0, 0.0)] // from the west, along a row's edge
    [InlineData(-13.0, 11.0, 3.0, 1.0, 0.0)] // from the west, along a row
    [InlineData(-40.0, 11.0, 5.0, 1.0, 0.02)] // from far off and higher, a little askew
    public void ARayFromOutsideTheMapMeetsItsWalls(double east, double north, double up, double dirEast, double dirNorth)
    {
        var world = new PickFixture { Width = 24, Height = 16 };
        for (int y = 4; y <= 9; y++)
            world.Walls.Add((4, y, 1));
        var picker = new WorldPicker(world);
        // three metres up, looking five degrees down: over the tiles before the wall, into its face
        double down = -Math.Sin(5 * Math.PI / 180), along = Math.Cos(5 * Math.PI / 180), length = Math.Sqrt(dirEast * dirEast + dirNorth * dirNorth);
        PickHit hit = picker.Pick(new PickRay(east, north, up, 1, dirEast / length * along, dirNorth / length * along, down, 2000), 0);
        Assert.True(hit.IsHit);
        Assert.Equal(PickSurface.Wall, hit.Surface);
        Assert.Equal(4, hit.X);
        Assert.InRange(hit.HitUp, 0.5, 1.9);
        Assert.Equal(6.0, hit.HitEast, 3);

        // and a ray that never crosses the map meets nothing
        Assert.False(picker.Pick(new PickRay(east, -30.0, up, 1, along, 0, down, 2000), 0).IsHit);
    }

    [Fact]
    public void ThirdPersonPointingDoesNotGainReachFromCameraDistance()
    {
        var world = new PickFixture { Width = 24 };
        world.Moving.Add(PickFixture.Mob(20, 12, 5)); // Eight tiles ahead of the character, outside tg's view radius.
        var picker = new WorldPicker(world);
        PickRay ray = PickFixture.Look(1, 5, 1, 0);
        double lead = WorldPicker.CameraLead(ray, PickFixture.CentreOf(4), PickFixture.CentreOf(5), Eye);
        Assert.NotEqual(20, picker.PickPoint(ray, 1, lead).Id);
    }

    [Fact]
    public void PointingRayFindsADistantObjectAndStopsAtAnOccludingWall()
    {
        var world = new PickFixture { Width = 20 };
        world.Moving.Add(PickFixture.Mob(20, 9, 3));
        var picker = new WorldPicker(world);
        PickRay ray = PickFixture.Look(3, 3, 1, 0);
        Assert.False(picker.Pick(ray, 1).IsHit); // Six tiles away, beyond ordinary interaction picking.
        Assert.Equal(20, picker.PickPoint(ray, 1).Id);
        world.Walls.Add((6, 3, 1));
        PickHit blocked = picker.PickPoint(ray, 1);
        Assert.Equal(TargetKind.Turf, blocked.Kind);
        Assert.Equal((6, 3, 1), (blocked.X, blocked.Y, blocked.Z));
    }

    [Fact]
    public void ABillboardIsHitOnItsOpaquePixelAndGivesTgsPixel()
    {
        var world = new PickFixture();
        world.Moving.Add(PickFixture.Mob(10, 5, 3));
        var picker = new WorldPicker(world);
        // Looking east along row 3 from tile (3, 3): the middle of the mob, 1.2 m up in a 2 m picture.
        PickHit hit = picker.Pick(PickFixture.Look(3, 3, 1, 0), exclude: 1);
        Assert.Equal(PickSurface.Billboard, hit.Surface);
        Assert.Equal(TargetKind.Entity, hit.Kind);
        Assert.Equal(10, hit.Id);
        Assert.Equal((5, 3, 1), (hit.X, hit.Y, hit.Z));
        Assert.Equal(4.0, hit.Distance, 6);
        // The picture is 32 pixels over 2 m: the viewer's right is south, the middle of the mob is pixel 17 of 32 and 1.2 m is the 20th row from the bottom.
        Assert.Equal((17, 20), (hit.IconX, hit.IconY));
    }

    [Fact]
    public void AClearPixelIsMissedAndTheNextThingBehindIsHit()
    {
        var world = new PickFixture();
        var picture = new Raster(32, 32);
        for (int row = 0; row < 32; row++)
        {
            for (int col = 0; col < 16; col++) // only the left half (the viewer's left, north when looking east) is drawn
                picture.Pixels[(row * 32 + col) * 4 + 3] = 255;
        }
        world.Moving.Add(PickFixture.Mob(10, 5, 3, picture));
        world.Moving.Add(PickFixture.Mob(11, 6, 3));
        var picker = new WorldPicker(world);
        PickHit hit = picker.Pick(PickFixture.Look(3, 3, 1, 0), exclude: 1);
        Assert.Equal(11, hit.Id); // the straight ray goes through the clear half of the first
        // Aimed a little north (the drawn half): the first mob.
        PickRay north = PickFixture.RayTo(3, 3, PickFixture.CentreOf(5), PickFixture.CentreOf(3) + 0.5, Eye);
        Assert.Equal(10, picker.Pick(north, exclude: 1).Id);
    }

    [Fact]
    public void TheOwnEntityIsNeverPicked()
    {
        var world = new PickFixture();
        world.Moving.Add(PickFixture.Mob(1, 4, 3));
        world.Moving.Add(PickFixture.Mob(2, 5, 3));
        var picker = new WorldPicker(world);
        Assert.Equal(2, picker.Pick(PickFixture.Look(3, 3, 1, 0), exclude: 1).Id);
    }

    [Fact]
    public void AStaticItemIsPickedAtTheHalfScaleOnItsPicture()
    {
        var world = new PickFixture();
        world.AddStatic(PickFixture.Item(12, 4, 3));
        var picker = new WorldPicker(world);
        // From the eye (1.2 m) toward the item's middle, 0.3 m up.
        PickRay aimed = PickFixture.RayTo(3, 3, PickFixture.CentreOf(4), PickFixture.CentreOf(3), 0.3);
        PickHit hit = picker.Pick(aimed, exclude: 1);
        Assert.Equal(PickSurface.StaticProp, hit.Surface);
        Assert.Equal(12, hit.Id);
        Assert.InRange(hit.IconX, 15, 18);
        Assert.InRange(hit.IconY, 15, 20);
        // Over the item's top (0.75 m at the half scale) the ray flies past it and meets the floor.
        PickRay over = PickFixture.RayTo(3, 3, PickFixture.CentreOf(4), PickFixture.CentreOf(3), 0.9, max: 20);
        Assert.Equal(PickSurface.Floor, picker.Pick(over, exclude: 1).Surface);
    }

    [Fact]
    public void AClosedAirlockIsHitAsAPieceAndAnOpenOneLetsTheRayThrough()
    {
        var closed = new PickFixture().WallColumn(8);
        closed.AddPiece(20, RenderKind.Airlock, 6, 3, ByondDir.East);
        PickHit hit = new WorldPicker(closed).Pick(PickFixture.Look(3, 3, 1, 0, 0, 20), exclude: 1);
        Assert.Equal(PickSurface.Piece, hit.Surface);
        Assert.Equal(20, hit.Id);
        Assert.Equal(PickFixture.CentreOf(6) - 0.1, hit.HitEast, 6);

        var open = new PickFixture().WallColumn(8);
        open.AddPiece(20, RenderKind.Airlock, 6, 3, ByondDir.East, open: true);
        PickHit through = new WorldPicker(open).Pick(PickFixture.Look(3, 3, 1, 0, 0, 20), exclude: 1);
        Assert.Equal(PickSurface.Wall, through.Surface); // the doorway is empty: the wall behind it
        Assert.Equal((8, 3), (through.X, through.Y));
    }

    [Fact]
    public void AnOpenWindoorLetsAClickThroughToTheTableBehindIt()
    {
        // The owner's report (2026-10-19): with a windoor open on a counter's west edge, a click at the table went to the door.
        PickFixture World(bool open)
        {
            var world = new PickFixture();
            world.AddPiece(20, RenderKind.Windoor, 6, 3, ByondDir.West, open: open);
            world.AddStatic(PickShape.BoxOf(21, PickSurface.Piece, 6, 3, 1, PickFixture.CentreOf(6) - 0.97, PickFixture.CentreOf(3) - 0.97, 0,
                PickFixture.CentreOf(6) + 0.97, PickFixture.CentreOf(3) + 0.97, 0.9, 2.0));
            return world;
        }
        PickRay atTable = PickFixture.RayTo(4, 3, PickFixture.CentreOf(6), PickFixture.CentreOf(3), 0.85);
        Assert.Equal(20, new WorldPicker(World(open: false)).Pick(atTable, exclude: 1).Id);
        Assert.Equal(21, new WorldPicker(World(open: true)).Pick(atTable, exclude: 1).Id);
    }

    [Fact]
    public void AnItemOnARacksShelfWinsOverTheRacksPictureButNotOverAShutWindoor()
    {
        // The owner's report (2026-10-19): a rack's items could not be taken. The rack's picture stands in the middle of its tile; an item on the back half
        // of a shelf is behind it, and is clicked over it (tg's item layer over the rack's).
        PickFixture World(bool windoor)
        {
            var world = new PickFixture();
            world.AddStatic(PickShape.StandingPicture(30, PickSurface.StaticProp, 6, 3, 1, PickFixture.CentreOf(6), PickFixture.CentreOf(3), 0,
                SpriteRect.Of(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0));
            PickShape item = PickShape.StandingPicture(31, PickSurface.StaticProp, 6, 3, 1, PickFixture.CentreOf(6) + 0.4, PickFixture.CentreOf(3), 0.6,
                SpriteRect.Of(32, 32, 0, 0).AsItem(0.5, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0);
            item.OnTop = true;
            world.AddStatic(item);
            if (windoor)
                world.AddPiece(20, RenderKind.Windoor, 6, 3, ByondDir.West);
            return world;
        }
        PickRay atItem = PickFixture.RayTo(4, 3, PickFixture.CentreOf(6) + 0.4, PickFixture.CentreOf(3), 0.9);
        Assert.Equal(31, new WorldPicker(World(windoor: false)).Pick(atItem, exclude: 1).Id);
        Assert.Equal(20, new WorldPicker(World(windoor: true)).Pick(atItem, exclude: 1).Id);
        // A thing of another tile in front of the rack keeps the click.
        PickFixture blocked = World(windoor: false);
        blocked.AddStatic(PickFixture.Mob(40, 5, 3));
        Assert.Equal(40, new WorldPicker(blocked).Pick(atItem, exclude: 1).Id);
    }

    [Fact]
    public void AModelsBoxGivesTheClickToAMobOnItsTile()
    {
        // The owner, 2026-10-20: every 3D model is picked on its model's box; a chair's box holds the mob sitting on it, which keeps the click.
        PickShape chair = PickShape.BoxOf(30, PickSurface.StaticProp, 6, 3, 1, PickFixture.CentreOf(6) - 0.6, PickFixture.CentreOf(3) - 0.6, 0,
            PickFixture.CentreOf(6) + 0.6, PickFixture.CentreOf(3) + 0.6, 1.0, 2.0);
        chair.Yields = true;
        var world = new PickFixture();
        world.AddStatic(chair);
        PickRay atSeat = PickFixture.RayTo(4, 3, PickFixture.CentreOf(6), PickFixture.CentreOf(3), 0.6);
        Assert.Equal(30, new WorldPicker(world).Pick(atSeat, exclude: 1).Id);
        world.Moving.Add(PickFixture.Mob(10, 6, 3));
        Assert.Equal(10, new WorldPicker(world).Pick(atSeat, exclude: 1).Id);
    }

    [Fact]
    public void AModelsBoxKeepsTheClickFromAFloorDecalUnderIt()
    {
        // A blood pool or a pipe under a machine: the ray goes through the machine's box to the decal on the floor, which is drawn under the machine.
        double east = PickFixture.CentreOf(6), north = PickFixture.CentreOf(3);
        PickShape machine = PickShape.BoxOf(30, PickSurface.StaticProp, 6, 3, 1, east - 0.8, north - 0.8, 0, east + 0.8, north + 0.8, 1.0, 2.0);
        machine.Yields = true;
        PickShape blood = PickShape.FlatPicture(31, PickSurface.StaticProp, 6, 3, 1, east, north, 0.004, SpriteRect.OfFlat(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0);
        blood.OnFloor = true;
        var world = new PickFixture();
        world.AddStatic(machine);
        world.AddStatic(blood);
        PickRay atMachine = PickFixture.RayTo(4, 3, east, north, 0.2); // meets the floor at the machine's far side, on the decal
        blood.OnFloor = false;
        Assert.Equal(31, new WorldPicker(world).Pick(atMachine, exclude: 1).Id); // the ray does reach the decal
        blood.OnFloor = true;
        Assert.Equal(30, new WorldPicker(world).Pick(atMachine, exclude: 1).Id);
    }

    [Fact]
    public void TheOwnSeatGivesTheClickToTheThingBesideIt()
    {
        // MetaStation's theatre: seated in the wing chair east of the piano, the chair's west wing stood across the look at the piano.
        double east = PickFixture.CentreOf(6), north = PickFixture.CentreOf(3);
        PickShape wing = PickShape.BoxOf(30, PickSurface.StaticProp, 6, 3, 1, east - 0.7, north - 0.6, 0.4, east - 0.5, north + 0.6, 1.6, 2.0);
        wing.Yields = true;
        PickShape piano = PickShape.BoxOf(31, PickSurface.StaticProp, 5, 3, 1, PickFixture.CentreOf(5) - 0.9, north - 0.6, 0, PickFixture.CentreOf(5) + 0.9, north + 0.6, 1.2, 2.0);
        piano.Yields = true;
        var world = new PickFixture();
        world.AddStatic(wing);
        world.AddStatic(piano);
        PickRay atPiano = PickFixture.RayTo(6, 3, PickFixture.CentreOf(5), north, 1.0);
        Assert.Equal(30, new WorldPicker(world).Pick(atPiano, exclude: 1).Id);
        var seated = new WorldPicker(world) { SeatTile = (6, 3, 1) };
        Assert.Equal(31, seated.Pick(atPiano, exclude: 1).Id);
        Assert.Same(piano, seated.LastShape);
        // nothing past the wing: the seat keeps the click
        PickRay atWing = PickFixture.RayTo(6, 3, east - 0.6, north, 0.5);
        Assert.Equal(30, seated.Pick(atWing, exclude: 1).Id);
        Assert.Same(wing, seated.LastShape);
        // another model past the seat on its own tile does not take the click from it either (the seat's click unbuckles)
        PickShape under = PickShape.BoxOf(32, PickSurface.StaticProp, 6, 3, 1, east - 1.0, north - 0.6, 0, east - 0.8, north + 0.6, 0.3, 2.0);
        under.Yields = true;
        world.AddStatic(under);
        Assert.Equal(30, seated.Pick(atWing, exclude: 1).Id);
    }

    [Fact]
    public void TheSeatAroundTheEyeTakesTheClickOnItsOwnTileOnly()
    {
        // A shuttle seat whose model reaches over the eye of whoever sits or stands in it: the ray never entered its box and went on to the floor.
        double east = PickFixture.CentreOf(6), north = PickFixture.CentreOf(3);
        PickShape seat = PickShape.BoxOf(30, PickSurface.StaticProp, 6, 3, 1, east - 0.9, north - 0.9, 0, east + 0.9, north + 0.9, 1.8, 2.0);
        seat.Yields = true;
        PickShape piano = PickShape.BoxOf(31, PickSurface.StaticProp, 5, 3, 1, PickFixture.CentreOf(5) - 0.9, north - 0.6, 0, PickFixture.CentreOf(5) + 0.9, north + 0.6, 1.2, 2.0);
        piano.Yields = true;
        var world = new PickFixture();
        world.AddStatic(seat);
        world.AddStatic(piano);
        foreach (WorldPicker picker in new[] { new WorldPicker(world), new WorldPicker(world) { SeatTile = (6, 3, 1) } })
        {
            Assert.Equal(30, picker.Pick(PickFixture.RayTo(6, 3, east + 0.1, north - 0.3, 0), exclude: 1).Id);
            Assert.Same(seat, picker.LastShape);
            Assert.Equal(31, picker.Pick(PickFixture.RayTo(6, 3, PickFixture.CentreOf(5), north, 1.0), exclude: 1).Id);
            PickHit floor = picker.Pick(PickFixture.RayTo(6, 3, east, PickFixture.CentreOf(1), 0), exclude: 1);
            Assert.Equal((TargetKind.Turf, 6, 1), (floor.Kind, floor.X, floor.Y));
            Assert.False(picker.Pick(PickFixture.RayTo(6, 3, east + 100, north, 1.2), exclude: 1).IsHit); // nowhere: no click on the seat
        }
        // An escape pod: its control computer hangs on the wall of the seat's own tile (pixel_x -32), before the seated eye.
        PickShape console = PickShape.BoxOf(32, PickSurface.StaticProp, 6, 3, 1, east - 0.5, north + 0.92, 0.8, east + 0.5, north + 1.0, 1.6, 2.0);
        console.OnWall = true;
        world.AddStatic(console);
        foreach (WorldPicker picker in new[] { new WorldPicker(world), new WorldPicker(world) { SeatTile = (6, 3, 1) } })
            Assert.Equal(32, picker.Pick(PickFixture.RayTo(6, 3, east, north + 1.0, 1.2), exclude: 1).Id);
        // a model drawn there instead, behind a box of the seat that stands before the eye
        PickShape restraint = PickShape.BoxOf(30, PickSurface.StaticProp, 6, 3, 1, east - 0.5, north + 0.3, 1.0, east + 0.5, north + 0.5, 1.4, 2.0);
        restraint.Yields = true;
        console.Yields = true;
        world.AddStatic(restraint);
        Assert.Equal(32, new WorldPicker(world) { SeatTile = (6, 3, 1) }.Pick(PickFixture.RayTo(6, 3, east, north + 1.0, 1.2), exclude: 1).Id);
    }

    [Fact]
    public void ADoorBehindAModelOnItsTileDoesNotTakeTheClick()
    {
        // The owner's report (2026-11-05): MetaStation's Cargo Desk, a bell on a table with an open firelock and shutters and a shut windoor on the far edge: the
        // ray went through the bell's box to the windoor, which took the click.
        double east = PickFixture.CentreOf(6), north = PickFixture.CentreOf(3);
        var world = new PickFixture();
        world.AddPiece(20, RenderKind.Windoor, 6, 3, ByondDir.South);
        world.AddPiece(21, RenderKind.Firelock, 6, 3, ByondDir.North, open: true);
        world.AddPiece(22, RenderKind.PodDoor, 6, 3, ByondDir.North, open: true);
        world.AddPiece(23, RenderKind.Table, 6, 3, 0);
        foreach (PickShape piece in world.Static[(6, 3, 1)].Where(s => s.EntityId == 23))
            piece.Yields = true; // as MapRenderer.CollectStatic makes a table's
        PickShape bell = PickShape.BoxOf(30, PickSurface.StaticProp, 6, 3, 1, east + 0.14, north - 0.3, WorldGeometry.TableTop - 0.04, east + 0.74, north + 0.3, WorldGeometry.TableTop + 0.3, 2.0);
        bell.Yields = true;
        world.AddStatic(bell);

        PickRay atBell = PickFixture.RayTo(6, 4, east + 0.44, north, WorldGeometry.TableTop + 0.1, eye: WorldScale.DefaultEyeHeight);
        Assert.Equal(30, new WorldPicker(world).Pick(atBell, exclude: 1).Id);
        PickRay atTable = PickFixture.RayTo(6, 4, east - 0.44, north, WorldGeometry.TableTop, eye: WorldScale.DefaultEyeHeight);
        Assert.Equal(23, new WorldPicker(world).Pick(atTable, exclude: 1).Id);
        // From the other side the shut windoor stands before the bell and keeps the click.
        PickRay throughGlass = PickFixture.RayTo(6, 2, east + 0.44, north, WorldGeometry.TableTop + 0.1, eye: WorldScale.DefaultEyeHeight);
        Assert.Equal(20, new WorldPicker(world).Pick(throughGlass, exclude: 1).Id);
    }

    [Fact]
    public void AWindowSlabAndATableTopAreBoxes()
    {
        var world = new PickFixture();
        world.AddPiece(21, RenderKind.FullWindow, 5, 3, 0, Joints.East | Joints.West);
        world.AddPiece(30, RenderKind.Table, 4, 5, 0);
        var picker = new WorldPicker(world);
        // The window runs east-west through its tile: looking north along x = tile 5's middle meets it; looking east along its row runs along the slab.
        PickHit window = picker.Pick(PickFixture.Look(5, 1, 0, 1), exclude: 1);
        Assert.Equal(21, window.Id);
        Assert.Equal(PickSurface.Piece, window.Surface);
        // A table: aimed at the middle of its top from above-front, the top face gives the tile-relative middle (16, 16).
        PickRay down = PickFixture.RayTo(4, 3, PickFixture.CentreOf(4), PickFixture.CentreOf(5), WorldGeometry.TableTop);
        PickHit top = picker.Pick(down, exclude: 1);
        Assert.Equal((PickSurface.Piece, 30L), (top.Surface, top.Id));
        Assert.Equal((16, 16), (top.IconX, top.IconY));
    }

    [Fact]
    public void ATableInFrontOfItsFloorWinsOverTheFloor()
    {
        var world = new PickFixture();
        world.AddPiece(30, RenderKind.Table, 4, 3, 0);
        var picker = new WorldPicker(world);
        // The ray comes down onto the table top before the floor behind it.
        PickRay onto = PickFixture.RayTo(2, 3, PickFixture.CentreOf(4) + 0.4, PickFixture.CentreOf(3), 0.0);
        PickHit hit = picker.Pick(onto, exclude: 1);
        Assert.Equal(PickSurface.Piece, hit.Surface);
        // The same ray without the table is a floor hit on the cell it ends in.
        PickHit bare = new WorldPicker(new PickFixture()).Pick(onto, exclude: 1);
        Assert.Equal(PickSurface.Floor, bare.Surface);
        Assert.Equal((4, 3), (bare.X, bare.Y));
    }

    [Fact]
    public void TheFloorGivesTheCellAndTheTileRelativePoint()
    {
        var picker = new WorldPicker(new PickFixture());
        // From tile (3, 3) 45 degrees down toward the east: the floor 1.2 m east of the eye, at east 6.2, north 5 (tile (4, 3)).
        PickHit hit = picker.Pick(PickFixture.Look(3, 3, 1, 0, -45), exclude: 1);
        Assert.Equal(PickSurface.Floor, hit.Surface);
        Assert.Equal(TargetKind.Turf, hit.Kind);
        Assert.Equal((4, 3, 1), (hit.X, hit.Y, hit.Z));
        Assert.Equal(6.2, hit.HitEast, 6);
        Assert.Equal((4, 16), (hit.IconX, hit.IconY)); // (6.2 - 6) / 2 * 32 = 3.2 rounds up to 4; north is the tile's middle
        Assert.Equal(1.2 * Math.Sqrt(2), hit.Distance, 6);
    }

    [Fact]
    public void AWallFaceIsAHitAndHidesWhatIsBehindIt()
    {
        var world = new PickFixture().WallColumn(7);
        world.Moving.Add(PickFixture.Mob(11, 9, 3)); // behind the wall
        world.AddPiece(22, RenderKind.Airlock, 9, 5, ByondDir.North);
        var picker = new WorldPicker(world);
        PickHit hit = picker.Pick(PickFixture.Look(3, 3, 1, 0, 0, 20), exclude: 1);
        Assert.Equal(PickSurface.Wall, hit.Surface);
        Assert.Equal(TargetKind.Turf, hit.Kind);
        Assert.Equal((7, 3, 1), (hit.X, hit.Y, hit.Z));
        Assert.Equal(PickFixture.CentreOf(7) - 1.0, hit.HitEast, 6); // the wall's west face
        Assert.Equal((16, 20), (hit.IconX, hit.IconY)); // the face point along the wall (the tile's middle, 16 rounded up) and the height (1.2 of 2 m)
        // Aimed at the mob behind the wall, the wall still wins.
        PickRay at = PickFixture.RayTo(3, 3, PickFixture.CentreOf(9), PickFixture.CentreOf(3), 1.0, 20);
        Assert.Equal(PickSurface.Wall, picker.Pick(at, exclude: 1).Surface);
        Assert.False(picker.Pick(at, exclude: 1, entitiesOnly: true).IsHit);
    }

    [Fact]
    public void FromAboveTheWallsARayHitsAWallTopOrPassesOverIt()
    {
        // Third-person play: the camera hangs 4 m up behind the mob, above the 2 m walls.
        var world = new PickFixture { Width = 10, Height = 10 };
        for (int y = 1; y <= 10; y++)
            world.Walls.Add((5, y, 1)); // east 8 to 10
        var picker = new WorldPicker(world);
        PickRay Down(double slope)
        {
            double h = Math.Sqrt(1 + slope * slope);
            return new PickRay(PickFixture.CentreOf(2), PickFixture.CentreOf(5), 4.0, 1, 1 / h, 0, -slope / h, 30);
        }
        // Over the wall's cell at 2.25 m, down to 2 m inside it: its top.
        PickHit top = picker.Pick(Down(0.35), exclude: 1);
        Assert.Equal(PickSurface.Wall, top.Surface);
        Assert.Equal((5, 5), (top.X, top.Y));
        Assert.Equal(2.0, top.HitUp, 6);
        // Still 2.25 m up when it leaves the cell: over the wall to the floor beyond.
        PickHit over = picker.Pick(Down(0.25), exclude: 1);
        Assert.Equal(PickSurface.Floor, over.Surface);
        Assert.Equal((10, 5), (over.X, over.Y));
        // At the eye's height the wall is a face, as before.
        Assert.Equal(PickSurface.Wall, picker.Pick(PickFixture.Look(3, 5, 1, 0), exclude: 1).Surface);
    }

    [Fact]
    public void WithTheTRayOnAFlatThingInAWallCellIsPickedThroughTheWall()
    {
        // DV356: a visible pipe mapped into the wall (5, 5) lies flat on the cell's floor, under the wall's model; a grille there is no flat thing
        var world = new PickFixture { Width = 10, Height = 10 };
        world.Walls.Add((5, 5, 1));
        world.AddStatic(PickShape.FlatPicture(30, PickSurface.StaticProp, 5, 5, 1, PickFixture.CentreOf(5), PickFixture.CentreOf(5), 0.02,
            SpriteRect.OfFlat(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0));
        world.AddPiece(31, RenderKind.Grille, 5, 5, ByondDir.North);
        var picker = new WorldPicker(world);
        // From 4 m up over (3, 5), down into the wall's cell: its top at 2 m, its floor at 9.25 m east (inside the cell, 8 to 10)
        double slope = 4.0 / (9.25 - PickFixture.CentreOf(3));
        double h = Math.Sqrt(1 + slope * slope);
        var down = new PickRay(PickFixture.CentreOf(3), PickFixture.CentreOf(5), 4.0, 1, 1 / h, 0, -slope / h, 30);
        Assert.Equal(PickSurface.Wall, picker.Pick(down, exclude: 1).Surface);
        picker.SeeIntoWalls = true;
        PickHit pipe = picker.Pick(down, exclude: 1);
        Assert.Equal(TargetKind.Entity, pipe.Kind);
        Assert.Equal(30, pipe.Id);
        // At eye height the ray leaves the cell long before the floor: the wall face, not the grille
        Assert.Equal(PickSurface.Wall, picker.Pick(PickFixture.Look(3, 5, 1, 0), exclude: 1).Surface);
    }

    [Fact]
    public void TheCeilingIsAHitOnlyWhereThereIsOne()
    {
        var world = new PickFixture();
        world.NoCeiling.Add((5, 3, 1));
        var picker = new WorldPicker(world);
        PickHit up = picker.Pick(PickFixture.Look(3, 3, 1, 0, 45), exclude: 1);
        Assert.Equal(PickSurface.Ceiling, up.Surface);
        Assert.Equal((3, 3), (up.X, up.Y)); // the ceiling is 0.8 m above the eye: 0.8 m east, still in the eye's tile
        Assert.Equal(2.0, up.HitUp, 6);
        PickHit gap = picker.Pick(PickFixture.Look(4, 3, 1, 0, 24), exclude: 1); // 0.8 m up in 1.8 m east: the cell (5, 3)
        Assert.False(gap.IsHit); // the ceiling cell over (5, 3) is open to space
    }

    [Fact]
    public void EntitiesOnlyDropsTheCellsButKeepsTheEntities()
    {
        var world = new PickFixture();
        world.Moving.Add(PickFixture.Mob(10, 5, 3));
        var picker = new WorldPicker(world);
        Assert.False(picker.Pick(PickFixture.Look(3, 3, 1, 0, -45), exclude: 1, entitiesOnly: true).IsHit);
        Assert.Equal(10, picker.Pick(PickFixture.Look(3, 3, 1, 0), exclude: 1, entitiesOnly: true).Id);
    }

    [Fact]
    public void TheOrdinaryRangeIsFourTilesAndThrowModeHasFourteenMetres()
    {
        var world = new PickFixture();
        world.Moving.Add(PickFixture.Mob(10, 8, 3)); // 10 m from the eye
        var picker = new WorldPicker(world);
        Assert.False(picker.Pick(PickFixture.Look(3, 3, 1, 0), exclude: 1).IsHit);
        Assert.Equal(10, picker.PickThrow(PickFixture.Look(3, 3, 1, 0), exclude: 1).Id);
        // With nothing in the way a throw aimed past the room still names a cell: the floor where the view meets it, or the cell at the range.
        PickHit floor = picker.PickThrow(PickFixture.Look(3, 5, 0, 1, -10), exclude: 1);
        Assert.Equal(TargetKind.Turf, floor.Kind);
        PickHit far = picker.PickThrow(PickFixture.Look(1, 5, 1, 0, 0), exclude: 1);
        Assert.Equal(TargetKind.Turf, far.Kind);
        Assert.Equal(PickFixture.CentreOf(1) + WorldPicker.ThrowRange, far.HitEast, 6);
    }

    [Fact]
    public void AClickIntoOpenSpaceOrDownALongCorridorStillLandsOnATurfInView()
    {
        // The space play test (2026-10-15): looking out into space (no ceiling, the floor too far away for the 4-tile pick) a click hit nothing
        // and was never sent, so the extinguisher could not be sprayed (nor push its user away) in space; BYOND's screen always has a turf
        // under the mouse.
        var world = new PickFixture { Width = 20, Height = 10 };
        for (int x = 1; x <= 20; x++)
            for (int y = 1; y <= 10; y++)
                world.NoCeiling.Add((x, y, 1));
        var picker = new WorldPicker(world);
        PickRay level = PickFixture.Look(2, 5, 1, 0);
        Assert.False(picker.Pick(level, exclude: 1).IsHit);
        PickHit space = picker.PickInView(level, exclude: 1);
        Assert.Equal(TargetKind.Turf, space.Kind);
        Assert.Equal((2 + 7, 5), (space.X, space.Y)); // the view's 7 tiles along the look
        Assert.Equal(PickFixture.CentreOf(2) + WorldPicker.ViewRange, space.HitEast, 6);
        PickHit up = picker.PickInView(PickFixture.Look(2, 5, 1, 0, 30), exclude: 1);
        Assert.Equal(TargetKind.Turf, up.Kind); // looking up into space: no ceiling there, still a turf ahead
        Assert.True(up.X > 2 && up.Y == 5);
        // Slightly down a long corridor: the floor where the view meets it, past the ordinary range.
        PickRay down = PickFixture.Look(2, 5, 1, 0, -6);
        Assert.False(picker.Pick(down, exclude: 1).IsHit);
        PickHit floor = picker.PickInView(down, exclude: 1);
        Assert.Equal((PickSurface.Floor, TargetKind.Turf, 5), (floor.Surface, floor.Kind, floor.Y));
        Assert.Equal(2 + 6, floor.X); // 1.2 m / tan 6 degrees = 11.4 m: the sixth tile ahead
        // Something within the view range is still what is clicked.
        world.Moving.Add(PickFixture.Mob(10, 7, 5));
        Assert.Equal(10, picker.PickInView(level, exclude: 1).Id);
    }

    [Fact]
    public void TheReachMirrorIsTheOwnTileAndItsNeighbours()
    {
        var near = new PickHit(PickSurface.Floor, TargetKind.Turf, 0, 4, 4, 1, 1, 0, 0, 0, 1, 1);
        var far = near with { X = 6 };
        var up = near with { Z = 2 };
        Assert.True(WorldPicker.InReach(3, 3, 1, near));
        Assert.False(WorldPicker.InReach(3, 3, 1, far));
        Assert.False(WorldPicker.InReach(3, 3, 1, up));
        Assert.True(WorldPicker.InReach(3, 3, 1, up, reachesUp: true)); // DV425: under a hole the level above is in reach
        Assert.False(WorldPicker.InReach(3, 3, 1, far with { Z = 2 }, reachesUp: true));
        Assert.False(WorldPicker.InReach(3, 3, 1, PickHit.None));
    }

    [Fact]
    public void AHeldItemsLookUpThroughTheOpenCeilingPicksTheLampAboveNotTheEmptyCeiling()
    {
        // A tall room: no ceiling over row 3 of level 1, open space over it on level 2; a lamp hangs high on level 2's tile (4, 3).
        var world = new PickFixture { Levels = 2 };
        for (int x = 2; x <= 4; x++)
        {
            world.NoCeiling.Add((x, 3, 1));
            world.Open.Add((x, 3, 2));
        }
        world.AddStatic(PickShape.BoxOf(40, PickSurface.StaticProp, 4, 3, 2, 6.6, 4.4, 1.2, 7.9, 5.6, 1.9, 2));
        double pitch = 33 * Math.PI / 180;
        var ray = new PickRay(3, 5, Eye, 1, Math.Cos(pitch), 0, Math.Sin(pitch), WorldPicker.DefaultRange);
        var picker = new WorldPicker(world) { PickEmptyCeilings = true, EmptyCeilingsYield = true };
        PickHit lamp = picker.Pick(ray, 0);
        Assert.Equal(40L, lamp.Id);
        Assert.Equal((4, 3, 2), (lamp.X, lamp.Y, lamp.Z));
        Assert.False(WorldPicker.InReach(2, 3, 1, lamp, picker.ReachesUp(2, 3, 1, lamp))); // a bare arm does not get a lamp over open space (DV425)

        picker.EmptyCeilingsYield = false; // Alt asks for the ceiling itself
        Assert.Equal(PickSurface.Ceiling, picker.Pick(ray, 0).Surface);

        world.Static.Clear(); // nothing behind it: the empty ceiling is still built from below
        picker.EmptyCeilingsYield = true;
        PickHit ceiling = picker.Pick(ray, 0);
        Assert.Equal(PickSurface.Ceiling, ceiling.Surface);
        Assert.Equal(1, ceiling.Z);
    }

    [Fact]
    public void TheReachGoesUpOnlyToAFloorNotIntoOpenSpace()
    {
        // A tall room: (3, 3, 1) has open space over it, so has (4, 4, 2) where a lamp hangs; (4, 3, 2) is the upper floor at the hole's edge.
        var world = new PickFixture { Levels = 2 };
        world.NoCeiling.Add((3, 3, 1));
        world.Open.Add((3, 3, 2));
        world.Open.Add((4, 4, 2));
        var picker = new WorldPicker(world);
        var edge = new PickHit(PickSurface.Floor, TargetKind.Entity, 9, 4, 3, 2, 1, 0, 0, 0, 1, 1);
        var lamp = edge with { Y = 4 };
        Assert.True(picker.ReachesUp(3, 3, 1, edge));
        Assert.False(picker.ReachesUp(3, 3, 1, lamp));
        Assert.False(picker.ReachesUp(2, 2, 1, edge)); // under a ceiling: no reach up at all
    }

    [Fact]
    public void ALyingMobIsAFlatPictureOnTheFloor()
    {
        var world = new PickFixture();
        SpriteRect rect = SpriteRect.OfFlat(32, 32, 0, 0);
        world.Moving.Add(PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, PickFixture.CentreOf(4), PickFixture.CentreOf(3), 0.02, rect, Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0));
        var picker = new WorldPicker(world);
        PickRay down = PickFixture.RayTo(3, 3, PickFixture.CentreOf(4) + 0.52, PickFixture.CentreOf(3) + 0.27, 0.02);
        PickHit hit = picker.Pick(down, exclude: 1);
        Assert.Equal(PickSurface.Billboard, hit.Surface);
        Assert.Equal(10, hit.Id);
        Assert.Equal((25, 21), (hit.IconX, hit.IconY)); // 0.52 m east of the middle is 8.3 pixels past 16 (pixel 25); 0.27 m north 4.3 pixels past 16 (21)
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(Math.PI / 2)]
    public void FlatPatientPicksBothEndsAboveTheTable(double yaw)
    {
        var world = new PickFixture();
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(3);
        const double tableTop = 0.75, depth = 0.075, patientHeight = tableTop + FloorLayers.BaseLift + depth;
        world.AddStatic(PickShape.BoxOf(20, PickSurface.Piece, 4, 3, 1, east - 0.9, north - 0.5, 0, east + 0.9, north + 0.5, tableTop, WorldScale.WallHeight));
        SpriteRect rect = SpriteRect.OfFlat(32, 32, 0, 0);
        world.Moving.Add(PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, east, north, patientHeight - depth,
            rect, Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0, yaw, depth));
        var picker = new WorldPicker(world);

        double c = Math.Cos(yaw), s = Math.Sin(yaw);
        PickHit firstEnd = picker.Pick(PickFixture.RayTo(3, 3, east - 0.52 * c - 0.03 * s, north - 0.52 * s + 0.03 * c, patientHeight), exclude: 1);
        PickHit secondEnd = picker.Pick(PickFixture.RayTo(5, 3, east + 0.52 * c - 0.03 * s, north + 0.52 * s + 0.03 * c, patientHeight), exclude: 1);
        Assert.Equal((10L, 8, 17), (firstEnd.Id, firstEnd.IconX, firstEnd.IconY));
        Assert.Equal((10L, 25, 17), (secondEnd.Id, secondEnd.IconX, secondEnd.IconY));
    }

    [Fact]
    public void RotatedPatientSilhouetteCanBePickedFromMattressHeight()
    {
        Raster body = Raster.Solid(32, 32, 0);
        body.Pixels[(15 * 32 + 7) * 4 + 3] = 255;
        var rect = SpriteRect.OfFlat(32, 32, 0, 0);
        var shape = PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, 0, 0, 0.75, rect, body, 0, 0, Math.PI / 2, 0.075);

        var side = new PickRay(-0.03125, -2, 0.80, 1, 0, 1, 0, 5);
        Assert.True(shape.TryHit(side, 5, out _, out _, out _, out _, out byte x, out byte y));
        Assert.Equal(((byte)8, (byte)17), (x, y));
        Assert.False(shape.TryHit(side with { OriginUp = 0.85 }, 5, out _, out _, out _, out _, out _, out _));
        Assert.False(shape.TryHit(side with { OriginEast = 0.03125 }, 5, out _, out _, out _, out _, out _, out _));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SpriteDepthUsesTheSameCapAndExposedEdgePixelsAcrossPoses(bool flat)
    {
        Raster image = Raster.Solid(32, 32, 0);
        image.Pixels[(10 * 32 + 8) * 4 + 3] = 255;
        image.Pixels[(11 * 32 + 8) * 4 + 3] = 100;
        SpriteRect rect = SpriteRect.OfFlat(32, 32, 0, 0);
        PickShape shape = flat
            ? PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, 0, 0, 0, rect, image, 0, 0, depth: 0.075)
            : PickShape.StandingPicture(10, PickSurface.Billboard, 4, 3, 1, 0, 0, 0, rect, image, 0, 0);
        shape.SpriteDepth = 0.075;
        shape.SpriteBlended = true;

        const double x = -0.46875, head = 0.34375, partial = 0.28125, gap = 0.21875;
        PickRay Cap(double y) => flat
            ? new PickRay(x, y, 2, 1, 0, 0, -1, 5)
            : new PickRay(x, -2, y, 1, 0, 1, 0, 5, RightEast: 1);
        PickRay Side(double y) => flat
            ? new PickRay(-2, y, 0.035, 1, 1, 0, 0, 5)
            : new PickRay(-2, -0.035, y, 1, 1, 0, 0, 5, RightEast: 1);

        Assert.True(shape.TryHit(Cap(head), 5, out double cap, out _, out _, out _, out byte cx, out byte cy));
        Assert.Equal(1.925, cap, 6);
        Assert.Equal(((byte)9, (byte)22), (cx, cy));
        Assert.True(shape.TryHit(Side(head), 5, out double edge, out _, out _, out _, out byte sx, out byte sy));
        Assert.Equal((cx, cy), (sx, sy));
        Assert.False(shape.TryHit(Side(head), edge - 0.01, out _, out _, out _, out _, out _, out _));
        Assert.True(shape.TryHit(Cap(partial), 5, out _, out _, out _, out _, out _, out _));
        Assert.False(shape.TryHit(Side(partial), 5, out _, out _, out _, out _, out _, out _));
        image.Pixels[(11 * 32 + 8) * 4 + 3] = BillboardMath.SpriteEdgeAlpha;
        Assert.True(shape.TryHit(Side(partial), 5, out _, out _, out _, out _, out sx, out sy));
        Assert.Equal(((byte)9, (byte)21), (sx, sy));
        Assert.False(shape.TryHit(Cap(gap), 5, out _, out _, out _, out _, out _, out _));
        Assert.False(shape.TryHit(Side(gap), 5, out _, out _, out _, out _, out _, out _));
    }

    [Fact]
    public void MovingLungeUsesTheSpinOnlyEdgeWhenTheWalkIsSwaying()
    {
        Raster image = Raster.Solid(32, 32, 0);
        image.Pixels[(10 * 32 + 8) * 4 + 3] = 255;
        var rect = new SpriteRect(-1, 1, 0, 2, SpriteRect.MetresPerPixel);
        PickShape shape = PickShape.StandingPicture(10, PickSurface.Billboard, 4, 3, 1, 0, 0, 0, rect, image, 0, 0);
        shape.SpriteDepth = 0.075;
        const double spin = 0.08;
        double c = Math.Cos(spin), s = Math.Sin(spin);
        shape.SpriteTransform = Affine.Translate(0, -1).Then(new Affine(c, -s, 0, s, c, 0)).Then(Affine.Translate(0, 1));
        (double east, double up) = shape.SpriteTransform.Apply(-0.4395, 1.34375);
        var ray = new PickRay(east, -2, up, 1, 0, 1, 0, 5, RightEast: 1);

        Assert.True(shape.TryHit(ray, 5, out _, out _, out _, out _, out byte x, out byte y));
        Assert.Equal(((byte)9, (byte)22), (x, y));

        // The spin material does not apply this ordinary run sway.
        shape.SpriteSway = 0.025725;
        Assert.False(shape.TryHit(ray, 5, out _, out _, out _, out _, out _, out _));
    }

    [Fact]
    public void HumanPoseLeavesOtherMobsAndHelpersAlone()
    {
        const string human = "/mob/living/carbon/human";
        Assert.True(PlayerSpritePose.IsHuman(human, 0));
        Assert.True(PlayerSpritePose.IsHuman(human + "/species/lizard", PostureBits.Lying));
        Assert.False(PlayerSpritePose.IsHuman(human, PostureBits.Incorporeal));
        Assert.False(PlayerSpritePose.IsHuman(human, 0, PostureBits.Incorporeal)); // local prediction omits noclip
        Assert.False(PlayerSpritePose.IsHuman(human + "oid", 0));
        Assert.False(PlayerSpritePose.IsHuman("/mob/living/carbon/alien", 0));
        Assert.False(PlayerSpritePose.IsHuman("/obj/item", 0));
        Assert.False(PlayerSpritePose.IsHuman(null, 0));
    }

    [Theory]
    [InlineData(3)] // clear ground
    [InlineData(4)] // the neighbouring tray
    public void TheDrawnFlightSkipsSupportUntilLanding(int tile)
    {
        const string human = "/mob/living/carbon/human";
        byte lying = PostureBits.Encode(true, 90);
        var pose = new RenderPose(tile, 5, 1, 0, 0, lying, Rise: 0.6f);
        var moving = new FlightArc(12, 3, 5, 1, 4, 1, 0, 1, 2);
        FlightArc landed = FlightArc.Rest(14, tile, 5, 1, 0);
        // The newest snapshot may already contain a rest point while the renderer still samples the throw.
        var state = new EntityState { X = tile, Y = 5, Z = 1, Posture = lying, Flight = landed };
        Assert.Null(PlayerSpritePose.SupportCell(human, state, pose, moving));
        Assert.Null(PlayerSpritePose.SupportCell(human, state, pose, landed));
        pose = pose with { Rise = 0 };
        Assert.Null(PlayerSpritePose.SupportCell(human, state, pose, moving));
        Assert.Equal((tile, 5, 1), PlayerSpritePose.SupportCell(human, state, pose, landed).Value);
        Assert.Equal((tile, 5, 1), PlayerSpritePose.SupportCell(human, state, pose, FlightArc.None).Value);
        Assert.Null(PlayerSpritePose.SupportCell(human, state with { Posture = PostureBits.Incorporeal }, pose, landed));
    }

    [Fact]
    public void TheBuckledPatientFollowsTheStretcherBeforeCrossingTheTileBoundary()
    {
        const string human = "/mob/living/carbon/human";
        var patient = new EntityState { X = 5, Y = 3, Z = 1, Posture = PostureBits.Encode(true, 270, buckled: true) };
        var pose = new RenderPose(4.25f, 3, 1, 0, 0, PostureBits.Encode(true, 270));
        Assert.Equal((5, 3, 1), PlayerSpritePose.SupportCell(human, patient, pose, FlightArc.None).Value);
        Assert.Null(PlayerSpritePose.SupportCell(human, patient, pose with { Posture = 0 }, FlightArc.None));
    }

    [Fact]
    public void TheOrbitRestoresStandingLeadAndKeepsThePlayersOffsets()
    {
        var offset = (X: .25f, Y: -.2f, Z: .4f);
        (float Ahead, float Height, float Shoulder) Target(float down, ProneOrbit? body)
            => OrbitFraming.Target(down, body, offset, 0, WorldScale.DefaultWallHeight);
        var standing = Target(.7f, null);
        Assert.Equal((1.5f + offset.Z, .6f + offset.Y, offset.X), standing);
        var patient = new ProneOrbit(.55f, 0f, (.725f, .4f), .09f);
        var bed = Target(.7f, patient);
        Assert.Equal((offset.Z, .24f + offset.Y, offset.X), bed);
        var endOn = OrbitFraming.Target(.7f, patient, offset, MathF.PI / 2, WorldScale.DefaultWallHeight);
        Assert.True(endOn.Ahead < bed.Ahead);
        var floor = Target(.7f, patient with { Support = 0f });
        Assert.True(floor.Height > OrbitFraming.Probe); // the first collision sample still clears the floor
        Assert.Equal(standing, Target(.7f, null));
        Assert.Equal(1.6f + offset.Y, Target(0f, null).Height);
        Assert.Equal(offset.Z, Target(OrbitFraming.MaxDown, null).Ahead);
        Assert.Equal(0f, Target(OrbitFraming.MaxDown, patient).Shoulder);
    }

    [Fact]
    public void TheProneOrbitRetractsTheCombinedOriginAtADiagonalWall()
    {
        var patient = new ProneOrbit(0f, MathF.PI / 2, (.725f, .4f), .079f);
        var target = OrbitFraming.Target(.7f, patient, (.4f, -.1f, 0f), 0f, WorldScale.DefaultWallHeight);
        const float wall = .5f;
        float towardWall = target.Shoulder * .5f - target.Ahead * MathF.Sqrt(.75f);
        bool Blocked(float fraction) => towardWall * fraction + OrbitFraming.Probe >= wall;
        Assert.True((target.Shoulder + OrbitFraming.Probe) * .5f < wall); // shoulder alone clears it
        Assert.True(Blocked(1f));
        float fraction = OrbitFraming.ClearFraction(Blocked);
        Assert.True(fraction > 0f);
        Assert.False(Blocked(fraction));
        Assert.True(wall - fraction * towardWall >= OrbitFraming.Probe);
        Assert.Equal(0f, OrbitFraming.ClearFraction(_ => true));
    }

    [Theory]
    [InlineData("station_bed", .55f, .625f)]
    [InlineData("emergency_stretcher", .76f, .835f)]
    public void APatientClearsTheSheetAndPillowWithoutRaisingOtherPoses(string model, float mattress, float pillow)
    {
        float bottom = mattress + PlayerSpritePose.Clearance(model);
        Assert.InRange(bottom - (mattress + .005f), .009f, .011f);
        Assert.InRange(bottom + .075f - pillow, .014f, .016f);
        Assert.Equal(FloorLayers.BaseLift, PlayerSpritePose.Clearance(null));
        Assert.Equal(FloorLayers.BaseLift, PlayerSpritePose.Clearance("morgue_tray"));
        Assert.Equal(FloorLayers.BaseLift, PlayerSpritePose.Clearance("operating_table"));
    }

    [Theory]
    [InlineData(null, 0f)]
    [InlineData("station_bed", .55f)]
    [InlineData("emergency_stretcher", .76f)]
    public void TheProneOrbitFramesTheOccupiedPixelsUnderALowCeiling(string model, float support)
    {
        // A 29-pixel patient with asymmetric padding, wider at the shoulders.
        var image = Raster.Solid(32, 32, 0);
        for (int x = 1; x <= 29; x++)
        {
            int half = x < 12 ? 4 : x < 22 ? 8 : 5;
            for (int y = 14 - half; y < 14 + half; y++)
                image.Set(x, y, uint.MaxValue);
        }
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(WorldScale.MobScale);
        var centre = PlayerSpritePose.Centre(image, rect, out var halfSize);
        Assert.Equal(.725f, halfSize.Length, 5);
        Assert.Equal(.4f, halfSize.Width, 5);
        double bottom = PlayerSpritePose.Clearance(model), top = bottom + .075;
        for (int degrees = -90; degrees <= 90; degrees += 5)
        {
            // Sweep between the ends. Use the actual occupied edges independently of the framing bounds.
            float angle = degrees * MathF.PI / 180f;
            double c = Math.Cos(angle), s = Math.Sin(angle);
            double near = double.PositiveInfinity, far = double.NegativeInfinity;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if ((image.Get(x, y) & 255) != 0)
                    {
                        double u = rect.Left + (x + .5) * rect.PixelSize - centre.X;
                        double v = rect.Top - (y + .5) * rect.PixelSize - centre.Y;
                        double half = (Math.Abs(c) + Math.Abs(s)) * rect.PixelSize / 2;
                        near = Math.Min(near, u * s + v * c - half);
                        far = Math.Max(far, u * s + v * c + half);
                    }
            bool axial = degrees % 90 == 0;
            if (axial)
            {
                Assert.Equal(angle == 0 ? .4 : .725, far, 5);
                Assert.Equal(-near, far, 5);
            }
            if (degrees == -60)
                Assert.Equal(-(.725 * Math.Sqrt(.75) + .25 * .5), near, 5);
            var shape = PickShape.FlatPicture(10, PickSurface.Billboard, 0, 0, 1,
                -centre.X * c + centre.Y * s, -centre.X * s - centre.Y * c, support + bottom, rect, image, 0, 0, angle, .075);
            foreach (float zoom in new[] { 2.6f, 3.6f })
            {
                // On the stretcher the next probe hits the ceiling between these two pitches.
                CheckView(angle, near, far, shape, zoom, 1.1f);
                CheckView(angle, near, far, shape, zoom, 1.125f);
                if (axial)
                {
                    CheckView(angle, near, far, shape, zoom, .4f);
                    CheckView(angle, near, far, shape, zoom, .7f);
                    CheckView(angle, near, far, shape, zoom, OrbitFraming.MaxDown);
                }
            }
        }

        void CheckView(float angle, double near, double far, PickShape shape, float zoom, float down)
        {
            var patient = new ProneOrbit(support, angle, halfSize, (float)top);
            var target = OrbitFraming.Target(down, patient, (.4f, -.1f, 0f), 0f, WorldScale.DefaultWallHeight);
            double sin = Math.Sin(down), cos = Math.Cos(down);
            // Match the rig's last clear probe below the ceiling. With no forward lead the march starts at zero.
            float reach = zoom;
            for (float d = 0; d <= zoom; d += OrbitFraming.ProbeStep)
                if (support + target.Height + d * (float)sin + OrbitFraming.Probe >= WorldScale.DefaultWallHeight)
                {
                    reach = d - OrbitFraming.ProbeStep;
                    break;
                }
            double north = target.Ahead - reach * cos, up = target.Height + reach * sin;
            if (model == "emergency_stretcher" && (down == 1.1f || down == 1.125f))
                Assert.Equal(down == 1.1f ? 1f : .9f, reach, 5);
            double ScreenY(double forward, double height)
            {
                double depth = (forward - north) * cos + (up - height) * sin;
                return .5 + ((up - height) * cos - (forward - north) * sin) / (2 * depth * Math.Tan(75 * Math.PI / 360));
            }
            Assert.InRange(ScreenY(0, top), angle == 0 ? .48 : .37, .59);
            // Nearly vertical over the stretcher the 1.45 m picture needs almost the entire 75 degree view.
            double lowest = angle == 0 ? .85 : down == OrbitFraming.MaxDown ? 1 : down > 1.1f ? .97 : .90;
            foreach (double edge in new[] { near, far })
                foreach (double height in new[] { bottom, top })
                    Assert.InRange(ScreenY(edge, height), 0d, lowest);
            // A pointer ray to the torso still intersects the raised picture from the offset shoulder.
            double length = Math.Sqrt(target.Shoulder * target.Shoulder + north * north + (up - top) * (up - top));
            var ray = new PickRay(target.Shoulder, north, support + up, 1, -target.Shoulder / length, -north / length, (top - up) / length, 5);
            Assert.True(shape.TryHit(ray, 5, out double hit, out _, out _, out _, out _, out _));
            Assert.Equal(length, hit, 5);
        }
    }

    [Fact]
    public void GlassUsesTheHorizontalTopAndYawThenRestoresTheStandingCard()
    {
        const float yaw = MathF.PI / 2, facing = .29f, depth = .075f, support = .75f;
        var plane = PlayerSpritePose.ReflectionPlane(support, facing, true, yaw, depth);
        Assert.Equal((support + depth, yaw, 2f), plane);
        var frame = Raster.Solid(32, 32, 0);
        frame.Pixels[(10 * 32 + 8) * 4 + 3] = 255;
        PickShape shape = PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, 0, 0, support,
            SpriteRect.OfFlat(32, 32, 0, 0), frame, 0, 0, yaw, depth);
        var reflected = new PickRay(1.65625, -.46875, plane.Height + 1.5, 1, -.8, 0, -.6, 6);
        Assert.True(shape.TryHit(reflected, 6, out double t, out _, out _, out _, out byte x, out byte y));
        Assert.Equal((plane.Height - reflected.OriginUp) / reflected.DirUp, t, 5);
        Assert.Equal(((byte)9, (byte)22), (x, y));
        Assert.Equal((0f, facing, 1f), PlayerSpritePose.ReflectionPlane(0, facing, false, yaw, depth));
    }

    [Fact]
    public void TheGlassShaderKeepsBothPlaneIntersections()
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        string shader = File.ReadAllText(Path.Combine(dir, "godot", "shaders", "self_reflection.gdshaderinc"));
        Assert.Contains("anomaly_self_at.w > 1.5", shader);
        Assert.Contains("(at.y - o.y) / d.y", shader);
        Assert.Contains("dot(delta, vec2(cy, -sy))", shader);
        Assert.Contains("dot(delta, vec2(-sy, -cy))", shader);
        Assert.Contains("hit.y - at.y", shader);
    }

    [Theory]
    [InlineData("station_bed", 0)]
    [InlineData("operating_table", 0)]
    [InlineData("emergency_stretcher", 2)]
    [InlineData("morgue_tray", 1)]
    [InlineData("stasis", 1)]
    public void EitherLyingAnglePutsTheHeadAtTheSameSupportEnd(string model, int quarterTurns)
    {
        const float modelYaw = 0.38f;
        float expected = modelYaw + quarterTurns * MathF.PI / 2;
        foreach (int angle in new[] { 90, 270 })
        {
            byte posture = PostureBits.Encode(true, angle);
            float yaw = PlayerSpritePose.Yaw(posture, 64, model, modelYaw);
            Assert.Equal(expected, yaw - (angle == 270 ? MathF.PI : 0f), 5);
            // On open ground the same player faces east, independent of the previous support.
            Assert.Equal(angle == 270 ? MathF.PI : 0f, PlayerSpritePose.Yaw(posture, 64, null, modelYaw), 5);
        }
    }

    [Theory]
    [InlineData(ByondDir.North, 0.0, -1.0)]
    [InlineData(ByondDir.East, -1.0, 0.0)]
    [InlineData(ByondDir.South, 0.0, 1.0)]
    [InlineData(ByondDir.West, 1.0, 0.0)]
    public void ASupportedPatientOnAStasisBedHasHisHeadAtTheHeadrestForEveryDir(byte dir, double east, double north)
    {
        // the headrest is the model's -Z end (ModelTests); the renderer turns the model with Basis(Up, yaw), which carries -Z to (-sin yaw, 0, -cos yaw),
        // so the head's compass way is east = -sin yaw and north = cos yaw: for a dir, yaw is DirYaw(dir) - DirYaw(South)
        ModelCatalog catalog = ModelCatalog.Parse(File.ReadAllText(ModelCatalog.Locate()!));
        ModelEntry stasis = catalog.Find("icons/obj/machines/stasis.dmi", "stasis");
        float yaw = ModelRules.Choose(stasis, "stasis", dir, 0)[0].Yaw;
        (double headEast, double headNorth) = PlayerSpritePose.HeadWay(PlayerSpritePose.HeadYaw(0, "stasis", yaw));
        Assert.Equal(east, headEast, 5);
        Assert.Equal(north, headNorth, 5);
    }

    [Fact]
    public void TheBodyCentreIgnoresClearPaddingAndRespectsScale()
    {
        var body = Raster.Solid(32, 32, 0);
        body.Pixels[(10 * 32 + 8) * 4 + 3] = 255;
        body.Pixels[(13 * 32 + 11) * 4 + 3] = 255;
        var rect = SpriteRect.OfFlat(32, 32, 0, 0).Times(0.5);
        Assert.Equal((-0.1875f, 0.125f), PlayerSpritePose.Centre(body, rect));
    }

    [Fact]
    public void TheMaskStillSelectsNarrowGapsAndAbsentZonesButLeavesClearSpaceAlone()
    {
        Raster image = Raster.Solid(32, 32, 0);
        Raster mask = Raster.Solid(32, 32, 0);
        foreach (int col in new[] { 8, 10 })
            image.Pixels[(10 * 32 + col) * 4 + 3] = mask.Pixels[(10 * 32 + col) * 4 + 3] = 255;
        mask.Pixels[(10 * 32 + 20) * 4 + 3] = 255; // BodyZoneAim also marks an absent limb's zone.
        PickShape shape = PickShape.FlatPicture(10, PickSurface.Billboard, 4, 3, 1, 0, 0, 0,
            SpriteRect.OfFlat(32, 32, 0, 0), image, 0, 0, depth: 0.075);
        PickRay At(int col) => new((col + .5) / 16 - 1, .34375, 2, 1, 0, 0, -1, 5);
        Assert.False(shape.TryHit(At(9), 5, out _, out _, out _, out _, out _, out _));
        shape.HitMask = mask;
        Assert.True(shape.TryHit(At(9), 5, out _, out _, out _, out _, out byte x, out byte y));
        Assert.Equal(((byte)9, (byte)22), (x, y));
        Assert.True(shape.TryHit(At(20), 5, out _, out _, out _, out _, out x, out _));
        Assert.Equal((byte)21, x);
        Assert.False(shape.TryHit(At(15), 5, out _, out _, out _, out _, out _, out _));
        shape.SpriteOpacity = 0;
        Assert.False(shape.TryHit(At(8), 5, out _, out _, out _, out _, out _, out _));
    }

    [Fact]
    public void PieceBoxesTurnWithTheirFace()
    {
        var airlock = new Placed(1, PlacedKind.Piece, RenderKind.Airlock, 1, 1, 1, 0, ByondDir.North, 0f, 0f, 0f, default, default, null);
        PieceBox along = Assert.Single(PieceBoxes.For(airlock, 2.0, open: false));
        Assert.Equal(1.0, along.MaxEast, 6); // the plane runs along x
        Assert.True(along.MaxNorth <= 0.15);
        PieceBox turned = Assert.Single(PieceBoxes.For(airlock with { Face = ByondDir.East }, 2.0, open: false));
        Assert.Equal(1.0, turned.MaxNorth, 6); // along y
        Assert.True(turned.MaxEast <= 0.15);
        Assert.Equal(2, PieceBoxes.For(airlock, 2.0, open: true).Count);
        // an open pod door is picked by the lip it leaves under the ceiling
        PieceBox lip = Assert.Single(PieceBoxes.For(airlock with { Shape = RenderKind.PodDoor }, 2.0, open: true));
        Assert.Equal(2.0 - WorldGeometry.PodDoorLip, lip.MinUp, 3);
        Assert.Equal(2.0, lip.MaxUp, 3);
        // A directional window stands on its face's edge: on the north side it is north of the tile centre.
        var window = airlock with { Shape = RenderKind.DirectionalWindow };
        Assert.True(PieceBoxes.For(window, 2.0, false)[0].MinNorth > 0.8);
        Assert.True(PieceBoxes.For(window with { Face = ByondDir.West }, 2.0, false)[0].MaxEast < -0.8);
    }

    [Fact]
    public void ATwoTileDoorIsPickedOnBothItsTiles()
    {
        PieceBox east = Assert.Single(PieceBoxes.TwoTileDoor(2.0, open: false, spansNorth: false));
        Assert.Equal((-1.0, 3.0), (east.MinEast, east.MaxEast));
        Assert.True(east.MaxNorth <= 0.15);
        PieceBox north = Assert.Single(PieceBoxes.TwoTileDoor(2.0, open: false, spansNorth: true));
        Assert.Equal((-1.0, 3.0), (north.MinNorth, north.MaxNorth));
        Assert.True(north.MaxEast <= 0.15);
        // open, only the far ends of the doorway are left, none where its two tiles meet
        List<PieceBox> open = PieceBoxes.TwoTileDoor(2.0, open: true, spansNorth: false);
        Assert.Equal(2, open.Count);
        Assert.DoesNotContain(open, b => b.MinEast < 2.5 && b.MaxEast > -0.5);
    }

    [Fact]
    public void ALampIsPickedOnItsWallFaceAtItsHeightAndSize()
    {
        // D142 (the owner's play test 2026-10-14: a lamp could not be aimed at, so its tube could not be taken out). A small bulb on the
        // north wall, 1.85 m up, its box scaled to a 0.2 m wide picture and moved 0.3 m east by its pixel_x.
        var lamp = new Placed(7, PlacedKind.Piece, RenderKind.LightFixture, 1, 1, 1, ByondDir.North, ByondDir.North, 1.85f, 0.3f, 0f, default, default, null);
        PieceBox box = PieceBoxes.Lamp(lamp, 0.1, 0.12);
        Assert.Equal(1.0, box.MaxNorth, 6); // against the wall face
        Assert.True(box.MinNorth > 0.7 && box.MinNorth < 0.85);
        Assert.Equal(0.2, box.MinEast, 6); // 0.3 east, half width 0.1
        Assert.Equal(0.4, box.MaxEast, 6);
        Assert.Equal(1.73, box.MinUp, 6);
        Assert.Equal(1.97, box.MaxUp, 6);
        // On the west wall it runs along the wall (north), is never thinner than the slab minimum and moves north by its pixel_x.
        PieceBox west = PieceBoxes.Lamp(lamp with { Face = ByondDir.West }, 0.02, 0.02);
        Assert.Equal(-1.0, west.MinEast, 6);
        Assert.Equal(0.3 - PieceBoxes.MinHalfThickness, west.MinNorth, 6);
        Assert.Equal(1.85 + PieceBoxes.MinHalfThickness, west.MaxUp, 6);
    }

    [Theory]
    [InlineData(0)] // an item drawn on the map as a picture
    [InlineData(1)] // an item somebody moved onto the table (a billboard)
    [InlineData(2)] // an item the map draws from its model (a box)
    [InlineData(3)] // an upright potted plant at tile scale
    public void AnItemOnATableTopTakesTheClickFromEverySide(int kind)
    {
        // A table nearer the crosshair must not take the click from an item standing on its top, seen from a low angle. The table is a yielding
        // piece; a model-drawn item on it is a yielding box too, which the table's click gave way to only for a plain picture.
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(3), top = WorldGeometry.TableTop;
        PickShape item;
        if (kind == 2)
        {
            item = PickShape.BoxOf(40, PickSurface.StaticProp, 4, 3, 1, east - 0.2, north - 0.2, top, east + 0.2, north + 0.2, top + 0.3, 2.0);
            item.Yields = true; // as MapRenderer.AddModelBoxes makes a model's box
        }
        else
        {
            bool plant = kind == 3;
            item = PickShape.StandingPicture(40, kind == 1 ? PickSurface.Billboard : PickSurface.StaticProp, 4, 3, 1, east, north, top,
                SpriteRect.Of(32, 32, 0, 0).AsItem(plant ? 1.0 : 0.5, 8), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0);
            item.FacesEye = !plant;
        }
        var world = new PickFixture();
        world.AddPiece(30, RenderKind.Table, 4, 3, 0);
        foreach (PickShape piece in world.Static[(4, 3, 1)].Where(s => s.EntityId == 30))
            piece.Yields = true; // as MapRenderer.CollectStatic makes a table's
        world.AddStatic(item);
        var picker = new WorldPicker(world);
        int hits = 0;
        foreach ((int ex, int ey) in new[] { (2, 3), (6, 3), (4, 1), (4, 5) })
            foreach (double eye in new[] { 0.2, 0.6, 1.2, 1.8 })
                foreach ((double de, double dn) in new[] { (0.0, 0.0), (0.2, 0.0), (-0.2, 0.0), (0.0, 0.2), (0.0, -0.2) })
                {
                    PickRay ray = PickFixture.RayTo(ex, ey, east + de, north + dn, top + 0.1, eye: eye);
                    if (!item.TryHit(ray, WorldPicker.DefaultRange, out _, out _, out _, out _, out _, out _, out _, out _))
                        continue;
                    hits++;
                    Assert.Equal(40, picker.Pick(ray, exclude: 1).Id);
                }
        Assert.True(hits > 0, "the item is met from some side");
    }

    [Fact]
    public void ANearerModelBoxKeepsTheClickFromAnotherModelBoxOnItsTile()
    {
        // Guard for the table rule above: a yielding table gives the click to a model's box, but two model boxes on one tile keep the nearest one.
        double east = PickFixture.CentreOf(4), north = PickFixture.CentreOf(3);
        var world = new PickFixture();
        PickShape near = PickShape.BoxOf(40, PickSurface.StaticProp, 4, 3, 1, east - 0.2, north - 0.2, WorldGeometry.TableTop, east + 0.2, north + 0.2, WorldGeometry.TableTop + 0.3, 2.0);
        near.Yields = true;
        PickShape far = PickShape.BoxOf(41, PickSurface.StaticProp, 4, 3, 1, east - 0.2, north + 0.5, WorldGeometry.TableTop, east + 0.2, north + 0.9, WorldGeometry.TableTop + 0.3, 2.0);
        far.Yields = true;
        world.AddStatic(far);
        world.AddStatic(near);
        // looking south from the north side: the far box (north + 0.5 .. 0.9) is met first, from the south the near one is
        PickRay fromNorth = PickFixture.RayTo(4, 5, east, north + 0.7, WorldGeometry.TableTop + 0.15);
        Assert.Equal(41, new WorldPicker(world).Pick(fromNorth, exclude: 1).Id);
        PickRay fromSouth = PickFixture.RayTo(4, 1, east, north - 0.1, WorldGeometry.TableTop + 0.15);
        Assert.Equal(40, new WorldPicker(world).Pick(fromSouth, exclude: 1).Id);
    }
}
