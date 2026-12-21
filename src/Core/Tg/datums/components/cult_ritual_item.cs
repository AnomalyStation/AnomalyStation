// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/cult_ritual_item.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the component of the cultists' ritual items (the dagger, the tome's successors): it draws runes (the Nar'Sie
// rune included), purges holy water out of a cultist it hits, (un)anchors cult structures, breaks cult girders and erases runes.

// tg: code/datums/components/cult_ritual_item.dm:8
public partial class datum_component_cult_ritual_item : datum_component
{
    // tg: code/datums/components/cult_ritual_item.dm:21
    [DmParams("examine_message", "action", "turfs_that_boost_us")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        object examine_message = Dm.arg(__extra, 0);
        object action = __extra.Length > 1 ? __extra[1] : typeof(datum_action_item_action_cult_dagger);
        object turfs_that_boost_us = __extra.Length > 2 ? __extra[2] : typeof(turf_open_floor_engine_cult);

        if (!isitem(parent))
            return COMPONENT_INCOMPATIBLE;

        this.examine_message = examine_message;

        if (turfs_that_boost_us is DmList)
            this.turfs_that_boost_us = turfs_that_boost_us;
        else if (turfs_that_boost_us is Type)
            this.turfs_that_boost_us = Dm.list(turfs_that_boost_us);

        if (action is Type)
        {
            var item_parent = parent as obj_item;
            object added_action = await item_parent.add_item_action(action);
            linked_action_ref = WEAKREF(added_action as datum) as datum_weakref;
        }
        return null;
    }

    // tg: code/datums/components/cult_ritual_item.dm:41
    public override object Destroy(float? force = null)
    {
        cleanup_shields();
        qdel(linked_action_ref); // QDEL_NULL(linked_action_ref): tg deletes the weakref itself
        linked_action_ref = null;
        return base.Destroy(force);
    }

    // tg: code/datums/components/cult_ritual_item.dm:46
    public override async DmTask RegisterWithParent()
    {
        RegisterSignal(parent, COMSIG_ITEM_ATTACK_SELF, nameof(try_scribe_rune));
        RegisterSignal(parent, COMSIG_ITEM_ATTACK, nameof(try_purge_holywater));
        RegisterSignal(parent, COMSIG_ITEM_ATTACK_ATOM, nameof(try_hit_object));
        RegisterSignal(parent, COMSIG_ITEM_ATTACK_EFFECT, nameof(try_clear_rune));

        if (Dm.truthy(examine_message))
            RegisterSignal(parent, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/cult_ritual_item.dm:56
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(
            COMSIG_ITEM_ATTACK_SELF,
            COMSIG_ITEM_ATTACK,
            COMSIG_ITEM_ATTACK_ATOM,
            COMSIG_ITEM_ATTACK_EFFECT,
            COMSIG_ATOM_EXAMINE
        ));
        await DmTask.CompletedTask;
    }

    /// Signal proc for COMSIG_ATOM_EXAMINE: gives the examiner, if they're a cultist, our set examine message.
    // tg: code/datums/components/cult_ritual_item.dm:73
    public virtual void on_examine(datum source = null, mob examiner = null, DmList examine_text = null)
    {
        if (!Dm.truthy(IS_CULTIST(examiner)))
            return;

        Dm.append(ref examine_text, examine_message);
    }

