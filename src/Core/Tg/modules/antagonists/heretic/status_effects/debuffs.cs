// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/debuffs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The forced combat (debuffs.dm:1-49), the corrosion curse (debuffs.dm:76-120) and the effects the eldritch paintings apply
// (debuffs.dm:273-411) and the star mark of the Path of Cosmos (debuffs.dm:122-176). The other debuffs wait for their paths.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Forces the mob to attack nearby targets
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:2
public partial class datum_status_effect_forced_combat : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:11
    [DmParams("new_owner", "duration", "num_attacks")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        duration = Dm.num(Dm.arg(__extra, 0) ?? 10 * SECONDS);
        num_attacks = Dm.num(Dm.arg(__extra, 1) ?? INFINITY);
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:16
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object prev_combat_mode = owner.combat_mode;
        owner.set_combat_mode(TRUE);

        // If we're holding a gun, expand the range a bit.
        // Otherwise, just look for adjacent targets
        int search_radius = isgun(owner.get_active_held_item()) ? 3 : 1;

        DmList targets = null;
        foreach (mob_living potential_target in Dm.each<mob_living>(oview(search_radius, owner)))
        {
            if (!will_attack(potential_target))
                continue;
            LAZYADD(ref targets, potential_target);
        }

        if (LAZYLEN(targets) > 0)
        {
            owner.log_message(Dm.text(" attacked someone due to the [] debuff.", id), LOG_ATTACK); //the following attack will log itself
            await owner.ClickOn(pick(targets) as atom);
            num_attacks -= 1;
        }

        owner.set_combat_mode(prev_combat_mode);

        if (num_attacks <= 0)
            qdel(this);
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:40
    public virtual bool will_attack(mob_living friendly = null) => true;
}

// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:43
public partial class datum_status_effect_forced_combat_amok : datum_status_effect_forced_combat
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:48
    public override bool will_attack(mob_living friendly = null) => !IS_HERETIC_OR_MONSTER(friendly);
}

// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:76
public partial class datum_status_effect_corrosion_curse : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:82
    public override DmTask<object> on_apply(params object[] __extra)
    {
        to_chat(owner, span_userdanger(I18n.T("Your body starts to break apart!")));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:86
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        if (owner is not mob_living_carbon_human human_owner)
            return dot;
        // DM's switch takes the first range that holds the roll: 10 is the vomit's, 30 the dizziness', and 11-19 nothing.
        float chance = rand(0, 100);
        if (chance >= 0 && chance <= 10)
            await human_owner.vomit(VOMIT_CATEGORY_DEFAULT);
        else if (chance >= 20 && chance <= 30)
        {
            await human_owner.set_timed_status_effect(100 * SECONDS, typeof(datum_status_effect_dizziness), only_if_higher: TRUE);
            await human_owner.set_timed_status_effect(100 * SECONDS, typeof(datum_status_effect_jitter), only_if_higher: TRUE);
        }
        else if (chance >= 30 && chance <= 40)
            // Don't fully kill liver that's important
            await human_owner.adjust_organ_loss(ORGAN_SLOT_LIVER, 10, 90);
        else if (chance >= 40 && chance <= 50)
            // Don't fully kill heart that's important
            await human_owner.adjust_organ_loss(ORGAN_SLOT_HEART, 10, 90);
        else if (chance >= 50 && chance <= 60)
            // You can fully kill the stomach that's not crucial
            await human_owner.adjust_organ_loss(ORGAN_SLOT_STOMACH, 10);
        else if (chance >= 60 && chance <= 70)
            // Same with eyes
            await human_owner.adjust_organ_loss(ORGAN_SLOT_EYES, 5);
        else if (chance >= 70 && chance <= 80)
            // And same with ears
            await human_owner.adjust_organ_loss(ORGAN_SLOT_EARS, 10);
        else if (chance >= 80 && chance <= 90)
            // But don't fully kill lungs that's usually important
            await human_owner.adjust_organ_loss(ORGAN_SLOT_LUNGS, 10, 90);
        else if (chance >= 90 && chance <= 95)
            // And definitely don't fully kil brains
            await human_owner.adjust_organ_loss(ORGAN_SLOT_BRAIN, 20, 190);
        else if (chance >= 95 && chance <= 100)
            await human_owner.adjust_confusion_up_to(12 * SECONDS, 24 * SECONDS);
        return dot;
    }
}

