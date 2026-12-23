// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/powers.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blob_powers;

namespace Anomaly.Core.Tg;

// The whole file: the price check, the core's placement (by hand, forced and random), the jumps, the special structures, the
// blobbernaut's ghost poll, the strong and reflective upgrades, relocation, removal, expansion and attack, the rally and the strain
// reroll. The var blocks are generated (D111).

// tg: code/modules/antagonists/blob/powers.dm:3
public partial class mob_eye_blob : mob_eye
{
    // tg: code/modules/antagonists/blob/powers.dm:1  #define BLOB_REROLL_RADIUS 60 (file-local, #undef at :410)
    private const int BLOB_REROLL_RADIUS = 60;

    /** Simple price check */
    // tg: code/modules/antagonists/blob/powers.dm:4
    public virtual object can_buy(float? cost = null)
    {
        cost ??= 15;
        if (blob_points < cost)
        {
            to_chat(this, span_warning(I18n.T(Tx.you_cannot_afford_this_you_need_at, cost)));
            balloon_alert(this, I18n.T(Tx.need_more_resource, Dm.num(cost) - blob_points));
            return FALSE;
        }
        add_points(-cost);
        return TRUE;
    }

    /** Places the core itself */
    // tg: code/modules/antagonists/blob/powers.dm:13
    public virtual async DmTask place_blob_core(float? placement_override = null, float? pop_override = null)
    {
        placement_override ??= BLOB_NORMAL_PLACEMENT;
        pop_override ??= FALSE;
        if (Dm.truthy(placed) && placement_override != BLOB_FORCE_PLACEMENT)
            return;

        if (placement_override == BLOB_NORMAL_PLACEMENT)
        {
            if (!Dm.truthy(pop_override) && !Dm.truthy(check_core_visibility()))
                return;
            turf placement = get_turf(this) as turf;
            if (Dm.truthy(placement.density))
            {
                to_chat(this, span_warning(I18n.T(Tx.this_spot_is_too_dense_to_place)));
                return;
            }
            if (!Dm.truthy(is_valid_turf(placement)))
            {
                to_chat(this, span_warning(I18n.T(Tx.you_cannot_place_your_core_here)));
                return;
            }
            if (!Dm.truthy(check_objects_tile(placement)))
                return;
            if (!Dm.truthy(pop_override) && world.time <= manualplace_min_time && world.time <= autoplace_max_time)
            {
                to_chat(this, span_warning(I18n.T(Tx.it_is_too_early_to_place_your)));
                return;
            }
        }
        else
        {
            if (placement_override == BLOB_RANDOM_PLACEMENT)
            {
                turf force_tile = pick(GLOB.blobstart) as turf;
                await forceMove(force_tile); //got overrided? you're somewhere random, motherfucker
            }
        }

        if (Dm.truthy(placed) && blob_core != null)
            await blob_core.forceMove(loc as atom);
        else
        {
            obj_structure_blob_special_core core = Dm.@new<obj_structure_blob_special_core>(get_turf(this), this, 1);
            core.overmind = this;
            Dm.append(ref blobs_legit, this);
            blob_core = core;
            core.update_appearance();
        }

        update_health_hud();
        placed = TRUE;
        announcement_time = world.time + OVERMIND_ANNOUNCEMENT_MAX_TIME;
    }

    /** Checks proximity for mobs */
    // tg: code/modules/antagonists/blob/powers.dm:51
    public virtual object check_core_visibility()
    {
        foreach (mob_living player in Dm.each<mob_living>(range(7, this)))
        {
            if (Dm.truthy(player.has_faction(ROLE_BLOB)))
                continue;
            if (player.client != null)
            {
                to_chat(this, span_warning(I18n.T(Tx.there_is_someone_too_close_to_place)));
                return FALSE;
            }
        }

        foreach (mob_living player in Dm.each<mob_living>(view(13, this)))
        {
            if (Dm.truthy(player.has_faction(ROLE_BLOB)))
                continue;
            if (player.client != null)
            {
                to_chat(this, span_warning(I18n.T(Tx.someone_could_see_your_blob_core_from)));
                return FALSE;
            }
        }

        return TRUE;
    }

