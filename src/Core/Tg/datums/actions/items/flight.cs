// Translated from tgstation (snapshot 1d99bd7f): code/datums/actions/items/flight.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_actions_items_flight;

namespace Anomaly.Core.Tg;

// The whole file: the jet boots' sustained flight. The var blocks are generated.

// Action that toggles flight onto the mob.
// tg: code/datums/actions/items/flight.dm:3
public partial class datum_action_item_action_toggle_flight : datum_action_item_action
{
    // tg: code/datums/actions/items/flight.dm:12
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        jet_fire = (mutable_appearance)mutable_appearance(Dm.resource("icons/effects/effects.dmi"), "jetfire");
        jet_fire.pixel_z = -4;
        burning_audio = Dm.@new<datum_looping_sound_burning_jet>(target);
    }

    // tg: code/datums/actions/items/flight.dm:18
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        jet_fire = null;
        qdel(burning_audio);
        burning_audio = null;
        return dot;
    }

    // tg: code/datums/actions/items/flight.dm:23
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        await grant_to.AddComponent(
            typeof(datum_component_jetpack),
            FALSE,
            2 * NEWTONS,
            COMSIG_JETBOOTS_ACTIVE,
            COMSIG_JETBOOTS_INACTIVE,
            null,
            Dm.@new<datum_callback>(this, nameof(can_fly)),
            Dm.@new<datum_callback>(this, nameof(can_fly)),
            typeof(datum_effect_system_trail_follow_smoke));
        return dot;
    }

    // tg: code/datums/actions/items/flight.dm:37
    public override async DmTask Remove(mob remove_from = null)
    {
        if (HAS_TRAIT_FROM(remove_from, TRAIT_MOVE_FLOATING, SHOES_TRAIT))
            await switch_flight();
        await base.Remove(remove_from);
    }

    // tg: code/datums/actions/items/flight.dm:42
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        if (!ishuman(owner))
        {
            to_chat(owner, span_warning(I18n.T(Tx.your_shoes_arent_built_with_you_in)));
            return FALSE;
        }
        if (!Dm.truthy(target))
            return FALSE;
        await switch_flight();
        return TRUE;
    }

    /// Proc that toggles between flight behavior on the mob being on and off, including the mob's flight, gravity, passtable, and the sounds/visuals.
    // tg: code/datums/actions/items/flight.dm:52
    public virtual async DmTask<object> switch_flight()
    {
        var target_shoes = target as obj_item_clothing_shoes_bhop_rocket_jet;
        var human_owner = owner as mob_living_carbon_human;
        if (!HAS_TRAIT_FROM(human_owner, TRAIT_MOVE_FLOATING, SHOES_TRAIT))
        {
            //functional
            MODIFY_PHYSIOLOGY(human_owner, PHYS_COEFF_STUN, 2);
            human_owner.add_traits(Dm.list(TRAIT_MOVE_FLOATING, TRAIT_IGNORING_GRAVITY, TRAIT_NOGRAV_ALWAYS_DRIFT), SHOES_TRAIT);
            await human_owner.add_movespeed_modifier(typeof(datum_movespeed_modifier_jetpack_shoes));
            await human_owner.AddElement(typeof(datum_element_forced_gravity), 0);
            if (human_owner._listen_lookup?[COMSIG_JETBOOTS_ACTIVE] != null) // SEND_SIGNAL(human_owner, COMSIG_JETBOOTS_ACTIVE, human_owner) (rules 11.1 (e), a statement)
                human_owner._SendSignal(COMSIG_JETBOOTS_ACTIVE, Dm.list(human_owner, human_owner));
            ADD_TRAIT(human_owner, TRAIT_PASSTABLE, SHOES_TRAIT);
            to_chat(human_owner, span_notice(I18n.T(Tx.you_click_your_jet_boots_together_and)));
            await human_owner.set_resting(FALSE, TRUE);
            await human_owner.refresh_gravity();
            RegisterSignals(human_owner, Dm.list(COMSIG_LIVING_STATUS_STUN, COMSIG_LIVING_STATUS_KNOCKDOWN, COMSIG_LIVING_STATUS_PARALYZE), nameof(switch_flight));
            //visuals
            burning_audio.start();
            human_owner.add_overlay(jet_fire);
            target_shoes.flight_active = TRUE;
            target_shoes.update_appearance(UPDATE_ICON_STATE);
            human_owner.update_appearance(UPDATE_OVERLAYS);
            return null;
        }
        //functional
        MODIFY_PHYSIOLOGY(human_owner, PHYS_COEFF_STUN, 0.5f);
        human_owner.remove_traits(Dm.list(TRAIT_MOVE_FLOATING, TRAIT_IGNORING_GRAVITY, TRAIT_NOGRAV_ALWAYS_DRIFT), SHOES_TRAIT);
        human_owner.remove_movespeed_modifier(typeof(datum_movespeed_modifier_jetpack_shoes));
        human_owner.RemoveElement(typeof(datum_element_forced_gravity), 0);
        if (human_owner._listen_lookup?[COMSIG_JETBOOTS_INACTIVE] != null) // SEND_SIGNAL(human_owner, COMSIG_JETBOOTS_INACTIVE, human_owner) (rules 11.1 (e), a statement)
            human_owner._SendSignal(COMSIG_JETBOOTS_INACTIVE, Dm.list(human_owner, human_owner));
        REMOVE_TRAIT(human_owner, TRAIT_PASSTABLE, SHOES_TRAIT);
        to_chat(human_owner, span_notice(I18n.T(Tx.youre_lowered_back_onto_the_ground)));
        await human_owner.refresh_gravity();
        UnregisterSignal(human_owner, Dm.list(COMSIG_LIVING_STATUS_STUN, COMSIG_LIVING_STATUS_KNOCKDOWN, COMSIG_LIVING_STATUS_PARALYZE));
        //visuals
        burning_audio.stop();
        human_owner.cut_overlay(jet_fire);
        target_shoes.flight_active = FALSE;
        target_shoes.update_appearance(UPDATE_ICON_STATE);
        human_owner.update_appearance(UPDATE_OVERLAYS);
        return null;
    }

    /// Largely lifted off of wing's can_fly proc, tailored to the jet boots functionality.
    // tg: code/datums/actions/items/flight.dm:98
    public virtual object can_fly() => dm_can_fly(quiet: false);

    // can_fly; quiet: it does not tell the owner why not
    internal object dm_can_fly(bool quiet)
    {
        var human = owner as mob_living_carbon_human;
        if (IS_UNCONSCIOUS_OR_CRIT(human) || Dm.eq(human.body_position, LYING_DOWN) || human.client == null)
            return FALSE;
        turf location = get_turf(human);
        if (location == null)
            return FALSE;
        if (human.get_item_by_slot(ITEM_SLOT_LEGCUFFED) != null)
        {
            if (!quiet)
                to_chat(human, span_warning(I18n.T(Tx.your_legs_are_bound_free_yourself_first)));
            return FALSE;
        }
        var environment = Waiting.NoSleep(location.return_air()) as datum_gas_mixture;
        if (Dm.num(environment?.return_pressure()) < HAZARD_LOW_PRESSURE + 10)
        {
            if (!quiet)
                to_chat(human, span_warning(I18n.T(Tx.the_atmosphere_is_too_thin_for_you)));
            return FALSE;
        }
        return TRUE;
    }
}
