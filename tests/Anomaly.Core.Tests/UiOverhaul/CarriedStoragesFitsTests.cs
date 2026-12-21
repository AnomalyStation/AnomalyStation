using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.UiOverhaul;

/// <summary>
/// DV1726: where an item dragged in the Tab inventory fits (<see cref="CarriedStorages.FitsOf"/>), in a booted toy room with Alice (a jumpsuit, a
/// backpack, a utility belt, a screwdriver in her active hand) next to Bob (a jumpsuit, shoes). Every place is asked tg's own check, silently.
/// </summary>
public class CarriedStoragesFitsTests
{
    private const int Second = 20;
    private const string Drag = "left=1;button=left;drag=left";

    private sealed class ChatCapture : IMessageSink
    {
        public List<string> Lines { get; } = new();
        public void Chat(object target, DmList message) => Lines.Add(Dm.str(message["html"] ?? message["text"]));
        public void Output(object target, string text) => Lines.Add(text);
        public void Balloon(object viewer, object atom, string text) => Lines.Add("balloon:" + text);
    }

    private sealed record Rig(AudioRoom R, mob_living_carbon_human Alice, mob_living_carbon_human Bob, obj_item Backpack, obj_item Belt,
        obj_item Screwdriver, ChatCapture Chat);

    private static Rig Build(ulong seed)
    {
        var r = new AudioRoom(12, 9, seed: seed);
        mob_living_carbon_human alice = r.Join(4, 4, "Alice");
        mob_living_carbon_human bob = r.Join(5, 4, "Bob");
        r.Step(Second);
        var chat = new ChatCapture();
        PresentationSinks.Of(r.World).Messages = chat;
        obj_item backpack = null, belt = null, screwdriver = null;
        r.In(() =>
        {
            Wear(alice, Dm.@new<obj_item_clothing_under_color_grey>(alice.loc as atom), ITEM_SLOT_ICLOTHING);
            backpack = Wear(alice, Dm.@new<obj_item_storage_backpack>(alice.loc as atom), ITEM_SLOT_BACK);
            belt = Wear(alice, Dm.@new<obj_item_storage_belt_utility>(alice.loc as atom), ITEM_SLOT_BELT);
            screwdriver = Dm.@new<obj_item_screwdriver>(alice.loc as atom);
            Assert.True(Dm.truthy(Waiting.NoSleep(alice.put_in_active_hand(screwdriver))));
            Wear(bob, Dm.@new<obj_item_clothing_under_color_grey>(bob.loc as atom), ITEM_SLOT_ICLOTHING);
            Wear(bob, Dm.@new<obj_item_clothing_shoes_sneakers_black>(bob.loc as atom), ITEM_SLOT_FEET);
        });
        r.Step(1);
        chat.Lines.Clear();
        return new Rig(r, alice, bob, backpack, belt, screwdriver, chat);
    }

    private static obj_item Wear(mob_living_carbon_human who, obj_item item, int slot)
    {
        Assert.True(Dm.truthy(Waiting.NoSleep(who.equip_to_slot_if_possible(item, slot))), "worn in " + slot);
        return item;
    }

    private static ItemFits Fits(Rig g, obj_item item) => g.R.In(() => CarriedStorages.FitsOf(g.Alice, item.dm_id));

    private static void OpenBobsMenu(Rig g)
    {
        g.R.Command(() => ClientSeam.Drop(g.Alice.client, g.Bob, g.Alice, Drag, Drag, 5));
        g.R.Step(Second);
    }

    [Fact]
    public void AHeldScrewdriverFitsTheOtherHandThePocketsAndBothStoragesAndNothingIsSaid()
    {
        var g = Build(9701);
        ItemFits fits = Fits(g, g.Screwdriver);
        int other = 3 - (int)g.R.In(() => Dm.num(g.Alice.active_hand_index));
        Assert.Equal(1 << (other - 1), fits.Hands);
        Assert.Equal(ITEM_SLOT_LPOCKET | ITEM_SLOT_RPOCKET, fits.Slots & (ITEM_SLOT_LPOCKET | ITEM_SLOT_RPOCKET));
        Assert.Equal(0, fits.Slots & (ITEM_SLOT_HEAD | ITEM_SLOT_FEET | ITEM_SLOT_BELT | ITEM_SLOT_BACK)); // no head or feet; the belt and back are worn
        Assert.Equal(new[] { g.Backpack.dm_id, g.Belt.dm_id }.Order(), fits.Storages.Order());
        Assert.Equal(0, fits.StripWindow);
        Assert.Empty(g.Chat.Lines);
        g.R.AssertNoRuntimes();
    }

    [Fact]
    public void AnItemNotInTheOwnInventoryOrAHandItemFitsNowhere()
    {
        var g = Build(9702);
        var loose = g.R.In(() => Dm.@new<obj_item_screwdriver>(g.Alice.loc as atom));
        Assert.Equal(ItemFits.None, Fits(g, loose));
        g.R.In(() => g.Screwdriver.item_flags = (int)Dm.num(g.Screwdriver.item_flags) | (int)ABSTRACT);
        Assert.Equal(ItemFits.None, Fits(g, g.Screwdriver));
        g.R.AssertNoRuntimes();
    }

    [Fact]
    public void TheStripWindowsEmptyHandsTakeItWhileBobIsAwakeAndNotOnceHeIsOut()
    {
        var g = Build(9703);
        OpenBobsMenu(g);
        ItemFits awake = Fits(g, g.Screwdriver);
        Assert.True(awake.StripWindow > 0);
        Assert.Contains("left_hand", awake.StripKeys);
        Assert.Contains("right_hand", awake.StripKeys);
        Assert.Contains("left_pocket", awake.StripKeys);
        Assert.DoesNotContain("jumpsuit", awake.StripKeys); // worn already
        Assert.DoesNotContain("head", awake.StripKeys); // tg's mob_can_equip: a screwdriver is no hat

        g.R.In(() => Waiting.NoSleep(g.Bob.Unconscious(60 * Second)));
        g.R.Step(1);
        ItemFits out_ = Fits(g, g.Screwdriver);
        // put_in_hand_check: no MOBILITY_PICKUP, as the strip menu's "doesn't fit in that place!" says
        Assert.DoesNotContain("left_hand", out_.StripKeys);
        Assert.DoesNotContain("right_hand", out_.StripKeys);
        Assert.Empty(g.Chat.Lines);
        g.R.AssertNoRuntimes();
    }
}
