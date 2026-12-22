// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_ninja/space_ninja.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the space ninja's antagonist datum (its info window is AntagInfoNinja), its objectives and its outfit's equip proc.
// The objectives' completion flags are set by the gloves' drain procs, which come with the machines they drain. The var blocks are
// generated.

// tg: code/modules/antagonists/space_ninja/space_ninja.dm:1
public partial class datum_antagonist_ninja : datum_antagonist
{
    /**
     * Proc that equips the space ninja outfit on a given individual.  By default this is the owner of the antagonist datum.
     * Arguments:
     * * ninja - The human to receive the gear
     */
    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:27
    public virtual async DmTask<object> equip_space_ninja(mob_living_carbon_human ninja = null)
    {
        ninja ??= owner.current as mob_living_carbon_human;
        return await ninja.equip_species_outfit(typeof(datum_outfit_ninja));
    }

    /// Adds the ninja starting memories to the owner of the antagonist datum.
    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:35
    public virtual void addMemories()
    {
        antag_memory = Dm.text("[][]", antag_memory, I18n.T("I am an elite mercenary of the mighty Spider Clan. A <font color='red'><B>SPACE NINJA</B></font>!<br>"));
        antag_memory = Dm.text("[][]", antag_memory, I18n.T("Surprise is my weapon. Shadows are my armor. Without them, I am nothing.<br>"));
    }

    /// Adds all the ninja's objectives to the antag datum.  Called when the datum is gained.
    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:73
    public virtual void addObjectives()
    {
        //Cyborg Hijack: Flag set to complete in the DrainAct in ninjaDrainAct.dm
        var hijack = Dm.@new<datum_objective_cyborg_hijack>();
        Dm.append(ref objectives, hijack);

        // Break into science and mess up their research. Only add this objective if the similar steal objective is possible.
        var sabotage_research = Dm.@new<datum_objective_research_secrets>();
        Dm.append(ref objectives, sabotage_research);

        //Door jacks, flag will be set to complete on when the last door is hijacked
        var doorobjective = Dm.@new<datum_objective_door_jack>();
        doorobjective.doors_required = rand(15, 40);
        doorobjective.explanation_text = I18n.T("Use your gloves to doorjack [] airlocks on the station.", doorobjective.doors_required);
        Dm.append(ref objectives, doorobjective);

        //Explosive plant, the bomb will register its completion on priming
        var bombobjective = Dm.@new<datum_objective_plant_explosive>();
        for (float sanity = 1; sanity <= 100; sanity++) // 100 checks at most.
        {
            var selected_area = pick(GLOB.areas) as area;
            if (!Dm.truthy(is_station_level(selected_area.z)) || !Dm.truthy(Dm.bitand(selected_area.area_flags, VALID_TERRITORY)))
                continue;
            bombobjective.detonation_location = selected_area;
            break;
        }
        if (bombobjective.detonation_location != null)
        {
            bombobjective.explanation_text = I18n.T("Detonate your starter bomb in [].  Note that the bomb will not work anywhere else!", bombobjective.detonation_location);
            Dm.append(ref objectives, bombobjective);
        }

        //Security Scramble, set to complete upon using your gloves on a security console
        var securityobjective = Dm.@new<datum_objective_security_scramble>();
        Dm.append(ref objectives, securityobjective);

        //Message of Terror, set to complete upon using your gloves a communication console
        var communicationobjective = Dm.@new<datum_objective_terror_message>();
        Dm.append(ref objectives, communicationobjective);

        //Survival until end
        var survival = Dm.@new<datum_objective_survive>();
        survival.owner = owner;
        Dm.append(ref objectives, survival);
    }

    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:117
    public override async DmTask greet()
    {
        await base.greet();
        Dm.output_to(owner.current, Dm.sound("sound/music/antag/ninja_greeting.ogg")); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
        to_chat(owner.current, span_danger(I18n.T("I am an elite mercenary of the mighty Spider Clan!")));
        to_chat(owner.current, span_warning(I18n.T("Surprise is my weapon. Shadows are my armor. Without them, I am nothing.")));
        to_chat(owner.current, span_notice(I18n.T("The station is located to your []. A thrown ninja star will be a great way to get there.",
            dir2text(get_dir(owner.current, locate(world.maxx / 2, world.maxy / 2, owner.current.z))))));
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:125
    public override async DmTask on_gain()
    {
        if (Dm.truthy(give_objectives))
            addObjectives();
        addMemories();
        await equip_space_ninja(owner.current as mob_living_carbon_human);
        await (owner.current as mob_living).add_quirk(typeof(datum_quirk_freerunning), announce: FALSE);
        await (owner.current as mob_living).add_quirk(typeof(datum_quirk_light_step), announce: FALSE);
        owner.current.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_space_ninja)) as datum_job);
        await base.on_gain();
    }

    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:134
    public override async DmTask admin_add(datum_mind new_owner = null, mob admin = null)
    {
        new_owner.set_assigned_role(SSjob.get_job_type(typeof(datum_job_space_ninja)) as datum_job);
        await new_owner.add_antag_datum(this);
        message_admins(Dm.text("[] has ninja'ed [].", key_name_admin(admin), key_name_admin(new_owner)));
        log_admin(Dm.text("[] has ninja'ed [].", key_name(admin), key_name(new_owner)));
    }

    // tg: code/modules/antagonists/space_ninja/space_ninja.dm:141
    public override async DmTask<object> on_respawn(mob new_character = null)
    {
        await equip_space_ninja();
        var spawnpoint = find_space_spawn() as turf;
        if (spawnpoint != null)
            await new_character.forceMove(spawnpoint);
        return TRUE;
    }
}
