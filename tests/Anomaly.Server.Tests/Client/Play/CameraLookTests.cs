using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

public class CameraLookTests
{
    private const double Frame = 1 / 60.0;

    private static void Run(CameraLook look, double seconds, Action each = null)
    {
        for (int i = 0; i < seconds / Frame; i++)
        {
            float yaw = look.Yaw, pitch = look.Pitch;
            look.Advance(Frame);
            Assert.InRange(Math.Abs(look.Yaw - yaw), 0f, CameraLook.TurnSpeed * (float)Frame * 1.01f + 0.021f); // never a jump
            Assert.InRange(Math.Abs(look.Pitch - pitch), 0f, CameraLook.TurnSpeed * (float)Frame * 1.01f + 0.021f);
            each?.Invoke();
        }
    }

    [Theory]
    [InlineData(10, 20, true)] // over the opening
    [InlineData(10, 19, true)] // at its edge: a camera on the north wall looks south
    [InlineData(10, 21, false)]
    [InlineData(11, 20, false)]
    public void ACameraOverAnOpeningRestsLookingFurtherDown(int openX, int openY, bool tilted)
    {
        var pose = CameraViewPose.OnScreen(10, 20, 2, 1, (x, y, z) => (x, y, z) == (openX, openY, 2));
        Assert.Equal(tilted ? CameraViewPose.PitchOverOpening : CameraViewPose.Pitch, pose.Pitch);
    }

    [Fact]
    public void LeftAloneItSweepsBothWays()
    {
        var look = new CameraLook(-20f);
        float left = 0f, right = 0f;
        Run(look, 40, () => (left, right) = (Math.Min(left, look.Yaw), Math.Max(right, look.Yaw)));
        Assert.InRange(right, 30f, CameraLook.SideLimit);
        Assert.InRange(left, -CameraLook.SideLimit, -30f);
        Assert.Equal(0f, look.Pitch);
    }

    [Fact]
    public void APressTurnsFiveDegreesAndTheLimitsHold()
    {
        var look = new CameraLook(-20f);
        look.Turn(1, 0);
        Assert.Equal(0f, look.Yaw); // it turns there, it is not there at once
        Run(look, 1);
        Assert.Equal(5f, look.Yaw);
        for (int i = 0; i < 40; i++)
            look.Turn(1, -1);
        Run(look, 9);
        Assert.Equal(CameraLook.SideLimit, look.Yaw);
        Assert.Equal(-60f, look.Pitch); // 80 degrees down in all
        for (int i = 0; i < 40; i++)
            look.Turn(0, 1);
        Run(look, 10.5);
        Assert.Equal(30f, look.Pitch); // 10 degrees up in all
        look.Centre();
        Run(look, 9);
        Assert.Equal((0f, 0f), (look.Yaw, look.Pitch));
    }

    [Fact]
    public void ItSweepsAgainWhenLeftAloneUnlessLocked()
    {
        var look = new CameraLook(-20f);
        look.Turn(1, 1);
        Run(look, 9);
        Assert.Equal((5f, 5f), (look.Yaw, look.Pitch));
        Run(look, 6);
        Assert.NotEqual(5f, look.Yaw);

        look.ToggleLock();
        float held = look.Yaw;
        Run(look, 60);
        Assert.Equal(held, look.Yaw);
        look.Turn(-1, 0); // the buttons turn a locked camera, and it stays there
        Run(look, 60);
        Assert.Equal(held - 5f, look.Yaw, 3);
        look.ToggleLock();
        Run(look, 3);
        Assert.NotEqual(held - 5f, look.Yaw, 3);
    }

    [Fact]
    public void NightVisionComesOnInTheDarkDoesNotFlapAndObeysItsButton()
    {
        var night = new NightVision();
        night.Advance(0.5f, 5);
        Assert.False(night.On);
        night.Advance(0f, 0.5);
        Assert.False(night.On); // a lamp's flicker
        night.Advance(0f, 0.6);
        Assert.True(night.On);
        night.Advance(0.03f, 5);
        Assert.True(night.On); // between the two thresholds it stays as it is
        night.Advance(0.5f, 1.1);
        Assert.False(night.On);
        night.Toggle();
        night.Advance(0.5f, 5);
        Assert.True(night.On);
        night.Toggle();
        night.Advance(0f, 5);
        Assert.False(night.On);
    }
}
