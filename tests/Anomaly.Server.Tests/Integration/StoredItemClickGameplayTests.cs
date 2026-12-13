using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Alt-click and Alt interact use the stored item's own action. With an item held, a plain click through a real server and a headless client sends
/// tg's click on that stored item (InventoryRules.Click's StoredClick, a screen-target click on its entity), and tg uses the held item on it
/// (ClickOn reaching inside the storage, melee_attack_chain): a lit lighter lights a cigarette in the backpack, a stack of iron sheets merges into
/// the stack in the backpack, and a pen on a screwdriver does nothing; everything stays where it was but what tg itself moves.
/// </summary>
public class StoredItemClickGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // what the client sends for the click (GameScene.SendInventory, StoredClick)
    private static void ClickStored(RealHeadlessWorld w, RealHeadlessWorld.Player p, obj_item stored)
    {
        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Screen, stored.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(2 * Second);
    }

    private static T Hold<T>(RealHeadlessWorld w, mob_living_carbon_human who, Action<T> setUp = null) where T : obj_item
    {
        T item = In(w, () =>
        {
            obj_item old = who.get_active_held_item() as obj_item;
            if (old != null)
                qdel(old);
            T made = Dm.@new<T>(who.loc);
            setUp?.Invoke(made);
            Waiting.NoSleep(who.put_in_active_hand(made));
            return made;
        });
        w.Run(Second / 2);
        Assert.True(In(w, () => who.get_active_held_item() == item), typeof(T).Name + " is in the active hand");
        return item;
    }

    [Fact]
    public void Alt_click_and_Alt_interact_adjust_a_stored_jumpsuit_but_leave_a_flashlight_alone()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7263, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        obj_item_storage_backpack bag = null;
        obj_item_clothing_under_color_grey suit = null, hidden = null;
        obj_item_flashlight light = null;
        In(w, () =>
        {
            foreach (obj_item item in new[] { me.back, me.get_active_held_item() as obj_item })
                if (item != null)
                    qdel(item);
            bag = Dm.@new<obj_item_storage_backpack>(me.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(me.equip_to_slot_if_possible(bag, ITEM_SLOT_BACK))));
            suit = Dm.@new<obj_item_clothing_under_color_grey>(bag);
            light = Dm.@new<obj_item_flashlight>(bag);
            hidden = Dm.@new<obj_item_clothing_under_color_grey>(Dm.@new<obj_item_storage_box>(bag));
            return 0;
        });
        w.Run(2 * Second);
        int runtimes = w.World.RuntimeErrorCount;
        Session server = w.Host.Sessions.Single(s => s.Client?.mob == me);
        int rejected = server.ClicksRejected;
        PlaySession session = alice.Session;
        void AltClick(obj_item item, bool keyboard)
        {
            List<StoragePanel> panels = StorageColumn.Panels(session.Storages.Storages);
            int panel = panels.FindIndex(p => p.Storage == bag.dm_id);
            Assert.True(panel >= 0);
            int cell = Array.FindIndex(panels[panel].Cells, c => c.Entity == item.dm_id);
            Assert.True(cell >= 0);
            var pick = new ClickTarget(TargetKind.Screen, StorageColumn.CellId(panel, cell), 0, 0, 0, 16, 16);
            InvPlace place = InventoryRules.Resolve(pick, session.Replica.Screen, panels);
            if (keyboard)
            {
                ClickTarget target = InventoryRules.AltInteractTarget(pick, place, false, false);
                Assert.True(session.Click(target, ClickButton.Left, ClickModifiers.Alt));
            }
            else
            {
                InvSend send = InventoryRules.Click(place, ClickModifiers.Alt, 1, held: 0) ?? InvSend.Nothing;
                Assert.Equal(InvSendKind.StoredClick, send.Kind);
                Assert.True(session.Click(InventoryRules.MenuTarget(send.Item), ClickButton.Left, send.Modifiers));
            }
            w.Run(Second);
        }

        Assert.Equal((float)NORMAL_STYLE, In(w, () => suit.adjusted));
        foreach ((bool keyboard, float style) in new[] { (false, (float)ALT_STYLE), (true, (float)NORMAL_STYLE) })
        {
            AltClick(suit, keyboard);
            Assert.Equal(style, In(w, () => suit.adjusted));
            AltClick(light, keyboard);
            Assert.False(In(w, () => Dm.truthy(light.light_on)));
            Assert.Same(bag, In(w, () => suit.loc));
            Assert.Same(bag, In(w, () => light.loc));
            Assert.Null(In(w, () => me.get_active_held_item()));
        }
        Assert.Equal(rejected, server.ClicksRejected);

        // A suit one level deeper is not a listed item, even if the client names it directly.
        Assert.True(session.Click(InventoryRules.MenuTarget(hidden.dm_id), ClickButton.Left, ClickModifiers.Alt));
        w.Run(Second);
        Assert.Equal(rejected + 1, server.ClicksRejected);
        Assert.Equal((float)NORMAL_STYLE, In(w, () => hidden.adjusted));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_held_item_clicked_on_an_item_in_the_backpack_is_used_on_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7262, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(2 * Second);
        var me = (mob_living_carbon_human)w.MobOf(alice);
        obj_item_storage_backpack backpack = null;
        obj_item_cigarette cig = null;
        obj_item_stack_sheet_iron stored = null;
        obj_item_screwdriver screwdriver = null;
        In(w, () =>
        {
            foreach (obj_item item in new[] { me.back, me.get_item_for_held_index(1) as obj_item, me.get_item_for_held_index(2) as obj_item })
                if (item != null)
                    qdel(item);
            backpack = Dm.@new<obj_item_storage_backpack>(me.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(me.equip_to_slot_if_possible(backpack, ITEM_SLOT_BACK))));
            cig = Dm.@new<obj_item_cigarette>(backpack);
            stored = Dm.@new<obj_item_stack_sheet_iron>(backpack);
            stored.amount = 5;
            screwdriver = Dm.@new<obj_item_screwdriver>(backpack);
            return 0;
        });
        w.Run(Second);
        int runtimes = w.World.RuntimeErrorCount;

        // the client's rule: an item held, a click on an occupied cell is tg's click on that stored item
        var cell = new InvPlace(InvKind.Cell, cig.dm_id, 0, backpack.dm_id, 0);
        Assert.Equal(new InvSend(InvSendKind.StoredClick, cig.dm_id), InventoryRules.Click(cell, ClickModifiers.None, 1, held: 999));

        // a lit lighter lights the cigarette where it lies in the backpack
        var lighter = Hold<obj_item_lighter>(w, me);
        In(w, () => { Waiting.NoSleep(lighter.attack_self(me)); return 0; });
        w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(lighter.lit)), "the lighter is lit");
        ClickStored(w, alice, cig);
        Assert.True(In(w, () => Dm.truthy(cig.lit)), "the cigarette in the backpack was lit");
        Assert.True(In(w, () => cig.loc == backpack.atom_storage.real_location), "the cigarette stayed in the backpack");
        Assert.True(In(w, () => me.get_active_held_item() == lighter), "the lighter stayed in hand");

        // a stack of iron sheets: tg merges the stack in the backpack into the held one (stack.dm:808-815, item_interaction: merge(overtaking_stack)),
        // so all the sheets end up in hand
        var held = Hold<obj_item_stack_sheet_iron>(w, me, s => s.amount = 3);
        ClickStored(w, alice, stored);
        Assert.Equal(8f, In(w, () => Dm.num(held.amount)));
        Assert.True(In(w, () => QDELETED(stored)), "the stack in the backpack merged into the held one");
        Assert.True(In(w, () => me.get_active_held_item() == held), "the merged stack is in hand");

        // a pen on a screwdriver: nothing moves
        var pen = Hold<obj_item_pen>(w, me);
        ClickStored(w, alice, screwdriver);
        Assert.True(In(w, () => screwdriver.loc == backpack.atom_storage.real_location), "the screwdriver stayed in the backpack");
        Assert.True(In(w, () => me.get_active_held_item() == pen), "the pen stayed in hand");

        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