// Status effects that eldritch paintings apply
//The debug painting status effect. To make sure this isn't applying to heretics.
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:274
public partial class datum_status_effect_eldritch_painting : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:281
    public override DmTask<object> on_apply(params object[] __extra)
    {
        if (IS_HERETIC_OR_MONSTER(owner))
            return DmTask<object>.FromResult(FALSE);
        if (owner is not mob_living_carbon_human)
            return DmTask<object>.FromResult(FALSE);
        if (Dm.truthy(((datum_reagents)owner.reagents).has_reagent(typeof(datum_reagent_water_holywater))))
            return DmTask<object>.FromResult(FALSE);
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:290
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        // having holy water in you halts the effect + makes it expire faster
        // holy watter currently has 0.2 metab rate so 0.2u/s -> 3 seconds is removed per 0.2 units -> 30s per 2 units -> 300s per 20 units -> 40u will cure you
        if (Dm.truthy(((datum_reagents)owner.reagents).has_reagent(typeof(datum_reagent_water_holywater))))
        {
            remove_duration(3 * Dm.num(seconds_between_ticks));
            return null;
        }
        if (HAS_TRAIT(owner, TRAIT_ELDRITCH_PAINTING_EXAMINE))
            return null;
        await on_tick(seconds_between_ticks);
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:300
    public virtual DmTask on_tick(object seconds_between_ticks = null) => DmTask.CompletedTask;
}

//"The Sister and He Who Wept": /obj/structure/sign/painting/eldritch
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:309
public partial class datum_status_effect_eldritch_painting_weeping : datum_status_effect_eldritch_painting
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:314
    public override async DmTask on_tick(object seconds_between_ticks = null)
    {
        if (IS_UNCONSCIOUS(owner))
            return;

        await owner.cause_hallucination(typeof(datum_hallucination_delusion_preset_heretic), "Caused by The Weeping status effect");
        await owner.add_mood_event("eldritch_weeping", typeof(datum_mood_event_eldritch_painting_weeping));
    }
}

//"The First Desire": /obj/structure/sign/painting/eldritch/desire
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:327
public partial class datum_status_effect_eldritch_painting_desire : datum_status_effect_eldritch_painting
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:333
    public override DmTask<object> on_apply(params object[] __extra)
    {
        if (IS_HERETIC_OR_MONSTER(owner))
            return DmTask<object>.FromResult(FALSE);
        if (owner is not mob_living_carbon_human)
            return DmTask<object>.FromResult(FALSE);
        if (HAS_TRAIT(owner, TRAIT_NOHUNGER))
            return DmTask<object>.FromResult(FALSE);

        // Allows them to eat faster, mainly for flavor
        ADD_TRAIT(owner, TRAIT_VORACIOUS, TRAIT_STATUS_EFFECT(id));
        ADD_TRAIT(owner, TRAIT_FLESH_DESIRE, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:346
    public override async DmTask on_tick(object seconds_between_ticks = null)
    {
        // Causes them to need to eat at 10x the normal rate
        await owner.adjust_nutrition(-Dm.num(hunger_rate) * HUNGER_FACTOR);
        if (SPT_PROB(10, seconds_between_ticks))
            to_chat(owner, span_notice(Dm.str(pick(Dm.list(
                I18n.T("You can't stop thinking about raw meat..."),
                I18n.T("You <b>NEED</b> to eat someone."),
                I18n.T("The hunger pangs are back..."),
                I18n.T("You hunger for flesh."),
                I18n.T("You are starving!"))))));
        owner.overeatduration = max(owner.overeatduration - 200 * SECONDS, 0);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:353
    public override async DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_VORACIOUS, TRAIT_STATUS_EFFECT(id));
        REMOVE_TRAIT(owner, TRAIT_FLESH_DESIRE, TRAIT_STATUS_EFFECT(id));
        return await base.on_remove();
    }
}

// "Lady out of gates": /obj/item/wallframe/painting/eldritch/beauty
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:367
public partial class datum_status_effect_eldritch_painting_beauty : datum_status_effect_eldritch_painting
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:374
    public override async DmTask on_tick(object seconds_between_ticks = null)
    {
        if (Dm.truthy(owner.incapacitated))
            return;

        // Scratching code
        var bodypart = owner.get_bodypart(owner.get_random_valid_zone(even_weights: TRUE) as string) as obj_item_bodypart;
        if (bodypart == null || !Dm.truthy(IS_ORGANIC_LIMB(bodypart)) || Dm.truthy(Dm.bitand(bodypart.bodypart_flags, BODYPART_PSEUDOPART)))
            return;
        // Jumpsuits ruin the "perfection" of the body
        var scratcher = (mob_living_carbon_human)owner;
        if (length(scratcher.get_clothing_on_part(bodypart)) == 0)
            return;

        await owner.apply_damage(scratch_damage, BRUTE, bodypart);
        to_chat(owner, span_notice(I18n.T("You scratch furiously at your clothed []!", bodypart.plaintext_zone)));
    }
}

