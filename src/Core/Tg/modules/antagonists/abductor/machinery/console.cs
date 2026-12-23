// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/machinery/console.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_machinery_console;

namespace Anomaly.Core.Tg;

// The abductor ship's command console: it links the team's pad, experiment machine and observation camera, holds the
// scanned disguises, and sells gear for the credits the experiments earn.

public static partial class GlobalProcs
{
    // tg: code/modules/antagonists/abductor/machinery/console.dm:1
    public static obj_machinery_abductor_console get_abductor_console(object team_number = null)
    {
        foreach (obj_machinery_abductor_console C in Dm.each_cast<obj_machinery_abductor_console>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_console))))
        {
            if (Dm.eq(C.team_number, team_number))
                return C;
        }
        return null;
    }
}

// tg: code/modules/antagonists/abductor/machinery/console.dm:16
public partial class obj_machinery_abductor_console : obj_machinery_abductor
{
    // tg: code/modules/antagonists/abductor/machinery/console.dm:34
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        possible_gear = get_abductor_gear();
        return dot;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:38
    public override object Destroy(float? force = null)
    {
        if (gizmo != null)
        {
            gizmo.console = null;
            gizmo = null;
        }
        if (experiment != null)
        {
            experiment.console = null;
            experiment = null;
        }
        if (pad != null)
        {
            pad.console = null;
            pad = null;
        }
        if (camera != null)
        {
            camera.console = null;
            camera = null;
        }
        return base.Destroy(force);
    }

