using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV1726 through a real server and a headless client: Alice drags a screwdriver from her hand; the client asks where it fits and the answer names
/// her empty pockets and other hand and, with Bob's strip window open, his empty hands while he is awake and not once he is knocked out (the case
/// the strip menu answers with "doesn't fit in that place!").
/// </summary>
public class InventoryFitsGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static ClickTarget On(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    private static InventoryFitsMessage Ask(RealHeadlessWorld w, RealHeadlessWorld.Player p, long item)
    {
        InventoryFitsMessage old = p.Client.InventoryFits;
        p.Client.SendInventoryFitsAsk(item);
        for (int i = 0; i < 40 && ReferenceEquals(p.Client.InventoryFits, old); i++)
            w.Run(1);
        Assert.False(ReferenceEquals(p.Client.InventoryFits, old), "an answer came");
        return p.Client.InventoryFits;
    }

    [Fact]
    public void A_dragged_screwdriver_lights_Alices_pockets_and_hand_and_Bobs_hands_only_while_he_is_awake()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7731, TimeoutSteps = 30000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var body = (mob_living_carbon_human)w.MobOf(alice);
        var bobBody = (mob_living_carbon_human)w.MobOf(bob);
        obj_item screwdriver = null;
        In(w, () =>
        {
            foreach (obj_item item in new[] { body.get_item_for_held_index(1) as obj_item, body.get_item_for_held_index(2) as obj_item, body.l_store as obj_item,
                body.r_store as obj_item, bobBody.get_item_for_held_index(1) as obj_item, bobBody.get_item_for_held_index(2) as obj_item })
                if (item != null)
                    qdel(item);
            Waiting.NoSleep(body.forceMove(locate(12, 10, 1)));
            Waiting.NoSleep(bobBody.forceMove(locate(13, 10, 1)));
            if (body.w_uniform == null)
                Assert.True(Dm.truthy(Waiting.NoSleep(body.equip_to_slot_if_possible(Dm.@new<obj_item_clothing_under_color_grey>(body.loc as atom), ITEM_SLOT_ICLOTHING))));
            screwdriver = Dm.@new<obj_item_screwdriver>(body.loc as atom);
            Assert.True(Dm.truthy(Waiting.NoSleep(body.put_in_active_hand(screwdriver))));
            return 0;
        });
        w.Run(Second);
        int runtimes = w.World.RuntimeErrorCount;
        int other = 3 - In(w, () => (int)Dm.num(body.active_hand_index));

        InventoryFitsMessage own = Ask(w, alice, screwdriver.dm_id);
        Assert.Equal(screwdriver.dm_id, own.Item);
        Assert.True(own.FitsHand(other));
        Assert.Equal(ITEM_SLOT_LPOCKET | ITEM_SLOT_RPOCKET, own.Slots & (ITEM_SLOT_LPOCKET | ITEM_SLOT_RPOCKET));
        Assert.Equal(0, own.StripWindow);

        // Bob's strip window, opened by tg's way (Bob dropped onto Alice)
        Assert.True(alice.Session.Drop(new DragRelease(On(bobBody), On(body), ClickButton.Left, ClickModifiers.None, 255)));
        w.Run(Second);
        InventoryFitsMessage awake = Ask(w, alice, screwdriver.dm_id);
        Assert.True(awake.StripWindow > 0);
        Assert.Contains("left_hand", awake.StripKeys);
        Assert.Contains("right_hand", awake.StripKeys);

        In(w, () => Waiting.NoSleep(bobBody.Unconscious(120 * SECONDS)));
        w.Run(2);
        InventoryFitsMessage knockedOut = Ask(w, alice, screwdriver.dm_id);
        Assert.Equal(awake.StripWindow, knockedOut.StripWindow);
        Assert.DoesNotContain("left_hand", knockedOut.StripKeys);
        Assert.DoesNotContain("right_hand", knockedOut.StripKeys);
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
