// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/abductor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_abductor;

namespace Anomaly.Core.Tg;

// The abductors' antagonist datums (agent, scientist, the solo scientist), their team with its experiment objective and round-end
// report, and the objective itself. The team's `team` var is declared by hand (the generated one reads as a path). The var blocks of
// the other classes are generated.

public sealed partial class TgState
{
    // tg: code/modules/antagonists/abductor/abductor.dm:200  var/static/team_count = 1
    internal float datum_team_abductor_team__team_count = 1;
    // tg: code/modules/antagonists/abductor/abductor.dm:121  var/static/list/ayy_operations (in add_surgery)
    internal DmList datum_antagonist_abductor_scientist__add_surgery__ayy_operations;
}

// tg: code/modules/antagonists/abductor/abductor.dm:1
public partial class datum_antagonist_abductor : datum_antagonist
{
    public datum_team_abductor_team team; // tg: code/modules/antagonists/abductor/abductor.dm:11

    // tg: code/modules/antagonists/abductor/abductor.dm:2
    public datum_antagonist_abductor()
    {
        name = Dm.text("\\improper Abductor");
        roundend_category = "abductors";
        antagpanel_category = "Abductors";
        pref_flag = "Abductor";
        antag_hud_name = "abductor";
        show_in_antagpanel = 0;
        show_to_ghosts = 1;
        suicide_cry = "FOR THE MOTHERSHIP!!";
        stinger_sound = Dm.resource("sound/music/antag/ayylien.ogg");

    }

