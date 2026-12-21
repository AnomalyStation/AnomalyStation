// Translated from tgstation (snapshot 1d99bd7f): code/datums/status_effects/buffs/cult_halo.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Adds the cult halo effect vfx to the mob (instantly/after a delay)
// tg: code/datums/status_effects/buffs/cult_halo.dm:2
public partial class datum_status_effect_cult_halo : datum_status_effect
{
    // tg: code/datums/status_effects/buffs/cult_halo.dm:12
    [DmParams("new_owner", "initial_delay")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object initial_delay = Dm.arg(__extra, 0) ?? 20 * SECONDS;
        halo_start = world.time + Dm.num(initial_delay); // COOLDOWN_START(src, halo_start, initial_delay)
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/datums/status_effects/buffs/cult_halo.dm:16
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        RegisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(add_halo));
        if (halo_start <= world.time) // COOLDOWN_FINISHED
            await refresh_halo();
        else
            _addtimer(Dm.@new<datum_callback>(this, nameof(refresh_halo)), Math.Max(0, halo_start - world.time), TIMER_DELETE_ME, file: "code/datums/status_effects/buffs/cult_halo.dm", line: 21);
        return TRUE;
    }

    // tg: code/datums/status_effects/buffs/cult_halo.dm:24
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS);
        owner.update_appearance(UPDATE_OVERLAYS);
        REMOVE_TRAIT(owner, TRAIT_CULT_HALO, TRAIT_STATUS_EFFECT(id));
        halo_overlay = null;
        return TRUE;
    }

    // tg: code/datums/status_effects/buffs/cult_halo.dm:31
    public virtual async DmTask refresh_halo()
    {
        halo_start = 0; // COOLDOWN_RESET
        ADD_TRAIT(owner, TRAIT_CULT_HALO, TRAIT_STATUS_EFFECT(id));
        owner.update_appearance(UPDATE_OVERLAYS);
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(owner), owner.dir);
    }

    // tg: code/datums/status_effects/buffs/cult_halo.dm:37
    public virtual void add_halo(datum source = null, DmList overlay_list = null)
    {
        if (halo_start > world.time) // !COOLDOWN_FINISHED
            return;

        halo_overlay ??= mutable_appearance(Dm.resource("icons/mob/effects/halo.dmi"), Dm.text("halo[]", rand(1, 6)), -HALO_LAYER) as mutable_appearance;
        halo_overlay.pixel_z = 0;
        halo_overlay.pixel_w = 0;
        if (ishuman(owner))
        {
            var human_parent = (mob_living_carbon_human)owner;
            human_parent.apply_height(halo_overlay, UPPER_BODY);

            var human_head = human_parent.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
            human_head?.worn_head_offset?.apply_offset(halo_overlay);
        }

        Dm.append(ref overlay_list, halo_overlay);
    }
}
