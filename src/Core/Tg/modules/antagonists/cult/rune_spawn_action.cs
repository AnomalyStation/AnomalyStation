// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/rune_spawn_action.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_cult_rune_spawn_action;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/cult/rune_spawn_action.dm:3
public partial class datum_action_innate_cult_create_rune : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/rune_spawn_action.dm:19
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (rune_type == null || cooldown > world.time)
            return FALSE;
        return await base.IsAvailable(feedback ?? FALSE);
    }

    // tg: code/modules/antagonists/cult/rune_spawn_action.dm:24
    public virtual bool turf_check(turf T = null)
    {
        if (T == null)
            return false;
        if (isspaceturf(T))
        {
            to_chat(owner, span_warning(I18n.T(Tx.you_cannot_scribe_runes_in_space)));
            return false;
        }
        if (Dm.locate<obj_effect_rune>(T) != null)
        {
            to_chat(owner, span_cult(I18n.T(Tx.there_is_already_a_rune_here)));
            return false;
        }
        if (!Dm.truthy(is_station_level(T.z)) && !Dm.truthy(is_mining_level(T.z)))
        {
            to_chat(owner, span_warning(I18n.T(Tx.the_veil_is_not_weak_enough_here)));
            return false;
        }
        return true;
    }

    // tg: code/modules/antagonists/cult/rune_spawn_action.dm:39
    public override async DmTask<object> Activate()
    {
        turf T = get_turf(owner);
        if (!turf_check(T))
            return null;
        string chosen_keyword = null;
        if (Dm.truthy(Dm.initial(rune_type, (obj_effect_rune p) => p.req_keyword)))
        {
            chosen_keyword = await tgui_input_text(owner, I18n.T(Tx.enter_a_keyword_for_the_new_rune), I18n.T(Tx.words_of_power), max_length: MAX_NAME_LEN) as string;
            if (string.IsNullOrEmpty(chosen_keyword) || !turf_check(T))
                return null;
        }
        //the outer ring is always the same across all runes
        var R1 = Dm.@new<obj_effect_temp_visual_cult_rune_spawn>(T, scribe_time, rune_color);
        //the rest are not always the same, so we need types for em
        obj_effect_temp_visual_cult_rune_spawn R2 = null;
        if (rune_word_type != null && typeof(obj_effect_temp_visual_cult_rune_spawn).IsAssignableFrom(rune_word_type))
            R2 = Dm.@new(rune_word_type, T, scribe_time, rune_color) as obj_effect_temp_visual_cult_rune_spawn;
        obj_effect_temp_visual_cult_rune_spawn R3 = null;
        if (rune_innerring_type != null && typeof(obj_effect_temp_visual_cult_rune_spawn).IsAssignableFrom(rune_innerring_type))
            R3 = Dm.@new(rune_innerring_type, T, scribe_time, rune_color) as obj_effect_temp_visual_cult_rune_spawn;
        obj_effect_temp_visual_cult_rune_spawn R4 = null;
        if (rune_center_type != null && typeof(obj_effect_temp_visual_cult_rune_spawn).IsAssignableFrom(rune_center_type))
            R4 = Dm.@new(rune_center_type, T, scribe_time, rune_color) as obj_effect_temp_visual_cult_rune_spawn;

        cooldown = base_cooldown + world.time;
        await owner.update_mob_action_buttons();
        _addtimer(Dm.@new<datum_callback>(owner, nameof(mob.update_mob_action_buttons)), base_cooldown + 1, file: "code/modules/antagonists/cult/rune_spawn_action.dm", line: 61);
        DmList mob_health = null;
        if (Dm.truthy(damage_interrupt) && owner is mob_living as_living)
            mob_health = Dm.list(as_living.health);
        float scribe_mod = scribe_time;
        if (T is turf_open_floor_engine_cult)
            scribe_mod *= 0.5f;
        playsound(T, "sound/effects/magic/enter_blood.ogg", 100, FALSE);

        if (Dm.truthy(await do_after(owner, scribe_mod, owner, Dm.truthy(action_interrupt) ? DO_AFTER_CHECK_NEXT_MOVE : NONE,
                extra_checks: mob_health != null ? Dm.@new<datum_callback>(this, nameof(check_health), owner, mob_health) : null)))
        {
            Dm.@new(rune_type, owner.loc, chosen_keyword);
            return null;
        }

        qdel(R1);
        if (R2 != null)
            qdel(R2);
        if (R3 != null)
            qdel(R3);
        if (R4 != null)
            qdel(R4);
        cooldown = 0;
        await owner.update_mob_action_buttons();
        return null;
    }

    // tg: code/modules/antagonists/cult/rune_spawn_action.dm:87
    public virtual object check_health(mob_living user = null, DmList old_health = null)
    {
        if (user.health < Dm.num(old_health[1]))
            return FALSE;

        old_health[1] = user.health;
        return TRUE;
    }
}
