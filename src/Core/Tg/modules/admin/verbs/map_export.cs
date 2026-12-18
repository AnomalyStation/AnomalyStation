// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/map_export.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Linq;
using System.Text;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file (the docking port's own body is in shuttle.cs, and the skeleton of its class stays here). DEVIATION(DV1385): the map is written in the port's own format, an `.as3dmap`
// (docs/ai/specs/map-format.md: a `.dmm` cannot carry the port's data), as a MapDocument of the area, so tg's key table (`calculate_tgm_header_index`,
// the header and the tile blocks) is not needed: a tile is one line of members. `on_object_saved` returns members in that format
// (`path{var = value}` joined by ` | `), and `tgm_encode` also drops line ends and backslashes from a text, which a line of the format cannot hold.
// DEVIATION(DV1386): `send_exported_map` sends the file to the admin's client with ftp (its save dialog), as tg does, but keeps it in the world's
// data folder instead of deleting it at once: the host reads it after the tick. `issaved` is true for every var a `get_save_vars` names (none of them is tmp).

// tg: code/modules/admin/verbs/map_export.dm:1  ADMIN_VERB(map_export, R_DEBUG, "Map Export", ...)
public partial class datum_admin_verb_map_export : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        float user_x = user.mob.x;
        float user_y = user.mob.y;
        float user_z = user.mob.z;
        object z_level = await tgui_input_number(user, I18n.T("Export Which Z-Level?"), I18n.T("Map Exporter"), user_z != 0 ? user_z : 2);
        object start_x = await tgui_input_number(user, I18n.T("Start X?"), I18n.T("Map Exporter"), user_x != 0 ? user_x : 1, Dm.world.maxx, 1);
        object start_y = await tgui_input_number(user, I18n.T("Start Y?"), I18n.T("Map Exporter"), user_y != 0 ? user_y : 1, Dm.world.maxy, 1);
        object end_x = await tgui_input_number(user, I18n.T("End X?"), I18n.T("Map Exporter"), user_x != 0 ? user_x : 1, Dm.world.maxx, 1);
        object end_y = await tgui_input_number(user, I18n.T("End Y?"), I18n.T("Map Exporter"), user_y != 0 ? user_y : 1, Dm.world.maxy, 1);
        if (z_level == null || start_x == null || start_y == null || end_x == null || end_y == null)
            return;
        string date = Dm.str(time2text(Dm.world.timeofday, "YYYY-MM-DD_hh-mm-ss", TIMEZONE_UTC));
        object typed_name = await tgui_input_text(user, I18n.T("Filename?"), I18n.T("Map Exporter"), Dm.text("exported_map_[]", date));
        if (typed_name == null)
            return;
        string file_name = sanitize_filename(Dm.str(typed_name));
        object confirm = await tgui_alert(user, I18n.T("Are you sure you want to do this? This will cause extreme lag!"), I18n.T("Map Exporter"), Dm.list("Yes", "No"));

        if (!Dm.eq(confirm, "Yes") || !AdminVerbGuard.still_allowed(user, R_DEBUG))
            return;

        float z = Dm.num(z_level);
        float x1 = MathF.Min(Dm.num(start_x), Dm.num(end_x)), x2 = MathF.Max(Dm.num(start_x), Dm.num(end_x));
        float y1 = MathF.Min(Dm.num(start_y), Dm.num(end_y)), y2 = MathF.Max(Dm.num(start_y), Dm.num(end_y));
        MapDocument map = write_map(x1, y1, z, x2, y2, z);
        if (map == null)
        {
            to_chat(user, span_warning(I18n.T("That area is outside the map.")), confidential: TRUE);
            return;
        }
        log_admin(Dm.text("Build Mode: [] is exporting the map area from ([], [], []) through ([], [], [])", key_name(user), x1, y1, z, x2, y2, z));
        send_exported_map(user, file_name, map);
    }
}