    /** Checks for previous blobs or denose objects on the tile. */
    // tg: code/modules/antagonists/blob/powers.dm:70
    public virtual object check_objects_tile(turf placement = null)
    {
        foreach (obj @object in Dm.each<obj>(placement))
        {
            if (@object is obj_structure_blob)
            {
                if (@object is obj_structure_blob_normal)
                    qdel(@object);
                else
                {
                    to_chat(this, span_warning(I18n.T(Tx.there_is_already_a_blob_here)));
                    return FALSE;
                }
            }
            else
            {
                if (Dm.truthy(@object.density))
                {
                    to_chat(this, span_warning(I18n.T(Tx.this_spot_is_too_dense_to_place)));
                    return FALSE;
                }
            }
        }

        return TRUE;
    }

    /** Moves the core elsewhere. */
    // tg: code/modules/antagonists/blob/powers.dm:86
    public virtual async DmTask transport_core()
    {
        if (blob_core != null)
            await forceMove(blob_core.drop_location() as atom);
    }

    /** Jumps to a node */
    // tg: code/modules/antagonists/blob/powers.dm:91
    public virtual async DmTask jump_to_node()
    {
        if (!Dm.truthy(length(GLOB.blob_nodes)))
            return;

        DmList nodes = Dm.list();
        for (float index = 1, index__end = length(GLOB.blob_nodes); index <= index__end; index++)
        {
            obj_structure_blob_special_node blob = GLOB.blob_nodes[index] as obj_structure_blob_special_node;
            nodes[I18n.T(Tx.blob_node, index, get_area_name(blob))] = blob;
        }

        object node_name = await tgui_input_list(this, I18n.T(Tx.choose_a_node_to_jump_to), I18n.T(Tx.node_jump), nodes);
        if (node_name == null || nodes[node_name] == null)
            return;

        obj_structure_blob_special_node chosen_node = nodes[node_name] as obj_structure_blob_special_node;
        if (chosen_node != null)
            await forceMove(chosen_node.loc as atom);
    }

    /** Places important blob structures */
    // tg: code/modules/antagonists/blob/powers.dm:109
    public virtual object create_special(object price = null, object blobstrain = null, object min_separation = null, object needs_node = null, turf tile = null)
    {
        if (tile == null)
            tile = get_turf(this) as turf;
        obj_structure_blob blob = Dm.locate<obj_structure_blob>(tile);
        if (blob == null)
        {
            to_chat(this, span_warning(I18n.T(Tx.there_is_no_blob_here)));
            balloon_alert(this, I18n.T(Tx.no_blob_here));
            return null;
        }
        if (!(blob is obj_structure_blob_normal))
        {
            to_chat(this, span_warning(I18n.T(Tx.unable_to_use_this_blob_find_a)));
            balloon_alert(this, I18n.T(Tx.need_normal_blob));
            return null;
        }
        if (Dm.truthy(needs_node))
        {
            area area = get_area(this) as area;
            if (!Dm.truthy(Dm.bitand(area.area_flags, BLOBS_ALLOWED))) //factory and resource blobs must be legit
            {
                to_chat(this, span_warning(I18n.T(Tx.this_type_of_blob_must_be_placed)));
                balloon_alert(this, I18n.T(Tx.cant_place_off_station));
                return null;
            }
            if (Dm.truthy(nodes_required) && Dm.locate<obj_structure_blob_special_node>(orange(BLOB_NODE_PULSE_RANGE, tile)) == null && Dm.locate<obj_structure_blob_special_core>(orange(BLOB_CORE_PULSE_RANGE, tile)) == null)
            {
                to_chat(this, span_warning(I18n.T(Tx.you_need_to_place_this_blob_closer)));
                balloon_alert(this, I18n.T(Tx.too_far_from_node_or_core));
                return null;
            }
        }
        if (Dm.truthy(min_separation))
        {
            foreach (obj_structure_blob other_blob in Dm.each<obj_structure_blob>(orange(min_separation, tile)))
            {
                if (Dm.eq(other_blob.type, blobstrain))
                {
                    to_chat(this, span_warning(I18n.T(Tx.there_is_a_similar_blob_nearby_move, min_separation)));
                    other_blob.balloon_alert(this, I18n.T(Tx.too_close));
                    return null;
                }
            }
        }
        if (!Dm.truthy(can_buy(Dm.num(price))))
            return null;

        return blob.change_to(blobstrain, this);
    }

