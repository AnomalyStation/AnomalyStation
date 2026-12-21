// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/rust_construction.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/rust_construction.dm:1
public partial class datum_action_cooldown_spell_pointed_rust_construction : datum_action_cooldown_spell_pointed
{
    /**
     * Overrides 'aim assist' because we always want to hit just the turf we clicked on.
     */
    // tg: code/modules/antagonists/heretic/magic/rust_construction.dm:27
    public override object aim_assist__proc(mob_living clicker = null, atom target = null)
    {
        return get_turf(target);
    }

    // tg: code/modules/antagonists/heretic/magic/rust_construction.dm:30
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        if (!isturf(cast_on))
        {
            cast_on.balloon_alert(owner, I18n.T("not a wall or floor!"));
            return FALSE;
        }

        if (!HAS_TRAIT(cast_on, TRAIT_RUSTY))
        {
            if (owner != null)
                cast_on.balloon_alert(owner, I18n.T("not rusted!"));
            return FALSE;
        }

        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_construction.dm:42
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (!isliving(owner))
            return dot;

        var living_owner = (mob_living)owner;
        invocation = span_danger(I18n.T("<b>[]</b> drags [] hand[] upwards as a wall of rust rises out of []!", owner, owner.p_their(), living_owner.usable_hands == 1 ? "" : "s", cast_on));
        invocation_self_message = span_notice(I18n.T("You drag [] upwards as a wall of rust rises out of [].", living_owner.usable_hands == 1 ? "a hand" : "your hands", cast_on));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_construction.dm:52
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        var target_turf = (turf)cast_on;
        string rises_message = I18n.T("rises out of []", target_turf);

        // If we casted at a wall we'll try to rust it. In the case of an enchanted wall it'll deconstruct it
        if (isclosedturf(target_turf))
        {
            target_turf.visible_message(span_warning(I18n.T("The [] quakes as the rust causes it to crumble!", target_turf)));
            var owner_living = owner as mob_living;
            if (owner_living != null)
                await owner_living.do_rust_heretic_act(target_turf);
            // ref transfers to floor
            target_turf.Shake(shake_interval: 0.1f * SECONDS, duration: 0.5f * SECONDS);
            // which we need to re-rust
            if (owner_living != null)
                await owner_living.do_rust_heretic_act(target_turf);
            playsound(target_turf, Dm.resource("sound/effects/bang.ogg"), 50, TRUE);
            return dot;
        }

        var new_wall = await target_turf.place_on_top(typeof(turf_closed_wall)) as turf_closed_wall;
        if (new_wall == null)
            return dot;

        playsound(new_wall, Dm.resource("sound/effects/constructform.ogg"), 50, TRUE);
        await new_wall.rust_heretic_act();
        new_wall.name = I18n.T("enchanted []", new_wall.name);
        await new_wall.AddComponent(typeof(datum_component_torn_wall));
        new_wall.hardness = 60;
        new_wall.sheet_amount = 0;
        new_wall.girder_type = null;

        // I wanted to do a cool animation of a wall raising from the ground
        // but I guess a fading filter will have to do for now as walls have 0 depth (currently)
        // damn though with 3/4ths walls this'll look sick just imagine it
        new_wall.add_filter("rust_wall", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", "#85be299c"), Dm.kv("size", 2)));
        _addtimer(Dm.@new<datum_callback>(this, nameof(fade_wall_filter), new_wall), filter_duration * 0.5f, file: "code/modules/antagonists/heretic/magic/rust_construction.dm", line: 85);
        _addtimer(Dm.@new<datum_callback>(this, nameof(remove_wall_filter), new_wall), filter_duration, file: "code/modules/antagonists/heretic/magic/rust_construction.dm", line: 86);

        bool message_shown = false;
        foreach (mob_living living_mob in Dm.each<mob_living>(target_turf))
        {
            message_shown = true;
            if (IS_HERETIC_OR_MONSTER(living_mob) || living_mob == owner)
            {
                living_mob.visible_message(
                    span_warning(I18n.T("A [] [] and pushes along []!", new_wall, rises_message, living_mob)),
                    span_notice(I18n.T("A [] [] beneath your feet and pushes you along!", new_wall, rises_message)));
            }
            else
            {
                living_mob.visible_message(
                    span_warning(I18n.T("A [] [] and slams into []!", new_wall, rises_message, living_mob)),
                    span_userdanger(I18n.T("A [] [] beneath your feet and slams into you!", new_wall, rises_message)));
                await living_mob.apply_damage(10, BRUTE, wound_bonus: 10);
                await living_mob.Knockdown(5 * SECONDS);
            }
            living_mob.SpinAnimation(5, 1);

            // If we're a multiz map send them to the next floor
            var above_us = get_step_multiz(target_turf, UP) as turf;
            if (above_us != null)
            {
                await living_mob.forceMove(above_us);
                continue;
            }

            // If we're not throw them to a nearby (open) turf
            var turfs_by_us = get_adjacent_open_turfs(target_turf) as DmList;
            // If there is no side by us, hardstun them
            if (turfs_by_us == null || turfs_by_us.Count == 0)
            {
                await living_mob.Paralyze(5 * SECONDS);
                continue;
            }

            // If there's an open turf throw them to the side
            await living_mob.throw_at((atom)pick(turfs_by_us), 1, 3, thrower: owner, spin: FALSE);
        }

        if (!message_shown)
            new_wall.visible_message(span_warning(I18n.T("A [] []!", new_wall, rises_message)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_construction.dm:122
    public virtual void fade_wall_filter(turf_closed wall = null)
    {
        if (QDELETED(wall))
            return;

        object rust_filter = wall.get_filter("rust_wall");
        if (rust_filter == null)
            return;

        animate(rust_filter, Dm.named("alpha", 0), Dm.named("time", filter_duration * (9f / 20f)));
    }

    // tg: code/modules/antagonists/heretic/magic/rust_construction.dm:131
    public virtual void remove_wall_filter(turf_closed wall = null)
    {
        if (QDELETED(wall))
            return;

        wall.remove_filter("rust_wall");
    }
}
