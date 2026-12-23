// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/puzzgrid.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_puzzgrid;

namespace Anomaly.Core.Tg;

/// Attaches a puzzgrid to the atom.
/// You are expected to pass in the puzzgrid, likely from create_random_puzzgrid().
/// This is so you can handle when a puzzgrid can't be generated, either because the
/// config does not exist, or because the config is not set up properly.
// tg: code/datums/components/puzzgrid.dm:8
public partial class datum_component_puzzgrid : datum_component
{
    private const int PUZZGRID_GROUP_COUNT = 4; // tg: code/datums/components/puzzgrid.dm:2

    // tg: code/datums/components/puzzgrid.dm:34
    [DmParams("puzzgrid", "timer", "on_victory_callback", "on_fail_callback")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        datum_puzzgrid puzzgrid = Dm.arg(__extra, 0) as datum_puzzgrid;
        object timer = Dm.arg(__extra, 1);
        await base.Initialize(__extra);
        if (!isatom(parent))
            return COMPONENT_INCOMPATIBLE;

        if (puzzgrid == null)
        {
            stack_trace(Dm.text("Invalid puzzgrid passed: []", puzzgrid), "code/datums/components/puzzgrid.dm", 44);
            return COMPONENT_INCOMPATIBLE;
        }

        this.puzzgrid = puzzgrid;
        on_victory_callback = Dm.arg(__extra, 2) as datum_callback;
        on_fail_callback = Dm.arg(__extra, 3) as datum_callback;

        all_answers = puzzgrid.answers.Copy();

        if (timer != null)
        {
            _addtimer(Dm.@new<datum_callback>(this, nameof(out_of_time)), Dm.num(timer), file: "code/datums/components/puzzgrid.dm", line: 57);
            time_to_finish = world.time + Dm.num(timer);
        }
        return null;
    }

    // tg: code/datums/components/puzzgrid.dm:60
    public override object Destroy(float? force = null)
    {
        puzzgrid = null;
        on_victory_callback = null;
        on_fail_callback = null;
        return base.Destroy(force);
    }

    // tg: code/datums/components/puzzgrid.dm:66
    public override async DmTask RegisterWithParent()
    {
        RegisterSignal(parent, COMSIG_ATOM_ATTACK_HAND, nameof(on_attack_hand));
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/puzzgrid.dm:69
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, COMSIG_ATOM_ATTACK_HAND);
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/puzzgrid.dm:72
    [SignalHandler]
    public virtual void on_attack_hand(atom source = null, mob user = null)
    {
        Waiting.Detach(ui_interact(user)); // INVOKE_ASYNC(src, PROC_REF(ui_interact), user)
    }

    // tg: code/datums/components/puzzgrid.dm:77
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        await base.ui_interact(user, ui);
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "Puzzgrid");
            await ui.open();
        }
        return null;
    }

    // tg: code/datums/components/puzzgrid.dm:84
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        switch (action)
        {
            case "select":
                return await try_select(@params["answer"]);
            case "unselect":
                return try_unselect(@params["answer"]);
        }
        return TRUE;
    }

    // tg: code/datums/components/puzzgrid.dm:98
    public virtual async DmTask<object> try_select(object answer = null)
    {
        if (!Dm.@in(answer, all_answers))
            return FALSE;

        if (!(wrong_group_select_cooldown <= world.time)) // COOLDOWN_FINISHED(src, wrong_group_select_cooldown)
            return TRUE;

        if (!Dm.@in(answer, selected_answers)) // selected_answers |= answer
            selected_answers.Add(answer);

        if (selected_answers.Count < PUZZGRID_GROUP_COUNT)
            return TRUE;

        DmList current_selected_answers = selected_answers;
        selected_answers = Dm.list();

        foreach (datum_puzzgrid_group puzzgrid_group in Dm.each<datum_puzzgrid_group>(Dm.sub(puzzgrid.groups, solved_groups)))
        {
            bool all_right = true;
            foreach (object selected_answer in Dm.each(current_selected_answers))
            {
                if (!Dm.@in(selected_answer, puzzgrid_group.answers))
                {
                    all_right = false; // continue search_group
                    break;
                }
            }
            if (!all_right)
                continue;

            // This group has the right answers
            solved_groups.Add(puzzgrid_group);

            if (solved_groups.Count == puzzgrid.groups.Count - 1)
                await on_victory();
            else
                await update_static_data_for_all_viewers();

            return TRUE;
        }

        wrong_group_select_cooldown = world.time + 0.2f * SECONDS; // COOLDOWN_START

        if (solved_groups.Count == puzzgrid.groups.Count - 2)
        {
            lives -= 1;

            if (lives == 0)
                await out_of_lives();
        }

        return TRUE;
    }

    // tg: code/datums/components/puzzgrid.dm:142
    public virtual object try_unselect(object answer = null)
    {
        selected_answers.Remove(answer);
        return TRUE;
    }

    // tg: code/datums/components/puzzgrid.dm:146
    public virtual async DmTask on_victory()
    {
        report_answers();
        on_victory_callback?.InvokeAsync();
        qdel(this);
        await DmTask.CompletedTask;
    }

    // tg: code/datums/components/puzzgrid.dm:151
    public virtual async DmTask out_of_lives()
    {
        if (parent is atom_movable movable_parent)
            await movable_parent.say(I18n.T(Tx.ran_out_of_lives), forced: "puzzgrid component");

        fail();
    }

    // tg: code/datums/components/puzzgrid.dm:158
    public virtual async DmTask out_of_time()
    {
        if (parent is atom_movable movable_parent)
            await movable_parent.say(I18n.T(Tx.ran_out_of_time), forced: "puzzgrid component");

        fail();
    }

    // tg: code/datums/components/puzzgrid.dm:165
    public virtual void fail()
    {
        report_answers();
        on_fail_callback?.InvokeAsync();
        qdel(this);
    }

    // tg: code/datums/components/puzzgrid.dm:171
    public virtual void report_answers()
    {
        DmList answers = Dm.list();
        foreach (datum_puzzgrid_group puzzgrid_group in Dm.each<datum_puzzgrid_group>(puzzgrid.groups))
        {
            DmList answers_encoded = Dm.list();
            foreach (object answer in Dm.each(puzzgrid_group.answers))
                answers_encoded.Add(html_encode(answer));

            answers.Add(Dm.add(span_boldnotice(Dm.text("<p>[]</p>", Dm.jointext(answers_encoded, ", "))), span_notice(Dm.text("<p>[]</p>", html_encode(puzzgrid_group.description)))));
        }

        string message = Dm.str(Dm.jointext(answers, "<p>-----</p>"));

        foreach (mob mob in Dm.each<mob>(get_hearers_in_view(DEFAULT_MESSAGE_RANGE, parent as atom, RECURSIVE_CONTENTS_CLIENT_MOBS)))
            to_chat(mob, message);
    }

    // tg: code/datums/components/puzzgrid.dm:187
    public override async DmTask<object> ui_data(mob user = null)
    {
        await DmTask.CompletedTask;
        return Dm.list(
            Dm.kv("selected_answers", selected_answers),
            Dm.kv("time_left", time_to_finish != null && Dm.truthy(time_to_finish) ? max(0, (Dm.num(time_to_finish) - world.time) / (1 * SECONDS)) : time_to_finish),
            Dm.kv("wrong_group_select_cooldown", wrong_group_select_cooldown <= world.time ? FALSE : TRUE),
            Dm.kv("lives", lives));
    }

    // tg: code/datums/components/puzzgrid.dm:196
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        await DmTask.CompletedTask;
        DmList data = Dm.list();

        data["answers"] = puzzgrid.answers;

        DmList serialized_solved_groups = Dm.list();
        foreach (datum_puzzgrid_group solved_group in Dm.each<datum_puzzgrid_group>(solved_groups))
            serialized_solved_groups.Add(Dm.list(Dm.kv("answers", solved_group.answers)));

        atom atom_parent = (atom)parent;

        data["host"] = atom_parent.name;
        data["solved_groups"] = serialized_solved_groups;

        return data;
    }
}