    /// Signal proc for COMSIG_ITEM_ATTACK_SELF: allows the user to begin scribing runes.
    // tg: code/datums/components/cult_ritual_item.dm:84
    public virtual object try_scribe_rune(datum source = null, mob user = null)
    {
        if (user is not mob_living living)
            return null;

        if (!can_scribe_rune(parent as obj_item, living))
            return null;

        if (Dm.truthy(drawing_a_rune))
        {
            to_chat(user, span_warning(I18n.T("You are already drawing a rune.")));
            return null;
        }

        Waiting.Detach(start_scribe_rune(parent as obj_item, living)); // INVOKE_ASYNC(src, PROC_REF(start_scribe_rune), source, user)

        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    /// Signal proc for COMSIG_ITEM_ATTACK: a cultist hitting another cultist purges them of holy water, turning it into unholy water.
    // tg: code/datums/components/cult_ritual_item.dm:103
    public virtual object try_purge_holywater(datum source = null, mob_living target = null, mob_living user = null)
    {
        if (!Dm.truthy(IS_CULTIST(user)) || !Dm.truthy(IS_CULTIST(target)))
            return null;

        object dot = COMPONENT_CANCEL_ATTACK_CHAIN; // No hurting other cultists.

        if (!Dm.truthy(target.has_reagent(typeof(datum_reagent_water_holywater))))
            return dot;

        Waiting.Detach(do_purge_holywater(target, user)); // INVOKE_ASYNC(src, PROC_REF(do_purge_holywater), target, user)
        return dot;
    }

    /// Signal proc for COMSIG_ITEM_ATTACK_ATOM: lets the ritual items unanchor cult buildings or destroy rune girders.
    // tg: code/datums/components/cult_ritual_item.dm:119
    public virtual object try_hit_object(datum source = null, obj_structure target = null, mob cultist = null)
    {
        if (cultist is not mob_living living || !Dm.truthy(IS_CULTIST(cultist)))
            return null;

        if (target is obj_structure_girder_cult cult_girder)
        {
            Waiting.Detach(do_destroy_girder(cult_girder, living)); // INVOKE_ASYNC(src, PROC_REF(do_destroy_girder), target, cultist)
            return COMPONENT_NO_AFTERATTACK;
        }

        if (target is obj_structure_destructible_cult)
        {
            Waiting.Detach(do_unanchor_structure(target, living)); // INVOKE_ASYNC(src, PROC_REF(do_unanchor_structure), target, cultist)
            return COMPONENT_NO_AFTERATTACK;
        }
        return null;
    }

    /// Signal proc for COMSIG_ITEM_ATTACK_EFFECT: lets the ritual items remove runes.
    // tg: code/datums/components/cult_ritual_item.dm:137
    public virtual object try_clear_rune(datum source = null, obj_effect target = null, mob_living cultist = null, object @params = null)
    {
        if (cultist == null || !Dm.truthy(IS_CULTIST(cultist)))
            return null;

        if (target is obj_effect_rune rune)
        {
            Waiting.Detach(do_scrape_rune(rune, cultist)); // INVOKE_ASYNC(src, PROC_REF(do_scrape_rune), target, cultist)
            return COMPONENT_NO_AFTERATTACK;
        }
        return null;
    }

    /// Removes all holy water from the target and converts it to unholy water (an escape from ordained religion).
    // tg: code/datums/components/cult_ritual_item.dm:156
    public virtual async DmTask do_purge_holywater(mob_living target = null, mob_living cultist = null)
    {
        to_chat(cultist, span_cult(I18n.T("You remove the taint from [] using [].", target, parent)));
        object holy_to_unholy = ((datum_reagents)target.reagents).get_reagent_amount(typeof(datum_reagent_water_holywater));
        await ((datum_reagents)target.reagents).del_reagent(typeof(datum_reagent_water_holywater));
        // For carbonss we also want to clear out the stomach of any holywater
        if (target is mob_living_carbon carbon_target)
        {
            var belly = carbon_target.get_organ_slot(ORGAN_SLOT_STOMACH) as obj_item_organ_stomach;
            if (belly != null)
            {
                holy_to_unholy = Dm.add(holy_to_unholy, ((datum_reagents)belly.reagents).get_reagent_amount(typeof(datum_reagent_water_holywater)));
                await ((datum_reagents)belly.reagents).del_reagent(typeof(datum_reagent_water_holywater));
            }
        }
        await ((datum_reagents)target.reagents).add_reagent(typeof(datum_reagent_fuel_unholywater), holy_to_unholy);
        log_combat(cultist, target, "smacked", parent, " removing the holy water from them");
    }

    /// Destroys the target cult girder, acted upon by the cultist.
    // tg: code/datums/components/cult_ritual_item.dm:178
    public virtual async DmTask do_destroy_girder(obj_structure_girder_cult cult_girder = null, mob_living cultist = null)
    {
        playsound(cult_girder, "sound/items/weapons/resonator_blast.ogg", 40, TRUE, ignore_walls: FALSE);
        cultist.visible_message(
            span_warning(I18n.T("[] strikes [] with []!", cultist, cult_girder, parent)),
            span_notice(I18n.T("You demolish [].", cult_girder)));
        Dm.@new<obj_item_stack_sheet_runed_metal>(cult_girder.drop_location());
        qdel(cult_girder);
        await DmTask.CompletedTask;
    }

    /// Unanchors (or reanchors) the target cult building.
    // tg: code/datums/components/cult_ritual_item.dm:194
    public virtual async DmTask do_unanchor_structure(obj_structure cult_structure = null, mob_living cultist = null)
    {
        playsound(cult_structure, "sound/items/deconstruct.ogg", 30, TRUE, ignore_walls: FALSE);
        await cult_structure.set_anchored(!Dm.truthy(cult_structure.anchored));
        to_chat(cultist, span_notice(I18n.T("You [] [] [] the floor.", Dm.truthy(cult_structure.anchored) ? "secure" : "unsecure", cult_structure,
            Dm.truthy(cult_structure.anchored) ? "to" : "from")));
    }

    /// Removes the targeted rune. If the rune is important, asks for confirmation and logs it.
    // tg: code/datums/components/cult_ritual_item.dm:205
    public virtual async DmTask do_scrape_rune(obj_effect_rune rune = null, mob_living cultist = null)
    {
        if (Dm.truthy(rune.log_when_erased))
        {
            object confirm = await tgui_alert(cultist, Dm.text("Erasing this [] rune may work against your goals.", rune.cultist_name),
                Dm.text("Begin to erase the [] rune?", rune.cultist_name), Dm.list("Proceed", "Abort"));
            if (!Dm.eq(confirm, "Proceed"))
                return;

            // Gee, good thing we made sure cultists can't input stall to grief their team and get banned anyway
            if (!await can_scrape_rune(rune, cultist))
                return;
        }

        Dm.output_to(cultist, sound(Dm.resource("sound/items/sheath.ogg"))); // SEND_SOUND
        if (!Dm.truthy(await do_after(cultist, rune.erase_time, target: rune)))
            return;

        if (!await can_scrape_rune(rune, cultist))
            return;

        if (Dm.truthy(rune.log_when_erased))
        {
            cultist.log_message(Dm.text("erased a [] rune with [].", rune.cultist_name, parent), LOG_GAME);
            message_admins(Dm.text("[] erased a [] rune with [].", ADMIN_LOOKUPFLW(cultist), rune.cultist_name, parent));
        }

        to_chat(cultist, span_notice(I18n.T("You carefully erase the [] rune.", LOWER_TEXT(rune.cultist_name))));
        qdel(rune);
    }

    /// Wraps the entire act of do_scribe_rune to ensure it properly enables or disables drawing_a_rune.
    // tg: code/datums/components/cult_ritual_item.dm:236
    public virtual async DmTask start_scribe_rune(obj_item tool = null, mob_living cultist = null)
    {
        drawing_a_rune = TRUE;
        await do_scribe_rune(tool, cultist);
        drawing_a_rune = FALSE;
    }

    /// Gives the user the input to begin scribing a rune and creates the new rune if successful.
    // tg: code/datums/components/cult_ritual_item.dm:247
    public virtual async DmTask<object> do_scribe_rune(obj_item tool = null, mob_living cultist = null)
    {
        turf our_turf = get_turf(cultist);
        Type rune_to_scribe;
        object entered_rune_name;
        string chosen_keyword = null;

        var user_antag = cultist.mind.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        var user_team = user_antag?.get_team() as datum_team_cult;
        if (user_antag == null || user_team == null)
        {
            _stack_trace(Dm.text("[] - [] attempted to scribe a rune, but did not have an associated []!", type, cultist, user_antag != null ? "cult team" : "cult antag datum"), "code/datums/components/cult_ritual_item.dm", 255);
            return FALSE;
        }

        if (Dm.length(GLOB.rune_types) == 0)
        {
            to_chat(cultist, span_cult(I18n.T("There appears to be no runes to scribe. Contact your god about this!")));
            _stack_trace(Dm.text("[] - [] attempted to scribe a rune, but the global rune list is empty!", type, cultist), "code/datums/components/cult_ritual_item.dm", 260);
            return FALSE;
        }

        entered_rune_name = await tgui_input_list(cultist, "Choose a rite to scribe", "Sigils of Power", GLOB.rune_types);
        if (entered_rune_name == null)
            return FALSE;
        if (!can_scribe_rune(tool, cultist))
            return FALSE;

        rune_to_scribe = GLOB.rune_types[entered_rune_name] as Type;
        if (rune_to_scribe == null)
        {
            _stack_trace(Dm.text("[] - [] attempted to scribe a rune, but did not find a path from the global rune list!", type, cultist), "code/datums/components/cult_ritual_item.dm", 271);
            return FALSE;
        }

        if (Dm.truthy(Dm.initial(rune_to_scribe, (obj_effect_rune p) => p.req_keyword)))
        {
            chosen_keyword = await tgui_input_text(cultist, "Keyword for the new rune", "Words of Power", max_length: MAX_NAME_LEN) as string;
            if (string.IsNullOrEmpty(chosen_keyword))
            {
                drawing_a_rune = FALSE;
                await start_scribe_rune(tool, cultist);
                return FALSE;
            }
        }

        our_turf = get_turf(cultist); //we may have moved. adjust as needed...

        if (!can_scribe_rune(tool, cultist))
            return FALSE;

        if (typeof(obj_effect_rune_summon).IsAssignableFrom(rune_to_scribe) && (!Dm.truthy(is_station_level(our_turf.z)) || get_area(cultist) is area_space))
        {
            to_chat(cultist, span_cult_italic(I18n.T("The veil is not weak enough here to summon a cultist, you must be on station!")));
            return null;
        }

        if (typeof(obj_effect_rune_apocalypse).IsAssignableFrom(rune_to_scribe))
        {
            if (Dm.num(world.time) - Dm.num(SSticker.round_start_time) <= 6000)
            {
                float wait = 6000 - (Dm.num(world.time) - Dm.num(SSticker.round_start_time));
                to_chat(cultist, span_cult_italic(I18n.T("The veil is not yet weak enough for this rune - it will be available in [].", DisplayTimeText(wait))));
                return null;
            }
            if (!check_if_in_ritual_site(cultist, user_team, true))
                return null;
        }

        if (typeof(obj_effect_rune_narsie).IsAssignableFrom(rune_to_scribe))
        {
            if (!Dm.truthy(await scribe_narsie_rune(cultist, user_team)))
                return null;
            our_turf = get_turf(cultist); //we may have moved. adjust as needed...
        }

        bool can_have_blood = Dm.truthy(CAN_HAVE_BLOOD(cultist));

        cultist.visible_message(
            span_warning(I18n.T("[] []!", cultist, can_have_blood
                ? Dm.text("cuts open [] arm and begins writing in [] own blood", cultist.p_their(), cultist.p_their())
                : "begins sketching out a strange design")),
            span_cult(I18n.T("You [] begin drawing a sigil of the Geometer.", can_have_blood ? "slice open your arm and " : "")));

        if (can_have_blood)
            await cultist.apply_damage(Dm.num(Dm.initial(rune_to_scribe, (obj_effect_rune p) => p.scribe_damage)), BRUTE, pick(GLOB.arm_zones), wound_bonus: CANT_WOUND); // *cuts arm* *bone explodes* ever have one of those days?

        float scribe_mod = Dm.num(Dm.initial(rune_to_scribe, (obj_effect_rune p) => p.scribe_delay));
        if (!Dm.truthy(Dm.initial(rune_to_scribe, (obj_effect_rune p) => p.no_scribe_boost)) && Dm.@in(our_turf.GetType(), turfs_that_boost_us))
            scribe_mod *= 0.5f;

        string scribe_started = Dm.initial(rune_to_scribe, (obj_effect_rune p) => p.started_creating) as string;
        string scribe_failed = Dm.initial(rune_to_scribe, (obj_effect_rune p) => p.failed_to_create) as string;
        if (!string.IsNullOrEmpty(scribe_started))
            await Dm.@new<datum_callback>(GLOBAL_PROC, scribe_started).Invoke();
        datum_callback failed = null;
        if (!string.IsNullOrEmpty(scribe_failed))
            failed = Dm.@new<datum_callback>(GLOBAL_PROC, scribe_failed);

        Dm.output_to(cultist, sound(Dm.resource("sound/items/weapons/slice.ogg"), 0, 1, 10)); // SEND_SOUND
        if (!Dm.truthy(await do_after(cultist, scribe_mod, target: get_turf(cultist), timed_action_flags: IGNORE_SLOWDOWNS)))
        {
            cleanup_shields();
            if (failed != null)
                await failed.Invoke();
            return FALSE;
        }
        if (!can_scribe_rune(tool, cultist))
        {
            cleanup_shields();
            if (failed != null)
                await failed.Invoke();
            return FALSE;
        }

        cultist.visible_message(
            span_warning(I18n.T("[] creates a strange circle[].", cultist, can_have_blood ? Dm.text(" in [] own blood", cultist.p_their()) : "")),
            span_cult(I18n.T("You finish drawing the arcane markings of the Geometer.")));

        cleanup_shields();
        var made_rune = Dm.@new(rune_to_scribe, our_turf, chosen_keyword) as obj_effect_rune;
        await made_rune.add_mob_blood(cultist);

        to_chat(cultist, span_cult(I18n.T("The [] rune []", LOWER_TEXT(made_rune.cultist_name), made_rune.cultist_desc)));
        cultist.log_message(Dm.text("scribed \\a [] rune using [] ([])", LOWER_TEXT(made_rune.cultist_name), parent, parent.GetType()), LOG_GAME);
        SSblackbox.record_feedback("tally", "cult_runes_scribed", 1, made_rune.cultist_name);

        return TRUE;
    }

    /// The process of scribing the nar'sie rune.
    // tg: code/datums/components/cult_ritual_item.dm:354
    public virtual async DmTask<object> scribe_narsie_rune(mob_living cultist = null, datum_team_cult cult_team = null)
    {
        var summon_objective = Dm.locate<datum_objective_eldergod>(cult_team.objectives);
        var sac_objective = Dm.locate<datum_objective_sacrifice>(cult_team.objectives);
        if (!check_if_in_ritual_site(cultist, cult_team))
            return FALSE;
        if (sac_objective != null && !Dm.truthy(sac_objective.check_completion()))
        {
            to_chat(cultist, span_warning(I18n.T("The sacrifice is not complete. The portal would lack the power to open if you tried!")));
            return FALSE;
        }
        if (Dm.truthy(summon_objective.check_completion()))
        {
            to_chat(cultist, span_cult_large(I18n.T("\"I am already here. There is no need to try to summon me now.\"")));
            return FALSE;
        }
        object confirm_final = await tgui_alert(cultist, "This is the FINAL step to summon Nar'Sie; it is a long, painful ritual and the crew will be alerted to your presence.", "Are you prepared for the final battle?", Dm.list("My life for Nar'Sie!", "No"));
        if (Dm.eq(confirm_final, "No"))
        {
            to_chat(cultist, span_cult(I18n.T("You decide to prepare further before scribing the rune.")));
            return null;
        }
        if (!check_if_in_ritual_site(cultist, cult_team))
            return FALSE;
        area summon_location = get_area(cultist) as area;
        bool cult_music_played = TgState.Current.datum_component_cult_ritual_item__scribe_narsie_rune__cult_music_played;
        priority_announce(
            text: Dm.text("Figments from an eldritch god are being summoned by [] into [] from an unknown dimension. Disrupt the ritual at all costs!", cultist.real_name, summon_location.get_original_area_name()),
            sound: cult_music_played ? "sound/announcer/notice/notice3.ogg" : "sound/music/antag/bloodcult/bloodcult_scribe.ogg",
            sender_override: Dm.text("[] Higher Dimensional Affairs", command_name()),
            has_important_message: TRUE);
        TgState.Current.datum_component_cult_ritual_item__scribe_narsie_rune__cult_music_played = true;
        foreach (turf shielded_turf in Dm.each<turf>(spiral_range_turfs(1, cultist, 1)))
            LAZYADD(ref shields, Dm.@new<obj_structure_emergency_shield_cult_narsie>(shielded_turf));

        notify_ghosts(
            Dm.text("[] has begun scribing a Nar'Sie rune!", cultist.real_name),
            source: cultist,
            header: "Maranax Infirmux!",
            notify_flags: NOTIFY_CATEGORY_NOFLASH);

        return TRUE;
    }

    /// Whether a rune can be scraped by a cultist; used between the inputs of do_scrape_rune.
    // tg: code/datums/components/cult_ritual_item.dm:392
    public virtual async DmTask<bool> can_scrape_rune(obj_effect_rune rune = null, mob_living cultist = null)
    {
        if (!Dm.truthy(IS_CULTIST(cultist)))
            return false;

        if (!Dm.truthy(cultist.is_holding(parent as obj_item)))
            return false;

        if (!Dm.truthy(await rune.Adjacent(cultist)))
            return false;

        if (Dm.truthy(cultist.incapacitated))
            return false;

        if (cultist.stat == DEAD)
            return false;

        return true;
    }

    /// Whether a rune can be scribed by a cultist; used between the inputs of do_scribe_rune.
    // tg: code/datums/components/cult_ritual_item.dm:418
    public virtual bool can_scribe_rune(obj_item tool = null, mob_living cultist = null)
    {
        if (!Dm.truthy(IS_CULTIST(cultist)))
        {
            to_chat(cultist, span_warning(I18n.T("[] is covered in unintelligible shapes and markings.", tool)));
            return false;
        }

        if (QDELETED(tool) || !Dm.truthy(cultist.is_holding(tool)))
            return false;

        if (Dm.truthy(cultist.incapacitated) || cultist.stat == DEAD)
        {
            to_chat(cultist, span_warning(I18n.T("You can't draw a rune right now.")));
            return false;
        }

        if (!check_rune_turf(get_turf(cultist), cultist))
            return false;

        return true;
    }

    /// Whether a turf is valid for having a rune placed there.
    // tg: code/datums/components/cult_ritual_item.dm:443
    public virtual bool check_rune_turf(turf target = null, mob_living cultist = null)
    {
        if (isspaceturf(target))
        {
            to_chat(cultist, span_warning(I18n.T("You cannot scribe runes in space!")));
            return false;
        }

        if (Dm.locate<obj_effect_rune>(target) != null)
        {
            to_chat(cultist, span_cult(I18n.T("There is already a rune here.")));
            return false;
        }

        area our_area = get_area(target) as area;
        if ((!Dm.truthy(is_station_level(target.z)) && !Dm.truthy(is_mining_level(target.z))) || (our_area != null && ((int)Dm.num(our_area.area_flags) & CULT_PERMITTED) == 0))
        {
            to_chat(cultist, span_warning(I18n.T("The veil is not weak enough here.")));
            return false;
        }

        return true;
    }

    /// Whether a cultist is located in one of the ritual / summoning sites.
    // tg: code/datums/components/cult_ritual_item.dm:464
    public virtual bool check_if_in_ritual_site(mob_living cultist = null, datum_team_cult cult_team = null, bool fail_if_last_site = false)
    {
        var summon_objective = Dm.locate<datum_objective_eldergod>(cult_team.objectives);
        area our_area = get_area(cultist) as area;
        if (summon_objective == null)
        {
            to_chat(cultist, span_warning(I18n.T("There are no ritual sites on this station to scribe this rune!")));
            return false;
        }

        if (!Dm.@in(our_area, summon_objective.summon_spots))
        {
            to_chat(cultist, span_warning(I18n.T("This veil is not weak enough here - it can only be scribed in []!", english_list(summon_objective.summon_spots))));
            return false;
        }

        if (fail_if_last_site && Dm.length(summon_objective.summon_spots) <= 1)
        {
            to_chat(cultist, span_warning(I18n.T("This rune cannot be scribed here - the ritual site must be reserved for the final summoning!")));
            return false;
        }

        return true;
    }

    /// Removes all shields from the shields list.
    // tg: code/datums/components/cult_ritual_item.dm:490
    public virtual void cleanup_shields()
    {
        foreach (obj_structure_emergency_shield_cult_narsie shield in Dm.each<obj_structure_emergency_shield_cult_narsie>(shields))
        {
            LAZYREMOVE(ref shields, shield);
            if (!QDELETED(shield))
                qdel(shield);
        }
    }
}

public sealed partial class TgState
{
    // tg: code/datums/components/cult_ritual_item.dm:372  /datum/component/cult_ritual_item/scribe_narsie_rune's var/static/cult_music_played
    internal bool datum_component_cult_ritual_item__scribe_narsie_rune__cult_music_played;
}
