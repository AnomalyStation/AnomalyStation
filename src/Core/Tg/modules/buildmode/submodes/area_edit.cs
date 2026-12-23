// Translated from tgstation (snapshot 1d99bd7f): code/modules/buildmode/submodes/area_edit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_buildmode_submodes_area_edit;

namespace Anomaly.Core.Tg;

// The whole file. DEVIATION(DV1041): areaimage (the yellow tint tg puts over the whole area being painted) is kept as tg keeps it but is not given
// to the client: an image whose loc is an area has nowhere to be drawn (the client draws images on turfs and on things). The typed area path
// must be an area type of the port, and the region is held to BUILDMODE_REGION_MAX tiles.

// tg: code/modules/buildmode/submodes/area_edit.dm:1
public partial class datum_buildmode_mode_area_edit : datum_buildmode_mode
{
    // tg: code/modules/buildmode/submodes/area_edit.dm:7
    public override DmTask New(params object[] __extra)
    {
        areaimage = image(Dm.resource("icons/area/areas_misc.dmi"), null, "yellow");
        return base.New(__extra);
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:12
    public override void show_help(client builder = null)
    {
        to_chat(builder, span_purple(boxed_message(
            I18n.T(Tx.left_mouse_button_on_obj_turf_mob,
                span_bold(I18n.T(Tx.select_corner)), span_bold(I18n.T(Tx.paint_area)), span_bold(I18n.T(Tx.select_area_to_paint)), span_bold(I18n.T(Tx.create_new_area))))));
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:20
    public override void enter_mode(datum_buildmode BM = null)
    {
        // BM.holder.images += areaimage: see the file's note
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:23
    public override void exit_mode(datum_buildmode BM = null)
    {
        areaimage.loc = null; // de-color the area
        base.exit_mode(BM);
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:28
    public override object Destroy(float? force = null)
    {
        areaimage = null;
        storedarea = null;
        return base.Destroy(force);
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:34
    public override async DmTask change_settings(client c = null)
    {
        object target_path = await tgui_input_text(c, I18n.T(Tx.enter_typepath), I18n.T(Tx.typepath), "/area");
        if (target_path == null || bm_gone())
            return;
        Type areatype = text2path(Dm.str(target_path));
        if (ispath(areatype, typeof(area)) && !Attribute.IsDefined(areatype, typeof(DmGeneratedOnlyAttribute), inherit: false) && !areatype.IsAbstract)
        {
            object areaname = await tgui_input_text(c, I18n.T(Tx.enter_area_name), I18n.T(Tx.area_name), "Area");
            if (!Dm.truthy(areaname) || length(areaname) == 0 || bm_gone())
                return;
            storedarea = await Dm.new_async(areatype) as area;
            if (bm_gone())
                return;
            storedarea.power_equip = 0;
            storedarea.power_light = 0;
            storedarea.power_environ = 0;
            storedarea.always_unpowered = 0;
            storedarea.name = Dm.str(areaname);
            areaimage.loc = storedarea; // color our area
        }
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:48
    public override async DmTask<object> handle_click(client c = null, object @params = null, object @object = null)
    {
        DmList modifiers = params2list(@params);

        if (Dm.truthy(LAZYACCESS(modifiers, LEFT_CLICK)))
        {
            if (storedarea == null)
            {
                to_chat(c, span_warning(I18n.T(Tx.configure_or_select_the_area_you_want)));
                return null;
            }
            if (Dm.truthy(LAZYACCESS(modifiers, ALT_CLICK)))
            {
                turf T = get_turf(@object);
                if (get_area(T) != storedarea)
                {
                    log_admin(Dm.text("Build Mode: [] added [] to []", key_name(c), AREACOORD(T), storedarea));
                    Dm.combine(storedarea.contents, T);
                }
                return null;
            }
            return await base.handle_click(c, @params, @object);
        }
        else if (Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)))
        {
            turf T = get_turf(@object);
            storedarea = get_area(T) as area;
            areaimage.loc = storedarea; // color our area
        }
        return null;
    }

    // tg: code/modules/buildmode/submodes/area_edit.dm:67
    public override async DmTask handle_selected_area(client c = null, object @params = null)
    {
        DmList modifiers = params2list(@params);

        if (Dm.truthy(LAZYACCESS(modifiers, LEFT_CLICK)))
        {
            if (!region_allowed(c))
                return;
            object choice = await tgui_alert(usr, I18n.T(Tx.are_you_sure_you_want_to_fill), I18n.T(Tx.area_fill_confirmation), Dm.list("Yes", "No"));
            if (!Dm.eq(choice, "Yes") || bm_stale())
                return;
            foreach (turf T in Dm.each_cast<turf>(block(get_turf(cornerA), get_turf(cornerB))))
                Dm.combine(storedarea.contents, T);
            log_admin(Dm.text("Build Mode: [] set the area of the region from [] through [] to [].", key_name(c), AREACOORD(cornerA), AREACOORD(cornerB), storedarea));
        }
    }
}
