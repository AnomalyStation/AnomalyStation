using System;
using Anomaly.Core.Motion;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// DEVIATION(DV1721): the lying card lies along the body and rolls toward the viewer: flat from above, upright from the side (a humanoid snaps
/// upright past the switch), capped per kind, flattened near on a bed, the far end raised seen along the body; the tuning reads back its text.
/// </summary>
[Collection(LyingTuningCollection.Name)]
public class LyingPoseTests
{
    private static LyingInput Body(LyingVec eye, LyingKind kind = LyingKind.Humanoid) => new()
    {
        Ground = new LyingVec(0, 0, 0),
        HeadEast = 0,
        HeadNorth = 1,
        Eye = eye,
        HalfLength = 0.8,
        HalfWidth = 0.3,
        Kind = kind,
    };

    [Fact]
    public void SeenFromStraightAboveTheCardLiesFlatOnItsLift()
    {
        LyingFrame frame = LyingPose.Solve(Body(new LyingVec(0, 0, 3)));
        Assert.Equal(0, frame.Roll, 6);
        Assert.Equal(1, frame.Normal.Up, 6);
        Assert.Equal(1, frame.Axis.North, 6);
        Assert.Equal(LyingTuning.LiftMetres, frame.Centre.Up, 6);
        Assert.False(frame.Side);
    }

    [Fact]
    public void SeenLevelFromTheSideAHumanoidStandsUprightFacingTheViewer()
    {
        LyingFrame frame = LyingPose.Solve(Body(new LyingVec(-10, 0, 0.3)));
        Assert.True(frame.Side);
        Assert.Equal(Math.PI / 2, frame.Roll, 6);
        Assert.Equal(-1, frame.Normal.East, 6); // toward the viewer in the west
        Assert.Equal(LyingTuning.LiftMetres + 0.3, frame.Centre.Up, 6); // its lowest edge on the lift
    }

    [Fact]
    public void AXenoOnlyLeansToItsLimitAndNeverShowsASide()
    {
        LyingFrame frame = LyingPose.Solve(Body(new LyingVec(-10, 0, 0.3), LyingKind.Xeno));
        Assert.Equal(LyingTuning.MaxRollXeno * Math.PI / 180, frame.Roll, 6);
    }

    [Fact]
    public void OnTheFloorTheCardIsFlatOrUprightWithNothingBetween()
    {
        // seen at a slant from the side and toward the feet: below the switch it lies flat, its far end raised
        LyingFrame low = LyingPose.Solve(Body(new LyingVec(-1, -3, 2)));
        Assert.Equal(0, low.Roll, 6);
        Assert.False(low.Side);
        Assert.True(low.Axis.Up > 0); // the head, the far end, is the raised one
        // past the switch it stands on its side with neither end raised
        LyingFrame side = LyingPose.Solve(Body(new LyingVec(-10, -2, 1)));
        Assert.True(side.Side);
        Assert.Equal(Math.PI / 2, side.Roll, 6);
        Assert.Equal(0, side.Axis.Up, 6);
        // but near it, it shows its back or its front from the side too, its far end raised less than from afar
        LyingFrame near = LyingPose.Solve(Body(new LyingVec(-3, 0, 0.3)));
        Assert.False(near.Side);
        Assert.Equal(0, near.Roll, 6);
        double closeRaise = Math.Asin(LyingPose.Solve(Body(new LyingVec(0, -1.5, 1.5))).Axis.Up);
        double farRaise = Math.Asin(LyingPose.Solve(Body(new LyingVec(0, -12, 1.5))).Axis.Up);
        Assert.True(closeRaise > 0 && farRaise > closeRaise);
    }

    [Fact]
    public void TheSideSwitchHoldsItsHysteresis()
    {
        // an eye 32 degrees over the body, from the side: between the switch's two edges (30 -+ 3)
        LyingVec eye = new(-10, 0, 10 * Math.Tan(32 * Math.PI / 180));
        Assert.False(LyingPose.Solve(Body(eye)).Side);
        LyingInput held = Body(eye);
        held.WasSide = true;
        Assert.True(LyingPose.Solve(held).Side);
    }

