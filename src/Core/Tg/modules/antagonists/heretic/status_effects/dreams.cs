// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/dreams.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_status_effects_dreams;

namespace Anomaly.Core.Tg;

// The whole file: a heretic (and whoever drinks the Mansus' drink) dreams of the station's machinery as seen from an unused
// influence. The var blocks are generated (D111).

// tg: code/modules/antagonists/heretic/status_effects/dreams.dm:1
public partial class datum_status_effect_grouped_heretic_dreams
{
    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:9
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_PRE_DREAMING, nameof(add_heretic_dream));
        RegisterSignal(owner, COMSIG_START_DREAMING, nameof(start_heretic_dream));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:14
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        UnregisterSignal(owner, COMSIG_PRE_DREAMING);
        UnregisterSignal(owner, COMSIG_START_DREAMING);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:19
    [SignalHandler]
    public virtual void add_heretic_dream(mob_living dreamer = null, DmList dream_pool = null)
    {
        if (!(dreaming_cooldown <= world.time)) // COOLDOWN_FINISHED, inline (rules 11.1 (a))
            return;

        atom dream_center = get_dream_center(dreamer);
        if (dream_center == null)
            return;

        dream_pool[Dm.@new<datum_dream_heretic>(dream_center)] = 200;
    }

    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:30
    [SignalHandler]
    public virtual void start_heretic_dream(mob_living dreamer = null, datum_dream current_dream = null)
    {
        if (current_dream is not datum_dream_heretic)
            return;
        float fatigue = Dm.num(Dm.initial(typeof(datum_mood_event_mansus_dream_fatigue), (datum_mood_event p) => p.timeout));
        dreaming_cooldown = world.time + fatigue; // COOLDOWN_START, inline
        Waiting.Detach(dreamer.add_mood_event("mansus_dream_fatigue", typeof(datum_mood_event_mansus_dream_fatigue)));
    }

    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:37
    public virtual atom get_dream_center(mob_living dreamer)
    {
        // Select a random influence as the center of the dream
        if (Dm.length(GLOB.reality_smash_track.smashes) > 0)
            return pick(GLOB.reality_smash_track.smashes) as atom;

        // If there are no influences, either don't trigger the dream (if we are a heretic) or pick a completely random locale (if we aren't)
        if (IS_HERETIC(dreamer))
            return null;

        return get_safe_random_station_turf_equal_weight();
    }
}

/// Heretics can see dreams about random machinery from the perspective of a random unused influence
// tg: code/modules/antagonists/heretic/status_effects/dreams.dm:51
public partial class datum_dream_heretic
{
    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:59  var/static/list/what_you_cant_see
    public static DmList what_you_cant_see => TgState.Current.datum_dream_heretic__what_you_cant_see ??= typecacheof(Dm.list(
        // Underfloor stuff and default wallmounts
        typeof(obj_item_radio_intercom),
        typeof(obj_structure_cable),
        typeof(obj_structure_disposalpipe_segment),
        typeof(obj_machinery_atmospherics_pipe_smart_manifold4w),
        typeof(obj_machinery_atmospherics_components_unary_vent_scrubber),
        typeof(obj_machinery_atmospherics_components_unary_vent_pump),
        typeof(obj_machinery_duct),
        typeof(obj_machinery_navbeacon),
        typeof(obj_machinery_power_terminal),
        typeof(obj_machinery_power_apc),
        typeof(obj_machinery_light_switch),
        typeof(obj_machinery_light),
        typeof(obj_machinery_camera),
        typeof(obj_machinery_door_firedoor),
        typeof(obj_machinery_firealarm),
        typeof(obj_machinery_airalarm),
        typeof(obj_structure_window_fulltile),
        typeof(obj_structure_window_reinforced_fulltile))) as DmList;

    /// Cached list of allowed typecaches for each type in what_you_can_see
    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:80  var/static/list/allowed_typecaches_by_root_type
    public static DmList allowed_typecaches_by_root_type
    {
        get => TgState.Current.datum_dream_heretic__allowed_typecaches_by_root_type;
        set => TgState.Current.datum_dream_heretic__allowed_typecaches_by_root_type = value;
    }

    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:82
    [DmParams("dream_center")]
    public override async DmTask New(params object[] __extra)
    {
        dream_center = Dm.arg(__extra, 0) as atom;
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:85
    public override object GenerateDream(mob_living_carbon dreamer = null)
    {
        DmList dot = Dm.list();
        Dm.append(dot, I18n.T(Tx.you_wander_through_the_forest_of_mansus));
        Dm.append(dot, I18n.T(Tx.there_is_a) + Dm.str(pick(I18n.T(Tx.pond), I18n.T(Tx.well), I18n.T(Tx.lake), I18n.T(Tx.puddle), I18n.T(Tx.stream), I18n.T(Tx.spring), I18n.T(Tx.brook), I18n.T(Tx.marsh))));

        if (allowed_typecaches_by_root_type == null)
        {
            allowed_typecaches_by_root_type = Dm.list();
            foreach (object type in Dm.each<object>(what_you_can_see))
                allowed_typecaches_by_root_type[type] = Dm.sub(typecacheof(type), what_you_cant_see);
        }

        DmList all_objects = oview(dream_view_range, dream_center);
        bool something_found = false;
        foreach (object object_type in Dm.each<object>(allowed_typecaches_by_root_type))
        {
            DmList filtered_objects = typecache_filter_list(all_objects, allowed_typecaches_by_root_type[object_type] as DmList) as DmList;
            if (filtered_objects.len > 0)
            {
                if (!something_found)
                {
                    Dm.append(dot, I18n.T(Tx.its_waters_reflect));
                    something_found = true;
                }
                var found_object = pick(filtered_objects) as obj;
                Dm.append(dot, Dm.initial(found_object, (obj p) => p.name));
            }
        }
        if (!something_found)
            Dm.append(dot, pick(I18n.T(Tx.its_pitch_black), I18n.T(Tx.ihe_reflections_are_vague), I18n.T(Tx.you_stroll_aimlessly)));
        else
            Dm.append(dot, I18n.T(Tx.the_images_fade_in_the_ripples));
        Dm.append(dot, I18n.T(Tx.you_feel_exhausted));
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:59  var/static/list/what_you_cant_see
    internal DmList datum_dream_heretic__what_you_cant_see;
    // tg: code/modules/antagonists/heretic/status_effects/dreams.dm:80  var/static/list/allowed_typecaches_by_root_type
    internal DmList datum_dream_heretic__allowed_typecaches_by_root_type;
}
