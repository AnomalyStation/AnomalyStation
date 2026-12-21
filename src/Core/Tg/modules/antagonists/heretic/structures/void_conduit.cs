// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/structures/void_conduit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/structures/void_conduit.dm:1
public partial class obj_structure_void_conduit : obj_structure
{
    /// Overlay to apply to the tiles in range of the conduit
    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:10 (static)
    public static image void_overlay => TgState.Current.obj_structure_void_conduit__void_overlay ??= Dm.image(Dm.resource("icons/turf/overlays.dmi"), null, "voidtile");

    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        soundloop = Dm.@new<datum_looping_sound_void_conduit>(this, Dm.named("start_immediately", TRUE));
        timerid = _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), this), 1 * MINUTES, TIMER_STOPPABLE, file: "code/modules/antagonists/heretic/structures/void_conduit.dm", line: 22); // QDEL_IN_STOPPABLE
        START_PROCESSING(SSobj, this);
        build_view_turfs();
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:27
    public virtual void build_view_turfs()
    {
        foreach (turf affected_turf in Dm.each_cast<turf>(overlayed_turfs))
            affected_turf.cut_overlay(void_overlay);
        foreach (turf affected_turf in Dm.each<turf>(view(effect_range, this)))
        {
            if (!isopenturf(affected_turf))
                continue;
            affected_turf.add_overlay(void_overlay);
            Dm.append(overlayed_turfs, affected_turf);
            void_overlay.mouse_opacity = MOUSE_OPACITY_TRANSPARENT;
            void_overlay.alpha = 180;
        }
    }

    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:38
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref soundloop);
        deltimer(timerid);
        STOP_PROCESSING(SSobj, this);
        foreach (turf affected_turf in Dm.each_cast<turf>(overlayed_turfs)) //If the portal is moved, the overlays don't stick around
            affected_turf.cut_overlay(void_overlay);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:46
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        build_view_turfs();
        do_conduit_pulse();
        return null;
    }

    /// Sends out a pulse
    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:51
    public virtual void do_conduit_pulse()
    {
        DmList turfs_to_affect = Dm.list();
        foreach (turf affected_turf in Dm.each<turf>(view(effect_range, loc)))
        {
            object distance = get_dist(loc, affected_turf);
            string key = Dm.text("[]", distance);
            if (!Dm.truthy(turfs_to_affect[key]))
                turfs_to_affect[key] = Dm.list();
            Dm.append(turfs_to_affect[key] as DmList, affected_turf);
        }

        for (int distance = 0; distance <= effect_range; distance++)
        {
            string key = Dm.text("[]", distance);
            if (!Dm.truthy(turfs_to_affect[key]))
                continue;
            _addtimer(Dm.@new<datum_callback>(this, nameof(handle_effects), turfs_to_affect[key]), (1 * SECONDS) * distance, file: "code/modules/antagonists/heretic/structures/void_conduit.dm", line: 61);
        }

        Dm.@new<obj_effect_temp_visual_circle_wave_void_conduit>(get_turf(this));
    }

    /// Applies the effects of the pulse "hitting" something. Freezes non-heretic, destroys airlocks/windows
    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:66
    public virtual async DmTask handle_effects(DmList turfs = null)
    {
        foreach (turf affected_turf in Dm.each_cast<turf>(turfs))
        {
            foreach (atom thing_to_affect in Dm.each<atom>(affected_turf.contents))
            {
                if (thing_to_affect is mob_living affected_mob)
                {
                    if (Dm.truthy(affected_mob.can_block_magic(MAGIC_RESISTANCE)))
                        continue;
                    if (IS_HERETIC_OR_MONSTER(affected_mob) || HAS_TRAIT(affected_mob, TRAIT_MANSUS_TOUCHED))
                        await affected_mob.apply_status_effect(typeof(datum_status_effect_void_conduit));
                    else
                        await affected_mob.apply_status_effect(typeof(datum_status_effect_void_chill), 1);
                }

                if (thing_to_affect is obj_machinery_door || thing_to_affect is obj_structure_door_assembly || thing_to_affect is obj_structure_window || thing_to_affect is obj_structure_grille)
                    await ((obj)thing_to_affect).take_damage(rand(15, 30));
            }
        }
    }
}

// tg: code/modules/antagonists/heretic/structures/void_conduit.dm:93
public partial class datum_status_effect_void_conduit : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:98
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        ADD_TRAIT(owner, TRAIT_RESISTLOWPRESSURE, TRAIT_STATUS_EFFECT(id));
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:102
    public override async DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_RESISTLOWPRESSURE, TRAIT_STATUS_EFFECT(id));
        return await base.on_remove();
    }
}

// tg: code/modules/antagonists/heretic/structures/void_conduit.dm:106
public partial class obj_effect_temp_visual_void_conduit_opening : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/heretic/structures/void_conduit.dm:110
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        transform = new matrix().Scale(0.1f);
        alpha = 0;
        animate(this, Dm.named("time", 5 * SECONDS), Dm.named("transform", new matrix().Scale(1)), Dm.named("alpha", initial_structure_alpha()));
        return dot;
    }

    /// tg reads /obj/structure/void_conduit::alpha, the structure's default.
    private static float initial_structure_alpha() => 255;
}

// tg: code/modules/antagonists/heretic/structures/void_conduit.dm:10  (the type's static void_overlay, rules 7.6)
public sealed partial class TgState
{
    internal image obj_structure_void_conduit__void_overlay;
}
