// The rarely set DM vars of datum, atom, turf and turf_open, moved into one side object per level (made on first write):
// a DM var stays a public member of the same name, as a property over the side object. Built by a one-off script from a
// field profile; see docs/ai/research/13-memory.md, stage 3.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using System.Collections.Generic;
using System.Linq;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>The side object of a class's rarely set vars (the world state hash walks its fields like the owner's).</summary>
public abstract class ColdVars
{
}

public partial class datum
{
    // The vars that keep their default on nearly every datum (a field profile of a MetaStation round): they live in DatumCold,
    // made by the first write of another value, so the many plain instances (the map's turfs) do not carry them.
    private DatumCold _datum_cold;

    /// <summary>The side object of the rarely set vars, made on first use.</summary>
    internal DatumCold dm_datum_cold => _datum_cold ??= new DatumCold();

    internal sealed class DatumCold : ColdVars
    {
        public object gc_destroyed;
        public DmList tgui_shared_states;
        public Type layout_prefs_used = typeof(datum_preference_choiced_tgui_layout);
        public datum_weakref weak_reference;
        public float harddel_deets_dumped = FALSE;
        public DmList open_uis;
        public DmList cooldowns;
        public DmList filter_data;
        public DmList filter_cache;
        public DmList _active_timers;
    }

    public DmList tgui_shared_states { get => _datum_cold is { } c ? c.tgui_shared_states : default; set { if (_datum_cold != null || !EqualityComparer<DmList>.Default.Equals(value, default)) dm_datum_cold.tgui_shared_states = value; } } // tg: code/modules/tgui/external.dm:146
}

public partial class atom
{
    // The vars that keep their default on nearly every atom (a field profile of a MetaStation round): they live in AtomCold,
    // made by the first write of another value, so the many plain instances (the map's turfs) do not carry them.
    private AtomCold _atom_cold;

    /// <summary>The side object of the rarely set vars, made on first use.</summary>
    internal AtomCold dm_atom_cold => _atom_cold ??= new AtomCold();

    internal sealed class AtomCold : ColdVars
    {
        public object mouse_drop_pointer = ActivePointer;
        public object fingerprintslast;
        public object custom_acid_overlay = null;
        public string light_render_source = "";
        public object chat_color_name;
        public object chat_color;
        public object chat_color_darkened;
        public DmList realized_overlays;
        public DmList realized_underlays;
        public DmList cached_color_filter;
        public atom orbit_target;
        public object cached_blood_emissive = null;
        public string examine_thats = "That's";
        public DmList managed_vis_overlays;
        public object article;
        public object cached_blood_color = null;
        public object post_init_icon_state;
        public object mouse_over_pointer = InactivePointer;
        public object greyscale_config;
        public object greyscale_colors;
        public float infra_luminosity;
        public float receive_ricochet_damage_coeff = 0.33f;
        public float ghost_screentips = FALSE;
        public float buckle_message_cooldown = 0;
        public float light_flags = NONE;
        public float base_pixel_z = 0;
        public float spawn_blacklisted = FALSE;
        public float base_pixel_y = 0;
        public float mouse_drop_zone;
        public float base_pixel_w = 0;
        public float can_astar_pass = CANASTARPASS_DENSITY;
        public float base_pixel_x = 0;
        public float material_modifier = 1;
        public float light_system = COMPLEX_LIGHT;
        public float light_angle = 360;
        public float interaction_flags_mouse_drop = NONE;
        public float interaction_flags_click = NONE;
        public float integrity_failure = 0;
        public string suffix;
        public datum_component_orbiter orbiters;
        public DmList update_overlays_on_z;
        public DmList alternate_appearances;
        public DmList update_on_z;
        public object ai_controller;
        public DmList active_hud_list = null;
        public DmList mergers;
        public datum_forensics forensics = null;
        public datum_storage atom_storage;
        public DmList hud_possible;
        public DmList hud_list = null;
        public object reagents = null;
        public float light_dir = NORTH;
        public float material_flags = 0;
    }
    public DmList material_slots; // tg: code/game/atom/atom_materials.dm:10
    public datum_armor armor; // tg: code/game/atom/atom_defense.dm:6
    public DmList mergers { get => _atom_cold is { } c ? c.mergers : default; set { if (_atom_cold != null || !EqualityComparer<DmList>.Default.Equals(value, default)) dm_atom_cold.mergers = value; } } // tg: code/game/atom/atom_merger.dm:3
    public float material_flags { get => _atom_cold is { } c ? c.material_flags : 0; set { if (_atom_cold != null || !EqualityComparer<float>.Default.Equals(value, 0)) dm_atom_cold.material_flags = value; } } // tg: code/game/atom/atom_materials.dm:6

