using System.Linq;
using Anomaly.Client.Shared.Dev;

namespace Anomaly.Server.Tests.Client.Dev;

/// <summary>What the frame probe counts as a hitch (docs/ai/specs/endless-space.md 3.9).</summary>
public class FrameHitchesTests
{
    private static float[] Frames(int count, float ms) => Enumerable.Repeat(ms, count).ToArray();

    [Fact]
    public void ALongFrameAmongShortOnesIsAHitch()
    {
        float[] ms = Frames(60, 8);
        ms[30] = 34;
        ms[50] = 32; // four times as long as the rest, but still under the limit
        Assert.Equal(1, FrameHitches.Count(ms));
        Assert.True(FrameHitches.IsHitch(ms, 30));
    }

    [Fact]
    public void AnEvenlySlowPictureHasNone()
    {
        float[] ms = Frames(20, 8).Concat(Frames(40, 40)).ToArray();
        // the first slow frames have the quick ones beside them, the rest only their like
        Assert.False(FrameHitches.IsHitch(ms, 40));
        Assert.Equal(0, FrameHitches.Count(Frames(40, 45)));
    }

    [Fact]
    public void AFrameTwiceAsLongAsASlowPictureIsAHitch()
    {
        float[] ms = Frames(40, 40);
        ms[20] = 95;
        ms[30] = 70;
        Assert.Equal(1, FrameHitches.Count(ms));
    }

    [Fact]
    public void ARunOfOneFrameIsJudgedByTheLimitAlone()
    {
        Assert.Equal(1, FrameHitches.Count(Frames(1, 60)));
        Assert.Equal(0, FrameHitches.Count(Frames(1, 10)));
        Assert.Equal(0, FrameHitches.Count([]));
    }
}
