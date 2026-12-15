// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/changeling/flesh_spider.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * Spider-esque mob summoned by changelings. Exclusively player-controlled.
 * An independent hit-and-run antagonist which can make webs and heals itself if left undamaged for a few seconds.
 * Not a spider subtype because it keeps getting hit by unrelated balance changes intended for the Giant Spiders gamemode.
 */
// tg: code/modules/mob/living/basic/space_fauna/changeling/flesh_spider.dm:6
public partial class mob_living_basic_flesh_spider : mob_living_basic
{
    // tg: code/modules/mob/living/basic/space_fauna/changeling/flesh_spider.dm:48
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_WEB_SURFER, INNATE_TRAIT);
        Waiting.NoSleep(AddElement(typeof(datum_element_cliff_walking)));
        Waiting.NoSleep(AddElement(typeof(datum_element_footstep), FOOTSTEP_MOB_CLAW));
        Waiting.NoSleep(AddElement(typeof(datum_element_venomous), typeof(datum_reagent_toxin_hunterspider), 5, Dm.named("injection_flags", INJECT_CHECK_PENETRATE_THICK)));
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_fast_web)));
        Waiting.NoSleep(AddElement(typeof(datum_element_nerfed_pulling), GLOB.typecache_general_bad_things_to_easily_move));
        Waiting.NoSleep(AddElement(typeof(datum_element_prevent_attacking_of_types), GLOB.typecache_general_bad_hostile_attack_targets, "this tastes awful!"));
        Waiting.NoSleep(AddComponent(typeof(datum_component_blood_walk),
            Dm.named("blood_type", typeof(obj_effect_decal_cleanable_blood_bubblegum)),
            Dm.named("blood_spawn_chance", 5)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_regenerator),
            Dm.named("regeneration_delay", 3 * SECONDS),
            Dm.named("brute_per_second", maxHealth / 6),
            Dm.named("outline_colour", COLOR_PINK)));

        DmList innate_actions = TgState.Current.mob_living_basic_flesh_spider__Initialize__innate_actions ??= Dm.list(
            Dm.kv(typeof(datum_action_cooldown_mob_cooldown_lay_web), BB_SPIDER_WEB_ACTION),
            Dm.kv(typeof(datum_action_cooldown_mob_cooldown_lay_web_sticky_web), null),
            Dm.kv(typeof(datum_action_cooldown_mob_cooldown_lay_web_web_spikes), null));
        grant_actions_by_list(innate_actions);
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mob/living/basic/space_fauna/changeling/flesh_spider.dm:69  Initialize's var/static/list/innate_actions (rules 10.6)
    internal DmList mob_living_basic_flesh_spider__Initialize__innate_actions;
}