    public DmList realized_overlays { get => _atom_cold is { } c ? c.realized_overlays : default; set { if (_atom_cold != null || !EqualityComparer<DmList>.Default.Equals(value, default)) dm_atom_cold.realized_overlays = value; } } // tg: code/controllers/subsystem/overlays.dm:142
    public DmList realized_underlays { get => _atom_cold is { } c ? c.realized_underlays : default; set { if (_atom_cold != null || !EqualityComparer<DmList>.Default.Equals(value, default)) dm_atom_cold.realized_underlays = value; } } // tg: code/controllers/subsystem/overlays.dm:145
    public DmList cached_color_filter { get => _atom_cold is { } c ? c.cached_color_filter : default; set { if (_atom_cold != null || !EqualityComparer<DmList>.Default.Equals(value, default)) dm_atom_cold.cached_color_filter = value; } } // tg: code/game/atom/atom_color.dm:19
    public atom orbit_target { get => _atom_cold is { } c ? c.orbit_target : default; set { if (_atom_cold != null || !EqualityComparer<atom>.Default.Equals(value, default)) dm_atom_cold.orbit_target = value; } } // tg: code/game/atom/atom_orbit.dm:3
    public string examine_thats { get => _atom_cold is { } c ? c.examine_thats : "That's"; set { if (_atom_cold != null || !EqualityComparer<string>.Default.Equals(value, "That's")) dm_atom_cold.examine_thats = value; } } // tg: code/game/atom/atom_examine.dm:5
    public object article { get => _atom_cold is { } c ? c.article : default; set { if (_atom_cold != null || !EqualityComparer<object>.Default.Equals(value, default)) dm_atom_cold.article = value; } } // tg: code/game/atom/atom_examine.dm:3
    public float material_modifier { get => _atom_cold is { } c ? c.material_modifier : 1; set { if (_atom_cold != null || !EqualityComparer<float>.Default.Equals(value, 1)) dm_atom_cold.material_modifier = value; } } // tg: code/game/atom/atom_materials.dm:8
}

public partial class turf
{
    // The vars that keep their default on nearly every turf (a field profile of a MetaStation round): they live in TurfCold,
    // made by the first write of another value, so the many plain instances (the map's turfs) do not carry them.
    private TurfCold _turf_cold;

    /// <summary>The side object of the rarely set vars, made on first use.</summary>
    internal TurfCold dm_turf_cold => _turf_cold ??= new TurfCold();

    internal sealed class TurfCold : ColdVars
    {
        public DmList explosion_throw_details;
        public object requires_activation;
        public DmList fixed_underlay;
        public atom_movable_lighting_object lighting_object;
        public object temperature_archived;
        public DmList thermal_conductivities;
        public float lattice_underneath = TRUE;
        public float to_be_destroyed = 0;
        public float max_fire_temperature_sustained = 0;
        public float changing_turf = FALSE;
        public float inherent_explosive_resistance = -1;
        public float archived_cycle = 0;
        public float bullet_sizzle = FALSE;
        public float holodeck_compatible = FALSE;
        public float pathing_pass_method = TURF_PATHING_PASS_DENSITY;
        public mob_oranges_ear assigned_oranges_ear;
        public DmList opacity_sources;
        public DmList blueprint_data;
        public float atmos_supeconductivity = NONE;
    }

}

public partial class turf_open
{
    // The vars that keep their default on nearly every turf_open (a field profile of a MetaStation round): they live in TurfOpenCold,
    // made by the first write of another value, so the many plain instances (the map's turfs) do not carry them.
    private TurfOpenCold _turf_open_cold;

    /// <summary>The side object of the rarely set vars, made on first use.</summary>
    internal TurfOpenCold dm_turf_open_cold => _turf_open_cold ??= new TurfOpenCold();

    internal sealed class TurfOpenCold : ColdVars
    {
        public datum_excited_group excited_group;
        public float damage_pick = 0;
        public float pressure_difference = 0;
        public float pressure_direction = 0;
        public int airflow_vertical;
        public AirWind airflow;
        public bool airflow_rush;
        public float significant_share_ticker = 0;
        public float fire_puff_cooldown = 0;
        public float burnt = FALSE;
        public float smooth_burnt = FALSE;
        public float broken = FALSE;
        public float leave_footprints = FALSE;
        public float excited = FALSE;
        public float smooth_broken = FALSE;
        public DmList dm_dent_decals;
        public obj_effect_hotspot active_hotspot;
        public DmList atmos_overlay_types;
    }

}