/// Returns a random puzzgrid from config.
/// If config is empty, or no valid puzzgrids can be found in time, will return null.
public static partial class GlobalProcs
{
    private const int PUZZGRID_MAX_ATTEMPTS = 10; // tg: code/datums/components/puzzgrid.dm:3

    // tg: code/datums/components/puzzgrid.dm:215
    public static datum_puzzgrid create_random_puzzgrid()
    {
        // rustg_file_get_line_count and rustg_file_seek_line read the config file's lines; world.file2list gives the same lines
        DmList lines = world.file2list(Dm.text("[]/puzzgrids.txt", config.directory)) as DmList;
        float total_lines = lines?.Count ?? 0;

        if (total_lines == 0)
            return null;

        for (int _ = 1; _ <= PUZZGRID_MAX_ATTEMPTS; _++)
        {
            float line_number = rand(0, total_lines - 1);
            string line = Dm.str(lines[line_number + 1]);
            if (line.Length == 0)
                continue;

            object line_json_decoded = safe_json_decode(line);
            if (line_json_decoded == null)
            {
                log_config(Dm.text("Line [] in puzzgrids.txt is not a JSON: []", line_number + 1, line));
                continue;
            }

            datum_puzzgrid puzzgrid = Dm.@new<datum_puzzgrid>();
            object populate_result = puzzgrid.populate(line_json_decoded as DmList);

            if (Dm.eq(populate_result, TRUE))
                return puzzgrid;
            log_config(Dm.text("Line [] in puzzgrids.txt is not formatted correctly: []", line_number + 1, populate_result));
        }

        stack_trace(Dm.text("No valid puzzgrid config could be found in [] attempts, please check config_error. If it is empty, then seek line is failing.", PUZZGRID_MAX_ATTEMPTS), "code/datums/components/puzzgrid.dm", 239);
        return null;
    }
}

/// Represents an individual puzzgrid
// tg: code/datums/components/puzzgrid.dm:242
public partial class datum_puzzgrid : datum
{
    /// Will populate a puzzgrid with the information from the JSON.
    /// Will return TRUE if the populate succeeded, or a string denoting the error otherwise.
    // tg: code/datums/components/puzzgrid.dm:248
    public virtual object populate(DmList from_json = null)
    {
        if (from_json == null)
            return "Puzzgrid was not a list";

        DmList answers = Dm.list();
        DmList groups = Dm.list();

        foreach (object group_json in Dm.each(from_json))
        {
            if (group_json is not DmList group_list)
                return Dm.text("Group was not a list (received [])", json_encode(group_json));

            if (!Dm.@in("cells", group_list))
                return Dm.text("Group did not have a 'cells' field (received [])", json_encode(group_json));

            if (!Dm.@in("description", group_list))
                return Dm.text("Group did not have a 'description' field (received [])", json_encode(group_json));

            datum_puzzgrid_group group = Dm.@new<datum_puzzgrid_group>();
            group.answers = group_list["cells"] as DmList;
            group.description = group_list["description"];

            answers = Dm.add(answers, group.answers) as DmList;

            groups.Add(group);
        }

        this.answers = shuffle(answers) as DmList ?? answers;
        this.groups = groups;

        return TRUE;
    }
}
