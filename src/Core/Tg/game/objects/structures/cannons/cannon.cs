// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/structures/cannons/cannon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_structures_cannons_cannon;

namespace Anomaly.Core.Tg;

// The whole file: the cannon, loaded with a cannonball and charged with gunpowder or welding fuel, lit with any igniting tool; the
// trash cannon that may explode and falls apart; the fishing mystery box's loaded cannon. The var blocks are generated (D111).

// tg: code/game/objects/structures/cannons/cannon.dm:6
public partial class obj_structure_cannon : obj_structure
{
    ///how much projectile damage is lost when using a bad fuel
    // tg: code/game/objects/structures/cannons/cannon.dm:2  #define BAD_FUEL_DAMAGE_TAX 20 (file-local)
    protected const float BAD_FUEL_DAMAGE_TAX = 20;
    ///extra chance it explodes upon firing
    // tg: code/game/objects/structures/cannons/cannon.dm:4  #define BAD_FUEL_EXPLODE_PROBABILTY 10 (file-local)
    protected const float BAD_FUEL_EXPLODE_PROBABILTY = 10;

    // tg: code/game/objects/structures/cannons/cannon.dm:22
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        create_reagents(charge_size);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_rotation)));
        return dot;
    }

    // tg: code/game/objects/structures/cannons/cannon.dm:27
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, span_notice(I18n.T(Tx.accepts_gunpowder_or_welding_fuel, this)));
        Dm.append(ref dot, span_warning(I18n.T(Tx.using_welding_fuel_will_weaken_the_force)));
        return dot;
    }

    // tg: code/game/objects/structures/cannons/cannon.dm:32
    public virtual async DmTask fire()
    {
        foreach (mob shaken_mob in Dm.each<mob>(urange_through_floors(10, this)))
        {
            if (!IS_UNCONSCIOUS_OR_CRIT(shaken_mob))
                shake_camera(shaken_mob, 3, 1);

            playsound(this, fire_sound, 50, TRUE);
            flick(icon_state + "_fire", this);
        }
        if (loaded_cannonball != null)
        {
            var fired_projectile = (obj_projectile)Dm.@new(loaded_cannonball.projectile_type, get_turf(this));
            if (Dm.truthy(((datum_reagents)reagents).has_reagent(typeof(datum_reagent_fuel), charge_size)))
                fired_projectile.damage = Dm.max(2, Dm.num(fired_projectile.damage) - BAD_FUEL_DAMAGE_TAX);
            QDEL_NULL(ref loaded_cannonball);
            fired_projectile.firer = this;
            fired_projectile.fired_from = this;
            await fired_projectile.fire(dir2angle(dir));
        }
        await ((datum_reagents)reagents).remove_all();
        charge_ignited = FALSE;
    }

    // tg: code/game/objects/structures/cannons/cannon.dm:49
    public override async DmTask<object> wrench_act(mob_living user = null, obj_item tool = null)
    {
        await base.wrench_act(user, tool);
        if (!Dm.truthy(anchorable_cannon))
            return FALSE;
        await default_unfasten_wrench(user, tool);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/structures/cannons/cannon.dm:56
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(charge_ignited))
        {
            balloon_alert(user, I18n.T(Tx.its_gonna_fire));
            return ITEM_INTERACT_BLOCKING;
        }

        if (tool is obj_item_stack_cannonball cannoneers_balls)
        {
            if (loaded_cannonball != null)
            {
                balloon_alert(user, I18n.T(Tx.already_loaded));
                return ITEM_INTERACT_BLOCKING;
            }

            loaded_cannonball = (obj_item_stack_cannonball)Dm.@new(cannoneers_balls.type, this, 1);
            await loaded_cannonball.copy_evidences(cannoneers_balls);
            balloon_alert(user, I18n.T(Tx.loaded_a, cannoneers_balls.singular_name));
            await cannoneers_balls.use(1, TRUE);
            return ITEM_INTERACT_SUCCESS;
        }

        object ignition_message = await tool.ignition_effect(this, user);

        if (Dm.truthy(ignition_message))
        {
            if (!Dm.truthy(((datum_reagents)reagents).has_reagent(typeof(datum_reagent_gunpowder), charge_size)) && !Dm.truthy(((datum_reagents)reagents).has_reagent(typeof(datum_reagent_fuel), charge_size)))
            {
                balloon_alert(user, I18n.T(Tx.needs_u_of_charge, ((datum_reagents)reagents).maximum_volume));
                return ITEM_INTERACT_BLOCKING;
            }

            visible_message(ignition_message);
            user.log_message("fired a cannon", LOG_ATTACK);
            log_game(Dm.text("[] fired a cannon in []", key_name(user), AREACOORD(this)));
            _addtimer(Dm.@new<datum_callback>(this, nameof(fire)), fire_delay, file: "code/game/objects/structures/cannons/cannon.dm", line: 85);
            charge_ignited = TRUE;
            return ITEM_INTERACT_SUCCESS;
        }

        if (is_reagent_container(tool))
        {
            var powder_keg = (obj_item_reagent_containers)tool;
            if (!Dm.truthy(powder_keg.is_open_container()))
                return NONE; // reagent containers transfer elsewhere in the chain, be free

            if (istype(powder_keg, typeof(obj_item_rag)))
                return NONE;

            if (!Dm.truthy(((datum_reagents)powder_keg.reagents).total_volume))
            {
                balloon_alert(user, I18n.T(Tx.is_empty, powder_keg));
                return ITEM_INTERACT_BLOCKING;
            }

            if (Dm.num(((datum_reagents)reagents).total_volume) == Dm.num(((datum_reagents)reagents).maximum_volume))
            {
                balloon_alert(user, I18n.T(Tx.is_full, this));
                return ITEM_INTERACT_BLOCKING;
            }

            bool has_enough_gunpowder = Dm.truthy(((datum_reagents)powder_keg.reagents).has_reagent(typeof(datum_reagent_gunpowder), charge_size));
            bool has_enough_alt_fuel = Dm.truthy(((datum_reagents)powder_keg.reagents).has_reagent(typeof(datum_reagent_fuel), charge_size));
            if (!has_enough_gunpowder && !has_enough_alt_fuel)
            {
                balloon_alert(user, I18n.T(Tx.needs_15u_of_charge_to_load, powder_keg));
                to_chat(user, span_warning(I18n.T(Tx.doesnt_have_at_least_15u_of_gunpowder, powder_keg, this)));
                return ITEM_INTERACT_BLOCKING;
            }

            if (has_enough_gunpowder)
            {
                await ((datum_reagents)powder_keg.reagents).trans_to(this, charge_size, target_id: typeof(datum_reagent_gunpowder));
                balloon_alert(user, I18n.T(Tx.loaded_with_gunpowder, this));
                return ITEM_INTERACT_SUCCESS;
            }

            //if(has_enough_alt_fuel) but we already know it does if we're here
            await ((datum_reagents)powder_keg.reagents).trans_to(this, charge_size, target_id: typeof(datum_reagent_fuel));
            balloon_alert(user, I18n.T(Tx.loaded_with_welding_fuel, this));
            return ITEM_INTERACT_SUCCESS;
        }
        return NONE;
    }
}

