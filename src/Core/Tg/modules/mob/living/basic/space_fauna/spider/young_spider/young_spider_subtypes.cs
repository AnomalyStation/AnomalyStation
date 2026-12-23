// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_spider_young_spider_young_spider_subtypes;

namespace Anomaly.Core.Tg;

/// Will differentiate into the base giant spider (known colloquially as the "guard" spider).
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:4
public partial class mob_living_basic_spider_growing_young_guard : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:14
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }
}

/// Will differentiate into the "ambush" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:20
public partial class mob_living_basic_spider_growing_young_ambush : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:33
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(Dm.@new<datum_action_cooldown_mob_cooldown_sneak_spider>(this).Grant(this)); // GRANT_ACTION
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_slow_web)));
        return dot;
    }
}

/// Will differentiate into the "scout" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:40
public partial class mob_living_basic_spider_growing_young_scout : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:56
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        return dot;
    }
}

// tg's young_spider_subtypes.dm:75 defines the base young spider's Initialize a second time (meant for the hunter, a tg slip kept
// as it runs: every young spider walks webs fast, then its own subtype's web_walker is added after it).
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider.dm:8
public partial class mob_living_basic_spider_growing_young : mob_living_basic_spider_growing
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:75
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = Initialize__d0(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_fast_web)));
        return dot;
    }
}

/// Will differentiate into the "nurse" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:81
public partial class mob_living_basic_spider_growing_young_nurse : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:96
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_MEDICAL_HUD, INNATE_TRAIT);

        Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
            Dm.named("heal_brute", 15),
            Dm.named("heal_burn", 15),
            Dm.named("interaction_key", DOAFTER_SOURCE_SPIDER),
            Dm.named("valid_targets_typecache", typecacheof(Dm.list(typeof(mob_living_basic_spider_giant)))),
            Dm.named("action_text", "%SOURCE% begins wrapping the wounds of %TARGET%."),
            Dm.named("complete_text", "%SOURCE% wraps the wounds of %TARGET%.")));

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }
}

/// Will differentiate into the "tangle" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:112
public partial class mob_living_basic_spider_growing_young_tangle : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:129
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
            Dm.named("heal_brute", 10),
            Dm.named("heal_burn", 10),
            Dm.named("heal_time", 3 * SECONDS),
            Dm.named("self_targeting", HEALING_TOUCH_SELF_ONLY),
            Dm.named("interaction_key", DOAFTER_SOURCE_SPIDER),
            Dm.named("valid_targets_typecache", typecacheof(Dm.list(typeof(mob_living_basic_spider_growing_young_tangle), typeof(mob_living_basic_spider_giant_tangle)))),
            Dm.named("extra_checks", Dm.@new<datum_callback>(this, nameof(can_mend))),
            Dm.named("action_text", "%SOURCE% begins mending themselves..."),
            Dm.named("complete_text", "%SOURCE%'s wounds mend together.")));

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }

    /// Prevent you from healing other tangle spiders, or healing when on fire
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:146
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

/// Will differentiate into the "tank" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:154
public partial class mob_living_basic_spider_growing_young_tank : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:168
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
            Dm.named("heal_brute", 5),
            Dm.named("heal_burn", 5),
            Dm.named("heal_time", 2 * SECONDS),
            Dm.named("self_targeting", HEALING_TOUCH_SELF_ONLY),
            Dm.named("interaction_key", DOAFTER_SOURCE_SPIDER),
            Dm.named("valid_targets_typecache", typecacheof(Dm.list(typeof(mob_living_basic_spider_growing_young_tank), typeof(mob_living_basic_spider_giant_tank)))),
            Dm.named("extra_checks", Dm.@new<datum_callback>(this, nameof(can_mend))),
            Dm.named("action_text", "%SOURCE% begins mending themselves..."),
            Dm.named("complete_text", "%SOURCE%'s wounds mend together.")));

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_below_average_web)));
        return dot;
    }

    /// Prevent you from healing when on fire
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:185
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

/// Will differentiate into the "breacher" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:192
public partial class mob_living_basic_spider_growing_young_breacher : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:205
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_below_average_web)));
        return dot;
    }
}

/// Will differentiate into the "midwife" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:211
public partial class mob_living_basic_spider_growing_young_midwife : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:226
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_average_web)));
        return dot;
    }
}

/// Will differentiate into the "tarantula" giant spider.
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:248
public partial class mob_living_basic_spider_growing_young_tarantula : mob_living_basic_spider_growing_young
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider_subtypes.dm:262
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_slow_web)));
        return dot;
    }
}
