// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_armor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The eldritch robes and their hood (heretic_armor.dm:1-99), the armour the Armorer's Ritual makes, and the Scorched Mantle of the
// Path of Ash, the Path of Rust and the Path of Void. The Starwoven Cloak of the Path of Cosmos and the Shifting Guise of the Path of Knock follow. The moon robes come with their path.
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
