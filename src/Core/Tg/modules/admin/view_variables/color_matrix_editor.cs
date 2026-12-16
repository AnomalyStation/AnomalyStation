// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/view_variables/color_matrix_editor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: View Variables' colour matrix editor ("Edit Color as Matrix", and a colour matrix value typed in a VV prompt).
// The window shows a preview of the atom (a map view holding its appearance, or tg's colour test sprite) recoloured live by the
// matrix; confirm writes the matrix to the atom's color. DEVIATION(DV1515): a matrix the window sends must be a list of 20 numbers
// (tg keeps whatever the client sent and paints the preview with it).

// tg: code/modules/admin/view_variables/color_matrix_editor.dm:1
public partial class datum_color_matrix_editor : datum
{
    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:8
    [DmParams("user", "_target")]
    public override async DmTask New(params object[] __extra)
    {
        object user = Dm.arg(__extra, 0);
        atom _target = Dm.arg<atom>(__extra, 1);
        // CLIENT_FROM_VAR(user)
        owner = ismob(user) ? ((mob)user).client : (istype(user, typeof(client)) ? (client)user : (istype(user, typeof(datum_mind)) ? ((datum_mind)user).current?.client : null));
        if (islist(_target?.color))
            current_color = _target.color as DmList;
        else if (istext(_target?.color))
            current_color = color_hex2color_matrix(_target.color);
        else
            current_color = COLOR_MATRIX_IDENTITY();

        object view = image(Dm.resource("icons/testing/colortest.dmi"), icon_state: "colors");
        if (_target != null)
        {
            target = WEAKREF(_target) as datum_weakref;
            if (!Dm.truthy(Dm.bitand(_target.appearance_flags, PLANE_MASTER)))
                view = image(_target);
        }

        proxy_view = Dm.@new<atom_movable_screen_map_view>();
        proxy_view.generate_view(Dm.text("color_matrix_proxy_[]", REF(this)));

        proxy_view.appearance = view;
        proxy_view.color = current_color;
        await DmTask.CompletedTask;
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:29
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref proxy_view);
        return base.Destroy(force);
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:33
    public override object ui_state(mob user = null)
    {
        return ADMIN_STATE(R_VAREDIT);
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:36
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = Dm.list();
        data["mapRef"] = proxy_view.assigned_map;
        await DmTask.CompletedTask;
        return data;
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:42
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["currentColor"] = current_color;
        await DmTask.CompletedTask;
        return data;
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:48
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "ColorMatrixEditor");
            await ui.open();
            proxy_view.display_to(owner.mob, ui.window);
        }
        return null;
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:55
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        if (Dm.eq(action, "transition_color"))
        {
            if (!is_color_matrix(@params?["color"]))
                return dot;
            current_color = @params["color"] as DmList;
            animate(proxy_view, Dm.named("time", 4), Dm.named("color", current_color));
        }
        else if (Dm.eq(action, "confirm"))
        {
            await on_confirm();
            SStgui.close_uis(this);
        }
        return dot;
    }

    // DV1515: the 20 numbers of a full RGBA colour matrix, the only form the window sends
    private static bool is_color_matrix(object value)
    {
        if (value is not DmList list || list.len != 20)
            return false;
        foreach (object entry in Dm.each(list))
        {
            if (!isnum(entry) || !float.IsFinite(Dm.num(entry)))
                return false;
        }
        return true;
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:67
    public override void ui_close(mob user = null)
    {
        base.ui_close(user);
        closed = TRUE;
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:71
    public virtual async DmTask on_confirm()
    {
        if (target?.resolve() is atom target_atom)
            await target_atom.vv_edit_var("color", current_color);
    }

    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:76
    public virtual async DmTask wait()
    {
        while (!Dm.truthy(closed))
            await stoplag(1);
    }
}

public partial class client
{
    // tg: code/modules/admin/view_variables/color_matrix_editor.dm:80
    public virtual async DmTask<object> open_color_matrix_editor(atom in_atom = null)
    {
        datum_color_matrix_editor editor = await Dm.new_async<datum_color_matrix_editor>(this, in_atom);
        await editor.ui_interact(mob);
        await editor.wait();
        object dot = editor.current_color;
        qdel(editor);
        return dot;
    }
}
