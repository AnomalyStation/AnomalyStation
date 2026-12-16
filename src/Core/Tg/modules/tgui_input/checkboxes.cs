// Translated from tgstation (snapshot 1d99bd7f): code/modules/tgui_input/checkboxes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The proc waits like tgui_input_list (list.cs): the window is a tgui window (CheckboxInput) and the client's submit or
// cancel ends the wait. The preferences it reads (tgui_input, tgui_input_large, tgui_input_swapped) are not translated: their defaults.
// The var block is generated.

public static partial class GlobalProcs
{
    /**
     * ### tgui_input_checkbox
     * Opens a window with a list of checkboxes and returns a list of selected choices.
     *
     * user - The mob to display the window to
     * message - The message inside the window
     * title - The title of the window
     * list/items - The list of items to display
     * min_checked - The minimum number of checkboxes that must be checked (defaults to 1)
     * max_checked - The maximum number of checkboxes that can be checked (optional)
     * timeout - The timeout for the input (optional)
     */
    // tg: code/modules/tgui_input/checkboxes.dm:13
    public static async DmTask<object> tgui_input_checkboxes(object user = null, object message = null, object title = null, DmList items = null, object min_checked = null, object max_checked = null, object timeout = null, datum_ui_state ui_state = null)
    {
        title ??= "Select";
        min_checked ??= 1;
        max_checked ??= 50;
        timeout ??= 0;
        ui_state ??= GLOB.always_state;
        object dot = null;
        if (!Dm.truthy(user))
            user = World.Current.usr;
        if (!Dm.truthy(length(items)))
            return null;
        if (!istype(user, typeof(mob)))
        {
            if (istype(user, typeof(client)))
            {
                client client = (client)user;
                user = client.mob;
            }
            else
                return null;
        }
        mob user__mob = (mob)user;
        if (user__mob.client == null)
            return null;

        // if(!user.client.prefs.read_preference(/datum/preference/toggle/tgui_input)) tg asks with BYOND's input(): DEVIATION(DV1323), the port has no input box, so the tgui window opens either way.
        datum_tgui_checkbox_input input = Dm.@new<datum_tgui_checkbox_input>(user__mob, message, title, items, min_checked, max_checked, timeout, ui_state);
        await input.ui_interact(user__mob);
        await input.wait();
        if (Dm.truthy(input))
        {
            dot = input.choices;
            qdel(input);
        }
        return dot;
    }
}

/// Window for tgui_input_checkboxes
// tg: code/modules/tgui_input/checkboxes.dm:40
public partial class datum_tgui_checkbox_input : datum
{
    // tg: code/modules/tgui_input/checkboxes.dm:60
    [DmParams("user", "message", "title", "items", "min_checked", "max_checked", "timeout", "ui_state")]
    public override async DmTask New(params object[] __extra)
    {
        object message = Dm.arg(__extra, 1);
        object title = Dm.arg(__extra, 2);
        DmList items = Dm.arg<DmList>(__extra, 3);
        object min_checked = Dm.arg(__extra, 4);
        object max_checked = Dm.arg(__extra, 5);
        object timeout = Dm.arg(__extra, 6);
        object ui_state = Dm.arg(__extra, 7);
        this.title = title;
        this.message = message;
        this.items = items.Copy();
        this.min_checked = min_checked;
        this.max_checked = max_checked;
        this.state = ui_state as datum_ui_state;

        if (Dm.truthy(timeout))
        {
            this.timeout = timeout;
            start_time = world.time;
            // QDEL_IN(src, timeout) (__DEFINES/qdel.dm:59), inline (rules 11.1 (f))
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), this), Dm.num(timeout), file: "code/modules/tgui_input/checkboxes.dm", line: 72);
        }
    }

    // tg: code/modules/tgui_input/checkboxes.dm:74
    public override object Destroy(float? force = null)
    {
        SStgui.close_uis(this);
        state = null;
        items?.Cut();
        return base.Destroy(force);
    }

    // tg: code/modules/tgui_input/checkboxes.dm:79
    public virtual async DmTask wait()
    {
        while (!Dm.truthy(closed) && !QDELETED(this))
            await stoplag(1);
    }

    // tg: code/modules/tgui_input/checkboxes.dm:83
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (!Dm.truthy(ui))
        {
            ui = Dm.@new<datum_tgui>(user, this, "CheckboxInput");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/tgui_input/checkboxes.dm:89
    public override void ui_close(mob user = null)
    {
        base.ui_close(user);
        closed = TRUE;
    }

    // tg: code/modules/tgui_input/checkboxes.dm:93
    public override object ui_state(mob user = null)
    {
        return state;
    }

    // tg: code/modules/tgui_input/checkboxes.dm:96
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        if (Dm.truthy(timeout))
            data["timeout"] = Math.Clamp((Dm.num(timeout) - (world.time - Dm.num(start_time)) - 1 * SECONDS) / (Dm.num(timeout) - 1 * SECONDS), 0f, 1f); // CLAMP01 (__DEFINES/maths.dm), inline
        return data;
    }

    // tg: code/modules/tgui_input/checkboxes.dm:104
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = Dm.list();
        data["items"] = items;
        data["min_checked"] = min_checked;
        data["max_checked"] = max_checked;
        data["large_buttons"] = FALSE; // user.client.prefs.read_preference(/datum/preference/toggle/tgui_input_large): the default
        data["message"] = message;
        data["swapped_buttons"] = TRUE; // user.client.prefs.read_preference(/datum/preference/toggle/tgui_input_swapped): the default
        data["title"] = title;
        return data;
    }

    // tg: code/modules/tgui_input/checkboxes.dm:116
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        switch (action)
        {
            case "submit":
            {
                DmList selections = @params["entry"] as DmList;
                if (Dm.truthy(length(selections) >= Dm.num(min_checked) && length(selections) <= Dm.num(max_checked)))
                    set_choices(selections);
                closed = TRUE;
                SStgui.close_uis(this);
                return TRUE;
            }
            case "cancel":
                closed = TRUE;
                SStgui.close_uis(this);
                return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/tgui_input/checkboxes.dm:137
    public virtual void set_choices(DmList selections = null)
    {
        choices = selections.Copy();
    }
}