public static partial class GlobalProcs
{
    // tg: code/modules/admin/verbs/map_export.dm:26
    /// <summary>Saves the exported map to a file and offers it to <paramref name="user"/>'s client to save (see DV1386).</summary>
    public static void send_exported_map(object user, string name, MapDocument map)
    {
        if (name.Length == 0)
            name = "exported_map";
        string file_path = Dm.text("data/[].as3dmap", name);
        rustg_file_write(map.ToText(), file_path);
        (user as client ?? (user as mob)?.client)?.ftp(file_path, Dm.text("[].as3dmap", name)); // DIRECT_OUTPUT(user, ftp(file_path, "[name].dmm"))
        // fdel(file(file_path)) is left out: the host reads the file after the tick (DV1386)
    }

    // tg: code/modules/admin/verbs/map_export.dm:34
    public static string sanitize_filename(string text)
        => hashtag_newlines_and_tabs(text, ("\n", ""), ("\t", ""), ("/", ""), ("\\", ""), ("?", ""), ("%", ""), ("*", ""), (":", ""), ("|", ""), ("\"", ""), ("<", ""), (">", ""));

    // tg: code/modules/admin/verbs/map_export.dm:37
    public static string hashtag_newlines_and_tabs(string text, params (string From, string To)[] repl_chars)
    {
        if (repl_chars.Length == 0)
            repl_chars = new[] { ("\n", "#"), ("\t", "#") };
        foreach ((string from, string to) in repl_chars)
            text = text.Replace(from, to);
        return text;
    }

    /// <summary>tg's default blacklist: effects and projectiles, except the decals, turf decals and landmarks.</summary>
    private static bool default_save_blacklist(Type type)
        => (typeof(obj_effect).IsAssignableFrom(type) || typeof(obj_projectile).IsAssignableFrom(type))
            && !typeof(obj_effect_decal).IsAssignableFrom(type) && !typeof(obj_effect_turf_decal).IsAssignableFrom(type) && !typeof(obj_effect_landmark).IsAssignableFrom(type);

    // tg: code/modules/admin/verbs/map_export.dm:166
    public static string to_list_string(DmList build_from)
    {
        var build_into = new StringBuilder("list(");
        bool first_entry = true;
        foreach ((object item, object assoc) in Dm.pairs(build_from))
        {
            if (!first_entry)
                build_into.Append(", ");
            if (isnum(item) || !Dm.truthy(assoc))
                build_into.Append(tgm_encode(item));
            else
                build_into.Append(tgm_encode(item)).Append(" = ").Append(tgm_encode(assoc));
            first_entry = false;
        }
        return build_into.Append(')').ToString();
    }

    // tg: code/modules/admin/verbs/map_export.dm:182  Takes a constant, encodes it into a map value.
    public static string tgm_encode(object value)
    {
        if (value is string text)
            // tg drops these so that a name cannot close its own value and add objects; the format also holds one line per tile
            return "\"" + hashtag_newlines_and_tabs(text, ("{", ""), ("}", ""), ("\"", ""), (",", ""), ("\n", ""), ("\r", ""), ("\\", "")) + "\"";
        if (isnum(value))
            return Dm.text("[]", value);
        if (value is Type type)
            return DmTypes.PathOf(type);
        if (value is DmList list)
            return to_list_string(list);
        if (value == null)
            return "null";
        if (value is DmResource file)
            return "'" + file.Path + "'";
        // not handled: pops, new(), newlist(), icon(), matrix(), sound(); the fallback is a string
        return tgm_encode(Dm.text("[]", value));
    }

