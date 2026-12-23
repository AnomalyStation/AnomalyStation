// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_space_dragon_dragon_gust;

namespace Anomaly.Core.Tg;

// The whole file: the space dragon's wing buffet. The var block is generated.

/// Rise into the air and slam down, knocking people away. No real cooldown but has escalating endlag if used in quick succession.
// tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:5
public partial class datum_action_cooldown_mob_cooldown_wing_buffet : datum_action_cooldown_mob_cooldown
{
    /// List of traits we apply while the ability is ongoing, stops us from moving around and such
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:31
    private static DmList applied_traits => TgState.Current.datum_action_cooldown_mob_cooldown_wing_buffet__applied_traits ??= Dm.list(
        TRAIT_IMMOBILIZED,
        TRAIT_INCAPACITATED,
        TRAIT_NO_FLOATING_ANIM,
        TRAIT_WING_BUFFET);

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:38
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        RegisterSignal(grant_to, COMSIG_LIVING_LIFE, nameof(on_life));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:42
    public override async DmTask Remove(mob remove_from = null)
    {
        await base.Remove(remove_from);
        deltimer(active_timer);
        UnregisterSignal(remove_from, COMSIG_LIVING_LIFE);
        remove_from.remove_traits((DmList)Dm.add(applied_traits, TRAIT_WING_BUFFET_TIRED), REF(this));
    }

    /// Decay our accumulated additional tiredness
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:49
    [SignalHandler]
    public virtual void on_life(mob_living liver = null, object seconds_per_tick = null)
    {
        if (liver.stat == DEAD)
            return; // not so life now buddy
        additional_endlag = Math.Max(0, additional_endlag - (endlag_decay_per_second * Dm.num(seconds_per_tick)));
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:55
    public override async DmTask<object> Activate(atom target = null)
    {
        begin_sequence();
        StartCooldown();
        return TRUE;
    }

    /// Rise up into the air
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:61
    public virtual void begin_sequence()
    {
        owner.add_traits(applied_traits, REF(this)); // No moving till we're done
        owner.update_appearance(UPDATE_ICON);
        animate(owner, Dm.named("pixel_y", 20), Dm.named("time", windup_time));
        active_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(ground_pound)), windup_time, Dm.bitor(TIMER_DELETE_ME, TIMER_STOPPABLE), file: "code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm", line: 65);
    }

    /// Slam into the ground
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:68
    public virtual async DmTask ground_pound()
    {
        if (QDELETED(owner))
            return;
        owner.pixel_y = 0;
        playsound(owner, Dm.resource("sound/effects/gravhit.ogg"), 100, TRUE);
        foreach (mob_living candidate in Dm.each<mob_living>(view(gust_distance, owner)))
        {
            if (candidate == owner || Dm.truthy(candidate.faction_check_atom(owner)))
                continue;
            owner.visible_message(span_boldwarning(I18n.T(Tx.is_knocked_back_by_the_gust, candidate)));
            to_chat(candidate, span_userdanger(I18n.T(Tx.youre_knocked_back_by_the_gust)));
            float dir_to_target = get_dir(get_turf(owner), get_turf(candidate));
            turf throwtarget = get_edge_target_turf(target as atom, dir_to_target) as turf; // tg's `target` here is the action's own: the dragon
            await candidate.safe_throw_at(throwtarget, range: 10, speed: 1, thrower: owner);
            await candidate.Paralyze(5 * SECONDS);
        }

        float endlag_multiplier = HAS_TRAIT(owner, TRAIT_RIFT_FAILURE) ? exhaustion_multiplier : 1;
        float stun_time = minimum_endlag + (additional_endlag * endlag_multiplier);
        additional_endlag += endlag_per_activation * endlag_multiplier; // double dips, rough
        ADD_TRAIT(owner, TRAIT_WING_BUFFET_TIRED, REF(this));
        owner.update_appearance(UPDATE_ICON);
        active_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(complete_ability)), stun_time, Dm.bitor(TIMER_DELETE_ME, TIMER_STOPPABLE), file: "code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm", line: 88);
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/dragon_gust.dm:90
    public virtual void complete_ability()
    {
        owner.remove_traits((DmList)Dm.add(applied_traits, TRAIT_WING_BUFFET_TIRED), REF(this));
        owner.update_appearance(UPDATE_ICON);
    }
}

public sealed partial class TgState
{
    internal DmList datum_action_cooldown_mob_cooldown_wing_buffet__applied_traits;
}
