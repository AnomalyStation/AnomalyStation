// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/heretic_antag.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.Kernel;
using Anomaly.Core.DmShim;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tg;

public static partial class GlobalProcs
{
    /*
     * Simple helper to generate a string of
     * garbled symbols up to [length] characters.
     *
     * Used in creating spooky-text for heretic ascension announcements.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:7
    public static object generate_heretic_text(float? length = null)
    {
        float count = length ?? 25; // the isnum() guard: replacetext calls it with the matched text
        string result = "";
        for (int i = 1; i <= count; i++)
            result += pick("!", "$", "^", "@", "&", "#", "*", "(", ")", "?");
        return result;
    }
}

/// The heretic antagonist itself.
// tg: code/modules/antagonists/heretic/heretic_antag.dm:15
public partial class datum_antagonist_heretic : datum_antagonist
{
    /// A blacklist of turfs we cannot scribe on.
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:41  var/static/list/blacklisted_rune_turfs
    public static DmList blacklisted_rune_turfs => TgState.Current.datum_antagonist_heretic__blacklisted_rune_turfs ??= typecacheof(Dm.list(
        typeof(turf_open_space), typeof(turf_open_openspace), typeof(turf_open_lava), typeof(turf_open_chasm))) as DmList;

    /// A static list of all paths we can take and related info for the UI
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:43  var/static/list/path_info = list()
    public static DmList path_info => TgState.Current.datum_antagonist_heretic__path_info ??= Dm.list();

    /// Reference to the overlay heretics get when they get strong enough
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:70  var/static/mutable_appearance/eldritch_overlay
    public static mutable_appearance eldritch_overlay => TgState.Current.datum_antagonist_heretic__eldritch_overlay
        ??= mutable_appearance(Dm.resource("icons/mob/effects/heretic_aura.dmi"), "heretic_aura") as mutable_appearance;

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:94
    public override object Destroy(float? force = null)
    {
        sac_targets = null; // LAZYNULL
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:98
    public virtual object get_icon_of_knowledge(object knowledge = null)
    {
        //basic icon parameters
        object icon_path = Dm.resource("icons/mob/actions/actions_ecult.dmi");
        object icon_state = "eye";
        object icon_frame = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.research_tree_icon_frame);
        object icon_dir = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.research_tree_icon_dir);
        //can't imagine why you would want this one, so it can't be overridden by the knowledge
        float icon_moving = 0;

        //item transmutation knowledge does not generate its own icon due to implementation difficulties, the icons have to be specified in the override vars

        //if the knowledge has a special icon, use that
        if (Dm.initial(knowledge, (datum_heretic_knowledge p) => p.research_tree_icon_path) != null)
        {
            icon_path = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.research_tree_icon_path);
            icon_state = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.research_tree_icon_state);
        }
        //if the knowledge is a spell, use the spell's button
        else if (Dm.ispath(knowledge, typeof(datum_heretic_knowledge_spell)))
        {
            Type result_action = Dm.initial(knowledge, (datum_heretic_knowledge_spell p) => p.action_to_add);
            icon_path = Dm.initial(result_action, (datum_action p) => p.button_icon);
            icon_state = Dm.initial(result_action, (datum_action p) => p.button_icon_state);
        }
        //if the knowledge is a summon, use the mob sprite
        else if (Dm.ispath(knowledge, typeof(datum_heretic_knowledge_summon)))
        {
            Type result_mob = Dm.initial(knowledge, (datum_heretic_knowledge_summon p) => p.mob_to_summon);
            icon_path = Dm.initial(result_mob, (atom p) => p.icon);
            icon_state = Dm.initial(result_mob, (atom p) => p.icon_state);
        }
        //if the knowledge is an ascension, use the achievement sprite
        else if (Dm.ispath(knowledge, typeof(datum_heretic_knowledge_ultimate)))
        {
            Type achievement = Dm.initial(knowledge, (datum_heretic_knowledge_ultimate p) => p.ascension_achievement);
            if (achievement != null)
            {
                icon_path = Dm.initial(achievement, (datum_award p) => p.icon);
                icon_state = Dm.initial(achievement, (datum_award p) => p.icon_state);
            }
        }

        DmList result_parameters = Dm.list();
        result_parameters["icon"] = icon_path;
        result_parameters["state"] = icon_state;
        result_parameters["frame"] = icon_frame;
        result_parameters["dir"] = icon_dir;
        result_parameters["moving"] = icon_moving;
        return result_parameters;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:144
    public virtual object get_knowledge_data(Type knowledge = null, DmList source_list = null, float? done = null, string category = null)
    {
        category ??= HERETIC_KNOWLEDGE_TREE;
        if (Dm.length(source_list) == 0)
            throw Dm.CRASH(Dm.text("get_knowledge_data called without source_list! (Got: [])", Dm.truthy(source_list) ? source_list : "empty list"), "code/modules/antagonists/heretic/heretic_antag.dm", 146);
        DmList knowledge_data = Dm.list();
        DmList entry = source_list[knowledge] as DmList;

        knowledge_data["path"] = knowledge;
        knowledge_data["icon_params"] = get_icon_of_knowledge(knowledge);
        knowledge_data["name"] = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.name);
        knowledge_data["gainFlavor"] = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.gain_text);
        knowledge_data["cost"] = entry[HKT_COST];
        knowledge_data["depth"] = entry[HKT_DEPTH];
        knowledge_data["bgr"] = entry[HKT_UI_BGR];
        knowledge_data[HKT_CATEGORY] = category;
        knowledge_data["ascension"] = Dm.ispath(knowledge, typeof(datum_heretic_knowledge_ultimate)) ? TRUE : FALSE;

        knowledge_data["done"] = done ?? FALSE;
        //description of a knowledge might change, make sure we are not shown the initial() value in that case
        if (researched_knowledge[knowledge] is DmList knowledge_info)
        {
            var knowledge_instance = knowledge_info[HKT_INSTANCE] as datum_heretic_knowledge;
            knowledge_data["desc"] = knowledge_instance.desc;
            knowledge_data["info"] = knowledge_instance.transmute_text;
            knowledge_data["notice"] = knowledge_instance.notice;
        }
        else
        {
            knowledge_data["desc"] = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.desc);
            knowledge_data["info"] = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.transmute_text);
            knowledge_data["notice"] = Dm.initial(knowledge, (datum_heretic_knowledge p) => p.notice);
        }

        if (Dm.ispath(knowledge, typeof(datum_heretic_knowledge_ultimate)))
        {
            object ascension_check = can_ascend();
            if (!Dm.eq(ascension_check, HERETIC_CAN_ASCEND))
            {
                knowledge_data["disabled"] = TRUE;
                knowledge_data["notice"] = Dm.add(knowledge_data["notice"], Dm.text("<br>[]", ascension_check));
            }
        }

        return knowledge_data;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:181
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        object result = await base.ui_interact(user, ui, __extra);
        ui?.set_autoupdate(FALSE);
        return result;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:185
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list(Dm.kv("charges", knowledge_points));

        data["objectives"] = get_objectives();
        data["can_change_objective"] = can_assign_self_objectives;

        data["paths"] = path_info;
        data["passive_level"] = passive_level;

        data["total_sacrifices"] = total_sacrifices;
        data["ascended"] = ascended;
        data["points_to_aura"] = points_to_aura;

        DmList tree_data = Dm.list();
        DmList shop_knowledge = Dm.list();

        void add_to_tier(DmList knowledge_data, object depth)
        {
            while (Dm.num(depth) > tree_data.len)
                Dm.append(tree_data, Dm.list(Dm.list(Dm.kv("nodes", Dm.list()))));
            Dm.append((tree_data[depth] as DmList)["nodes"] as DmList, Dm.list(knowledge_data));
        }

        // This should be cached in some way, but the fact that final knowledge
        // has to update its disabled state based on whether all objectives are complete,
        // makes this very difficult. I'll figure it out one day maybe
        foreach (object knowledge_path in Dm.each<object>(researched_knowledge))
        {
            var knowledge_info = researched_knowledge[knowledge_path] as DmList;
            /// draft knowledges are only shown post-research
            var knowledge_data = get_knowledge_data(knowledge_path as Type, researched_knowledge, TRUE, knowledge_info[HKT_CATEGORY] as string) as DmList;
            object category = knowledge_info[HKT_CATEGORY];

            object depth = knowledge_info[HKT_DEPTH];
            while (Dm.num(depth) > tree_data.len)
                Dm.append(tree_data, Dm.list(Dm.list(Dm.kv("nodes", Dm.list()))));

            if (Dm.eq(category, HERETIC_KNOWLEDGE_SHOP) || Dm.eq(category, HERETIC_KNOWLEDGE_DRAFT))
            {
                Dm.append(shop_knowledge, Dm.list(knowledge_data));
                continue;
            }

            add_to_tier(knowledge_data, depth);
        }

        // TODO: sanity for purchasing categories as bypasses are likely rn
        var heretic_tree = heretic_shops[HERETIC_KNOWLEDGE_TREE] as DmList;
        var researchable_knowledges = get_researchable_knowledge() as DmList;
        foreach (object knowledge_path in Dm.each<object>(heretic_tree))
        {
            if (Dm.ispath(knowledge_path, typeof(datum_heretic_knowledge_limited_amount_starting)))
                continue;
            var knowledge_info = heretic_tree[knowledge_path] as DmList;
            if (!Dm.@in(knowledge_info[HKT_ID], researchable_knowledges))
                continue;
            var knowledge_data = get_knowledge_data(knowledge_path as Type, heretic_tree, FALSE) as DmList;
            add_to_tier(knowledge_data, knowledge_data[HKT_DEPTH]);
        }

        if (heretic_path == null)
        {
            data["knowledge_tiers"] = tree_data;
            return data;
        }

        var heretic_drafts = heretic_shops[HERETIC_KNOWLEDGE_DRAFT] as DmList;
        foreach (object knowledge_path in Dm.each<object>(heretic_drafts))
        {
            var knowledge_info = heretic_drafts[knowledge_path] as DmList;
            if (!Dm.@in(knowledge_info[HKT_ID], researchable_knowledges))
                continue;
            var knowledge_data = get_knowledge_data(knowledge_path as Type, heretic_drafts, FALSE, HERETIC_KNOWLEDGE_DRAFT) as DmList;
            add_to_tier(knowledge_data, knowledge_data[HKT_DEPTH]);
        }

        data["knowledge_tiers"] = tree_data;
        var shop = heretic_shops[HERETIC_KNOWLEDGE_SHOP] as DmList;
        foreach (object knowledge_path in Dm.each<object>(shop))
        {
            var knowledge_info = shop[knowledge_path] as DmList;
            if (!Dm.@in(knowledge_info[HKT_ID], researchable_knowledges))
                continue;

            var knowledge_data = get_knowledge_data(knowledge_path as Type, shop, FALSE, HERETIC_KNOWLEDGE_SHOP) as DmList;
            Dm.append(shop_knowledge, Dm.list(knowledge_data));
        }

        data["knowledge_shop"] = shop_knowledge;

        return data;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:269
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object result = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(result))
            return result;

        if (Dm.eq(action, "research"))
        {
            Type researched_path = text2path(@params["path"] as string);
            if (!Dm.ispath(researched_path, typeof(datum_heretic_knowledge)))
                throw Dm.CRASH(Dm.text("Heretic attempted to learn non-heretic_knowledge path! (Got: [])", (object)researched_path ?? "invalid path"), "code/modules/antagonists/heretic/heretic_antag.dm", 277);
            string shop_category = @params["category"] as string;
            if (!Dm.truthy(researchable_knowledge(researched_path, shop_category)))
            {
                message_admins(Dm.text("Heretic [] potentially attempted to href exploit to learn knowledge they can't learn!", key_name(owner)));
                throw Dm.CRASH(Dm.text("Heretic attempted to learn knowledge they can't learn! (Got: [])", researched_path), "code/modules/antagonists/heretic/heretic_antag.dm", 281);
            }
            // tg's `ispath(...) & can_ascend() != HERETIC_CAN_ASCEND` is a bitwise and of the two truth values
            if (Dm.ispath(researched_path, typeof(datum_heretic_knowledge_ultimate)) && !Dm.eq(can_ascend(), HERETIC_CAN_ASCEND))
            {
                message_admins(Dm.text("Heretic [] potentially attempted to href exploit to learn ascension knowledge without completing objectives!", key_name(owner)));
                throw Dm.CRASH("Heretic attempted to learn a final knowledge despite not being able to ascend!", "code/modules/antagonists/heretic/heretic_antag.dm", 284);
            }

            if (!Dm.truthy(await purchase_knowledge(researched_path, shop_category)))
                return FALSE;
            await update_data_for_all_viewers();
            log_heretic_knowledge(Dm.text("[] gained knowledge: []", key_name(owner), Dm.initial(researched_path, (datum_heretic_knowledge p) => p.name)));
            return TRUE;
        }
        return null;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:294
    public virtual object researchable_knowledge(Type knowledge_path = null, string shop_category = null)
    {
        shop_category ??= HERETIC_KNOWLEDGE_TREE;
        var knowledge_info = (heretic_shops[shop_category] as DmList)?[knowledge_path] as DmList;
        if (Dm.@in(knowledge_info?[HKT_ID], get_researchable_knowledge()))
            return TRUE;
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:300
    public override async DmTask<object> submit_player_objective(float? retain_existing = null, float? retain_escape = null, float? force = null)
    {
        if (owner == null || owner.current == null)
            return null;
        bool confirmed = Dm.eq(await tgui_alert(
            owner.current,
            message: I18n.T("Are you sure? You will no longer be able to Ascend."),
            title: I18n.T("Reject the call?"),
            buttons: Dm.list(I18n.T("Yes"), I18n.T("No"))), I18n.T("Yes"));
        if (!confirmed)
            return null;
        return await base.submit_player_objective(retain_existing, retain_escape, force);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:313
    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        if (owner.current == null || Dm.eq(owner.current.stat, DEAD)) // If the owner is dead, we can't show the UI.
            return UI_UPDATE;
        return await base.ui_status(user, state);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:318
    public override async DmTask<object> get_preview_icon()
    {
        var icon = await render_preview_outfit(preview_outfit) as icon;

        // The sickly blade is 64x64, but getFlatIcon crunches to 32x32.
        // So I'm just going to add it in post, screw it.

        // Center the dude, because item icon states start from the center.
        // This makes the image 64x64.
        icon.Crop(-15, -15, 48, 48);

        object lefthand_file = Dm.initial(typeof(obj_item_melee_sickly_blade), (obj_item_melee_sickly_blade p) => p.lefthand_file);
        object inhand_icon_state = Dm.initial(typeof(obj_item_melee_sickly_blade), (obj_item_melee_sickly_blade p) => p.inhand_icon_state);
        icon blade_icon = Dm.icon(lefthand_file, inhand_icon_state); // uni_icon: the port's icons are BYOND's
        icon.Blend(blade_icon, ICON_OVERLAY);

        // Move the guy back to the bottom left, 32x32.
        icon.Crop(17, 17, 48, 48);

        return finish_preview_icon(icon);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:339
    public override async DmTask farewell()
    {
        if (!Dm.truthy(silent) && owner.current != null)
            to_chat(owner.current, span_userdanger(I18n.T("Your mind begins to flare as the otherwordly knowledge escapes your grasp!")));
        await base.farewell();
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:344
    public override async DmTask on_gain()
    {
        generate_heretic_starting_knowledge(heretic_shops[HERETIC_KNOWLEDGE_START] as DmList);
        if (path_info.len == 0)
        {
            foreach (Type path_type in Dm.each<Type>(subtypesof(typeof(datum_heretic_knowledge_tree_column))))
            {
                if (!heretic_path_is_ported(path_type)) // DEVIATION(DV1455): only the ported paths are offered
                    continue;
                var path = Dm.@new(path_type) as datum_heretic_knowledge_tree_column;
                Dm.append(path_info, Dm.list(await path.get_ui_data(this, HERETIC_KNOWLEDGE_START)));
                qdel(path);
            }
        }

        if (Dm.truthy(give_objectives))
        {
            var pick_a_path = Dm.@new<datum_objective_pick_path>();
            pick_a_path.owner = owner;
            Dm.append(ref objectives, pick_a_path);
        }

        foreach (object starting_knowledge in Dm.each<object>(GLOB.heretic_start_knowledge))
            await gain_knowledge(starting_knowledge, HERETIC_KNOWLEDGE_START, update: FALSE);

        await owner.current.AddElement(typeof(datum_element_rust_healing), FALSE, 1.5f, 5);

        ADD_TRAIT(owner, TRAIT_SEE_BLESSED_TILES, REF(this));
        _addtimer(Dm.@new<datum_callback>(this, nameof(passive_influence_gain)), passive_gain_timer, file: "code/modules/antagonists/heretic/heretic_antag.dm", line: 362); // Gain +1 knowledge every 20 minutes.

        await base.on_gain();
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:366
    public override async DmTask on_removal()
    {
        if (owner.current != null)
        {
            foreach (object knowledge_path in Dm.each<object>(researched_knowledge))
            {
                var entry = researched_knowledge[knowledge_path] as DmList;
                var knowledge = entry[HKT_INSTANCE] as datum_heretic_knowledge;
                await knowledge.on_lose(owner.current, this);
                qdel(entry[HKT_INSTANCE]);
                entry[HKT_INSTANCE] = null;
            }
        }

        REMOVE_TRAIT(owner, TRAIT_SEE_BLESSED_TILES, REF(this));
        owner.current.RemoveElement(typeof(datum_element_rust_healing), FALSE, 1.5f, 5);
        qdel(heretic_path);
        heretic_path = null;
        owner.current.cut_overlay(eldritch_overlay);
        await base.on_removal();
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:380
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        mob_living our_mob = mob_override ?? owner.current as mob_living;
        await handle_clown_mutation(our_mob, I18n.T("Ancient knowledge described to you has allowed you to overcome your clownish nature, allowing you to wield weapons without harming yourself."));
        our_mob.add_faction(FACTION_HERETIC);
        await our_mob.apply_status_effect(typeof(datum_status_effect_grouped_heretic_dreams), type);

        if (!issilicon(our_mob))
            GLOB.reality_smash_track.add_tracked_mind(owner);

        ADD_TRAIT(our_mob, TRAIT_MANSUS_TOUCHED, REF(this));
        RegisterSignal(our_mob, COMSIG_LIVING_CULT_SACRIFICED, nameof(on_cult_sacrificed));
        RegisterSignal(our_mob, COMSIG_USER_ITEM_INTERACTION, nameof(on_item_use));
        RegisterSignal(our_mob, COMSIG_LIVING_POST_FULLY_HEAL, nameof(after_fully_healed));
        RegisterSignal(our_mob, COMSIG_ATOM_EXAMINE, nameof(on_heretic_examine));

        RegisterSignals(
            our_mob,
            Dm.list(SIGNAL_ADDTRAIT(TRAIT_HERETIC_AURA_HIDDEN), SIGNAL_REMOVETRAIT(TRAIT_HERETIC_AURA_HIDDEN)),
            nameof(update_heretic_aura));
        RegisterSignal(our_mob, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(add_aura_overlay));
        our_mob.update_appearance(UPDATE_OVERLAYS);
        return null;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:403
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living our_mob = mob_override ?? owner.current as mob_living;
        await handle_clown_mutation(our_mob, removing: FALSE);
        our_mob.remove_faction(FACTION_HERETIC);
        our_mob.remove_status_effect(typeof(datum_status_effect_grouped_heretic_dreams), type);

        if (Dm.@in(owner, GLOB.reality_smash_track.tracked_heretics))
            GLOB.reality_smash_track.remove_tracked_mind(owner);

        REMOVE_TRAIT(our_mob, TRAIT_MANSUS_TOUCHED, REF(this));
        UnregisterSignal(
            our_mob,
            Dm.list(
                COMSIG_USER_ITEM_INTERACTION,
                COMSIG_LIVING_POST_FULLY_HEAL,
                COMSIG_LIVING_CULT_SACRIFICED,
                COMSIG_ATOM_EXAMINE,
                COMSIG_ATOM_UPDATE_OVERLAYS,
                SIGNAL_ADDTRAIT(TRAIT_HERETIC_AURA_HIDDEN),
                SIGNAL_REMOVETRAIT(TRAIT_HERETIC_AURA_HIDDEN)));
        our_mob.update_appearance(UPDATE_OVERLAYS);
    }

    /// Removes the ability to blade break, removes cloak of shadows and removes the cap on how many blades you can craft
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:428
    public virtual async DmTask disable_blade_breaking()
    {
        if (Dm.truthy(unlimited_blades))
            return;
        var heretic_mob = owner.current;
        unlimited_blades = TRUE;
        to_chat(heretic_mob, span_boldwarning(I18n.T("You have gained a lot of power, the mansus will no longer allow you to break your blades, but you can now make as many as you wish.")));
        heretic_mob.balloon_alert(heretic_mob, I18n.T("blade breaking disabled!"));
        update_heretic_aura();
        // tg calls Remove on a null when the cloak was never learned (a runtime there); the port skips it
        if (Dm.locate_type(typeof(datum_action_cooldown_spell_shadow_cloak), heretic_mob.actions) is datum_action cloak)
            await cloak.Remove(heretic_mob);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:439
    public virtual void add_aura_overlay(mob_living source = null, DmList overlays = null)
    {
        if (!Dm.truthy(should_show_aura()))
            return;
        Dm.append(overlays, eldritch_overlay);
        // DEVIATION(DV12): the emissive copy, emissive_appearance(eldritch_overlay.icon, eldritch_overlay.icon_state, source),
        // is not created (the emissive plane is not ported).
    }

    /// Adds an overlay to the heretic
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:447
    public virtual void update_heretic_aura()
    {
        if (!QDELETED(owner?.current))
            owner.current.update_appearance(UPDATE_OVERLAYS);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:452
    public virtual object should_show_aura()
    {
        if (!Dm.truthy(can_assign_self_objectives))
            return FALSE; // We spurned the offer of the Mansus :(
        if (!Dm.truthy(unlimited_blades) || HAS_TRAIT(owner.current, TRAIT_HERETIC_AURA_HIDDEN))
            return FALSE; // No aura if we have the trait or is too early still
        if (Dm.truthy(feast_of_owls))
            return FALSE; // No use in giving the aura to a heretic that can't ascend
        if (Dm.eq(heretic_path?.route, PATH_LOCK))
            return FALSE; // Lock heretics never get this aura
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:463
    public virtual void on_heretic_examine(datum source = null, mob user = null, object text = null)
    {
        if (!Dm.truthy(should_show_aura()))
            return;
        var heretic_mob = owner.current;
        string potential_string = I18n.T("[] [] crackling with a swirling green vortex of energy.", heretic_mob.p_They(), heretic_mob.p_are());
        if (Dm.eq(can_ascend(), HERETIC_CAN_ASCEND))
            potential_string += " " + I18n.T("[] [] shedding [] mortal shell!", heretic_mob.p_They(), heretic_mob.p_are(), heretic_mob.p_their());
        Dm.append(text as DmList, span_green(potential_string));
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:473
    public override async DmTask on_body_transfer(mob_living old_body = null, mob_living new_body = null)
    {
        await base.on_body_transfer(old_body, new_body);
        if (old_body == new_body) // if they were using a temporary body
            return;

        foreach (object knowledge_path in Dm.each<object>(researched_knowledge))
        {
            var knowledge = (researched_knowledge[knowledge_path] as DmList)[HKT_INSTANCE] as datum_heretic_knowledge;
            await knowledge.on_lose(old_body, this);
            await knowledge.on_gain(new_body, this);
        }
    }

    /*
     * Signal proc for [COMSIG_USER_ITEM_INTERACTION].
     *
     * If a heretic is holding a pen in their main hand,
     * and have mansus grasp active in their offhand,
     * they're able to draw a transmutation rune.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:490
    public virtual object on_item_use(mob_living source = null, atom target = null, obj_item weapon = null, DmList modifiers = null)
    {
        if (!IS_WRITING_UTENSIL(weapon))
            return NONE;
        if (!isturf(target) || !isliving(source))
            return NONE;

        var offhand = source.get_inactive_held_item() as obj_item;
        if (QDELETED(offhand) || offhand is not obj_item_melee_touch_attack_mansus_fist)
            return NONE;

        try_draw_rune(source, target as turf, additional_checks: Dm.@new<datum_callback>(this, nameof(check_mansus_grasp_offhand), source));
        return ITEM_INTERACT_SUCCESS;
    }

    /**
     * Attempt to draw a rune on [target_turf].
     *
     * Arguments
     * * user - the mob drawing the rune
     * * target_turf - the place the rune's being drawn
     * * drawing_time - how long the do_after takes to make the rune
     * * additional checks - optional callbacks to be ran while drawing the rune
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:513
    public virtual void try_draw_rune(mob_living user = null, turf target_turf = null, float? drawing_time = null, object additional_checks = null)
    {
        float time = drawing_time ?? 20 * SECONDS;
        foreach (turf nearby_turf in Dm.each<turf>(RANGE_TURFS(1, target_turf)))
        {
            if (!isopenturf(nearby_turf) || Dm.truthy(is_type_in_typecache(nearby_turf, blacklisted_rune_turfs)))
            {
                target_turf.balloon_alert(user, I18n.T("invalid placement for rune!"));
                return;
            }
        }

        if (Dm.locate_type(typeof(obj_effect_heretic_rune), range(3, target_turf)) != null)
        {
            target_turf.balloon_alert(user, I18n.T("too close to another rune!"));
            return;
        }

        if (Dm.truthy(drawing_rune))
        {
            target_turf.balloon_alert(user, I18n.T("already drawing a rune!"));
            return;
        }

        Waiting.Detach(draw_rune(user, target_turf, time, additional_checks));
    }

    /**
     * The actual process of drawing a rune.
     *
     * Arguments
     * * user - the mob drawing the rune
     * * target_turf - the place the rune's being drawn
     * * drawing_time - how long the do_after takes to make the rune
     * * additional checks - optional callbacks to be ran while drawing the rune
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:538
    public virtual async DmTask draw_rune(mob_living user = null, turf target_turf = null, float? drawing_time = null, object additional_checks = null)
    {
        float time = drawing_time ?? 20 * SECONDS;
        drawing_rune = TRUE;

        object rune_colour = GLOB.heretic_path_to_color[heretic_path?.route ?? PATH_START];
        target_turf.balloon_alert(user, I18n.T("drawing rune..."));
        obj_effect_temp_visual_drawing_heretic_rune drawing_effect;
        if (time < 10 * SECONDS)
            drawing_effect = Dm.@new<obj_effect_temp_visual_drawing_heretic_rune_fast>(target_turf, rune_colour);
        else
            drawing_effect = Dm.@new<obj_effect_temp_visual_drawing_heretic_rune>(target_turf, rune_colour);

        if (!Dm.truthy(await do_after(user, time, target_turf, extra_checks: additional_checks as datum_callback, cog_icon: null)))
        {
            target_turf.balloon_alert(user, I18n.T("interrupted!"));
            Dm.@new<obj_effect_temp_visual_drawing_heretic_rune_fail>(target_turf, rune_colour);
            qdel(drawing_effect);
            drawing_rune = FALSE;
            return;
        }

        qdel(drawing_effect);
        target_turf.balloon_alert(user, I18n.T("rune created"));
        Dm.@new<obj_effect_heretic_rune_big>(target_turf, rune_colour);
        drawing_rune = FALSE;
    }

    /**
     * Callback to check that the user's still got their Mansus Grasp out when drawing a rune.
     *
     * Arguments
     * * user - the mob drawing the rune
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:567
    public virtual object check_mansus_grasp_offhand(mob_living user = null)
    {
        var offhand = user.get_inactive_held_item() as obj_item;
        return !QDELETED(offhand) && offhand is obj_item_melee_touch_attack_mansus_fist ? TRUE : FALSE;
    }

    /// Signal proc for [COMSIG_LIVING_POST_FULLY_HEAL],
    /// Gives the heretic aliving heart on aheal or organ refresh
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:573
    public virtual void after_fully_healed(mob_living source = null, object heal_flags = null)
    {
        if (Dm.truthy(Dm.bitand(heal_flags, Dm.bitor(HEAL_REFRESH_ORGANS, HEAL_ADMIN))))
        {
            var heart_knowledge = get_knowledge(typeof(datum_heretic_knowledge_living_heart)) as datum_heretic_knowledge_living_heart;
            Waiting.NoSleep(heart_knowledge.on_research(source, this));
        }
    }

    /// Signal proc for [COMSIG_LIVING_CULT_SACRIFICED] to reward cultists for sacrificing a heretic
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:581
    public virtual object on_cult_sacrificed(mob_living source = null, DmList invokers = null)
    {
        foreach (mob_dead_observer ghost in Dm.each<mob_dead_observer>(GLOB.dead_mob_list)) // uhh let's find the guy to shove him back in
        {
            if (ghost.mind?.current == source && ghost.client != null) // is it the same guy and do they have the same client
                ghost.reenter_corpse(); // shove them in! it doesnt do it automatically
        }

        // Drop all items and splatter them around messily.
        var dustee_items = Waiting.NoSleep(source.unequip_everything()) as DmList;
        foreach (obj_item loot in Dm.each<obj_item>(dustee_items))
            Waiting.Detach(loot.throw_at(get_step_rand(source) as atom, 2, 4, pick(invokers) as atom, TRUE));

        // Create the blade, give it the heretic and a randomly-chosen master for the soul sword component
        var haunted_blade = Dm.@new<obj_item_melee_cultblade_haunted>(get_turf(source), source, pick(invokers));

        // Cool effect for the rune as well as the item
        if (Dm.locate_type(typeof(obj_effect_rune_convert), get_turf(source)) is obj_effect_rune_convert conversion_rune)
        {
            conversion_rune.gender_reveal(
                outline_color: COLOR_HERETIC_GREEN,
                ray_color: null,
                do_float: FALSE,
                do_layer: FALSE);
        }

        haunted_blade.gender_reveal(outline_color: null, ray_color: COLOR_HERETIC_GREEN);

        foreach (mob_living culto in Dm.each<mob_living>(invokers))
            to_chat(culto, span_cult_large(I18n.T("\"A follower of the forgotten gods! You must be rewarded for such a valuable sacrifice.\"")));

        // Locate a cultist team (Is there a better way??)
        var random_cultist = pick(invokers) as mob_living;
        var antag = random_cultist.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
        if (!Dm.truthy(antag))
            throw Dm.CRASH(assertion_message("code/modules/antagonists/heretic/heretic_antag.dm", 614, "antag"), "code/modules/antagonists/heretic/heretic_antag.dm", 614);
        var cult_team = antag.get_team() as datum_team_cult;

        // Unlock one of 3 special items!
        DmList possible_unlocks = null;
        foreach (object i in Dm.each<object>(cult_team.unlocked_heretic_items))
        {
            if (Dm.truthy(cult_team.unlocked_heretic_items[i]))
                continue;
            possible_unlocks ??= Dm.list(); // LAZYADD
            Dm.append(possible_unlocks, i);
        }
        if (Dm.length(possible_unlocks) > 0)
        {
            object result = pick(possible_unlocks);
            cult_team.unlocked_heretic_items[result] = TRUE;

            foreach (datum_mind mind in Dm.each<datum_mind>(cult_team.members))
            {
                if (mind.current != null)
                {
                    Dm.output_to(mind.current, sound(Dm.resource("sound/effects/magic/clockwork/narsie_attack.ogg"))); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
                    to_chat(mind.current, Dm.add(span_cult_large(span_warning(I18n.T("Arcane and forbidden knowledge floods your forges and archives. The cult has learned how to create the "))), span_cult_large(span_hypnophrase(Dm.text("[]!", result)))));
                }
            }
        }

        return Dm.bitor(SILENCE_SACRIFICE_MESSAGE, DUST_SACRIFICE);
    }

    /**
     * Create our objectives for our heretic.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:695
    public virtual void forge_primary_objectives()
    {
        foreach (datum_objective_pick_path filler in Dm.each<datum_objective_pick_path>(objectives))
        {
            filler.owner = null;
            Dm.remove(ref objectives, filler);
            qdel(filler);
        }

        var research_objective = Dm.@new<datum_objective_heretic_research>(Dm.named("heretic_research_tree", heretic_shops));
        research_objective.owner = owner;
        Dm.append(ref objectives, research_objective);

        int num_heads = 0;
        foreach (mob player in Dm.each<mob>(GLOB.alive_player_list))
        {
            if (Dm.truthy(Dm.bitand(player.mind.assigned_role.job_flags, JOB_HEAD_OF_STAFF)))
                num_heads++;
        }

        var sac_objective = Dm.@new<datum_objective_minor_sacrifice>();
        sac_objective.owner = owner;
        if (num_heads < 2) // They won't get major sacrifice, so bump up minor sacrifice a bit
        {
            sac_objective.target_amount = 5;
            sac_objective.update_explanation_text();
        }
        Dm.append(ref objectives, sac_objective);

        if (num_heads >= 2)
        {
            var other_sac_objective = Dm.@new<datum_objective_major_sacrifice>();
            other_sac_objective.owner = owner;
            Dm.append(ref objectives, other_sac_objective);
        }
    }

    /**
     * Add [target] as a sacrifice target for the heretic.
     * Generates a preview image and associates it with a weakref of the mob.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:726
    public virtual void add_sacrifice_target(mob_living_carbon_human target = null)
    {
        image target_image = image(icon: target.icon, icon_state: target.icon_state);
        target_image.overlays = target.overlays;

        sac_targets ??= Dm.list(); // LAZYSET
        sac_targets[target] = target_image;
        RegisterSignal(target, COMSIG_QDELETING, nameof(on_target_deleted));
        Dm.append(ref all_sac_targets, target.real_name);
    }

    /**
     * Removes [target] from the heretic's sacrifice list.
     * Returns FALSE if no one was removed, TRUE otherwise
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:739
    public virtual object remove_sacrifice_target(mob_living_carbon_human target = null)
    {
        if (!Dm.@in(target, sac_targets))
            return FALSE;

        sac_targets.Remove(target); // LAZYREMOVE
        if (sac_targets.len == 0)
            sac_targets = null;
        UnregisterSignal(target, COMSIG_QDELETING);
        return TRUE;
    }

    /**
     * Signal proc for [COMSIG_QDELETING] registered on sac targets
     * if sacrifice targets are deleted (gibbed, dusted, whatever), free their slot and reference
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:751
    public virtual void on_target_deleted(mob_living_carbon_human source = null)
    {
        remove_sacrifice_target(source);
    }

    /**
     * Increments knowledge by one.
     * Used in callbacks for passive gain over time.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:760
    public virtual async DmTask passive_influence_gain()
    {
        await adjust_knowledge_points(1);
        if (!IS_UNCONSCIOUS(owner?.current))
            to_chat(owner.current, Dm.text("[] []", span_hear(I18n.T("You hear a whisper...")), span_mansus(Dm.str(pick_list(HERETIC_INFLUENCE_FILE, "drain_message")))));
        _addtimer(Dm.@new<datum_callback>(this, nameof(passive_influence_gain)), passive_gain_timer, file: "code/modules/antagonists/heretic/heretic_antag.dm", line: 764);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:766
    public virtual async DmTask adjust_knowledge_points(float amount, float update = TRUE)
    {
        knowledge_points = max(0, knowledge_points + amount); // Don't allow negative knowledge points
        knowledge_gained += max(0, amount);
        if (knowledge_gained > points_to_aura && !Dm.truthy(unlimited_blades))
            await disable_blade_breaking();
        if (Dm.truthy(update))
            await update_data_for_all_viewers();
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:774
    public override object roundend_report()
    {
        DmList parts = Dm.list();

        bool succeeded = true;

        Dm.append(parts, printplayer(owner));
        Dm.append(parts, Dm.text("<b>Sacrifices Made:</b> []", total_sacrifices));
        Dm.append(parts, Dm.text("The heretic's sacrifice targets were: [].", english_list(all_sac_targets, nothing_text: "No one")));
        if (objectives.len > 0)
        {
            int count = 1;
            foreach (datum_objective objective in Dm.each<datum_objective>(objectives))
            {
                if (!Dm.truthy(objective.check_completion()))
                    succeeded = false;
                Dm.append(parts, Dm.text("<b>Objective #[]</b>: [] []", count, objective.explanation_text, objective.get_roundend_success_suffix()));
                count++;
            }
        }
        if (Dm.truthy(feast_of_owls))
            Dm.append(parts, span_greentext("Ascension Forsaken"));
        if (Dm.truthy(ascended))
            Dm.append(parts, span_greentext(span_big("THE HERETIC ASCENDED!")));
        else if (succeeded)
            Dm.append(parts, span_greentext("The heretic was successful, but did not ascend!"));
        else
            Dm.append(parts, span_redtext("The heretic has failed."));

        Dm.append(parts, "<b>Knowledge Researched:</b> ");

        DmList string_of_knowledge = Dm.list();

        foreach (object knowledge_path in Dm.each<object>(researched_knowledge))
        {
            var knowledge_info = researched_knowledge[knowledge_path] as DmList;
            var knowledge = knowledge_info[HKT_INSTANCE] as datum_heretic_knowledge;
            Dm.append(string_of_knowledge, knowledge.name);
        }

        Dm.append(parts, english_list(string_of_knowledge));

        return parts.Join("<br>");
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:813
    public override object get_admin_commands()
    {
        var result = base.get_admin_commands() as DmList;

        object heart = has_living_heart();
        if (Dm.eq(heart, HERETIC_NO_LIVING_HEART))
            result["Give Living Heart"] = Dm.@new<datum_callback>(this, nameof(give_living_heart));
        else if (Dm.eq(heart, HERETIC_HAS_LIVING_HEART))
        {
            result["Add Heart Target (Marked Mob)"] = Dm.@new<datum_callback>(this, nameof(add_marked_as_target));
            result["Remove Heart Target"] = Dm.@new<datum_callback>(this, nameof(remove_target));
        }

        result["Adjust Knowledge Points"] = Dm.@new<datum_callback>(this, nameof(admin_change_points));
        result["Give Focus"] = Dm.@new<datum_callback>(this, nameof(admin_give_focus));
        return result;
    }

    /**
     * Admin proc for giving a heretic a Living Heart easily.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:829
    public virtual async DmTask give_living_heart(mob admin = null)
    {
        if (admin.client?.holder == null)
        {
            to_chat(admin, span_warning(I18n.T("You shouldn't be using this!")));
            return;
        }

        var heart_knowledge = get_knowledge(typeof(datum_heretic_knowledge_living_heart)) as datum_heretic_knowledge_living_heart;
        if (heart_knowledge == null)
        {
            to_chat(admin, span_warning(I18n.T("The heretic doesn't have a living heart knowledge for some reason. What?")));
            return;
        }

        await heart_knowledge.on_research(owner.current, this);
    }

    /**
     * Admin proc for adding a marked mob to a heretic's sac list.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:844
    public virtual async DmTask add_marked_as_target(mob admin = null)
    {
        if (admin.client?.holder == null)
        {
            to_chat(admin, span_warning(I18n.T("You shouldn't be using this!")));
            return;
        }

        if (admin.client?.holder.marked_datum is not mob_living_carbon_human new_target)
        {
            to_chat(admin, span_warning(I18n.T("You need to mark a human to do this!")));
            return;
        }

        if (Dm.eq(await tgui_alert(admin, I18n.T("Let them know their targets have been updated?"), I18n.T("Whispers of the Mansus"), Dm.list(I18n.T("Yes"), I18n.T("No"))), I18n.T("Yes")))
        {
            to_chat(owner.current, span_danger(I18n.T("The Mansus has modified your targets. Go find them!")));
            to_chat(owner.current, span_danger(I18n.T("[], the [].", new_target.real_name, (object)new_target.mind?.assigned_role?.title ?? "human")));
        }

        add_sacrifice_target(new_target);
    }

    /**
     * Admin proc for removing a mob from a heretic's sac list.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:863
    public virtual async DmTask remove_target(mob admin = null)
    {
        if (admin.client?.holder == null)
        {
            to_chat(admin, span_warning(I18n.T("You shouldn't be using this!")));
            return;
        }

        DmList removable = Dm.list();
        foreach (mob_living_carbon_human old_target in Dm.each<mob_living_carbon_human>(sac_targets))
            removable[old_target.name] = old_target;

        object name_of_removed = await tgui_input_list(admin, I18n.T("Choose a human to remove"), I18n.T("Who to Spare"), removable);
        if (QDELETED(this) || admin.client?.holder == null || name_of_removed == null)
            return;
        var chosen_target = removable[name_of_removed] as mob_living_carbon_human;
        if (QDELETED(chosen_target) || !ishuman(chosen_target))
            return;

        if (!Dm.truthy(remove_sacrifice_target(chosen_target)))
        {
            to_chat(admin, span_warning(I18n.T("Failed to remove [] from []'s sacrifice list. Perhaps they're no longer in the list anyways.", name_of_removed, owner)));
            return;
        }

        if (Dm.eq(await tgui_alert(admin, I18n.T("Let them know their targets have been updated?"), I18n.T("Whispers of the Mansus"), Dm.list(I18n.T("Yes"), I18n.T("No"))), I18n.T("Yes")))
            to_chat(owner.current, span_danger(I18n.T("The Mansus has modified your targets.")));
    }

    /**
     * Admin proc for easily adding / removing knowledge points.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:889
    public virtual async DmTask admin_change_points(mob admin = null)
    {
        if (admin.client?.holder == null)
        {
            to_chat(admin, span_warning(I18n.T("You shouldn't be using this!")));
            return;
        }

        object change_num = await tgui_input_number(admin, I18n.T("Add or remove knowledge points"), I18n.T("Points"), 0, 100, -100);
        if (!Dm.truthy(change_num) || QDELETED(this))
            return;

        await adjust_knowledge_points(Dm.num(change_num));
    }

    /**
     * Admin proc for giving a heretic a focus.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:903
    public virtual async DmTask admin_give_focus(mob admin = null)
    {
        if (admin.client?.holder == null)
        {
            to_chat(admin, span_warning(I18n.T("You shouldn't be using this!")));
            return;
        }

        var pawn = owner.current as mob_living;
        await pawn.equip_to_slot_if_possible(Dm.@new<obj_item_clothing_neck_heretic_focus>(get_turf(pawn)), ITEM_SLOT_NECK, TRUE, TRUE);
        to_chat(pawn, span_mansus(I18n.T("The Mansus has manifested you a focus.")));
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:912
    public override object antag_panel_data()
    {
        DmList string_of_knowledge = Dm.list();

        foreach (object knowledge_path in Dm.each<object>(researched_knowledge))
        {
            var knowledge = (researched_knowledge[knowledge_path] as DmList)[HKT_INSTANCE] as datum_heretic_knowledge;
            if (knowledge is datum_heretic_knowledge_ultimate)
                Dm.append(string_of_knowledge, span_bold(knowledge.name));
            else
                Dm.append(string_of_knowledge, knowledge.name);
        }

        return Dm.text("<br><b>Research Done:</b><br>[]<br>", english_list(string_of_knowledge, and_text: ", and "));
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:924
    public override object antag_panel_objectives()
    {
        object result = base.antag_panel_objectives();

        result = Dm.add(result, "<br>");
        result = Dm.add(result, "<i><b>Current Targets:</b></i><br>");
        if (LAZYLEN(sac_targets) > 0)
        {
            foreach (mob_living_carbon_human target in Dm.each<mob_living_carbon_human>(sac_targets))
                result = Dm.add(result, Dm.text(" - <b>[]</b>, the [].<br>", target.real_name, (object)target.mind?.assigned_role?.title ?? "human"));
        }
        else
            result = Dm.add(result, "<i>None!</i><br>");
        result = Dm.add(result, "<br>");
        return result;
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:937
    public virtual async DmTask<object> purchase_knowledge(Type knowledge_type = null, string category = null, float? update = null)
    {
        category ??= HERETIC_KNOWLEDGE_TREE;
        float do_update = update ?? TRUE;
        if (heretic_shops[category] is not DmList shop_list)
        {
            stack_trace(Dm.text("Heretic attempted to learn knowledge from a non-existent category! (Got: [])", category), "code/modules/antagonists/heretic/heretic_antag.dm", 940);
            return FALSE;
        }

        if (shop_list[knowledge_type] is not DmList knowledge_data)
        {
            stack_trace(Dm.text("[] purchase_knowledge was given a path that doesn't exist in the heretic [] knowledge list! (Got: [])", type, category, knowledge_type), "code/modules/antagonists/heretic/heretic_antag.dm", 945);
            return FALSE;
        }

        float cost = Dm.num(knowledge_data[HKT_COST]);
        if (cost > knowledge_points)
            return FALSE;
        if (!Dm.truthy(await gain_knowledge(knowledge_type, category, do_update)))
            return FALSE;
        await adjust_knowledge_points(-cost, FALSE);
        return TRUE;
    }

    /**
     * Learns the passed [typepath] of knowledge, creating a knowledge datum
     * and adding it to our researched knowledge list.
     *
     * Returns TRUE if the knowledge was added successfully. FALSE otherwise.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:961
    public virtual async DmTask<object> gain_knowledge(object knowledge_type = null, string category = null, float? update = null)
    {
        category ??= HERETIC_KNOWLEDGE_TREE;
        float do_update = update ?? TRUE;
        var knowledge_list = heretic_shops[category] as DmList;
        if (knowledge_type is not Type knowledge_path)
        {
            stack_trace(Dm.text("[] gain_knowledge was given an invalid path! (Got: [])", type, knowledge_type), "code/modules/antagonists/heretic/heretic_antag.dm", 964);
            return FALSE;
        }
        if (knowledge_list[knowledge_path] is not DmList knowledge_data)
        {
            knowledge_data = make_knowledge_entry(knowledge_path, null, category) as DmList;
            (heretic_shops[category] as DmList)[knowledge_path] = knowledge_data;
        }
        if (get_knowledge(knowledge_path) != null)
            return FALSE;
        var initialized_knowledge = Dm.@new(knowledge_path) as datum_heretic_knowledge;
        if (!Dm.truthy(await initialized_knowledge.pre_research(owner.current, this)))
            return FALSE;
        var entry = knowledge_data.Copy();
        researched_knowledge[knowledge_path] = entry;
        entry[HKT_INSTANCE] = initialized_knowledge;
        entry[HKT_CATEGORY] = category;

        // case for letting you modify depth post-purchase
        object purchased_depth = knowledge_data[HKT_PURCHASED_DEPTH];
        if (!Dm.eq(purchased_depth, 0) && Dm.isnum(purchased_depth))
            entry[HKT_DEPTH] = purchased_depth;

        Dm.remove(knowledge_list, knowledge_path);

        await initialized_knowledge.on_research(owner.current, this);
        if (Dm.truthy(do_update))
            await update_data_for_all_viewers();

        return TRUE;
    }

    /**
     * Get a list of all knowledge IDs that we can currently research.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:995
    public virtual object get_researchable_knowledge()
    {
        DmList researchable_knowledge = Dm.list();
        DmList banned_knowledge = Dm.list();
        foreach (object knowledge_type in Dm.each<object>(researched_knowledge))
        {
            var knowledge_info = researched_knowledge[knowledge_type] as DmList;
            Dm.combine(researchable_knowledge, knowledge_info[HKT_NEXT]);
            Dm.combine(banned_knowledge, knowledge_info[HKT_BAN]);
            Dm.combine(banned_knowledge, knowledge_type);
        }
        Dm.remove(researchable_knowledge, banned_knowledge);
        return researchable_knowledge;
    }

    /**
     * Get a list of all knowledge datums that we've researched.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1009
    public virtual object get_researched_knowledge()
    {
        DmList knowledge_list = Dm.list();
        foreach (object knowledge_type in Dm.each<object>(researched_knowledge))
            Dm.append(knowledge_list, (researched_knowledge[knowledge_type] as DmList)[HKT_INSTANCE]);
        return knowledge_list;
    }

    /**
     * Get a list of all knowledge datums that we've researched in a specific category.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1018
    public virtual object get_researched_knowledge_by_category(object category_type = null)
    {
        DmList knowledge_list = Dm.list();
        foreach (object knowledge_type in Dm.each<object>(researched_knowledge))
        {
            var entry = researched_knowledge[knowledge_type] as DmList;
            if (Dm.eq(entry[HKT_CATEGORY], category_type))
                Dm.append(knowledge_list, entry[HKT_INSTANCE]);
        }
        return knowledge_list;
    }

    /**
     * Check if the wanted type-path is in the list of research knowledge.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1029
    public virtual object get_knowledge(object wanted = null)
    {
        if (researched_knowledge[wanted] is DmList knowledge_data)
            return knowledge_data[HKT_INSTANCE];
        return null;
    }

    /// Makes our heretic more able to rust things.
    /// if side_path_only is set to TRUE, this function does nothing for rust heretics.
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1037
    public virtual void increase_rust_strength(float? side_path_only = null)
    {
        if (Dm.truthy(side_path_only ?? FALSE) && get_knowledge(typeof(datum_heretic_knowledge_limited_amount_starting_base_rust)) != null)
            return;

        rust_strength++;
    }

    /**
     * Get a list of all rituals this heretic can invoke on a rune.
     * Iterates over all of our knowledge and, if we can invoke it, adds it to our list.
     *
     * Returns an associated list of [knowledge name] to [knowledge datum] sorted by knowledge priority.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1049
    public virtual object get_rituals()
    {
        DmList rituals = Dm.list();

        foreach (object knowledge_path in Dm.each<object>(researched_knowledge))
        {
            var knowledge = (researched_knowledge[knowledge_path] as DmList)[HKT_INSTANCE] as datum_heretic_knowledge;
            if (!Dm.truthy(knowledge.can_be_invoked(this)))
                continue;
            Dm.append(rituals, knowledge);
        }

        return sortTim(rituals, "/proc/" + nameof(GlobalProcs.cmp_heretic_knowledge));
    }

    /**
     * Checks to see if our heretic can ccurrently ascend.
     *
     * Returns FALSE if not all of our objectives are complete, or TRUE otherwise.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1065
    public virtual object can_ascend()
    {
        if (Dm.truthy(feast_of_owls))
            return I18n.T("The owls have taken your right of ascension (denied ascension)."); // We sold our ambition for immediate power :/
        if (!Dm.truthy(can_assign_self_objectives))
            return I18n.T("The Mansus has spurned you (denied ascension).");
        foreach (datum_objective must_be_done in Dm.each<datum_objective>(objectives))
        {
            if (!Dm.truthy(must_be_done.check_completion()))
                return I18n.T("Must complete all objectives before ascending.");
        }
        float config_time = Dm.num(config.Get(typeof(datum_config_entry_number_minimum_ascension_time))) * MINUTES;

        float time_passed = STATION_TIME_PASSED();
        if (config_time >= time_passed)
            return I18n.T("Too early, must wait [] before ascending.", DisplayTimeText(config_time - time_passed));
        return HERETIC_CAN_ASCEND;
    }

    /**
     * Helper to determine if a Heretic
     * - Has a Living Heart
     * - Has a an organ in the correct slot that isn't a living heart
     * - Is missing the organ they need in the slot to make a living heart
     *
     * Returns HERETIC_NO_HEART_ORGAN if they have no heart (organ) at all,
     * Returns HERETIC_NO_LIVING_HEART if they have a heart (organ) but it's not a living one,
     * and returns HERETIC_HAS_LIVING_HEART if they have a living heart
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1090
    public virtual object has_living_heart()
    {
        if (owner.current?.get_organ_slot(living_heart_organ_slot) is not obj_item_organ our_living_heart)
            return HERETIC_NO_HEART_ORGAN;

        if (!HAS_TRAIT(our_living_heart, TRAIT_LIVING_HEART))
            return HERETIC_NO_LIVING_HEART;

        return HERETIC_HAS_LIVING_HEART;
    }

    // Holy water's lines for a heretic (reagents/other_reagents.dm:372-383), kept with the heretic so the reagent's
    // on_mob_life calls them in one line: every researched spell loses its holy water share of its charges.
    // Returns TRUE when a spell lost any, which starts the reagent's cooldown.
    // tg: code/modules/reagents/chemistry/reagents/other_reagents.dm:373
    public async DmTask<bool> drain_spells_by_holy_water(mob_living affected_mob)
    {
        bool removed_any = false;
        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(get_researched_knowledge()))
        {
            if (Dm.truthy(await spell.remove_charges(ceil(spell.max_charges * spell.holywater_drain_amount))))
                removed_any = true;
        }
        if (removed_any)
            to_chat(affected_mob, span_mansus(I18n.T("Your intricate rituals are distrupted by the holy water scouring your body!")));
        return removed_any;
    }
}

/// Spreading colour and rays around an item (a cultist's haunted blade, a convert rune) when a heretic is sacrificed to the cult.
public partial class obj
{
    /**
     * Creates an animation of the item slowly lifting up from the floor with a colored outline, then slowly drifting back down.
     * Arguments:
     * * outline_color: Default is between pink and light blue, is the color of the outline filter.
     * * ray_color: Null by default. If not set, just copies outline. Used for the ray filter.
     * * anim_time: Total time of the animation. Split into two different calls.
     * * do_float: Lets you disable the sprite floating up and down.
     * * do_layer: Lets you disable the layering increase.
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:643
    public virtual void gender_reveal(object outline_color = null, object ray_color = null, float? anim_time = null, float? do_float = null, float? do_layer = null)
    {
        float time = anim_time ?? 10 * SECONDS;
        object og_layer = null;
        if (Dm.truthy(do_layer ?? TRUE))
        {
            // Layering above to stand out!
            og_layer = layer;
            layer = ABOVE_MOB_LAYER;
        }

        // Slowly floats up, then slowly goes down.
        if (Dm.truthy(do_float ?? TRUE))
        {
            animate(this, Dm.named("pixel_y", 12), Dm.named("time", time * 0.5f), Dm.named("easing", (int)QUAD_EASING | (int)EASE_OUT));
            animate(Dm.named("pixel_y", 0), Dm.named("time", time * 0.5f), Dm.named("easing", (int)QUAD_EASING | (int)EASE_IN));
        }

        // Adding a cool outline effect
        if (Dm.truthy(outline_color))
        {
            add_filter("gender_reveal_outline", 3, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", outline_color), Dm.kv("size", 0.5f)));
            // Animating it!
            object gay_filter = get_filter("gender_reveal_outline");
            animate(gay_filter, Dm.named("alpha", 110), Dm.named("time", 1.5f * SECONDS), Dm.named("loop", -1));
            animate(Dm.named("alpha", 40), Dm.named("time", 2.5f * SECONDS));
        }

        // Adding a cool ray effect
        if (Dm.truthy(ray_color))
        {
            add_filter(name: "gender_reveal_ray", priority: 1, @params: Dm.list(
                Dm.kv("type", "rays"),
                Dm.kv("size", 45),
                Dm.kv("color", ray_color),
                Dm.kv("density", 6)));
            // Animating it!
            object ray_filter = get_filter("gender_reveal_ray");
            // I understand nothing but copypaste saves lives
            animate(ray_filter, Dm.named("offset", 100), Dm.named("time", 30 * SECONDS), Dm.named("loop", -1), Dm.named("flags", ANIMATION_PARALLEL));
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(remove_gender_reveal_fx), og_layer), time, file: "code/modules/antagonists/heretic/heretic_antag.dm", line: 684);
    }

    /**
     * Removes the non-animate effects from above proc
     */
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:689
    public virtual void remove_gender_reveal_fx(object og_layer = null)
    {
        remove_filter(Dm.list("gender_reveal_outline", "gender_reveal_ray"));
        layer = Dm.num(og_layer);
    }
}

