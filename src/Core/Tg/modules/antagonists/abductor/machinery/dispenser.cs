// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/machinery/dispenser.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The gland dispenser of the abductor ship: a tank of replacement organs, a few of each gland kind in a random colour.

// tg: code/modules/antagonists/abductor/machinery/dispenser.dm:1
public partial class obj_machinery_abductor_gland_dispenser : obj_machinery_abductor
{
    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:11
    public virtual object random_color()
    {
        //TODO : replace with presets or spectrum
        return rgb(rand(0, 255), rand(0, 255), rand(0, 255));
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:15
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        gland_types = subtypesof(typeof(obj_item_organ_heart_gland));
        gland_types = shuffle(gland_types) as DmList;
        gland_colors = Dm.list_n(gland_types.len);
        amounts = Dm.list_n(gland_types.len);
        for (float i = 1, i__end = gland_types.len; i <= i__end; i++)
        {
            gland_colors[i] = random_color();
            amounts[i] = rand(1, 5);
        }
        return dot;
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:25
    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        if (!HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_KNOWLEDGE) && !isobserver(user))
            return UI_CLOSE;
        return await base.ui_status(user, state);
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:30
    public override object ui_state(mob user = null)
    {
        return GLOB.physical_state;
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:33
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "GlandDispenser", name);
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:39
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["glands"] = Dm.list();
        for (float gland_number = 1, gland_number__end = gland_colors.len; gland_number <= gland_number__end; gland_number++)
        {
            DmList gland_information = Dm.list(
                Dm.kv("color", gland_colors[gland_number]),
                Dm.kv("amount", amounts[gland_number]),
                Dm.kv("id", gland_number));
            Dm.append(data["glands"] as DmList, Dm.list(gland_information));
        }
        await DmTask.CompletedTask;
        return data;
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:50
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        switch (action as string)
        {
            case "dispense":
                float gland_id = text2num(@params["gland_id"]) ?? 0;
                if (gland_id == 0)
                    return null;
                await Dispense(gland_id);
                return TRUE;
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:61
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is not obj_item_organ_heart_gland)
            return NONE;

        if (!Dm.truthy(await user.transferItemToLoc(tool, this)))
            return ITEM_INTERACT_BLOCKING;

        for (float slot = 1, slot__end = gland_colors.len; slot <= slot__end; slot++)
        {
            if (gland_types[slot] as Type == tool.GetType())
            {
                amounts[slot] = Dm.num(amounts[slot]) + 1;
                return ITEM_INTERACT_SUCCESS;
            }
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/dispenser.dm:73
    public virtual async DmTask Dispense(float count = 0)
    {
        if (Dm.num(amounts[count]) > 0)
        {
            amounts[count] = Dm.num(amounts[count]) - 1;
            Type T = gland_types[count] as Type;
            Dm.@new(T, get_turf(this));
        }
        await DmTask.CompletedTask;
    }
}
