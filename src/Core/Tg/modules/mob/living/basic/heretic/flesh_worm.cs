// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/flesh_worm.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_heretic_flesh_worm;

namespace Anomaly.Core.Tg;

// What if we took a linked list... But made it a mob?
/// The "Terror of the Night" / Armsy, a large worm made of multiple bodyparts that occupies multiple tiles
// tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:7
public partial class mob_living_basic_heretic_summon_armsy : mob_living_basic_heretic_summon
{
    /// Armsy starts to look a bit funky if he's shorter than this
    const float MINIMUM_ARMSY_LENGTH = 2;

    /*
     * Arguments
     * * spawn_bodyparts - whether we spawn additional armsy bodies until we reach length.
     * * worm_length - the length of the worm we're creating. Below 2 doesn't work very well.
     */
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:34
    [DmParams("mapload", "spawn_bodyparts", "worm_length")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object spawn_bodyparts = Dm.arg(__extra, 0) ?? TRUE;
        object worm_length = Dm.arg(__extra, 1) ?? 6;
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_wall_smasher), ENVIRONMENT_SMASH_RWALLS));
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_amputating_limbs),
            Dm.named("surgery_time", 0f),
            Dm.named("surgery_verb", "tears"),
            Dm.named("minimum_stat", STABLE),
            Dm.named("snip_chance", 10f),
            Dm.named("target_zones", GLOB.arm_zones)));
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_blood_walk),
            Dm.named("blood_type", typeof(obj_effect_decal_cleanable_blood_tracks)),
            Dm.named("target_dir_change", TRUE)));

        if (Dm.truthy(spawn_bodyparts))
            build_tail(Dm.num(worm_length));
        return dot;
    }

    // We are a vessel of otherworldly destruction, we bring our gravity with us
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:55
    public override object has_gravity(turf gravity_turf = null) => TRUE;

    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:58
    public override object can_be_pulled(object user = null, object force = null) => FALSE; // The component does this but not on the head. We don't want the head to be pulled either.

    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:61
    public virtual void build_tail(float worm_length = 0)
    {
        worm_length = max(worm_length, MINIMUM_ARMSY_LENGTH);
        // Sets the hp of the head to be exactly the (length * hp), so the head is de facto the hardest to destroy.
        maxHealth = worm_length * maxHealth;
        health = maxHealth;

        Waiting.NoSleep(AddComponent(typeof(datum_component_mob_chain), Dm.named("vary_icon_state", TRUE))); // We're the front

        var prev = this;
        for (float i = 1; i <= worm_length; i++)
            prev = new_segment(prev);
        update_appearance(UPDATE_ICON_STATE);
    }

    /// Grows a new segment behind the passed mob
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:74
    public virtual mob_living_basic_heretic_summon_armsy new_segment(mob_living_basic_heretic_summon_armsy behind = null)
    {
        var segment = (mob_living_basic_heretic_summon_armsy)Dm.@new(type, drop_location(), FALSE);
        ADD_TRAIT(segment, TRAIT_PERMANENTLY_MORTAL, INNATE_TRAIT);
        Waiting.NoSleep(segment.AddComponent(typeof(datum_component_mob_chain), Dm.named("front", behind), Dm.named("vary_icon_state", TRUE)));
        behind.register_behind(segment);
        return segment;
    }

    /// Record that we got another guy on our ass
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:81
    public virtual void register_behind(mob_living tail = null)
    {
        if (back != null) // Shouldn't happen but just in case
            UnregisterSignal(back, COMSIG_QDELETING);
        back = tail as mob_living_basic_heretic_summon_armsy;
        update_appearance(UPDATE_ICON_STATE);
        if (back != null)
            RegisterSignal(back, COMSIG_QDELETING, nameof(tail_deleted));
    }

    /// When our tail is gone stop holding a reference to it
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:90
    [SignalHandler]
    public virtual void tail_deleted()
    {
        register_behind(null);
    }

    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:94
    public override async DmTask<object> melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        if (!(target is obj_item_bodypart_arm))
            return await base.melee_attack(target, modifiers, ignore_cooldown);
        visible_message(span_warning(I18n.T(Tx.devours, this, target)));
        playsound(this, "sound/effects/magic/demon_consume.ogg", 50, TRUE);
        qdel(target);
        on_arm_eaten();
        return null;
    }

    /*
     * Handle healing our chain.
     * Eating arms off the ground heals us, and if we eat enough arms while above a certain health threshold we get longer!
     */
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:107
    public virtual void on_arm_eaten()
    {
        if (back != null)
        {
            back.on_arm_eaten();
            return;
        }

        Waiting.NoSleep(adjust_brute_loss(-maxHealth * 0.5f, FALSE));
        Waiting.NoSleep(adjust_fire_loss(-maxHealth * 0.5f, FALSE));

        if (health < maxHealth * 0.8f)
            return;

        current_stacks++;
        if (current_stacks < stacks_to_grow)
            return;

        visible_message(span_boldwarning(I18n.T(Tx.flexes_and_expands, this)));
        current_stacks = 0;
        new_segment(this);
    }

    /*
     * Recursively get the length of our chain.
     */
    // tg: code/modules/mob/living/basic/heretic/flesh_worm.dm:130
    public virtual float get_length()
    {
        float dot = 1;
        if (back == null)
            return dot;
        dot += back.get_length();
        return dot;
    }
}