    /** Toggles requiring nodes */
    // tg: code/modules/antagonists/blob/powers.dm:143
    public virtual void toggle_node_req()
    {
        nodes_required = Dm.not(nodes_required);
        if (Dm.truthy(nodes_required))
            to_chat(this, span_warning(I18n.T(Tx.you_now_require_a_nearby_node_or)));
        else
            to_chat(this, span_warning(I18n.T(Tx.you_no_longer_require_a_nearby_node)));
    }

    /** Creates a shield to reflect projectiles */
    // tg: code/modules/antagonists/blob/powers.dm:151
    public virtual void create_shield(turf tile = null)
    {
        obj_structure_blob_shield shield = Dm.locate<obj_structure_blob_shield>(tile);
        if (shield == null)
        {
            shield = create_special(BLOB_UPGRADE_STRONG_COST, typeof(obj_structure_blob_shield), 0, FALSE, tile) as obj_structure_blob_shield;
            shield?.balloon_alert(this, I18n.T(Tx.upgraded_to, shield.name));
            return;
        }

        if (shield is obj_structure_blob_shield_reflective)
        {
            to_chat(this, span_warning(I18n.T(Tx.this_shield_blob_is_already_as_resilient)));
            return;
        }

        if (Dm.num(shield.get_integrity()) < shield.max_integrity * 0.5f)
        {
            to_chat(this, span_warning(I18n.T(Tx.this_shield_blob_is_too_damaged_to)));
            return;
        }

        if (!Dm.truthy(can_buy(BLOB_UPGRADE_REFLECTOR_COST)))
            return;

        to_chat(this, span_warning(I18n.T(Tx.you_secrete_a_reflective_ooze_over_the)));
        shield = shield.change_to(typeof(obj_structure_blob_shield_reflective), this) as obj_structure_blob_shield;
        shield.balloon_alert(this, I18n.T(Tx.upgraded_to, shield.name));
    }

    /** Moves the core */
    // tg: code/modules/antagonists/blob/powers.dm:227
    public virtual async DmTask relocate_core()
    {
        turf tile = get_turf(this) as turf;
        obj_structure_blob_special_node blob = Dm.locate<obj_structure_blob_special_node>(tile);

        if (blob == null)
        {
            to_chat(this, span_warning(I18n.T(Tx.you_must_be_on_a_blob_node)));
            return;
        }

        if (blob_core == null)
        {
            to_chat(this, span_userdanger(I18n.T(Tx.you_have_no_core_and_are_about)));
            return;
        }

        area area = get_area(tile) as area;
        if (isspaceturf(tile) || area != null && !Dm.truthy(Dm.bitand(area.area_flags, BLOBS_ALLOWED)))
        {
            to_chat(this, span_warning(I18n.T(Tx.you_cannot_relocate_your_core_here)));
            return;
        }

        if (!Dm.truthy(can_buy(BLOB_POWER_RELOCATE_COST)))
            return;

        turf old_turf = get_turf(blob_core) as turf;
        float old_dir = blob_core.dir;
        await blob_core.forceMove(tile);
        await blob_core.setDir(blob.dir);
        await blob.forceMove(old_turf);
        await blob.setDir(old_dir);
    }