    // tg: code/modules/admin/verbs/map_export.dm:300
    public static string generate_tgm_metadata(atom obj)
    {
        var data_to_add = new List<string>();
        foreach (object variable in Dm.each(obj.get_save_vars() as DmList))
        {
            string name = Dm.str(variable);
            object value;
            try
            {
                value = Dm.get_var(obj, name);
                if (Dm.eq(value, Dm.initial(obj, name)))
                    continue;
            }
            catch (DmRuntimeException)
            {
                continue; // a var this type does not have
            }
            if ((name == "icon_state" || name == "icon") && Dm.truthy(obj.smoothing_flags))
                continue;
            string text_value = tgm_encode(value);
            if (text_value.Length == 0)
                continue;
            data_to_add.Add(Dm.text("[] = []", name, text_value));
        }
        return data_to_add.Count == 0 ? "" : "{" + string.Join("; ", data_to_add) + "}";
    }

    // tg: code/modules/admin/verbs/map_export.dm:200  Turns the area into an .as3dmap document (null when it is outside the world or the format's size).
    public static MapDocument write_map(float minx, float miny, float minz, float maxx, float maxy, float maxz, float save_flag = 16777215, float shuttle_area_flag = SAVE_SHUTTLEAREA_DONTCARE, DmList obj_blacklist = null)
    {
        int flags = (int)save_flag;
        int width = (int)(maxx - minx), height = (int)(maxy - miny), depth = (int)(maxz - minz);
        if (width < 0 || height < 0 || depth < 0 || width >= MapDocument.MaxWidth || height >= MapDocument.MaxHeight || depth >= MapDocument.MaxLevels)
            return null;
        const string noop = "/turf/template_noop | /area/template_noop";
        MapDocument doc = MapDocument.Create(width + 1, height + 1, depth + 1, noop);
        doc.Source = Dm.text("exported from ([], [], []) through ([], [], [])", minx, miny, minz, maxx, maxy, maxz);

        var tiles = new List<(int X, int Y, int Z, MapModel Model)>();
        for (int z = 0; z <= depth; z++)
        {
            for (int x = 0; x <= width; x++)
            {
                for (int y = height; y >= 0; y--)
                {
                    //====Get turfs Data====
                    string place;
                    string location;
                    turf pull_from = locate(minx + x, miny + y, minz + z);
                    //If there is nothing there, save as a noop (For odd shapes)
                    if (pull_from == null)
                    {
                        place = "/turf/template_noop";
                        location = "/area/template_noop";
                    }
                    //Ignore things in space, must be a space turf
                    else if (pull_from is turf_open_space && (flags & SAVE_SPACE) == 0)
                    {
                        place = "/turf/template_noop";
                        location = "/area/template_noop";
                        pull_from = null;
                    }
                    //Stuff to add
                    else
                    {
                        area place_area = get_area(pull_from) as area;
                        location = DmTypes.PathOf(place_area.GetType());
                        place = DmTypes.PathOf(pull_from.GetType());
                    }

                    //====Saving shuttles only / non shuttles only====
                    bool is_shuttle_area = pull_from != null && get_area(pull_from) is area_shuttle;
                    if (pull_from != null && ((is_shuttle_area && shuttle_area_flag == SAVE_SHUTTLEAREA_IGNORE) || (!is_shuttle_area && shuttle_area_flag == SAVE_SHUTTLEAREA_ONLY)))
                    {
                        place = "/turf/template_noop";
                        location = "/area/template_noop";
                        pull_from = null;
                    }
                    //====Saving holodeck areas====
                    // All hologram objects get skipped and floor tiles get replaced with empty plating
                    if (pull_from != null && get_area(pull_from) is area_station_holodeck && pull_from is turf_open_floor_holofloor)
                        place = DmTypes.PathOf(typeof(turf_open_floor_holofloor_plating));
                    //====For toggling not saving areas and turfs====
                    if ((flags & SAVE_AREAS) == 0)
                        location = "/area/template_noop";
                    if ((flags & SAVE_TURFS) == 0)
                        place = "/turf/template_noop";

                    var members = new List<string>();
                    if (pull_from != null)
                    {
                        //====SAVING OBJECTS====
                        if ((flags & SAVE_OBJECTS) != 0)
                        {
                            foreach (obj thing in Dm.each<obj>(pull_from.contents).ToList())
                            {
                                if (obj_blacklist != null ? Dm.truthy(obj_blacklist[thing.GetType()]) : default_save_blacklist(thing.GetType()))
                                    continue;
                                if (((int)Dm.num(thing.flags_1) & HOLOGRAM_1) != 0)
                                    continue;
                                if (Dm.truthy(is_multi_tile_object(thing)) && thing.loc != pull_from)
                                    continue;

                                members.Add(DmTypes.PathOf(thing.GetType()) + generate_tgm_metadata(thing));
                                //====SAVING SPECIAL DATA====
                                //This is what causes lockers and machines to save stuff inside of them
                                if ((flags & SAVE_OBJECT_PROPERTIES) != 0)
                                {
                                    object custom_data = thing.on_object_saved();
                                    if (Dm.truthy(custom_data))
                                        members.Add(Dm.str(custom_data));
                                }
                            }
                        }
                        //====SAVING MOBS====
                        if ((flags & SAVE_MOBS) != 0)
                        {
                            foreach (mob_living thing in Dm.each<mob_living>(pull_from.contents).ToList())
                            {
                                if (thing is mob_living_carbon) //Ignore people, but not animals
                                    continue;
                                members.Add(DmTypes.PathOf(thing.GetType()) + generate_tgm_metadata(thing));
                            }
                        }
                    }
                    //====SAVING ATMOS====
                    string turf_member = place;
                    if ((flags & SAVE_TURFS) != 0 && (flags & SAVE_ATMOS) != 0 && pull_from != null && !isspaceturf(pull_from))
                        turf_member += generate_tgm_metadata(pull_from);
                    members.Add(turf_member);
                    members.Add(location);
                    tiles.Add((x + 1, y + 1, z + 1, doc.Model(string.Join(" | ", members))));
                }
            }
        }
        doc.Edit("export", tiles);
        return doc;
    }
}

