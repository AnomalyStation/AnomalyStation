using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV1086 through a real server. SS14 faithful can equip or exchange clothing, while item actions, other presets
/// and the dedicated quick-equip key keep their own behavior.
/// </summary>
public class ZEquipGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static T Hold<T>(RealHeadlessWorld w, mob_living_carbon_human who) where T : obj_item
    {
        T item = In(w, () =>
        {
            T made = Dm.@new<T>(who.loc);
            Waiting.NoSleep(who.put_in_hands(made));
            return made;
        });
        w.Run(Second / 2);
        Assert.True(In(w, () => who.get_active_held_item() == item), "the item is in the active hand");
        return item;
    }

    private static T Wear<T>(mob_living_carbon_human who, int slot) where T : obj_item
    {
        if (who.get_item_by_slot(slot) is obj_item old)
            qdel(old);
        var item = Dm.@new<T>(who.loc);
        Assert.True(Dm.truthy(Waiting.NoSleep(who.equip_to_slot_if_possible(item, slot))));
        Assert.Same(item, who.get_item_by_slot(slot));
        return item;
    }

    // Start with empty hands and no clothing covering the slots under test.
    private static void Strip(RealHeadlessWorld w, mob_living_carbon_human who)
    {
        In(w, () =>
        {
            foreach (obj_item item in new[] { who.wear_suit, who.w_uniform, who.head, who.wear_neck,
                         who.get_item_for_held_index(1) as obj_item, who.get_item_for_held_index(2) as obj_item })
                if (item != null)
                    qdel(item);
            return 0;
        });
        w.Run(Second);
    }

    [Fact]
    public void The_use_in_hand_key_puts_on_clothing_for_the_ss14_faithful_player_only()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7601, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        var other = (mob_living_carbon_human)w.MobOf(bob);
        Strip(w, me);
        Strip(w, other);
        int runtimes = w.World.RuntimeErrorCount;
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        bob.Session.Options.LoadControlPreset(ControlPreset.Default);

        // a jumpsuit in the hand is put on by the key; the same key on the other preset keeps tg's use in hand, which does nothing to it
        var suit = Hold<obj_item_clothing_under_color_grey>(w, me);
        var otherSuit = Hold<obj_item_clothing_under_color_grey>(w, other);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        bob.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.w_uniform == suit), "SS14 faithful: Z put the jumpsuit on");
        Assert.True(In(w, () => other.w_uniform == null && other.get_active_held_item() == otherSuit), "the default preset keeps tg's rule: the jumpsuit stays in the hand");

        // a hat
        var hat = Hold<obj_item_clothing_head_helmet>(w, me);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.head == hat), "Z put the hat on");

        // laced shoes keep tg's use in hand, which ties them; a slip-on pair has no laces, so the key puts it on
        In(w, () => { if (me.shoes != null) qdel(me.shoes); return 0; }); // a new character wears sneakers
        w.Run(Second);
        var laced = Hold<obj_item_clothing_shoes_laceup>(w, me);
        float tied = In(w, () => laced.tied);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.shoes == null && me.get_active_held_item() == laced), "laced shoes stay in the hand");
        Assert.NotEqual(tied, In(w, () => laced.tied));
        In(w, () => { qdel(laced); return 0; });
        w.Run(2);
        var sandals = Hold<obj_item_clothing_shoes_sandal>(w, me);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.shoes == sandals), "Z put the slip-on shoes on");

        // The same kind of shoe still acts in hand when the slot is occupied.
        var secondPair = Hold<obj_item_clothing_shoes_laceup>(w, me);
        tied = In(w, () => secondPair.tied);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.shoes == sandals && me.get_active_held_item() == secondPair && secondPair.tied != tied));
        In(w, () => { qdel(secondPair); return 0; });
        w.Run(2);

        // The two jumpsuits are identical in appearance. Check each instance and the original hand.
        var spare = Hold<obj_item_clothing_under_color_grey>(w, me);
        float hand = In(w, () => me.active_hand_index);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.w_uniform == spare && spare.loc == me && me.active_hand_index == hand
            && me.get_active_held_item() == suit && suit.loc == me && me.get_inactive_held_item() == null));

        // a flashlight is switched on by tg's use in hand, and not put anywhere
        In(w, () => { qdel(suit); return 0; });
        w.Run(2);
        var light = Hold<obj_item_flashlight>(w, me);
        bool before = In(w, () => Dm.truthy(light.light_on));
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => Dm.truthy(light.light_on) != before && me.get_active_held_item() == light), "the flashlight switched and stayed in the hand");

        // back on the default preset the rule goes: a jumpsuit stays in the hand
        Strip(w, me);
        alice.Session.Options.LoadControlPreset(ControlPreset.Default);
        var again = Hold<obj_item_clothing_under_color_grey>(w, me);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(4 * Second);
        Assert.True(In(w, () => me.w_uniform == null && me.get_active_held_item() == again));

        // Classic TG with the fill-in enabled still leaves this clothing in hand.
        alice.Session.Options.LoadControlPreset(ControlPreset.ClassicTg);
        alice.Session.Options.UseInHandOnSelf = true;
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.w_uniform == null && me.get_active_held_item() == again));

        // With the fill-in off Z sends the plain key. The dedicated quick-equip key still works.
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        alice.Session.Options.UseInHandOnSelf = false;
        alice.Session.Keybinding(KeybindingCode.ActivateInhand);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.w_uniform == null && me.get_active_held_item() == again));
        alice.Session.Keybinding(KeybindingCode.QuickEquip);
        w.Run(6 * Second);
        Assert.True(In(w, () => me.w_uniform == again));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void Z_exchanges_plain_jumpsuits_with_the_Bald_quirk_but_refuses_an_unknown_observer_in_the_group()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7605, TimeoutSteps = 9000 });
        var alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Strip(w, me);
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        int runtimes = w.World.RuntimeErrorCount;
        var uniform = In(w, () =>
        {
            var bald = Dm.@new<datum_quirk_item_quirk_bald>();
            Assert.True(Dm.truthy(Waiting.NoSleep(bald.add_to_holder(me, unique: Dm.FALSE, announce: Dm.FALSE))));
            Assert.IsType<DmList>(me._listen_lookup[COMSIG_MOB_UNEQUIPPED_ITEM]);
            return Wear<obj_item_clothing_under_color_grey>(me, ITEM_SLOT_ICLOTHING);
        });
        var spare = Hold<obj_item_clothing_under_color_grey>(w, me);
        float hand = In(w, () => me.active_hand_index);
        bool BothPresent() => uniform.loc == me && spare.loc == me && me.active_hand_index == hand && me.get_inactive_held_item() == null;

        // An ongoing action watches the active hand alongside the foot overlay and Bald. Let it finish.
        In(w, () => Waiting.Detach(do_after(me, 3 * SECONDS, timed_action_flags: IGNORE_SLOWDOWNS, show_progress: Dm.FALSE)));
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, () => BothPresent() && me.w_uniform == uniform && me.get_active_held_item() == spare));
        Assert.NotNull(In(w, () => Dm.locate<datum_timed_action>(me._listen_lookup[COMSIG_MOB_EQUIPPED_ITEM])));
        w.Run(3 * Second);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => BothPresent() && me.w_uniform == spare && me.get_active_held_item() == uniform));

        // The quirk does act on the head slot.
        Strip(w, me);
        var helmet = In(w, () => Wear<obj_item_clothing_head_helmet>(me, ITEM_SLOT_HEAD));
        var other = Hold<obj_item_clothing_head_helmet>(w, me);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => me.head == helmet && me.get_active_held_item() == other && helmet.loc == me && other.loc == me));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void Z_exchanges_helmets_with_two_digitigrade_legs_and_still_respects_a_hand_veto()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7606, TimeoutSteps = 9000 });
        var alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Strip(w, me);
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        int runtimes = w.World.RuntimeErrorCount;
        In(w, () =>
        {
            me.dna.features[FEATURE_LEGS] = DIGITIGRADE_LEGS;
            me.set_species(typeof(datum_species_lizard));
            return 0;
        });
        w.Run(Second);
        // A jumpsuit can change the appearance of both legs. That slot remains outside the exchange.
        var uniform = In(w, () => Wear<obj_item_clothing_under_color_grey>(me, ITEM_SLOT_ICLOTHING));
        var other = Hold<obj_item_clothing_under_color_grey>(w, me);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => me.w_uniform == uniform && me.get_active_held_item() == other && uniform.loc == me && other.loc == me));
        Strip(w, me);
        var helmet = In(w, () =>
        {
            Assert.IsType<obj_item_bodypart_leg_left_digitigrade>(me.get_bodypart(BODY_ZONE_L_LEG));
            Assert.IsType<obj_item_bodypart_leg_right_digitigrade>(me.get_bodypart(BODY_ZONE_R_LEG));
            Assert.IsType<DmList>(me._listen_lookup[COMSIG_MOB_DROPPED_ITEM]);
            return Wear<obj_item_clothing_head_helmet>(me, ITEM_SLOT_HEAD);
        });
        var spare = Hold<obj_item_clothing_head_helmet>(w, me);
        float hand = In(w, () => me.active_hand_index);
        bool Exchanged() => me.head == spare && me.get_active_held_item() == helmet && me.active_hand_index == hand
            && me.get_inactive_held_item() == null && helmet.loc == me && spare.loc == me;
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, Exchanged));

        In(w, () =>
        {
            Waiting.NoSleep(me.AddComponent(typeof(datum_component_itempicky), typecacheof(typeof(obj_item_pen))));
            Assert.NotNull(me._listen_lookup[COMSIG_LIVING_TRY_PUT_IN_HAND]);
            return 0;
        });
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, Exchanged));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void Z_exchanges_a_loaded_uniform_with_full_hands_before_stowing_while_R_only_stows()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7602, TimeoutSteps = 9000 });
        var alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Strip(w, me);
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        int runtimes = w.World.RuntimeErrorCount;
        var gear = In(w, () =>
        {
            var uniform = Wear<obj_item_clothing_under_color_grey>(me, ITEM_SLOT_ICLOTHING);
            var belt = Wear<obj_item_storage_belt_utility>(me, ITEM_SLOT_BELT);
            var id = Wear<obj_item_card_id>(me, ITEM_SLOT_ID);
            var left = Wear<obj_item_pen>(me, ITEM_SLOT_LPOCKET);
            var right = Wear<obj_item_pen>(me, ITEM_SLOT_RPOCKET);
            var bag = Dm.@new<obj_item_storage_backpack>(me.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_inactive_hand(bag))));
            Waiting.NoSleep(bag.atom_storage.open_storage(me));
            return (uniform, belt, id, left, right, bag);
        });
        var spare = Hold<obj_item_clothing_under_color_blue>(w, me);
        float hand = In(w, () => me.active_hand_index);
        bool LoadoutIntact() => me.belt == gear.belt && me.wear_id == gear.id && me.l_store == gear.left && me.r_store == gear.right
            && gear.belt.loc == me && gear.id.loc == me && gear.left.loc == me && gear.right.loc == me && me.active_hand_index == hand
            && me.get_inactive_held_item() == gear.bag && me.active_storage == gear.bag.atom_storage;
        Assert.True(In(w, LoadoutIntact));

        alice.Session.Options.UseInHandOnSelf = false;
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, () => LoadoutIntact() && me.w_uniform == gear.uniform && me.get_active_held_item() == spare));
        alice.Session.Options.UseInHandOnSelf = true;
        // A garment that would delete itself on removal stays worn. The open bag must not take the spare.
        float? flags = In(w, () => gear.uniform.item_flags);
        In(w, () => { Dm.combine(ref gear.uniform.item_flags, DROPDEL); return 0; });
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, () => LoadoutIntact() && me.w_uniform == gear.uniform && !QDELETED(gear.uniform)
            && me.get_active_held_item() == spare && spare.loc == me));
        In(w, () => { gear.uniform.item_flags = flags; return 0; });

        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => LoadoutIntact() && me.w_uniform == spare && me.get_active_held_item() == gear.uniform
            && spare.loc == me && gear.uniform.loc == me));

        alice.Session.Keybinding(KeybindingCode.QuickEquip);
        w.Run(2 * Second);
        Assert.True(In(w, () => LoadoutIntact() && me.w_uniform == spare && me.get_active_held_item() == null && gear.uniform.loc == gear.bag));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void Z_preserves_both_garments_on_refusal_interruption_and_a_new_restriction_during_equip()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7603, TimeoutSteps = 9000 });
        var alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Strip(w, me);
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        int runtimes = w.World.RuntimeErrorCount;
        var hat = In(w, () => Wear<obj_item_clothing_head_helmet>(me, ITEM_SLOT_HEAD));
        var spare = Hold<obj_item_clothing_head_helmet>(w, me);
        float hand = In(w, () => me.active_hand_index);
        bool Unchanged() => me.head == hat && me.get_item_for_held_index(hand) == spare && hat.loc == me && spare.loc == me;
        In(w, () => { ADD_TRAIT(hat, TRAIT_NODROP, "test"); return 0; });
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, () => Unchanged() && me.active_hand_index == hand && me.get_inactive_held_item() == null));

        In(w, () => { REMOVE_TRAIT(hat, TRAIT_NODROP, "test"); spare.equip_delay_self = 3 * SECONDS; return 0; });
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, () => Unchanged() && CarriedStorages.IsClaimed(me, spare) && CarriedStorages.IsClaimed(me, hat)));
        alice.Session.Keybinding(KeybindingCode.SwapHands);
        w.Run(4 * Second);
        Assert.True(In(w, () => Unchanged() && me.get_active_held_item() == null && me.get_inactive_held_item() == spare
            && !CarriedStorages.IsClaimed(me, spare) && !CarriedStorages.IsClaimed(me, hat)));

        alice.Session.Keybinding(KeybindingCode.SwapHands);
        w.Run(Second);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        In(w, () => { ADD_TRAIT(hat, TRAIT_NODROP, "test"); return 0; });
        w.Run(4 * Second);
        Assert.True(In(w, () => Unchanged() && me.active_hand_index == hand));
        In(w, () => { REMOVE_TRAIT(hat, TRAIT_NODROP, "test"); return 0; });
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, Unchanged));
        w.Run(4 * Second);
        Assert.True(In(w, () => me.head == spare && me.get_active_held_item() == hat && me.get_inactive_held_item() == null
            && me.active_hand_index == hand && hat.loc == me && spare.loc == me));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void Z_prefers_a_free_worn_slot_and_requires_a_replacement_suit_to_accept_the_stored_item()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7604, TimeoutSteps = 9000 });
        var alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        Strip(w, me);
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        int runtimes = w.World.RuntimeErrorCount;
        var hat = In(w, () => Wear<obj_item_clothing_head_helmet>(me, ITEM_SLOT_HEAD));
        var flexible = Hold<obj_item_clothing_head_helmet>(w, me);
        In(w, () => flexible.slot_flags = ITEM_SLOT_HEAD | ITEM_SLOT_NECK);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(Second);
        Assert.True(In(w, () => me.head == hat && me.wear_neck == flexible && me.get_active_held_item() == null));

        var (vest, tool) = In(w, () =>
        {
            var worn = Wear<obj_item_clothing_suit_armor_vest>(me, ITEM_SLOT_OCLOTHING);
            worn.allowed = Dm.list(typeof(obj_item_wrench));
            return (worn, Wear<obj_item_wrench>(me, ITEM_SLOT_SUITSTORE));
        });
        var replacement = Hold<obj_item_clothing_suit_armor_vest>(w, me);
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => me.wear_suit == vest && me.s_store == tool && tool.loc == me && me.get_active_held_item() == replacement));
        In(w, () => { replacement.allowed = Dm.list(typeof(obj_item_wrench)); return 0; });
        alice.Session.RunVerb(PlayOptions.UseHeldVerb);
        w.Run(2 * Second);
        Assert.True(In(w, () => me.wear_suit == replacement && me.s_store == tool && tool.loc == me
            && me.get_active_held_item() == vest && vest.loc == me && me.get_inactive_held_item() == null));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
