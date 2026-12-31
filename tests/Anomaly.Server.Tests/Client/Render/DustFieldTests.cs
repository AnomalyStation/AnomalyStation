using System.Numerics;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Render;

/// <summary>The dust of open space: where its motes are, and when it is seen.</summary>
public class DustFieldTests
{
    private const float Frame = 1f / 60;

    [Fact]
    public void Motes_stand_still_and_stay_around_whoever_flies()
    {
        var dust = new DustField();
        Vector3 eye = new(100f, 3f, -60f), way = new(8f, 2f, -5f);
        for (int i = 0; i < 120; i++)
            dust.Step(eye, eye, Frame, _ => true, _ => { });
        int stood = 0;
        for (int i = 0; i < 600; i++)
        {
            Vector3[] before = Enumerable.Range(0, DustField.Count).Select(dust.At).ToArray();
            eye += way * Frame;
            dust.Step(eye, eye, Frame, _ => true, _ => { });
            for (int m = 0; m < DustField.Count; m++)
            {
                Vector3 off = Vector3.Abs(dust.At(m) - eye);
                Assert.True(Math.Max(off.X, Math.Max(off.Y, off.Z)) <= DustField.Reach + 0.001f);
                stood += dust.At(m) == before[m] ? 1 : 0;
            }
        }
        Assert.True(stood > 600 * DustField.Count * 0.97, "only what is left behind moves");
        Assert.True((dust.Velocity - way).Length() < 0.1f, $"flies at {dust.Velocity}");
        Assert.True((dust.Streak - way * DustField.Exposure).Length() < 0.01f);
        Assert.True(dust.Strength > 0.95f);
    }

    [Fact]
    public void Nothing_is_seen_from_inside_and_no_mote_is_in_a_room()
    {
        var dust = new DustField();
        static bool Open(Vector3 at) => at.X > 0f; // the station is west of the hull
        int changes = 0;
        for (int i = 0; i < 60; i++)
            dust.Step(new(-3f, 0f, 0f), new(-3f, 1.3f, 0f), Frame, Open, _ => changes++);
        Assert.Equal((0f, 0), (dust.Strength, changes));
        for (int i = 0; i < 120; i++)
            dust.Step(new(3f, 0f, 0f), new(3f, 1.3f, 0f), Frame, Open, _ => changes++);
        Assert.InRange(dust.Strength, 0.2f, 0.3f); // (at rest)
        Assert.All(Enumerable.Range(0, DustField.Count), m => Assert.Equal(dust.At(m).X > 0f, dust.IsOpen(m)));

        // a wall is built round it: every mote is asked again
        for (int i = 0; i < 60; i++)
            dust.Step(new(3f, 0f, 0f), new(3f, 1.3f, 0f), Frame, at => at.Y < 2f, _ => changes++);
        Assert.All(Enumerable.Range(0, DustField.Count), m => Assert.Equal(dust.At(m).Y < 2f, dust.IsOpen(m)));
    }

    [Fact]
    public void A_teleport_is_no_flight()
    {
        var dust = new DustField();
        for (int i = 0; i < 30; i++)
            dust.Step(Vector3.Zero, Vector3.Zero, Frame, _ => true, _ => { });
        dust.Step(new(200f, 0f, 0f), new(200f, 0f, 0f), Frame, _ => true, _ => { });
        Assert.Equal(Vector3.Zero, dust.Velocity);
    }
}
