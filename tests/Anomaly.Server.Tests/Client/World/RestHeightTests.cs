using Anomaly.Client.Shared;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Protocol;

namespace Anomaly.Server.Tests.Client.World;

public class RestHeightTests
{
    private const string Card = "/obj/item/pai_card";

    private static (PoseSource Poses, ReplicaEntity Item, ReplicaWorld World) Hanging(float liftPixels)
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        FlightArc rest = FlightArc.Rest(10, 4f, 3f, 1, liftPixels);
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { Card }, Msg.State(4, 0, 4, 3) with { Flight = rest }));
        Assert.True(world.TryGet(4, out ReplicaEntity item));
        return (new PoseSource(world, null), item, world);
    }

    // The rest point of a weightless item is left (the item is taken from the air, or its rest point is cleared): the drawn height must
    // come down as a fall does, not drop by the whole height in one frame. No frame may move it by more than a tenth of a level.
    private static void AssertComesDownSmoothly(EntityChange leaving)
    {
        const float liftPixels = 16f;
        (PoseSource poses, ReplicaEntity item, ReplicaWorld world) = Hanging(liftPixels);
        poses.BeginFrame(11, 1 / 60.0);
        Assert.True(poses.TryGetPose(item, out RenderPose before));
        float start = TileSpace.LevelHeight * liftPixels / FlightArc.PixelsPerTile;
        Assert.Equal(start, before.Rise, 3);

        world.Apply(Msg.Delta(11));
        world.Apply(Msg.Delta(12, changed: new[] { leaving }));
        float last = before.Rise, biggest = 0f;
        for (int frame = 0; frame < 120; frame++)
        {
            poses.BeginFrame(12, 1 / 60.0);
            Assert.True(poses.TryGetPose(item, out RenderPose drawn));
            biggest = MathF.Max(biggest, MathF.Abs(drawn.Rise - last));
            last = drawn.Rise;
        }
        Assert.Equal(0f, last, 3);
        float step = TileSpace.LevelHeight * 0.1f;
        Assert.True(biggest <= step, $"one frame moved the drawn height {biggest} m, more than {step} m (a tenth of a level)");
    }

    [Fact]
    public void An_item_leaving_its_rest_point_in_the_air_is_drawn_coming_down_without_a_jump()
        => AssertComesDownSmoothly(new EntityChange { Id = 4, Mask = NetField.Flight, Flight = FlightArc.None });

    [Fact]
    public void An_item_moved_a_tile_from_its_rest_point_in_the_air_is_drawn_coming_down_without_a_jump()
        => AssertComesDownSmoothly(new EntityChange
        {
            Id = 4, Mask = NetField.Flight | NetField.X | NetField.LastMoveTick | NetField.GlideSize,
            Flight = FlightArc.None, X = 5, LastMoveTick = 12, GlideSize = 8f,
        });
}
