// Translated from tgstation (snapshot 1d99bd7f): code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The broken television (the meta central domain's), the institute's note that tells the number of the hotel's mystery room, Hilbert's
// hotel itself (the sphere, its rooms and their keepers, the bluespace turf, the storage) and the hotel door's peek, exit prompt and
// clicks. The hotel doctor's outfit, analyzer and the research facility's other items are elsewhere in this file's tg source. The var blocks are generated.

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:752
public partial class obj_structure_showcase_machinery_tv_broken : obj_structure_showcase_machinery_tv
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:756
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_overlay("television_broken");
        return dot;
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:2  GLOBAL_VAR_INIT(hhMysteryRoomNumber, rand(1, 999999))
public partial class datum_controller_global_vars
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:1  The turf of the storage room every hotel sphere keeps its stored rooms in
    public object hhStorageTurf;

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:1
    public virtual void InitGlobalhhStorageTurf()
    {
        hhStorageTurf = null;
        Dm.append(ref gvars_datum_init_order, nameof(hhStorageTurf));
    }

    public object hhMysteryRoomNumber;

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:2
    public virtual void InitGlobalhhMysteryRoomNumber()
    {
        hhMysteryRoomNumber = rand(1, 999999);
        Dm.append(ref gvars_datum_init_order, nameof(hhMysteryRoomNumber));
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:4
public partial class obj_item_hilbertshotel : obj_item
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        //Load templates
        Waiting.Detach(prepare_rooms()); // INVOKE_ASYNC(src, PROC_REF(prepare_rooms))
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:25
    public virtual async DmTask prepare_rooms()
    {
        hotelRoomTemp = (datum_map_template_hilbertshotel)await Dm.new_async(typeof(datum_map_template_hilbertshotel));
        hotelRoomTempEmpty = (datum_map_template_hilbertshotel_empty)await Dm.new_async(typeof(datum_map_template_hilbertshotel_empty));
        hotelRoomTempLore = (datum_map_template_hilbertshotel_lore)await Dm.new_async(typeof(datum_map_template_hilbertshotel_lore));
        area currentArea = get_area(this) as area;
        if (currentArea != null && currentArea.GetType() == typeof(area_ruin_space_has_grav_powered_hilbertresearchfacility_secretroom))
            ruinSpawned = TRUE;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:33
    public override object Destroy(float? force = null)
    {
        ejectRooms();
        return base.Destroy(force);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:37
    public override async DmTask<object> attack__proc(mob_living M = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(M.mind))
        {
            to_chat(user, span_notice(I18n.T("You invite [] to the hotel.", M)));
            await promptAndCheckIn(user, M);
        }
        else
            to_chat(user, span_warning(I18n.T("[] is not intelligent enough to understand how to use this device!", M)));
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:44
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        await promptAndCheckIn(user, user);
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:48
    public override async DmTask<object> attack_tk(mob user = null)
    {
        to_chat(user, span_notice(I18n.T("\\The [] actively rejects your mind as the bluespace energies surrounding it disrupt your telekinesis.", this)));
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:52  (the room number is asked with tgui's number prompt: BYOND's input() has no counterpart)
    public virtual async DmTask promptAndCheckIn(mob user = null, mob target = null)
    {
        object chosenRoomNumber;

        // Input text changes depending on if you're using this in yourself or someone else.
        if (user == target)
            chosenRoomNumber = await tgui_input_number(target, I18n.T("What number room will you be checking into?"), I18n.T("Room Number"), max_value: 2 * SHORT_REAL_LIMIT, min_value: -2 * SHORT_REAL_LIMIT, round_value: FALSE);
        else
            chosenRoomNumber = await tgui_input_number(target, I18n.T("[] is inviting you to enter \\the []. What number room will you be checking into?", user, this), I18n.T("Room Number"), max_value: 2 * SHORT_REAL_LIMIT, min_value: -2 * SHORT_REAL_LIMIT, round_value: FALSE);

        if (!Dm.truthy(chosenRoomNumber))
            return;
        float room = Dm.num(chosenRoomNumber);
        if (room > SHORT_REAL_LIMIT)
        {
            to_chat(target, span_warning(I18n.T("You have to check out the first [] rooms before you can go to a higher numbered one!", SHORT_REAL_LIMIT)));
            return;
        }
        if ((room < 1) || (room != round(room)))
        {
            to_chat(target, span_warning(I18n.T("That is not a valid room number!")));
            return;
        }

        // Orb is not adjacent to the target. No teleporties.
        if (!Dm.truthy(await Adjacent(target)))
            to_chat(target, span_warning(I18n.T("You too far away from \\the [] to enter it!", this)));

        // If the target is incapacitated after selecting a room, they're not allowed to teleport.
        if (Dm.truthy(target.incapacitated))
            to_chat(target, span_warning(I18n.T("You aren't able to activate \\the [] anymore!", this)));

        // Has the user thrown it away or otherwise disposed of it such that it's no longer in their hands or in some storage connected to them?
        if (!ReferenceEquals(get_atom_on_turf(this, typeof(mob)), user))
        {
            if (user == target)
                to_chat(user, span_warning(I18n.T("\\The [] is no longer in your possession!", this)));
            else
                to_chat(target, span_warning(I18n.T("\\The [] is no longer in the possession of []!", this, user)));
            return;
        }

        // If the player is using it on themselves, we've got some logic to deal with.
        // The user should drop the item before teleporting, but we're not going to force the item to be dropped if it can't be done normally...
        if (user == target)
        {
            // The item should be on the user or in the user's inventory somewhere.
            // However, if they're not holding it, it may be in a pocket? In a backpack? Who knows! Still, they can't just drop it to the floor anymore...
            if (!Dm.truthy(user.get_held_index_of_item(this)))
                to_chat(user, span_warning(I18n.T("You try to drop \\the [], but it's too late! It's no longer in your hands! Prepare for unforeseen consequences...", this)));
            // Okay, so they HAVE to be holding it here, because it's in their hand from the above check. Try to drop the item and if it fails, oh dear...
            else if (!Dm.truthy(await user.dropItemToGround(this)))
                to_chat(user, span_warning(I18n.T("You can't seem to drop \\the []! It must be stuck to your hand somehow! Prepare for unforeseen consequences...", this)));
        }

        if (storageTurf == null) //Blame subsystems for not allowing this to be in Initialize
        {
            if (GLOB.hhStorageTurf == null)
            {
                var storageTemp = (datum_map_template_hilbertshotelstorage)await Dm.new_async(typeof(datum_map_template_hilbertshotelstorage));
                var storageReservation = (datum_turf_reservation)await SSmapping.request_turf_block_reservation(1, 1, 1);
                var storage_turf = (turf)turf.dm_identity((turf)storageReservation.bottom_left_turfs[1]);
                await storageTemp.load(storage_turf);
                GLOB.hhStorageTurf = storage_turf;
            }
            else
                storageTurf = GLOB.hhStorageTurf;
        }
        if (Dm.truthy(await tryActiveRoom(room, target)))
            return;
        if (Dm.truthy(await tryStoredRoom(room, target)))
            return;
        await sendToNewRoom(room, target);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:112
    public virtual async DmTask<object> tryActiveRoom(object roomNumber = null, mob user = null)
    {
        if (Dm.truthy(activeRooms[Dm.text("[]", roomNumber)]))
        {
            var roomReservation = (datum_turf_reservation)activeRooms[Dm.text("[]", roomNumber)];
            do_sparks(3, FALSE, get_turf(user));
            var room_bottom_left = (turf)turf.dm_identity((turf)roomReservation.bottom_left_turfs[1]);
            await user.forceMove((atom)locate(
                room_bottom_left.x + hotelRoomTemp.landingZoneRelativeX,
                room_bottom_left.y + hotelRoomTemp.landingZoneRelativeY,
                room_bottom_left.z));
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:125
    public virtual async DmTask<object> tryStoredRoom(object roomNumber = null, mob user = null)
    {
        if (Dm.truthy(storedRooms[Dm.text("[]", roomNumber)]))
        {
            var roomReservation = (datum_turf_reservation)await SSmapping.request_turf_block_reservation(hotelRoomTemp.width, hotelRoomTemp.height, 1);
            var room_turf = (turf)turf.dm_identity((turf)roomReservation.bottom_left_turfs[1]);
            await hotelRoomTempEmpty.load(room_turf);
            room_turf = (turf)turf.dm_identity(room_turf); // the load replaced the corner's turf; tg's reference names the new one
            obj_item_abstracthotelstorage storage_obj = null;
            foreach (obj_item_abstracthotelstorage hotel_storage in Dm.each<obj_item_abstracthotelstorage>(storageTurf))
            {
                if (Dm.eq(hotel_storage.roomNumber, roomNumber) && hotel_storage.parentSphere == this)
                {
                    storage_obj = hotel_storage;
                    break;
                }
            }
            float turfNumber = 1;
            var stored = (DmList)storedRooms[Dm.text("[]", roomNumber)];
            for (float x = 0; x <= hotelRoomTemp.width - 1; x++)
            {
                for (float y = 0; y <= hotelRoomTemp.height - 1; y++)
                {
                    foreach (atom_movable atom in Dm.each<atom_movable>(stored[turfNumber]))
                    {
                        if (atom.loc is obj_item_abstracthotelstorage) //Don't want to recall something thats been moved
                        {
                            await atom.forceMove((atom)locate(
                                room_turf.x + x,
                                room_turf.y + y,
                                room_turf.z));
                            if (storage_obj != null && Dm.@in(atom, storage_obj.wallmounted_contents))
                            {
                                if (atom is obj stored_in)
                                    await stored_in.find_and_mount_on_atom();
                            }
                        }
                    }
                    turfNumber++;
                }
            }
            qdel(storage_obj);
            storedRooms.Remove(Dm.text("[]", roomNumber));
            activeRooms[Dm.text("[]", roomNumber)] = roomReservation;
            linkTurfs(roomReservation, roomNumber);
            do_sparks(3, FALSE, get_turf(user));
            await user.forceMove((atom)locate(
                room_turf.x + hotelRoomTemp.landingZoneRelativeX,
                room_turf.y + hotelRoomTemp.landingZoneRelativeY,
                room_turf.z));
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:163
    public virtual async DmTask sendToNewRoom(object roomNumber = null, mob user = null)
    {
        var roomReservation = (datum_turf_reservation)await SSmapping.request_turf_block_reservation(hotelRoomTemp.width, hotelRoomTemp.height, 1);
        var bottom_left = (turf)turf.dm_identity((turf)roomReservation.bottom_left_turfs[1]);
        datum_map_template_hilbertshotel load_from = hotelRoomTemp;

        if (Dm.truthy(ruinSpawned) && Dm.eq(roomNumber, GLOB.hhMysteryRoomNumber))
            load_from = hotelRoomTempLore;

        await load_from.load(bottom_left);
        bottom_left = (turf)turf.dm_identity(bottom_left); // the load replaced the corner's turf; tg's reference names the new one
        activeRooms[Dm.text("[]", roomNumber)] = roomReservation;
        linkTurfs(roomReservation, roomNumber);
        do_sparks(3, FALSE, get_turf(user));
        await user.forceMove((atom)locate(
            bottom_left.x + hotelRoomTemp.landingZoneRelativeX,
            bottom_left.y + hotelRoomTemp.landingZoneRelativeY,
            bottom_left.z));
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:181
    public virtual void linkTurfs(datum_turf_reservation currentReservation = null, object currentRoomnumber = null)
    {
        var room_bottom_left = (turf)turf.dm_identity((turf)currentReservation.bottom_left_turfs[1]);
        var currentArea = (area_misc_hilbertshotel)get_area(room_bottom_left);
        currentArea.name = Dm.text("Hilbert's Hotel Room []", currentRoomnumber);
        currentArea.parentSphere = this;
        currentArea.storageTurf = storageTurf as turf;
        currentArea.roomnumber = Dm.num(currentRoomnumber);
        currentArea.reservation = currentReservation;

        // the reservation lists the cells' turfs from before the template replaced them
        foreach (object reserved in Dm.each(currentReservation.reserved_turfs))
        {
            var current = turf.dm_identity((turf)reserved);
            if (current is turf_closed_indestructible_hoteldoor door)
            {
                door.parentSphere = this;
                door.desc = Dm.text("The door to this hotel room. The placard reads 'Room []'. Strangely, this door doesn't even seem openable. The doorknob, however, seems to buzz with unusual energy...<br/>[]", currentRoomnumber, span_info(I18n.T("Alt-Click to look through the peephole.")));
            }
            else if (current is turf_open_space_bluespace BSturf)
                BSturf.parentSphere = this;
        }
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:200
    public virtual void ejectRooms()
    {
        if (Dm.truthy(length(activeRooms)))
        {
            foreach ((object active_room, object turf_reservation) in Dm.pairs(activeRooms))
            {
                var room = (datum_turf_reservation)turf_reservation;
                var room_bottom_left = (turf)turf.dm_identity((turf)room.bottom_left_turfs[1]);
                for (float i = 0; i <= hotelRoomTemp.width - 1; i++)
                {
                    for (float j = 0; j <= hotelRoomTemp.height - 1; j++)
                    {
                        foreach (atom_movable atom in Dm.each<atom_movable>(locate(room_bottom_left.x + i, room_bottom_left.y + j, room_bottom_left.z)))
                        {
                            if (atom is mob mob_atom && Dm.truthy(mob_atom.mind))
                                to_chat(mob_atom, span_warning(I18n.T("As the sphere breaks apart, you're suddenly ejected into the depths of space!")));
                            Waiting.NoSleep(atom.forceMove(random_space_turf()));
                        }
                    }
                }
                qdel(room);
            }
        }

        if (Dm.truthy(length(storedRooms)))
        {
            foreach (object room in Dm.each(storedRooms))
            {
                var atom_list = (DmList)storedRooms[room];
                // storedRooms[room] is one list of atoms for each turf of the room, so this typed loop finds no atom in it: tg's stored rooms are
                // not ejected with the sphere
                foreach (atom_movable atom in Dm.each<atom_movable>(atom_list))
                    Waiting.NoSleep(atom.forceMove(random_space_turf()));
            }
        }
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:211  A random turf of the crosslinked (space) levels, as ejectRooms picks it for each atom
    private static turf random_space_turf()
    {
        float max = Dm.world.maxx - TRANSITIONEDGE;
        float min = 1 + TRANSITIONEDGE;
        DmList possible_transtitons = Dm.list();
        foreach (object z_level in Dm.each(SSmapping.z_list))
        {
            var space_level = (datum_space_level)z_level;
            if (Dm.eq(space_level.linkage, CROSSLINKED))
                Dm.append(ref possible_transtitons, space_level.z_value);
        }
        object _z = pick(possible_transtitons);
        float _x = rand(min, max);
        float _y = rand(min, max);
        return (turf)locate(_x, _y, Dm.num(_z));
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:284
public partial class turf_open_space_bluespace : turf_open_space
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:293
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(update_icon_state());
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:297
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.str(base_icon_state);
        return await base.update_icon_state(__extra);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:301
    public override async DmTask<object> Entered(atom_movable arrived = null, atom old_loc = null, DmList old_locs = null)
    {
        object dot = await base.Entered(arrived, old_loc, old_locs);
        if (parentSphere != null && Dm.truthy(await arrived.forceMove(get_turf(parentSphere) as atom)))
            do_sparks(3, FALSE, get_turf(arrived));
        return dot;
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:431  The room's area: it keeps the room while someone with a mind is in it
// and stores the room's contents when the last of them leaves
public partial class area_misc_hilbertshotel : area_misc
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:446
    public override async DmTask<object> Entered(atom_movable arrived = null, atom old_area = null, DmList old_locs = null)
    {
        object dot = await base.Entered(arrived, old_area, old_locs);
        if (arrived is obj_item_hilbertshotel)
            await relocate((obj_item_hilbertshotel)arrived);
        DmList hotels = (DmList)arrived.get_all_contents_type(typeof(obj_item_hilbertshotel));
        foreach (obj_item_hilbertshotel hotel_item in Dm.each<obj_item_hilbertshotel>(hotels))
        {
            if (parentSphere == hotel_item)
                await relocate(hotel_item);
        }
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:455
    public virtual async DmTask relocate(obj_item_hilbertshotel hotel_item = null)
    {
        if (prob(0.135685f)) //Because screw you
        {
            qdel(hotel_item);
            return;
        }

        // Prepare for...
        var unforeseen_consequences = get_atom_on_turf(hotel_item, typeof(mob_living)) as mob_living;

        // Turns out giving anyone who grabs a Hilbert's Hotel a free, complementary warp whistle is probably bad.
        // Let's gib the last person to have selected a room number in it.
        if (unforeseen_consequences != null)
        {
            to_chat(unforeseen_consequences, span_warning(I18n.T("\\The [] starts to resonate. Forcing it to enter itself induces a bluespace paradox, violently tearing your body apart.", hotel_item)));
            unforeseen_consequences.investigate_log(Dm.text("has been gibbed by using [] while inside of it.", hotel_item), INVESTIGATE_DEATHS);
            await unforeseen_consequences.gib(DROP_ALL_REMAINS);
        }

        turf targetturf = find_safe_turf() as turf;
        if (targetturf == null)
        {
            if (Dm.truthy(length(GLOB.blobstart)))
                targetturf = get_turf(pick(GLOB.blobstart)) as turf;
            else
                throw Dm.CRASH("Unable to find a blobstart landmark", "code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm", 475);
        }

        log_game(Dm.text("[] entered itself. Moving it to [].", hotel_item, loc_name(targetturf)));
        message_admins(Dm.text("[] entered itself. Moving it to [].", hotel_item, ADMIN_VERBOSEJMP(targetturf)));
        hotel_item.visible_message(span_danger(I18n.T("[] almost implodes in upon itself, but quickly rebounds, shooting off into a random point in space!", hotel_item)));
        await hotel_item.forceMove(targetturf);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:482
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        object dot = await base.Exited(gone, direction);
        if (gone is mob gone_mob && Dm.truthy(gone_mob.mind))
        {
            bool still_populated = false;
            DmList current_living_mobs = (DmList)get_all_contents_type(typeof(mob_living)); //Got to catch anyone hiding in anything
            foreach (mob_living living_mob in Dm.each<mob_living>(current_living_mobs)) //Check to see if theres any sentient mobs left.
            {
                if (Dm.truthy(living_mob.mind))
                {
                    still_populated = true;
                    break;
                }
            }
            if (!still_populated)
                await storeRoom();
        }
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:496
    public virtual async DmTask storeRoom()
    {
        var room_bottom_left = (turf)turf.dm_identity((turf)reservation.bottom_left_turfs[1]);
        var room_top_right = (turf)turf.dm_identity((turf)reservation.top_right_turfs[1]);
        float roomSize =
            ((room_top_right.x - room_bottom_left.x) + 1) *
            ((room_top_right.y - room_bottom_left.y) + 1);
        var storage = new object[(int)roomSize];
        float turfNumber = 1;
        var storageObj = Dm.@new<obj_item_abstracthotelstorage>(storageTurf);
        storageObj.roomNumber = roomnumber;
        storageObj.parentSphere = parentSphere;
        storageObj.name = Dm.text("Room [] Storage", roomnumber);
        for (float x = 0; x <= parentSphere.hotelRoomTemp.width - 1; x++)
        {
            for (float y = 0; y <= parentSphere.hotelRoomTemp.height - 1; y++)
            {
                DmList turfContents = Dm.list();
                foreach (atom_movable atom in Dm.each<atom_movable>(locate(room_bottom_left.x + x, room_bottom_left.y + y, room_bottom_left.z)))
                {
                    if (ismob(atom) && !isliving(atom))
                        continue; //Don't want to store ghosts
                    turfContents.Add(atom);
                    if (HAS_TRAIT(atom, TRAIT_WALLMOUNTED))
                    {
                        LAZYADD(ref storageObj.wallmounted_contents, atom);
                        qdel(atom.GetComponent(typeof(datum_component_atom_mounted)));
                    }
                    await atom.forceMove(storageObj);
                }
                storage[(int)turfNumber - 1] = turfContents;
                turfNumber++;
            }
        }
        parentSphere.storedRooms[Dm.text("[]", roomnumber)] = Dm.list(storage);
        parentSphere.activeRooms.Remove(Dm.text("[]", roomnumber));
        QDEL_NULL(ref reservation);
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:534  Where a stored room's contents wait: inside this object, out of the world
public partial class obj_item_abstracthotelstorage : obj_item
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:544
    public override async DmTask<object> Entered(atom_movable arrived = null, atom old_loc = null, DmList old_locs = null)
    {
        if (arrived is obj_machinery_light entered_light)
            entered_light.end_processing();
        object dot = await base.Entered(arrived, old_loc, old_locs);
        if (arrived is mob target)
            ADD_TRAIT(target, TRAIT_NO_TRANSFORM, REF(this));
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:553
    public override object Destroy(float? force = null)
    {
        LAZYNULL(ref wallmounted_contents);
        return base.Destroy(force);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:557
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        object dot = await base.Exited(gone, direction);
        if (gone is mob target)
            REMOVE_TRAIT(target, TRAIT_NO_TRANSFORM, REF(this));
        if (gone is obj_machinery_light exited_light)
            exited_light.begin_processing();
        return dot;
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:651
public partial class obj_item_paper_crumpled_ruins_note_institute : obj_item_paper_crumpled_ruins
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:654
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        default_raw_text = Dm.text("Note to the Institute<br>\n\tIf you're reading this, I hope you're from the Institute. First things first, I should apologise. I won't be coming back to teach in the new semester.<br>\n\tWe've made some powerful enemies. Very powerful. More powerful than any of you can imagine, and so we can't come back.<br>\n\tSo, we've made the decision to vanish. Perhaps more literally than you might think. Do not try to find us- for your own safety.<br>\n\tI've left some of our effects in the Hotel. Room number <u>[]</u>. To anyone who should know, that should make sense.<br>\n\tBest of luck with the research. From all of us in the Hilbert Group, it's been a pleasure working with you.<br>\n\t- David, Phil, Fiona and Jen", uppertext(num2hex(GLOB.hhMysteryRoomNumber, 0)));
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:306  The hotel room's way out (and the peephole of the door on the
// hotel item's side). The var block is generated.
public partial class turf_closed_indestructible_hoteldoor : turf_closed_indestructible
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:314
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        register_context();
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:318
    public override object Destroy(float? force = null)
    {
        LAZYNULL(ref peeking_users);
        return base.Destroy(force);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:322
    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        object dot = base.add_context(source, context, held_item, user);
        context[SCREENTIP_CONTEXT_ALT_LMB] = I18n.T("Peek through");
        return CONTEXTUAL_SCREENTIP_SET;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:328  Cancels the peeking of anyone peeking out of this door when the turf changes
    public override async DmTask<object> ChangeTurf(object path = null, DmList new_baseturfs = null, object flags = null)
    {
        foreach (mob user in Dm.each<mob>(peeking_users))
            cancel_peek(user);
        return await base.ChangeTurf(path, new_baseturfs, flags);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:334  Cancels the peeking of anyone peeking out of this door while they are deleted
    public virtual void on_peeker_qdeleted(datum source = null, object force = null)
    {
        LAZYREMOVE(ref peeking_users, source);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:339  Cancels a user's peeking
    public virtual void cancel_peek(mob user = null)
    {
        foreach (datum_action_peephole_cancel cancel_action in Dm.each<datum_action_peephole_cancel>(user.actions))
            Waiting.Detach(cancel_action.Trigger()); // INVOKE_ASYNC(cancel_action, TYPE_PROC_REF(/datum/action/peephole_cancel, Trigger))
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:343
    public virtual async DmTask<object> promptExit(mob_living user = null)
    {
        if (!isliving(user))
            return null;
        if (user.mind == null)
            return null;
        if (parentSphere == null)
        {
            to_chat(user, span_warning(I18n.T("The door seems to be malfunctioning and refuses to operate!")));
            return null;
        }
        if (Dm.eq(await tgui_alert(user, I18n.T("Hilbert's Hotel would like to remind you that while we will do everything we can to protect the belongings you leave behind, we make no guarantees of their safety while you're gone, especially that of the health of any living creatures. With that in mind, are you ready to leave?"), I18n.T("Exit"), Dm.list("Leave", "Stay")), "Leave"))
        {
            if (HAS_TRAIT(user, TRAIT_IMMOBILIZED) || get_dist(get_turf(this), get_turf(user)) > 1) //no teleporting around if they're dead or moved away during the prompt.
                return null;
            await user.forceMove(get_turf(parentSphere));
            do_sparks(3, FALSE, get_turf(user));
        }
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:357
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        if (!isobserver(user) || parentSphere == null)
            return await base.attack_ghost(user);
        await user.forceMove(get_turf(parentSphere));
        return null;
    }

    //If only this could be simplified...
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:363
    public override async DmTask<object> attack_tk(mob user = null)
    {
        return null; //need to be close.
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:366
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:369
    public override async DmTask<object> attack_animal(mob user = null, DmList modifiers = null)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:372
    public override async DmTask<object> attack_paw(mob user = null, DmList modifiers = null)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:375
    public override async DmTask<object> attack_hulk(mob_living_carbon_human user = null, params object[] __extra)
    {
        await promptExit(user);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:378
    public override async DmTask<object> attack_larva(mob user = null, DmList modifiers = null)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:381
    public override async DmTask<object> attack_robot(mob user = null, object modifiers = null)
    {
        if (get_dist(get_turf(this), get_turf(user)) <= 1)
            await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:385
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        if (Dm.truthy(user.is_blind()))
        {
            to_chat(user, span_warning(I18n.T("Drats! Your vision is too poor to use this!")));
            return CLICK_ACTION_BLOCKING;
        }

        to_chat(user, span_notice(I18n.T("You peek through the door's bluespace peephole...")));
        await user.reset_perspective(parentSphere);
        var peephole_cancel_action = Dm.@new<datum_action_peephole_cancel>();
        peephole_cancel_action.door = this;
        user.overlay_fullscreen("remote_view", typeof(atom_movable_screen_fullscreen_impaired), 1);
        await peephole_cancel_action.Grant(user);
        LAZYADD(ref peeking_users, user);
        RegisterSignal(user, COMSIG_MOVABLE_MOVED, nameof(check_eye));
        RegisterSignal(user, COMSIG_QDELETING, nameof(on_peeker_qdeleted));
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:401
    public virtual void check_eye(mob user = null, atom oldloc = null, object direction = null)
    {
        if (get_dist(get_turf(this), get_turf(user)) < 2)
            return;
        cancel_peek(user);
        UnregisterSignal(user, COMSIG_QDELETING);
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:408
public partial class datum_action_peephole_cancel : datum_action
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:415
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;
        to_chat(owner, span_warning(I18n.T("You move away from the peephole.")));
        await owner.reset_perspective();
        owner.clear_fullscreen("remote_view", 0);
        door?.UnregisterSignal(owner, COMSIG_MOVABLE_MOVED);
        if (door != null)
            LAZYREMOVE(ref door.peeking_users, owner);
        qdel(this);
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:426
    public override object Destroy(float? force = null)
    {
        door = null;
        return base.Destroy(force);
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:574
public partial class obj_item_analyzer_hilbertsanalyzer : obj_item_analyzer
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:579
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (interacting_with is not obj_item_hilbertshotel sphere)
            return await base.interact_with_atom(interacting_with, user, modifiers);
        if (!Dm.truthy(await interacting_with.IsReachableBy(user)))
        {
            to_chat(user, span_warning(I18n.T("It's too far away to scan!")));
            return ITEM_INTERACT_BLOCKING;
        }
        if (Dm.truthy(length(sphere.activeRooms)))
        {
            to_chat(user, I18n.T("Currently Occupied Rooms:"));
            foreach (object roomnumber in Dm.each(sphere.activeRooms))
                to_chat(user, Dm.text("[]", roomnumber));
        }
        else
            to_chat(user, I18n.T("No currenty occupied rooms."));
        if (Dm.truthy(sphere.storedRooms.len))
        {
            to_chat(user, I18n.T("Vacated Rooms:"));
            foreach (object roomnumber in Dm.each(sphere.storedRooms))
                to_chat(user, Dm.text("[]", roomnumber));
        }
        else
            to_chat(user, I18n.T("No vacated rooms."));
        return ITEM_INTERACT_SUCCESS;
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:636
public partial class datum_outfit_doctorhilbert : datum_outfit
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:644
    public override async DmTask pre_equip(mob_living_carbon_human hilbert = null, float? visuals_only = null)
    {
        await base.pre_equip(hilbert, visuals_only);
        if (!Dm.truthy(visuals_only))
        {
            hilbert.gender = MALE;
            await hilbert.update_body();
        }
    }
}
