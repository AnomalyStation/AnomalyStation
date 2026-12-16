// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: View Variables' "Test Matrices" window. Each of the atom's transform components a to f can be typed, or the
// transform scaled, translated, sheared or turned; every change animates the atom to the new transform. DEVIATION(DV1516): an
// edited component must be one of a to f and a finite number (tg's vv_edit_var on the matrix sets any var the client names), and
// the rejection message goes to the editing admin (tg sends it to the tester datum, which shows it to nobody).

/**
 * ## nobody wants to learn matrix math!
 *
 * More than just a completely true statement, this datum is created as a tgui interface
 * allowing you to modify each vector until you know what you're doing.
 * Much like filterrific, 'nobody wants to learn matrix math' is meant for developers like you and I
 * to implement interesting matrix transformations without the hassle if needing to know... algebra? Damn, i'm stupid.
 */
// tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:10
public partial class datum_nobody_wants_to_learn_matrix_math : datum
{
    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:14
    [DmParams("target")]
    public override async DmTask New(params object[] __extra)
    {
        target = Dm.arg<atom>(__extra, 0);
        testing_matrix = matrix(target.transform);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:18
    public override object Destroy(float? force = null)
    {
        testing_matrix = null;
        return base.Destroy(force);
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:22
    public override object ui_state(mob user = null)
    {
        return ADMIN_STATE(R_VAREDIT);
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:25
    public override void ui_close(mob user = null)
    {
        qdel(this);
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:28
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "MatrixMathTester");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:34
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["matrix_a"] = testing_matrix.a;
        data["matrix_b"] = testing_matrix.b;
        data["matrix_c"] = testing_matrix.c;
        data["matrix_d"] = testing_matrix.d;
        data["matrix_e"] = testing_matrix.e;
        data["matrix_f"] = testing_matrix.f;
        data["pixelated"] = Dm.bitand(target.appearance_flags, PIXEL_SCALE);
        await DmTask.CompletedTask;
        return data;
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:45
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        switch (Dm.str(action))
        {
            case "change_var":
                if (!edit_matrix_var(testing_matrix, @params["var_name"], @params["var_value"]))
                {
                    to_chat(ui?.user, "Your edit was rejected by the object. This is a bug with the matrix tester, not your fault, so report it on GitHub.", confidential: TRUE);
                    return dot;
                }
                set_transform();
                break;
            case "scale":
                testing_matrix.Scale(Dm.num(@params["x"]), Dm.num(@params["y"]));
                set_transform();
                break;
            case "translate":
                testing_matrix.Translate(Dm.num(@params["x"]), Dm.num(@params["y"]));
                set_transform();
                break;
            case "shear":
                testing_matrix.Shear(@params["x"], @params["y"]);
                set_transform();
                break;
            case "turn":
                testing_matrix.Turn(Dm.num(@params["angle"]));
                set_transform();
                break;
            case "toggle_pixel":
                target.appearance_flags = Dm.bitxor(target.appearance_flags, PIXEL_SCALE);
                break;
        }
        return dot;
    }

    // tg's testing_matrix.vv_edit_var(name, value) (/datum/vv_edit_var on the builtin matrix): DV1516, only a to f, only numbers
    private static bool edit_matrix_var(matrix m, object var_name, object var_value)
    {
        if (!isnum(var_value) || !float.IsFinite(Dm.num(var_value)))
            return false;
        float value = Dm.num(var_value);
        switch (Dm.str(var_name))
        {
            case "a": m.a = value; return true;
            case "b": m.b = value; return true;
            case "c": m.c = value; return true;
            case "d": m.d = value; return true;
            case "e": m.e = value; return true;
            case "f": m.f = value; return true;
            default: return false;
        }
    }

    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:73
    public virtual void set_transform()
    {
        animate(target, Dm.named("transform", testing_matrix), Dm.named("time", 0.5f * SECONDS));
        testing_matrix = matrix(target.transform);
    }
}

public partial class client
{
    // tg: code/modules/admin/view_variables/nobody_wants_to_learn_matrix_math.dm:77
    public virtual async DmTask open_matrix_tester(atom in_atom = null)
    {
        if (holder != null)
        {
            datum_nobody_wants_to_learn_matrix_math matrix_tester = await Dm.new_async<datum_nobody_wants_to_learn_matrix_math>(in_atom);
            await matrix_tester.ui_interact(mob);
        }
    }
}
