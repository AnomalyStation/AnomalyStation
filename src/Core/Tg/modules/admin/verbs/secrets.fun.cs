// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/secrets.dm (the "fun" buttons and the procs at the file's end)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using System.Collections.Generic;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_admin_verbs_secrets_fun;

namespace Anomaly.Core.Tg;

public partial class datum_controller_global_vars
{
    // tg: code/modules/admin/verbs/secrets.dm:1
    public datum_everyone_is_an_antag_controller everyone_an_antag;
}

public partial class datum_secrets_menu
{
    // tg: code/modules/admin/verbs/secrets.dm:42  #define THUNDERDOME_TEMPLATE_FILE
    private const string THUNDERDOME_TEMPLATE_FILE = "admin_thunderdome.dmm";

    private const int PORTAL_MAX_COUNT = 100;

    // tg: code/modules/admin/verbs/secrets.dm:128  the "tdomereset" button
    private async DmTask reset_thunderdome()
    {
        object delete_mobs = await tgui_alert(usr, "Clear all mobs?", "Thunderdome Reset", Dm.list("Yes", "No", "Cancel"));
        if (!Dm.truthy(delete_mobs) || Dm.eq(delete_mobs, "Cancel"))
            return;
        var thunderdome = GLOB.areas_by_type[typeof(area_centcom_tdome_arena)] as area;
        var thunderdome_template = SSmapping.map_templates[THUNDERDOME_TEMPLATE_FILE] as datum_map_template;
        if (thunderdome == null || thunderdome_template == null)
        {
            to_chat(holder, span_warning(I18n.T(Tx.this_world_has_no_thunderdome)), confidential: TRUE);
            return;
        }

        log_admin(Dm.text("[] reset the thunderdome to default with delete_mobs marked as [].", key_name(holder), delete_mobs));
        message_admins(span_adminnotice(Dm.text("[] reset the thunderdome to default with delete_mobs marked as [].", key_name_admin(holder), delete_mobs)));

        if (Dm.eq(delete_mobs, "Yes"))
        {
            foreach (mob_living mob in Dm.each<mob_living>(thunderdome))
                qdel(mob); //Clear mobs
        }
        foreach (obj @object in Dm.each<obj>(thunderdome))
        {
            if (@object is not obj_machinery_camera)
                qdel(@object); //Clear objects
        }

        thunderdome_template.should_place_on_top = FALSE;
        // an area's x and y are those of its first turf in the world's order
        turf first = null;
        foreach (turf T in Dm.each<turf>(thunderdome))
        {
            if (first == null || T.z < first.z || (T.z == first.z && (T.y < first.y || (T.y == first.y && T.x < first.x))))
                first = T;
        }
        var thunderdome_corner = locate(first.x - 3, first.y - 1, first.z) as turf; // tg's z is 1, its CentCom; here z 1 is the station
        await thunderdome_template.load(thunderdome_corner);
    }

