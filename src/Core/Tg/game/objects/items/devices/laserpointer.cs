// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/devices/laserpointer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_devices_laserpointer;

namespace Anomaly.Core.Tg;

// The whole file (gaps J3, D298). The var blocks are generated.

// tg: code/game/objects/items/devices/laserpointer.dm:2
public partial class obj_item_laser_pointer : obj_item
{
    // tg: code/game/objects/items/devices/laserpointer.dm:44
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        diode = Dm.@new<obj_item_stock_parts_micro_laser>(this);
        if (!Dm.truthy(pointer_icon_state))
            pointer_icon_state = Dm.str(pick(Dm.list("red_laser", "green_laser", "blue_laser", "purple_laser")));
        return dot;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:50
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref crystal_lens);
        QDEL_NULL(ref diode);
        return base.Destroy(force);
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:55
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        object dot = await base.Exited(gone, direction);
        if (gone == crystal_lens)
            crystal_lens = null;
        if (gone == diode)
            diode = null;
        return dot;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:75
    public override async DmTask<object> screwdriver_act(mob_living user = null, obj_item tool = null)
    {
        if (diode != null)
        {
            tool.play_tool_sound(this);
            balloon_alert(user, I18n.T(Tx.removed_diode));
            await diode.forceMove(drop_location() as atom);
            diode = null;
            return TRUE;
        }
        return null;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:83
    public override async DmTask<object> tool_act(mob_living user = null, obj_item tool = null, DmList modifiers = null)
    {
        if (crystal_lens == null)
            return await base.tool_act(user, tool, modifiers);
        if (!Dm.eq(tool_behaviour, TOOL_WIRECUTTER) && !Dm.eq(tool_behaviour, TOOL_HEMOSTAT))
            return await base.tool_act(user, tool, modifiers);
        tool.play_tool_sound(this);
        balloon_alert(user, I18n.T(Tx.removed_crystal_lens));
        await crystal_lens.forceMove(drop_location() as atom);
        crystal_lens = null;
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:94
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is obj_item_stock_parts_micro_laser)
        {
            if (diode != null)
            {
                balloon_alert(user, I18n.T(Tx.already_has_a_diode));
                return ITEM_INTERACT_BLOCKING;
            }
            obj_item_stock_parts attack_diode = (obj_item_stock_parts)tool;
            if (crystal_lens != null && attack_diode.rating < 3) //only tier 3 and up are small enough to fit
            {
                to_chat(user, span_warning(I18n.T(Tx.you_try_to_jam_in_place_but, tool.name, crystal_lens.name)));
                playsound(this, Dm.resource("sound/machines/airlock/airlock_alien_prying.ogg"), 20);
                if (!Dm.truthy(await do_after(user, 2 * SECONDS, this)))
                    return ITEM_INTERACT_BLOCKING;
                atom atom_to_teleport = pick(Dm.list(user, tool)) as atom;
                if (atom_to_teleport == user)
                {
                    to_chat(user, span_warning(I18n.T(Tx.you_jam_in_too_hard_and_break, tool.name, crystal_lens.name)));
                    await user.drop_all_held_items();
                }
                else if (atom_to_teleport == tool)
                {
                    await tool.forceMove(drop_location() as atom);
                    to_chat(user, span_warning(I18n.T(Tx.you_jam_in_too_hard_and_break_2, tool.name, crystal_lens.name, tool.name)));
                }
                await do_teleport(atom_to_teleport as atom_movable, get_turf(this), crystal_lens.blink_range, asoundin: Dm.resource("sound/effects/phasein.ogg"), channel: TELEPORT_CHANNEL_BLUESPACE);
                qdel(crystal_lens);
                return ITEM_INTERACT_SUCCESS;
            }
            if (!Dm.truthy(await user.transferItemToLoc(tool, this)))
                return ITEM_INTERACT_BLOCKING;
            playsound(this, Dm.resource("sound/items/tools/screwdriver.ogg"), 30);
            diode = (obj_item_stock_parts_micro_laser)tool;
            balloon_alert(user, I18n.T(Tx.installed, diode.name));
            //we have a diode now, try starting a charge sequence in case the pointer was charging when we took out the diode
            recharging = TRUE;
            START_PROCESSING(SSobj, this);
            return ITEM_INTERACT_SUCCESS;
        }

        if (tool is obj_item_stack_ore_bluespace_crystal)
        {
            if (crystal_lens != null)
            {
                balloon_alert(user, I18n.T(Tx.already_has_a_lens));
                return ITEM_INTERACT_BLOCKING;
            }
            //the crystal stack we're trying to install a crystal from
            obj_item_stack_ore_bluespace_crystal crystal_stack = (obj_item_stack_ore_bluespace_crystal)tool;
            if (diode != null && diode.rating < 3) //only lasers of tier 3 and up can house a lens
            {
                to_chat(user, span_warning(I18n.T(Tx.you_try_to_jam_in_front_of, crystal_stack.name)));
                playsound(this, Dm.resource("sound/machines/airlock/airlock_alien_prying.ogg"), 20);
                if (!Dm.truthy(await do_after(user, 2 * SECONDS, this)))
                    return ITEM_INTERACT_BLOCKING;
                atom atom_to_teleport = pick(Dm.list(user, this)) as atom;
                if (atom_to_teleport == user)
                {
                    to_chat(user, span_warning(I18n.T(Tx.you_press_on_too_hard_and_are, crystal_stack.name)));
                    await user.drop_all_held_items();
                }
                else if (atom_to_teleport == this)
                {
                    await forceMove(drop_location() as atom);
                    to_chat(user, span_warning(I18n.T(Tx.you_press_on_too_hard_and_is, crystal_stack.name, this)));
                }
                await do_teleport(atom_to_teleport as atom_movable, get_turf(this), crystal_stack.blink_range, asoundin: Dm.resource("sound/effects/phasein.ogg"), channel: TELEPORT_CHANNEL_BLUESPACE);
                await crystal_stack.use_tool(this, user, amount: 1); //use only one if we were installing from a stack of crystals
                return ITEM_INTERACT_SUCCESS;
            }
            //the single crystal that we actually install
            obj_item_stack_ore_bluespace_crystal single_crystal = await crystal_stack.split_stack(1) as obj_item_stack_ore_bluespace_crystal;
            if (single_crystal == null)
                return ITEM_INTERACT_BLOCKING;
            await single_crystal.forceMove(this);
            crystal_lens = single_crystal;
            playsound(this, Dm.resource("sound/items/tools/screwdriver2.ogg"), 30);
            balloon_alert(user, I18n.T(Tx.installed, crystal_lens.name));
            to_chat(user, span_notice(I18n.T(Tx.you_install_a_in_it_can_now, crystal_lens.name, this)));
            return ITEM_INTERACT_SUCCESS;
        }

        return NONE;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:160
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        if (in_range(user, this) || isobserver(user))
        {
            if (diode == null)
                dot.Add(span_notice(I18n.T(Tx.the_diode_is_missing)));
            else
                dot.Add(span_notice(I18n.T(Tx.a_class_laser_diode_is_installed_it, diode.rating)));
            dot.Add(span_notice(I18n.T(Tx.a_small_display_reads_out_that_there, Dm.truthy(recharge_locked) ? I18n.T(Tx.it_is_currently_recharging_to_full_and) : "", energy * 10)));
            if (crystal_lens != null)
                dot.Add(span_notice(I18n.T(Tx.there_is_a_fit_neatly_before_the, crystal_lens.name)));
            else if (diode != null) //hint at the ability to modify the pointer with a crystal only if we have a diode
                dot.Add(span_notice(I18n.T(Tx.you_could_examine_it_more_thoroughly)));
        }
        return dot;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:173
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList;
        if (crystal_lens != null || diode == null)
            return dot;
        float rating = diode.rating.GetValueOrDefault();
        if (rating == 1)
            dot.Add(I18n.T(Tx.is_fit_neatly_into_the_casing, diode.name));
        else if (rating == 2)
            dot.Add(I18n.T(Tx.is_secured_in_place_with_a_little, diode.name));
        else if (rating >= 3 && rating <= 4)
            dot.Add(I18n.T(Tx.s_size_is_much_smaller_compared_to, diode.name));
        return dot;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:186
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        await laser_act(interacting_with, user, modifiers);
        return ITEM_INTERACT_BLOCKING;
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:190
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (HAS_TRAIT(interacting_with, TRAIT_COMBAT_MODE_SKIP_INTERACTION))
            return NONE;
        return await ranged_interact_with_atom(interacting_with, user, modifiers);
    }

    ///Handles shining the clicked atom,
    // tg: code/game/objects/items/devices/laserpointer.dm:196
    public virtual async DmTask laser_act(atom target = null, mob_living user = null, DmList modifiers = null)
    {
        if (diode == null)
        {
            to_chat(user, span_notice(I18n.T(Tx.you_point_at_but_nothing_happens, this, target)));
            return;
        }
        if (!ISADVANCEDTOOLUSER(user))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_dont_have_the_dexterity_to_do)));
            return;
        }
        if (HAS_TRAIT(user, TRAIT_CHUNKYFINGERS))
        {
            to_chat(user, span_warning(I18n.T(Tx.your_fingers_cant_press_the_button)));
            return;
        }

        if (max_range != INFINITY)
        {
            if (!IN_GIVEN_RANGE(target, user, max_range.GetValueOrDefault()))
            {
                to_chat(user, span_warning(I18n.T(Tx.is_too_far_away, target)));
                return;
            }
            if (!Dm.@in(user, LinkedLevels.Through(target, c => view(max_range, c)))) //check if we are visible from the target's PoV // DEVIATION(DV1731): through open space
            {
                if (crystal_lens == null)
                {
                    to_chat(user, span_warning(I18n.T(Tx.you_cant_point_with_through_walls, this)));
                    return;
                }
                if (!(Dm.truthy(Dm.bitand(user.sight, SEE_OBJS)) || Dm.truthy(Dm.bitand(user.sight, SEE_MOBS)))) //only let it work if we have xray or thermals. mesons don't count because they are easier to get.
                {
                    to_chat(user, span_notice(I18n.T(Tx.you_cant_quite_make_out_your_target)));
                    return;
                }
            }
        }

        add_fingerprint(user);

        //nothing happens if the battery has been drained and has not fully recharged yet
        if (Dm.truthy(recharge_locked))
        {
            to_chat(user, span_notice(I18n.T(Tx.you_point_at_but_its_still_charging, this, target)));
            return;
        }

        //The message we send to the user upon using the pointer
        object outmsg = null;
        //The turf of the target we clicked on
        turf targloc = get_turf(target);
        float rating = diode.rating.GetValueOrDefault();

        //human/alien mobs: if we aim for the eyes, chance to flash the target
        if (iscarbon(target))
        {
            mob_living_carbon target_humanoid = (mob_living_carbon)target;
            if (target_humanoid.stat == DEAD)
                outmsg = span_notice(I18n.T(Tx.you_point_at_but_appear_to_be, this, target_humanoid, target_humanoid.p_they(), target_humanoid.p_s()));
            else if (Dm.eq(user.zone_selected, BODY_ZONE_PRECISE_EYES))
            {
                //Intensity of the laser dot to pass to flash_act
                float severity = Dm.num(pick(Dm.list(0, 1, 2)));
                bool always_fail = false;
                if (istype(target_humanoid.get_item_by_slot(ITEM_SLOT_EYES), typeof(obj_item_clothing_glasses_eyepatch)) && prob(50))
                    always_fail = true;

                //chance to actually hit the eyes depends on internal component
                if (prob(effectchance * rating) && !always_fail && Dm.truthy(await target_humanoid.flash_act(severity)))
                {
                    outmsg = span_notice(I18n.T(Tx.you_blind_by_shining_in_eyes, target_humanoid, this, target_humanoid.p_their()));
                    log_combat(user, target_humanoid, "blinded with a laser pointer", this);
                }
                else
                {
                    outmsg = span_warning(I18n.T(Tx.you_fail_to_blind_by_shining_at, target_humanoid, this, target_humanoid.p_their()));
                    log_combat(user, target_humanoid, "attempted to blind with a laser pointer", this);
                }
            }
        }
        //borgs: chance to flash and paralyse the target
        else if (iscyborg(target))
        {
            mob_living_silicon target_sillycone = (mob_living_silicon)target;
            //chance to actually hit the eyes depends on internal component
            if (target_sillycone.stat == DEAD)
                outmsg = span_notice(I18n.T(Tx.you_point_at_but_appear_to_be_2, this, target_sillycone, target_sillycone.p_they(), target_sillycone.p_s()));
            if (prob(effectchance * rating) && Dm.truthy(await target_sillycone.flash_act(affect_silicon: TRUE)))
            {
                await target_sillycone.set_temp_blindness_if_lower(5 * SECONDS);
                to_chat(target_sillycone, span_danger(I18n.T(Tx.your_sensors_were_overloaded_by_a_laser)));
                outmsg = span_notice(I18n.T(Tx.you_overload_by_shining_at_sensors, target_sillycone, this, target_sillycone.p_their()));
                log_combat(user, target_sillycone, "shone in the sensors", this);
            }
            else
            {
                outmsg = span_warning(I18n.T(Tx.you_fail_to_overload_by_shining_at, target_sillycone, this, target_sillycone.p_their()));
                log_combat(user, target_sillycone, "attempted to shine in the sensors", this);
            }
        }
        //cameras: chance to EMP the camera
        else if (target is obj_machinery_camera)
        {
            obj_machinery_camera target_camera = (obj_machinery_camera)target;
            if (!Dm.truthy(target_camera.camera_enabled) && !Dm.truthy(target_camera.emped))
                outmsg = span_notice(I18n.T(Tx.you_point_at_but_it_seems_to, this, target_camera));
            else if (prob(effectchance * rating))
            {
                await target_camera.emp_act(EMP_HEAVY);
                outmsg = span_notice(I18n.T(Tx.you_hit_the_lens_of_with_temporarily, target_camera, this));
                log_combat(user, target_camera, "EMPed", this);
            }
            else
                outmsg = span_warning(I18n.T(Tx.you_miss_the_lens_of_with, target_camera, this));
        }

        //Make any mob with catlike instincts near the target face the target, with a chance of pouncing (moving) toward it.
        foreach (mob_living target_cat in Dm.each<mob_living>(view(1, targloc)))
        {
            if (!HAS_TRAIT(target_cat, TRAIT_CATLIKE_INSTINCT) || Dm.truthy(target_cat.is_blind()) || Dm.truthy(target_cat.incapacitated))
                continue;
            await target_cat.setDir(get_dir(target_cat, targloc)); // kitty always looks at the light
            if (target_cat.body_position == STANDING_UP)
            {
                if (prob(effectchance * rating))
                {
                    target_cat.visible_message(span_warning(I18n.T(Tx.makes_a_grab_for_the_light, target_cat)), span_userdanger(I18n.T(Tx.light)));
                    await target_cat.Move(targloc, get_dir(target_cat, targloc));
                    log_combat(user, target_cat, "moved with a laser pointer", this);
                }
                else
                    target_cat.visible_message(span_notice(I18n.T(Tx.looks_briefly_distracted_by_the_light, target_cat)), span_warning(I18n.T(Tx.youre_briefly_tempted_by_the_shiny_light)));
            }
            else
                target_cat.visible_message(span_notice(I18n.T(Tx.stares_at_the_light, target_cat)), span_warning(I18n.T(Tx.you_stare_at_the_light)));
        }
        //The pointer is shining, change its sprite to show
        icon_state = Dm.text("pointer_[]", pointer_icon_state);

        //setup pointer blip
        mutable_appearance laser = (mutable_appearance)mutable_appearance(Dm.resource("icons/obj/weapons/guns/projectiles.dmi"), Dm.str(pointer_icon_state));
        if (modifiers != null)
        {
            if (Dm.truthy(modifiers[ICON_X]))
                laser.pixel_w = Dm.num(text2num(modifiers[ICON_X])) - 16;
            if (Dm.truthy(modifiers[ICON_Y]))
                laser.pixel_z = Dm.num(text2num(modifiers[ICON_Y])) - 16;
        }
        else
        {
            laser.pixel_w = target.pixel_w + rand(-5, 5);
            laser.pixel_z = target.pixel_z + rand(-5, 5);
        }

        if (Dm.truthy(outmsg))
            to_chat(user, outmsg);
        else
            to_chat(user, span_info(I18n.T(Tx.you_point_at, this, target)));

        //we have successfully shone our pointer, reduce our battery depending on whether we have an extra lens or not
        energy -= crystal_lens != null ? 2 : 1;
        if (energy <= max_energy) //normal recharge, does not stop us from using the pointer
        {
            if (!Dm.truthy(recharging))
            {
                recharging = TRUE;
                START_PROCESSING(SSobj, this);
            }
            if (energy <= 0) //battery is completely dry, recharge the pointer to full then let us use it again
            {
                to_chat(user, span_warning(I18n.T(Tx.s_battery_is_overused_it_needs_time, this)));
                recharge_locked = TRUE;
            }
        }

        //flash a pointer blip at the target
        target.flick_overlay_view(laser, 1 * SECONDS);
        //reset pointer sprite
        icon_state = "pointer";
    }

    // tg: code/game/objects/items/devices/laserpointer.dm:326
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (diode == null)
        {
            recharging = FALSE;
            return PROCESS_KILL;
        }
        if (SPT_PROB(10 + diode.rating.GetValueOrDefault() * 10, seconds_per_tick)) //+10% chance per diode tier to recharge one use per process
        {
            energy += 1;
            if (energy >= max_energy)
            {
                energy = max_energy;
                recharging = FALSE;
                recharge_locked = FALSE;
                return base.process(seconds_per_tick, __extra);
            }
        }
        return null;
    }
}

// tg: code/game/objects/items/devices/laserpointer.dm:62
public partial class obj_item_laser_pointer_upgraded : obj_item_laser_pointer
{
    // tg: code/game/objects/items/devices/laserpointer.dm:62
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        diode = Dm.@new<obj_item_stock_parts_micro_laser_ultra>();
        return dot;
    }
}

// tg: code/game/objects/items/devices/laserpointer.dm:67
public partial class obj_item_laser_pointer_infinite_range : obj_item_laser_pointer
{
    // tg: code/game/objects/items/devices/laserpointer.dm:71
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        diode = Dm.@new<obj_item_stock_parts_micro_laser_quadultra>();
        return dot;
    }
}
