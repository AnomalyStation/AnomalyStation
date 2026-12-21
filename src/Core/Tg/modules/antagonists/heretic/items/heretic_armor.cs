// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_armor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The eldritch robes and their hood (heretic_armor.dm:1-99), the armour the Armorer's Ritual makes, and the Scorched Mantle of the
// Path of Ash, the Path of Rust and the Path of Void; the robes of the Paths of Flesh, Blade, Cosmos, Knock and Moon are below.
using System.Collections.Immutable;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Eldritch armor. Looks cool, hood lets you cast heretic spells.
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:6
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch : obj_item_clothing_suit_hooded_cultrobes
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:27
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (texture_type != null)
            Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_CHEST, texture_type));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:32
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot_flags, slot)))
            return;
        if (!IS_HERETIC(user))
        {
            robes_side_effect(user as mob_living);
            return;
        }
        // Heretic equipped the robes? Grant them the effects
        on_robes_gained(user as mob_living);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:42
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        on_robes_lost(user as mob_living);
        return dot;
    }

    /// Adds effects to the user when they equip their robes
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:47
    public virtual void on_robes_gained(mob_living user = null)
    {
    }

    /// Removes any effects that our robes have, returns `TRUE` if the item dropped was not robes
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:51
    public virtual void on_robes_lost(mob_living user = null)
    {
    }

    /// Applies a punishment to the user when the robes are equipped
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:55
    public virtual void robes_side_effect(mob_living user = null)
    {
        // SHOULD_NOT_SLEEP: a sleep here would break the timing.
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:58
    public virtual bool is_equipped(mob wearer = null)
        => Dm.truthy(Dm.bitand(wearer.get_slot_by_item(this), slot_flags));

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:61
    public override void on_hood_up(obj_item_clothing_head_hooded hood = null)
    {
        hood_up = TRUE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:64
    public override void on_hood_down(obj_item_clothing_head_hooded hood = null)
    {
        hood_up = FALSE;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:67
public partial class obj_item_clothing_head_hooded_cult_hoodie_eldritch : obj_item_clothing_head_hooded_cult_hoodie
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:82
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (texture_type != null)
            Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_HEAD, texture_type));
        return dot;
    }
}