    // tg: code/modules/antagonists/abductor/abductor.dm:20
    public override async DmTask<object> get_preview_icon()
    {
        var scientist = await Dm.new_async<mob_living_carbon_human_dummy_consistent>();
        var agent = await Dm.new_async<mob_living_carbon_human_dummy_consistent>();

        scientist.set_species(typeof(datum_species_abductor));
        agent.set_species(typeof(datum_species_abductor));

        var scientist_icon = await render_preview_outfit(typeof(datum_outfit_abductor_scientist), scientist) as icon;
        scientist_icon.Shift(WEST, 8);

        var agent_icon = await render_preview_outfit(typeof(datum_outfit_abductor_agent), agent) as icon;
        agent_icon.Shift(EAST, 8);

        var final_icon = scientist_icon;
        final_icon.Blend(agent_icon, ICON_OVERLAY);

        qdel(scientist);
        qdel(agent);

        return finish_preview_icon(final_icon);
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:67
    public override async DmTask create_team(datum_team new_team = null)
    {
        if (new_team == null)
            return;
        if (new_team is not datum_team_abductor_team)
            _stack_trace(Dm.text("Wrong team type passed to [] initialization.", type), "code/modules/antagonists/abductor/abductor.dm", 70);
        team = new_team as datum_team_abductor_team;
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:73
    public override object get_team()
    {
        return team;
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:76
    public override async DmTask on_gain()
    {
        owner.set_assigned_role(SSjob.get_job_type(role_job) as datum_job);
        Dm.append(ref objectives, team.objectives);
        await finalize_abductor();
        // We don't want abductors to be converted by other antagonists
        owner.add_traits(Dm.list(TRAIT_ABDUCTOR_TRAINING, TRAIT_ABDUCTOR_HUD, TRAIT_UNCONVERTABLE), ABDUCTOR_ANTAGONIST);
        await base.on_gain();
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:83
    public override async DmTask on_removal()
    {
        owner.remove_traits(Dm.list(TRAIT_ABDUCTOR_TRAINING, TRAIT_ABDUCTOR_HUD, TRAIT_UNCONVERTABLE), ABDUCTOR_ANTAGONIST);
        await base.on_removal();
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:87
    public override async DmTask greet()
    {
        await base.greet();
        to_chat(owner.current, span_notice(I18n.T(Tx.with_the_help_of_your_teammate_kidnap)));
        to_chat(owner.current, span_notice(Dm.text("[]", greet_text)));
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:93
    public virtual async DmTask finalize_abductor()
    {
        //Equip
        var new_abductor = owner.current as mob_living_carbon_human;
        new_abductor.set_species(typeof(datum_species_abductor));
        var abductor_tongue = new_abductor.get_organ_slot(ORGAN_SLOT_TONGUE) as obj_item_organ_tongue_abductor;
        abductor_tongue.mothership = Dm.text("[]", team.name);

        new_abductor.real_name = Dm.text("[] []", team.name, sub_role);
        await new_abductor.equipOutfit(outfit);

        // If we have a team skincolor, apply it here. Applied by admins or 2% chance of natural occurance
        if (team.team_skincolor != null)
        {
            foreach (obj_item_bodypart part in Dm.each<obj_item_bodypart>(new_abductor.get_bodyparts()))
            {
                part.should_draw_greyscale = TRUE;
                part.add_color_override(team.team_skincolor, LIMB_COLOR_AYYLMAO);
            }

            await new_abductor.update_body_parts(update_limb_data: TRUE);
        }

        // We require that the template be loaded here, so call it in a blocking manner, if its already done loading, this won't block
        await SSmapping.lazy_load_template(LAZY_TEMPLATE_KEY_ABDUCTOR_SHIPS);
        //Teleport to ship
        foreach (obj_effect_landmark_abductor LM in Dm.each<obj_effect_landmark_abductor>(GLOB.landmarks_list))
        {
            if (istype(LM, landmark_type) && Dm.eq(LM.team_number, team.team_number))
            {
                await new_abductor.forceMove(LM.loc);
                break;
            }
        }
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:160
    public override async DmTask admin_add(datum_mind new_owner = null, mob admin = null)
    {
        DmList current_teams = Dm.list();
        foreach (datum_team_abductor_team T in Dm.each<datum_team_abductor_team>(GLOB.antagonist_teams))
            current_teams[T.name] = T;
        object choice = await tgui_input_list(admin, I18n.T(Tx.add_to_which_team), I18n.T(Tx.abductor_teams), Dm.list(current_teams, "new team"));
        if (Dm.eq(choice, "new team"))
        {
            team = await Dm.new_async<datum_team_abductor_team>();
            if (Dm.eq(await tgui_alert(admin, I18n.T(Tx.use_a_custom_skin_color), I18n.T(Tx.alien_spraypainter), Dm.list("Yes", "No")), "Yes"))
            {
                // Keep in mind the darker colors don't look all that great, but it's easier to just reference an existing color list than make a new one
                object colorchoice = await tgui_input_list(admin, I18n.T(Tx.select_which_color), I18n.T(Tx.alien_spraypainter), Dm.list(GLOB.color_list_ethereal, "Custom Color"));
                if (Dm.eq(colorchoice, "Custom Color"))
                    colorchoice = await tgui_color_picker(admin, I18n.T(Tx.pick_new_color), I18n.T(Tx.alien_spraypainter), COLOR_WHITE);
                else
                    colorchoice = GLOB.color_list_ethereal[colorchoice];
                team.team_skincolor = colorchoice;
            }
        }
        else if (Dm.@in(choice, current_teams))
            team = current_teams[choice] as datum_team_abductor_team;
        else
            return;
        await new_owner.add_antag_datum(this);
        log_admin(Dm.text("[] made [] [] on []!", key_name(usr), key_name(new_owner), name, choice));
        message_admins(Dm.text("[] made [] [] on [] !", key_name_admin(usr), key_name_admin(new_owner), name, choice));
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:187
    public override object get_admin_commands()
    {
        DmList dot = base.get_admin_commands() as DmList;
        dot["Equip"] = Dm.@new<datum_callback>(this, nameof(admin_equip));
        return dot;
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:191
    public virtual async DmTask admin_equip(mob admin = null)
    {
        if (!ishuman(owner.current))
        {
            to_chat(admin, span_warning(I18n.T(Tx.this_only_works_on_humans)));
            return;
        }
        var new_abductor = owner.current as mob_living_carbon_human;
        object gear = await tgui_alert(admin, I18n.T(Tx.agent_or_scientist_gear), I18n.T(Tx.gear), Dm.list("Agent", "Scientist"));
        if (Dm.truthy(gear))
        {
            if (Dm.eq(gear, "Agent"))
                await new_abductor.equipOutfit(typeof(datum_outfit_abductor_agent));
            else
                await new_abductor.equipOutfit(typeof(datum_outfit_abductor_scientist));
        }
    }
}

// tg: code/modules/antagonists/abductor/abductor.dm:49
public partial class datum_antagonist_abductor_scientist : datum_antagonist_abductor
{
    // tg: code/modules/antagonists/abductor/abductor.dm:108
    public override async DmTask on_gain()
    {
        owner.add_traits(Dm.list(TRAIT_ABDUCTOR_SCIENTIST_TRAINING), ABDUCTOR_ANTAGONIST);
        await base.on_gain();
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:112
    public override async DmTask on_removal()
    {
        owner.remove_traits(Dm.list(TRAIT_ABDUCTOR_SCIENTIST_TRAINING), ABDUCTOR_ANTAGONIST);
        await base.on_removal();
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:116
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        var glorp = mob_override ?? owner.current as mob_living;
        RegisterSignal(glorp, COMSIG_LIVING_OPERATING_ON, nameof(add_surgery));
        return null;
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:120
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        var glorp = mob_override ?? owner.current as mob_living;
        UnregisterSignal(glorp, COMSIG_LIVING_OPERATING_ON);
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:124
    [SignalHandler]
    public virtual void add_surgery(datum source = null, atom_movable operating_on = null, DmList possible_operations = null)
    {
        DmList ayy_operations = TgState.Current.datum_antagonist_abductor_scientist__add_surgery__ayy_operations;
        if (Dm.length(ayy_operations) == 0)
        {
            ayy_operations = Dm.list();
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_basic_tend_wounds_combo_upgraded_master));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_basic_viral_bonding));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_add_plastic)); // unlocks advanced plastic surgery
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_bionecrosis));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_clamp_bleeders_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_close_skin_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_incise_organs_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_incise_skin_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_organ_manipulation_external_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_organ_manipulation_internal_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_retract_skin_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_limb_unclamp_bleeders_abductor));
            Dm.append(ref ayy_operations, typeof(datum_surgery_operation_organ_fix_wings)); // i guess
            Dm.append(ref ayy_operations, typesof(typeof(datum_surgery_operation_limb_bioware)));
            Dm.append(ref ayy_operations, typesof(typeof(datum_surgery_operation_organ_brainwash)));
            Dm.append(ref ayy_operations, typesof(typeof(datum_surgery_operation_organ_lobotomy)));
            Dm.append(ref ayy_operations, typesof(typeof(datum_surgery_operation_organ_pacify)));
            TgState.Current.datum_antagonist_abductor_scientist__add_surgery__ayy_operations = ayy_operations;
        }

        foreach (Type operation in Dm.each_cast<Type>(ayy_operations))
        {
            if (!Dm.@in(operation, possible_operations))
                Dm.append(ref possible_operations, operation);
        }
    }
}

// tg: code/modules/antagonists/abductor/abductor.dm:198
public partial class datum_team_abductor_team : datum_team
{
    // tg: code/modules/antagonists/abductor/abductor.dm:206
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        team_number = TgState.Current.datum_team_abductor_team__team_count++;
        name = Dm.text("Mothership []", pick(GLOB.greek_letters)); //TODO Ensure unique and actual alieny names
        await add_objective(await Dm.new_async<datum_objective_experiment>());
        // Some aliens can be green as a treat
        if (prob(Dm.truthy(check_holidays(APRIL_FOOLS)) ? 50 : 2) && team_skincolor == null)
            team_skincolor = COLOR_EMERALD;
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:216
    public override object roundend_report()
    {
        DmList result = Dm.list();

        bool won = true;
        foreach (datum_objective O in Dm.each<datum_objective>(objectives))
        {
            if (!Dm.truthy(O.check_completion()))
                won = false;
        }
        if (won)
            Dm.append(ref result, Dm.text("<span class='greentext big'>[] team fulfilled its mission!</span>", name));
        else
            Dm.append(ref result, Dm.text("<span class='redtext big'>[] team failed its mission.</span>", name));

        Dm.append(ref result, span_header(Dm.text("The abductors of [] were:", name)));
        foreach (datum_mind abductor_mind in Dm.each<datum_mind>(members))
            Dm.append(ref result, printplayer(abductor_mind));
        Dm.append(ref result, printobjectives(objectives));

        return Dm.text("<div class='panel redborder'>[]</div>", Dm.jointext(result, "<br>"));
    }
}

// tg: code/modules/antagonists/abductor/abductor.dm:245
public partial class datum_objective_experiment : datum_objective
{
    // tg: code/modules/antagonists/abductor/abductor.dm:248
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        explanation_text = Dm.text("Experiment on [] humans.", target_amount);
    }

    // tg: code/modules/antagonists/abductor/abductor.dm:251
    public override object check_completion()
    {
        foreach (obj_machinery_abductor_experiment E in Dm.each<obj_machinery_abductor_experiment>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_experiment))))
        {
            if (team is not datum_team_abductor_team)
                return FALSE;
            var T = team as datum_team_abductor_team;
            if (Dm.eq(E.team_number, T.team_number))
                return Dm.num(E.points >= target_amount);
        }
        return FALSE;
    }
}
