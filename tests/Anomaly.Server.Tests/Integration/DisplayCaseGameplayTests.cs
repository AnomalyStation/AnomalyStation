using System.Linq;
using Anomaly.Client.Render;
using Anomaly.Client.Shared.Models;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The item in a display case and in a vend-a-tray through the real server, read as the renderer reads it (<see cref="Showpieces"/>): there while the case holds
/// one, shut, open or broken, with the item's own overlays; another one after a swap; none once it is taken out.
/// </summary>
public class DisplayCaseGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // What the client finds in the case now: the item's icon state and the number of its own overlays; null when it finds none.
    private static (string State, int Overlays)? Seen(ReplicaWorld replica, atom display)
    {
        ReplicaEntity entity = replica.Entities.Single(e => e.Id == display.dm_id);
        Assert.True(replica.TryGetAppearance(entity.State.Appearance, out AppearanceEntry look));
        TableRef item = Showpieces.Of(new ReplicaTables(replica), look);
        if (item.IsNone)
            return null;
        Assert.True(replica.TryGetAppearance(item, out AppearanceEntry shown));
        return (replica.ResolveString(shown.IconState), shown.OverlayCount);
    }

    [Fact]
    public void The_client_finds_the_item_in_a_case_in_every_state_of_the_case()
        => Check(at => Dm.@new<obj_structure_displaycase>(at));

    [Fact]
    public void The_client_finds_the_item_in_a_vend_a_tray_in_every_state_of_the_tray()
        => Check(at => Dm.@new<obj_structure_displaycase_forsale>(at));

    private static void Check(Func<object, obj_structure_displaycase> make)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 41, TimeoutSteps = 4000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(p);
        ReplicaWorld replica = p.Session.Replica;
        obj_structure_displaycase display = In(w, () => make(me.loc));
        w.Run(Second);
        Assert.Null(Seen(replica, display));

        // an item with overlays of its own: the toolbox's latches
        obj_item toolbox = Put(w, display, me, () => Dm.@new<obj_item_storage_toolbox_mechanical>(me.loc));
        (string State, int Overlays) first = (In(w, () => (string)toolbox.icon_state), In(w, () => Dm.each(toolbox.overlays).Count()));
        Assert.True(first.Overlays > 0, "the toolbox has no overlay to show");
        Assert.Equal(first, Seen(replica, display));

        // opened, and shut again
        foreach (bool open in new[] { true, false })
        {
            In(w, () => { display.toggle_lock(me); return true; });
            w.Run(Second);
            Assert.Equal(open, In(w, () => Dm.truthy(display.open)));
            Assert.Equal(first, Seen(replica, display));
        }

        // taken out, another one put in
        In(w, () => { Waiting.NoSleep(display.dump()); return true; });
        w.Run(Second);
        Assert.Null(Seen(replica, display));
        obj_item wrench = Put(w, display, me, () => Dm.@new<obj_item_wrench>(me.loc));
        Assert.Equal(In(w, () => (string)wrench.icon_state), Seen(replica, display)?.State);

        // broken: the item is still in it
        In(w, () => Waiting.NoSleep(display.atom_break()));
        w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(display.broken)));
        Assert.Equal(In(w, () => (string)wrench.icon_state), Seen(replica, display)?.State);
    }

    private static obj_item Put(RealHeadlessWorld w, obj_structure_displaycase display, mob_living_carbon_human who, Func<obj_item> make)
    {
        obj_item item = In(w, () =>
        {
            obj_item made = make();
            Assert.True(Dm.truthy(Waiting.NoSleep(who.put_in_hands(made))), "the item is not in hand");
            Waiting.NoSleep(display.insert_showpiece(made, who));
            return made;
        });
        w.Run(Second);
        Assert.Same(item, In(w, () => display.showpiece));
        return item;
    }
}