    // tg: code/modules/admin/verbs/secrets.dm:468  the "anime" button
    private async DmTask chinese_cartoons()
    {
        object animetype = await tgui_alert(usr, "Would you like to have the clothes be changed?", "", Dm.list("Yes", "No", "Cancel"));
        object droptype = null;
        if (Dm.eq(animetype, "Yes"))
            droptype = await tgui_alert(usr, "Make the uniforms Nodrop?", "", Dm.list("Yes", "No", "Cancel"));
        if (Dm.eq(animetype, "Cancel") || Dm.eq(droptype, "Cancel"))
            return;
        SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Chinese Cartoons"));
        message_admins(Dm.text("[] made everything kawaii.", key_name_admin(holder)));
        foreach (mob_living_carbon_human human_mob in Dm.each_cast<mob_living_carbon_human>(GLOB.human_list.Copy()))
        {
            Dm.output_to(human_mob, sound(((datum_centcom_announcer)SSstation.announcer).event_sounds[ANNOUNCER_ANIMES])); // SEND_SOUND

            if (!Dm.eq(((datum_species)human_mob.dna.species).id, SPECIES_HUMAN))
            {
                to_chat(human_mob, span_warning(I18n.T(Tx.youre_not_kawaii_enough_for_this)), confidential: TRUE);
                continue;
            }
            if (Dm.eq(human_mob.dna.features[FEATURE_TAIL_CAT], "None") || Dm.eq(human_mob.dna.features[FEATURE_EARS], "None"))
            {
                var ears = Dm.@new<obj_item_organ_ears_cat>();
                var tail = Dm.@new<obj_item_organ_tail_cat>();
                await ears.Insert(human_mob, movement_flags: DELETE_IF_REPLACED);
                await tail.Insert(human_mob, movement_flags: DELETE_IF_REPLACED);
            }
            //John Robust -> Robust-kun
            string[] honorifics = Dm.eq(human_mob.gender, MALE) ? new[] { "kun" } : Dm.eq(human_mob.gender, FEMALE) ? new[] { "chan", "tan" } : new[] { "san" };
            string[] names = Dm.str(human_mob.real_name).Split(' ');
            string forename = names.Length > 1 ? names[1] : names[0];
            string newname = Dm.text("[]-[]", forename, honorifics[(int)rand(0, honorifics.Length - 1)]);
            await human_mob.fully_replace_character_name(human_mob.real_name, newname);
            await human_mob.update_body_parts();
            if (Dm.eq(animetype, "Yes"))
            {
                var seifuku = (Type)pick(typesof(typeof(obj_item_clothing_under_costume_seifuku)) as DmList);
                var anime_uniform = (obj_item_clothing_under)Dm.@new(seifuku);
                var olduniform = human_mob.w_uniform as obj_item;
                await human_mob.temporarilyRemoveItemFromInventory(olduniform, TRUE, FALSE);
                await human_mob.equip_to_slot_or_del(anime_uniform, ITEM_SLOT_ICLOTHING);
                qdel(olduniform);
                if (Dm.eq(droptype, "Yes"))
                    ADD_TRAIT(anime_uniform, TRAIT_NODROP, ADMIN_TRAIT);
            }
        }
    }

    // tg: code/modules/admin/verbs/secrets.dm:677  the "makeNerd" button
    private async DmTask make_nerd()
    {
        object spawnpoint = Dm.truthy(length(GLOB.blobstart)) ? pick(GLOB.blobstart) : null;
        object teamsize_answer = await tgui_input_number(usr, "How many drones?", "N.E.R.D. team size", 2, 100, 0);
        float teamsize = Dm.num(teamsize_answer);
        if (teamsize <= 0 || spawnpoint == null)
            return;

        var candidates = await SSpolling.poll_ghost_candidates(
            I18n.T(Tx.do_you_wish_to_be_considered_for, span_notice(I18n.T(Tx.nanotrasen_emergency_response_drone))),
            check_jobban: ROLE_DRONE, alert_pic: typeof(mob_living_basic_drone_classic), role_name_text: I18n.T(Tx.nanotrasen_emergency_response_drone)) as DmList;

        while (Dm.truthy(length(candidates)) && teamsize > 0)
        {
            var chosen_candidate = (mob)pick(candidates);
            Dm.remove(candidates, chosen_candidate);
            var nerd = (mob_living_basic_drone_classic)await Dm.new_async(typeof(mob_living_basic_drone_classic), spawnpoint);
            nerd.PossessByPlayer(chosen_candidate.key);
            nerd.log_message("has been selected as a Nanotrasen emergency response drone.", LOG_GAME);
            teamsize--;
        }
    }