// tg: code/modules/admin/verbs/map_export.dm:79
public partial class atom : datum
{
    // tg: code/modules/admin/verbs/map_export.dm:79
    public virtual object get_save_vars()
    {
        object dot = Dm.list();
        Dm.append(ref dot, nameof(color));
        Dm.append(ref dot, nameof(dir));
        Dm.append(ref dot, nameof(icon));
        Dm.append(ref dot, nameof(icon_state));
        Dm.append(ref dot, nameof(name));
        Dm.append(ref dot, nameof(pixel_x));
        Dm.append(ref dot, nameof(pixel_y));
        Dm.append(ref dot, nameof(density));
        Dm.append(ref dot, nameof(opacity));

        if (Dm.truthy(uses_integrity))
        {
            if (!Dm.eq(atom_integrity, max_integrity)) // Only save if atom_integrity differs from max_integrity to avoid redundant saving
                Dm.append(ref dot, nameof(atom_integrity));
            Dm.append(ref dot, nameof(max_integrity));
            Dm.append(ref dot, nameof(integrity_failure));
            Dm.append(ref dot, nameof(damage_deflection));
            Dm.append(ref dot, nameof(resistance_flags));
        }

        return dot;
    }
}

// tg: code/modules/admin/verbs/map_export.dm:124
[DmPath("/obj/docking_port")]
public partial class obj_docking_port : obj
{
    // tg: code/modules/admin/verbs/map_export.dm:124
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(dheight));
        Dm.append(ref dot, nameof(dwidth));
        Dm.append(ref dot, nameof(height));
        Dm.append(ref dot, nameof(shuttle_id));
        Dm.append(ref dot, nameof(width));
        return dot;
    }
}

// tg: code/modules/admin/verbs/map_export.dm:53
public partial class obj : atom_movable
{
    // tg: code/modules/admin/verbs/map_export.dm:53  A procedure for saving non-standard properties of an object: members of the map text (see DV1385).
    public virtual object on_object_saved()
    {
        return null;
    }

