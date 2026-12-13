using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Light;
using Anomaly.Protocol;
using Anomaly.Server.Replication;

namespace Anomaly.Server.Tests.Client.Play;

public class CameraBeamTests
{
    private const string Camera = "/obj/machinery/camera/autoname";
    private static readonly LightState Lamp = new(4, 1, 0xFFFFFFFF, true, 360, 0, 1, 0, 0, TgLightMath.ComplexLight);

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 35, 15)]
    [InlineData(2, -35, -15)]
    [InlineData(4, 0, 0)]
    [InlineData(8, 2, -4)]
    [InlineData(9, 11, 9)]
    public void LampTipAndAxisFollowAbsoluteLensThroughLightDelta(byte mount, int pan, int tilt)
    {
        var lens = CameraViewPose.Of(20, 10, 3, mount);
        float yaw = lens.Yaw + pan * MathF.PI / 180;
        float pitch = lens.Pitch + tilt * MathF.PI / 180;
        var lights = new LensLights();
        lights.Select(5, 7, yaw, pitch);
        var d = new Delta { Tick = 3 };
        d.Changed.Add(new EntityChange { Id = 5, Mask = NetField.Light, Light = lights.Project(5, mount, Lamp) });
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta decoded, out ProtocolError error), error.ToString());
        LightState beam = Assert.Single(decoded.Changed).Light;
        Assert.True(CameraBeam.Applies(Camera, beam));
        Assert.False(CameraBeam.Applies("/obj/item/flashlight", beam));
        Assert.Equal(Lamp.Range, beam.Range);
        Assert.Equal(Lamp.Power, beam.Power);
        Assert.Equal(Lamp.Rgba, beam.Rgba);
        var pose = CameraBeam.Pose(20, 10, 3, 0.25f, mount, beam);
        Assert.InRange(MathF.Abs(MathF.Sin(yaw) - MathF.Sin(pose.Yaw)), 0f, 0.00001f);
        Assert.InRange(MathF.Abs(MathF.Cos(yaw) - MathF.Cos(pose.Yaw)), 0f, 0.00001f);
        Assert.InRange(MathF.Abs(pitch - pose.Pitch), 0f, 0.00001f);
        Assert.InRange(MathF.Abs(lens.X - 0.16f * MathF.Sin(yaw) * MathF.Cos(pitch) - TileSpace.WorldX(pose.Source.TileX)), 0f, 0.00001f);
        Assert.InRange(MathF.Abs(lens.Z - 0.16f * MathF.Cos(yaw) * MathF.Cos(pitch) - TileSpace.WorldZ(pose.Source.TileY)), 0f, 0.00001f);
        Assert.InRange(MathF.Abs(lens.Y + 0.25f + 0.16f * MathF.Sin(pitch) - pose.Source.WorldHeight), 0f, 0.00001f);
    }

    [Fact]
    public void SharedLampHasOneStableOwnerAndReturnsToOrdinaryLightOnExit()
    {
        var lights = new LensLights();
        lights.Select(5, 9, 0.2f, -0.3f);
        var second = lights.Project(5, 2, Lamp);
        lights.Select(5, 6, 0.1f, -0.3f);
        var first = lights.Project(5, 2, Lamp);
        Assert.NotEqual(first, second); // same compass octant, different aim
        lights.Select(5, 9, 0.2f, -0.3f);
        Assert.Equal(first, lights.Project(5, 2, Lamp));
        Assert.Equal(Lamp, lights.Project(8, 2, Lamp));
        lights.Clear();
        lights.Select(5, 9, 0.2f, -0.3f);
        lights.Select(8, 6, 0.1f, -0.3f);
        Assert.Equal(second, lights.Project(5, 2, Lamp));
        Assert.Equal(first, lights.Project(8, 2, Lamp));
        lights.Clear();
        Assert.Equal(Lamp, lights.Project(5, 2, Lamp));
        Assert.Equal(LightState.None, lights.Project(8, 2, LightState.None));
    }

    [Fact]
    public void SelectionCannotInventLightOrConvertUnrelatedOverlay()
    {
        var lights = new LensLights();
        lights.Select(5, 6, float.NaN, 0);
        Assert.Equal(Lamp, lights.Project(5, 1, Lamp));
        lights.Select(5, 6, 0, 0);
        foreach (var state in new[] { LightState.None, Lamp with { On = false }, Lamp with { Power = -1 },
            Lamp with { System = TgLightMath.OverlayLightBeam } })
        {
            Assert.Equal(state, lights.Project(5, 1, state));
            Assert.False(CameraBeam.Applies(Camera, state));
        }
    }
}
