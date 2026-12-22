// Translated from tgstation (snapshot 1d99bd7f): code/modules/procedural_mapping/mapGenerators/repair.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/procedural_mapping/mapGenerators/repair.dm:2
public partial class datum_map_generator_module_bottom_layer_repair_floor_plasteel : datum_map_generator_module_bottom_layer
{
    // tg: code/modules/procedural_mapping/mapGenerators/repair.dm:6
    public override async DmTask<object> place(turf T = null)
    {
        if (isclosedturf(T) && !Dm.truthy(ignore_wall))
            return FALSE;
        return await base.place(T);
    }
}

// tg: code/modules/procedural_mapping/mapGenerators/repair.dm:19
public partial class datum_map_generator_module_reload_station_map : datum_map_generator_module
{
    // tg: code/modules/procedural_mapping/mapGenerators/repair.dm:19  (set waitfor = FALSE: its caller detaches it)
    public override async DmTask generate()
    {
        if (mother is not datum_map_generator_repair_reload_station_map mother1)
            return;
        GLOB.reloading_map = TRUE;
        // This is kind of finicky on multi-Z maps but the reader would need to be
        // changed to allow Z cropping and that's a mess
        float z_offset = Dm.num(SSmapping.station_start);
        DmList bounds = null;
        foreach (object path in Dm.each(SSmapping.current_map.GetFullMapPaths()))
        {
            var parsed = await load_map(
                Dm.file(Dm.str(path)),
                1,
                1,
                z_offset,
                no_changeturf: FALSE,
                crop_map: TRUE,
                x_lower: mother1.x_low,
                y_lower: mother1.y_low,
                x_upper: mother1.x_high,
                y_upper: mother1.y_high) as datum_parsed_map;
            bounds = parsed?.bounds;
            z_offset += Dm.num(bounds[MAP_MAXZ]) - Dm.num(bounds[MAP_MINZ]) + 1;
        }

        DmList atmos_machines = Dm.list();
        DmList cables = Dm.list();
        DmList atoms = Dm.list();

        require_area_resort();

        DmList generation_turfs = block(
            Dm.num(bounds[MAP_MINX]), Dm.num(bounds[MAP_MINY]), Dm.num(SSmapping.station_start),
            Dm.num(bounds[MAP_MAXX]), Dm.num(bounds[MAP_MAXY]), z_offset - 1);
        foreach (turf gen_turf in Dm.each<turf>(generation_turfs))
        {
            Dm.append(atoms, gen_turf);
            foreach (atom atom in Dm.each<atom>(gen_turf))
            {
                Dm.append(atoms, atom);
                if (atom is obj_structure_cable)
                {
                    Dm.append(cables, atom);
                    continue;
                }
                if (atom is obj_machinery_atmospherics)
                    Dm.append(atmos_machines, atom);
            }
        }

        SSatoms.InitializeAtoms(atoms);
        SSmachines.setup_template_powernets(cables);
        SSair.setup_template_machinery(atmos_machines);
        GLOB.reloading_map = FALSE;
    }
}

// tg: code/modules/procedural_mapping/mapGenerators/repair.dm:88
public partial class datum_map_generator_repair_reload_station_map : datum_map_generator_repair
{
    // tg: code/modules/procedural_mapping/mapGenerators/repair.dm:106
    public override object defineRegion(turf Start = null, turf End = null, object replace = null)
    {
        object dot = base.defineRegion(Start, End, replace);
        if (!Dm.truthy(is_station_level(Start.z)) || !Dm.truthy(is_station_level(End.z)))
            return dot;
        x_low = MathF.Min(Start.x, End.x);
        y_low = MathF.Min(Start.y, End.y);
        x_high = MathF.Max(Start.x, End.x);
        y_high = MathF.Max(Start.y, End.y);
        z = Dm.num(SSmapping.station_start);
        return dot;
    }

    // tg: code/modules/procedural_mapping/mapGenerators/repair.dm:118
    public override void generate()
    {
        loader ??= Dm.@new<datum_map_generator_module_reload_station_map>();
        if (Dm.truthy(cleanload))
            base.generate(); //Trigger mass deletion.
        Dm.combine(ref modules, Dm.list(loader));
        syncModules();
        Waiting.Detach(loader.generate());
    }
}

public partial class datum_controller_global_vars
{
    // tg: code/modules/procedural_mapping/mapGenerators/repair.dm:116  GLOBAL_VAR_INIT(reloading_map, FALSE)
    public float reloading_map;

    public virtual void InitGlobalreloading_map()
    {
        reloading_map = FALSE;
        Dm.append(ref gvars_datum_init_order, "reloading_map");
    }
}
