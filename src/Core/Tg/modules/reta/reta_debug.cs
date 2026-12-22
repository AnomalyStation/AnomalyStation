// Translated from tgstation (snapshot 1d99bd7f): code/modules/reta/reta_debug.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Admin command to manually trigger RETA access grant for admins
// tg: code/modules/reta/reta_debug.dm:6  ADMIN_VERB(reta_manual_trigger, R_ADMIN, "RETA Door Access", "Manually trigger RETA access for testing", ADMIN_CATEGORY_EVENTS)
public partial class datum_admin_verb_reta_manual_trigger : datum_admin_verb
{
    private const string Done = "DONE - Finish selection";

    private static DmList Departments() => Dm.list("Security", "Engineering", "Medical", "Science", "Service", "Command", "Cargo", "Mining");

    // tg's two switches over a department's name; Cargo and Mining share the supply channel
    private static string Channel(object dept) => Dm.str(dept) switch
    {
        "Security" => RADIO_CHANNEL_SECURITY,
        "Engineering" => RADIO_CHANNEL_ENGINEERING,
        "Medical" => RADIO_CHANNEL_MEDICAL,
        "Science" => RADIO_CHANNEL_SCIENCE,
        "Service" => RADIO_CHANNEL_SERVICE,
        "Command" => RADIO_CHANNEL_COMMAND,
        _ => RADIO_CHANNEL_SUPPLY,
    };

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object calling_dept = await tgui_input_list(user, "RETA - Which department is CALLING for help?", "Calling Department", Departments());
        if (!Dm.truthy(calling_dept))
            return;

        DmList remaining_depts = Departments();
        remaining_depts.Remove(calling_dept);
        DmList selected_depts = Dm.list();
        while (remaining_depts.len > 0)
        {
            DmList choices = remaining_depts.Copy();
            choices.Add(Done);
            object choice = await tgui_input_list(user, Dm.text("RETA - Select departments to RESPOND to []\nCurrently selected: []\n\nSelect another department or DONE:", calling_dept, english_list(selected_depts)), "Responding Departments", choices);
            if (!Dm.truthy(choice) || Dm.eq(choice, Done))
                break;
            selected_depts.Add(choice);
            remaining_depts.Remove(choice);
        }

        if (selected_depts.len == 0)
        {
            message_admins("No departments selected for RETA response.");
            return;
        }

        object duration = await tgui_input_number(user, "Duration in minutes:", "RETA Duration", 5, 60, 1);
        if (!Dm.truthy(duration))
            return;

        string what = Dm.text("is manually triggering RETA: [] called for help, [] will get access to [] areas for [] minutes.", calling_dept, english_list(selected_depts), calling_dept, duration);
        message_admins(Dm.text("[] []", key_name_admin(user), what));
        log_game(Dm.text("ADMIN: [] []", key_name(user), what));

        // Grant access to each responding department and collect results
        DmList granted_depts = Dm.list();
        int total_eligible_cards = 0;
        foreach (object responding_dept in Dm.each(selected_depts))
        {
            int dept_eligible_cards = 0;
            var job_trims = GLOB.reta_job_trims[responding_dept] as DmList;
            foreach (mob_living_carbon_human human_player in Dm.each_cast<mob_living_carbon_human>(GLOB.human_list))
            {
                if (human_player.client == null || human_player.stat == DEAD)
                    continue;
                var id_card = human_player.get_idcard(hand_first: FALSE) as obj_item_card_id;
                if (id_card?.trim != null && Dm.truthy(is_type_in_list(id_card.trim as datum, job_trims)))
                    dept_eligible_cards++;
            }
            total_eligible_cards += dept_eligible_cards;
            message_admins(Dm.text("[] department: [] eligible cards from living players", responding_dept, dept_eligible_cards));

            // Note: RETA grants access FROM calling_dept TO responding_dept personnel
            // So if Medical calls Security, Security personnel get Medical access
            if (Dm.truthy(reta_find_and_grant_access(responding_dept, calling_dept, Dm.num(duration) * MINUTES)))
                granted_depts.Add(responding_dept);
        }

        if (granted_depts.len == 0)
        {
            message_admins("RETA access grant failed for all departments.");
            return;
        }
        message_admins(Dm.text("RETA access granted successfully: [] personnel now have [] access. Total eligible cards: []", english_list(granted_depts), calling_dept, total_eligible_cards));

        // Send department announcement like the normal system
        const string caller_info = "(Called by CENTCOM)";
        foreach (object dept in Dm.each(granted_depts))
            await aas_config_announce(typeof(datum_aas_config_entry_rc_emergency), Dm.list(Dm.kv("LOCATION", calling_dept), Dm.kv("CALLER", caller_info)), null, Dm.list(Channel(dept)), dept);

        // Send confirmation to the calling department about who has been given access
        await aas_config_announce(typeof(datum_aas_config_entry_rc_reta_announcement), Dm.list(Dm.kv("GRANTEE", english_list(granted_depts)), Dm.kv("CALLER", caller_info)), null, Dm.list(Channel(calling_dept)));
    }
}
