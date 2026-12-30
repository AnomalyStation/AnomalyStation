using Anomaly.Client.Shared;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>
/// DV416: how a thing is drawn when a free motion takes it over (the wind, a gravity pull): it stands where that starts until it starts, though the
/// server has it on its next tile by then, and what was drawn beside the new path comes onto it without a jump.
/// </summary>
public class ArcPoseTests
{
    private const string Crate = "/obj/structure/closet/crate", Wrench = "/obj/item/wrench";
    private const int Fps = 60;
    private const double TicksPerFrame = 20.0 / Fps;

    private static (ReplicaWorld World, PoseSource Poses, ReplicaEntity Thing) Standing(string type, EntityState state, params AppearanceEntry[] looks)
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        Snapshot snapshot = Msg.Snapshot(10, 0, 0, new[] { type }, state);
        snapshot.Appearances.AddRange(looks);
        world.Apply(snapshot);
        Assert.True(world.TryGet(4, out ReplicaEntity thing));
        return (world, new PoseSource(world, null), thing);
    }

    private static RenderPose Draw(PoseSource poses, ReplicaEntity thing, double tick)
    {
        poses.BeginFrame(tick, 1.0 / Fps);
        Assert.True(poses.TryGetPose(thing, out RenderPose pose));
        return pose;
    }

    // The server's word of tick `tick` on the thing, after ticks with no change.
    private static void Tell(ReplicaWorld world, long tick, EntityChange change)
    {
        while (world.Tick < tick - 1)
            world.Apply(Msg.Delta(world.Tick + 1));
        world.Apply(Msg.Delta(tick, changed: new[] { change }));
    }

    private static EntityChange Flies(FlightArc arc, int x) => new() { Id = 4, Mask = NetField.Flight | NetField.X | NetField.GlideSize, Flight = arc, X = x, GlideSize = 8f };

    [Fact]
    public void ACrateWaitsWhereItsSlideStartsThoughItsTileIsTheNextOneAlready()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity crate) = Standing(Crate, Msg.State(4, 0, 4, 3));
        Assert.Equal(4f, Draw(poses, crate, 10).X);
        var slide = new FlightArc(14, 4f, 3f, 1, 0f, 0f, 0f, 0f, 0f, 0.1f, 0f, 10f);
        Tell(world, 14, Flies(slide, 5));
        for (double tick = 10 + TicksPerFrame; tick < 14; tick += TicksPerFrame)
            Assert.Equal(4f, Draw(poses, crate, tick).X, 4);
        for (double tick = 14; tick < 40; tick += TicksPerFrame)
            Assert.Equal(slide.At(tick).X, Draw(poses, crate, tick).X, 4);
    }

    [Fact]
    public void ASlideIsDrawnToItsEndThoughTheWordThatTheCrateRestsIsHereBefore()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity crate) = Standing(Crate, Msg.State(4, 0, 4, 3));
        var slide = new FlightArc(11, 4f, 3f, 1, 0f, 0.2f, 0f, 0f, 0f, 0f, 0f, 10f); // a tile in ten ticks, braking
        Tell(world, 11, Flies(slide, 5));
        for (double tick = 11; tick < 18; tick += TicksPerFrame)
            Draw(poses, crate, tick);
        Tell(world, 21, Flies(FlightArc.None, 5));
        for (double tick = 18; tick < 21; tick += TicksPerFrame)
            Assert.Equal(slide.At(tick).X, Draw(poses, crate, tick).X, 4);
        Assert.Equal(5f, Draw(poses, crate, 21.5).X, 2);
        Assert.Equal(5f, Draw(poses, crate, 25).X, 4);
    }

    [Fact]
    public void AnItemSetsOffFromItsOwnPointOnTheTile()
    {
        // it lies 8 pixels east of the tile's middle: the layer draws it that far off its pose until its free motion, which has it in it, is drawn
        (ReplicaWorld world, PoseSource poses, ReplicaEntity wrench) = Standing(Wrench, Msg.State(4, 0, 4, 3) with { Appearance = TableRef.Public(1) }, new AppearanceEntry { PixelX = 8 });
        float Picture(double tick) => Draw(poses, wrench, tick).X + (wrench.FlightAt(tick).IsNone ? 0.25f : 0f);
        Assert.Equal(4.25f, Picture(10));
        var slide = new FlightArc(14, 4.25f, 3f, 1, 0f, 0f, 0f, 0f, 0f, 0.1f, 0f, 10f);
        Tell(world, 14, Flies(slide, 4));
        for (double tick = 10 + TicksPerFrame; tick < 14; tick += TicksPerFrame)
            Assert.Equal(4.25f, Picture(tick), 4);
        for (double tick = 14; tick < 20; tick += TicksPerFrame)
            Assert.Equal(slide.At(tick).X, Picture(tick), 4);
        // somebody takes hold of it: it is on its tile again, and glides there from where it was
        float last = Picture(20);
        Tell(world, 20, Flies(FlightArc.None, 4));
        for (double tick = 20 + TicksPerFrame; tick < 30; tick += TicksPerFrame)
        {
            float now = Picture(tick);
            Assert.InRange(now - last, -0.12f, 0.12f);
            last = now;
        }
        Assert.Equal(4.25f, last, 2);
    }

    [Fact]
    public void AThingDrawnBesideItsNewPathComesOntoItWithoutAJump()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity crate) = Standing(Crate, Msg.State(4, 0, 4, 3));
        RenderPose last = Draw(poses, crate, 10);
        Tell(world, 11, Msg.Move(4, 5, 3, 11, glide: 1.6f)); // a tile a second: it is drawn far behind its tile
        double tick = 10;
        for (; tick < 14; tick += TicksPerFrame)
            last = Draw(poses, crate, tick);
        Assert.InRange(last.X, 4f, 4.4f);
        // the slide starts from its tile, and came four ticks late: it is under way when it is first drawn
        var slide = new FlightArc(10, 5f, 3f, 1, 0f, 0f, 0f, 0f, 0f, 0f, 0.1f, 5f);
        Tell(world, 14, Flies(slide, 5));
        double most = 0, before = double.NaN;
        for (; tick < 40; tick += TicksPerFrame)
        {
            RenderPose now = Draw(poses, crate, tick);
            double step = Math.Sqrt((now.X - last.X) * (now.X - last.X) + (now.Y - last.Y) * (now.Y - last.Y));
            Assert.True(step < 0.08, $"it jumped {step:F3} tiles in one frame at tick {tick:F1}");
            if (!double.IsNaN(before))
                most = Math.Max(most, Math.Abs(step - before));
            (before, last) = (step, now);
            if (tick > 14 + PoseSource.JoinSeconds * 20 + 1)
            {
                Assert.Equal(slide.At(tick).X, now.X, 4);
                Assert.Equal(slide.At(tick).Y, now.Y, 4);
            }
        }
        Assert.True(most < 0.01, $"its step changed by {most:F3} tiles from one frame to the next");
    }

    [Fact]
    public void AThingThrownOntoTheStairsIsDrawnOnItsArcAndComesDownThemWithoutAJump()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity wrench) = Standing(Wrench, Msg.State(4, 0, 3, 3));
        poses.RampOn = Ramp; // stairs on (5, 3), up to the east
        static bool Ramp(float x, float y, int z, out float height)
        {
            height = StairRamp.Progress(4, x, y, 5, 3) * TileSpace.LevelHeight;
            return MathF.Round(x) == 5f;
        }
        // from the hand at 1 m over (3, 3) it comes down on the middle of the stairs, 1 m up, and slides back to their foot
        const float ticks = 10f, gravity = 0.4f;
        var thrown = new FlightArc(11, 3f, 3f, 1, 16f, 2f / ticks, 0f, gravity * ticks / 2f, gravity);
        var slides = new FlightArc(11 + ticks, 5f, 3f, 1, 0f, -0.05f, 0f, 0f, 0f);
        Tell(world, 11, Flies(thrown, 3));
        Tell(world, 21, Flies(slides, 5));
        float High(double tick)
        {
            RenderPose pose = Draw(poses, wrench, tick);
            return pose.Rise + (!pose.OnFeet && Ramp(pose.X, pose.Y, pose.Z, out float up) ? up : 0f); // (as the entity layer places it)
        }
        float last = High(11);
        for (double tick = 11 + TicksPerFrame; tick < 28; tick += TicksPerFrame)
        {
            float now = High(tick);
            Assert.True(MathF.Abs(now - last) < 0.1f, $"it jumps from {last:0.00} to {now:0.00} m at tick {tick:0.0}");
            double expected = tick < 21 ? thrown.At(tick).Lift / 16 : StairRamp.Progress(4, (float)slides.At(tick).X, 3, 5, 3) * TileSpace.LevelHeight;
            Assert.Equal(expected, now, 2);
            last = now;
        }
    }

    [Fact]
    public void AThingDeletedInFlightIsStillFoundOnItsWayToWhereItWas()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity wrench) = Standing(Wrench, Msg.State(4, 0, 4, 3));
        var thrown = new FlightArc(10, 4f, 3f, 1, 20f, 0.6f, 0f, 0f, 0f);
        Tell(world, 11, Flies(thrown, 4));
        for (double tick = 10; tick < 12; tick += TicksPerFrame)
            Draw(poses, wrench, tick);
        Tell(world, 13, new EntityChange { Id = 4, Mask = NetField.X, X = 6 });
        world.Apply(Msg.Delta(14, despawned: new[] { 4L }));
        poses.Forget(4); // (the session's word at once; the entity layer draws it on until this tick)
        for (double tick = 12; tick <= 14; tick += TicksPerFrame)
            Assert.Equal(thrown.At(tick).X, Draw(poses, wrench, tick).X, 3);
    }

    [Fact]
    public void AThingDeletedWhileItComesOntoItsPathGoesOnDoingSo()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity wrench) = Standing(Wrench, Msg.State(4, 0, 4, 3) with { Flight = new FlightArc(9, 4f, 3f, 1, 0f, 0.1f, 0f, 0f, 0f) });
        Tell(world, 12, Flies(new FlightArc(11, 4.2f, 4f, 1, 12f, 0.1f, 0f, 0f, 0f), 4)); // a tile beside and as high as a table
        RenderPose last = default;
        for (double tick = 10; tick < 18; tick += TicksPerFrame)
        {
            if (tick > 13 && world.Tick < 18)
            {
                while (world.Tick < 17)
                    world.Apply(Msg.Delta(world.Tick + 1));
                world.Apply(Msg.Delta(18, despawned: new[] { 4L }));
                poses.Forget(4);
            }
            RenderPose now = Draw(poses, wrench, tick);
            if (last.Z != 0)
                Assert.True(MathF.Abs(now.Y - last.Y) < 0.08f && MathF.Abs(now.Rise - last.Rise) < 0.06f, $"it jumps from {last.Y:0.00}, {last.Rise:0.00} m to {now.Y:0.00}, {now.Rise:0.00} m at tick {tick:0.0}");
            last = now;
        }
    }

    // On its tile it lies on a table by the scene's word: the pose has no height of its own there.
    [Fact]
    public void WhatLeavesATableIsAsHighAsThatFromTheFirstFrameOn()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity wrench) = Standing(Wrench, Msg.State(4, 0, 4, 3));
        Assert.Equal(0f, Draw(poses, wrench, 10).Rise);
        var slide = new FlightArc(14, 4f, 3f, 1, 12f, 0f, 0f, 0f, 0f, 0.1f, 0f, 10f);
        Tell(world, 14, Flies(slide, 5));
        for (double tick = 10 + TicksPerFrame; tick < 24; tick += TicksPerFrame) // (it waits there until it sets off: the table may be gone sooner)
            Assert.Equal(0.75f, Draw(poses, wrench, tick).Rise, 4);
        Tell(world, 25, Flies(FlightArc.None, 5)); // and it comes to lie on the next one
        for (double tick = 25; tick < 32; tick += TicksPerFrame)
            Assert.Equal(0f, Draw(poses, wrench, tick).Rise);
    }

    [Fact]
    public void WhatFallsWaitsOnTheFloorForTheServersWordOfIt()
    {
        (ReplicaWorld world, PoseSource poses, ReplicaEntity wrench) = Standing(Wrench, Msg.State(4, 0, 4, 3));
        Tell(world, 11, Flies(new FlightArc(10, 4f, 3f, 1, 16f, 0f, 0f, 0f, 2f), 4)); // down after 4 ticks
        for (double tick = 10; tick < 17; tick += TicksPerFrame)
            Assert.InRange(Draw(poses, wrench, tick).Rise, tick < 13 ? 0.01f : 0f, 1f);
        Tell(world, 18, Flies(FlightArc.Rest(14, 4f, 3f, 1, 0f), 4));
        for (double tick = 17; tick < 26; tick += TicksPerFrame)
            Assert.Equal(0f, Draw(poses, wrench, tick).Rise, 4);
    }

    [Fact]
    public void ASegmentThatStartsBetweenTwoFramesTakesOverWithoutAnEase()
    {
        var first = new FlightArc(10, 4f, 3f, 1, 0f, 0.1f, 0f, 0f, 0f, 0.1f, 0f, 1f);
        (ReplicaWorld world, PoseSource poses, ReplicaEntity crate) = Standing(Crate, Msg.State(4, 0, 4, 3) with { Flight = first });
        var second = new FlightArc(20, 5f, 3f, 1, 0f, 0.1f, 0f, 0f, 0f, 0f, 0.1f, 10f);
        Tell(world, 20, Flies(second, 5));
        for (double tick = 12; tick < 40; tick += 1.7)
        {
            FlightArc drawn = tick < 20 ? first : second;
            RenderPose now = Draw(poses, crate, tick);
            Assert.Equal((drawn.At(tick).X, drawn.At(tick).Y), (now.X, now.Y), (a, b) => Math.Abs(a.X - b.X) < 1e-4 && Math.Abs(a.Y - b.Y) < 1e-4);
        }
    }
}