    // tg: code/modules/admin/verbs/map_export.dm:109
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(req_access));
        Dm.append(ref dot, nameof(id_tag));
        return dot;
    }
}

public partial class atom_movable : atom
{
    // tg: code/modules/admin/verbs/map_export.dm:90
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(anchored));
        return dot;
    }
}

public partial class turf_open : turf
{
    // tg: code/modules/admin/verbs/map_export.dm:96
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        var turf_gasmix = Waiting.NoSleep(return_air()) as datum_gas_mixture;
        initial_gas_mix = Dm.str(turf_gasmix.to_string());
        Dm.append(ref dot, nameof(initial_gas_mix));
        return dot;
    }
}

public partial class obj_item_stack : obj_item
{
    // tg: code/modules/admin/verbs/map_export.dm:116
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(amount));
        return dot;
    }
}

// tg: code/modules/admin/verbs/map_export.dm:121 (the rest is the build mode's)
public partial class obj_machinery_atmospherics : obj_machinery
{
    // tg: code/modules/admin/verbs/map_export.dm:133
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(piping_layer));
        Dm.append(ref dot, nameof(pipe_color));
        return dot;
    }
}

public partial class obj_item_pipe : obj_item
{
    // tg: code/modules/admin/verbs/map_export.dm:139
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(piping_layer));
        Dm.append(ref dot, nameof(pipe_color));
        return dot;
    }
}

public partial class obj_machinery_atmospherics_components : obj_machinery_atmospherics
{
    // tg: code/modules/atmospherics/machinery/components/components_base.dm:26
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        if (!Dm.truthy(override_naming))
            // Prevents saving the dynamic name with \proper due to it converting to "???"
            Dm.remove(ref dot, nameof(name));
        Dm.append(ref dot, nameof(welded));
        return dot;
    }
}

public partial class obj_machinery_airalarm : obj_machinery
{
    // tg: code/modules/atmospherics/machinery/air_alarm/_air_alarm.dm:90
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.remove(ref dot, nameof(name));
        return dot;
    }
}

public partial class obj_machinery_portable_atmospherics : obj_machinery
{
    // tg: code/modules/atmospherics/machinery/portable/portable_atmospherics.dm:47
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        var gasmix = air_contents as datum_gas_mixture;
        initial_gas_mix = Dm.str(gasmix.to_string());
        Dm.append(ref dot, nameof(initial_gas_mix));
        return dot;
    }
}

public partial class obj_machinery_portable_atmospherics_canister : obj_machinery_portable_atmospherics
{
    // tg: code/modules/atmospherics/machinery/portable/canister.dm:53
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(valve_open));
        Dm.append(ref dot, nameof(release_pressure));
        return dot;
    }
}

public partial class obj_machinery_door : obj_machinery
{
    // tg: code/game/machinery/doors/door.dm:101
    public override object on_object_saved()
    {
        string data = null;
        if (Dm.truthy(welded))
            data += DmTypes.PathOf(typeof(obj_effect_mapping_helpers_airlock_welded));
        return data;
    }
}

public partial class obj_machinery_door_airlock : obj_machinery_door
{
    // tg: code/game/machinery/doors/airlock.dm:160
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.remove(ref dot, nameof(icon_state)); // airlocks ignore icon_state and instead use get_airlock_overlay()
        // TODO (tg): save the wire data but need to include states for cute wires, signalers attached to wires, etc.
        return dot;
    }
}

public partial class obj_machinery_door_poddoor : obj_machinery_door
{
    // tg: code/game/machinery/doors/poddoor.dm:48
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(id));
        return dot;
    }
}

public partial class obj_machinery_button : obj_machinery
{
    // tg: code/game/machinery/buttons.dm:40
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(id));
        return dot;
    }
}

public partial class obj_item_photo : obj_item
{
    // tg: code/modules/photography/photos/photo.dm:20
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.remove(ref dot, nameof(icon));
        return dot;
    }
}

