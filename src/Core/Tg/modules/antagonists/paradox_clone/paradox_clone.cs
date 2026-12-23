// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/paradox_clone/paradox_clone.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_paradox_clone_paradox_clone;

namespace Anomaly.Core.Tg;

// The whole file: the paradox clone, a crewmember's double from another timeline who must kill the original and take their place, its
// objective and its preview outfit (the bluespace stream of its ghost poll has no procs). The var blocks are generated.

// tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:1
public partial class datum_antagonist_paradox_clone : datum_antagonist
{
    // tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:11
    public override async DmTask<object> get_preview_icon()
    {
        icon final_icon = await render_preview_outfit(preview_outfit) as icon;

        final_icon.Blend(await make_background_clone_icon(preview_outfit), ICON_UNDERLAY, -8, 0);
        final_icon.Scale(64, 64);

        return finish_preview_icon(final_icon);
    }

    // tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:19
    public virtual async DmTask<icon> make_background_clone_icon(object clone_fit = null)
    {
        mob_living_carbon_human_dummy_consistent clone = await Dm.new_async<mob_living_carbon_human_dummy_consistent>();

        icon clone_icon = await render_preview_outfit(clone_fit, clone) as icon;
        // change_opacity(0.5): the alpha channel halved
        clone_icon.MapColors(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0.5f, 0, 0, 0, 0);
        qdel(clone);

        return clone_icon;
    }

    // tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:28
    public virtual async DmTask setup_clone(datum_mind original_mind = null)
    {
        if (original_mind == null)
            throw Dm.CRASH("Tried to set up a paradox clone without an original mind!", "code/modules/antagonists/paradox_clone/paradox_clone.dm", 30);

        datum_objective_accept_no_substitutes kill = Dm.@new<datum_objective_accept_no_substitutes>();
        kill.owner = owner;
        kill.set_target_name(Dm.truthy(original_mind.name) ? original_mind.name : "Unknown");
        Dm.append(ref objectives, kill);

        datum_objective_paradox_clone_replace replace = Dm.@new<datum_objective_paradox_clone_replace>();
        replace.owner = owner;
        replace.name_and_job = I18n.T(Tx.the, original_mind.name, original_mind.assigned_role.title);
        replace.update_explanation_text();
        Dm.append(ref objectives, replace);

        owner.set_assigned_role(SSjob.get_job_type(typeof(datum_job_paradox_clone)) as datum_job);

        //clone doesnt show up on message lists
        obj_item_modular_computer_pda messenger = Dm.locate<obj_item_modular_computer_pda>(owner.current);
        datum_computer_file_program_messenger message_app = Dm.locate<datum_computer_file_program_messenger>(messenger?.stored_files);
        if (message_app != null)
            message_app.invisible = TRUE;

        //dont want anyone noticing there's two now
        mob_living_carbon_human clone_human = owner.current as mob_living_carbon_human;
        if (clone_human?.w_uniform is obj_item_clothing_under sensor_clothes)
            sensor_clothes.set_sensor_mode(SENSOR_OFF);

        // Perform a quick copy of existing memories.
        // This may result in some minutely imperfect memories, but it'll do
        original_mind.quick_copy_all_memories(owner);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:58
    public override object roundend_report_header()
    {
        return span_header(I18n.T(Tx.a_paradox_clone_appeared_on_the_station));
    }
}

// tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:61
public partial class datum_objective_paradox_clone_replace : datum_objective
{
    // tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:66
    public override void update_explanation_text()
    {
        explanation_text = I18n.Kept(Tx.take_s_place_avoid_collateral_damage_rem, Dm.truthy(name_and_job) ? name_and_job : I18n.T(Tx.someones));
    }

    // tg: code/modules/antagonists/paradox_clone/paradox_clone.dm:69
    public override object check_completion()
    {
        return Dm.num(Dm.truthy(completed) || Dm.truthy(considered_alive(owner)));
    }
}