// tg: code/modules/antagonists/heretic/heretic_antag.dm:1101
public partial class datum_objective_pick_path : datum_objective
{
}

/// Heretic's minor sacrifice objective. "Minor sacrifices" includes anyone.
// tg: code/modules/antagonists/heretic/heretic_antag.dm:1106
public partial class datum_objective_minor_sacrifice : datum_objective
{
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1108
    [DmParams("text")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        target_amount = 4;
        update_explanation_text();
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1113
    public override void update_explanation_text()
    {
        base.update_explanation_text();
        explanation_text = I18n.T("Sacrifice at least [] crewmembers.", target_amount);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1117
    public override object check_completion()
    {
        if (owner?.has_antag_datum(typeof(datum_antagonist_heretic)) is not datum_antagonist_heretic heretic_datum)
            return FALSE;
        return Dm.truthy(completed) || heretic_datum.total_sacrifices >= target_amount ? TRUE : FALSE;
    }
}

/// Heretic's major sacrifice objective. "Major sacrifices" are heads of staff.
// tg: code/modules/antagonists/heretic/heretic_antag.dm:1125
public partial class datum_objective_major_sacrifice : datum_objective
{
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1129
    public override object check_completion()
    {
        if (owner?.has_antag_datum(typeof(datum_antagonist_heretic)) is not datum_antagonist_heretic heretic_datum)
            return FALSE;
        return Dm.truthy(completed) || heretic_datum.high_value_sacrifices >= target_amount ? TRUE : FALSE;
    }
}

/// Heretic's research objective. "Research" is heretic knowledge nodes (You start with some).
// tg: code/modules/antagonists/heretic/heretic_antag.dm:1137
public partial class datum_objective_heretic_research : datum_objective
{
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1140
    [DmParams("text", "heretic_research_tree")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var heretic_research_tree = Dm.arg(__extra, 1) as DmList ?? Dm.list();

        // Factor in the length of the main path
        float tree_length = Dm.length(heretic_research_tree[HERETIC_KNOWLEDGE_TREE]);
        target_amount += tree_length > 0 ? tree_length : 10;
        // Factor in base research we spawn with (otherwise it'd be too easy)
        target_amount += GLOB.heretic_start_knowledge.len;
        // Factor in free knowledge, no challenge there
        float drafts = ceil(Dm.length(heretic_research_tree[HERETIC_KNOWLEDGE_DRAFT]) / 3);
        target_amount += drafts > 0 ? drafts : 4;

        // The actual challenge factor is introduced here, adding a random amount of additional knowledge needed
        target_amount += rand(2, 4);

        update_explanation_text();
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1155
    public override void update_explanation_text()
    {
        base.update_explanation_text();
        explanation_text = I18n.T("Research at least [] knowledge from the Mansus. You start with [] researched.", target_amount, GLOB.heretic_start_knowledge.len);
    }

    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1159
    public override object check_completion()
    {
        if (owner?.has_antag_datum(typeof(datum_antagonist_heretic)) is not datum_antagonist_heretic heretic_datum)
            return FALSE;
        return Dm.truthy(completed) || heretic_datum.researched_knowledge.len >= target_amount ? TRUE : FALSE;
    }
}

// tg: code/modules/antagonists/heretic/heretic_antag.dm:1166
public partial class datum_objective_heretic_summon : datum_objective
{
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:1172
    public override object check_completion()
    {
        return Dm.truthy(completed) || num_summoned >= target_amount ? TRUE : FALSE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:41  var/static/list/blacklisted_rune_turfs
    internal DmList datum_antagonist_heretic__blacklisted_rune_turfs;
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:43  var/static/list/path_info
    internal DmList datum_antagonist_heretic__path_info;
    // tg: code/modules/antagonists/heretic/heretic_antag.dm:70  var/static/mutable_appearance/eldritch_overlay
    internal mutable_appearance datum_antagonist_heretic__eldritch_overlay;
}