public partial class obj_machinery_photocopier : obj_machinery
{
    // tg: code/modules/paperwork/photocopier.dm:122
    public override object get_save_vars()
    {
        object dot = base.get_save_vars();
        Dm.append(ref dot, nameof(paper_stack));
        return dot;
    }
}

public partial class obj_structure_noticeboard : obj_structure
{
    // tg: code/game/objects/structures/noticeboard.dm:16
    public override object on_object_saved()
    {
        string data = null;
        foreach (obj_item_paper paper in Dm.each<obj_item_paper>(contents).ToList())
        {
            string metadata = generate_tgm_metadata(paper);
            data += (data != null ? " | " : "") + DmTypes.PathOf(paper.GetType()) + metadata;
        }
        return data;
    }
}

public partial class obj_machinery_ore_silo : obj_machinery
{
    // tg: code/modules/admin/verbs/map_export.dm:57  The stored sheets as stacks of at most 50.
    public override object on_object_saved()
    {
        string data = null;
        var material_holder = materials as datum_material_container;
        foreach ((object each, object stored) in Dm.pairs(material_holder.materials))
        {
            float amount = Dm.num(stored) / 100;
            var material_datum = each as datum_material;
            while (amount > 0)
            {
                float amount_in_stack = MathF.Max(1, MathF.Min(50, amount));
                amount -= amount_in_stack;
                data += (data != null ? " | " : "") + DmTypes.PathOf(material_datum.sheet_type) + "{amount = " + Dm.text("[]", amount_in_stack) + "}";
            }
        }
        return data;
    }
}

public partial class datum_controller_global_vars
{
    // tg: code/modules/buildmode/submodes/map_export.dm:65  GLOBAL_VAR_INIT(map_writing_running, FALSE)  A guard variable to prevent more than one map export process from occurring at the same time.
    public float map_writing_running;

    // tg: code/modules/buildmode/submodes/map_export.dm:65
    public virtual void InitGlobalmap_writing_running()
    {
        map_writing_running = FALSE;
        Dm.append(ref gvars_datum_init_order, "map_writing_running");
    }
}

// The build mode's map export mode.
// tg: code/modules/buildmode/submodes/map_export.dm:2
public partial class datum_buildmode_mode_map_export : datum_buildmode_mode
{
    private static System.Collections.Immutable.ImmutableArray<(string Name, int Flag)> export_options { get; } =
        System.Collections.Immutable.ImmutableArray.Create(new[]
    {
        ("Object Saving", SAVE_OBJECTS), ("Mob Saving", SAVE_MOBS), ("Turf Saving", SAVE_TURFS), ("Area Saving", SAVE_AREAS),
        ("Space Turf Saving", SAVE_SPACE), ("Object Property Saving", SAVE_OBJECT_PROPERTIES), ("Atmos Saving", SAVE_ATMOS),
    });

    // tg: code/modules/buildmode/submodes/map_export.dm:10
    public override async DmTask change_settings(client builder = null)
    {
        object what_to_change = await tgui_input_list(builder, I18n.T("What export setting would you like to toggle?"), I18n.T("Map Exporter"), Dm.list(export_options.Select(o => (object)o.Name).ToArray()));
        if (!Dm.truthy(what_to_change) || bm_stale())
            return;
        int flag = export_options.First(o => o.Name == Dm.str(what_to_change)).Flag;
        save_flag = (int)save_flag ^ flag;
        to_chat(builder, span_notice(I18n.T("[] is now [].", what_to_change, ((int)save_flag & flag) != 0 ? "ENABLED" : "DISABLED")));
    }

    // tg: code/modules/buildmode/submodes/map_export.dm:26
    public override void show_help(client builder = null)
    {
        to_chat(builder, span_purple(boxed_message(
            I18n.T("[] -> Left Mouse Button on obj/turf/mob\n[] -> Right Mouse Button on buildmode button",
                span_bold(I18n.T("Select corner")), span_bold(I18n.T("Set export options"))))));
    }

