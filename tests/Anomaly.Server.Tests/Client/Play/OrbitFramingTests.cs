using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>Where the third-person camera looks in rooms of different heights (<see cref="OrbitFraming"/>).</summary>
public class OrbitFramingTests
{
    private static (float Ahead, float Height, float Down)[] Views(float room)
        => Enumerable.Range(0, 146).Select(i =>
        {
            float down = i / 100f;
            (float ahead, float height, _) = OrbitFraming.Target(down, null, (0.4f, -0.1f, 0f), 0f, 2f);
            (ahead, height) = OrbitFraming.Under(room, down, ahead, height);
            return (ahead, height, down);
        }).ToArray();

    [Theory]
    [InlineData(2f)] // on the floor of a common room
    [InlineData(1.37f)] // on a crate in it
    [InlineData(1.25f)] // on a table
    public void The_camera_starts_under_the_ceiling_however_steeply_it_looks_down(float room)
    {
        foreach ((float ahead, float height, float down) in Views(room))
        {
            Assert.True(height + ahead * MathF.Tan(down) <= room - OrbitFraming.Probe + 1e-4f, $"looking down by {down} the line passes over the body at {height + ahead * MathF.Tan(down)}");
            Assert.True(ahead >= 0f && height >= 0.29f, $"looking down by {down}: {ahead} ahead, {height} high");
        }
    }

    [Fact]
    public void A_high_room_and_a_view_that_is_almost_level_keep_the_point_ahead()
    {
        for (int i = 0; i <= 145; i++)
        {
            float down = i / 100f;
            (float ahead, float height, _) = OrbitFraming.Target(down, null, (0.4f, -0.1f, 0f), 0f, 2f);
            Kept(OrbitFraming.Under(float.PositiveInfinity, down, ahead, height));
            if (down <= 0.43f)
                Kept(OrbitFraming.Under(2f, down, ahead, height)); // the floor of a common room

            void Kept((float Ahead, float Height) under)
            {
                Assert.Equal(ahead, under.Ahead, 0.001f);
                Assert.Equal(height, under.Height, 0.001f);
            }
        }
    }

    [Fact]
    public void The_view_changes_evenly_as_it_turns_down()
    {
        foreach (float room in new[] { 2f, 1.37f })
        {
            var views = Views(room);
            for (int i = 1; i < views.Length; i++)
            {
                Assert.InRange(views[i].Ahead - views[i - 1].Ahead, -0.08f, 0.08f);
                Assert.InRange(views[i].Height - views[i - 1].Height, -0.08f, 0.08f);
                Assert.InRange(Behind(room, views[i]) - Behind(room, views[i - 1]), -0.15f, 0.15f);
            }
        }
    }

    // How far behind the body the ceiling, or the length of the camera's arm, stops the camera.
    private static float Behind(float room, (float Ahead, float Height, float Down) view)
        => MathF.Min(3.6f * MathF.Cos(view.Down), view.Down == 0f ? 3.6f : (room - OrbitFraming.Probe - view.Height) / MathF.Tan(view.Down)) - view.Ahead;
}
