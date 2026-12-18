// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/hunters/hunter_gear.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The bluespace capture machine on the hunters' ship takes in a fugitive dragged into it (five seconds) and ghosts
// them, and the psykers' recreation cell sucks in any fugitive beside it; the bounty locator names a random living fugitive and its
// area every 40 seconds. The psykers' gear: the gore autoinjector (no procs), the captain's reactive psykerboost armour that resets
// the wearer's psychic spells (and starts their cooldowns when EMPed), the psychic headsets on the hunters' frequency with ear
// protection (the plain one lets an echolocating psyker see), and a holster for a .38 revolver and four speedloaders. The bouncy
// castle, named after the mob it was made from, leaves blood as it moves and spreads it to whoever touches it, and it squelches when
// hit. The EVA crate holds three suits, helmets, masks and oxygen tanks. The shuttle consoles and the fortune teller's note have no
// procs. The var blocks are generated (D111).

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:3
public partial class obj_machinery_fugitive_capture : obj_machinery
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:12
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        Dm.append(ref dot, span_notice(I18n.T("Add a prisoner by dragging them into the machine.")));
        return dot;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:16
    public override async DmTask<object> mouse_drop_receive(atom dropped = null, mob user = null, object @params = null)
    {
        mob_living fugitive_hunter = user as mob_living;
        if (!isliving(fugitive_hunter) || !ishuman(dropped))
            return null;
        var fugitive = dropped as mob_living_carbon_human;
        // tg reads the mind without a check; a mindless human is no fugitive either
        var fug_antag = fugitive.mind?.has_antag_datum(typeof(datum_antagonist_fugitive)) as datum_antagonist_fugitive;
        if (fug_antag == null)
        {
            to_chat(fugitive_hunter, span_warning(I18n.T("This is not a wanted fugitive!")));
            return null;
        }
        if (Dm.truthy(await do_after(fugitive_hunter, 5 * SECONDS, target: fugitive)))
            await add_prisoner(fugitive, fug_antag);
        return null;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:28
    public virtual async DmTask add_prisoner(mob_living_carbon_human fugitive = null, datum_antagonist_fugitive antag = null)
    {
        await fugitive.forceMove(this);
        antag.is_captured = TRUE;
        to_chat(fugitive, span_userdanger(I18n.T("You are thrown into a vast void of bluespace, and as you fall further into oblivion the comparatively small entrance to reality gets smaller and smaller until you cannot see it anymore. You have failed to avoid capture.")));
        fugitive.ghostize(TRUE); //so they cannot suicide, round end stuff.
        await use_energy(active_power_usage);
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:78
public partial class obj_machinery_fugitive_capture_psyker : obj_machinery_fugitive_capture
{
    //I have no fucking idea how to make click-dragging work for psykers so this one just sucks them in.
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:82
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        foreach (mob_living_carbon_human potential_victim in Dm.each<mob_living_carbon_human>(range(1, get_turf(this))))
        {
            // tg reads the mind without a check (a runtime a tick for a mindless human beside it)
            var fug_antag = potential_victim.mind?.has_antag_datum(typeof(datum_antagonist_fugitive)) as datum_antagonist_fugitive;
            if (fug_antag != null)
            {
                potential_victim.visible_message(span_alert(I18n.T("[] is violently sucked into the []!", potential_victim, this)));
                Waiting.NoSleep(add_prisoner(potential_victim, fug_antag));
            }
        }
        return null;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:102
public partial class obj_item_clothing_suit_armor_reactive_psykerboost : obj_item_clothing_suit_armor_reactive
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:109
    public override void cooldown_activation(mob_living_carbon_human owner = null)
    {
        do_sparks(1, TRUE, this);
        base.cooldown_activation(owner);
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:113
    public override async DmTask<object> reactive_activation(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null)
    {
        attack_text ??= "the attack";
        owner.visible_message(span_danger(I18n.T("[] blocks [], psykerboosting []'s mental powers!", this, attack_text, owner)));
        foreach (datum_action_cooldown_spell psychic_ability in Dm.each<datum_action_cooldown_spell>(owner.actions))
        {
            if (Dm.eq(psychic_ability.school, SCHOOL_PSYCHIC))
                await psychic_ability.reset_spell_cooldown();
        }
        reactivearmor_cooldown = world.time + reactivearmor_cooldown_duration;
        return TRUE;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:121
    public override async DmTask<object> emp_activation(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null)
    {
        attack_text ??= "the attack";
        owner.visible_message(span_danger(I18n.T("[] blocks [], draining []'s mental powers!", this, attack_text, owner)));
        foreach (datum_action_cooldown_spell psychic_ability in Dm.each<datum_action_cooldown_spell>(owner.actions))
        {
            if (Dm.eq(psychic_ability.school, SCHOOL_PSYCHIC))
                psychic_ability.StartCooldown();
        }
        reactivearmor_cooldown = world.time + reactivearmor_cooldown_duration;
        return TRUE;
    }
}

/**
 * # Bounty Locator
 *
 * Locates a random, living fugitive and reports their name/location on a 40 second cooldown.
 *
 * Locates a random fugitive antagonist via the GLOB.antagonists list, and reads out their real name and area name.
 * Captured or dead fugitives are not reported.
 */
// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:175
public partial class obj_machinery_fugitive_locator : obj_machinery
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:185
    public override async DmTask<object> interact(mob user = null, params object[] __extra)
    {
        // COOLDOWN_FINISHED(src, locate_cooldown), inline (rules 11.1 (a))
        if (locate_cooldown > world.time)
        {
            balloon_alert_to_viewers(I18n.T("locator recharging!"), vision_distance: 3);
            return null;
        }
        mob_living bounty = locate_fugitive();
        if (bounty == null)
            await say(I18n.T("No bounty targets detected."));
        else
            await say(I18n.T("Bounty Target Located. Bounty ID: []. Location: []", bounty.real_name, get_area_name(bounty)));

        // COOLDOWN_START(src, locate_cooldown, 40 SECONDS)
        locate_cooldown = world.time + 40 * SECONDS;
        return null;
    }

    ///Locates a random fugitive via their antag datum and returns them.
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:198
    public virtual mob_living locate_fugitive()
    {
        DmList datum_list = shuffle(GLOB.antagonists) as DmList;
        foreach (datum_antagonist_fugitive fugitive_datum in Dm.each<datum_antagonist_fugitive>(datum_list))
        {
            if (fugitive_datum.owner == null)
            {
                stack_trace("Fugitive locator tried to locate a fugitive antag datum with no owner.", "code/modules/antagonists/fugitive/hunters/hunter_gear.dm", 203);
                continue;
            }
            if (Dm.truthy(fugitive_datum.is_captured))
                continue;
            var found_fugitive = fugitive_datum.owner.current as mob_living;
            if (Dm.num(found_fugitive.stat) == DEAD)
                continue;

            return found_fugitive;
        }
        return null;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:212
public partial class obj_item_radio_headset_psyker : obj_item_radio_headset
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:219
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_wearertargeting_earprotection)));
        set_frequency(FREQ_FUGITIVE_HUNTER);
        return dot;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:224
    [DmParams("user", "slot", "initial")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (HAS_TRAIT(user, TRAIT_ECHOLOCATOR))
            ADD_TRAIT(user, TRAIT_SIGHT_BYPASS, REF(this));
        else
            REMOVE_TRAIT(user, TRAIT_SIGHT_BYPASS, REF(this));
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:231
    [DmParams("user", "silent")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        REMOVE_TRAIT(user, TRAIT_SIGHT_BYPASS, REF(this));
        return dot;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:235
public partial class obj_item_radio_headset_psyker_seer : obj_item_radio_headset
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:242
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_wearertargeting_earprotection)));
        set_frequency(FREQ_FUGITIVE_HUNTER);
        return dot;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:247
public partial class obj_item_storage_belt_holster_psyker : obj_item_storage_belt_holster
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:249
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        atom_storage.max_slots = 5;
        atom_storage.max_total_storage = Dm.num(Dm.initial(typeof(obj_item_gun_ballistic_revolver_c38), (obj_item p) => p.w_class))
            + 4 * Dm.num(Dm.initial(typeof(obj_item_ammo_box_speedloader_c38), (obj_item p) => p.w_class));
        return dot;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:129
public partial class obj_structure_bouncy_castle : obj_structure
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:138
    [DmParams("mapload", "gored")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        mob gored = Dm.arg<mob>(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        if (gored != null)
            name = Dm.str(gored.real_name);

        Waiting.NoSleep(AddComponent(
            typeof(datum_component_blood_walk),
            Dm.named("blood_type", typeof(obj_effect_decal_cleanable_blood)),
            Dm.named("blood_spawn_chance", 66.6f),
            Dm.named("max_blood", INFINITY)));

        Waiting.NoSleep(AddComponent(typeof(datum_component_bloody_spreader)));
        return dot;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:152
    public override object play_attack_sound(object damage_amount = null, string damage_type = null, object damage_flag = null, params object[] __extra)
    {
        damage_type ??= BRUTE;
        switch (damage_type)
        {
            case BRUTE:
                if (Dm.truthy(damage_amount))
                    playsound(this, Dm.resource("sound/effects/blob/attackblob.ogg"), 50, TRUE);
                else
                    playsound(this, Dm.resource("sound/items/weapons/tap.ogg"), 50, TRUE);
                break;
            case BURN:
                playsound(this, Dm.resource("sound/items/tools/welder.ogg"), 100, TRUE);
                break;
        }
        return null;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:51
public partial class obj_structure_closet_crate_eva : obj_structure_closet_crate
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_gear.dm:56
    public override async DmTask PopulateContents(params object[] __extra)
    {
        await base.PopulateContents(__extra);
        for (float i = 1; i <= 3; i++)
            Dm.@new<obj_item_clothing_suit_space_eva>(this);
        for (float i = 1; i <= 3; i++)
            Dm.@new<obj_item_clothing_head_helmet_space_eva>(this);
        for (float i = 1; i <= 3; i++)
            Dm.@new<obj_item_clothing_mask_breath>(this);
        for (float i = 1; i <= 3; i++)
            Dm.@new<obj_item_tank_internals_oxygen>(this);
    }
}