// "Climb over the rusted mountain": /obj/structure/sign/painting/eldritch/rust
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:396
public partial class datum_status_effect_eldritch_painting_rusting : datum_status_effect_eldritch_painting
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:401
    public override async DmTask on_tick(object seconds_between_ticks = null)
    {
        var tile = get_turf(owner) as atom;
        if (tile == null)
            return;

        to_chat(owner, span_notice(I18n.T("You feel the decay...")));
        await tile.rust_heretic_act();
    }
}

// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:122
public partial class datum_status_effect_star_mark : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:142
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        mob_living new_spell_caster = Dm.arg(__extra, 0) as mob_living;
        cosmic_overlay = mutable_appearance(effect_icon, effect_icon_state, BELOW_MOB_LAYER) as mutable_appearance;
        if (new_spell_caster != null)
            spell_caster = WEAKREF(new_spell_caster) as datum_weakref;
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:148
    public override object Destroy(float? force = null)
    {
        qdel(cosmic_overlay);
        cosmic_overlay = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:152
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (isstargazer(owner))
            return FALSE;
        var spell_caster_resolved = spell_caster?.resolve() as mob_living;
        var monster = owner.mind?.has_antag_datum(typeof(datum_antagonist_heretic_monster)) as datum_antagonist_heretic_monster;
        if (spell_caster_resolved != null && monster != null)
        {
            if (monster.master?.current == spell_caster_resolved)
                return FALSE;
        }
        RegisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(update_owner_overlay));
        owner.update_appearance(UPDATE_OVERLAYS);
        return TRUE;
    }

    /// Updates the overlay of the owner
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:165
    [SignalHandler]
    public virtual void update_owner_overlay(atom source = null, DmList overlays = null)
    {
        Dm.append(overlays, cosmic_overlay);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:170
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS);
        owner.update_appearance(UPDATE_OVERLAYS);
        return await base.on_remove();
    }
}

/// Used by moon heretics to make people mad
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:179
public partial class datum_status_effect_moon_converted : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:200
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        moon_insanity_overlay = mutable_appearance(effect_icon, effect_icon_state, ABOVE_MOB_LAYER) as mutable_appearance;
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:204
    public override object Destroy(float? force = null)
    {
        qdel(moon_insanity_overlay);
        moon_insanity_overlay = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:208
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        RegisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE, nameof(on_damaged));
        // Heals them so people who are in crit can have this affect applied on them and still be of some use for the heretic
        float sanity = Dm.num(owner.mob_mood?.sanity);
        await owner.adjust_brute_loss(-150 + sanity);
        await owner.adjust_fire_loss(-150 + sanity);

        to_chat(owner, span_hypnophrase(I18n.T("THE MOON SHOWS YOU THE TRUTH AND THE LIARS WISH TO COVER IT, SLAY THEM ALL!!!")));
        owner.balloon_alert(owner, I18n.T("they lie..THEY ALL LIE!!!"));
        await owner.SetUnconscious(60 * SECONDS, ignore_canstun: FALSE);
        ADD_TRAIT(owner, TRAIT_MUTE, TRAIT_STATUS_EFFECT(id));
        RegisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(update_owner_overlay));
        owner.update_appearance(UPDATE_OVERLAYS);
        await owner.cause_hallucination(typeof(datum_hallucination_delusion_preset_moon), Dm.text("[] status effect", id),
            Dm.named("duration", duration), Dm.named("affects_us", FALSE), Dm.named("affects_others", TRUE));
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:223
    [SignalHandler]
    public virtual void on_damaged(datum source = null, object damage = null, object damagetype = null, params object[] __extra)
    {
        // Stamina damage is funky so we will ignore it
        if (Dm.eq(damagetype, STAMINA))
            return;

        damage_sustained += Dm.num(damage);

        if (damage_sustained < 75)
            return;

        qdel(this);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:237
    [SignalHandler]
    public virtual void update_owner_overlay(atom source = null, DmList overlays = null)
    {
        Dm.append(overlays, moon_insanity_overlay);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:241
    public override async DmTask<object> on_remove()
    {
        // Span warning and unconscious so they realize they aren't evil anymore
        to_chat(owner, span_warning(I18n.T("Your mind is cleared from the effect of the mansus, your alligiences are as they were before")));
        REMOVE_TRAIT(owner, TRAIT_MUTE, TRAIT_STATUS_EFFECT(id));
        await owner.AdjustUnconscious(5 * SECONDS, ignore_canstun: FALSE);
        owner.log_message(Dm.text("[] is no longer insane.", owner), LOG_GAME);
        UnregisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS);
        UnregisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE);
        owner.update_appearance(UPDATE_OVERLAYS);
        return await base.on_remove();
    }
}