    [Fact]
    public void OnTheFloorItsSideShowsOnlyFromTheSideFromAfarAndFromLow()
    {
        Assert.False(LyingPose.Solve(Body(new LyingVec(-1, -10, 0.5))).Side); // from afar and low, but from behind
        Assert.False(LyingPose.Solve(Body(new LyingVec(-10, 0, 10))).Side); // from the side and afar, but from 45 degrees up
        Assert.False(LyingPose.Solve(Body(new LyingVec(-2.5, 0, 0.3))).Side); // from the side and low, but near
        Assert.True(LyingPose.Solve(Body(new LyingVec(-8, -2, 1))).Side);
    }

    [Fact]
    public void ACrawlingBodyLiftsItsHeadAndAJoltLiftsTheSideItCameFrom()
    {
        LyingInput crawl = Body(new LyingVec(0, 6, 1.5)); // seen from the head end: the feet end would rise
        crawl.CrawlAmount = 1;
        Assert.True(LyingPose.Solve(crawl).Axis.Up > 0); // crawling, the head rises instead
        LyingInput feet = Body(new LyingVec(0, 0, 3)); // from above, struck from the feet end (south)
        (feet.JoltEast, feet.JoltNorth, feet.JoltAmount) = (0, -1, 1);
        Assert.True(LyingPose.Solve(feet).Axis.Up < 0); // the axis points to the head: the feet end is up
        LyingInput right = Body(new LyingVec(0, 0, 3)); // struck from its right (east)
        (right.JoltEast, right.JoltNorth, right.JoltAmount) = (1, 0, 1);
        Assert.True(LyingPose.Solve(right).Normal.East < 0); // a card rising to the east faces a little west
    }

    [Fact]
    public void OnABedTheBodyFlattensAsTheViewerComesNear()
    {
        LyingInput far = Body(new LyingVec(-10, 0, 1));
        far.OnBed = true;
        far.BedModel = "operating_table";
        LyingInput near = far;
        near.Eye = new LyingVec(-2, 0, 1);
        Assert.Equal(LyingTuning.MaxRollHumanoid * Math.PI / 180, LyingPose.Solve(far).Roll, 6);
        Assert.True(LyingPose.Solve(near).Roll < LyingPose.Solve(far).Roll / 2);
    }

    [Fact]
    public void SeenFromTheHeadEndTheFeetEndRises()
    {
        LyingFrame frame = LyingPose.Solve(Body(new LyingVec(0, 6, 1)));
        Assert.True(frame.Axis.Up < 0); // the axis points to the head: the head end is the low one
        Assert.True(frame.Centre.Up > LyingTuning.LiftMetres);
    }

    [Fact]
    public void ABedsTiltRaisesTheHeadEnd()
    {
        LyingInput input = Body(new LyingVec(0, 0, 3));
        input.OnBed = true;
        input.BedModel = "station_bed";
        Assert.True(LyingPose.Solve(input).Axis.Up > 0);
    }

    [Fact]
    public void TheTuningReadsBackItsOwnText()
    {
        string before = LyingTuning.ToText();
        try
        {
            Assert.True(LyingTuning.TrySet("max_roll_xeno", "25"));
            Assert.True(LyingTuning.TrySet("bed.station_bed", "0.1,0.05,15"));
            Assert.False(LyingTuning.TrySet("bed.station_bed", "1,2"));
            Assert.False(LyingTuning.TrySet("nonsense", "1"));
            string text = LyingTuning.ChangedText();
            Assert.Equal("max_roll_xeno=25;bed.station_bed=0.1,0.05,15;", text); // only what differs from the shipped values
            LyingTuning.Reset();
            Assert.Equal("", LyingTuning.ChangedText());
            Assert.Equal(15, LyingTuning.MaxRollXeno);
            LyingTuning.Apply(text);
            Assert.Equal(25, LyingTuning.MaxRollXeno);
            Assert.Equal(new BedTuning(0.1, 0.05, 15), LyingTuning.Bed("station_bed"));
        }
        finally
        {
            LyingTuning.Reset();
            LyingTuning.Apply(before);
        }
    }
}

/// <summary>The tests that read or change the static <see cref="LyingTuning"/> run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LyingTuningCollection
{
    public const string Name = "LyingTuning";
}