    /** Searches the tile for a blob and removes it. */
    // tg: code/modules/antagonists/blob/powers.dm:255
    public virtual void remove_blob(turf tile = null)
    {
        obj_structure_blob blob = Dm.locate<obj_structure_blob>(tile);

        if (blob == null)
        {
            to_chat(this, span_warning(I18n.T(Tx.there_is_no_blob_there)));
            return;
        }

        if (blob.point_return < 0)
        {
            to_chat(this, span_warning(I18n.T(Tx.unable_to_remove_this_blob)));
            return;
        }

        if (max_blob_points < blob.point_return + blob_points)
        {
            to_chat(this, span_warning(I18n.T(Tx.you_have_too_many_resources_to_remove)));
            return;
        }

        if (Dm.truthy(blob.point_return))
        {
            add_points(blob.point_return);
            to_chat(this, span_notice(I18n.T(Tx.gained_resources_from_removing, blob.point_return, blob)));
            blob.balloon_alert(this, I18n.T(Tx.resource, blob.point_return));
        }

        qdel(blob);
    }

    /** Expands to nearby tiles */
    // tg: code/modules/antagonists/blob/powers.dm:278
    public virtual async DmTask expand_blob(turf tile = null)
    {
        if (world.time < last_attack)
            return;
        DmList possible_blobs = Dm.list();

        foreach (obj_structure_blob blob in Dm.each<obj_structure_blob>(range(tile, 1)))
            Dm.append(ref possible_blobs, blob);

        if (!Dm.truthy(length(possible_blobs)))
        {
            to_chat(this, span_warning(I18n.T(Tx.there_is_no_blob_adjacent_to_the)));
            return;
        }

        if (!Dm.truthy(can_buy(BLOB_EXPAND_COST)))
            return;

        float attack_success = 0;
        foreach (mob_living player in Dm.each<mob_living>(tile))
        {
            if (!Dm.truthy(player.can_blob_attack()))
                continue;
            if (Dm.truthy(player.has_faction(ROLE_BLOB))) //no friendly/dead fire
                continue;
            if (player.stat != DEAD)
                attack_success = TRUE;
            await blobstrain.attack_living(player, possible_blobs);
        }

        obj_structure_blob blob__1 = Dm.locate<obj_structure_blob>(tile);

        if (blob__1 != null)
        {
            if (Dm.truthy(attack_success)) //if we successfully attacked a turf with a blob on it, only give an attack refund
            {
                blob__1.blob_attack_animation(tile, this);
                add_points(BLOB_ATTACK_REFUND);
            }
            else
            {
                to_chat(this, span_warning(I18n.T(Tx.there_is_a_blob_there)));
                add_points(BLOB_EXPAND_COST); //otherwise, refund all of the cost
            }
        }
        else
            await directional_attack(tile, possible_blobs, attack_success);

        if (Dm.truthy(attack_success))
            last_attack = world.time + CLICK_CD_MELEE;
        else
            last_attack = world.time + CLICK_CD_RAPID;
    }

    /** Finds cardinal and diagonal attack directions */
    // tg: code/modules/antagonists/blob/powers.dm:322
    public virtual async DmTask directional_attack(turf tile = null, DmList possible_blobs = null, float? attack_success = null)
    {
        attack_success ??= FALSE;
        DmList cardinal_blobs = Dm.list();
        DmList diagonal_blobs = Dm.list();

        foreach (obj_structure_blob blob in Dm.each<obj_structure_blob>(possible_blobs))
        {
            if (Dm.@in(get_dir(blob, tile), GLOB.cardinals))
                Dm.append(ref cardinal_blobs, blob);
            else
                Dm.append(ref diagonal_blobs, blob);
        }

        obj_structure_blob attacker = null;
        if (Dm.truthy(length(cardinal_blobs)))
        {
            attacker = pick(cardinal_blobs) as obj_structure_blob;
            if (!Dm.truthy(await attacker.expand(tile, this)))
                add_points(BLOB_ATTACK_REFUND); //assume it's attacked SOMETHING, possibly a structure
        }
        else
        {
            attacker = pick(diagonal_blobs) as obj_structure_blob;
            if (Dm.truthy(attack_success))
            {
                attacker.blob_attack_animation(tile, this);
                playsound(attacker, Dm.resource("sound/effects/splat.ogg"), 50, TRUE);
                add_points(BLOB_ATTACK_REFUND);
            }
            else
                add_points(BLOB_EXPAND_COST); //if we're attacking diagonally and didn't hit anything, refund
        }
        return;
    }