// Ash
// Prevents fire from decaying while worn, also passively generates fire via the toggle
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:102
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_ash : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:123
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_radiation_protected_clothing)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:127
    public override void on_robes_gained(mob_living user = null)
    {
        if (!isliving(user))
            return;
        user.fire_stack_decay_rate = 0;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:133
    public override void on_robes_lost(mob_living user = null)
    {
        if (!isliving(user))
            return;
        user.fire_stack_decay_rate = Dm.initial(user, (mob_living p) => p.fire_stack_decay_rate);
        if (Dm.truthy(flame_generation))
            toggle_flames(user);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:141
    public override void robes_side_effect(mob_living user = null)
    {
        if (user is not mob_living_carbon victim)
            return;
        int iteration = 0;
        foreach (obj_item_bodypart limb in Dm.each<obj_item_bodypart>(victim.get_bodyparts()))
        {
            if (limb is obj_item_bodypart_head || limb is obj_item_bodypart_chest)
                continue;
            iteration++;
            _addtimer(Dm.@new<datum_callback>(this, nameof(burn_limbs), limb), 1 * SECONDS * iteration, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 149);
        }
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:152
    public virtual void burn_limbs(obj_item_bodypart limb = null)
    {
        if (QDELETED(limb) || limb.owner == null || !is_equipped(limb.owner))
            return;
        Waiting.NoSleep(limb.dismember(BURN));
    }

    /// Starts/Stops the passive generation of fire stacks on our wearer
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:168
    public virtual void toggle_flames(mob_living user = null)
    {
        flame_generation = Dm.truthy(flame_generation) ? FALSE : TRUE;

        if (Dm.truthy(flame_generation))
            START_PROCESSING(SSobj, this);
        else
        {
            Waiting.NoSleep(user.extinguish());
            STOP_PROCESSING(SSobj, this);
        }

        user.balloon_alert(user, Dm.truthy(flame_generation) ? I18n.T("enabled") : I18n.T("disabled"));
        user.fire_stack_decay_rate = Dm.truthy(flame_generation) ? 0 : Dm.initial(user, (mob_living p) => p.fire_stack_decay_rate);
        // Extinguishes the wearer after they disable the flames
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:181
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!(flame_creation <= world.time)) // !COOLDOWN_FINISHED(src, flame_creation)
            return null;
        if (loc is not mob_living wearer)
        {
            STOP_PROCESSING(SSobj, this);
            flame_generation = FALSE;
            return null;
        }
        flame_creation = world.time + 5 * SECONDS; // COOLDOWN_START(src, flame_creation, 5 SECONDS)
        Waiting.NoSleep(wearer.adjust_fire_stacks(1));
        wearer.ignite_mob(TRUE);
        return null;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:162
public partial class datum_action_item_action_toggle_flames : datum_action_item_action_toggle
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:162
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        if (target is not obj_item_clothing_suit_hooded_cultrobes_eldritch_ash item_target)
            return FALSE;
        item_target.toggle_flames(owner as mob_living);
        await DmTask.CompletedTask;
        return null;
    }
}

// Rust
// Gains more armor while standing on top of rust. Has an animated overlay
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:851
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_rust : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:870
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        object_overlay ??= image(icon, icon_state: "rust_armor_overlay");
        hood_object_overlay ??= image("icons/obj/clothing/head/helmet.dmi", icon_state: "rust_armor_overlay");
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:876
    public override void on_robes_gained(mob_living user = null)
    {
        base.on_robes_gained(user);
        RegisterSignal(user, COMSIG_MOVABLE_MOVED, nameof(on_move));
        register_turf_listener(user);
        rust_overlay = Dm.@new<atom_movable>();
        rust_overlay.icon = "icons/mob/clothing/suits/armor.dmi";
        rust_overlay.render_target = "*rust_overlay_" + REF(rust_overlay);
        rust_overlay.vis_flags = Dm.bitor(Dm.bitor(Dm.bitor(rust_overlay.vis_flags, VIS_INHERIT_DIR), VIS_INHERIT_LAYER), VIS_INHERIT_ID);
        Dm.append(user.vis_contents, rust_overlay); // Should be invisible, we just update the sprite as needed

        update_appearance(UPDATE_ICON);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:889
    public override void on_robes_lost(mob_living user = null)
    {
        base.on_robes_lost(user);
        UnregisterSignal(user, COMSIG_MOVABLE_MOVED);
        if (listening_turf != null)
        {
            UnregisterSignal(listening_turf, SIGNAL_ADDTRAIT(TRAIT_RUSTY));
            listening_turf = null;
        }
        Dm.remove(user.vis_contents, rust_overlay);
        rusted = FALSE;
        set_armor(typeof(datum_armor_eldritch_armor_rust));

        REMOVE_TRAIT(user, TRAIT_PIERCEIMMUNE, REF(this));
        cut_overlay(object_overlay);
        QDEL_NULL(ref rust_overlay);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:906
    public override void robes_side_effect(mob_living user = null)
    {
        base.robes_side_effect(user);
        if (user is not mob_living_carbon victim)
            return;
        var organ_list = victim.organs;
        if (!Dm.truthy(Dm.length(organ_list)))
            return;

        int iteration = 0;
        float organs_to_puke = rand(1, 3);
        foreach (var to_puke in Dm.each(organ_list))
        {
            if (iteration > organs_to_puke)
                break;
            iteration++;
            _addtimer(Dm.@new<datum_callback>(this, nameof(vomit_your_guts_out), victim), 1 * SECONDS * iteration, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 921);
        }
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:924
    public virtual async DmTask vomit_your_guts_out(mob_living_carbon victim = null)
    {
        if (QDELETED(victim) || !is_equipped(victim))
            return;
        await victim.vomit(Dm.bitor(Dm.bitor(Dm.bitor(MOB_VOMIT_BLOOD, MOB_VOMIT_MESSAGE), MOB_VOMIT_HARM), MOB_VOMIT_FORCE));
        await victim.spew_organ(rand(4, 6));
    }

    /// Keeps our turf rust listener aligned with where the wearer currently stands.
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:930
    public virtual void register_turf_listener(mob source = null)
    {
        var new_turf = get_turf(source);
        if (listening_turf == new_turf)
            return;
        if (listening_turf != null)
            UnregisterSignal(listening_turf, SIGNAL_ADDTRAIT(TRAIT_RUSTY));
        listening_turf = new_turf;
        if (listening_turf != null)
            RegisterSignal(listening_turf, SIGNAL_ADDTRAIT(TRAIT_RUSTY), nameof(on_turf_became_rusty));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:940
    [SignalHandler]
    public virtual void on_turf_became_rusty(turf source = null, object rust_trait = null)
    {
        if (loc is not mob_living wearer || !is_equipped(wearer))
            return;
        update_rust_state(wearer);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:946
    public virtual void update_rust_state(mob source = null)
    {
        if (Dm.truthy(source.is_touching_rust()))
        {
            set_armor(typeof(datum_armor_eldritch_armor_rust_on_rust));

            ADD_TRAIT(source, TRAIT_PIERCEIMMUNE, REF(this));
            rust_grace_period = 0; // COOLDOWN_RESET
            if (Dm.truthy(rusted)) // Already rusted, don't update overlay
                return;
            rusted = TRUE;
            update_rust();
        }
        else
        {
            if (!Dm.truthy(rusted)) // Already unrusted, don't update overlay
                return;
            // Start the timer for the first time we step off rust
            if (rust_grace_period == 0) // !COOLDOWN_STARTED
            {
                rust_grace_period = world.time + 1 * SECONDS; // COOLDOWN_START
                return;
            }
            if (!(rust_grace_period <= world.time)) // !COOLDOWN_FINISHED
                return;

            // *Actually* remove the effects after our grace period expires.
            // Keep in mind since we call updates `on_move` this means you can technically stand still to keep the benefits.
            rust_grace_period = 0;
            set_armor(typeof(datum_armor_eldritch_armor_rust));
            REMOVE_TRAIT(source, TRAIT_PIERCEIMMUNE, REF(this));
            rusted = FALSE;
            update_rust();
        }
    }

    /*
     * Signal proc for [COMSIG_MOVABLE_MOVED].
     *
     * Checks if our armor values should be increased on the new turf
     */
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:984
    [SignalHandler]
    public virtual void on_move(mob source = null, atom old_loc = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        register_turf_listener(source);
        update_rust_state(source);
    }

    /// Updates the icon of our overlay and applies the animation
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:990
    public virtual void update_rust()
    {
        // Animation + Update the overlay sprite on our armor
        if (!Dm.truthy(rusted))
        {
            if (rust_overlay != null)
            {
                rust_overlay.icon_state = null;
                flick(worn_icon_state + "_off", rust_overlay);
            }
            cut_overlay(object_overlay);
            hood?.cut_overlay(hood_object_overlay);
            return;
        }
        if (rust_overlay != null)
        {
            rust_overlay.icon_state = worn_icon_state + "_overlay";
            flick(worn_icon_state + "_on", rust_overlay);
        }
        add_overlay(object_overlay);
        hood?.add_overlay(hood_object_overlay);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1003
    public override object worn_overlays(mutable_appearance standing = null, float? isinhands = null, object icon_file = null, float? bodyshape = null)
    {
        bodyshape ??= NONE;
        object dot = base.worn_overlays(standing, isinhands, icon_file, bodyshape);
        // Visual-only previews and non-heretics have no animated rust target.
        if (rust_overlay == null)
            return dot;
        // Should basically catch toggling the hood on/off while standing on rust
        rust_overlay.icon_state = Dm.truthy(rusted) ? worn_icon_state + "_overlay" : null;
        var rust_appearance = mutable_appearance() as mutable_appearance;
        rust_appearance.render_source = rust_overlay.render_target;
        Dm.append(ref dot, rust_appearance);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1018
public partial class obj_item_clothing_head_hooded_cult_hoodie_eldritch_rust : obj_item_clothing_head_hooded_cult_hoodie_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1026
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot_flags, slot)))
        {
            UnregisterSignal(user, COMSIG_MOVABLE_MOVED);
            return;
        }
        RegisterSignal(user, COMSIG_MOVABLE_MOVED, nameof(on_move));
    }

    /*
     * Signal proc for [COMSIG_MOVABLE_MOVED].
     *
     * Checks if our armor values should be increased on the new turf
     */
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1038
    [SignalHandler]
    public virtual void on_move(mob source = null, atom old_loc = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        var mover_turf = get_turf(source);
        if (HAS_TRAIT(mover_turf, TRAIT_RUSTY))
            set_armor(typeof(datum_armor_eldritch_armor_rust_on_rust));
        else
            set_armor(typeof(datum_armor_eldritch_armor_rust));
    }
}

// Void
// Gives you a short stealth when you are hit
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1065
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_void : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1079
    public override void on_robes_lost(mob_living user = null)
    {
        base.on_robes_lost(user);
        if (!Dm.truthy(timeleft(stealth_timer)))
            return;
        // Remove from stealth when you lose the robes
        deltimer(stealth_timer);
        end_stealth(user as mob_living_carbon_human);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1087
    public override void robes_side_effect(mob_living user = null)
    {
        base.robes_side_effect(user);
        user.adjust_bodytemperature(-INFINITY);
        ADD_TRAIT(user, TRAIT_HYPOTHERMIC, REF(this));
        if (!isliving(user))
            return;
        Waiting.NoSleep(user.apply_status_effect(typeof(datum_status_effect_frozenstasis_irresistable)));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1096
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        object dot = await base.hit_reaction(owner, hitby, attack_text, final_block_chance, damage, attack_type, damage_type);
        if (!(stealth_cooldown <= world.time)) // !COOLDOWN_FINISHED(src, stealth_cooldown)
            return dot;
        stealth_cooldown = world.time + 20 * SECONDS; // COOLDOWN_START(src, stealth_cooldown, 20 SECONDS)
        stealth_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(end_stealth), owner), 5 * SECONDS, TIMER_STOPPABLE, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 1101);
        owner.alpha = 0;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1105
    public virtual void end_stealth(mob_living_carbon_human owner = null)
    {
        animate(owner, Dm.named("time", 1 * SECONDS), Dm.named("alpha", Dm.initial(owner, (mob_living_carbon_human p) => p.alpha)));
    }
}

// Void cloak. Turns invisible with the hood up, lets you hide stuff.
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1126
public partial class obj_item_clothing_head_hooded_cult_hoodie_void : obj_item_clothing_head_hooded_cult_hoodie
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1141
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_traits(Dm.list(TRAIT_NO_STRIP, TRAIT_EXAMINE_SKIP), INNATE_TRAIT);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1145
public partial class obj_item_clothing_suit_hooded_cultrobes_void : obj_item_clothing_suit_hooded_cultrobes
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1169
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(create_storage(storage_type: typeof(datum_storage_pockets_void_cloak)));
        make_visible();
        ADD_TRAIT(this, TRAIT_CONTRABAND_BLOCKER, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1175
    public override void on_hood_up(obj_item_clothing_head_hooded hood = null)
    {
        hood_up = TRUE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1178
    public override void on_hood_down(obj_item_clothing_head_hooded hood = null)
    {
        hood_up = FALSE;
        make_visible();
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1181
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (Dm.truthy(Dm.bitand(slot, ITEM_SLOT_OCLOTHING)))
        {
            RegisterSignal(user, COMSIG_MOB_EQUIPPED_ITEM, nameof(hide_item));
            RegisterSignal(user, COMSIG_MOB_UNEQUIPPED_ITEM, nameof(show_item));
        }
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1186
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        UnregisterSignal(user, Dm.list(COMSIG_MOB_UNEQUIPPED_ITEM, COMSIG_MOB_EQUIPPED_ITEM));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1190
    [SignalHandler]
    public virtual void hide_item(datum source = null, obj_item item = null, object slot = null)
    {
        if (Dm.truthy(Dm.bitand(slot, ITEM_SLOT_SUITSTORE)))
            item.add_traits(Dm.list(TRAIT_NO_STRIP, TRAIT_NO_WORN_ICON, TRAIT_EXAMINE_SKIP), REF(this));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1195
    [SignalHandler]
    public virtual void show_item(datum source = null, obj_item item = null, object slot = null)
    {
        item.remove_traits(Dm.list(TRAIT_NO_STRIP, TRAIT_NO_WORN_ICON, TRAIT_EXAMINE_SKIP), REF(this));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1199
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (!IS_HERETIC(user) || !Dm.truthy(hood_up))
            return dot;

        // Let examiners know this works as a focus only if the hood is down
        Dm.append(ref dot, span_notice(I18n.T("Allows you to cast heretic spells while the hood is down.")));
        Dm.append(ref dot, span_notice(I18n.T("Is space worthy as long as the hood is down.")));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1208
    public override object can_create_hood()
    {
        if (!isliving(loc))
            throw new DmCrashException(Dm.text("[] attempted to make a hood on a non-living thing: []", this, loc), "code/modules/antagonists/heretic/items/heretic_armor.dm", 1210);
        var wearer = (mob_living)loc;
        if (IS_HERETIC_OR_MONSTER(wearer))
            return TRUE;

        loc.balloon_alert(loc as mob, I18n.T("can't get the hood up!"));
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1217
    public override async DmTask on_hood_created(obj_item_clothing_head_hooded hood = null)
    {
        await base.on_hood_created(hood);
        make_invisible();
    }

    /// Makes our cloak "invisible". Not the wearer, the cloak itself.
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1222
    public virtual void make_invisible()
    {
        add_traits(Dm.list(TRAIT_NO_STRIP, TRAIT_EXAMINE_SKIP), REF(this));
        flags_cover = Dm.bitor(flags_cover, ALLOW_SURGERY_THROUGH);

        if (isliving(loc))
        {
            loc.remove_traits(Dm.list(TRAIT_RESISTLOWPRESSURE, TRAIT_RESISTCOLD), REF(this));
            loc.balloon_alert(loc as mob, I18n.T("cloak hidden"));
            loc.visible_message(span_notice(I18n.T("Light shifts around [], making the cloak around them invisible!", loc)));
        }
    }

    /// Makes our cloak "visible" again.
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:1235
    public virtual void make_visible()
    {
        remove_traits(Dm.list(TRAIT_NO_STRIP, TRAIT_EXAMINE_SKIP), REF(this));
        flags_cover = Dm.bitand(flags_cover, ~ALLOW_SURGERY_THROUGH);

        if (isliving(loc))
        {
            loc.add_traits(Dm.list(TRAIT_RESISTLOWPRESSURE, TRAIT_RESISTCOLD), REF(this));
            loc.balloon_alert(loc as mob, I18n.T("cloak revealed"));
            loc.visible_message(span_notice(I18n.T("A kaleidoscope of colours collapses around [], a cloak appearing suddenly around their person!", loc)));
        }
    }
}

// Flesh
// Emits a healing aura that affects any heretic summons (excluding the heretic himself)
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:426
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_flesh : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:437
    public override void on_robes_gained(mob_living user = null)
    {
        Waiting.NoSleep(gain_healing_aura(user));
    }

    // The body of on_robes_gained: AddComponent is async
    private async DmTask gain_healing_aura(mob_living user)
    {
        healing_aura = await user.AddComponent(
            typeof(datum_component_aura_healing),
            Dm.named("range", 15),
            Dm.named("brute_heal", 3),
            Dm.named("burn_heal", 3),
            Dm.named("blood_heal", 3),
            Dm.named("suffocation_heal", 3),
            Dm.named("stamina_heal", 15),
            Dm.named("simple_heal", 3),
            Dm.named("requires_visibility", FALSE),
            Dm.named("limit_to_trait", TRAIT_HERETIC_SUMMON),
            Dm.named("healing_color", COLOR_RED),
            Dm.named("self_heal", FALSE)) as datum_component;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:453
    public override void on_robes_lost(mob_living user = null)
    {
        QDEL_NULL(ref healing_aura);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:456
    public override void robes_side_effect(mob_living user = null)
    {
        if (user is not mob_living_carbon victim)
            return;
        int iteration = 0;
        foreach (obj_item_bodypart limb in Dm.each<obj_item_bodypart>(victim.get_bodyparts()))
        {
            iteration++;
            _addtimer(Dm.@new<datum_callback>(limb, nameof(obj_item_bodypart.force_wound_upwards), typeof(datum_wound_slash_flesh_critical)), 1 * SECONDS * iteration, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 463);
        }
    }
}

// Blade
// Is shock-proof and gives you baton resistance
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:214
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_blade : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:225
    public override void on_robes_gained(mob_living user = null)
    {
        base.on_robes_gained(user);
        user.add_traits(Dm.list(TRAIT_SHOCKIMMUNE, TRAIT_BATON_RESISTANCE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:229
    public override void on_robes_lost(mob_living user = null)
    {
        base.on_robes_lost(user);
        user.remove_traits(Dm.list(TRAIT_SHOCKIMMUNE, TRAIT_BATON_RESISTANCE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:235
    public override void robes_side_effect(mob_living user = null)
    {
        Waiting.NoSleep(start_throwing_blades(user));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:238
    public virtual DmTask start_throwing_blades(mob_living target = null)
    {
        if (Dm.truthy(murdering_with_blades))
            return DmTask.CompletedTask;
        murdering_with_blades = TRUE;

        float delay = 2 * SECONDS;
        int knives = 100;
        for (int knife = 1; knife <= knives; knife++)
        {
            if (!should_keep_cutting(target))
                break;
            _addtimer(Dm.@new<datum_callback>(this, nameof(cut_em_good), target), delay * knife, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 247);
            delay = max(0.5f * SECONDS, delay - 0.1f * SECONDS);
        }

        murdering_with_blades = FALSE;
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:253
    public virtual bool should_keep_cutting(mob_living target = null)
    {
        if (Dm.eq(target.stat, DEAD) || !is_equipped(target))
            return false;
        return true;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:258
    public virtual void cut_em_good(mob_living target = null)
    {
        if (!should_keep_cutting(target))
            return;
        var valid_turfs = get_blade_turfs(get_turf(target)) as DmList;
        if (Dm.length(valid_turfs) == 0)
        {
            if (target is mob_living_carbon carbon_target)
            {
                var limb = pick(carbon_target.get_bodyparts()) as obj_item_bodypart;
                Waiting.NoSleep(limb.force_wound_upwards(typeof(datum_wound_slash_flesh_severe)));
            }
            return;
        }
        throw_blade(pick(valid_turfs) as turf, target);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:270
    public virtual object get_blade_turfs(atom user = null)
    {
        var turfs_around_us = get_perimeter(user, 4) as DmList;
        var valid_turfs = Dm.list();
        foreach (turf_open valid_turf in Dm.each<turf_open>(turfs_around_us))
        {
            if (!Dm.truthy(Waiting.NoSleep(valid_turf.is_blocked_turf())) && !Dm.eq(get_angle(valid_turf, user), 180))
                LAZYOR(ref valid_turfs, valid_turf);
        }
        return valid_turfs;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:306
    public virtual void throw_blade(turf target_turf = null, atom user = null)
    {
        var knife = Dm.@new<obj_item_knife_kitchen_magic>(target_turf);
        knife.alpha = 0;
        Waiting.NoSleep(knife.throw_at());

        var transform = Dm.matrix(knife.transform);
        float angle = Dm.num(get_angle(target_turf, user));
        transform.Turn(angle);
        float appear_delay = 0.5f * SECONDS;
        float throw_delay = 1 * SECONDS;
        float delete_delay = 10 * SECONDS;
        _addtimer(Dm.@new<datum_callback>(knife, nameof(atom_movable.throw_at), user, 50, 5, null, FALSE), throw_delay, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 315);
        animate(knife, Dm.named("transform", transform), Dm.named("time", throw_delay), Dm.named("flags", ANIMATION_PARALLEL));
        animate(knife, Dm.named("alpha", 255), Dm.named("time", appear_delay), Dm.named("flags", ANIMATION_PARALLEL));
        animate(Dm.named("alpha", 0), Dm.named("time", delete_delay));
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), knife), delete_delay + appear_delay + throw_delay, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 319); // QDEL_IN
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:277
public partial class obj_item_knife_kitchen_magic : obj_item_knife_kitchen
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:287
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_movetype_handler)));
        add_traits(Dm.list(TRAIT_MOVE_PHASING, TRAIT_MOVE_FLOATING, TRAIT_UNCATCHABLE), INNATE_TRAIT);
        add_filter("dio_knife", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", "#ececff"), Dm.kv("size", 1)));
        set_embed(typeof(datum_embedding_magic_knife));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:295
    public override object get_demolition_modifier(obj target = null)
    {
        if (!ismob(target))
            return 100;
        return base.get_demolition_modifier(target);
    }
}

// Cosmic
// Allows you to toggle gravity for yourself at will
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:345
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_cosmic : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:360
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_radiation_protected_clothing)));
        return dot;
    }

    // Removes your antigravity if you lose the robes
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:365
    public override void on_robes_lost(mob_living user = null)
    {
        if (Dm.truthy(weightless_enabled))
            toggle_gravity(user);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:371
    public override void robes_side_effect(mob_living user = null)
    {
        var victim_brain = user.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (victim_brain == null)
            return;

        Waiting.NoSleep(victim_brain.gain_trauma(typeof(datum_brain_trauma_magic_stalker_cosmic), TRAUMA_RESILIENCE_MAGIC));
    }

    /// Gives us free movement in 0 gravity when enabled
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:389
    public virtual void toggle_gravity(mob_living user = null)
    {
        if (!Dm.truthy(weightless_enabled))
        {
            user.add_traits(Dm.list(TRAIT_NEGATES_GRAVITY, TRAIT_MOVE_FLYING, TRAIT_FREE_HYPERSPACE_MOVEMENT), REF(this));
            user.balloon_alert(user, I18n.T("enabled"));
        }
        else
        {
            user.remove_traits(Dm.list(TRAIT_NEGATES_GRAVITY, TRAIT_MOVE_FLYING, TRAIT_FREE_HYPERSPACE_MOVEMENT), REF(this));
            user.balloon_alert(user, I18n.T("disabled"));
        }
        weightless_enabled = Dm.truthy(weightless_enabled) ? 0 : 1;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:378
public partial class datum_action_item_action_toggle_gravity : datum_action_item_action_toggle
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:382
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        if (target is not obj_item_clothing_suit_hooded_cultrobes_eldritch_cosmic item_target)
            return FALSE;
        item_target.toggle_gravity(owner as mob_living);
        await DmTask.CompletedTask;
        return null;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:398
public partial class obj_item_clothing_head_hooded_cult_hoodie_eldritch_cosmic : obj_item_clothing_head_hooded_cult_hoodie_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:409
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_radiation_protected_clothing)));
        return dot;
    }
}

// Lock
// Gives you digital camo, silences your footsteps and makes you un-examineable
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:485
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_lock : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:493
    public override void on_robes_gained(mob_living user = null)
    {
        Waiting.NoSleep(user.AddElement(typeof(datum_element_digitalcamo)));
        user.add_traits(Dm.list(TRAIT_SILENT_FOOTSTEPS, TRAIT_UNKNOWN_APPEARANCE, TRAIT_UNKNOWN_VOICE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:497
    public override void on_robes_lost(mob_living user = null)
    {
        user.RemoveElement(typeof(datum_element_digitalcamo));
        user.remove_traits(Dm.list(TRAIT_SILENT_FOOTSTEPS, TRAIT_UNKNOWN_APPEARANCE, TRAIT_UNKNOWN_VOICE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:501
    public override void robes_side_effect(mob_living user = null)
    {
        if (user is not mob_living_carbon victim)
            return;
        var things = victim.get_equipped_items(ALL);
        var our_turf = get_turf(victim);
        var nearby_turfs = Dm.sub(RANGE_TURFS(5, our_turf), our_turf);
        foreach (obj_item to_throw in Dm.each<obj_item>(things))
        {
            if (Dm.truthy(Waiting.NoSleep(user.dropItemToGround(to_throw))))
                Waiting.NoSleep(to_throw.safe_throw_at(pick(nearby_turfs) as atom, 2, 1, spin: TRUE));
        }
    }
}

// Moon
// Converts all damage into brain damage, nullifying the attack in the process
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:531
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_moon : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    //---- Messages that get sent when someone wearing the moon robes is attacked
    /// Visible message that nearby people see
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:552
    private static readonly ImmutableArray<object> visible_message_list =
    [
        "%USER seems to hardly register that they have been harmed by %ATTACKER, not even flinching naturally.",
        "Though wounded, %USER seems oblivious to %ATTACKER.",
        "You hear %USER laughing. But they have not made a single sound, even when struck by %ATTACKER.",
    ];

    /// Message sent to the wearer who got attacked
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:558
    private static readonly ImmutableArray<object> self_message_list =
    [
        "Your body ripples as still water freshly disturbed. The sensation is exquisite, and you have %ATTACKER to thank.",
        "A bell tolls. %ATTACKER has struck the hour and you tick to that tune.",
        "%ATTACKER bumps you and you spill your tea. It's fine. You've plenty of cups.",
        "You hear a roaring crash. The waves hit the boat. The sea is vast and dark. You see %ATTACKER striking the water, cursing its master.",
        "Sequins scatter into the air around %ATTACKER. The sequins...",
        "You notice that a button has popped off your collar. How did that happen? Maybe %ATTACKER is to blame.",
        "%ATTACKER isn't very funny, and you're struggling to see the punchline.",
    ];

    /// Message sent to blind people nearby
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:570
    private static readonly ImmutableArray<object> blind_message_list =
    [
        "You hear echoing laughter.",
        "You hear a distance chorus.",
        "You hear the sound of bells and whistles.",
        "You hear the clack of a tambourine.",
    ];

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:582
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (user is not mob_living_carbon_human human_user || !Dm.truthy(Dm.bitand(slot_flags, slot)))
            return;
        // Gives the hud to the wearer, if there's no hud, register the signal to be given on creation
        if (human_user.hud_used != null)
            on_hud_created(human_user);
        else
        {
            RegisterSignal(human_user, COMSIG_MOB_HUD_CREATED, nameof(on_hud_created));
            Dm.append(signal_registered, COMSIG_MOB_HUD_CREATED);
        }

        human_user.add_movespeed_mod_immunities(REF(this), typeof(datum_movespeed_modifier_equipment_speedmod));
        RegisterSignal(human_user, COMSIG_MOB_APPLY_DAMAGE_MODIFIERS, nameof(on_apply_modifiers));
        Dm.append(signal_registered, COMSIG_MOB_APPLY_DAMAGE_MODIFIERS);

        // adjust ignores damage modifiers so we listen to them separately
        DmList damage_adjust_signals = Dm.list(
            COMSIG_LIVING_ADJUST_BRUTE_DAMAGE,
            COMSIG_LIVING_ADJUST_BURN_DAMAGE,
            COMSIG_LIVING_ADJUST_OXY_DAMAGE,
            COMSIG_LIVING_ADJUST_TOX_DAMAGE,
            COMSIG_LIVING_ADJUST_STAMINA_DAMAGE);

        RegisterSignals(human_user, damage_adjust_signals, nameof(adjust_damage));
        foreach (object adjust_signal in Dm.each(damage_adjust_signals))
            Dm.append(signal_registered, adjust_signal);

        RegisterSignal(human_user, COMSIG_LIVING_DEATH, nameof(on_death));
        Dm.append(signal_registered, COMSIG_LIVING_DEATH);

        RegisterSignal(human_user, COMSIG_SEND_ITEM_ATTACK_MESSAGE_CARBON, nameof(item_attack_response));
        Dm.append(signal_registered, COMSIG_SEND_ITEM_ATTACK_MESSAGE_CARBON);

        RegisterSignal(human_user, COMSIG_CARBON_LIMB_DAMAGED, nameof(limb_damage));
        Dm.append(signal_registered, COMSIG_CARBON_LIMB_DAMAGED);

        var our_brain = human_user.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain == null)
            return;
        ADD_TRAIT(our_brain, TRAIT_BRAIN_DAMAGE_NODEATH, REF(this));
        START_PROCESSING(SSobj, this);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:625
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        if (user is not mob_living_carbon_human wearer)
            return dot;
        UnregisterSignal(wearer, signal_registered);
        signal_registered = Dm.list();

        wearer.remove_movespeed_mod_immunities(REF(this), typeof(datum_movespeed_modifier_equipment_speedmod));
        var our_brain = wearer.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain != null)
            REMOVE_TRAIT(our_brain, TRAIT_BRAIN_DAMAGE_NODEATH, REF(this));
        braindead = FALSE;
        on_hud_remove(wearer);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:640
    [SignalHandler]
    public virtual void on_apply_modifiers(mob_living user = null, DmList damage_mods = null, object damage = null, object damagetype = null, object def_zone = null, object sharpness = null, object attack_direction = null, object attacking_item = null)
    {
        if (Dm.truthy(braindead))
            return;
        Dm.append(ref damage_mods, 0);
        handle_damage(user, Dm.num(damage));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:647
    [SignalHandler]
    public virtual object adjust_damage(mob_living user = null, object type = null, object amount = null, object forced = null)
    {
        handle_damage(user, Dm.num(amount));
        return COMPONENT_IGNORE_CHANGE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:652
    public virtual void handle_damage(mob_living user = null, float damage = 0)
    {
        if (damage <= 0 || Dm.truthy(braindead))
            return;
        Waiting.NoSleep(handle_damage_async(user, damage));
    }

    private async DmTask handle_damage_async(mob_living user, float damage)
    {
        await user.adjust_organ_loss(ORGAN_SLOT_BRAIN, damage * damage_modifier);
        check_braindeath(user as mob_living_carbon_human);
    }

    /// Some sources of damage directly damage the limbs, so we have to handle physical damage on the limbs, not just mob-level damage
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:659
    [SignalHandler]
    public virtual object limb_damage(mob_living user = null, obj_item_bodypart part = null, object brute = null, object burn = null)
    {
        handle_damage(user, max(Dm.num(brute), 0) + max(Dm.num(burn), 0));
        return COMPONENT_PREVENT_LIMB_DAMAGE;
    }

    /// Gives the health HUD to the wearer
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:665
    [SignalHandler]
    public virtual void on_hud_created(mob_living_carbon_human wearer = null)
    {
        datum_hud original_hud = wearer.hud_used;

        foreach (string removing in new[] { HUD_MOB_STAMINA, HUD_MOB_HEALTH, HUD_MOB_HEALTHDOLL })
        {
            var to_remove = original_hud.screen_objects?[removing] as atom_movable_screen;
            if (to_remove != null)
                to_remove.SetInvisibility(INVISIBILITY_ABSTRACT, type);
        }

        wearer.mob_mood.unmodify_hud();
        // Add the moon health hud element
        Waiting.NoSleep(original_hud.add_screen_object(typeof(atom_movable_screen_moon_health), HUD_HERETIC_MOON_HEALTH, HUD_GROUP_INFO, update_screen: TRUE));
        UnregisterSignal(wearer, COMSIG_MOB_HUD_CREATED);
        Dm.remove(signal_registered, COMSIG_MOB_HUD_CREATED);
    }

    /// Removes the HUD element from the wearer
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:681
    public virtual void on_hud_remove(mob_living_carbon_human wearer = null)
    {
        datum_hud original_hud = wearer.hud_used;
        if (original_hud == null)
            return;
        var moon_screen = original_hud.screen_objects?[HUD_HERETIC_MOON_HEALTH] as atom_movable_screen;
        qdel(moon_screen);
        // Restore the old health elements
        foreach (string restoring in new[] { HUD_MOB_STAMINA, HUD_MOB_HEALTH, HUD_MOB_HEALTHDOLL })
        {
            var to_restore = original_hud.screen_objects?[restoring] as atom_movable_screen;
            if (to_restore != null)
                to_restore.RemoveInvisibility(type);
        }

        // Updates HUD on its own
        wearer.mob_mood.modify_hud();
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:693
    public override object can_mob_unequip(mob user = null)
    {
        if (user is not mob_living_carbon_human wearer)
            return base.can_mob_unequip(user);
        if (Dm.num(wearer.get_organ_loss(ORGAN_SLOT_BRAIN)) > 0)
        {
            wearer.balloon_alert(user, I18n.T("can't strip, brain damaged!"));
            return FALSE;
        }
        return base.can_mob_unequip(user);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:702
    [SignalHandler]
    public virtual object item_attack_response(mob_living victim = null, obj_item weapon = null, mob_living attacker = null)
    {
        string visible = Dm.str(pick([.. visible_message_list]));
        visible = replacetext(visible, "%USER", Dm.str(victim.get_visible_name()));
        visible = replacetext(visible, "%ATTACKER", Dm.str(attacker.get_visible_name()));

        // tg runs replacetext over the whole message list here, so the wearer's line never got a name in it
        string self_message = Dm.str(pick([.. self_message_list]));
        self_message = replacetext(self_message, "%ATTACKER", Dm.str(attacker.get_visible_name()));

        string blind_message = Dm.str(pick([.. blind_message_list]));
        victim.visible_message(span_danger(visible), span_userdanger(self_message), span_danger(blind_message));
        return SIGNAL_MESSAGE_MODIFIED;
    }

    /// Once you reach this point you're completely brain dead, so lets play our effects before you eat shit
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:716
    public virtual async DmTask kill_wearer(mob_living_carbon_human wearer = null)
    {
        if (IS_HERETIC(wearer))
        {
            var temp_spell = Dm.@new<datum_action_cooldown_spell_aoe_moon_ringleader>(wearer);
            await temp_spell.cast(wearer);
            qdel(temp_spell);
        }
        var our_brain = wearer.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        REMOVE_TRAIT(our_brain, TRAIT_BRAIN_DAMAGE_NODEATH, REF(this));
        await wearer.death();
    }

    /// Blows up your head when you die
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:726
    [SignalHandler]
    public virtual void on_death(mob wearer = null, object gibbed = null)
    {
        if (wearer is not mob_living_carbon_human human_wearer)
            return;
        var to_explode = human_wearer.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
        if (to_explode == null)
            return;
        human_wearer.visible_message(span_warning(I18n.T("[]'s head splatters with a sickening crunch!", human_wearer)), ignored_mobs: Dm.list(human_wearer));
        Dm.@new<obj_effect_gibspawner_generic>(get_turf(human_wearer), human_wearer);
        Waiting.NoSleep(blow_up_head(to_explode));
    }

    private async DmTask blow_up_head(obj_item_bodypart_head to_explode)
    {
        await to_explode.dismember(dam_type: BRUTE, silent: TRUE);
        await to_explode.drop_organs();
        qdel(to_explode);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:740
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        var wearer = loc as mob_living_carbon_human;
        if (wearer == null || wearer.wear_suit != this || Dm.eq(wearer.stat, DEAD))
            return base.process(seconds_per_tick, __extra);
        Waiting.NoSleep(armour_tick(wearer));
        return null;
    }

    private async DmTask armour_tick(mob_living_carbon_human wearer)
    {
        if (!IS_HERETIC_OR_MONSTER(wearer))
            await wearer.adjust_organ_loss(ORGAN_SLOT_BRAIN, 20);
        float brain_damage = Dm.num(wearer.get_organ_loss(ORGAN_SLOT_BRAIN));
        float emote_rng = 0;
        string[] emote_list = System.Array.Empty<string>();
        if (brain_damage >= 1 && brain_damage <= 30)
        {
            emote_rng = 20;
            emote_list = new[] { "laugh" };
        }
        else if (brain_damage >= 31 && brain_damage <= 60)
        {
            emote_rng = 40;
            emote_list = new[] { "laugh", "smile" };
        }
        else if (brain_damage >= 61 && brain_damage <= 100)
        {
            emote_rng = 60;
            emote_list = new[] { "laugh", "smile", "cough" };
        }
        else if (brain_damage >= 101 && brain_damage <= 150)
        {
            emote_rng = 80;
            emote_list = new[] { "laugh", "smile", "cough", "gasp" };
        }
        else if (brain_damage >= 151 && brain_damage <= 200)
        {
            emote_rng = 100;
            emote_list = new[] { "laugh", "smile", "cough", "gasp", "scream" };
        }
        if (!prob(emote_rng))
            return;
        foreach (string perform in emote_list)
            await wearer.emote(perform);
        check_braindeath(wearer);
    }

    /// Checks if you are brain dead, starts the dying process once you've reached it
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:775
    public virtual void check_braindeath(mob_living_carbon_human wearer = null)
    {
        var our_brain = wearer?.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain == null || Dm.truthy(braindead) || Dm.num(our_brain.damage) < Dm.num(our_brain.maxHealth))
            return;

        braindead = TRUE;
        Waiting.NoSleep(wearer.set_organ_loss(ORGAN_SLOT_BRAIN, INFINITY));
        playsound(wearer, Dm.resource("sound/effects/pope_entry.ogg"), 50);
        to_chat(wearer, span_bold(span_hypnophrase(I18n.T("A terrible fate has befallen you."))));
        _addtimer(Dm.@new<datum_callback>(this, nameof(kill_wearer), wearer), 5 * SECONDS, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 784);
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:803
public partial class atom_movable_screen_moon_health : atom_movable_screen
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:810
    [DmParams("mapload", "hud_owner")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        datum_hud hud_owner = Dm.arg<datum_hud>(__extra, 0);
        if (hud_owner == null || hud_owner.mymob is not mob_living_carbon_human wearer)
            return INITIALIZE_HINT_QDEL;
        var our_brain = wearer.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain == null)
            return INITIALIZE_HINT_QDEL;
        update_health(our_brain);
        RegisterSignal(our_brain, COMSIG_ORGAN_ADJUST_DAMAGE, nameof(update_health));
        return dot;
    }

    /// Changes the icon based on the brain health of the wearer
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:822
    [SignalHandler]
    public virtual void update_health(obj_item_organ_brain brain = null, object damage_amount = null, object maximum = null, object required_organ_flag = null)
    {
        if (brain.owner is not mob_living_carbon_human wearer)
        {
            qdel(this);
            return;
        }
        if (wearer.wear_suit is obj_item_clothing_suit_hooded_cultrobes_eldritch_moon robes)
        {
            if (Dm.truthy(robes.braindead))
            {
                icon_state = base_icon_state + "_6";
                return; // Don't update the icon once our "dying" process has begun
            }
        }
        float damage = Dm.num(brain.damage);
        if (damage <= 20)
            icon_state = base_icon_state + "_1";
        else if (damage <= 50)
            icon_state = base_icon_state + "_2";
        else if (damage <= 100)
            icon_state = base_icon_state + "_3";
        else if (damage <= 150)
            icon_state = base_icon_state + "_4";
        else if (damage <= 189)
            icon_state = base_icon_state + "_5";
        else
            icon_state = base_icon_state + "_6";
    }
}
