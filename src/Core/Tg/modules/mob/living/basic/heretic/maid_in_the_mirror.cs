// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_heretic_maid_in_the_mirror;

namespace Anomaly.Core.Tg;

public partial class mob_living_basic_heretic_summon_maid_in_the_mirror
{
    // tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:28  var/static/list/antiquated_names
    public static ref DmList antiquated_names => ref TgState.Current.mob_living_basic_heretic_summon_maid_in_the_mirror__antiquated_names;
}

public sealed partial class TgState
{
    internal DmList mob_living_basic_heretic_summon_maid_in_the_mirror__antiquated_names;
}

// Scout and assassin who can appear and disappear from glass surfaces. Damaged by being examined.
// tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:3
public partial class mob_living_basic_heretic_summon_maid_in_the_mirror : mob_living_basic_heretic_summon
{
    // tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:31
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        DmList loot = Dm.list(
            typeof(obj_effect_decal_cleanable_ash),
            typeof(obj_item_clothing_suit_armor_vest),
            typeof(obj_item_organ_lungs),
            typeof(obj_item_shard));
        Waiting.NoSleep(AddElement(typeof(datum_element_death_drops), loot));
        Waiting.NoSleep(Dm.@new<datum_action_cooldown_spell_jaunt_mirror_walk>(this).Grant(this)); // GRANT_ACTION
        ADD_TRAIT(this, TRAIT_UNHITTABLE_BY_LASERS, INNATE_TRAIT);

        if (!Dm.truthy(length(antiquated_names)))
            antiquated_names = GLOB.mirror_maid_names.Copy();

        antiquated_name = pick_n_take(antiquated_names);
        name = I18n.Kept(Tx.mirror_maid, antiquated_name);
        real_name = name;
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:50
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        get_turf(this).TakeTemperature(-40); // Spooky
        return await base.death(gibbed, __extra);
    }

    // Examining them will harm them, on a cooldown.
    // tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:56
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (!Dm.truthy(harmed_by_examine) || user == this || user.stat == DEAD || !isliving(user) || IS_HERETIC_OR_MONSTER(user))
            return dot;

        string user_ref = Dm.str(REF(user));
        if (Dm.@in(user_ref, recent_examiner_refs))
            return dot;

        // If we have health, we take some damage
        if (health > (maxHealth * 0.02f))
        {
            visible_message(
                span_warning(I18n.T(Tx.seems_to_fade_in_and_out_slightly, this)),
                span_userdanger(I18n.T(Tx.s_gaze_pierces_your_every_being, user)));

            Dm.append(ref recent_examiner_refs, user_ref);
            await apply_damage(maxHealth * 0.02f); // 2% of health for being examined
            playsound(this, Dm.resource("sound/effects/ghost2.ogg"), 40, TRUE);
            _addtimer(Dm.@new<datum_callback>(this, nameof(clear_recent_examiner), user_ref), recent_examine_damage_cooldown, TIMER_DELETE_ME, file: "code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm", line: 76);
            Dm.animate(this, Dm.named("alpha", 120), Dm.named("time", 0.5f * SECONDS), Dm.named("easing", ELASTIC_EASING), Dm.named("loop", 2), Dm.named("flags", ANIMATION_PARALLEL));
            Dm.animate(Dm.named("alpha", 255), Dm.named("time", 0.5f * SECONDS), Dm.named("easing", ELASTIC_EASING));
        }
        // Examined on low enough health it dies straight up
        else
        {
            visible_message(
                span_danger(I18n.T(Tx.vanishes_from_existence, this)),
                span_userdanger(I18n.T(Tx.s_gaze_shatters_your_form_destroying_you, user)));
            await death();
        }
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:88
    public virtual void clear_recent_examiner(object mob_ref = null)
    {
        if (!Dm.@in(mob_ref, recent_examiner_refs))
            return;

        recent_examiner_refs.Remove(mob_ref);
        Waiting.NoSleep(heal_overall_damage(5));
    }

    // tg: code/modules/mob/living/basic/heretic/maid_in_the_mirror.dm:95
    public override async DmTask<object> melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        object dot = await base.melee_attack(target, modifiers, ignore_cooldown);
        if (!Dm.truthy(dot) || target is not mob_living living_target)
            return dot;
        await living_target.apply_status_effect(typeof(datum_status_effect_void_chill), 1);
        return dot;
    }
}
