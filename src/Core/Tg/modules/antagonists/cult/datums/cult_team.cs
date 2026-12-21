// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/datums/cult_team.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The blood cult's team: its size checks (the red eyes and the halos), its objectives, its round-end report and the blood mark.
// The var block is generated.

// tg: code/modules/antagonists/cult/datums/cult_team.dm:2
public partial class datum_team_cult : datum_team
{
    // tg: code/modules/antagonists/cult/datums/cult_team.dm:36
    public virtual async DmTask check_size()
    {
        if (Dm.truthy(cult_ascendent))
            return;

        float alive = 0;
        float cultplayers = 0;
        foreach (mob M in Dm.each<mob>(GLOB.player_list))
        {
            if (!Dm.eq(M.stat, DEAD))
            {
                if (Dm.truthy(IS_CULTIST(M)))
                    ++cultplayers;
                else
                    ++alive;
            }
        }

        if (cultplayers == 0) // ASSERT(cultplayers): we shouldn't be here
            throw Dm.CRASH(assertion_message("code/modules/antagonists/cult/datums/cult_team.dm", 54, "cultplayers"), "code/modules/antagonists/cult/datums/cult_team.dm", 54);
        float ratio = alive != 0 ? cultplayers / alive : 1;
        if (ratio > CULT_RISEN && !Dm.truthy(cult_risen))
        {
            foreach (datum_mind mind in Dm.each<datum_mind>(members))
            {
                if (mind.current != null)
                {
                    Dm.output_to(mind.current, sound(Dm.resource("sound/music/antag/bloodcult/bloodcult_eyes.ogg"))); // SEND_SOUND
                    to_chat(mind.current, span_cult_large(span_warning(I18n.T("The veil weakens as your cult grows, your eyes begin to glow..."))));
                    await mind.current.AddElement(typeof(datum_element_cult_eyes));
                }
            }
            cult_risen = TRUE;
            log_game(Dm.text("The blood cult has risen with [] players.", cultplayers));
        }

        if (ratio > CULT_ASCENDENT && !Dm.truthy(cult_ascendent))
        {
            foreach (datum_mind mind in Dm.each<datum_mind>(members))
            {
                if (mind.current != null)
                {
                    Dm.output_to(mind.current, sound(Dm.resource("sound/music/antag/bloodcult/bloodcult_halos.ogg"))); // SEND_SOUND
                    to_chat(mind.current, span_cult_large(span_warning(I18n.T("Your cult is ascendant and the red harvest approaches - you cannot hide your true nature for much longer!!"))));
                    await (mind.current as mob_living).apply_status_effect(typeof(datum_status_effect_cult_halo));
                }
            }
            cult_ascendent = TRUE;
            log_game(Dm.text("The blood cult has ascended with [] players.", cultplayers));
        }
    }

    // tg: code/modules/antagonists/cult/datums/cult_team.dm:81
    public override async DmTask add_member(datum_mind new_member = null)
    {
        await base.add_member(new_member);
        // A little hacky, but this checks that cult ghosts don't contribute to the size at maximum value.
        if (Dm.truthy(is_unassigned_job(new_member.assigned_role)))
            return;
        size_at_maximum++;
    }

    // tg: code/modules/antagonists/cult/datums/cult_team.dm:88
    public virtual async DmTask make_image(datum_objective_sacrifice sac_objective = null)
    {
        datum_job job_of_sacrifice = sac_objective.target.assigned_role;
        datum_preferences prefs_of_sacrifice = sac_objective.target.current.client.prefs;
        // tg passes list(SOUTH) in the dummy_key slot; the port flattens one direction anyway
        var reshape = await get_flat_human_icon(null, job_of_sacrifice, prefs_of_sacrifice, Dm.list(SOUTH)) as icon;
        reshape.Shift(SOUTH, 4);
        reshape.Shift(EAST, 1);
        reshape.Crop(7, 4, 26, 31);
        reshape.Crop(-5, -3, 26, 30);
        sac_objective.sac_image = reshape;
    }

    // tg: code/modules/antagonists/cult/datums/cult_team.dm:98
    public virtual async DmTask setup_objectives()
    {
        var sacrifice_objective = Dm.@new<datum_objective_sacrifice>();
        sacrifice_objective.team = this;
        await sacrifice_objective.find_target();
        Dm.append(ref objectives, sacrifice_objective);

        var summon_objective = Dm.@new<datum_objective_eldergod>();
        summon_objective.team = this;
        Dm.append(ref objectives, summon_objective);
    }

    // tg: code/modules/antagonists/cult/datums/cult_team.dm:108
    public virtual object check_cult_victory()
    {
        foreach (datum_objective O in Dm.each<datum_objective>(objectives))
        {
            if (Dm.eq(O.check_completion(), CULT_NARSIE_KILLED))
                return CULT_NARSIE_KILLED;
            else if (!Dm.truthy(O.check_completion()))
                return CULT_LOSS;
        }
        return CULT_VICTORY;
    }

