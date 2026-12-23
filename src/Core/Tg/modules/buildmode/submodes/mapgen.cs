// Translated from tgstation (snapshot 1d99bd7f): code/modules/buildmode/submodes/mapgen.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_buildmode_submodes_mapgen;

namespace Anomaly.Core.Tg;

// The whole file.
// DEVIATION(DV1041): the region is held to BUILDMODE_REGION_MAX tiles.

// tg: code/modules/buildmode/submodes/mapgen.dm:1
public partial class datum_buildmode_mode_mapgen : datum_buildmode_mode
{
    // tg: code/modules/buildmode/submodes/mapgen.dm:8
    public override void show_help(client builder = null)
    {
        to_chat(builder, span_purple(boxed_message(
            I18n.T(Tx.left_mouse_button_on_turf_obj_mob, span_bold(I18n.T(Tx.select_corner)), span_bold(I18n.T(Tx.select_generator))))));
    }

    // tg: code/modules/buildmode/submodes/mapgen.dm:14
    public override async DmTask change_settings(client c = null)
    {
        DmList gen_paths = subtypesof(typeof(datum_map_generator));
        DmList options = Dm.list();
        foreach (Type path in Dm.each<Type>(gen_paths))
        {
            options[Dm.str(Dm.initial(path, (datum_map_generator MP) => MP.buildmode_name))] = path;
        }
        object type = await tgui_input_list(c, I18n.T(Tx.select_generator_type), I18n.T(Tx.type), options);
        if (!Dm.truthy(type) || bm_gone())
            return;

        generator_path = options[type];
        deselect_region();
    }

    // tg: code/modules/buildmode/submodes/mapgen.dm:27
    public override async DmTask<object> handle_click(client c = null, object @params = null, object @object = null)
    {
        if (generator_path == null)
        {
            to_chat(c, span_warning(I18n.T(Tx.select_generator_type_first)));
            deselect_region();
            return null;
        }
        return await base.handle_click(c, @params, @object);
    }

    // tg: code/modules/buildmode/submodes/mapgen.dm:34
    public override async DmTask handle_selected_area(client c = null, object @params = null)
    {
        DmList modifiers = params2list(@params);

        if (Dm.truthy(LAZYACCESS(modifiers, LEFT_CLICK)))
        {
            if (!region_allowed(c))
                return;
            var G = await Dm.new_async((Type)generator_path) as datum_map_generator;
            if (bm_stale())
                return;
            if (G is datum_map_generator_repair_reload_station_map && Dm.truthy(GLOB.reloading_map))
            {
                to_chat(c, span_boldwarning(I18n.T(Tx.you_are_already_reloading_an_area_please)));
                deselect_region();
                return;
            }
            G.defineRegion(cornerA, cornerB, 1);
            highlight_region(G.map);
            object confirm = await tgui_alert(usr, I18n.T(Tx.are_you_sure_you_want_to_run), I18n.T(Tx.run_generator), Dm.list("Yes", "No"));
            if (bm_stale())
                return;
            if (Dm.eq(confirm, "Yes"))
                G.generate();
            log_admin(Dm.text("Build Mode: [] ran the map generator '[]' in the region from [] to []", key_name(c), G.buildmode_name, AREACOORD(cornerA), AREACOORD(cornerB)));
        }
    }
}