    /** Rally spores to a location */
    // tg: code/modules/antagonists/blob/powers.dm:348
    public virtual void rally_spores(turf tile = null)
    {
        to_chat(this, I18n.T(Tx.you_rally_your_spores));
        DmList surrounding_turfs = Dm.sub(CORNER_BLOCK_OFFSET(tile, 3, 3, -1, -1), tile) as DmList; // TURF_NEIGHBORS (__DEFINES/turfs.dm:47), inline
        if (!Dm.truthy(length(surrounding_turfs)))
            return;
        foreach (mob_living_basic blob_mob in Dm.each_cast<mob_living_basic>(blob_mobs))
        {
            if (!isturf(blob_mob.loc) || get_dist(blob_mob, tile) > 35 || Dm.truthy(blob_mob.key))
                continue;
            ((datum_ai_controller)blob_mob.ai_controller).clear_blackboard_key(BB_CURRENT_TARGET);
            ((datum_ai_controller)blob_mob.ai_controller).set_blackboard_key(BB_TRAVEL_DESTINATION, pick(surrounding_turfs));
        }
    }

    /** Opens the reroll menu to change strains */
    // tg: code/modules/antagonists/blob/powers.dm:360
    public virtual async DmTask strain_reroll()
    {
        if (!Dm.truthy(free_strain_rerolls) && blob_points < BLOB_POWER_REROLL_COST)
        {
            to_chat(this, span_warning(I18n.T(Tx.you_need_at_least_resources_to_reroll, BLOB_POWER_REROLL_COST)));
            return;
        }

        await open_reroll_menu();
    }

    /** Controls changing strains */
    // tg: code/modules/antagonists/blob/powers.dm:368
    public virtual async DmTask open_reroll_menu()
    {
        if (strain_choices == null)
        {
            strain_choices = Dm.list();

            DmList new_strains = Dm.sub(GLOB.valid_blobstrains.Copy(), blobstrain.type) as DmList;
            for (float unused = 1, unused__end = BLOB_POWER_REROLL_CHOICES; unused <= unused__end; unused++)
            {
                Type strain = pick_n_take(new_strains) as Type;

                image strain_icon = image(Dm.resource("icons/mob/nonhuman-player/blob.dmi"), icon_state: "blob_core");
                strain_icon.color = Dm.initial(strain, (datum_blobstrain p) => p.color);

                string info_text = span_boldnotice(I18n.T(Tx.text, Dm.initial(strain, (datum_blobstrain p) => p.name)));
                info_text += Dm.text("<br>[]", span_notice(I18n.T(Tx.text, Dm.initial(strain, (datum_blobstrain p) => p.analyzerdescdamage))));
                if (Dm.initial(strain, (datum_blobstrain p) => p.analyzerdesceffect) != null)
                    info_text += Dm.text("<br>[]", span_notice(I18n.T(Tx.text, Dm.initial(strain, (datum_blobstrain p) => p.analyzerdesceffect))));

                datum_radial_menu_choice choice = Dm.@new<datum_radial_menu_choice>();
                choice.image = strain_icon;
                choice.info = info_text;

                strain_choices[Dm.initial(strain, (datum_blobstrain p) => p.name)] = choice;
            }
        }

        object strain_result = await show_radial_menu(this, this, strain_choices, radius: BLOB_REROLL_RADIUS, tooltips: TRUE);
        if (strain_result == null)
            return;

        if (!Dm.truthy(free_strain_rerolls) && !Dm.truthy(can_buy(BLOB_POWER_REROLL_COST)))
            return;

        foreach (object _other_strain in Dm.each(GLOB.valid_blobstrains))
        {
            Type other_strain = _other_strain as Type;
            if (Dm.eq(Dm.initial(other_strain, (datum_blobstrain p) => p.name), strain_result))
            {
                await set_strain(other_strain);

                if (Dm.truthy(free_strain_rerolls))
                    free_strain_rerolls -= 1;

                last_reroll_time = world.time;
                strain_choices = null;

                return;
            }
        }
    }

