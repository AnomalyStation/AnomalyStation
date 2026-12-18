// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/turtle/turtle_ability.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the grown turtle's tree abilities. Each use pulses six times, three seconds apart, over the plants
// (and, for the pest killer, the vermin) within five tiles, drawing a coloured wave from the turtle each pulse.

// tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:4
public partial class datum_action_cooldown_mob_cooldown_turtle_tree : datum_action_cooldown_mob_cooldown
{
    private const float WARP_ANIMATE_TIME = 0.35f * SECONDS;

    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:22
    public override async DmTask<object> Activate(atom target = null)
    {
        object dot = await base.Activate(target);
        warp = Dm.@new<atom_movable_warp_effect_turtle_field>(owner);
        RegisterSignal(warp, COMSIG_QDELETING, nameof(remove_warp));
        warp.alpha = 0;
        Dm.append(owner.vis_contents, warp);

        for (int index = 0; index <= maximum_intervals; index++)
            _addtimer(Dm.@new<datum_callback>(this, nameof(tree_effect)), time_between_intervals * index, file: "code/modules/mob/living/basic/turtle/turtle_ability.dm", line: 30);

        Dm.animate(warp, Dm.named("transform", Dm.@new<matrix>()), Dm.named("alpha", Dm.initial(warp, (atom_movable_warp_effect_turtle_field p) => p.alpha)), Dm.named("time", WARP_ANIMATE_TIME));
        _addtimer(Dm.@new<datum_callback>(this, nameof(warp_extinguish)), time_between_intervals * maximum_intervals + 3 * SECONDS, file: "code/modules/mob/living/basic/turtle/turtle_ability.dm", line: 33);
        return dot;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:35
    public virtual void warp_extinguish()
    {
        if (QDELETED(warp))
            return;
        Dm.animate(warp, Dm.named("alpha", 0), Dm.named("time", WARP_ANIMATE_TIME));
        _addtimer(Dm.@new<datum_callback>(this, nameof(remove_warp)), WARP_ANIMATE_TIME, file: "code/modules/mob/living/basic/turtle/turtle_ability.dm", line: 39);
    }

    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:41
    [SignalHandler]
    public virtual void remove_warp()
    {
        UnregisterSignal(warp, COMSIG_QDELETING);
        warp = null;
    }

    ///effect we apply on our trees
    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:48
    public virtual object tree_effect()
    {
        return pre_effect_apply();
    }

    ///things we should check for before applying our effects
    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:53
    public virtual object pre_effect_apply()
    {
        if (QDELETED(owner) || owner.stat == DEAD)
            return FALSE;
        object tree_effect = Dm.@new(effect_path);
        Dm.append(owner.vis_contents, tree_effect);
        return TRUE;
    }
}

///healer tree, heals nearby plants by small amounts
// tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:61
public partial class datum_action_cooldown_mob_cooldown_turtle_tree_healer : datum_action_cooldown_mob_cooldown_turtle_tree
{
    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:66
    public override object tree_effect()
    {
        object dot = base.tree_effect();
        if (!Dm.truthy(dot))
            return dot;
        foreach (obj_machinery_hydroponics hydro in Dm.each<obj_machinery_hydroponics>(oview(tree_range, owner)))
        {
            if (hydro.myseed == null)
                continue;
            hydro.adjust_plant_health(heal_amount);
        }
        return dot;
    }
}

///killer tree, kills plant's pests and weeds, aswell as nearby vermin
// tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:76
public partial class datum_action_cooldown_mob_cooldown_turtle_tree_killer : datum_action_cooldown_mob_cooldown_turtle_tree
{
    ///type of vermin our field affects
    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:81
    private static DmList vermin_mob_targets => TgState.Current.datum_action_cooldown_mob_cooldown_turtle_tree_killer__vermin_mob_targets ??= typecacheof(Dm.list(
        typeof(mob_living_basic_cockroach),
        typeof(mob_living_basic_mouse_rat))) as DmList;

    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:88
    public override object tree_effect()
    {
        object dot = base.tree_effect();
        if (!Dm.truthy(dot))
            return dot;

        foreach (atom possible_target in Dm.each<atom>(oview(tree_range, owner)))
        {
            if (Dm.truthy(is_type_in_typecache(possible_target, vermin_mob_targets)))
            {
                mob_living living_target = possible_target as mob_living;
                Waiting.NoSleep(living_target.apply_damage(vermin_damage_amount));
                continue;
            }

            if (possible_target is not obj_machinery_hydroponics hydro)
                continue;

            if (hydro.myseed == null)
                continue;
            hydro.set_weedlevel(Dm.num(hydro.weedlevel) - weed_level_reduce);
        }
        return dot;
    }
}

///mutator tree, mutates nearby plants!
// tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:109
public partial class datum_action_cooldown_mob_cooldown_turtle_tree_mutator : datum_action_cooldown_mob_cooldown_turtle_tree
{
    // tg: code/modules/mob/living/basic/turtle/turtle_ability.dm:114
    public override object tree_effect()
    {
        object dot = base.tree_effect();
        if (!Dm.truthy(dot))
            return dot;
        foreach (obj_machinery_hydroponics hydro in Dm.each<obj_machinery_hydroponics>(oview(tree_range, owner)))
            hydro.myseed?.adjust_instability(mutator_boost);
        return dot;
    }
}

// rules 10.6: the static vars above, made on first use
public sealed partial class TgState
{
    internal DmList datum_action_cooldown_mob_cooldown_turtle_tree_killer__vermin_mob_targets;
}
