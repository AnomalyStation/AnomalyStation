using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Light;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

public class ProneLightTests
{
    [Fact]
    public void FloorPatientHasOneSurfacePointForLampAndBeamRegardlessOfAim()
    {
        var surface = FlashlightBeam.ProneSurface(TileSpace.WorldX(10), FloorLayers.BaseLift, TileSpace.WorldZ(20), default, 0f, 0.075f);
        Assert.Equal(10f, surface.TileX);
        Assert.Equal(20f, surface.TileY);
        Assert.Equal(0.089f, surface.WorldHeight, 5);
        foreach (float? heading in new float?[] { null, 0, 64, 128, 192 })
            Assert.Equal(surface, FlashlightBeam.DrawnOrigin(10, 20, 1, 0, heading, true, true, surface));
    }

    [Theory]
    [InlineData(0, 7.25f, -6.375f)]
    [InlineData(1, 7.625f, -6.25f)]
    [InlineData(2, 7.75f, -6.625f)]
    [InlineData(3, 7.375f, -6.75f)]
    public void RotatedMaskReturnsToTheOffsetSupportCentre(int turns, float pictureX, float pictureZ)
    {
        // The picture's mask centre is 25 cm to the right and 12.5 cm up in local space.
        // The extended tray's centre is at world (7.5, -6.5), away from the holder's tile.
        float height = TileSpace.WorldY(3) + 0.8f + FloorLayers.BaseLift;
        var surface = FlashlightBeam.ProneSurface(pictureX, height, pictureZ, (0.25f, 0.125f), turns * MathF.PI / 2, 0.075f);
        var spot = FlashlightBeam.DrawnOrigin(4, 4, 3, 0, 23, true, true, surface);
        Assert.Equal(4.25f, spot.TileX, 5);
        Assert.Equal(3.75f, spot.TileY, 5);
        Assert.Equal(height + 0.085f, spot.WorldHeight, 5);
        Assert.Equal(spot, FlashlightBeam.DrawnOrigin(4, 4, 3, 0, null, true, true, surface));
    }

    [Fact]
    public void OffCentreBodyMaskOnADiagonalTrayKeepsItsDrawnCentre()
    {
        var body = Raster.Solid(32, 32, 0);
        body.Pixels[(10 * 32 + 8) * 4 + 3] = 255;
        body.Pixels[(13 * 32 + 11) * 4 + 3] = 255;
        var centre = PlayerSpritePose.Centre(body, SpriteRect.OfFlat(32, 32, 0, 0).Times(0.5));
        float yaw = PlayerSpritePose.Yaw(PostureBits.Encode(true, 90), 64, "morgue_tray", -MathF.PI / 4);
        // The mask centre (-3/16, 2/16) rotated 45 degrees is (-5/16, -1/16) / sqrt(2).
        float unit = 1 / (16 * MathF.Sqrt(2));
        var surface = FlashlightBeam.ProneSurface(9 + 5 * unit, 0.75f, -7 - unit, centre, yaw, 0.075f);
        Assert.Equal(5f, surface.TileX, 5);
        Assert.Equal(4f, surface.TileY, 5);
    }

    [Fact]
    public void BedClearanceAndRiseAreAlreadyInThePictureHeight()
    {
        const float rise = 0.005f;
        float mattress = TileSpace.WorldY(2) + 0.6f + rise;
        var surface = FlashlightBeam.ProneSurface(3, mattress + 0.015f, -5, default, 0, 0.075f);
        var spot = FlashlightBeam.DrawnOrigin(2, 3, 2, rise, 0, true, true, surface);
        Assert.Equal(mattress + 0.1f, spot.WorldHeight, 5);
    }

    [Fact]
    public void StandingAndDroppedLightsIgnoreAFormerSurface()
    {
        var previous = new FlashlightBeam.Source(1, 2, 3);
        float floor = TileSpace.WorldY(2) + 0.125f;
        var standing = FlashlightBeam.DrawnOrigin(10, 20, 2, 0.125f, 64, true, false, previous);
        Assert.Equal(10.15f, standing.TileX, 5);
        Assert.Equal(20f, standing.TileY, 5);
        Assert.Equal(floor + FlashlightBeam.HandHeight, standing.WorldHeight, 5);
        Assert.Equal(new FlashlightBeam.Source(10, 20, floor + FlashlightBeam.HandHeight),
            FlashlightBeam.DrawnOrigin(10, 20, 2, 0.125f, null, true, false, previous));
        Assert.Equal(new FlashlightBeam.Source(10, 20, floor + 0.12f),
            FlashlightBeam.DrawnOrigin(10, 20, 2, 0.125f, 64, false, true, previous));
    }

    [Fact]
    public void MissingFlatPictureFallsBackUntilTheNextResolvedPose()
    {
        var first = new FlashlightBeam.Source(5, 4, 0.9f);
        var next = new FlashlightBeam.Source(7, 8, 0.089f);
        Assert.Equal(first, FlashlightBeam.DrawnOrigin(5, 4, 1, 0, 0, true, true, first));
        // A mounted or airborne holder can still be lying without a supported horizontal picture.
        Assert.Equal(new FlashlightBeam.Source(6, 6.15f, 0.5f + 0.35f),
            FlashlightBeam.DrawnOrigin(6, 6, 1, 0.5f, 0, true, true, null));
        Assert.Equal(new FlashlightBeam.Source(6, 6, 0.5f + 0.35f),
            FlashlightBeam.DrawnOrigin(6, 6, 1, 0.5f, null, true, true, null));
        Assert.Equal(next, FlashlightBeam.DrawnOrigin(7, 8, 1, 0, 64, true, true, next));
    }
}
