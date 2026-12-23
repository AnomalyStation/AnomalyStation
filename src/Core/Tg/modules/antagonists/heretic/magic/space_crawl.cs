// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/space_crawl.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The whole file: Space Phase, the heretic's jaunt in and out of space or a low-pressure outdoor turf, with the space hands that
// keep the phased heretic from holding anything. The var blocks are generated.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_space_crawl;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/space_crawl.dm:8
public partial class datum_action_cooldown_spell_jaunt_space_crawl : datum_action_cooldown_spell_jaunt
{
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:1  #define SPACE_PHASING "space-phasing"
    public const string SPACE_PHASING = "space-phasing";

    /// List of traits that are added to the heretic while in space phase jaunt
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:24 (var/static/list: constant, so a fresh list each read)
    public static DmList jaunting_traits => Dm.list(TRAIT_RESISTLOWPRESSURE, TRAIT_RESISTCOLD, TRAIT_NOBREATH);

    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:26
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        RegisterSignal(grant_to, COMSIG_MOVABLE_MOVED, nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:30
    public override async DmTask Remove(mob remove_from = null)
    {
        await base.Remove(remove_from);
        UnregisterSignal(remove_from, COMSIG_MOVABLE_MOVED);
    }

    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:34
    public override async DmTask<object> can_cast_spell(float? feedback = null)
    {
        feedback ??= TRUE;
        // we may loose the focus during jaunt, so you need to be always able to exit on a valid turf
        if (is_jaunting(owner) && is_valid_turf())
            return TRUE;
        object dot = await base.can_cast_spell(feedback);
        if (!Dm.truthy(dot))
            return FALSE;
        if (is_valid_turf())
            return TRUE;
        if (Dm.truthy(feedback))
            to_chat(owner, span_warning(I18n.T(Tx.you_must_stand_in_space_or_an)));
        return FALSE;
    }

    // do not check if we have a focus if we're already jaunting
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:49
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        if (is_jaunting(owner) && is_valid_turf())
            return NONE;
        return await base.before_cast(cast_on);
    }

    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:54
    public virtual bool is_valid_turf()
    {
        turf my_turf = get_turf(owner);
        area my_area = get_area(owner) as area;
        return isspaceturf(my_turf) || (isopenturf(my_turf) && my_area != null && Dm.truthy(my_area.outdoors) && Dm.truthy(lavaland_equipment_pressure_check(my_turf)));
    }

    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:59
    public override async DmTask<object> cast(atom cast_on_atom = null)
    {
        mob_living cast_on = (mob_living)cast_on_atom;
        object dot = await base.cast(cast_on);
        // Should always return something because we checked that in can_cast_spell before arriving here
        turf our_turf = get_turf(cast_on);
        await do_spacecrawl(our_turf, cast_on);
        return dot;
    }

    /// Attempts to enter or exit the passed space or misc turf. Returns TRUE if we successfully entered or exited said turf.
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:69
    public virtual async DmTask<object> do_spacecrawl(turf our_turf = null, mob_living jaunter = null)
    {
        object dot;
        if (is_jaunting(jaunter))
            dot = await try_exit_jaunt(our_turf, jaunter);
        else
            dot = await try_enter_jaunt(our_turf, jaunter);

        if (!Dm.truthy(dot))
        {
            await reset_spell_cooldown();
            to_chat(jaunter, span_warning(I18n.T(Tx.you_are_unable_to_space_crawl)));
        }
        return dot;
    }

    /// Attempts to enter the passed space or misc turfs.
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:82
    public virtual async DmTask<object> try_enter_jaunt(turf our_turf = null, mob_living jaunter = null)
    {
        // Begin the jaunt
        ADD_TRAIT(jaunter, TRAIT_NO_TRANSFORM, REF(this));
        obj_effect_dummy_phased_mob holder = await enter_jaunt(jaunter, our_turf) as obj_effect_dummy_phased_mob;
        if (holder == null)
        {
            REMOVE_TRAIT(jaunter, TRAIT_NO_TRANSFORM, REF(this));
            return FALSE;
        }

        RegisterSignal(holder, COMSIG_MOVABLE_MOVED, nameof(update_status_on_signal));
        if (iscarbon(jaunter))
        {
            await jaunter.drop_all_held_items();
            // Give them some space hands to prevent them from doing things
            var left_hand = Dm.@new<obj_item_space_crawl>(jaunter);
            var right_hand = Dm.@new<obj_item_space_crawl>(jaunter);
            left_hand.icon_state = "spacehand_right"; // Icons swapped intentionally..
            right_hand.icon_state = "spacehand_left"; // ..because perspective, or something
            await jaunter.put_in_hands(left_hand);
            await jaunter.put_in_hands(right_hand);
        }

        jaunter.add_traits(jaunting_traits, SPACE_PHASING);
        playsound(our_turf, Dm.resource("sound/effects/magic/cosmic_energy.ogg"), 50, TRUE, -1);
        our_turf.visible_message(span_warning(I18n.T(Tx.sinks_into, jaunter, our_turf)));
        Dm.@new(typeof(obj_effect_temp_visual_space_explosion), our_turf);
        jaunter.extinguish_mob();

        REMOVE_TRAIT(jaunter, TRAIT_NO_TRANSFORM, REF(this));
        return TRUE;
    }

    /// Attempts to Exit the passed space or misc turf.
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:113
    public virtual async DmTask<object> try_exit_jaunt(turf our_turf = null, mob_living jaunter = null, float? force = null)
    {
        if (!Dm.truthy(force ?? FALSE) && HAS_TRAIT_FROM(jaunter, TRAIT_NO_TRANSFORM, REF(this)))
        {
            to_chat(jaunter, span_warning(I18n.T(Tx.you_cannot_exit_yet)));
            return FALSE;
        }

        if (!Dm.truthy(await exit_jaunt(jaunter, our_turf)))
            return FALSE;
        jaunter.remove_traits(jaunting_traits, SPACE_PHASING);
        our_turf.visible_message(span_boldwarning(I18n.T(Tx.rises_out_of, jaunter, our_turf)));
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:124
    [SignalHandler]
    public override void on_jaunt_exited(obj_effect_dummy_phased_mob jaunt = null, mob_living unjaunter = null)
    {
        UnregisterSignal(jaunt, COMSIG_MOVABLE_MOVED);
        playsound(get_turf(unjaunter), Dm.resource("sound/effects/magic/cosmic_energy.ogg"), 50, TRUE, -1);
        Dm.@new(typeof(obj_effect_temp_visual_space_explosion), get_turf(unjaunter));
        if (iscarbon(unjaunter))
        {
            foreach (obj_item_space_crawl space_hand in Dm.each<obj_item_space_crawl>(unjaunter.held_items))
            {
                Waiting.NoSleep(unjaunter.temporarilyRemoveItemFromInventory(space_hand, force: TRUE));
                qdel(space_hand);
            }
        }
        base.on_jaunt_exited(jaunt, unjaunter);
    }
}

/// Spacecrawl "hands", prevent the user from holding items in spacecrawl
// tg: code/modules/antagonists/heretic/magic/space_crawl.dm:137
public partial class obj_item_space_crawl : obj_item
{
    // tg: code/modules/antagonists/heretic/magic/space_crawl.dm:143
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_NODROP, ABSTRACT_ITEM_TRAIT);
        return dot;
    }
}
