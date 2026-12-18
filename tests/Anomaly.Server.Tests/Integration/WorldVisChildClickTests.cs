using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Protocol version 119 through the real server: a thing drawn in a world object's vis_contents (the steak on a griddle, griddle.dm:153) reaches
/// the client as the griddle's child, and a click on it is the steak's own (BYOND's vis_contents click): an empty hand takes it off the griddle,
/// as tg's griddle lets it (IsContainedAtomAccessible, griddle.dm:50). A thing inside the griddle that is not drawn there is no target.
/// </summary>
public class WorldVisChildClickTests
{
    [Fact]
    public void An_empty_hand_takes_the_steak_off_the_griddle_by_clicking_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 20900, TimeoutSteps = 600 }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        obj_machinery_griddle griddle;
        obj_item_food_meat_steak_plain steak;
        obj_item_food_meat_steak_plain hidden;
        using (w.World.Enter())
        {
            griddle = Dm.@new<obj_machinery_griddle>(Integration.ServiceShiftGameplayTests.Next(me));
            steak = Dm.@new<obj_item_food_meat_steak_plain>(griddle);
            griddle.AddToGrill(steak);
            hidden = Dm.@new<obj_item_food_meat_steak_plain>(griddle); // in the griddle, not drawn on it
        }
        w.Run(10);

        Assert.True(alice.Session.Replica.TryGet(griddle.dm_id, out ReplicaEntity shown));
        Assert.NotNull(shown.State.VisChildren);
        Assert.True(shown.State.VisChildren.Contains(steak.dm_id));
        Assert.False(shown.State.VisChildren.Contains(hidden.dm_id));
        Assert.False(alice.Session.Replica.TryGet(steak.dm_id, out _)); // drawn in the griddle's picture, no entity of its own

        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, hidden.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(10);
        using (w.World.Enter())
            Assert.Same(griddle, hidden.loc); // refused: not in the griddle's vis_contents

        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, steak.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(10);
        using (w.World.Enter())
        {
            Assert.Same(steak, me.get_active_held_item());
            Assert.DoesNotContain(steak, Dm.each<object>(griddle.griddled_objects));
        }
        w.Run(5);
        Assert.True(alice.Session.Replica.TryGet(griddle.dm_id, out shown));
        Assert.Null(shown.State.VisChildren);
    }
}
