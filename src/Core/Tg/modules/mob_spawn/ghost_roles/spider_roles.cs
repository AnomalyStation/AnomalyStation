// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/ghost_roles/spider_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:1
public partial class obj_structure_spider_eggcluster : obj_structure_spider
{
    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:9
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        pixel_x = base_pixel_x + rand(3, -3);
        pixel_y = base_pixel_y + rand(3, -3);
        return base.Initialize(mapload, __extra);
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:14
    public override object Destroy(float? force = null)
    {
        if (spawner != null)
            QDEL_NULL(ref spawner);
        return base.Destroy(force);
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:19
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        if (spawner != null)
            await spawner.attack_ghost(user);
        return await base.attack_ghost(user);
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:24
    public override async DmTask<object> examine_more(mob user = null)
    {
        object dot = await base.examine_more(user);

        if (istype(user, typeof(mob_living_basic_spider_giant_midwife)))
        {
            float grown = spawner.amount_grown;
            if (grown >= 0 && grown <= 24)
                Dm.append(ref dot, span_info(I18n.T("These eggs look shrunken and dormant.")));
            else if (grown >= 25 && grown <= 49)
                Dm.append(ref dot, span_info(I18n.T("These eggs have begun to move, pulsating, gestating...")));
            else if (grown >= 50 && grown <= 74)
                Dm.append(ref dot, span_info(I18n.T("These eggs are rippling, unseen life stirring beneath its skin.")));
            else if (grown >= 75 && grown <= 99)
                Dm.append(ref dot, span_info(I18n.T("These eggs swell with unseen life. They are almost ready to burst.")));
            else if (grown >= 100)
                Dm.append(ref dot, span_info(I18n.T("These eggs are plump, teeming with life. Any moment now...")));
        }
        return dot;
    }
}

// tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:56
public partial class obj_effect_mob_spawn_ghost_role_spider : obj_effect_mob_spawn_ghost_role
{
    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:95
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        START_PROCESSING(SSobj, this);
        potentialspawns = string_list(potentialspawns) as DmList;
        egg = Dm.@new(cluster_type, get_turf(loc)) as obj_structure_spider_eggcluster;
        egg.spawner = this;
        Waiting.NoSleep(forceMove(egg));
        return dot;
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:103
    public override object Destroy(float? force = null)
    {
        egg = null;
        return base.Destroy(force);
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:107
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        amount_grown += rand(5, 15) * Dm.num(seconds_per_tick);
        if (amount_grown >= 100 && !Dm.truthy(ready))
        {
            ready = TRUE;
            float notify_flags_to_pass = NOTIFY_CATEGORY_NOFLASH;
            if (Dm.truthy(flash_window))
                notify_flags_to_pass = Dm.bitand(notify_flags_to_pass, GHOST_NOTIFY_FLASH_WINDOW);
            notify_ghosts(
                I18n.T("[] is ready to hatch!", this),
                source: this,
                header: "Spider Infestation",
                click_interact: TRUE,
                ignore_key: POLL_IGNORE_SPIDER,
                notify_flags: notify_flags_to_pass);
            STOP_PROCESSING(SSobj, this);
        }
        return null;
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:124
    public override async DmTask<object> Topic(object href = null, DmList href_list = null)
    {
        object dot = await base.Topic(href, href_list);
        if (Dm.truthy(dot))
            return dot;
        if (Dm.truthy(href_list["activate"]))
        {
            mob_dead_observer ghost = usr as mob_dead_observer;
            if (ghost != null)
            {
                await ghost.ManualFollow(this);
                await attack_ghost(ghost);
            }
        }
        return dot;
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:134
    public override object allow_spawn(mob user = null, object silent = null)
    {
        silent ??= FALSE;
        object dot = base.allow_spawn(user, silent);
        if (!Dm.truthy(dot))
            return FALSE;
        if (!Dm.truthy(ready))
        {
            if (!Dm.truthy(silent))
                to_chat(user, span_warning(I18n.T("\\The [] is not ready to hatch yet!", this)));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:144
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        if (isspider(spawned_mob))
            ((mob_living_basic_spider)spawned_mob).directive = directive;
        egg.spawner = null;
        QDEL_NULL(ref egg);
        datum_antagonist_spider spider_antag = Dm.@new(granted_datum, directive) as datum_antagonist_spider;
        Waiting.NoSleep(spawned_mob.mind.add_antag_datum(spider_antag));
    }

    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:201
    public override async DmTask<object> pre_ghost_take(mob_dead_observer user = null)
    {
        object chosen_spider = length(potentialspawns) > 1 ? await get_radial_choice(user) : potentialspawns[1];
        if (chosen_spider == null)
            return FALSE;
        mob_type = chosen_spider as Type;
        return TRUE;
    }

    /// Pick a spider type from a radial menu
    // tg: code/modules/mob_spawn/ghost_roles/spider_roles.dm:209
    public virtual async DmTask<object> get_radial_choice(mob user = null)
    {
        DmList spider_list = Dm.list();
        DmList display_spiders = Dm.list();
        foreach (Type choice in Dm.each<Type>(potentialspawns))
        {
            Type chosen_spiderling = choice;
            Type young_spider = Dm.initial(chosen_spiderling, (mob_living_basic_spider_growing p) => p.grow_as);
            Type spider = Dm.initial(young_spider, (mob_living_basic_spider_growing p) => p.grow_as); // God this is so stupid
            spider_list[Dm.initial(spider, (atom p) => p.name)] = chosen_spiderling;

            datum_radial_menu_choice option = Dm.@new<datum_radial_menu_choice>();
            option.image = image(icon: Dm.initial(spider, (atom p) => p.icon), icon_state: Dm.initial(spider, (atom p) => p.icon_state));

            Type spider_poison = Dm.initial(spider, (mob_living_basic_spider p) => p.poison_type);
            string spider_description = Dm.initial(spider, (mob_living_basic_spider p) => p.menu_description);
            if (Dm.truthy(Dm.initial(spider, (mob_living_basic_spider p) => p.poison_per_bite)))
                spider_description += I18n.T(" [] injection of []u per bite.", Dm.initial(spider_poison, (datum_reagent r) => r.name), Dm.initial(spider, (mob_living_basic_spider p) => p.poison_per_bite));
            else
                spider_description += I18n.T(" Does not inject [].", Dm.initial(spider_poison, (datum_reagent r) => r.name));
            option.info = span_boldnotice(spider_description);

            display_spiders[Dm.initial(spider, (atom p) => p.name)] = option;
        }
        sort_list(display_spiders);

        object chosen_spider = await show_radial_menu(user, egg, display_spiders, radius: 38, require_near: TRUE);
        return chosen_spider == null ? null : spider_list[chosen_spider];
    }
}
