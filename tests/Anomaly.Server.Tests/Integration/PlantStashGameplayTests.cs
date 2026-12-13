using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>DV1087. A player hides one small item in a potted plant and retrieves it through the storage window.</summary>
public class PlantStashGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    private static void Click(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom target, ClickButton button = ClickButton.Left)
    {
        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Entity, target.dm_id, 0, 0, 0, 16, 16), button, ClickModifiers.None));
        w.Run(Second);
    }

    private static T Hold<T>(RealHeadlessWorld w, mob_living_carbon_human me) where T : obj_item => In(w, () =>
    {
        T item = Dm.@new<T>(get_turf(me));
        Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_active_hand(item))));
        return item;
    });

    [Fact]
    public void A_small_item_hides_in_a_plant_a_bigger_one_does_not_and_it_comes_back_out()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 8133, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Do(w, () =>
        {
            foreach (object held in Dm.each(me.held_items.Copy()))
                if (held is obj_item old)
                    qdel(old);
        });
        var plant = In(w, () => Dm.@new<obj_item_kirbyplants_random>(get_turf(me)));
        w.Run(Second);
        int runtimes = w.World.RuntimeErrorCount;

        foreach (Type small in new[] { typeof(obj_item_trash_can), typeof(obj_item_knife_kitchen), typeof(obj_item_gun_ballistic_automatic_pistol) })
        {
            obj_item item = In(w, () =>
            {
                var made = (obj_item)Dm.@new(small, get_turf(me));
                Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_active_hand(made))));
                return made;
            });
            Click(w, alice, plant);
            Assert.True(In(w, () => item.loc == plant && me.get_active_held_item() == null), $"the {small.Name} went into the plant");

            // a plant holding one item takes no other
            obj_item second = Hold<obj_item_trash_can>(w, me);
            Click(w, alice, plant);
            Assert.True(In(w, () => second.loc == me && item.loc == plant), "a full plant refused a second item");
            Do(w, () => qdel(second));

            // The client sends a screen click on the storage cell.
            Click(w, alice, plant, ClickButton.Right);
            Assert.True(In(w, () => Dm.truthy(Dm.@in(me, plant.atom_storage.is_using))), "the plant opened");
            var window = new ContainerLayout(HudGroup.Storage);
            window.Rebuild(alice.Session.Replica.ScreenGroup(HudGroup.Storage), alice.Session.Replica);
            Assert.True(window.IsOpen, "the plant's window is on the screen");
            ContainerCell cell = window.Cells.Single(c => c.Role == ContainerCellRole.Item);
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, cell.EntryId, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.True(In(w, () => item.loc == me && me.get_active_held_item() == item), "the item came back out into the hand");
            Do(w, () => qdel(item));
            w.Run(Second);
        }

        // a toolbox is too big
        var toolbox = Hold<obj_item_storage_toolbox_mechanical>(w, me);
        Click(w, alice, plant);
        Assert.True(In(w, () => toolbox.loc == me && Dm.length(plant.contents) == 0), "a toolbox did not fit");
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void Trimming_with_a_knife_does_not_also_hide_the_knife()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 8134, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Do(w, () =>
        {
            foreach (object held in Dm.each(me.held_items.Copy()))
                if (held is obj_item old)
                    qdel(old);
            ADD_TRAIT(me, TRAIT_BONSAI, "test");
        });
        var plant = In(w, () => Dm.@new<obj_item_kirbyplants_organic_plant3>(get_turf(me)));
        w.Run(Second);
        var knife = Hold<obj_item_knife_kitchen>(w, me);
        int runtimes = w.World.RuntimeErrorCount;

        Click(w, alice, plant);
        Assert.True(In(w, () => knife.loc == me), "the knife is still in the hand while the trim is under way");
        w.Run(3 * Second);
        Assert.Equal(("plant-04", true, 0), In(w, () => (Dm.str(plant.base_icon_state), knife.loc == me && me.get_active_held_item() == knife, Dm.length(plant.contents))));

        // without the skill, the click hides the knife
        Do(w, () => REMOVE_TRAIT(me, TRAIT_BONSAI, "test"));
        Click(w, alice, plant);
        Assert.True(In(w, () => knife.loc == plant), "without the skill the knife hid in the plant");
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