    /// get_abductor_gear: Returns a list of a filtered abductor gear sorted by categories
    // tg: code/modules/antagonists/abductor/machinery/console.dm:57
    public virtual DmList get_abductor_gear()
    {
        DmList filtered_modules = Dm.list();
        foreach (Type path in Dm.each_cast<Type>(GLOB.abductor_gear))
        {
            var AG = Dm.@new(path) as datum_abductor_gear;
            if (!Dm.truthy(filtered_modules[AG.category]))
                filtered_modules[AG.category] = Dm.list();
            ((DmList)filtered_modules[AG.category])[AG] = AG;
        }
        return filtered_modules;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:67
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        if (!HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_TRAINING))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_start_mashing_alien_buttons_at_rando)));
            if (Dm.truthy(await do_after(user, 100, target: this)))
                await TeleporterSend();
        }
        return dot;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:76
    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        if (!HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_KNOWLEDGE) && !isobserver(user))
            return UI_CLOSE;
        return await base.ui_status(user, state);
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:81
    public override object ui_state(mob user = null)
    {
        return GLOB.physical_state;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:84
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "AbductorConsole", name);
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:90
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = Dm.list();
        data["categories"] = Dm.list();
        foreach (object category in Dm.each_cast<object>(possible_gear))
        {
            DmList cat = Dm.list();
            cat["name"] = category;
            // tg starts unselected categories at null, but DM's `null += list(...)` makes a list, so every category gets its items
            cat["items"] = Dm.list();
            foreach (object gear in Dm.each_cast<object>(possible_gear[category]))
            {
                var AG = ((DmList)possible_gear[category])[gear] as datum_abductor_gear;

                if (Dm.length(AG.build_path) == 0)
                    continue;

                Type gear_path = ((DmList)AG.build_path)[1] as Type;

                DmList items = cat["items"] as DmList;
                UNTYPED_LIST_ADD(ref items, Dm.list(
                    Dm.kv("name", AG.name),
                    Dm.kv("cost", AG.cost),
                    Dm.kv("desc", AG.description),
                    Dm.kv("icon", Dm.initial(gear_path, "icon")),
                    Dm.kv("icon_state", Dm.initial(gear_path, "icon_state"))));
            }
            DmList categories = data["categories"] as DmList;
            UNTYPED_LIST_ADD(ref categories, cat);
        }
        return data;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:112
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["compactMode"] = compact_mode;
        data["experiment"] = experiment != null ? TRUE : FALSE;
        if (experiment != null)
        {
            data["points"] = experiment.points;
            data["credits"] = experiment.credits;
        }
        data["pad"] = pad != null ? TRUE : FALSE;
        if (pad != null)
            data["gizmo"] = gizmo != null && Dm.truthy(gizmo.marked_target_weakref?.resolve()) ? TRUE : FALSE;
        data["vest"] = vest != null ? TRUE : FALSE;
        if (vest != null)
        {
            data["vest_mode"] = vest.mode;
            data["vest_lock"] = HAS_TRAIT_FROM(vest, TRAIT_NODROP, ABDUCTOR_VEST_TRAIT) ? TRUE : FALSE;
        }
        return data;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:127
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        switch (action as string)
        {
            case "buy":
                object item_name = @params["name"];
                DmList buyable_items = Dm.list();
                foreach (object category in Dm.each_cast<object>(possible_gear))
                    Dm.append(ref buyable_items, possible_gear[category]);
                foreach (object key in Dm.each_cast<object>(buyable_items))
                {
                    var AG = buyable_items[key] as datum_abductor_gear;
                    if (Dm.eq(AG.name, item_name))
                    {
                        await Dispense(AG.build_path, AG.cost);
                        return TRUE;
                    }
                }
                break;
            case "teleporter_send":
                await TeleporterSend();
                return TRUE;
            case "teleporter_retrieve":
                await TeleporterRetrieve();
                return TRUE;
            case "flip_vest":
                FlipVest();
                return TRUE;
            case "toggle_vest":
                if (vest == null)
                    return null;
                vest.toggle_nodrop();
                return TRUE;
            case "select_disguise":
                await SelectDisguise();
                return TRUE;
            case "select":
                selected_cat = @params["category"];
                return TRUE;
            case "compact_toggle":
                compact_mode = Dm.not(compact_mode);
                return TRUE;
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:171
    public virtual async DmTask TeleporterRetrieve()
    {
        var marked = gizmo.marked_target_weakref?.resolve() as mob_living;
        if (pad != null && marked != null)
            await pad.Retrieve(marked);
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:176
    public virtual async DmTask TeleporterSend()
    {
        if (pad != null)
            await pad.Send();
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:180
    public virtual void FlipVest()
    {
        if (vest != null)
            vest.flip_mode();
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:184
    public virtual async DmTask SelectDisguise(float? remote = null)
    {
        remote ??= FALSE;
        DmList disguises2 = Dm.list();
        foreach (object name in Dm.each_cast<object>(disguises))
        {
            var snap = disguises[name] as datum_icon_snapshot;
            var dummy = image(snap.icon, this, snap.icon_state) as image;
            dummy.overlays = snap.overlays;
            disguises2[name] = dummy;
        }

        object entry_name;
        if (Dm.truthy(remote))
            entry_name = await show_radial_menu(usr as mob, camera.eyeobj, disguises2, tooltips: TRUE);
        else
            entry_name = await show_radial_menu(usr as mob, this, disguises2, require_near: TRUE, tooltips: TRUE);

        var chosen = disguises[entry_name] as datum_icon_snapshot;
        if (chosen != null && vest != null && (Dm.truthy(remote) || Dm.truthy(in_range(usr, this))))
            vest.SetDisguise(chosen);
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:204
    public virtual void SetDroppoint(object location = null, object user = null)
    {
        if (location is not turf_open)
        {
            to_chat(user, span_warning(I18n.T(Tx.that_place_is_not_safe_for_the)));
            return;
        }

        if (pad != null)
        {
            pad.teleport_target = location as turf;
            to_chat(user, span_notice(I18n.T(Tx.location_marked_as_test_subject_release)));
        }
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:213
    public override async DmTask post_machine_initialize()
    {
        await base.post_machine_initialize();
        if (!Dm.truthy(team_number))
            return;

        foreach (obj_machinery_abductor_pad p in Dm.each_cast<obj_machinery_abductor_pad>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_pad))))
        {
            if (Dm.eq(p.team_number, team_number))
            {
                pad = p;
                pad.console = this;
                break;
            }
        }

        foreach (obj_machinery_abductor_experiment e in Dm.each_cast<obj_machinery_abductor_experiment>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_experiment))))
        {
            if (Dm.eq(e.team_number, team_number))
            {
                experiment = e;
                e.console = this;
            }
        }

        foreach (obj_machinery_computer_camera_advanced_abductor c in Dm.each_cast<obj_machinery_computer_camera_advanced_abductor>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_computer_camera_advanced_abductor))))
        {
            if (Dm.eq(c.team_number, team_number))
            {
                camera = c;
                c.console = this;
            }
        }
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:233
    public virtual async DmTask AddSnapshot(mob_living_carbon_human target = null)
    {
        if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_MIND, charge_cost: 0)))
        {
            await say(I18n.T(Tx.unable_to_get_a_proper_scan_of, target));
            return;
        }
        var entry = Dm.@new<datum_icon_snapshot>();
        entry.name = target.name;
        entry.icon = target.icon;
        entry.icon_state = target.icon_state;
        entry.overlays = target.get_overlays_copy(Dm.list(HANDS_LAYER)) as DmList; //ugh
        //Update old disguise instead of adding new one
        disguises[entry.name] = entry;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:247
    public virtual bool AddGizmo(obj_item_abductor_gizmo G = null)
    {
        if (G == gizmo && G.console == this)
            return false;

        if (G.console != null)
            G.console.gizmo = null;

        gizmo = G;
        G.console = this;
        return true;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:259
    public virtual bool AddVest(obj_item_clothing_suit_armor_abductor_vest V = null)
    {
        if (vest == V)
            return false;

        foreach (obj_machinery_abductor_console C in Dm.each_cast<obj_machinery_abductor_console>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_console))))
        {
            if (C.vest == V)
            {
                C.vest = null;
                break;
            }
        }

        vest = V;
        return true;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:272
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is obj_item_abductor_gizmo gizmo_tool && AddGizmo(gizmo_tool))
        {
            to_chat(user, span_notice(I18n.T(Tx.you_link_the_tool_to_the_console)));
            return ITEM_INTERACT_SUCCESS;
        }

        if (tool is obj_item_clothing_suit_armor_abductor_vest vest_tool && AddVest(vest_tool))
        {
            to_chat(user, span_notice(I18n.T(Tx.you_link_the_vest_to_the_console)));
            return ITEM_INTERACT_SUCCESS;
        }

        return NONE;
    }

    // tg: code/modules/antagonists/abductor/machinery/console.dm:282
    public virtual async DmTask Dispense(object items_list = null, float? cost = null)
    {
        cost ??= 1;
        if (experiment != null && experiment.credits >= cost)
        {
            experiment.credits -= cost;
            await say(I18n.T(Tx.incoming_supply));
            object drop_location = loc;
            if (pad != null)
            {
                flick("alien-pad", pad);
                drop_location = pad.loc;
            }
            var items = (DmList)items_list;
            foreach (object each_item in Dm.each_cast<object>(items))
            {
                for (int i = 1; i <= Dm.num(items[each_item]); i++)
                    await Dm.new_async((Type)each_item, drop_location);
            }
        }
        else
            await say(I18n.T(Tx.insufficent_data));
    }
}