    // tg: code/modules/admin/verbs/secrets.dm:323  the "customportal" button
    // DEVIATION(DV1035): present_pref_like_picker's one settings window is one tgui prompt per setting, in the window's order
    private async DmTask custom_portal_storm()
    {
        message_admins(Dm.text("[] is creating a custom portal storm...", key_name(holder)));

        Type path_to_spawn = await pick_portal_type("Path to spawn", typeof(mob_living), typeof(mob_living_basic_bee));
        if (path_to_spawn == null)
            return;
        Type outfit = await pick_portal_type("Outfit if human", typeof(datum_outfit), typeof(datum_outfit));
        if (outfit == null)
            return;
        object amount_answer = await tgui_input_number(usr, "Number per portal", "Customize Portal Storm", 1, PORTAL_MAX_COUNT, 0);
        object portalnum_answer = amount_answer == null ? null : await tgui_input_number(usr, "Number of total portals", "Customize Portal Storm", 10, PORTAL_MAX_COUNT, 0);
        if (portalnum_answer == null)
            return;
        int amount = (int)Dm.num(amount_answer);
        int portalnum = (int)Dm.num(portalnum_answer);
        object offerghosts = await tgui_alert(usr, "Get ghosts to play mobs", "Customize Portal Storm", Dm.list("No", "Yes"));
        if (offerghosts == null)
            return;
        object minplayers = 1, ghostpoll = null, playersonly = "No";
        if (Dm.eq(offerghosts, "Yes"))
        {
            minplayers = await tgui_input_number(usr, "Minimum number of ghosts", "Customize Portal Storm", 1, PORTAL_MAX_COUNT, 0);
            playersonly = await tgui_alert(usr, "Only spawn ghost-controlled mobs", "Customize Portal Storm", Dm.list("No", "Yes"));
            ghostpoll = await tgui_input_text(usr, "Ghost poll question", "Customize Portal Storm", "Do you want to play as %TYPE% portal invader?", max_length: 200);
            if (minplayers == null || playersonly == null || ghostpoll == null)
                return;
        }
        object delay_answer = await tgui_input_number(usr, "Time between portals, in deciseconds", "Customize Portal Storm", 50, 6000, 0);
        if (delay_answer == null)
            return;
        object color = await tgui_color_picker(usr, "Portal color", "Customize Portal Storm", COLOR_VIBRANT_LIME);
        if (color == null)
            return;
        object playlightning = await tgui_alert(usr, "Play lightning sounds on announcement", "Customize Portal Storm", Dm.list("Yes", "No"));
        object announce_players = await tgui_alert(usr, "Make an announcement", "Customize Portal Storm", Dm.list("Yes", "No"));
        if (playlightning == null || announce_players == null)
            return;
        object announcement = null;
        if (Dm.eq(announce_players, "Yes"))
        {
            announcement = await tgui_input_text(usr, "Announcement", "Customize Portal Storm", "Massive bluespace anomaly detected en route to %STATION%. Brace for impact.", max_length: 400);
            if (announcement == null)
                return;
        }

        if (amount < 1 || portalnum < 1)
        {
            to_chat(holder, span_warning(I18n.T(Tx.number_of_portals_and_mobs_to_spawn)), confidential: TRUE);
            return;
        }

        DmList candidates = Dm.list();
        if (Dm.eq(offerghosts, "Yes"))
        {
            candidates = await SSpolling.poll_ghost_candidates(Dm.str(ghostpoll).Replace("%TYPE%", Dm.str(Dm.initial(path_to_spawn, (atom a) => a.name))),
                check_jobban: ROLE_TRAITOR, alert_pic: path_to_spawn, role_name_text: I18n.T(Tx.portal_storm)) as DmList ?? Dm.list();
            if (Dm.num(length(candidates)) < Dm.num(minplayers))
            {
                message_admins(Dm.text("Not enough players signed up to create a portal storm, the minimum was [] and the number of signups []", minplayers, length(candidates)));
                return;
            }
        }

        if (Dm.eq(announce_players, "Yes"))
            Waiting.Detach(portal_announce(Dm.str(announcement), Dm.eq(playlightning, "Yes")));

        DmList storm_appearances = Dm.list();
        for (int offset = 0; offset <= SSmapping.max_plane_offset; offset++)
        {
            var storm = (mutable_appearance)mutable_appearance("icons/obj/machines/engine/energy_ball.dmi", "energy_ball_fast", FLY_LAYER);
            storm.plane = GET_NEW_PLANE(ABOVE_GAME_PLANE, offset); // SET_PLANE_W_SCALAR(storm, ABOVE_GAME_PLANE, offset)
            storm.color = color;
            Dm.append(storm_appearances, storm);
        }

        message_admins(Dm.text("[] has created a customized portal storm that will spawn [] portals, each of them spawning [] of []", key_name_admin(holder), portalnum, amount, path_to_spawn));
        log_admin(Dm.text("[] has created a customized portal storm that will spawn [] portals, each of them spawning [] of []", key_name(holder), portalnum, amount, path_to_spawn));

        float delay = Dm.num(delay_answer);
        for (int i = 1; i <= portalnum; i++)
        {
            if (Dm.truthy(length(candidates))) // if we're spawning players, gotta be a little tricky and also not spawn players on top of NPCs
            {
                DmList ghostcandidates = Dm.list();
                for (int j = 1, n = (int)Math.Min(amount, Dm.num(length(candidates))); j <= n; j++)
                {
                    Dm.append(ghostcandidates, pick_n_take(candidates));
                    _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(do_portal_spawn), get_random_station_turf(), path_to_spawn, Dm.length(ghostcandidates), storm_appearances, ghostcandidates, outfit), i * delay, file: "code/modules/admin/verbs/secrets.dm", line: 399);
                }
            }
            else if (!Dm.eq(playersonly, "Yes"))
                _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(do_portal_spawn), get_random_station_turf(), path_to_spawn, amount, storm_appearances, null, outfit), i * delay, file: "code/modules/admin/verbs/secrets.dm", line: 402);
        }
    }

    private async DmTask<Type> pick_portal_type(string desc, Type root, Type value)
    {
        var types = Dm.list();
        foreach (Type type in Dm.each_cast<Type>(subtypesof(root) as DmList))
        {
            // a mob type whose code is not translated would run its parent's
            if (root == typeof(mob_living) && Attribute.IsDefined(type, typeof(DmGeneratedOnlyAttribute), inherit: false))
                continue;
            types.Add(type);
        }
        object keep = await tgui_alert(usr, Dm.text("[] (now [])", desc, value), "Customize Portal Storm", Dm.list("Keep", "Change", "Cancel"));
        if (Dm.eq(keep, "Keep"))
            return value;
        if (!Dm.eq(keep, "Change"))
            return null;
        return await pick_closest_path(null, make_types_fancy(types) as DmList) as Type;
    }
}

