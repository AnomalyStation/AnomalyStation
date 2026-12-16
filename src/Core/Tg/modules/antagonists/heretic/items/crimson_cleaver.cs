// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/crimson_cleaver.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The whole file: the Crimson Cleaver (its strikes and throws steal life, a hit cleaves the tiles beside its victim, it comes
// back when thrown) and the curse it lays on a heathen who holds it (the cleaver's growing compulsion, from a strange feeling to
// forced combat, with its moods and the blood-red echo particles). The var blocks, the moods and the particles are generated.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:1
public partial class obj_item_knife_butcher_heretic : obj_item_knife_butcher
{
    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_lifesteal_filter();
        if (!Dm.truthy(boomerang_examine))
            boomerang_examine = span_mansus(I18n.T("[]'s blade is curved so subtly, that it may return to your hand when thrown...", this));
        Waiting.NoSleep(AddComponent(typeof(datum_component_boomerang), boomerange_range, FALSE, boomerang_examine));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:26
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!isliving(user))
            return;
        if (IS_HERETIC_OR_MONSTER(user))
            await AddComponent(typeof(datum_component_boomerang), boomerange_range, TRUE, boomerang_examine);
        else
        {
            await AddComponent(typeof(datum_component_boomerang), boomerange_range, FALSE, boomerang_examine);
            await ((mob_living)user).apply_status_effect(typeof(datum_status_effect_crimson_cleaver_curse));
        }
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:36
    public virtual void add_lifesteal_filter()
    {
        add_filter("lifesteal_filter", 1.5f, outline_filter(1.5f, LIGHT_COLOR_BLOOD_MAGIC) as DmList);
        object the_filter = get_filter("lifesteal_filter");
        Dm.animate(the_filter, Dm.named("alpha", 0)); // start at 0 alpha
        Dm.animate(the_filter, Dm.named("alpha", 150), Dm.named("time", 3 * SECONDS), Dm.named("loop", -1), Dm.named("easing", SINE_EASING)); // fade in and out
        Dm.animate(Dm.named("alpha", 50), Dm.named("time", 3 * SECONDS), Dm.named("loop", -1), Dm.named("easing", SINE_EASING));
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:43
    public virtual void remove_lifesteal_filter()
    {
        object the_filter = get_filter("lifesteal_filter");
        Dm.animate(the_filter, Dm.named("alpha", 0), Dm.named("time", 1 * SECONDS), Dm.named("easing", SINE_EASING));
        _addtimer(Dm.@new<datum_callback>(this, nameof(remove_filter), "lifesteal_filter"), 2 * SECONDS, file: "code/modules/antagonists/heretic/items/crimson_cleaver.dm", line: 46);
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:48
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        DotBox<object> dot = new DotBox<object>();
        return Waiting.WaitforFalse(throw_impact__cleaver(hit_atom, throwingdatum, __extra, dot), dot);
    }

    private async DmTask<object> throw_impact__cleaver(atom hit_atom, datum_thrownthing throwingdatum, object[] __extra, DotBox<object> dot)
    {
        dot.Value = base.throw_impact(hit_atom, throwingdatum, __extra);
        mob_living thrower = throwingdatum?.get_thrower() as mob_living;
        if (!isliving(hit_atom) || thrower == null || hit_atom == thrower || !(lifesteal_cd <= world.time)) // !COOLDOWN_FINISHED(src, lifesteal_cd)
            return dot.Value;

        await lifesteal((mob_living)hit_atom, thrower, coefficient: 0.75f, amount: throwforce);
        return dot.Value;
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:56
    public virtual async DmTask lifesteal(mob_living target = null, mob_living user = null, float? coefficient = null, object amount = null)
    {
        float coeff = coefficient ?? 1;
        float amt = Dm.num(amount ?? force);
        if (target == user)
            throw Dm.CRASH(Dm.text("[] attempted to lifesteal from one guy to themselves", type), "code/modules/antagonists/heretic/items/crimson_cleaver.dm", 58);

        // you can brutalize corpses a little bit, but don't go too crazy
        if (target.stat == DEAD && Dm.num(target.get_brute_loss()) > target.maxHealth * 2)
            return;

        if (Dm.truthy(user.can_block_magic(Dm.bitor(MAGIC_RESISTANCE, MAGIC_RESISTANCE_HOLY), charge_cost: coeff < 1 ? 0 : 1)))
        {
            start_lifesteal_cd(6 * SECONDS);
            if (coeff < 1)
            {
                if (IS_HERETIC_OR_MONSTER(user))
                    to_chat(user, span_warning(I18n.T("You fail to unleash the energies within [] - something is suppressing it!", this)));
                else
                    to_chat(user, span_warning(I18n.T("Some evil energy attempts to escape from [], but you suppress it!", this)));
            }
            return;
        }

        if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE, charge_cost: 1)))
        {
            start_lifesteal_cd(8 * SECONDS);
            if (IS_HERETIC_OR_MONSTER(user))
                to_chat(user, span_warning(I18n.T("Your attempt to siphon the life force of [] is resisted!", target)));
            else
                to_chat(user, span_warning(I18n.T("Some evil energy attempts to flow into [], but they resist it!", target)));
            return;
        }

        await user.adjust_brute_loss(-0.5f * coeff * amt);
        await user.adjust_nutrition(0.75f * coeff * amt);
        await target.transfer_blood_to(user, coeff * amt, ignore_low_blood: TRUE, ignore_incompatibility: TRUE, transfer_viruses: FALSE);
        await target.adjust_nutrition(-0.75f * coeff * amt);
        to_chat(target, span_warning(I18n.T("You feel your life force drain away...")));
        Dm.@new(typeof(obj_effect_temp_visual_cleave), get_turf(target));

        foreach (datum_wound active_wound in Dm.each<datum_wound>((user as mob_living_carbon)?.all_wounds))
        {
            if (Dm.truthy(active_wound.blood_flow))
                await active_wound.adjust_blood_flow(-0.1f * coeff * amt);
        }

        start_lifesteal_cd(10 * SECONDS);

        // using the power satiates the curse
        if (!IS_HERETIC_OR_MONSTER(user))
        {
            if (user.has_status_effect(typeof(datum_status_effect_crimson_cleaver_curse)) is datum_status_effect_crimson_cleaver_curse curse)
                curse.curse_timer -= ceil(4 * coeff);
            if (user.mob_mood != null)
            {
                await user.mob_mood.direct_sanity_drain(-0.5f * coeff * amt);
                float sanity = Dm.num(user.mob_mood.sanity);
                if (sanity >= SANITY_CRAZY + 1 && sanity <= SANITY_UNSTABLE)
                    await user.apply_damage(-0.2f * coeff * amt, BRAIN);
                else if (sanity >= SANITY_INSANE + 1 && sanity <= SANITY_CRAZY)
                    await user.apply_damage(-0.4f * coeff * amt, BRAIN);
                else if (sanity == SANITY_INSANE)
                    await user.apply_damage(-0.8f * coeff * amt, BRAIN);
            }
        }
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:107
    public virtual void start_lifesteal_cd(float duration = 10 * SECONDS)
    {
        if (!(lifesteal_cd <= world.time)) // !COOLDOWN_FINISHED(src, lifesteal_cd)
            return; // if cooldown is already running, that's fine, but don't reset it

        lifesteal_cd = world.time + duration; // COOLDOWN_START(src, lifesteal_cd, duration)
        remove_lifesteal_filter();
        _addtimer(Dm.@new<datum_callback>(this, nameof(add_lifesteal_filter)), duration, file: "code/modules/antagonists/heretic/items/crimson_cleaver.dm", line: 113);
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:115
    public override async DmTask afterattack(atom target = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        if (!isliving(target) || !isliving(user) || target == user)
            return;
        mob_living living_target = (mob_living)target;
        mob_living living_user = (mob_living)user;

        bool is_cleaving = Dm.truthy(LAZYACCESS(attack_modifiers, "cleave"));
        if (is_cleaving || lifesteal_cd <= world.time)
            await lifesteal(living_target, living_user, coefficient: is_cleaving ? 0.5f : 1, amount: LAZYACCESS(attack_modifiers, DAMAGE_DONE));

        if (is_cleaving)
            return;

        // attacking satisfies the curse
        if (!IS_HERETIC_OR_MONSTER(user))
        {
            if (living_user.has_status_effect(typeof(datum_status_effect_crimson_cleaver_curse)) is datum_status_effect_crimson_cleaver_curse curse)
                curse.curse_timer -= is_cleaving ? 2 : 1;
        }

        float dir_to_target = Dm.num(get_dir(user, target));
        turf left_turf = get_step(target, turn(dir_to_target, 90));
        turf right_turf = get_step(target, turn(dir_to_target, -90));

        LAZYSET(ref attack_modifiers, "cleave", TRUE);
        if (isopenturf(target.loc))
            await cleave_attack((turf)target.loc, user, modifiers, attack_modifiers, Dm.list(target));
        if (isopenturf(left_turf))
            await cleave_attack(left_turf, user, modifiers, attack_modifiers);
        if (isopenturf(right_turf))
            await cleave_attack(right_turf, user, modifiers, attack_modifiers);
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:142
    public virtual async DmTask cleave_attack(turf cleaving_over = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null, DmList blacklist_targets = null)
    {
        DmList attack_pool = Dm.list();
        // Collect viable mobs
        foreach (mob_living cleaved in Dm.each<mob_living>(cleaving_over.contents))
        {
            if (Dm.num(cleaved.invisibility) > Dm.num(user.see_invisible) || !Dm.truthy(await cleaved.IsReachableBy(user, reach)) || Dm.@in(cleaved, blacklist_targets))
                continue;
            Dm.append(attack_pool, cleaved);
        }
        // Sort by health, most damaged first
        sortTim(attack_pool, "/proc/" + nameof(GlobalProcs.cmp_mob_health));
        // Attack the first valid mob in the pool
        foreach (mob_living cleaved in Dm.each<mob_living>(attack_pool))
        {
            await melee_attack_chain(user, cleaved, modifiers, attack_modifiers);
            return;
        }
    }
}

// tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:156
public partial class datum_status_effect_crimson_cleaver_curse : datum_status_effect
{
    /// The traits the curse's third level gives, and takes back when it fades.
    // tg: the list on_remove and tick each spell out (crimson_cleaver.dm:182, :297, :338)
    private static DmList curse_traits => Dm.list(
        TRAIT_BATON_RESISTANCE,
        TRAIT_DISCOORDINATED_TOOL_USER,
        TRAIT_EASYBLEED,
        TRAIT_FLESH_DESIRE,
        TRAIT_NOGUNS,
        TRAIT_UNNATURAL_RED_GLOWY_EYES,
        TRAIT_VORACIOUS);

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:166
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_MOB_EQUIPPED_ITEM, nameof(on_equipped_item));
        RegisterSignal(owner, COMSIG_MOB_UNEQUIPPED_ITEM, nameof(on_unequipped_item));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:171
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        UnregisterSignal(owner, COMSIG_MOB_EQUIPPED_ITEM);
        UnregisterSignal(owner, COMSIG_MOB_UNEQUIPPED_ITEM);

        foreach (obj_item_knife_butcher_heretic cleaver in Dm.each<obj_item_knife_butcher_heretic>(owner.contents))
            REMOVE_TRAIT(cleaver, TRAIT_NODROP, TRAIT_STATUS_EFFECT(id));

        owner.clear_mood_event(id);
        owner.clear_mood_event(Dm.text("[]_lost", id));
        owner.remove_status_effect(typeof(datum_status_effect_forced_combat));
        owner.remove_traits(curse_traits, TRAIT_STATUS_EFFECT(id));
        if (owner is mob_living_carbon_human human)
            await human.remove_eye_color(EYE_COLOR_CULTLIKE_PRIORITY);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:193
    public override DmTask update_particles()
    {
        if (curse_level < 3)
        {
            qdel(particle_effect); // QDEL_NULL(particle_effect)
            particle_effect = null;
            return DmTask.CompletedTask;
        }

        particle_effect ??= Dm.@new<obj_effect_abstract_particle_holder>(owner, typeof(particles_crimson_curse));
        particle_effect.alpha = 200;
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:201
    [SignalHandler]
    public virtual void on_equipped_item(datum source = null, obj_item equipped = null, params object[] __extra)
    {
        if (equipped is obj_item_knife_butcher_heretic && curse_level >= 3)
            ADD_TRAIT(equipped, TRAIT_NODROP, TRAIT_STATUS_EFFECT(id));

        foreach (obj_item_knife_butcher_heretic cleaver in Dm.each<obj_item_knife_butcher_heretic>(owner.contents))
        {
            if (cleaver != equipped)
                return;
        }

        switch (curse_level)
        {
            case 2:
                to_chat(owner, span_mansus(I18n.T("You feel pleased that the cleaver has returned to your hand.")));
                Waiting.NoSleep(owner.add_mood_event(Dm.text("[]_lost", id), typeof(datum_mood_event_crimson_curse_reunited_low)));
                break;
            case 3:
                to_chat(owner, span_hypnophrase(I18n.T("The cleaver is back! Time to get to work!")));
                Waiting.NoSleep(owner.add_mood_event(Dm.text("[]_lost", id), typeof(datum_mood_event_crimson_curse_reunited_medium)));
                break;
            case 4:
                to_chat(owner, span_hypnophrase(I18n.T("YES! THERE IS STILL BLOOD TO BE SPILT!")));
                Waiting.NoSleep(owner.add_mood_event(Dm.text("[]_lost", id), typeof(datum_mood_event_crimson_curse_reunited_severe)));
                break;
        }
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:224
    [SignalHandler]
    public virtual void on_unequipped_item(datum source = null, obj_item unequipped = null, params object[] __extra)
    {
        if (unequipped is obj_item_knife_butcher_heretic && curse_level >= 3)
            REMOVE_TRAIT(unequipped, TRAIT_NODROP, TRAIT_STATUS_EFFECT(id));

        foreach (obj_item_knife_butcher_heretic cleaver in Dm.each<obj_item_knife_butcher_heretic>(owner.contents))
        {
            if (cleaver != unequipped)
                return;
        }

        switch (curse_level)
        {
            case 2:
                to_chat(owner, span_mansus(I18n.T("You feel reluctant to part with the cleaver.")));
                Waiting.NoSleep(owner.add_mood_event(Dm.text("[]_lost", id), typeof(datum_mood_event_crimson_curse_separated_low)));
                break;
            case 3:
                to_chat(owner, span_hypnophrase(I18n.T("No! The cleaver! How will I satiate myself now?!")));
                Waiting.NoSleep(owner.add_mood_event(Dm.text("[]_lost", id), typeof(datum_mood_event_crimson_curse_separated_medium)));
                break;
            case 4:
                to_chat(owner, span_hypnophrase(I18n.T("MY TOOL! MY WEAPON! IT HAS BEEN WRESTED FROM ME! I MUST HAVE IT BACK!")));
                Waiting.NoSleep(owner.add_mood_event(Dm.text("[]_lost", id), typeof(datum_mood_event_crimson_curse_separated_severe)));
                break;
        }
    }

    // tg: code/modules/antagonists/heretic/items/crimson_cleaver.dm:247
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        float spt = Dm.num(seconds_between_ticks);
        bool curse_ticking = false;
        foreach (obj_item_knife_butcher_heretic cleaver in Dm.each<obj_item_knife_butcher_heretic>(owner.contents))
        {
            // it's clearly mind based, and it's clearly magical, and it's clearly unholy. so everything fits
            if (Dm.truthy(owner.can_block_magic(ALL_MAGIC_RESISTANCE, charge_cost: SPT_PROB(50, seconds_between_ticks) ? 1 : 0)))
                to_chat(owner, span_notice(I18n.T("The cleaver thrums ominously.")));
            else
            {
                curse_timer += spt;
                curse_ticking = true;
            }
        }

        if (!curse_ticking)
        {
            curse_timer -= spt;
            if (curse_timer <= 0)
                qdel(this);
            return null;
        }

        if (curse_timer > 10)
        {
            if (curse_level < 1)
            {
                curse_level = 1;
                to_chat(owner, span_mansus(I18n.T("The cleaver sits firmly in your hand. It feels unnaturally well balanced - it would be a joy to swing.")));
                await owner.add_mood_event(id, typeof(datum_mood_event_crimson_curse_low));
                return null;
            }
        }
        else
        {
            if (curse_level == 1)
            {
                curse_level = 0;
                to_chat(owner, span_mansus(I18n.T("Your mind clears. The cleaver still sits in your hand. It unsettles you.")));
                owner.clear_mood_event(id);
                return null;
            }
        }

        if (curse_timer > 30)
        {
            if (curse_level < 2)
            {
                curse_level = 2;
                to_chat(owner, span_mansus(I18n.T("The cleaver starts to feel heavy in your hand. You feel like bringing it down. Hard.")));
                await owner.add_mood_event(id, typeof(datum_mood_event_crimson_curse_medium));
                return null;
            }
        }
        else
        {
            if (curse_level == 2)
            {
                curse_level = 1;
                to_chat(owner, span_mansus(I18n.T("The cleaver starts to slip from your hand. Your grip is no longer as sure as it was.")));
                owner.clear_mood_event(id);
                return null;
            }
        }

        if (curse_timer > 60)
        {
            if (curse_level < 3)
            {
                curse_level = 3;
                to_chat(owner, span_mansus(I18n.T("The cleaver was made to spill blood and cleave flesh. You grip it with all your life, compelled to fulfill its purpose.")));
                await owner.add_mood_event(id, typeof(datum_mood_event_crimson_curse_severe));
                // tg adds the no-drop trait to the curse itself here, not to the cleaver (crimson_cleaver.dm:294); the cleaver is
                // clamped when it is next equipped (on_equipped_item)
                foreach (obj_item_knife_butcher_heretic cleaver in Dm.each<obj_item_knife_butcher_heretic>(owner.contents))
                    ADD_TRAIT(this, TRAIT_NODROP, TRAIT_STATUS_EFFECT(id));

                owner.add_traits(curse_traits, TRAIT_STATUS_EFFECT(id));
                if (owner is mob_living_carbon_human human)
                    await human.add_eye_color(BLOODCULT_EYE, EYE_COLOR_CULTLIKE_PRIORITY);
                curse_timer += 10; // little buffer
                await update_particles();
                return null;
            }

            if (SPT_PROB(30, seconds_between_ticks))
            {
                await owner.adjust_nutrition(-10 * HUNGER_FACTOR);
                owner.overeatduration = max(owner.overeatduration - 200 * SECONDS, 0);
                if (prob(33))
                {
                    to_chat(owner, span_notice(Dm.str(pick(
                        I18n.T("The cleaver yearns to cut."),
                        I18n.T("The hunger pangs are back..."),
                        I18n.T("You can't stop thinking about meat..."),
                        I18n.T("You hunger for flesh.")))));
                }
            }
            if (SPT_PROB(10, seconds_between_ticks))
                await owner.adjust_hallucinations_up_to(6 * SECONDS, 60 * SECONDS);
            if (SPT_PROB(20, seconds_between_ticks))
            {
                await owner.adjust_jitter_up_to(4 * SECONDS, 30 * SECONDS);
                await owner.adjust_staggered_up_to(2 * SECONDS, 10 * SECONDS);
            }
            if (SPT_PROB(20, seconds_between_ticks))
                await owner.adjust_eye_blur_up_to(2 * SECONDS, 30 * SECONDS);
        }
        else
        {
            if (curse_level == 3)
            {
                curse_level = 2;
                to_chat(owner, span_mansus(I18n.T("The cleaver's compulsions fade. Your fingers unclench from the hilt.")));
                owner.clear_mood_event(id);
                foreach (obj_item_knife_butcher_heretic cleaver in Dm.each<obj_item_knife_butcher_heretic>(owner.contents))
                    REMOVE_TRAIT(this, TRAIT_NODROP, TRAIT_STATUS_EFFECT(id));

                owner.remove_status_effect(typeof(datum_status_effect_eldritch_painting_desire));
                owner.remove_traits(curse_traits, TRAIT_STATUS_EFFECT(id));
                if (owner is mob_living_carbon_human human)
                    await human.remove_eye_color(EYE_COLOR_CULTLIKE_PRIORITY);
                await update_particles();
                return null;
            }
        }

        if (curse_timer > 120)
        {
            if (curse_level < 4)
            {
                curse_level = 4;
                to_chat(owner, span_mansus(I18n.T("The cleaver is an extension of you. It is a tool to rend flesh from bone. You are a tool to rend flesh from bone.")));
                to_chat(owner, span_hypnophrase(I18n.T("Swing it. Swing it now.")));
                await owner.add_mood_event(id, typeof(datum_mood_event_crimson_curse_extreme));
                await owner.apply_status_effect(typeof(datum_status_effect_forced_combat), INFINITY);
                curse_timer += 20; // medium buffer
                return null;
            }
        }
        else
        {
            if (curse_level == 4)
            {
                curse_level = 3;
                to_chat(owner, span_mansus(I18n.T("You return to your senses. Or have you truly? The cleaver is still in your hands.")));
                owner.clear_mood_event(id);
                owner.remove_status_effect(typeof(datum_status_effect_forced_combat));
                return null;
            }
        }
        return null;
    }
}
