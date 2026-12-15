// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The knowledge and process of heretic sacrificing.

/**
 * Allows the heretic to sacrifice living heart targets.
 */
// tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:12
public partial class datum_heretic_knowledge_hunt_and_sacrifice : datum_heretic_knowledge
{
    /// How long we put the target so sleep for (during sacrifice).
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:4  #define SACRIFICE_SLEEP_DURATION (file-local)
    private const float SACRIFICE_SLEEP_DURATION = 12 * SECONDS;
    /// How long sacrifices must stay in the shadow realm to survive.
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:6  #define SACRIFICE_REALM_DURATION (file-local)
    private const float SACRIFICE_REALM_DURATION = 2.5f * MINUTES;

    /// Whether we've generated a heretic sacrifice z-level yet, from any heretic.
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:25  var/static/heretic_level_generated
    public static float heretic_level_generated
    {
        get => TgState.Current.datum_heretic_knowledge_hunt_and_sacrifice__heretic_level_generated;
        set => TgState.Current.datum_heretic_knowledge_hunt_and_sacrifice__heretic_level_generated = value;
    }

    /// Lazylist of minds that we won't pick as targets.
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:29  var/static/list/datum/mind/target_blacklist
    public static ref DmList target_blacklist => ref TgState.Current.datum_heretic_knowledge_hunt_and_sacrifice__target_blacklist;

    /// Evil organs we can put in people
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:33  var/static/list/grantable_organs
    public static DmList grantable_organs => TgState.Current.datum_heretic_knowledge_hunt_and_sacrifice__grantable_organs ??= Dm.list(
        typeof(obj_item_organ_appendix_corrupt),
        typeof(obj_item_organ_eyes_corrupt),
        typeof(obj_item_organ_heart_corrupt),
        typeof(obj_item_organ_liver_corrupt),
        typeof(obj_item_organ_lungs_corrupt),
        typeof(obj_item_organ_stomach_corrupt),
        typeof(obj_item_organ_tongue_corrupt));

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:44
    public override object Destroy(float? force = null)
    {
        heretic_mind = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:48
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);
        obtain_targets(user as mob_living, silent: TRUE, heretic_datum: our_heretic);
        heretic_mind = our_heretic.owner;