    /** Preliminary check before polling ghosts. */
    // tg: code/modules/antagonists/blob/powers.dm:174
    public virtual async DmTask create_blobbernaut()
    {
        turf current_turf = get_turf(this);
        var factory = Dm.locate_type(typeof(obj_structure_blob_special_factory), current_turf) as obj_structure_blob_special_factory;
        if (factory == null)
        {
            to_chat(this, span_warning(I18n.T(Tx.you_must_be_on_a_factory_blob)));
            return;
        }
        if (factory.blobbernaut != null || Dm.truthy(factory.is_creating_blobbernaut)) //if it already made or making a blobbernaut, it can't do it again
        {
            to_chat(this, span_warning(I18n.T(Tx.this_factory_blob_is_already_sustaining)));
            return;
        }
        if (Dm.num(factory.get_integrity()) < factory.max_integrity * 0.5f)
        {
            to_chat(this, span_warning(I18n.T(Tx.this_factory_blob_is_too_damaged_to)));
            return;
        }
        if (!Dm.truthy(can_buy(BLOBMOB_BLOBBERNAUT_RESOURCE_COST)))
            return;

        factory.is_creating_blobbernaut = TRUE;
        to_chat(this, span_notice(I18n.T(Tx.you_attempt_to_produce_a_blobbernaut)));
        await pick_blobbernaut_candidate(factory);
    }

    /// Polls ghosts to get a blobbernaut candidate.
    // tg: code/modules/antagonists/blob/powers.dm:194
    public virtual async DmTask pick_blobbernaut_candidate(obj_structure_blob_special_factory factory = null)
    {
        if (factory == null)
            return;
        icon blobbernaut_icon = Dm.icon(icon, "blobbernaut");
        blobbernaut_icon.Blend(blobstrain.color, ICON_MULTIPLY);
        image blobbernaut_image = Dm.image(blobbernaut_icon);
        mob chosen_one = await SSpolling.poll_ghosts_for_target(
            check_jobban: ROLE_BLOB,
            poll_time: 20 * SECONDS,
            checked_target: factory,
            ignore_category: POLL_IGNORE_BLOB,
            alert_pic: blobbernaut_image,
            jump_target: factory,
            role_name_text: I18n.T(Tx.blobbernaut),
            chat_text_border_icon: blobbernaut_image) as mob;
        await on_poll_concluded(factory, chosen_one as mob_dead_observer);
    }

    /// Called when the ghost poll concludes
    // tg: code/modules/antagonists/blob/powers.dm:213
    public virtual async DmTask on_poll_concluded(obj_structure_blob_special_factory factory = null, mob_dead_observer ghost = null)
    {
        if (ghost == null)
        {
            to_chat(this, span_warning(I18n.T(Tx.you_could_not_conjure_a_sentience_for)));
            add_points(BLOBMOB_BLOBBERNAUT_RESOURCE_COST);
            await factory.assign_blobbernaut(null);
            return;
        }

        Type mob_type = typeof(mob_living_basic_blob_minion_blobbernaut_minion);
        var blobber = Dm.@new(mob_type, get_turf(factory), TRUE) as mob_living_basic_blob_minion_blobbernaut_minion; // blob_borne = TRUE
        await blobber.AddComponent(typeof(datum_component_blob_minion), this, null, blobber.death_cloud_size);
        await factory.assign_blobbernaut(blobber);
        blobber.assign_key(ghost.key, blobstrain);
    }
}