    // tg: code/modules/buildmode/submodes/map_export.dm:32
    public override async DmTask handle_selected_area(client builder = null, object @params = null)
    {
        DmList listed_params = params2list(@params);

        //Ensure the selection is actually done
        if (!Dm.truthy(LAZYACCESS(listed_params, LEFT_CLICK)))
        {
            to_chat(builder, span_warning(I18n.T("Invalid selection.")));
            return;
        }

        //If someone somehow gets build mode, stop them from using this.
        if (!Dm.truthy(check_rights(R_DEBUG)))
        {
            message_admins(Dm.text("[] tried to run the map save generator but was rejected due to insufficient perms.", builder?.ckey));
            to_chat(builder, span_warning(I18n.T("You must have +ADMIN rights to use this.")));
            return;
        }
        //Emergency check
        if (get_dist(cornerA, cornerB) > 60 || cornerA.z != cornerB.z)
        {
            object confirm = await tgui_alert(builder, I18n.T("Are you sure about this? Exporting large maps may take quite a while."), I18n.T("Map Exporter"), Dm.list("Yes", "No"));
            if (!Dm.eq(confirm, "Yes") || bm_stale())
                return;
        }

        if (cornerA == cornerB)
            return;

        await _save_map(cornerA, cornerB, (int)save_flag, (int)shuttle_flag, builder);
    }

    // tg: code/modules/buildmode/submodes/map_export.dm:68  Hey bud don't call this directly, it exists so the buildmode datum being qdel'd does not halt this proc.
    private static async DmTask _save_map(turf cornerA, turf cornerB, int save_flag, int shuttle_flag, client builder)
    {
        if (!Dm.truthy(check_rights(R_DEBUG)))
        {
            message_admins(Dm.text("[] tried to run the map save generator but was rejected due to insufficient perms.", builder?.ckey));
            to_chat(builder, span_warning(I18n.T("You must have +ADMIN rights to use this.")));
            return;
        }
        if (Dm.truthy(GLOB.map_writing_running))
        {
            to_chat(builder, span_warning(I18n.T("Someone is already running the generator! Try again in a little bit.")));
            return;
        }

        to_chat(builder, span_warning(I18n.T("Saving, please wait...")));
        GLOB.map_writing_running = TRUE;
        try
        {
            //I put this before the actual saving of the map because it likely won't log if it crashes the fucking server
            log_admin(Dm.text("Build Mode: [] is exporting the map area from [] through []", key_name(builder), AREACOORD(cornerA), AREACOORD(cornerB)));

            //Step 1: Get the data (This can take a while)
            MapDocument dat = write_map(MathF.Min(cornerA.x, cornerB.x), MathF.Min(cornerA.y, cornerB.y), MathF.Min(cornerA.z, cornerB.z),
                MathF.Max(cornerA.x, cornerB.x), MathF.Max(cornerA.y, cornerB.y), MathF.Max(cornerA.z, cornerB.z), save_flag, shuttle_flag);
            if (dat == null)
            {
                to_chat(builder, span_warning(I18n.T("That area is outside the map.")));
                return;
            }

            //Step 2: Write the data to a file and give map to client
            string date = Dm.str(time2text(Dm.world.timeofday, "YYYY-MM-DD_hh-mm-ss", TIMEZONE_UTC));
            object typed_name = await tgui_input_text(builder, I18n.T("Filename?"), I18n.T("Map Exporter"), Dm.text("exported_map_[]", date));
            if (typed_name == null)
                return;
            send_exported_map(builder, sanitize_filename(Dm.str(typed_name)), dat);
            to_chat(builder, span_green(I18n.T("The map was successfully saved!")));
        }
        finally
        {
            GLOB.map_writing_running = FALSE;
        }
    }
}