        // tg: #ifndef UNIT_TESTS (active in production)
        if (!Dm.truthy(heretic_level_generated))
        {
            heretic_level_generated = TRUE;
            log_game("Loading heretic lazytemplate for heretic sacrifices...");
            Waiting.Detach(generate_heretic_z_level()); // INVOKE_ASYNC
        }
    }

    /// Generate the sacrifice z-level.
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:61
    public virtual async DmTask generate_heretic_z_level()
    {
        if (!Dm.truthy(await SSmapping.lazy_load_template(LAZY_TEMPLATE_KEY_HERETIC_SACRIFICE)))
        {
            log_game("The heretic sacrifice template failed to load.");
            message_admins("The heretic sacrifice lazy template failed to load. Heretic sacrifices won't be teleported to the shadow realm. If you want, you can spawn an /obj/effect/landmark/heretic somewhere to stop that from happening.");
            throw Dm.CRASH("Failed to lazy load heretic sacrifice template!", "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 66);
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:68
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        // First we have to check if the heretic has a Living Heart.
        // You may wonder why we don't straight up prevent them from invoking the ritual if they don't have one -
        // Hunt and sacrifice should always be invokable for clarity's sake, even if it'll fail immediately.
        if (!Dm.eq(heretic_datum.has_living_heart(), HERETIC_HAS_LIVING_HEART))
        {
            loc.balloon_alert(user, I18n.T("ritual failed, no living heart!"));
            return FALSE;
        }

        // We've got no targets set, let's try to set some.
        // If we recently failed to acquire targets, we will be unable to acquire any.
        if (LAZYLEN(heretic_datum.sac_targets) == 0)
        {
            Dm.append(atoms, user);
            return TRUE;
        }

        if (Dm.istype(get_area(loc), typeof(area_centcom_heretic_backdoor)))
        {
            loc.balloon_alert(user, I18n.T("ritual failed, invalid location!"));
            switch (backdoor_sacrifice_attempts)
            {
                case 0:
                    to_chat(user, span_mansus(I18n.T("Attempting a sacrifice so close to the gods is risky...")));
                    break;
                case 1:
                    to_chat(user, span_mansus(I18n.T("<i>You hear a knocking sound[]...</i>", HAS_TRAIT(user, TRAIT_DEAF) ? I18n.T(", despite your deafness") : "")));
                    break;
                case 2:
                    to_chat(user, span_mansus(I18n.T("<i>The knocking grows louder...")));
                    await user.soundbang_act(SOUNDBANG_NORMAL, deafen_pwr: 10 * SECONDS, stun_pwr: 1 * SECONDS, damage_pwr: 10, ignore_deafness: TRUE);
                    break;
                case 3:
                    to_chat(user, span_mansus(I18n.T("<i>The knocking becomes deafening!</i>")));
                    await user.soundbang_act(SOUNDBANG_OVERWHELMING, deafen_pwr: 20 * SECONDS, stun_pwr: 4 * SECONDS, damage_pwr: 20, ignore_deafness: TRUE);
                    break;
                case 4:
                    if (Dm.truthy(await begin_sacrifice(user as mob_living_carbon_human)))
                        to_chat(user, span_mansus(I18n.T("<b><i>Your insolence is punished!</i></b>")));
                    else
                        to_chat(user, span_mansus(I18n.T("The knocking stops - but you can't help but feel like you've dodged a bullet, somehow.")));
                    break;
                default:
                    if (backdoor_sacrifice_attempts >= 5)
                        to_chat(user, span_mansus(I18n.T("You don't think trying it again would provide any more insight...")));
                    break;
            }

            backdoor_sacrifice_attempts++;
            return FALSE;
        }

        // If we have targets, we can check to see if we can do a sacrifice
        // Let's remove any humans in our atoms list that aren't a sac target
        foreach (mob_living_carbon_human sacrifice in Dm.each<mob_living_carbon_human>(atoms))
        {
            // If the mob's not in soft crit or worse, remove from list
            if (Dm.num(sacrifice.stat) < SOFT_CRIT)
                Dm.remove(atoms, sacrifice);
            // Otherwise if it's neither a target nor a cultist, remove it
            else if (!Dm.@in(sacrifice, heretic_datum.sac_targets) && !Dm.truthy(IS_CULTIST(sacrifice)))
                Dm.remove(atoms, sacrifice);
        }

        // Finally, return TRUE if we have a target in the list
        if (Dm.locate_type(typeof(mob_living_carbon_human), atoms) != null)
            return TRUE;

        // or FALSE if we don't
        loc.balloon_alert(user, I18n.T("ritual failed, no sacrifice found!"));
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:122
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        // Force it to work if the sacrifice is a cultist, even if there's no targets.
        var sac = selected_atoms[1] as mob_living_carbon_human;
        if (LAZYLEN(heretic_datum.sac_targets) == 0 && !Dm.truthy(IS_CULTIST(sac)))
        {
            if (Dm.truthy(obtain_targets(user, heretic_datum: heretic_datum)))
                return TRUE;
            else
            {
                loc.balloon_alert(user, I18n.T("ritual failed, no targets found!"));
                return FALSE;
            }
        }

        await sacrifice_process(user, selected_atoms, loc);
        return TRUE;
    }

    /**
     * Obtain a list of targets for the user to hunt down and sacrifice.
     * Tries to get four targets (minds) with living human currents.
     *
     * Returns FALSE if no targets are found, TRUE if the targets list was populated.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:142
    public virtual object obtain_targets(mob_living user = null, float? silent = null, datum_antagonist_heretic heretic_datum = null)
    {
        silent ??= FALSE;

        // First construct a list of minds that are valid objective targets.
        DmList valid_targets = Dm.list();
        foreach (datum_mind possible_target in Dm.each_cast<datum_mind>(get_crewmember_minds()))
        {
            if (possible_target == user.mind)
                continue;
            if (Dm.@in(possible_target, target_blacklist))
                continue;
            if (!ishuman(possible_target.current))
                continue;
            if (Dm.eq(possible_target.current.stat, DEAD))
                continue;

            Dm.append(valid_targets, possible_target);
        }

        if (valid_targets.len == 0)
        {
            if (!Dm.truthy(silent))
                to_chat(user, span_mansus(I18n.T("No sacrifice targets could be found!")));
            return FALSE;
        }

        // Now, let's try to get four targets.
        // - One completely random
        // - One from your department
        // - One from security
        // - One from heads of staff ("high value")
        DmList final_targets = Dm.list();

        // First target, any command.
        foreach (datum_mind head_mind in Dm.each_cast<datum_mind>(shuffle(valid_targets)))
        {
            if (Dm.truthy(Dm.bitand(head_mind.assigned_role?.job_flags, JOB_HEAD_OF_STAFF)))
            {
                Dm.append(final_targets, head_mind);
                Dm.remove(valid_targets, head_mind);
                break;
            }
        }

        // Second target, any security
        foreach (datum_mind sec_mind in Dm.each_cast<datum_mind>(shuffle(valid_targets)))
        {
            if (Dm.truthy(Dm.bitand(sec_mind.assigned_role?.departments_bitflags, DEPARTMENT_BITFLAG_SECURITY)))
            {
                Dm.append(final_targets, sec_mind);
                Dm.remove(valid_targets, sec_mind);
                break;
            }
        }

        // Third target, someone in their department.
        foreach (datum_mind department_mind in Dm.each_cast<datum_mind>(shuffle(valid_targets)))
        {
            if (Dm.truthy(Dm.bitand(department_mind.assigned_role?.departments_bitflags, user.mind.assigned_role?.departments_bitflags)))
            {
                Dm.append(final_targets, department_mind);
                Dm.remove(valid_targets, department_mind);
                break;
            }
        }

        // Now grab completely random targets until we'll full
        int target_sanity = 0;
        while (final_targets.len < num_targets_to_generate && valid_targets.len > num_targets_to_generate && target_sanity < 25)
        {
            Dm.append(final_targets, pick_n_take(valid_targets));
            target_sanity++;
        }

        if (!Dm.truthy(silent))
            to_chat(user, span_danger(I18n.T("Your targets have been determined. Your Living Heart will allow you to track their position. Go and sacrifice them!")));

        foreach (datum_mind chosen_mind in Dm.each_cast<datum_mind>(final_targets))
        {
            heretic_datum.add_sacrifice_target(chosen_mind.current as mob_living_carbon_human);
            if (!Dm.truthy(silent))
                to_chat(user, span_danger(I18n.T("[], the [].", chosen_mind.current.real_name, chosen_mind.assigned_role?.title)));
        }

        return TRUE;
    }

    /**
     * Begin the process of sacrificing the target.
     *
     * Arguments
     * * user - the mob doing the sacrifice (a heretic)
     * * selected_atoms - a list of all atoms chosen. Should be (at least) one human.
     * * loc - the turf the sacrifice is occurring on
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:218
    public virtual async DmTask sacrifice_process(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        var sacrifice = Dm.locate_type(typeof(mob_living_carbon_human), selected_atoms) as mob_living_carbon_human;
        if (sacrifice == null)
            throw Dm.CRASH(Dm.text("[] sacrifice_process didn't have a human in the atoms list. How'd it make it so far?", type), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 223);
        if (!Dm.@in(sacrifice, heretic_datum.sac_targets) && !Dm.truthy(IS_CULTIST(sacrifice)))
            throw Dm.CRASH(Dm.text("[] sacrifice_process managed to get a non-target, non-cult human. This is incorrect.", type), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 225);

        if (sacrifice.mind != null)
            LAZYADD(ref target_blacklist, sacrifice.mind);
        foreach (datum_antagonist_heretic all_heretic in Dm.each<datum_antagonist_heretic>(GLOB.antagonists))
            all_heretic.remove_sacrifice_target(sacrifice);

        string feedback = I18n.T("Your patrons accept your offer");
        object sac_job_flag = Dm.bitor(sacrifice.mind?.assigned_role?.job_flags, sacrifice.last_mind?.assigned_role?.job_flags);
        var cultist_datum = GET_CULTIST(sacrifice);
        // Heads give 3 points, cultists give 1 point (and a special reward), normal sacrifices give 2 points.
        heretic_datum.total_sacrifices++;
        heretic_datum.SEND_SIGNAL(COMSIG_HERETIC_SACRIFICE, Dm.list(heretic_datum, sacrifice, Dm.bitand(sac_job_flag, JOB_HEAD_OF_STAFF)));
        if (Dm.truthy(Dm.bitand(sac_job_flag, JOB_HEAD_OF_STAFF)))
        {
            await heretic_datum.adjust_knowledge_points(3);
            heretic_datum.high_value_sacrifices++;
            feedback += I18n.T(" <i>graciously</i>");
        }
        if (cultist_datum != null)
        {
            await heretic_datum.adjust_knowledge_points(1);
            await grant_reward(user, sacrifice, loc);
            // easier to read
            float rewards_given = heretic_datum.rewards_given;
            // Chance for it to send a warning to cultists, higher with each reward. Stops after 5 because they probably got the hint by then.
            if (prob(min(15 * rewards_given)) && rewards_given <= 5)
            {
                foreach (datum_mind mind in Dm.each_cast<datum_mind>(cultist_datum.cult_team.members))
                {
                    if (mind.current != null)
                    {
                        Dm.output_to(mind.current, sound(Dm.resource("sound/effects/magic/clockwork/narsie_attack.ogg"))); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
                        string message = span_narsie(I18n.T("A vile heretic has ")) +
                            span_cult_large(span_hypnophrase(I18n.T("sacrificed"))) +
                            span_narsie(I18n.T(" one of our own. Destroy and sacrifice the infidel before it claims more!"));
                        to_chat(mind.current, message);
                    }
                }
                // he(retic) gets a warn too
                to_chat(user, span_narsiesmall(I18n.T("How DARE you!? I will see you destroyed for this.")));
                string non_flavor_warning = span_cult_bold(I18n.T("You feel that your action has attracted ")) + span_hypnophrase(I18n.T("attention")) + span_cult_bold(".");
                to_chat(user, non_flavor_warning);
            }
            return;
        }
        else
            await heretic_datum.adjust_knowledge_points(2);

        to_chat(user, span_hypnophrase(Dm.text("[].", feedback)));
        if (!Dm.truthy(await begin_sacrifice(sacrifice)))
        {
            await disembowel_target(sacrifice);
            return;
        }

        await sacrifice.apply_status_effect(typeof(datum_status_effect_heretic_curse), user);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:270
    public virtual async DmTask grant_reward(mob_living user = null, mob_living sacrifice = null, turf loc = null)
    {
        // Visible and audible encouragement!
        to_chat(user, span_big(span_hypnophrase(I18n.T("A servant of the Sanguine Apostate!"))));
        to_chat(user, span_mansus(I18n.T("Your patrons are rapturous!")));
        playsound(sacrifice, Dm.resource("sound/effects/magic/disintegrate.ogg"), 75, TRUE);

        // Drop all items and splatter them around messily.
        var dustee_items = await sacrifice.unequip_everything() as DmList;
        foreach (obj_item loot in Dm.each_cast<obj_item>(dustee_items))
            Waiting.Detach(loot.throw_at(get_step_rand(sacrifice), 2, 4, user, TRUE));

        // The loser is DUSTED.
        await sacrifice.dust(just_ash: TRUE, drop_items: TRUE);

        // Increase reward counter
        var antag = GET_HERETIC(user);
        antag.rewards_given++;

        // Cool effect for the rune as well as the item
        var rune = Dm.locate_type(typeof(obj_effect_heretic_rune), range(2, user)) as obj_effect_heretic_rune;
        if (rune != null)
        {
            rune.gender_reveal(
                outline_color: COLOR_CULT_RED,
                ray_color: null,
                do_float: FALSE,
                do_layer: FALSE);
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(deposit_reward), user, loc, null, rune), 5 * SECONDS, file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 299);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:302
    public virtual async DmTask<object> deposit_reward(mob user = null, turf loc = null, float? loop = null, obj rune = null)
    {
        loop ??= 0;
        if (loop > 5) // Max limit for retrying a reward
            return null;
        // Remove the outline, we don't need it anymore.
        rune?.remove_filter("reward_outline");
        playsound(loc, Dm.resource("sound/effects/magic/repulse.ogg"), 75, TRUE);
        var heretic_datum = GET_HERETIC(user);
        if (!(heretic_datum != null))
            throw Dm.CRASH(assertion_message("code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 311, "heretic_datum"), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 311);
        // This list will be almost identical to unlocked_heretic_items, with the same keys, the difference being the values will be 1 to 5.
        DmList rewards = heretic_datum.unlocked_heretic_items.Copy();
        // We will make it increasingly less likely to get a reward if you've already got it
        foreach (object possible_reward in Dm.each(heretic_datum.unlocked_heretic_items))
        {
            float amount_already_awarded = Dm.num(heretic_datum.unlocked_heretic_items[possible_reward]);
            rewards[possible_reward] = max(5 - (amount_already_awarded * 2), 1);
        }

        var reward_type = pick_weight(rewards) as Type;
        var reward = await Dm.new_async(reward_type, loc) as atom;

        if (isliving(reward))
        {
            if (Dm.eq(await summon_ritual_mob(user as mob_living, loc, reward), FALSE))
            {
                qdel(reward);
                return await deposit_reward(user, loc, loop + 1, rune); // If no ghosts, try again until limit is hit
            }
        }
        else if (isitem(reward))
        {
            var item_reward = reward as obj_item;
            item_reward.gender_reveal(outline_color: null, ray_color: COLOR_CULT_RED);
        }

        if (!(reward != null))
            throw Dm.CRASH(assertion_message("code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 331, "reward"), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 331);
        heretic_datum.unlocked_heretic_items[reward.type] = Dm.num(heretic_datum.unlocked_heretic_items[reward.type]) + 1;

        return reward;
    }

    /**
     * This proc is called from [proc/sacrifice_process] after the heretic successfully sacrifices [sac_target].)
     *
     * Sets off a chain that sends the person sacrificed to the shadow realm to dodge hands to fight for survival.
     *
     * Arguments
     * * sac_target - the mob being sacrificed.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:344
    public virtual async DmTask<object> begin_sacrifice(mob_living_carbon_human sac_target = null)
    {
        var our_heretic = heretic_mind?.has_antag_datum(typeof(datum_antagonist_heretic)) as datum_antagonist_heretic;
        if (our_heretic == null)
            throw Dm.CRASH(Dm.text("[] - begin_sacrifice was called, and no heretic [] could be found!", type, heretic_mind != null ? "antag datum" : "mind"), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 349);

        if (LAZYLEN(GLOB.heretic_sacrifice_landmarks) == 0)
            throw Dm.CRASH(Dm.text("[] - begin_sacrifice was called, but no heretic sacrifice landmarks were found!", type), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 352);

        // tg indexes the landmarks with the path's datum, never one of their string keys, so the default landmark is always the one
        // taken (kept as tg does)
        var destination_landmark = (GLOB.heretic_sacrifice_landmarks[our_heretic.heretic_path] ?? GLOB.heretic_sacrifice_landmarks[PATH_START]) as obj_effect_landmark_heretic;
        if (destination_landmark == null)
            throw Dm.CRASH(Dm.text("[] - begin_sacrifice could not find a destination landmark OR default landmark to send the sacrifice! (Heretic's path: [])", type, our_heretic.heretic_path), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 356);

        turf destination = get_turf(destination_landmark);

        sac_target.visible_message(span_danger(I18n.T("[] begins to shudder violenty as dark tendrils begin to drag them into thin air!", sac_target)));
        await sac_target.equip_to_slot_or_del(await Dm.new_async<obj_item_restraints_handcuffs_cult>(), ITEM_SLOT_HANDCUFFED, indirect_action: TRUE);
        await sac_target.dropItemToGround(sac_target.legcuffed as obj_item, TRUE);

        await sac_target.adjust_organ_loss(ORGAN_SLOT_BRAIN, 85, 150);
        sac_target.do_jitter_animation();
        log_combat(heretic_mind.current, sac_target, "sacrificed");

        _addtimer(Dm.@new<datum_callback>(sac_target, nameof(mob_living_carbon.do_jitter_animation)), SACRIFICE_SLEEP_DURATION * (1f / 3), file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 370);
        _addtimer(Dm.@new<datum_callback>(sac_target, nameof(mob_living_carbon.do_jitter_animation)), SACRIFICE_SLEEP_DURATION * (2f / 3), file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 371);

        // If our target is dead, try to revive them
        // and if we fail to revive them, don't proceede the chain
        await sac_target.adjust_oxy_loss(-100, FALSE);
        if (!Dm.truthy(await sac_target.heal_and_revive(50, span_danger(I18n.T("[]'s heart begins to beat with an unholy force as they return from death!", sac_target)))))
            return FALSE;

        if (Dm.truthy(await sac_target.AdjustUnconscious(SACRIFICE_SLEEP_DURATION)))
            to_chat(sac_target, span_hypnophrase(I18n.T("Your mind feels torn apart as you fall into a shallow slumber...")));
        else
            to_chat(sac_target, span_hypnophrase(I18n.T("Your mind begins to tear apart as you watch dark tendrils envelop you.")));

        await sac_target.AdjustParalyzed(SACRIFICE_SLEEP_DURATION * 1.2f);
        await sac_target.AdjustImmobilized(SACRIFICE_SLEEP_DURATION * 1.2f);

        _addtimer(Dm.@new<datum_callback>(this, nameof(after_target_sleeps), sac_target, destination), SACRIFICE_SLEEP_DURATION * 0.5f, file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 389); // Teleport to the minigame

        return TRUE;
    }

    /**
     * This proc is called from [proc/begin_sacrifice] after the [sac_target] falls asleep), shortly after the sacrifice occurs.
     *
     * Teleports the [sac_target] to the heretic room, asleep.
     * If it fails to teleport, they will be disemboweled and stop the chain.
     *
     * Arguments
     * * sac_target - the mob being sacrificed.
     * * destination - the spot they're being teleported to.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:403
    public virtual async DmTask after_target_sleeps(mob_living_carbon_human sac_target = null, turf destination = null)
    {
        if (QDELETED(sac_target))
            return;

        // The target disconnected or something, we shouldn't bother sending them along.
        if (sac_target.client == null || sac_target.mind == null)
        {
            await disembowel_target(sac_target);
            return;
        }

        await curse_organs(sac_target);

        // Send 'em to the destination. If the teleport fails, just disembowel them and stop the chain
        if (destination == null || !Dm.truthy(await do_teleport(sac_target, destination, asoundin: Dm.resource("sound/effects/magic/repulse.ogg"), asoundout: Dm.resource("sound/effects/magic/blind.ogg"), no_effects: TRUE, channel: TELEPORT_CHANNEL_MAGIC, forced: TRUE)))
        {
            await disembowel_target(sac_target);
            return;
        }

        // If our target died during the (short) wait timer,
        // and we fail to revive them (using a lower number than before),
        // just disembowel them and stop the chain
        await sac_target.adjust_oxy_loss(-100, FALSE);
        if (!Dm.truthy(await sac_target.heal_and_revive(60, span_danger(I18n.T("[]'s heart begins to beat with an unholy force as they return from death!", sac_target)))))
        {
            await disembowel_target(sac_target);
            return;
        }

        to_chat(sac_target, span_big(span_hypnophrase(I18n.T("Unnatural forces begin to claw at your every being from beyond the veil."))));

        playsound(sac_target, Dm.resource("sound/music/antag/heretic/heretic_sacrifice.ogg"), 50, FALSE); // play theme

        await sac_target.apply_status_effect(typeof(datum_status_effect_unholy_determination), SACRIFICE_REALM_DURATION);
        _addtimer(Dm.@new<datum_callback>(this, nameof(after_target_wakes), sac_target), SACRIFICE_SLEEP_DURATION * 0.5f, file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 428); // Begin the minigame

        RegisterSignal(sac_target, COMSIG_MOVABLE_Z_CHANGED, nameof(on_target_escape)); // Cheese condition
        RegisterSignal(sac_target, COMSIG_LIVING_DEATH, nameof(on_target_death)); // Loss condition
    }

    /// Apply a sinister curse to some of the target's organs as an incentive to leave us alone
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:434
    public virtual async DmTask curse_organs(mob_living_carbon_human sac_target = null)
    {
        DmList usable_organs = grantable_organs.Copy();
        if (isplasmaman(sac_target))
            Dm.remove(usable_organs, typeof(obj_item_organ_lungs_corrupt)); // Their lungs are already more cursed than anything I could give them

        float total_implant = rand(2, 4);

        for (int i = 1; i <= total_implant; i++)
        {
            if (usable_organs.len == 0)
                return;
            var organ_path = pick_n_take(usable_organs) as Type;
            var to_give = await Dm.new_async(organ_path) as obj_item_organ;
            await to_give.Insert(sac_target);
        }

        await Dm.new_async<obj_effect_gibspawner_human_bodypartless>(get_turf(sac_target), sac_target);
        sac_target.visible_message(span_boldwarning(I18n.T("Several organs force themselves out of []!", sac_target)));
    }

    /**
     * This proc is called from [proc/after_target_sleeps] when the [sac_target] should be waking up.)
     *
     * Begins the survival minigame, featuring the sacrifice targets.
     * Gives them Helgrasp, throwing cursed hands towards them that they must dodge to survive.
     * Also gives them a status effect, Unholy Determination, to help them in this endeavor.
     *
     * Then applies some miscellaneous effects.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:461
    public virtual async DmTask after_target_wakes(mob_living_carbon_human sac_target = null)
    {
        if (QDELETED(sac_target))
            return;

        // About how long should the helgrasp last? (1 metab a tick = helgrasp_time / 2 ticks (so, 1 minute = 60 seconds = 30 ticks))
        float helgrasp_time = 1 * MINUTES;

        if (sac_target.reagents != null)
            await (sac_target.reagents as datum_reagents).add_reagent(typeof(datum_reagent_inverse_helgrasp_heretic), helgrasp_time / 20);
        await sac_target.apply_necropolis_curse(Dm.bitor(CURSE_BLINDING, CURSE_GRASPING));

        await sac_target.add_mood_event("shadow_realm", typeof(datum_mood_event_shadow_realm));

        await sac_target.flash_act();
        await sac_target.set_eye_blur_if_lower(30 * SECONDS);
        await sac_target.set_jitter_if_lower(20 * SECONDS);
        await sac_target.set_dizzy_if_lower(20 * SECONDS);
        await sac_target.adjust_hallucinations(24 * SECONDS);
        Waiting.Detach(sac_target.emote("scream"));

        to_chat(sac_target, span_reallybig(span_hypnophrase(I18n.T("The grasp of the Mansus reveal themselves to you!"))));
        to_chat(sac_target, span_hypnophrase(I18n.T("You feel invigorated! Fight to survive!")));
        // When it runs out, let them know they're almost home free
        _addtimer(Dm.@new<datum_callback>(this, nameof(after_helgrasp_ends), sac_target), helgrasp_time, file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 484);
        // Win condition
        object win_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(return_target), sac_target), SACRIFICE_REALM_DURATION, TIMER_STOPPABLE, file: "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", line: 486);
        return_timers ??= Dm.list(); // LAZYSET
        return_timers[REF(sac_target)] = win_timer;
    }

    /**
     * This proc is called from [proc/after_target_wakes] after the helgrasp runs out in the [sac_target].)
     *
     * It gives them a message letting them know it's getting easier and they're almost free.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:494
    public virtual void after_helgrasp_ends(mob_living_carbon_human sac_target = null)
    {
        if (QDELETED(sac_target) || Dm.eq(sac_target.stat, DEAD))
            return;

        to_chat(sac_target, span_hypnophrase(I18n.T("The worst is behind you... Not much longer! Hold fast, or expire!")));
    }

    /**
     * This proc is called from [proc/begin_sacrifice] if the target survived the shadow realm), or [COMSIG_LIVING_DEATH] if they don't.
     *
     * Teleports [sac_target] back to a random safe turf on the station (or observer spawn if it fails to find a safe turf).
     * Also clears their status effects, unregisters any signals associated with the shadow realm, and sends a message
     * to the heretic who did the sacrificed about whether they survived, and where they ended up.
     *
     * Arguments
     * * sac_target - the mob being sacrificed
     * * heretic - the heretic who originally did the sacrifice.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:511
    public virtual async DmTask return_target(mob_living_carbon_human sac_target = null)
    {
        if (QDELETED(sac_target))
            return;

        object current_timer = LAZYACCESS(return_timers, REF(sac_target));
        if (Dm.truthy(current_timer))
            deltimer(current_timer);
        LAZYREMOVE(ref return_timers, REF(sac_target));

        UnregisterSignal(sac_target, COMSIG_MOVABLE_Z_CHANGED);
        UnregisterSignal(sac_target, COMSIG_LIVING_DEATH);
        sac_target.remove_status_effect(typeof(datum_status_effect_necropolis_curse));
        sac_target.remove_status_effect(typeof(datum_status_effect_unholy_determination));
        if (sac_target.reagents != null)
            await (sac_target.reagents as datum_reagents).del_reagent(typeof(datum_reagent_inverse_helgrasp_heretic));
        await sac_target.uncuff();
        sac_target.clear_mood_event("shadow_realm");
        if (IS_HERETIC(sac_target))
        {
            var victim_heretic = sac_target.mind?.has_antag_datum(typeof(datum_antagonist_heretic)) as datum_antagonist_heretic;
            await victim_heretic.adjust_knowledge_points(-3);
        }

        // Wherever we end up, we sure as hell won't be able to explain
        await sac_target.adjust_timed_status_effect(40 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
        await sac_target.adjust_stutter(40 * SECONDS);

        // They're already back on the station for some reason, don't bother teleporting
        turf below_target = get_turf(sac_target);
        // is_station_level runtimes when passed z = 0, so I'm being very explicit here about checking for nullspace until fixed
        // otherwise, we really don't want this to runtime error, as it'll get people stuck in hell forever - not ideal!
        if (below_target != null && below_target.z != 0 && Dm.truthy(is_station_level(below_target.z)))
            return;

        // Teleport them to a random safe coordinate on the station z level.
        turf safe_turf = get_safe_random_station_turf_equal_weight();
        var backup_loc = Dm.locate_type(typeof(obj_effect_landmark_observer_start), GLOB.landmarks_list) as obj_effect_landmark_observer_start;
        if (safe_turf == null)
        {
            safe_turf = get_turf(backup_loc);
            stack_trace(Dm.text("[] - return_target was unable to find a safe turf for [] to return to. Defaulting to observer start turf.", type, sac_target), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 550);
        }

        if (!Dm.truthy(await do_teleport(sac_target, safe_turf, asoundout: Dm.resource("sound/effects/magic/blind.ogg"), no_effects: TRUE, channel: TELEPORT_CHANNEL_MAGIC, forced: TRUE)))
        {
            safe_turf = get_turf(backup_loc);
            await sac_target.forceMove(safe_turf);
            stack_trace(Dm.text("[] - return_target was unable to teleport [] to the observer start turf. Forcemoving.", type, sac_target), "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm", 555);
        }

        if (Dm.eq(sac_target.stat, DEAD))
            await after_return_dead_target(sac_target);
        else
            await after_return_live_target(sac_target);

        if (heretic_mind?.current != null)
        {
            string composed_return_message = "";
            composed_return_message += span_notice(I18n.T("Your victim, [], was returned to the station - ", sac_target));
            if (Dm.eq(sac_target.stat, DEAD))
                composed_return_message += span_red(I18n.T("dead. "));
            else
                composed_return_message += span_green(I18n.T("alive, but with a shattered mind. "));

            composed_return_message += span_notice(I18n.T("You hear a whisper... "));
            composed_return_message += span_mansus(Dm.text("[]", get_area_name(safe_turf, TRUE)));
            to_chat(heretic_mind.current, composed_return_message);
        }
    }

    /**
     * If they die in the shadow realm, they lost. Send them back.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:578
    [SignalHandler]
    public virtual void on_target_death(mob_living_carbon_human sac_target = null, object gibbed = null)
    {
        if (Dm.truthy(gibbed)) // Nothing to return
            return;

        Waiting.NoSleep(return_target(sac_target));
    }

    /**
     * If they somehow cheese the shadow realm by teleporting out, they are disemboweled and killed.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:589
    [SignalHandler]
    public virtual void on_target_escape(mob_living_carbon_human sac_target = null, object old_z = null, object new_z = null)
    {
        to_chat(sac_target, span_boldwarning(I18n.T("Your attempt to escape the Mansus is not taken kindly!")));
        // Ends up calling return_target() via death signal to clean up.
        Waiting.NoSleep(disembowel_target(sac_target));
    }

    /**
     * This proc is called from [proc/return_target] if the [sac_target] survives the shadow realm.)
     *
     * Gives the sacrifice target some after effects upon ariving back to reality.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:601
    public virtual async DmTask after_return_live_target(mob_living_carbon_human sac_target = null)
    {
        to_chat(sac_target, span_hypnophrase(I18n.T("The fight is over, but at great cost. You have been returned to the station in one piece.")));
        if (IS_HERETIC(sac_target))
            to_chat(sac_target, span_big(span_hypnophrase(I18n.T("You don't remember anything leading up to the experience, but you feel your connection with the Mansus weakened - Knowledge once known, forgotten..."))));
        else
            to_chat(sac_target, span_big(span_hypnophrase(I18n.T("You don't remember anything leading up to the experience - All you can think about are those horrific hands..."))));

        // Oh god where are we?
        await sac_target.flash_act();
        await sac_target.adjust_confusion(60 * SECONDS);
        await sac_target.set_jitter_if_lower(120 * SECONDS);
        await sac_target.set_eye_blur_if_lower(100 * SECONDS);
        await sac_target.set_dizzy_if_lower(1 * MINUTES);
        await sac_target.AdjustKnockdown(80);
        await sac_target.adjust_stamina_loss(120);

        // Glad i'm outta there, though!
        await sac_target.add_mood_event("shadow_realm_survived", typeof(datum_mood_event_shadow_realm_live));
        if (IS_HERETIC(sac_target))
            await sac_target.add_mood_event("shadow_realm_survived_sadness", typeof(datum_mood_event_shadow_realm_live_sad_heretic));
        else
            await sac_target.add_mood_event("shadow_realm_survived_sadness", typeof(datum_mood_event_shadow_realm_live_sad));

        // Could use a little pick-me-up...
        if (sac_target.reagents != null)
        {
            await (sac_target.reagents as datum_reagents).add_reagent(typeof(datum_reagent_medicine_atropine), 8);
            await (sac_target.reagents as datum_reagents).add_reagent(typeof(datum_reagent_medicine_epinephrine), 8);
        }
    }

    /**
     * This proc is called from [proc/return_target] if the target dies in the shadow realm.)
     *
     * After teleporting the target back to the station (dead),
     * it spawns a special red broken illusion on their spot, for style.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:634
    public virtual async DmTask after_return_dead_target(mob_living_carbon_human sac_target = null)
    {
        to_chat(sac_target, span_hypnophrase(I18n.T("You failed to resist the horrors of the Mansus! Your ruined body has been returned to the station.")));
        to_chat(sac_target, span_big(span_hypnophrase(I18n.T("The experience leaves your mind torn and memories tattered. You will not remember anything leading up to the experience if revived."))));

        var illusion = await Dm.new_async<obj_effect_visible_heretic_influence>(get_turf(sac_target));
        illusion.name = I18n.T("weakened rift in reality");
        illusion.desc = I18n.T("A rift wide enough for something... or someone... to come through.");
        illusion.color = COLOR_DARK_RED;
    }

    /**
     * "Fuck you" proc that gets called if the chain is interrupted at some points.
     * Disembowels the [sac_target] and brutilizes their body. Throws some gibs around for good measure.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:647
    public virtual async DmTask disembowel_target(mob_living_carbon_human sac_target = null)
    {
        if (heretic_mind != null)
            log_combat(heretic_mind.current, sac_target, "disemboweled via sacrifice");
        await sac_target.spill_organs(DROP_ALL_REMAINS);
        await sac_target.apply_damage(250, BRUTE);
        if (!Dm.eq(sac_target.stat, DEAD))
        {
            sac_target.investigate_log("has been killed by heretic sacrifice.", INVESTIGATE_DEATHS);
            await sac_target.death();
        }
        sac_target.visible_message(
            span_danger(I18n.T("[]'s organs are pulled out of [] chest by shadowy hands!", sac_target, sac_target.p_their())),
            span_userdanger(I18n.T("Your organs are violently pulled out of your chest by shadowy hands!")));

        await Dm.new_async<obj_effect_gibspawner_human_bodypartless>(get_turf(sac_target), sac_target);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:25  var/static/heretic_level_generated
    internal float datum_heretic_knowledge_hunt_and_sacrifice__heretic_level_generated;
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:29  var/static/list/datum/mind/target_blacklist
    internal DmList datum_heretic_knowledge_hunt_and_sacrifice__target_blacklist;
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_knowledge.dm:33  var/static/list/grantable_organs
    internal DmList datum_heretic_knowledge_hunt_and_sacrifice__grantable_organs;
}
