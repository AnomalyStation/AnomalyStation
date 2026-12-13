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
/// DV693: a legacy config and old wire presses must never grant direct access to belt contents on a live server.
/// </summary>
public class BeltHotbarGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void In(RealHeadlessWorld w, Action a)
    {
        using (w.World.Enter())
            a();
    }

    private sealed record Rig(RealHeadlessWorld W, RealHeadlessWorld.Player Alice, mob_living_carbon_human Body, obj_item Belt) : IDisposable
    {
        public HotbarModel Bar => Alice.Session.Hotbar;

        public void Dispose() => W.Dispose();
    }

    // Alice in a jumpsuit with nothing else worn, a full toolbelt on unless told otherwise.
    // Programmatic callers can still supply the historical mode, as a playback would.
    internal static readonly ServerConfig BeltConfig = new()
    {
        Seed = 7, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, InventoryKeys = InventoryKeyMode.BeltHotbar,
    };

    private static Rig Make(ulong seed, bool belt = true)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 9000 }, BeltConfig);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var body = (mob_living_carbon_human)w.MobOf(alice);
        obj_item worn = null;
        In(w, () =>
        {
            foreach (obj_item item in new[] { body.belt, body.l_store, body.r_store, body.wear_id, body.get_active_held_item() as obj_item, body.get_inactive_held_item() as obj_item })
                if (item != null)
                    qdel(item);
            if (body.w_uniform == null)
                Assert.True(Dm.truthy(Waiting.NoSleep(body.equip_to_slot_if_possible(Dm.@new<obj_item_clothing_under_color_grey>(body), ITEM_SLOT_ICLOTHING))));
            if (belt)
            {
                worn = Dm.@new<obj_item_storage_belt_utility_full>(get_turf(body));
                Assert.True(Dm.truthy(Waiting.NoSleep(body.equip_to_slot_if_possible(worn, ITEM_SLOT_BELT))));
            }
        });
        w.Run(Second);
        return new Rig(w, alice, body, worn);
    }

    private static void SendLegacyPress(Rig g, int cell) =>
        g.Alice.Client.SendAction(new ActionMessage(g.Alice.Session.Prediction.NewestSeq, ActionKind.HotbarPress,
            0, ClickButton.None, ClickModifiers.None, null) { HotbarCell = cell });

    private static void Press(Rig g, int cell, int ticks = 10)
    {
        Assert.False(g.Alice.Session.HotbarPress(cell));
        SendLegacyPress(g, cell);
        g.W.Run(ticks);
    }

    private static List<obj_item> Tools(Rig g) => In(g.W, () => Dm.each<obj_item>(g.Belt.atom_storage.real_location.contents).ToList());

    private static obj_item Active(Rig g) => In(g.W, () => g.Body.get_active_held_item() as obj_item);

    [Fact]
    public void LegacyConfigAndDirectWirePressesCannotDrawAnyTool()
    {
        using Rig g = Make(7101);
        Assert.Equal(InventoryKeyMode.BeltHotbar, BeltConfig.InventoryKeys);
        Assert.Equal(InventoryKeyMode.SlotKeys, g.W.Host.Config.InventoryKeys);
        Assert.Equal(InventoryKeyMode.SlotKeys, g.W.Host.Log.InventoryKeys);
        Assert.False(In(g.W, () => InventoryKeys.BeltHotbarIn(g.W.World)));
        Assert.True(g.Alice.Client.Hotbar.SlotKeys);
        Assert.True(g.Bar.Bar && g.Bar.SlotKeys && !g.Bar.BeltWorn);
        var tools = Tools(g);
        Assert.Equal(7, tools.Count);
        for (int cell = 1; cell <= 7; cell++)
        {
            Press(g, cell);
            Assert.Null(Active(g));
            Assert.Equal(tools, Tools(g));
            Assert.All(g.Alice.Client.Hotbar.Cells, c => Assert.Equal(HotbarCellState.Empty, c.State));
        }
        Assert.Equal(FeedPhase.Playing, g.Alice.Client.Phase);
    }

    private static void ClickEquipment(Rig g, int cell)
    {
        var session = g.Alice.Session;
        (int hand, _) = SlotKeys.ActiveHand(session.Replica);
        Assert.True(SlotKeys.Send(session, new SlotKeyAct(SlotKeyActKind.ClickSlot, cell), SlotKeys.SlotEntry(session.Replica, cell), hand));
        g.W.Run(Second);
    }

    [Fact]
    public void The_pockets_and_the_id_slot_take_out_put_back_and_store()
    {
        using Rig g = Make(7105, belt: false);
        RealHeadlessWorld w = g.W;
        Assert.True(g.Bar.Bar);
        Assert.False(g.Bar.BeltWorn);
        obj_item pen = In(w, () =>
        {
            var p = Dm.@new<obj_item_pen>(get_turf(g.Body));
            Assert.True(Dm.truthy(Waiting.NoSleep(g.Body.equip_to_slot_if_possible(p, ITEM_SLOT_RPOCKET))));
            return (obj_item)p;
        });
        w.Run(4);
        Press(g, 9);
        Assert.Null(Active(g));
        Assert.Same(pen, In(w, () => g.Body.r_store));
        ClickEquipment(g, 6);
        Assert.Same(pen, Active(g));
        ClickEquipment(g, 6);
        Assert.Same(pen, In(w, () => g.Body.r_store));

        obj_item card = In(w, () =>
        {
            var c = Dm.@new<obj_item_card_id>(get_turf(g.Body));
            Assert.True(Dm.truthy(Waiting.NoSleep(g.Body.put_in_active_hand(c))));
            return (obj_item)c;
        });
        w.Run(2);
        Press(g, 10);
        Assert.Same(card, Active(g));
        ClickEquipment(g, 2);
        Assert.Same(card, In(w, () => g.Body.wear_id));
        ClickEquipment(g, 2);
        Assert.Same(card, Active(g));
        Assert.Equal(0, g.Bar.RefusedCell);
    }

    [Fact]
    public void Presses_from_a_ghost_or_a_cyborg_do_nothing()
    {
        foreach (string who in new[] { "ghost", "cyborg" })
        {
            using Rig g = Make(who == "ghost" ? 7106UL : 7107UL);
            RealHeadlessWorld w = g.W;
            int runtimes = w.World.RuntimeErrorCount;
            List<obj_item> tools = Tools(g);
            if (who == "ghost")
                In(w, () => g.Body.ghostize(Dm.TRUE));
            else
                In(w, () => Waiting.NoSleep(g.Body.Robotize()));
            w.Run(2 * Second);
            mob now = In(w, () => Dm.each<client>(GLOB.clients).First(c => c.key as string == "Alice").mob);
            Assert.True(who == "ghost" ? now is mob_dead_observer : now is mob_living_silicon_robot, who + ": " + now?.GetType().Name);
            Assert.False(g.Bar.Bar, who + " has no bar");
            Assert.All(Enumerable.Range(1, 10), c => Assert.Equal(HotbarCellState.Empty, g.Bar.StateOf(c)));
            string Where() => In(w, () => string.Join(",", tools.Select(t => (t.loc as datum)?.dm_id ?? 0)));
            string before = Where();
            for (int c = 1; c <= 10; c++)
                Press(g, c, ticks: 2);
            w.Run(Second);
            Assert.True(before == Where(), who + ": the tools did not move");
            Assert.True(g.Bar.RefusedCell == 0, who + ": no refusal either, the press is dropped");
            Assert.True(runtimes == w.World.RuntimeErrorCount, who + ": no runtime");
        }
    }

    [Fact]
    public void Two_hundred_presses_in_a_tick_are_held_by_the_rate_limit_and_no_item_is_duplicated_or_lost()
    {
        using Rig g = Make(7108);
        RealHeadlessWorld w = g.W;
        List<obj_item> tools = Tools(g);
        Session session = w.Host.LiveSession("Alice");
        long applied = session.ActionsApplied, limited = session.RateLimited;
        int Items() => In(w, () => Dm.each<obj_item>(g.Belt.atom_storage.real_location.contents).Count()
            + Dm.each<obj_item>(g.Body.held_items).Count() + Dm.each<obj_item>(get_turf(g.Body).contents).Count());
        int itemsBefore = Items();
        var rng = new Random(5);
        for (int i = 0; i < 200; i++)
            SendLegacyPress(g, rng.Next(1, 11));
        w.Run(2 * Second);
        Assert.Equal(FeedPhase.Playing, g.Alice.Client.Phase); // held, not kicked
        long pressesApplied = session.ActionsApplied - applied;
        Assert.InRange(pressesApplied, 1, 5 + 2 * 10); // the keybinding bucket's burst, and its refill over the run
        Assert.True(session.RateLimited - limited >= 150, "dropped: " + (session.RateLimited - limited));
        Assert.Equal(itemsBefore, Items());
        Assert.Equal(tools, Tools(g));
        Assert.Null(Active(g));
        In(w, () =>
        {
            foreach (obj_item tool in tools)
            {
                Assert.False(QDELETED(tool));
                Assert.True(tool.loc == g.Belt.atom_storage.real_location || Dm.truthy(g.Body.is_holding(tool)), Dm.str(tool.name));
            }
            List<obj_item> held = Dm.each<obj_item>(g.Body.held_items).ToList();
            List<obj_item> stored = Dm.each<obj_item>(g.Belt.atom_storage.real_location.contents).ToList();
            Assert.Equal(7, held.Count + stored.Count);
            Assert.Empty(held.Intersect(stored));
        });
    }
}
