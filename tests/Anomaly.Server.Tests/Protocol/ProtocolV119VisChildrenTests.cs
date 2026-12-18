using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>
/// Protocol version 119: a world entity's clickable vis_contents children (the steak on a griddle) in a spawn and a change, the replica keeps
/// them, and a click on the child's pixel names the child.
/// </summary>
public class ProtocolV119VisChildrenTests
{
    private static readonly ScreenChildren Steak = new() { Items = new[] { new ScreenChild(9, TableRef.Public(3)), new ScreenChild(12, TableRef.Public(5), MouseOpaque: true) } };

    [Fact]
    public void VisChildrenRoundTripInASpawnAndAChange()
    {
        Snapshot s = Msg.Snapshot(10, 0, 0, new[] { "/obj/machinery/griddle" }, Msg.State(4, 0, 3, 8) with { VisChildren = Steak });
        Assert.True(Codec.TryDecode(Codec.Encode(s), out Snapshot back, out ProtocolError error), error.ToString());
        Assert.Equal(Steak, back.Entities[0].VisChildren);
        Assert.True(Codec.TryDecode(Codec.Encode(Msg.Snapshot(10, 0, 0, new[] { "/obj/item" }, Msg.State(4, 0, 3, 8))), out Snapshot plain, out error), error.ToString());
        Assert.Null(plain.Entities[0].VisChildren);

        foreach (ScreenChildren children in new[] { Steak, null })
        {
            Delta d = Msg.Delta(11, changed: new[] { new EntityChange { Id = 4, Mask = NetField.VisChildren, VisChildren = children } });
            Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta got, out error), error.ToString());
            Assert.True(ScreenChildren.Same(children, got.Changed[0].VisChildren));
        }
        var bad = new ScreenChildren { Items = new[] { new ScreenChild(0, TableRef.Public(3)) } };
        Assert.Throws<ProtocolException>(() => Codec.Encode(Msg.Delta(11, changed: new[] { new EntityChange { Id = 4, Mask = NetField.VisChildren, VisChildren = bad } })));
    }

    [Fact]
    public void TheReplicaKeepsAnEntitysVisChildren()
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { "/obj/machinery/griddle" }, Msg.State(4, 0, 3, 8)));
        world.Apply(Msg.Delta(11, changed: new[] { new EntityChange { Id = 4, Mask = NetField.VisChildren, VisChildren = Steak } }));
        Assert.True(world.TryGet(4, out ReplicaEntity e));
        Assert.Equal(Steak, e.State.VisChildren);
        world.Apply(Msg.Delta(12, changed: new[] { new EntityChange { Id = 4, Mask = NetField.VisChildren } }));
        Assert.True(world.TryGet(4, out e));
        Assert.Null(e.State.VisChildren);
    }

    [Fact]
    public void AClickOnTheChildsPixelNamesTheChild()
    {
        // a 32 x 32 child picture with one opaque pixel at icon pixel (5, 7): 1 is the square's left column and bottom row
        var pixels = new byte[32 * 32 * 4];
        pixels[((32 - 7) * 32 + 4) * 4 + 3] = 255;
        var child = new HudChildDrawn(9, new Anomaly.Client.Shared.Icons.Raster(32, 32, pixels), 0, 0);
        Assert.True(HudPicker.HitsChild(child, 5 - 1, 7 - 1));
        Assert.False(HudPicker.HitsChild(child, 6 - 1, 7 - 1));
        Assert.True(HudPicker.HitsChild(child with { WholeBox = true }, 6 - 1, 7 - 1));

        var hit = new PickHit(PickSurface.StaticProp, TargetKind.Entity, 4, 3, 8, 1, 1, 0, 0, 0, 5, 7, (5, 7), Child: 9);
        Assert.Equal(9, ClickTarget.Of(hit).Id);
        Assert.Equal(4, ClickTarget.Of(hit with { Child = 0 }).Id);
    }
}