    // tg: code/modules/antagonists/cult/datums/cult_team.dm:117
    public override object roundend_report()
    {
        DmList parts = Dm.list();
        object victory = check_cult_victory();

        if (Dm.eq(victory, CULT_NARSIE_KILLED)) // Epic failure, you summoned your god and then someone killed it.
            Dm.append(ref parts, "<span class='redtext big'>Nar'sie has been killed! The cult will haunt the universe no longer!</span>");
        else if (Dm.truthy(victory))
            Dm.append(ref parts, "<span class='greentext big'>The cult has succeeded! Nar'Sie has snuffed out another torch in the void!</span>");
        else
            Dm.append(ref parts, "<span class='redtext big'>The staff managed to stop the cult! Dark words and heresy are no match for Nanotrasen's finest!</span>");

        if (objectives.len > 0)
        {
            Dm.append(ref parts, "<b>The cultists' objectives were:</b>");
            int count = 1;
            foreach (datum_objective objective in Dm.each<datum_objective>(objectives))
            {
                Dm.append(ref parts, Dm.text("<b>Objective #[]</b>: [] []", count, objective.explanation_text, objective.get_roundend_success_suffix()));
                count++;
            }
        }

        if (members.len > 0)
        {
            Dm.append(ref parts, span_header("The cultists were:"));
            if (true_cultists != null && true_cultists.len > 0)
                Dm.append(ref parts, printplayerlist(true_cultists));
            else
                Dm.append(ref parts, printplayerlist(members));
        }

        return Dm.text("<div class='panel redborder'>[]</div>", Dm.jointext(parts, "<br>"));
    }

    // tg: code/modules/antagonists/cult/datums/cult_team.dm:147
    public virtual object is_sacrifice_target(datum_mind mind = null)
    {
        foreach (datum_objective_sacrifice sac_objective in Dm.each<datum_objective_sacrifice>(objectives))
        {
            if (mind == sac_objective.target)
                return TRUE;
        }
        return FALSE;
    }

    /// Sets a blood target for the cult.
    // tg: code/modules/antagonists/cult/datums/cult_team.dm:155
    public virtual async DmTask<object> set_blood_target(atom new_target = null, mob marker = null, float? duration = null)
    {
        float dur = duration ?? 90 * SECONDS;
        if (QDELETED(new_target))
            throw Dm.CRASH("A null or invalid target was passed to set_blood_target.", "code/modules/antagonists/cult/datums/cult_team.dm", 157);

        if (dur != INFINITY && blood_target_reset_timer != null)
            return FALSE;

        deltimer(blood_target_reset_timer);
        blood_target = new_target;
        RegisterSignal(blood_target, COMSIG_QDELETING, nameof(unset_blood_target_and_timer));
        var target_area = get_area(new_target);

        blood_target_image = Dm.image(Dm.resource("icons/effects/mouse_pointers/cult_target.dmi"), new_target, "glow", ABOVE_MOB_LAYER) as image;
        blood_target_image.appearance_flags = Dm.bitor(RESET_COLOR, KEEP_APART);
        blood_target_image.pixel_w = -new_target.pixel_x;
        blood_target_image.pixel_z = -new_target.pixel_y;

        foreach (datum_mind cultist in Dm.each<datum_mind>(members))
        {
            if (cultist.current == null)
                continue;

            if (Dm.eq(cultist.current.stat, DEAD) || cultist.current.client == null)
                continue;

            to_chat(cultist.current, span_bold(span_cult_large(Dm.text("[] has marked [] in \\the [] as the cult's top priority, get there immediately!", marker, blood_target, target_area))));
            Dm.output_to(cultist.current, sound(Dm.resource(Dm.str(SFX_HALLUCINATION_OVER_HERE)), 0, 1, 75)); // SEND_SOUND
            Dm.combine(cultist.current.client.images, blood_target_image);
            if (cultist.current.hud_used != null)
            {
                var arrow = await cultist.current.hud_used.add_screen_object(typeof(atom_movable_screen_navigate_arrow), HUD_CULTIST_ARROW, HUD_GROUP_INFO, update_screen: TRUE) as atom_movable_screen_navigate_arrow;
                arrow.start_effect(get_turf(new_target), COLOR_CULT_RED);
            }
        }

        if (dur != INFINITY)
            blood_target_reset_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(unset_blood_target)), dur, TIMER_STOPPABLE, file: "code/modules/antagonists/cult/datums/cult_team.dm", line: 190);
        return TRUE;
    }

    /// Unsets out blood target, clearing the images from all the cultists.
    // tg: code/modules/antagonists/cult/datums/cult_team.dm:193
    public virtual object unset_blood_target()
    {
        blood_target_reset_timer = null;

        foreach (datum_mind cultist in Dm.each<datum_mind>(members))
        {
            if (cultist.current == null)
                continue;
            if (Dm.eq(cultist.current.stat, DEAD) || cultist.current.client == null)
                continue;

            if (QDELETED(blood_target))
                to_chat(cultist.current, span_bold(span_cult_large(I18n.T("The blood mark's target is lost!"))));
            else
                to_chat(cultist.current, span_bold(span_cult_large(I18n.T("The blood mark has expired!"))));
            Dm.remove(cultist.current.client.images, blood_target_image);
        }

        UnregisterSignal(blood_target, COMSIG_QDELETING);
        blood_target = null;

        qdel(blood_target_image);
        blood_target_image = null;
        return null;
    }

    /// Unsets our blood target when they get deleted.
    // tg: code/modules/antagonists/cult/datums/cult_team.dm:216
    public virtual object unset_blood_target_and_timer(object source = null)
    {
        deltimer(blood_target_reset_timer);
        unset_blood_target();
        return null;
    }
}