public static partial class GlobalProcs
{
    // tg: code/modules/admin/verbs/admin.dm:266
    public static async DmTask mass_immerse(float remove = FALSE)
    {
        foreach (mob_living_carbon M in Dm.each<mob_living_carbon>(GLOB.mob_list.Copy()))
            await immerse_player(M, toggle: FALSE, remove: remove);
    }

    // tg: code/modules/admin/verbs/secrets.dm:729
    public static async DmTask portal_announce(string announcement, bool playlightning)
    {
        if (playlightning)
        {
            sound_to_playing_players("sound/effects/magic/lightning_chargeup.ogg");
            await sleep(8 * SECONDS);
        }
        priority_announce(announcement.Replace("%STATION%", Dm.str(station_name())));
        if (playlightning)
        {
            await sleep(2 * SECONDS);
            sound_to_playing_players("sound/effects/magic/lightningbolt.ogg");
        }
    }

    /// Spawns a portal storm that spawns in sentient/non sentient mobs
    /// portal_appearance is a list in the form (turf's plane offset + 1) -> appearance to use
    // tg: code/modules/admin/verbs/secrets.dm:741
    public static async DmTask do_portal_spawn(turf loc = null, Type mobtype = null, float numtospawn = 0, DmList portal_appearance = null, DmList players = null, Type humanoutfit = null)
    {
        for (int i = 1; i <= numtospawn; i++)
        {
            var spawned_mob = (mob)await Dm.new_async(mobtype, loc);
            if (Dm.truthy(length(players)))
            {
                var chosen = (mob)players[1];
                if (chosen.client != null)
                {
                    if (spawned_mob is mob_living_carbon_human body)
                        chosen.client.prefs.safe_transfer_prefs_to(body, is_antag: TRUE);
                    spawned_mob.PossessByPlayer(chosen.key);
                }
                Dm.remove(players, chosen);
            }
            if (spawned_mob is mob_living_carbon_human human_mob && humanoutfit != null)
                await human_mob.equipOutfit(humanoutfit);
        }
        var T = get_step(loc, SOUTHWEST) as turf;
        if (T == null)
            return;
        Waiting.Detach(T.flick_overlay_static(portal_appearance[Dm.num(GET_TURF_PLANE_OFFSET(T)) + 1], 15));
        playsound(T, "sound/effects/magic/lightningbolt.ogg", rand(80, 100), TRUE);
    }
}

