using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Interaction;

/// <summary>What stands between the own gun and the point under the crosshair, for the mark at it (GunWay).</summary>
public class GunWayTests
{
    private const double EyeEast = 3, EyeNorth = 9;

    // a hall along the x axis, its end wall at x = 10 tiles (18 m), and a box 5 m ahead between two lines north of the eye
    private static (PickFixture World, WorldPicker Picker) Hall(double south, double north, long id = 77)
    {
        PickFixture world = new PickFixture().WallColumn(10);
        world.Moving.Add(PickShape.BoxOf(id, PickSurface.Piece, 4, 5, 1, 7.5, EyeNorth + south, 0, 8.5, EyeNorth + north, 1.8, world.WallHeight));
        return (world, new WorldPicker(world));
    }

    private static PickRay Ahead => new(EyeEast, EyeNorth, 1.3, 1, 1, 0, 0, 60);

    [Fact]
    public void WhatIsBeforeTheRightHandsGunAloneIsInItsWay()
    {
        (_, WorldPicker picker) = Hall(-0.8, -0.05); // its side is right of the crosshair
        PickHit point = picker.Pick(Ahead, 0);
        Assert.Equal(PickSurface.Wall, point.Surface);
        double far = GunWay.Far(Ahead, point);
        Assert.Equal(15, far, 0.001);
        PickHit met = GunWay.Blocked(picker, Ahead, far, point, 0, left: false);
        Assert.Equal(77, met.Id);
        Assert.InRange(met.HitNorth, EyeNorth - 0.2, EyeNorth - 0.1); // where the shot ends
        Assert.False(GunWay.Blocked(picker, Ahead, far, point, 0, left: true).IsHit);
    }

    [Fact]
    public void ItsOwnTargetIsNotInItsWay()
    {
        (_, WorldPicker picker) = Hall(-0.8, 0.8);
        PickHit point = picker.Pick(Ahead, 0);
        Assert.Equal(77, point.Id);
        Assert.False(GunWay.Blocked(picker, Ahead, GunWay.Far(Ahead, point), point, 0, left: false).IsHit);
        Assert.Equal(60, GunWay.Far(Ahead, PickHit.None));
    }

    [Fact]
    public void AShotThatHasToStartAtTheEyeIsNotMarked()
    {
        PickFixture world = new PickFixture().WallColumn(10);
        world.Moving.Add(PickShape.BoxOf(77, PickSurface.Piece, 2, 5, 1, EyeEast - 1, EyeNorth - 1, 0, EyeEast + 1, EyeNorth - 0.1, 1.8, world.WallHeight)); // right beside the shooter
        var picker = new WorldPicker(world);
        PickHit point = picker.Pick(Ahead, 0);
        Assert.False(GunWay.Blocked(picker, Ahead, GunWay.Far(Ahead, point), point, 0, left: false).IsHit);
    }
}
