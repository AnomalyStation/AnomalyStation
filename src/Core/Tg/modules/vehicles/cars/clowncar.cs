// Translated from tgstation (snapshot 1d99bd7f): code/modules/vehicles/cars/clowncar.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the clown car. Only clowns drive it (anyone else who climbs in is kidnapped into its trunk), it sucks up the living
// it rams, runs over the ones lying in its way, spews lube when hurt, is repaired with bananas, and an emag turns on its dice panel
// (random gags) and its cannon (fires a kidnapped passenger where the driver clicks). The var block is generated.

// tg: code/modules/vehicles/cars/clowncar.dm:2
public partial class obj_vehicle_sealed_car_clowncar : obj_vehicle_sealed_car
{
    // tg: code/modules/vehicles/cars/clowncar.dm:34
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        START_PROCESSING(SSobj, this);
        RegisterSignal(this, COMSIG_MOVABLE_CROSS_OVER, nameof(check_crossed));
        return dot;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:39
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (Dm.truthy(light_on) && Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
            set_light_color(pick(headlight_colors));
        return null;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:43
    public override void generate_actions()
    {
        base.generate_actions();
        initialize_controller_action_type(typeof(datum_action_vehicle_sealed_horn), VEHICLE_CONTROL_DRIVE);
        initialize_controller_action_type(typeof(datum_action_vehicle_sealed_headlights), VEHICLE_CONTROL_DRIVE);
        initialize_controller_action_type(typeof(datum_action_vehicle_sealed_thank), VEHICLE_CONTROL_KIDNAPPED);
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:49
    public override async DmTask auto_assign_occupant_flags(mob M = null)
    {
        if (ishuman(M) && driver_amount() < Dm.num(max_drivers))
        {
            mob_living_carbon_human H = (mob_living_carbon_human)M;
            if (is_clown_job(H.mind?.assigned_role) || !Dm.truthy(enforce_clown_role)) //Ensures only clowns can drive the car. (Including more at once)
            {
                await add_control_flags(H, VEHICLE_CONTROL_DRIVE);
                RegisterSignal(H, COMSIG_MOB_CLICKON, nameof(fire_cannon_at));
                playsound(this, Dm.resource("sound/vehicles/clown_car/door_close.ogg"), 70, TRUE);
                M.log_message(Dm.text("has entered [] as a possible driver", this), LOG_GAME);
                return;
            }
        }
        await add_control_flags(M, VEHICLE_CONTROL_KIDNAPPED);
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:60
    public override async DmTask mob_forced_enter(mob M = null, object silent = null)
    {
        await base.mob_forced_enter(M, silent);
        if (iscarbon(M))
        {
            mob_living_carbon forced_mob = (mob_living_carbon)M;
            if (Dm.truthy(forced_mob.has_reagent(typeof(datum_reagent_consumable_ethanol_irishcarbomb))))
            {
                datum_reagents holder = (datum_reagents)forced_mob.reagents;
                object reagent_amount = holder.get_reagent_amount(typeof(datum_reagent_consumable_ethanol_irishcarbomb));
                await holder.del_reagent(typeof(datum_reagent_consumable_ethanol_irishcarbomb));
                if (Dm.num(reagent_amount) >= 30)
                {
                    message_admins(Dm.text("[] was forced into a clown car with [] unit(s) of Irish Car Bomb, causing an explosion.", ADMIN_LOOKUPFLW(forced_mob), reagent_amount));
                    forced_mob.log_message(Dm.text("was forced into a clown car with [] unit(s) of Irish Car Bomb, causing an explosion.", reagent_amount), LOG_GAME);
                    audible_message(span_userdanger(I18n.T("You hear a rattling sound coming from the engine. That can't be good...")), null, 1);
                    _addtimer(Dm.@new<datum_callback>(this, nameof(irish_car_bomb)), 5 * SECONDS, file: "code/modules/vehicles/cars/clowncar.dm", line: 69);
                }
            }
        }
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:71
    public virtual async DmTask irish_car_bomb()
    {
        await dump_mobs();
        await explosion(this, light_impact_range: 1);
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:75
    public override async DmTask after_add_occupant(mob M = null)
    {
        await base.after_add_occupant(M);
        if (Dm.num(LAZYLEN(return_controllers_with_flag(VEHICLE_CONTROL_KIDNAPPED))) >= 30)
        {
            foreach (mob voreman in Dm.each<mob>(return_drivers()))
                voreman.client.give_award(typeof(datum_award_achievement_misc_round_and_full), voreman);
        }
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:80
    public override async DmTask<object> attack_animal(mob user = null, DmList modifiers = null)
    {
        if (user.loc != this || Dm.num((user as mob_living_simple_animal)?.environment_smash) >= ENVIRONMENT_SMASH_WALLS)
            return await base.attack_animal(user, modifiers);
        return null;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:84
    public override async DmTask<object> mob_exit(mob M = null, object silent = null, object randomstep = null, object forced = null)
    {
        object dot = await base.mob_exit(M, silent, randomstep, forced);
        UnregisterSignal(M, COMSIG_MOB_CLICKON);
        return dot;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:88
    public override async DmTask<object> take_damage(object damage_amount = null, string damage_type = null, object damage_flag = null, float? sound_effect = null, object attack_dir = null, float? armour_penetration = null)
    {
        object dot = await base.take_damage(damage_amount, damage_type ?? BRUTE, damage_flag ?? 0, sound_effect ?? 1, attack_dir, armour_penetration);
        if (prob(33))
        {
            visible_message(span_danger(I18n.T("[] spews out a ton of space lube!", this)));
            await do_foam(4, this, loc as turf, typeof(datum_reagent_lube), 25);
        }
        return dot;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:94
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is not obj_item_food_grown_banana banana)
            return await base.item_interaction(user, tool, modifiers, __extra);
        await repair_damage(((obj_item_seeds)banana.seed).potency);
        to_chat(user, span_danger(I18n.T("You use [] to repair []!", banana, this)));
        qdel(banana);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:102
    public override async DmTask<object> Bump(atom bumped = null)
    {
        object dot = await base.Bump(bumped);
        if (isclosedturf(bumped))
        {
            visible_message(span_warning(I18n.T("[] rams into [] and crashes!", this, bumped)));
            playsound(this, pick(Dm.resource("sound/vehicles/clown_car/clowncar_crash1.ogg"), Dm.resource("sound/vehicles/clown_car/clowncar_crash2.ogg")), 75);
            playsound(this, Dm.resource("sound/vehicles/clown_car/clowncar_crashpins.ogg"), 75);
            await dump_mobs(TRUE);
            log_combat(this, bumped, "crashed into", null, "dumping all passengers");
        }

        if (!isliving(bumped) || ismegafauna(bumped))
            return dot;

        mob_living hittarget_living = (mob_living)bumped;
        if (hittarget_living is not mob_living_basic_deer)
        {
            if (iscarbon(hittarget_living))
            {
                mob_living_carbon carb = (mob_living_carbon)hittarget_living;
                await carb.Paralyze(4 * SECONDS); //I play to make sprites go horizontal
            }

            hittarget_living.visible_message(span_warning(I18n.T("[] rams into [] and sucks [] up!", this, hittarget_living, hittarget_living.p_them()))); //fuck off shezza this isn't ERP.
            await mob_forced_enter(hittarget_living);
            playsound(this, pick(Dm.resource("sound/vehicles/clown_car/clowncar_ram1.ogg"), Dm.resource("sound/vehicles/clown_car/clowncar_ram2.ogg"), Dm.resource("sound/vehicles/clown_car/clowncar_ram3.ogg")), 75);
            log_combat(this, hittarget_living, "sucked up");
            return dot;
        }

        visible_message(span_warning(I18n.T("[] careens into []! Oh the humanity!", this, hittarget_living)));
        foreach (mob_living_carbon carbon_occupant in Dm.each<mob_living_carbon>(occupants?.Copy()))
        {
            if (prob(35)) //Note: The randomstep on dump_mobs throws occupants into each other and often causes wounds regardless.
                continue;
            obj_item_bodypart_head head_to_wound = carbon_occupant.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
            if (head_to_wound == null)
                return dot;
            float pick_mode = Dm.num(pick(WOUND_PICK_LOWEST_SEVERITY, WOUND_PICK_HIGHEST_SEVERITY));
            await carbon_occupant.cause_wound_of_type_and_severity(WOUND_BLUNT, head_to_wound, WOUND_SEVERITY_MODERATE, WOUND_SEVERITY_SEVERE, pick_mode);
            carbon_occupant.playsound_local(this, Dm.resource("sound/items/weapons/flash_ring.ogg"), 50);
            await carbon_occupant.set_eye_blur_if_lower(rand(10 * SECONDS, 20 * SECONDS));
        }

        await hittarget_living.add_splatter_floor(small_drip: FALSE);
        await hittarget_living.adjust_brute_loss(200);
        log_combat(this, hittarget_living, "rammed into", null, Dm.text("injuring all passengers and killing the []", hittarget_living));
        await dump_mobs(TRUE);
        playsound(this, Dm.resource("sound/vehicles/car_crash.ogg"), 100);
        return dot;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:155
    public virtual async DmTask<object> check_crossed(datum source = null, atom_movable crossed = null)
    {
        if (!Dm.truthy(has_gravity()))
            return null;
        if (!iscarbon(crossed))
            return null;
        mob_living_carbon target_pancake = (mob_living_carbon)crossed;
        if (!Dm.eq(target_pancake.body_position, LYING_DOWN))
            return null;
        if (HAS_TRAIT(target_pancake, TRAIT_INCAPACITATED))
            return null;
        target_pancake.visible_message(span_warning(I18n.T("[] runs over [], flattening [] like a pancake!", this, target_pancake, target_pancake.p_them())));
        await target_pancake.AddElement(typeof(datum_element_squish), 5 * SECONDS);
        await target_pancake.Paralyze(2 * SECONDS);
        playsound(target_pancake, Dm.resource("sound/effects/cartoon_sfx/cartoon_splat.ogg"), 75);
        log_combat(this, crossed, "ran over");
        return null;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:170
    public override async DmTask<object> emag_act(mob user = null, obj_item_card_emag emag_card = null, params object[] __extra)
    {
        if (Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
            return FALSE;
        obj_flags = Dm.bitor(obj_flags, EMAGGED);
        balloon_alert(user, I18n.T("fun mode engaged"));
        to_chat(user, span_danger(I18n.T("You scramble []'s child safety lock, and a panel with six colorful buttons appears!", this)));
        initialize_controller_action_type(typeof(datum_action_vehicle_sealed_roll_the_dice), VEHICLE_CONTROL_DRIVE);
        initialize_controller_action_type(typeof(datum_action_vehicle_sealed_cannon), VEHICLE_CONTROL_DRIVE);
        await AddElementTrait(TRAIT_WADDLING, INNATE_TRAIT, typeof(datum_element_waddling));
        return TRUE;
    }

    // tg: code/modules/vehicles/cars/clowncar.dm:181
    public override async DmTask atom_destruction(object damage_flag = null)
    {
        playsound(this, Dm.resource("sound/vehicles/clown_car/clowncar_fart.ogg"), 100);
        STOP_PROCESSING(SSobj, this);
        await base.atom_destruction(damage_flag);
    }

    /// Plays a random funky effect, only available while the car is emagged: a special banana peel, random reagent foam, a singularity
    /// disguise for a while, laughing gas, an oil trail, or a fart that makes everyone nearby laugh.
    // tg: code/modules/vehicles/cars/clowncar.dm:196
    public virtual async DmTask roll_the_dice(mob user = null)
    {
        playsound(this, Dm.resource("sound/vehicles/clown_car/button_press.ogg"), 50, TRUE, MEDIUM_RANGE_SOUND_EXTRARANGE);
        if (Dm.truthy(TIMER_COOLDOWN_RUNNING(this, COOLDOWN_CLOWNCAR_RANDOMNESS)))
        {
            to_chat(user, span_notice(I18n.T("The button panel is currently recharging.")));
            return;
        }
        // TIMER_COOLDOWN_START(src, COOLDOWN_CLOWNCAR_RANDOMNESS, dice_cooldown_time) (inline, rules 11.1 (f))
        LAZYSET(ref dm_datum_cold.cooldowns, COOLDOWN_CLOWNCAR_RANDOMNESS, _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.end_cooldown), this, COOLDOWN_CLOWNCAR_RANDOMNESS), dice_cooldown_time, file: "code/modules/vehicles/cars/clowncar.dm", line: 201));
        switch (rand(1, 6))
        {
            case 1:
                visible_message(span_danger(I18n.T("[] presses one of the colorful buttons on [], and a special banana peel drops out of it.", user, this)));
                Dm.@new<obj_item_grown_bananapeel_specialpeel>(loc);
                break;
            case 2:
                visible_message(span_danger(I18n.T("[] presses one of the colorful buttons on [], and unknown chemicals flood out of it.", user, this)));
                await do_foam(200, this, loc as turf, get_random_reagent_id(), 100, log: TRUE);
                break;
            case 3:
                visible_message(span_danger(I18n.T("[] presses one of the colorful buttons on [], and the clown car turns on its singularity disguise system.", user, this)));
                icon = Dm.resource("icons/obj/machines/engine/singularity.dmi");
                icon_state = "singularity_s1";
                _addtimer(Dm.@new<datum_callback>(this, nameof(reset_icon)), 10 * SECONDS, file: "code/modules/vehicles/cars/clowncar.dm", line: 214);
                break;
            case 4:
                visible_message(span_danger(I18n.T("[] presses one of the colorful buttons on [], and the clown car spews out a cloud of laughing gas.", user, this)));
                await do_chem_smoke(4, this, this, typeof(datum_reagent_consumable_superlaughter), 50, log: TRUE);
                break;
            case 5:
                visible_message(span_danger(I18n.T("[] presses one of the colorful buttons on [], and the clown car starts dropping an oil trail.", user, this)));
                RegisterSignal(this, COMSIG_MOVABLE_MOVED, nameof(cover_in_oil));
                _addtimer(Dm.@new<datum_callback>(this, nameof(stop_dropping_oil)), 3 * SECONDS, file: "code/modules/vehicles/cars/clowncar.dm", line: 224);
                break;
            case 6:
                visible_message(span_danger(I18n.T("[] presses one of the colorful buttons on [], and the clown car lets out a comedic toot.", user, this)));
                playsound(this, Dm.resource("sound/vehicles/clown_car/clowncar_fart.ogg"), 100);
                foreach (mob_living L in Dm.each<mob_living>(orange(6, loc)))
                    await L.emote("laugh");
                foreach (mob_living L in Dm.each<mob_living>(occupants?.Copy()))
                    await L.emote("laugh");
                break;
        }
    }

    ///resets the icon and iconstate of the clowncar after it was set to singulo states
    // tg: code/modules/vehicles/cars/clowncar.dm:238
    public virtual void reset_icon()
    {
        icon = Dm.initial(this, (obj_vehicle_sealed_car_clowncar c) => c.icon);
        icon_state = "clowncar";
    }

    ///Deploys oil when the clowncar moves in oil deploy mode
    // tg: code/modules/vehicles/cars/clowncar.dm:243
    public virtual object cover_in_oil(datum source = null, atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null)
    {
        Dm.@new<obj_effect_decal_cleanable_blood_oil_slippery>(loc);
        return null;
    }

    ///Stops dropping oil after the time has run up
    // tg: code/modules/vehicles/cars/clowncar.dm:248
    public virtual void stop_dropping_oil() => UnregisterSignal(this, COMSIG_MOVABLE_MOVED);

    ///Toggles the on and off state of the clown cannon that shoots random kidnapped people
    // tg: code/modules/vehicles/cars/clowncar.dm:252
    public virtual void toggle_cannon(mob user = null)
    {
        if (Dm.eq(cannonmode, CLOWN_CANNON_BUSY))
        {
            to_chat(user, span_notice(I18n.T("Please wait for the vehicle to finish its current action first.")));
            return;
        }
        if (Dm.truthy(cannonmode)) //canon active, deactivate
        {
            flick("clowncar_fromfire", this);
            icon_state = "clowncar";
            _addtimer(Dm.@new<datum_callback>(this, nameof(deactivate_cannon)), 2 * SECONDS, file: "code/modules/vehicles/cars/clowncar.dm", line: 259);
            playsound(this, Dm.resource("sound/vehicles/clown_car/clowncar_cannonmode2.ogg"), 75);
            visible_message(span_danger(I18n.T("[] starts going back into mobile mode.", this)));
        }
        else
        {
            canmove = 0; //anchor and activate canon
            flick("clowncar_tofire", this);
            icon_state = "clowncar_fire";
            visible_message(span_danger(I18n.T("[] opens up and reveals a large cannon.", this)));
            _addtimer(Dm.@new<datum_callback>(this, nameof(activate_cannon)), 2 * SECONDS, file: "code/modules/vehicles/cars/clowncar.dm", line: 266);
            playsound(this, Dm.resource("sound/vehicles/clown_car/clowncar_cannonmode1.ogg"), 75);
        }
        cannonmode = CLOWN_CANNON_BUSY;
    }

    ///Finalizes canon activation
    // tg: code/modules/vehicles/cars/clowncar.dm:272
    public virtual void activate_cannon()
    {
        mouse_pointer = Dm.resource("icons/effects/mouse_pointers/mecha_mouse.dmi");
        cannonmode = CLOWN_CANNON_READY;
        foreach (mob_living driver in Dm.each<mob_living>(return_controllers_with_flag(VEHICLE_CONTROL_DRIVE)))
            driver.update_mouse_pointer();
    }

    ///Finalizes canon deactivation
    // tg: code/modules/vehicles/cars/clowncar.dm:279
    public virtual void deactivate_cannon()
    {
        canmove = 1;
        mouse_pointer = null;
        cannonmode = CLOWN_CANNON_INACTIVE;
        foreach (mob_living driver in Dm.each<mob_living>(return_controllers_with_flag(VEHICLE_CONTROL_DRIVE)))
            driver.update_mouse_pointer();
    }

    ///Fires the cannon where the user clicks
    // tg: code/modules/vehicles/cars/clowncar.dm:287
    public virtual async DmTask<object> fire_cannon_at(mob user = null, atom target = null, DmList modifiers = null)
    {
        if (!Dm.eq(cannonmode, CLOWN_CANNON_READY) || !Dm.truthy(LAZYLEN(return_controllers_with_flag(VEHICLE_CONTROL_KIDNAPPED))))
            return null;
        //The driver can still examine things and interact with his inventory.
        if (Dm.truthy(modifiers?[SHIFT_CLICK]) || (ismovable(target) && !isturf(target.loc)))
            return null;
        mob_living unlucky_sod = pick(return_controllers_with_flag(VEHICLE_CONTROL_KIDNAPPED)) as mob_living;
        await mob_exit(unlucky_sod, silent: TRUE);
        flick("clowncar_recoil", this);
        playsound(this, pick(Dm.resource("sound/vehicles/carcannon1.ogg"), Dm.resource("sound/vehicles/carcannon2.ogg"), Dm.resource("sound/vehicles/carcannon3.ogg")), 75);
        Waiting.Detach(unlucky_sod.throw_at(target, 10, 2));
        log_combat(user, unlucky_sod, "fired", this, Dm.text("towards []", target)); //this doesn't catch if the mob hits something between the car and the target
        return COMSIG_MOB_CANCEL_CLICKON;
    }

    ///Increments the thanks counter every time someone thats been kidnapped thanks the driver
    // tg: code/modules/vehicles/cars/clowncar.dm:309
    public virtual void increment_thanks_counter()
    {
        thankscount++;
        if (thankscount < 100)
            return;
        foreach (mob busdriver in Dm.each<mob>(return_drivers()))
            busdriver.client.give_award(typeof(datum_award_achievement_misc_the_best_driver), busdriver);
    }
}