// exists to apply sleep and deny adding duplicates
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:254
public partial class datum_status_effect_moon_slept : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:260
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await owner.SetUnconscious(Dm.num(duration) * 0.5f, ignore_canstun: FALSE);
        if (!Dm.truthy(dot))
            owner.balloon_alert(owner, I18n.T("sleep resisted!"));
        to_chat(owner, span_hypnophrase(I18n.T("THE MOON SHOWS YOU THE TRUTH AND THE LIARS WISH TO COVER IT, w-wait no that's not right")));
        owner.balloon_alert(owner, I18n.T("they lie..wait-what are they lying about?"));
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:420
public partial class datum_status_effect_moon_parade : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:435
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        leashed_to = Dm.arg(__extra, 0) as atom;
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:439
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (leashed_to == null)
            return FALSE;
        owner.balloon_alert(owner, I18n.T("you feel unable to move away from the []!", leashed_to));
        leash_component = await owner.AddComponent(typeof(datum_component_leash), leashed_to, Dm.named("distance", 1)) as datum_component_leash;
        RegisterSignal(leashed_to, COMSIG_QDELETING, nameof(delete_self));
        RegisterSignal(owner, COMSIG_MOB_CLIENT_PRE_LIVING_MOVE, nameof(block_move));
        RegisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE, nameof(on_damage_received));
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:449
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        qdel(leash_component);
        leash_component = null;
        UnregisterSignal(owner, Dm.list(COMSIG_MOB_CLIENT_PRE_LIVING_MOVE, COMSIG_MOB_APPLY_DAMAGE));
        if (leashed_to != null)
            UnregisterSignal(leashed_to, COMSIG_QDELETING);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:456
    [SignalHandler]
    public virtual void delete_self(datum source = null)
    {
        qdel(this);
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:460
    [SignalHandler]
    public virtual void on_damage_received(mob attacked = null, object damage_amount = null, object damagetype = null, params object[] __extra)
    {
        if (Dm.eq(damagetype, STAMINA))
            return;
        damage_received += Dm.num(damage_amount);
        if (damage_received >= damage_release_threshold)
        {
            owner.balloon_alert(owner, I18n.T("you are free!"));
            qdel(this);
        }
    }

    // Blocks movement in order to make it appear like the character is transfixed to the projectile and wandering after it
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:471
    [SignalHandler]
    public virtual object block_move(datum source = null)
    {
        return COMSIG_MOB_CLIENT_BLOCK_PRE_LIVING_MOVE;
    }
}

/// The rust wave's cloud over the eyes
// tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:51
public partial class datum_status_effect_cloudstruck : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:61
    [DmParams("new_owner", "duration")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object duration = Dm.arg(__extra, 0) ?? 10 * SECONDS;
        this.duration = Dm.num_or_null(duration);
        if (TgState.Current.datum_status_effect_cloudstruck__mob_overlay == null)
            TgState.Current.datum_status_effect_cloudstruck__mob_overlay = mutable_appearance(Dm.resource("icons/effects/eldritch.dmi"), "cloud_swirl", ABOVE_MOB_LAYER) as mutable_appearance;
        return await base.on_creation(new_owner, Dm.forward(__extra, duration));
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:67
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        owner.add_overlay(TgState.Current.datum_status_effect_cloudstruck__mob_overlay);
        await owner.become_blind(id);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/debuffs.dm:72
    public override async DmTask<object> on_remove()
    {
        owner.cure_blind(id);
        owner.cut_overlay(TgState.Current.datum_status_effect_cloudstruck__mob_overlay);
        return null;
    }
}

public sealed partial class TgState
{
    internal mutable_appearance datum_status_effect_cloudstruck__mob_overlay;
}
