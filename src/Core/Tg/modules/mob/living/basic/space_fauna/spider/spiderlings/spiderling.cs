// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/spiderlings/spiderling.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * # Spiderlings
 *
 * Baby spiders that are generated through a variety of means (like botany for instance).
 * Able to vent-crawl and eventually grow into a full fledged giant spider.
 *
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/spiderlings/spiderling.dm:8
public partial class mob_living_basic_spider_growing_spiderling : mob_living_basic_spider_growing
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spiderlings/spiderling.dm:29
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        // random placement since we're pretty small and to make the swarming component actually look like it's doing something when we have a buncha these fuckers
        pixel_x = rand(6, -6);
        pixel_y = rand(6, -6);

        add_overlay(image(icon: this.icon, icon_state: "spiderling_click_underlay", layer: BELOW_MOB_LAYER));

        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        Waiting.NoSleep(AddComponent(typeof(datum_component_swarming)));
        Waiting.NoSleep(AddElement(typeof(datum_element_footstep), FOOTSTEP_MOB_CLAW, 0.2f)); // they're small but you can hear 'em
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_spiderling_web)));
        Waiting.NoSleep(AddElement(typeof(datum_element_ai_retaliate)));
        Waiting.NoSleep(AddElement(typeof(datum_element_web_walker), typeof(datum_movespeed_modifier_fast_web)));

        // keep in mind we have infinite range (the entire pipenet is our playground, it's just a matter of random choice as to where we end up) so lower and upper both have their gives and takes.
        // but, also remember the more time we aren't in a vent, the more susceptible we are to dying to anything and everything.
        // also remember we can't evolve if we're in a vent. lots to keep in mind when you set these variables.
        datum_ai_controller controller = ai_controller as datum_ai_controller;
        controller.set_blackboard_key(BB_LOWER_VENT_TIME_LIMIT, rand(9, 11) * SECONDS);
        controller.set_blackboard_key(BB_UPPER_VENT_TIME_LIMIT, rand(12, 14) * SECONDS);
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spiderlings/spiderling.dm:50
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        if (isturf(get_turf(loc)) && (Dm.truthy(Dm.bitand(basic_mob_flags, DEL_ON_DEATH)) || Dm.truthy(gibbed)))
        {
            obj_item_food_spiderling dead_spider = Dm.@new<obj_item_food_spiderling>(loc); // mmm yummy
            dead_spider.name = name;
            dead_spider.icon_state = icon_dead;
        }

        return await base.death(gibbed, __extra);
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spiderlings/spiderling.dm:58
    public override async DmTask<object> start_pulling(atom_movable pulled_atom = null, object state = null, object force = null, float? supress_message = null) // we're TOO FUCKING SMALL
    {
        return null;
    }
}
