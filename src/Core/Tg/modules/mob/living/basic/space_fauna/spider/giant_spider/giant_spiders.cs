// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_spider_giant_spider_giant_spiders;

namespace Anomaly.Core.Tg;


/**
 * # Giant Spider
 *
 * A mob which can be created by dynamic event, botany, or xenobiology.
 * The basic type is the guard, which is slow but sturdy and outputs good damage.
 * All spiders can produce webbing.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:9
public partial class mob_living_basic_spider_giant : mob_living_basic_spider
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:27
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        grant_actions_by_list(innate_actions);
        return dot;
    }
}

/**
 * ### Ambush Spider
 * A subtype of the giant spider which is slower, stronger and able to sneak into its surroundings to pull pray aggressively.
 * This spider is only slightly slower than a human.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:36
public partial class mob_living_basic_spider_giant_ambush : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:55
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_STRONG_GRABBER, INNATE_TRAIT);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_slow_web)));
        return dot;
    }
}

/**
 * ### Guard Spider
 * A subtype of the giant spider which is similar on every single way,
 * This spider is only slightly slower than a human.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:66
public partial class mob_living_basic_spider_giant_guard : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:84
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }
}

/**
 * ### Hunter Spider
 * A subtype of the giant spider which is faster, has toxin injection, but less health and damage.
 * This spider is only slightly slower than a human.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:93
public partial class mob_living_basic_spider_giant_hunter : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:109
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_fast_web)));
        return dot;
    }
}

/**
 * ### Scout Spider
 * A subtype of the giant spider which is faster, has thermal vision, but less health and damage.
 * This spider is only slightly faster than a human.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:118
public partial class mob_living_basic_spider_giant_scout : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:138
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        return dot;
    }
}

/**
 * ### Nurse Spider
 *
 * A subtype of the giant spider which specializes in support skills.
 * Nurses can place down webbing in a quarter of the time that other species can and can wrap other spiders' wounds, healing them.
 * Note that it cannot heal itself.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:149
public partial class mob_living_basic_spider_giant_nurse : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:168
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_MEDICAL_HUD, INNATE_TRAIT);

        Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
            Dm.named("heal_brute", 10),
            Dm.named("heal_burn", 10),
            Dm.named("heal_time", 2.5f * SECONDS),
            Dm.named("interaction_key", DOAFTER_SOURCE_SPIDER),
            Dm.named("valid_targets_typecache", typecacheof(Dm.list(typeof(mob_living_basic_spider_giant)))),
            Dm.named("action_text", "%SOURCE% begins wrapping the wounds of %TARGET%."),
            Dm.named("complete_text", "%SOURCE% wraps the wounds of %TARGET%.")
        ));

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }
}

/**
 * ### Tangle Spider
 *
 * A subtype of the giant spider which specializes in support skills.
 * Tangle spiders can place down webbing in a quarter of the time that other species plus has an expanded arsenal of traps and web structures to place to benefit the nest.
 * Note that it can heal itself.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:191
public partial class mob_living_basic_spider_giant_tangle : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:219
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));

        Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
            Dm.named("heal_brute", 15),
            Dm.named("heal_burn", 15),
            Dm.named("heal_time", 3 * SECONDS),
            Dm.named("self_targeting", HEALING_TOUCH_SELF_ONLY),
            Dm.named("interaction_key", DOAFTER_SOURCE_SPIDER),
            Dm.named("valid_targets_typecache", typecacheof(Dm.list(typeof(mob_living_basic_spider_growing_young_tangle), typeof(mob_living_basic_spider_giant_tangle)))),
            Dm.named("extra_checks", Dm.@new<datum_callback>(this, nameof(can_mend))),
            Dm.named("action_text", "%SOURCE% begins mending themselves..."),
            Dm.named("complete_text", "%SOURCE%'s wounds mend together.")));
        return dot;
    }

    /// Prevent you from healing other tangle spiders, or healing when on fire
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:237
    public virtual object can_mend(mob_living source = null, mob_living target = null)
    {
        if (Dm.truthy(on_fire))
        {
            balloon_alert(this, I18n.T(Tx.on_fire));
            return FALSE;
        }
        return TRUE;
    }
}

/**
 * ### Spider Tank
 * A subtype of the giant spider, specialized in taking damage.
 * This spider is only slightly slower than a human.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:248
public partial class mob_living_basic_spider_giant_tank : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:264
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        var reflector_web = Dm.@new<datum_action_cooldown_mob_cooldown_lay_web_web_reflector>(this);
        Waiting.NoSleep(reflector_web.Grant(this));

        var passage_web = Dm.@new<datum_action_cooldown_mob_cooldown_lay_web_web_passage>(this);
        Waiting.NoSleep(passage_web.Grant(this));

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_below_average_web)));

        Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
            Dm.named("heal_brute", 50),
            Dm.named("heal_burn", 50),
            Dm.named("heal_time", 5 * SECONDS),
            Dm.named("self_targeting", HEALING_TOUCH_SELF_ONLY),
            Dm.named("interaction_key", DOAFTER_SOURCE_SPIDER),
            Dm.named("valid_targets_typecache", typecacheof(Dm.list(typeof(mob_living_basic_spider_growing_young_tank), typeof(mob_living_basic_spider_giant_tank)))),
            Dm.named("extra_checks", Dm.@new<datum_callback>(this, nameof(can_mend))),
            Dm.named("action_text", "%SOURCE% begins mending themselves..."),
            Dm.named("complete_text", "%SOURCE%'s wounds mend together.")));
        return dot;
    }

    /// Prevent you from healing when on fire
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:287
    public virtual object can_mend(mob_living source = null, mob_living target = null)
    {
        if (Dm.truthy(on_fire))
        {
            balloon_alert(this, I18n.T(Tx.on_fire));
            return FALSE;
        }
        return TRUE;
    }
}

/**
 * ### Spider Breacher
 * A subtype of the giant spider, specialized in breaching and invasion.
 * This spider is only slightly slower than a human.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:298
public partial class mob_living_basic_spider_giant_breacher : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:323
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        var web_solid = Dm.@new<datum_action_cooldown_mob_cooldown_lay_web_solid_web>(this);
        Waiting.NoSleep(web_solid.Grant(this));

        var spiders_warning = Dm.@new<datum_action_cooldown_mob_cooldown_command_spiders_warning_spiders>(this);
        Waiting.NoSleep(spiders_warning.Grant(this));

        Waiting.NoSleep(AddElement(typeof(datum_element_wall_tearer)));
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_below_average_web)));
        return dot;
    }
}

/**
 * ### Tarantula
 *
 * A subtype of the giant spider which specializes in pure strength and staying power.
 * Is slowed down when not on webbing, but can lunge to throw off attackers and possibly to stun them.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:341
public partial class mob_living_basic_spider_giant_tarantula : mob_living_basic_spider_giant
{
    /// Charging ability, kept seperate from innate_actions due to implementation details
    // Declared here because the types tool reads this var as a typepath; the var block below is the generated one, copied.
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:366
    public datum_action_cooldown_mob_cooldown_charge_basic_charge charge;

    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:341
    public mob_living_basic_spider_giant_tarantula()
    {
        name = "tarantula";
        desc = "Furry and black, it makes you shudder to look at it. This one has abyssal red eyes.";
        icon = Dm.resource("icons/mob/simple/arachnoid.dmi");
        icon_state = "tarantula";
        icon_living = "tarantula";
        icon_dead = "tarantula_dead";
        maxHealth = 400;
        health = 400;
        melee_damage_lower = 35;
        melee_damage_upper = 40;
        obj_damage = 100;
        speed = 6;
        player_speed_modifier = -5.5f;
        mob_size = 3;
        gold_core_spawnable = 0;
        web_speed = 0.7f;
        web_type = typeof(datum_action_cooldown_mob_cooldown_lay_web_sealer);
        menu_description = "Tank spider variant with an enormous amount of health and damage, but is very slow when not on webbing. It also has a charge ability to close distance with a target after a small windup.";
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:352
    protected internal override void dm_init_vars()
    {
        base.dm_init_vars();
        physiology = Dm.list(Dm.kv("burn", 1.25f), Dm.kv("stamina", 0)); // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:352
        innate_actions = Dm.list(typeof(datum_action_cooldown_mob_cooldown_charge_basic_charge), typeof(datum_action_cooldown_mob_cooldown_lay_web_solid_web), typeof(datum_action_cooldown_mob_cooldown_lay_web_web_passage)); // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:360
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:368
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        charge = Dm.@new<datum_action_cooldown_mob_cooldown_charge_basic_charge>();
        Waiting.NoSleep(charge.Grant(this));

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_slow_web)));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:375
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref charge);
        return base.Destroy(force);
    }

    /// Lunge if you click something at range
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:380
    public override async DmTask<object> ranged_secondary_attack(atom atom_target = null, object modifiers = null)
    {
        await charge.Trigger(null, null, atom_target);
        return null;
    }
}

/**
 * ### Sergeant Araneus
 *
 * This friendly arachnid hangs out in the HoS office on some space stations. Better trained than an average officer and does not attack except in self-defence.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:583
public partial class mob_living_basic_spider_giant_sgt_araneus : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:594
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_pet_bonus), "chitter"));
        Waiting.NoSleep(AddElement(typeof(datum_element_ai_retaliate)));
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        return dot;
    }
}

/**
 * ### Spider Viper
 *
 * A subtype of the giant spider which specializes in speed and poison.
 * Injects a deadlier toxin than other spiders, moves extremely fast, but has a limited amount of health.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:390
public partial class mob_living_basic_spider_giant_viper : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:411
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_bonus_damage)));
        return dot;
    }
}

/**
 * ### Spider Broodmother
 *
 * A subtype of the giant spider which is the crux of a spider horde, and the way which it grows.
 * Has very little offensive capabilities but can lay eggs at any time to create more basic spiders.
 * After consuming human bodies can lay specialised eggs including more broodmothers.
 * They are also capable of sending messages to all living spiders and setting directives for their children.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:422
public partial class mob_living_basic_spider_giant_midwife : mob_living_basic_spider_giant
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:453
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:555
public partial class mob_living_basic_spider_giant_viper_wizard : mob_living_basic_spider_giant_viper
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/giant_spider/giant_spiders.dm:573
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        return dot;
    }
}
