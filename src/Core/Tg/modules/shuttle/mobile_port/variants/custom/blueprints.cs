// Translated from tgstation (snapshot 1d99bd7f): code/modules/shuttle/mobile_port/variants/custom/blueprints.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_shuttle_mobile_port_variants_custom_blueprints;

namespace Anomaly.Core.Tg;

// The whole file: the shuttle blueprints (design a custom shuttle from the frame the holder stands on, expand it, split its areas,
// christen it with a glass bottle, copy the plans to blank blueprints or to a cyborg's database), with the visualization of the shuttle
// frames around the holder (the green, red and clear tiles the holder's client sees) and tg's ShuttleBlueprints window. The var blocks
// are generated.

// tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:1
public partial class obj_effect_client_image_holder_shuttle_construction_visualization : obj_effect_client_image_holder
{
}

// tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:9
public partial class datum_proximity_monitor_advanced_shuttle_construction_visualizer : datum_proximity_monitor_advanced
{
    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:15
    [DmParams("_host", "range", "_ignore_if_not_on_turf")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        parent = Dm.arg(__extra, 0) as obj_item_shuttle_blueprints;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:19
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        parent = null;
        QDEL_LIST_ASSOC_VAL(image_holders);
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:24
    public virtual async DmTask set_user(mob new_user = null)
    {
        if (user != null)
        {
            foreach (turf turf in Dm.each<turf>(image_holders))
            {
                obj_effect_client_image_holder holder = image_holders[turf] as obj_effect_client_image_holder;
                holder.remove_seer(user);
            }
            UnregisterSignal(user, Dm.list(COMSIG_MOB_LOGIN, COMSIG_MOB_LOGOUT));
            client client = user.client;
            if (client != null)
                UnregisterSignal(client, Dm.list(COMSIG_VIEW_SET, COMSIG_CLIENT_SET_EYE));
        }
        if (new_user != null)
        {
            user = new_user;
            foreach (turf turf in Dm.each<turf>(image_holders))
            {
                obj_effect_client_image_holder holder = image_holders[turf] as obj_effect_client_image_holder;
                holder.add_seer(user);
            }
            RegisterSignal(user, COMSIG_MOB_LOGIN, nameof(on_user_login));
            RegisterSignal(user, COMSIG_MOB_LOGOUT, nameof(unregister_client));
            client client = user.client;
            if (client != null)
                await register_client(client);
        }
        else
            unregister_client();
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:46
    public virtual async DmTask register_client(client client = null)
    {
        atom eye = client.eye;
        if (eye != null)
            await set_host(client.eye);
        DmList view_size = getviewsize(client.view);
        await set_range(CEILING(Math.Max(Dm.num(view_size[1]), Dm.num(view_size[2])) / 2, 1) + 1);
        RegisterSignal(client, COMSIG_VIEW_SET, nameof(on_view_set));
        RegisterSignal(client, COMSIG_CLIENT_SET_EYE, nameof(on_set_eye));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:55
    [SignalHandler]
    public virtual void unregister_client()
    {
        Waiting.NoSleep(set_host(parent));
        Waiting.NoSleep(set_range(0));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:60
    [SignalHandler]
    public virtual void on_user_login(mob source = null)
    {
        Waiting.NoSleep(register_client(source.client));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:64
    [SignalHandler]
    public virtual void on_view_set(datum source = null, object new_view = null)
    {
        DmList view_size = getviewsize(new_view);
        Waiting.NoSleep(set_range(CEILING(Math.Max(Dm.num(view_size[1]), Dm.num(view_size[2])) / 2, 1) + 1));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:69
    [SignalHandler]
    public virtual void on_set_eye(datum source = null, atom old_eye = null, atom new_eye = null)
    {
        Waiting.NoSleep(set_host(new_eye));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:73
    public override void setup_field_turf(turf target = null)
    {
        obj_effect_client_image_holder_shuttle_construction_visualization holder = Dm.@new<obj_effect_client_image_holder_shuttle_construction_visualization>(target, Dm.list());
        image_holders[target] = holder;
        evaluate_turf_overlay(holder, target);
        RegisterSignals(target, Dm.list(
            COMSIG_TURF_CHANGE,
            COMSIG_TURF_AREA_CHANGED,
            SIGNAL_ADDTRAIT(TRAIT_SHUTTLE_CONSTRUCTION_TURF),
            SIGNAL_REMOVETRAIT(TRAIT_SHUTTLE_CONSTRUCTION_TURF)
        ), nameof(on_turf_updated));
        if (user != null)
            holder.add_seer(user);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:86
    public override void cleanup_field_turf(turf target = null)
    {
        qdel(image_holders[target]);
        Dm.remove(image_holders, target);
        UnregisterSignal(target, Dm.list(
            COMSIG_TURF_CHANGE,
            COMSIG_TURF_AREA_CHANGED,
            SIGNAL_ADDTRAIT(TRAIT_SHUTTLE_CONSTRUCTION_TURF),
            SIGNAL_REMOVETRAIT(TRAIT_SHUTTLE_CONSTRUCTION_TURF)
        ));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:96
    [SignalHandler]
    public virtual void on_turf_updated(turf source = null)
    {
        evaluate_turf_overlay(image_holders[source] as obj_effect_client_image_holder, source);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:100
    public virtual void evaluate_turf_overlay(obj_effect_client_image_holder holder = null, turf target = null)
    {
        area turf_area = target.loc as area;
        if (HAS_TRAIT(target, TRAIT_SHUTTLE_CONSTRUCTION_TURF))
        {
            holder.image_state = "green";
            if (Dm.truthy(turf_area.allow_shuttle_docking))
            {
                if (!Dm.truthy(GLOB.custom_areas[turf_area]) && turf_area.apc != null)
                {
                    obj_machinery_power_apc apc = turf_area.apc;
                    turf apc_turf = get_turf(apc) as turf;
                    if (target == apc_turf)
                        holder.image_state = "red";
                }
            }
            else
                holder.image_state = "red";
        }
        else
        {
            holder.image_state = "transparent";
            if (Dm.truthy(GLOB.custom_areas[turf_area]) && HAS_TRAIT(turf_area, TRAIT_HAS_SHUTTLE_CONSTRUCTION_TURF))
            {
                if (turf_area.apc != null)
                {
                    obj_machinery_power_apc apc = turf_area.apc;
                    turf apc_turf = get_turf(apc) as turf;
                    if (HAS_TRAIT(apc_turf, TRAIT_SHUTTLE_CONSTRUCTION_TURF))
                        holder.image_state = "red";
                }
            }
        }
        holder.regenerate_image();
    }
}

// tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:123
public partial class obj_item_shuttle_blueprints : obj_item
{
    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:148
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        prox_monitor = Dm.@new<datum_proximity_monitor_advanced_shuttle_construction_visualizer>(this, 0, FALSE);
        update_appearance();
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:153
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref prox_monitor);
        return base.Destroy(force);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:157
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (Dm.eq(slot, ITEM_SLOT_HANDS))
            await AddComponent(typeof(datum_component_connect_inventory), user, connections, ITEM_SLOT_HANDS);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:162  (var/static/list/connections, rules 10.6)
    private static ref DmList connections => ref TgState.Current.obj_item_shuttle_blueprints__connections;

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:163
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        stop_visualizing(user);
        qdel(GetComponent(typeof(datum_component_connect_inventory)));
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:168
    [SignalHandler]
    public virtual object christen_check(obj_item source = null, atom attacked = null, mob_living user = null)
    {
        obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
        if (shuttle == null)
            return null;
        if (!iswallturf(attacked))
            return null;
        if (!(source is obj_item_reagent_containers_cup_glass_bottle))
            return null;
        if (!Dm.eq(SSshuttle.get_containing_shuttle(attacked), shuttle))
            return null;
        if (HAS_TRAIT_FROM(user, TRAIT_ATTEMPTING_CHRISTENING, REF(shuttle)))
            return null;
        object dot = COMPONENT_CANCEL_ATTACK_CHAIN;
        obj_item_reagent_containers_cup_glass_bottle bottle = (obj_item_reagent_containers_cup_glass_bottle)source;
        if (!Dm.eq(shuttle.master_blueprint?.resolve(), this))
        {
            to_chat(user, span_warning(I18n.T(Tx.only_the_master_blueprint_for_grants_you, shuttle, shuttle.p_them())));
            return dot;
        }
        turf user_turf = get_turf(user) as turf;
        if (user_turf != null && isshuttleturf(user_turf))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_cant_rechristen_from_inside_of, shuttle, shuttle.p_them())));
            return dot;
        }
        if (!Dm.truthy(bottle.isGlass))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_cant_break_against, bottle, attacked)));
            return dot;
        }
        if (Dm.num(((datum_reagents)bottle.reagents).total_volume) < CHEMICAL_QUANTISATION_LEVEL)
        {
            to_chat(user, span_warning(I18n.T(Tx.you_should_put_some_christening_fluid_in, bottle)));
            return dot;
        }
        Waiting.Detach(christen(user, shuttle, attacked, user.active_hand_index)); // INVOKE_ASYNC
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:197
    public virtual async DmTask christen(mob_living user = null, obj_docking_port_mobile_custom shuttle = null, atom attacked = null, object hand = null)
    {
        object trait_source = REF(shuttle);
        ADD_TRAIT(user, TRAIT_ATTEMPTING_CHRISTENING, trait_source);
        object new_name = reject_bad_name(await tgui_input_text(user, I18n.T(Tx.what_would_you_like_to_rechristen_as, shuttle), I18n.T(Tx.shuttle_rechristening), max_length: 128), allow_numbers: TRUE, strict: TRUE, cap_after_symbols: FALSE);
        if (QDELETED(user))
            return;
        REMOVE_TRAIT(user, TRAIT_ATTEMPTING_CHRISTENING, trait_source);
        if (!Dm.truthy(new_name))
        {
            user.balloon_alert(user, I18n.T(Tx.cancelled));
            return;
        }
        new_name = apply_text_macros(Dm.str(new_name));
        obj_item hitting_implement = Dm.locate<obj_item_reagent_containers_cup_glass_bottle>(user.held_items) as obj_item;
        hitting_implement ??= user.get_item_for_held_index(hand) as obj_item;
        if (!Dm.truthy(await attacked.IsReachableBy(user, hitting_implement.reach)))
        {
            user.balloon_alert(user, I18n.T(Tx.out_of_range));
            return;
        }
        obj_item_reagent_containers_cup_glass_bottle bottle = hitting_implement as obj_item_reagent_containers_cup_glass_bottle;
        if (!(bottle != null && Dm.truthy(bottle.isGlass)))
            bottle = null;
        bool shuttle_exists = !QDELETED(shuttle);
        if (!shuttle_exists)
            to_chat(user, span_warning(I18n.T(Tx.wasnt_there_supposed_to_be_a_shuttle)));
        bool has_blueprints = !QDELETED(this) && Dm.@in(this, user.gather_belongings());
        turf attacked_turf = attacked as turf;
        bool is_closed_turf = isclosedturf(attacked_turf);
        bool is_shuttle_turf = isshuttleturf(attacked_turf);
        bool off_shuttle = !Dm.eq(SSshuttle.get_containing_shuttle(get_turf(user)), shuttle);
        bool has_bottle = bottle != null;
        bool bottle_empty = bottle != null && Dm.num(((datum_reagents)bottle.reagents).total_volume) < CHEMICAL_QUANTISATION_LEVEL;
        bool is_clumsy = HAS_TRAIT(user, TRAIT_CLUMSY);
        bool clumsy_check = is_clumsy && Dm.truthy(prob(25));
        if (!(has_blueprints && is_closed_turf && is_shuttle_turf && off_shuttle && has_bottle && !clumsy_check && !bottle_empty))
        {
            string msg = I18n.T(Tx.tries_to_christen_the_shuttle_with, user, hitting_implement != null ? Dm.text("[]", hitting_implement.get_examine_name()) : I18n.T(Tx.empty_fist, user.p_their()));
            string self_msg = I18n.T(Tx.you_try_to_christen_the_shuttle_with, hitting_implement != null ? Dm.text("[]", hitting_implement.get_examine_name()) : I18n.T(Tx.your_empty_fist));
            if (!is_closed_turf || clumsy_check)
            {
                msg = I18n.T(Tx.but_miss_hitting_instead, msg, user.p_es(), user.p_themselves());
                self_msg = I18n.T(Tx.but_miss_hitting_yourself_instead, self_msg);
                msg += "!";
                self_msg += "!";
                if (is_clumsy)
                    msg = I18n.T(Tx.what_a_klutz, msg);
                object old_combat_mode = user.combat_mode;
                user.set_combat_mode(TRUE);
                // Stupid code to bypass pacifism checks, since unintentional hits like this one shouldn't be blocked by pacifism
                DmList pacifism_sources = GET_TRAIT_SOURCES(user, TRAIT_PACIFISM) as DmList;
                REMOVE_TRAIT(user, TRAIT_PACIFISM, pacifism_sources);
                if (hitting_implement != null)
                {
                    await hitting_implement.attack__proc(user, user);
                    if (bottle != null)
                        await bottle.smash(user, user); // Because smashing a bottle isn't part of its main melee attack chain
                }
                else
                    await user.resolve_unarmed_attack(user);
                if (Dm.truthy(length(pacifism_sources)))
                    ADD_TRAIT(user, TRAIT_PACIFISM, pacifism_sources);
                user.set_combat_mode(old_combat_mode);
            }
            else
            {
                if (!shuttle_exists)
                {
                    msg = I18n.T(Tx.but_there_was_no_shuttle_to_christen, msg);
                    self_msg = I18n.T(Tx.but_there_was_no_shuttle_to_christen, self_msg);
                }
                else if (!off_shuttle)
                {
                    msg = I18n.T(Tx.but_youre_suppossed_to_do_that_outside, msg, shuttle.p_them());
                    self_msg = I18n.T(Tx.but_youre_suppossed_to_do_that_outside, self_msg, shuttle.p_them());
                }
                else if (!is_shuttle_turf)
                {
                    msg = I18n.T(Tx.but_miss_hitting_instead_2, msg, user.p_es(), attacked);
                    self_msg = I18n.T(Tx.but_miss_hitting_instead_3, self_msg, attacked);
                }
                else if (!has_bottle)
                {
                    if (hitting_implement != null)
                    {
                        msg = I18n.T(Tx.which_isnt_a_glass_bottle, msg);
                        self_msg = I18n.T(Tx.which_isnt_a_glass_bottle, self_msg);
                    }
                    else
                    {
                        msg = I18n.T(Tx.thats_not_how_youre_supposed_to_do, msg);
                        self_msg = I18n.T(Tx.arent_you_supposed_to_use_a_glass, self_msg);
                    }
                }
                else if (bottle_empty)
                {
                    msg = I18n.T(Tx.but_theres_no_christening_fluid_in, msg, bottle);
                    self_msg = I18n.T(Tx.but_theres_no_christening_fluid_in, self_msg, bottle);
                }
                else if (!has_blueprints)
                {
                    msg = I18n.T(Tx.but_no_right_to_do_so, msg, user.p_have());
                    self_msg = I18n.T(Tx.but_have_no_right_to_do_so, self_msg);
                }
                await user.do_attack_animation(attacked, used_item: hitting_implement);
                if (hitting_implement != null && bottle == null)
                {
                    if (Dm.truthy(hitting_implement.force))
                        playsound(hitting_implement, Dm.resource("sound/items/weapons/smash.ogg"), hitting_implement.get_clamped_volume(), TRUE, Dm.truthy(hitting_implement.stealthy_audio) ? SILENCED_SOUND_EXTRARANGE : -1, falloff_distance: 0);
                    else
                        playsound(hitting_implement, Dm.resource("sound/items/weapons/tap.ogg"), hitting_implement.get_clamped_volume(), TRUE, -1);
                }
                else if (bottle != null)
                    await bottle.smash(attacked, user);
                else
                    playsound(user, Dm.resource("sound/effects/bang.ogg"), 50, TRUE);
            }
            user.visible_message(span_warning(msg), span_warning(self_msg));
        }
        else
        {
            user.visible_message(
                span_notice(I18n.T(Tx.text,
                    I18n.T(Tx.christens_the_shuttle_as_with, user, new_name, hitting_implement.get_examine_name()),
                    Dm.num(((datum_reagents)bottle.reagents).total_volume) < 30 ? "" : I18n.T(Tx.though_the_dearth_of_christening_fluid_m))),
                span_notice(I18n.T(Tx.you_christen_the_shuttle_as_with, new_name, hitting_implement.get_examine_name())));
            await user.do_attack_animation(attacked, used_item: bottle);
            await bottle.smash(attacked, user);
            shuttle.name = Dm.str(new_name);
            rename_area(shuttle.default_area, new_name);
        }
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:294
    public virtual async DmTask start_visualizing(mob user = null)
    {
        visualize_frame_turfs = TRUE;
        RegisterSignal(user, SIGNAL_ADDTRAIT(TRAIT_USER_SCOPED), nameof(stop_visualizing));
        await prox_monitor.set_user(user);
        prox_monitor.recalculate_field();
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:300
    [SignalHandler]
    public virtual void stop_visualizing(mob user = null)
    {
        visualize_frame_turfs = FALSE;
        UnregisterSignal(user, SIGNAL_ADDTRAIT(TRAIT_USER_SCOPED));
        // the monitor is already gone when the item is destroyed in a hand (tg's runtime error there skips this line)
        if (prox_monitor != null)
            Waiting.NoSleep(prox_monitor.set_user(null));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:306
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "ShuttleBlueprints", name);
            await ui.open();
            RegisterSignal(user, COMSIG_ENTER_AREA, nameof(on_user_enter_area));
        }
        return null;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:312
    public override void ui_close(mob user = null)
    {
        base.ui_close(user);
        UnregisterSignal(user, COMSIG_ENTER_AREA);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:317
    public virtual async DmTask on_user_enter_area(mob source = null, area new_area = null)
    {
        obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
        if (shuttle != null && shuttle.default_area == new_area)
            await update_static_data(source);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:322
    public override object ui_state(mob user = null)
    {
        return GLOB.hands_state;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:325
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = Dm.list();
        obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
        if ((get_area(user) as area) == shuttle?.default_area && length(shuttle?.shuttle_areas) > 1)
        {
            DmList neighboring_areas = Dm.list();
            object room_turfs = await detect_room(get_turf(user) as turf, max_size: Dm.num(config.Get(typeof(datum_config_entry_number_max_shuttle_size))), extra_check: Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.custom_shuttle_room_check), shuttle, neighboring_areas)); // CONFIG_GET(number/max_shuttle_size)
            if (Dm.truthy(room_turfs))
            {
                data["apcInMergeRegion"] = shuttle.default_area.apc != null && Dm.truthy(((DmList)room_turfs)[get_turf(shuttle.default_area.apc)]) ? TRUE : FALSE;
                DmList area_refs = Dm.list();
                foreach (area neighboring_area in Dm.each<area>(neighboring_areas))
                    area_refs[REF(neighboring_area)] = neighboring_area.name;
                data["neighboringAreas"] = area_refs;
            }
        }
        return data;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:340
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        turf current_turf = get_turf(user) as turf;
        obj_docking_port_mobile_custom linked_shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
        bool linked_to_shuttle = linked_shuttle != null;
        bool on_shuttle_frame = HAS_TRAIT(current_turf, TRAIT_SHUTTLE_CONSTRUCTION_TURF);
        datum_shuttle_frame frame = GLOB.shuttle_frames_by_turf[current_turf] as datum_shuttle_frame;
        data["linkedShuttle"] = linked_to_shuttle ? shuttle_ref.reference : FALSE;
        data["visualizing"] = visualize_frame_turfs;
        data["onShuttleFrame"] = on_shuttle_frame ? TRUE : FALSE;
        if (on_shuttle_frame)
            data["maxShuttleSize"] = config.Get(typeof(datum_config_entry_number_max_shuttle_size)); // CONFIG_GET(number/max_shuttle_size)
        if (!linked_to_shuttle)
        {
            obj_docking_port_mobile_custom loc_shuttle = SSshuttle.get_containing_shuttle(current_turf) as obj_docking_port_mobile_custom;
            data["tooManyShuttles"] = length(SSshuttle.custom_shuttles) >= Dm.num(config.Get(typeof(datum_config_entry_number_max_shuttle_count))) ? TRUE : FALSE; // CONFIG_GET(number/max_shuttle_count)
            bool on_custom_shuttle = loc_shuttle != null;
            data["onCustomShuttle"] = on_custom_shuttle ? TRUE : FALSE;
            if (on_custom_shuttle)
                data["masterExists"] = Dm.truthy(loc_shuttle.master_blueprint?.resolve()) ? TRUE : FALSE;
            else if (on_shuttle_frame)
            {
                data["size"] = length(frame.turfs) - length(frame.shuttle_covered_turfs);
                data["problems"] = shuttle_build_check(current_turf);
            }
        }
        else
        {
            obj_item_shuttle_blueprints master = linked_shuttle.master_blueprint?.resolve() as obj_item_shuttle_blueprints;
            data["masterExists"] = master != null ? TRUE : FALSE;
            data["isMaster"] = master == this ? TRUE : FALSE;
            area current_area = get_area(current_turf) as area;
            area default_area = linked_shuttle.default_area;
            data["onShuttle"] = linked_shuttle.shuttle_areas[current_area];
            data["inDefaultArea"] = default_area == current_area ? TRUE : FALSE;
            data["currentArea"] = Dm.list(Dm.kv("name", current_area.name), Dm.kv("ref", REF(current_area)));
            data["defaultApc"] = default_area.apc != null ? TRUE : FALSE;
            DmList apcs = Dm.list();
            foreach (area area in Dm.each<area>(Dm.sub(linked_shuttle.shuttle_areas, default_area)))
                apcs[REF(area)] = area.apc != null ? TRUE : FALSE;
            data["apcs"] = apcs;
            data["idle"] = Dm.eq(linked_shuttle.mode, SHUTTLE_IDLE) ? TRUE : FALSE;
            if (on_shuttle_frame)
            {
                data["size"] = length(frame.turfs) - length(frame.shuttle_covered_turfs) + linked_shuttle.turf_count;
                data["problems"] = shuttle_expand_check(current_turf, linked_shuttle);
            }
        }
        return data;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:381
    public virtual void link_to_shuttle(obj_docking_port_mobile_custom shuttle = null, float? is_master = null)
    {
        is_master ??= FALSE;
        shuttle_ref = WEAKREF(shuttle) as datum_weakref;
        if (Dm.truthy(is_master))
            shuttle.master_blueprint = WEAKREF(this) as datum_weakref;
        RegisterSignal(shuttle, COMSIG_QDELETING, nameof(on_shuttle_deleted));
        update_appearance();
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:388
    [SignalHandler]
    public virtual void on_shuttle_deleted()
    {
        unlink(TRUE);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:392
    public virtual void unlink(float? removing = null)
    {
        removing ??= FALSE;
        obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
        if (!QDELETED(shuttle))
            UnregisterSignal(shuttle, COMSIG_QDELETING);
        shuttle_ref = null;
        update_appearance();
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:399
    public override object update_name(float? updates = null)
    {
        object dot = base.update_name(updates);
        obj_docking_port_mobile shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile;
        if (shuttle != null)
            name = Dm.str(get_linked_name(shuttle));
        else
            name = Dm.initial(this, (obj_item_shuttle_blueprints x) => x.name);
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:407
    public virtual object get_linked_name(obj_docking_port_mobile shuttle = null)
    {
        return Dm.text("\\improper [] blueprints", shuttle.name);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:410
    public override object update_desc(float? updates = null)
    {
        object dot = base.update_desc(updates);
        desc = Dm.truthy(shuttle_ref?.resolve()) ? linked_desc : base_desc;
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:414
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        icon_state = Dm.text("[][]", base_icon_state, Dm.truthy(shuttle_ref) ? 1 : 0);
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:418
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        object dot = await base.vv_edit_var(var_name, var_value);
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.eq(var_name, nameof(desc)))
        {
            if (Dm.truthy(shuttle_ref?.resolve()))
                linked_desc = Dm.str(var_value);
            else
                base_desc = Dm.str(var_value);
            update_desc();
        }
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:428
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, get_shuttle_tip());
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:432
    public virtual object get_shuttle_tip()
    {
        DmList dot = Dm.list();
        if (shuttle_ref == null)
        {
            Dm.append(ref dot, span_notice(I18n.T(Tx.it_can_be_used_to_construct_a)));
            return dot;
        }
        obj_docking_port_mobile_custom shuttle = shuttle_ref.resolve() as obj_docking_port_mobile_custom;
        if (shuttle == null)
            Dm.append(ref dot, span_notice(I18n.T(Tx.it_has_the_plans_for_a_shuttle)));
        else
        {
            Dm.append(ref dot, span_notice(I18n.T(Tx.it_has_the_plans_for_on_it, shuttle, shuttle.p_them(), shuttle.p_their())));
            if (Dm.eq(shuttle.master_blueprint.resolve(), this))
                Dm.append(ref dot, span_notice(I18n.T(Tx.this_is_the_master_blueprint_for_you, shuttle)));
        }
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:446
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        object dot = await base.interact_with_atom(interacting_with, user, modifiers);
        obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
        if (shuttle == null)
            return dot;
        if (!Dm.eq(shuttle.master_blueprint?.resolve(), this))
            return dot;
        if (interacting_with is obj_item_shuttle_blueprints other_blueprints)
        {
            obj_docking_port_mobile other_shuttle = other_blueprints.shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
            if (other_shuttle != null)
                return dot;
            balloon_alert(user, I18n.T(Tx.copying_blueprints));
            if (!Dm.truthy(await do_after(user, 5 * SECONDS, other_blueprints)))
            {
                balloon_alert(user, I18n.T(Tx.interrupted));
                return ITEM_INTERACT_FAILURE;
            }
            other_blueprints.link_to_shuttle(shuttle);
            balloon_alert(user, I18n.T(Tx.copied));
            return ITEM_INTERACT_SUCCESS;
        }
        if (interacting_with is mob_living_silicon_robot borg)
        {
            obj_item_shuttle_blueprints_borg other_blueprints__1 = Dm.locate<obj_item_shuttle_blueprints_borg>(borg.model.modules);
            other_blueprints__1 ??= Dm.locate<obj_item_shuttle_blueprints_borg>(borg.held_items);
            if (other_blueprints__1 == null)
                return dot;
            if (Dm.truthy(other_blueprints__1.shuttles.Find(shuttle_ref)))
                balloon_alert(user, I18n.T(Tx.already_has_these_blueprints));
            balloon_alert(user, I18n.T(Tx.copying_blueprints));
            if (!Dm.truthy(await do_after(user, 5 * SECONDS, borg)))
            {
                balloon_alert(user, I18n.T(Tx.interrupted_2));
                return ITEM_INTERACT_FAILURE;
            }
            if (QDELETED(other_blueprints__1))
                return ITEM_INTERACT_FAILURE;
            Dm.combine(other_blueprints__1.shuttles, shuttle_ref);
            balloon_alert(user, I18n.T(Tx.copied));
            return ITEM_INTERACT_SUCCESS;
        }
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:483
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        switch (action)
        {
            case "toggleVisualization":
                if (Dm.truthy(visualize_frame_turfs))
                    stop_visualizing(usr);
                else
                    await start_visualizing(usr);
                return TRUE;
            case "tryBuildShuttle":
            {
                object shuttle_dir = @params["dir"];
                if (!Dm.@in(shuttle_dir, GLOB.cardinals))
                    return TRUE;
                DmList shuttle_turfs = Dm.list();
                DmList shuttle_areas = Dm.list();
                turf shuttle_origin = get_turf(usr) as turf;
                object check_status = shuttle_build_check(shuttle_origin, shuttle_turfs, shuttle_areas);
                if (Dm.truthy(Dm.bitand(check_status, ORIGIN_NOT_ON_SHUTTLE)))
                {
                    balloon_alert(usr, I18n.T(Tx.not_on_shuttle_frame));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, TOO_MANY_SHUTTLES)))
                {
                    balloon_alert(usr, I18n.T(Tx.too_many_shuttles_exist));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, ABOVE_MAX_SHUTTLE_SIZE)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_too_big));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, CUSTOM_AREA_NOT_COMPLETELY_CONTAINED)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_must_completely_enclose_custom_are));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, INTERSECTS_NON_WHITELISTED_AREA)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_overlaps_disallowed_areas));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, CONTAINS_APC_OF_NON_CUSTOM_AREA)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_contains_apc_of_non_custom_area));
                    return TRUE;
                }
                obj_docking_port_mobile_custom shuttle = await create_shuttle(
                    usr,
                    shuttle_origin,
                    shuttle_turfs,
                    shuttle_areas,
                    shuttle_dir,
                    name: I18n.T(Tx.unnamed_shuttle),
                    id: Dm.text("custom_[]", length(SSshuttle.custom_shuttles) + 1)) as obj_docking_port_mobile_custom;
                link_to_shuttle(shuttle, TRUE);
                return TRUE;
            }
            case "tryLinkShuttle":
            {
                if (Dm.truthy(shuttle_ref?.resolve()))
                {
                    balloon_alert(usr, I18n.T(Tx.already_linked));
                    return TRUE;
                }
                object containing_shuttle = SSshuttle.get_containing_shuttle(usr);
                if (containing_shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_on_shuttle));
                    return TRUE;
                }
                if (!(containing_shuttle is obj_docking_port_mobile_custom))
                {
                    balloon_alert(usr, I18n.T(Tx.incompatible_shuttle_type));
                    return TRUE;
                }
                obj_docking_port_mobile_custom shuttle = (obj_docking_port_mobile_custom)containing_shuttle;
                obj_item_shuttle_blueprints master = shuttle.master_blueprint?.resolve() as obj_item_shuttle_blueprints;
                if (master != null && master != this)
                {
                    balloon_alert(usr, I18n.T(Tx.master_blueprint_already_exists));
                    return TRUE;
                }
                link_to_shuttle(shuttle, TRUE);
                return TRUE;
            }
            case "promoteToMaster":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                obj_item_shuttle_blueprints master = shuttle.master_blueprint?.resolve() as obj_item_shuttle_blueprints;
                if (master != null)
                {
                    balloon_alert(usr, I18n.T(Tx.master_blueprint_already_exists));
                    return TRUE;
                }
                shuttle.master_blueprint = WEAKREF(this) as datum_weakref;
                return TRUE;
            }
            case "createNewArea":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                object area_name = @params["name"];
                if (!Dm.truthy(area_name))
                {
                    balloon_alert(usr, I18n.T(Tx.no_name_given));
                    return TRUE;
                }
                area current_area = get_area(usr) as area;
                area default_area = shuttle.default_area;
                if (current_area != default_area)
                {
                    balloon_alert(usr, I18n.T(Tx.must_be_in_default_area));
                    return TRUE;
                }
                DmList turfs = await detect_room(get_turf(usr) as turf, max_size: Dm.num(config.Get(typeof(datum_config_entry_number_max_shuttle_size))), extra_check: Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.custom_shuttle_room_check), shuttle, null)) as DmList; // CONFIG_GET(number/max_shuttle_size)
                if (!Dm.truthy(length(turfs)))
                {
                    balloon_alert(usr, I18n.T(Tx.invalid_room));
                    return TRUE;
                }
                area_shuttle_custom new_area = Dm.@new<area_shuttle_custom>();
                new_area.name = Dm.str(area_name);
                shuttle.shuttle_areas[new_area] = TRUE;
                set_turfs_to_area(turfs, new_area);
                new_area.reg_in_areas_in_z();
                new_area.create_area_lighting_objects();
                foreach (obj_machinery_door_firedoor firelock in Dm.each<obj_machinery_door_firedoor>(default_area.firedoors))
                    firelock.CalculateAffectingAreas();
                new_area.power_change();
                return TRUE;
            }
            case "releaseArea":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                area current_area = get_area(usr) as area;
                if (!Dm.truthy(shuttle.shuttle_areas[current_area]))
                {
                    balloon_alert(usr, I18n.T(Tx.not_on_shuttle));
                    return TRUE;
                }
                area default_area = shuttle.default_area;
                if (current_area == default_area)
                {
                    balloon_alert(usr, I18n.T(Tx.cant_release_default_area));
                    return TRUE;
                }
                obj_machinery_power_apc current_area_apc = current_area.apc;
                obj_machinery_power_apc default_area_apc = default_area.apc;
                if (current_area_apc != null && default_area_apc != null)
                {
                    balloon_alert(usr, I18n.T(Tx.remove_the_apc_first));
                    return TRUE;
                }
                DmList turfs = current_area.get_turfs_by_zlevel(shuttle.z) as DmList;
                set_turfs_to_area(turfs, default_area);
                foreach (obj_machinery_door_firedoor firelock in Dm.each<obj_machinery_door_firedoor>(default_area.firedoors))
                    firelock.CalculateAffectingAreas();
                Dm.remove(shuttle.shuttle_areas, current_area);
                qdel(current_area);
                return TRUE;
            }
            case "mergeIntoArea":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                area current_area = get_area(usr) as area;
                area default_area = shuttle.default_area;
                if (current_area != default_area)
                {
                    balloon_alert(usr, I18n.T(Tx.must_be_in_default_area));
                    return TRUE;
                }
                area merge_area = Dm.locate_ref(@params["area"]) as area;
                if (merge_area == null)
                    return TRUE;
                if (!Dm.truthy(shuttle.shuttle_areas[merge_area]))
                    return TRUE;
                if (merge_area == default_area)
                    return TRUE;
                DmList actual_adjacent_areas = Dm.list();
                DmList turfs = await detect_room(get_turf(usr) as turf, max_size: Dm.num(config.Get(typeof(datum_config_entry_number_max_shuttle_size))), extra_check: Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.custom_shuttle_room_check), shuttle, actual_adjacent_areas)) as DmList; // CONFIG_GET(number/max_shuttle_size)
                if (!Dm.truthy(length(turfs)))
                {
                    balloon_alert(usr, I18n.T(Tx.invalid_room));
                    return TRUE;
                }
                if (!Dm.truthy(actual_adjacent_areas[merge_area]))
                {
                    balloon_alert(usr, I18n.T(Tx.selected_area_not_connected_to_room));
                    return TRUE;
                }
                if (merge_area.apc != null && default_area.apc != null && Dm.truthy(turfs[get_turf(default_area.apc)]))
                {
                    balloon_alert(usr, I18n.T(Tx.remove_the_apc_first));
                    return TRUE;
                }
                set_turfs_to_area(turfs, merge_area);
                foreach (obj_machinery_door_firedoor firelock in Dm.each<obj_machinery_door_firedoor>(Dm.add(merge_area.firedoors, default_area.firedoors)))
                    firelock.CalculateAffectingAreas();
                return TRUE;
            }
            case "renameArea":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                area current_area = get_area(usr) as area;
                if (!Dm.truthy(shuttle.shuttle_areas[current_area]))
                {
                    balloon_alert(usr, I18n.T(Tx.not_on_shuttle));
                    return TRUE;
                }
                area default_area = shuttle.default_area;
                if (current_area == default_area)
                {
                    balloon_alert(usr, I18n.T(Tx.cant_rename_default_area));
                    return TRUE;
                }
                object new_name = @params["name"];
                if (!Dm.truthy(new_name))
                {
                    balloon_alert(usr, I18n.T(Tx.no_name_given));
                    return TRUE;
                }
                rename_area(current_area, new_name);
                return TRUE;
            }
            case "expandWithFrame":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                DmList turfs = Dm.list();
                DmList areas = Dm.list();
                turf origin = get_turf(usr) as turf;
                object check_status = shuttle_expand_check(origin, shuttle, turfs, areas);
                if (Dm.truthy(Dm.bitand(check_status, ORIGIN_NOT_ON_SHUTTLE)))
                {
                    balloon_alert(usr, I18n.T(Tx.not_on_shuttle_frame));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, FRAME_NOT_ADJACENT_TO_LINKED_SHUTTLE)))
                {
                    balloon_alert(usr, I18n.T(Tx.not_connected_to_linked_shuttle));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, ABOVE_MAX_SHUTTLE_SIZE)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_too_big));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, CUSTOM_AREA_NOT_COMPLETELY_CONTAINED)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_must_completely_enclose_custom_are));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, INTERSECTS_NON_WHITELISTED_AREA)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_overlaps_disallowed_areas));
                    return TRUE;
                }
                if (Dm.truthy(Dm.bitand(check_status, CONTAINS_APC_OF_NON_CUSTOM_AREA)))
                {
                    balloon_alert(usr, I18n.T(Tx.frame_includes_apc_of_non_custom_area));
                    return TRUE;
                }
                await expand_shuttle(usr, shuttle, turfs, areas);
                return TRUE;
            }
            case "cleanupEmptyTurfs":
            {
                obj_docking_port_mobile_custom shuttle = shuttle_ref?.resolve() as obj_docking_port_mobile_custom;
                if (shuttle == null)
                {
                    balloon_alert(usr, I18n.T(Tx.not_linked));
                    return TRUE;
                }
                obj_item_shuttle_blueprints master = shuttle.master_blueprint?.resolve() as obj_item_shuttle_blueprints;
                if (master != null && master != this)
                    balloon_alert(usr, I18n.T(Tx.not_master_blueprints));
                await clear_empty_shuttle_turfs(shuttle);
                break;
            }
        }
        return dot;
    }
}

// tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:695
public partial class obj_item_shuttle_blueprints_crude : obj_item_shuttle_blueprints
{
}

// tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:711
public partial class obj_item_shuttle_blueprints_borg : obj_item_shuttle_blueprints
{
    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:723
    public override object get_shuttle_tip()
    {
        DmList dot = Dm.list();
        if (shuttle_ref == null)
        {
            if (!Dm.truthy(length(shuttles)))
                Dm.append(ref dot, span_notice(I18n.T(Tx.it_does_not_have_any_shuttle_plans)));
            else
                Dm.append(ref dot, span_notice(I18n.T(Tx.it_does_not_currently_have_a_shuttle)));
            Dm.append(ref dot, span_notice(I18n.T(Tx.in_this_mode_it_can_be_used)));
            return dot;
        }
        obj_docking_port_mobile_custom shuttle = shuttle_ref.resolve() as obj_docking_port_mobile_custom;
        if (shuttle == null)
            Dm.append(ref dot, span_notice(I18n.T(Tx.the_currently_loaded_plans_are_for_a)));
        else
        {
            Dm.append(ref dot, span_notice(I18n.T(Tx.it_has_the_plans_for_currently_loaded, shuttle, shuttle.p_them(), shuttle.p_their())));
            if (Dm.eq(shuttle.master_blueprint.resolve(), this))
                Dm.append(ref dot, span_notice(I18n.T(Tx.this_is_the_master_blueprint_for_you_2, shuttle)));
        }
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:739
    public override void unlink(float? removing = null)
    {
        if (Dm.truthy(removing))
            Dm.remove(shuttles, shuttle_ref);
        base.unlink(removing);
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:744
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = await base.ui_data(user) as DmList;
        DmList shuttle_data = Dm.list();
        DmList shuttle_name_count = Dm.list();
        foreach (datum_weakref shuttle_weakref in Dm.each<datum_weakref>(shuttles))
        {
            obj_docking_port_mobile shuttle = shuttle_weakref.resolve() as obj_docking_port_mobile;
            if (shuttle == null)
                continue;
            string shuttle_name = shuttle.name;
            if (!Dm.truthy(shuttle_name_count[shuttle_name]))
                shuttle_name_count[shuttle_name] = 0;
            object @ref = shuttle_weakref.reference;
            shuttle_data[@ref] = shuttle_name;
            float name_count = Dm.num(shuttle_name_count[shuttle_name]);
            shuttle_name_count[shuttle_name] = name_count + 1;
            if (name_count > 1)
                shuttle_data[@ref] = Dm.text("[] ([])", shuttle_data[@ref], shuttle_name_count[shuttle_name]);
        }
        if (Dm.truthy(length(shuttle_data)))
            data["shuttles"] = shuttle_data;
        return data;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:762
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        switch (action)
        {
            case "switchShuttle":
            {
                object @ref = @params["ref"];
                obj_docking_port_mobile shuttle = Dm.locate_ref(@ref) as obj_docking_port_mobile;
                if (shuttle == null)
                    return TRUE;
                if (Dm.truthy(shuttles.Find(WEAKREF(shuttle))))
                    link_to_shuttle(shuttle as obj_docking_port_mobile_custom);
                return TRUE;
            }
            case "unsetShuttle":
                unlink();
                return TRUE;
        }
        return dot;
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:776
    public override void link_to_shuttle(obj_docking_port_mobile_custom shuttle = null, float? is_master = null)
    {
        base.link_to_shuttle(shuttle, is_master);
        Dm.combine(shuttles, WEAKREF(shuttle));
    }

    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:780
    public override object get_linked_name(obj_docking_port_mobile shuttle = null)
    {
        // DEVIATION(DV938): tg assigns the name here and returns nothing, which update_name then stores as the name; the
        // assigned text is returned instead
        name = I18n.Kept(Tx.shuttle_blueprint_database, shuttle.name);
        return name;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/shuttle/mobile_port/variants/custom/blueprints.dm:162  var/static/list/connections = list(COMSIG_ITEM_PRE_ATTACK = PROC_REF(christen_check))
    internal DmList obj_item_shuttle_blueprints__connections = Dm.list(Dm.kv(COMSIG_ITEM_PRE_ATTACK, "christen_check"));
}