// tg: code/modules/admin/verbs/secrets.dm:778
public partial class datum_everyone_is_an_antag_controller : datum
{
    // tg: code/modules/admin/verbs/secrets.dm:783
    [DmParams("chosen_antag", "objective", "keep_generic_objecives")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        chosen_antag = Dm.str(Dm.arg(__extra, 0));
        objective = Dm.str(Dm.arg(__extra, 1));
        keep_generic_objecives = Dm.arg(__extra, 2);
        RegisterSignal(SSdcs, COMSIG_GLOB_CREWMEMBER_JOINED, nameof(make_antag_delay));
    }

    // tg: code/modules/admin/verbs/secrets.dm:790
    public override object Destroy(float? force = null)
    {
        UnregisterSignal(SSdcs, COMSIG_GLOB_CREWMEMBER_JOINED);
        return base.Destroy(force);
    }

    // tg: code/modules/admin/verbs/secrets.dm:794
    // tg also puts the mob in objective.team, which holds a /datum/team: an objective of one owner never reads it
    public virtual async DmTask assign_admin_objective_and_antag(mob_living player = null, datum_antagonist antag_datum = null)
    {
        var new_objective = (datum_objective)await Dm.new_async(typeof(datum_objective), objective);
        new_objective.team_explanation_text = objective;
        Dm.append(ref antag_datum.objectives, new_objective);
        await player.mind.add_antag_datum(antag_datum);
    }

    // tg: code/modules/admin/verbs/secrets.dm:801
    [SignalHandler]
    public virtual void make_antag_delay(datum source = null, mob_living player = null)
    {
        Waiting.Detach(make_antag(source, player));
    }

    // tg: code/modules/admin/verbs/secrets.dm:806
    public virtual async DmTask make_antag(datum source = null, mob_living player = null)
    {
        if (player.stat == DEAD || player.mind == null)
            return;
        await sleep(1);
        if (ishuman(player))
        {
            var human = (mob_living_carbon_human)player;
            Type type = chosen_antag switch
            {
                ROLE_TRAITOR => typeof(datum_antagonist_traitor),
                ROLE_CHANGELING => typeof(datum_antagonist_changeling),
                ROLE_HERETIC => typeof(datum_antagonist_heretic),
                ROLE_CULTIST => typeof(datum_antagonist_cult),
                ROLE_NINJA => typeof(datum_antagonist_ninja),
                ROLE_WIZARD => typeof(datum_antagonist_wizard),
                ROLE_NIGHTMARE => typeof(datum_antagonist_nightmare),
                _ => null,
            };
            if (type == null)
                return;
            var antag_datum = (datum_antagonist)(chosen_antag == ROLE_TRAITOR
                ? await Dm.new_async(type, keep_generic_objecives)
                : await Dm.new_async(type));
            if (antag_datum is datum_antagonist_changeling changeling)
                changeling.give_objectives = Dm.num(keep_generic_objecives);
            if (antag_datum is datum_antagonist_heretic heretic)
                heretic.give_objectives = Dm.num(keep_generic_objecives);
            if (antag_datum is datum_antagonist_ninja ninja)
                ninja.give_objectives = Dm.num(keep_generic_objecives);
            if (antag_datum is datum_antagonist_wizard wizard)
            {
                wizard.give_objectives = Dm.num(keep_generic_objecives);
                wizard.move_to_lair = FALSE;
            }
            if (antag_datum is datum_antagonist_ninja || antag_datum is datum_antagonist_wizard)
            {
                //avoid removing implanted uplinks and deleting player's items
                foreach (obj_item item_to_drop in Dm.each<obj_item>(player))
                {
                    if (item_to_drop is not obj_item_implant)
                        await player.dropItemToGround(item_to_drop, FALSE);
                }
            }
            await assign_admin_objective_and_antag(player, antag_datum);
            if (chosen_antag == ROLE_NIGHTMARE)
                human.set_species(typeof(datum_species_shadow_nightmare));
        }
        else if (isAI(player))
        {
            var antag_datum = (datum_antagonist_malf_ai)await Dm.new_async(typeof(datum_antagonist_malf_ai));
            antag_datum.give_objectives = Dm.num(keep_generic_objecives);
            await assign_admin_objective_and_antag(player, antag_datum);
        }
    }
}
