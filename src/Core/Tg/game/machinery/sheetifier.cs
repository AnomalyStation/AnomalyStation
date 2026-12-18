// Translated from tgstation (snapshot 1d99bd7f): code/game/machinery/sheetifier.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the Sheet-meister 2000. It takes meat and photos, works for 6.4 seconds with the processing overlay tinted
// by the material, and drops everything it holds as meat or hauntium sheets. The var block is generated (D111).

// tg: code/game/machinery/sheetifier.dm:1
public partial class obj_machinery_sheetifier : obj_machinery
{
    // tg: code/game/machinery/sheetifier.dm:12
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        DmList allowed_mats = typesof(typeof(datum_material_meat));
        Dm.append(ref allowed_mats, typeof(datum_material_hauntium));
        materials = Dm.@new<datum_material_container>(
            this,
            Dm.list(typeof(datum_material_meat), typeof(datum_material_hauntium)),
            SHEET_MATERIAL_AMOUNT * MAX_STACK_SIZE * 2,
            MATCONTAINER_EXAMINE,
            allowed_mats,
            Dm.list(typeof(obj_item_food_meat), typeof(obj_item_photo)),
            Dm.named("container_signals", Dm.list(
                Dm.kv(COMSIG_MATCONTAINER_PRE_USER_INSERT, nameof(obj_machinery_sheetifier.CanInsertMaterials)),
                Dm.kv(COMSIG_MATCONTAINER_ITEM_CONSUMED, nameof(obj_machinery_sheetifier.AfterInsertMaterials)))));
        return dot;
    }

    // tg: code/game/machinery/sheetifier.dm:26
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref materials);
        return base.Destroy(force);
    }

    // tg: code/game/machinery/sheetifier.dm:30
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        object dot = await base.update_overlays(__extra);
        if (Dm.truthy(Dm.bitand(machine_stat, Dm.bitor(BROKEN, NOPOWER))))
            return dot;
        object on_overlay = mutable_appearance(icon, "buttons_on");
        Dm.append(ref dot, on_overlay);
        return dot;
    }

    // tg: code/game/machinery/sheetifier.dm:37
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("base_machine[]", Dm.truthy(busy_processing) ? "_processing" : "");
        return await base.update_icon_state(__extra);
    }

    // tg: code/game/machinery/sheetifier.dm:41
    [SignalHandler]
    public virtual object CanInsertMaterials(object container = null, object held_item = null, object user = null)
    {
        return Dm.truthy(busy_processing) ? MATCONTAINER_BLOCK_INSERT : TRUE;
    }

    // tg: code/game/machinery/sheetifier.dm:46
    public virtual void AfterInsertMaterials(object container = null, object item_inserted = null, object id_inserted = null, object mats_consumed = null, object amount_inserted = null, atom context = null)
    {
        busy_processing = TRUE;
        update_appearance();
        datum_material last_inserted_material = id_inserted as datum_material;
        mutable_appearance processing_overlay = mutable_appearance(icon, "processing") as mutable_appearance;
        processing_overlay.color = last_inserted_material.color;
        Waiting.Detach(flick_overlay_static(processing_overlay, 64)); // set waitfor = FALSE (icons.dm:1173): runs on detached
        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_processing)), 6.4f * SECONDS, file: "code/game/machinery/sheetifier.dm", line: 53);
    }

    // tg: code/game/machinery/sheetifier.dm:55
    public virtual async DmTask finish_processing()
    {
        busy_processing = FALSE;
        update_appearance();
        await materials.retrieve_all(); //Returns all as sheets
        await use_energy(active_power_usage);
    }

    // tg: code/game/machinery/sheetifier.dm:61
    public override async DmTask<object> wrench_act(mob_living user = null, obj_item tool = null)
    {
        await base.wrench_act(user, tool);
        await default_unfasten_wrench(user, tool);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/machinery/sheetifier.dm:66
    public override async DmTask<object> screwdriver_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        return default_deconstruction_screwdriver(user, tool);
    }

    // tg: code/game/machinery/sheetifier.dm:69
    public override async DmTask<object> crowbar_act(mob_living user = null, obj_item tool = null)
    {
        return await default_deconstruction_crowbar(user, tool);
    }
}