// tg: code/game/objects/structures/cannons/cannon.dm:123
public partial class obj_structure_cannon_trash : obj_structure_cannon
{
    // tg: code/game/objects/structures/cannons/cannon.dm:131
    public override async DmTask fire()
    {
        float explode_chance = 10;
        bool used_alt_fuel = Dm.truthy(((datum_reagents)reagents).has_reagent(typeof(datum_reagent_fuel), charge_size));
        if (used_alt_fuel)
            explode_chance += BAD_FUEL_EXPLODE_PROBABILTY;
        await base.fire();
        fires_before_deconstruction--;
        if (used_alt_fuel)
            fires_before_deconstruction--;
        if (prob(explode_chance))
        {
            visible_message(span_userdanger(I18n.T(Tx.explodes, this)));
            await explosion(this, heavy_impact_range: 1, light_impact_range: 5, flame_range: 5);
            return;
        }
        if (fires_before_deconstruction <= 0)
        {
            visible_message(span_warning(I18n.T(Tx.falls_apart_from_operation, this)));
            qdel(this);
        }
    }

    // tg: code/game/objects/structures/cannons/cannon.dm:148
    public override object Destroy(float? force = null)
    {
        Dm.@new<obj_item_stack_sheet_iron_five>(loc);
        Dm.@new<obj_item_stack_rods>(loc);
        return base.Destroy(force);
    }
}

///A cannon found from the fishing mystery box.
// tg: code/game/objects/structures/cannons/cannon.dm:154
public partial class obj_structure_cannon_mystery_box : obj_structure_cannon
{
    // tg: code/game/objects/structures/cannons/cannon.dm:159
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        icon_state = "falconet_patina";
        Waiting.NoSleep(((datum_reagents)reagents).add_reagent(typeof(datum_reagent_gunpowder), charge_size));
        loaded_cannonball = Dm.@new<obj_item_stack_cannonball>(this);
        return dot;
    }
}
