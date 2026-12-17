// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/permissionedit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Generic;
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The permissions panel: its four pages (permissions, ranks, logging, housekeeping), the admins' and ranks' edits, temporary or kept in the
// host's database (the admin, admin_ranks and admin_log tables, AdminSqlSeam; SQL is rules 13), and auto_deadmin. The page links all go to
// the holder (`_src_=holder`): tg's `src=[REF(src)]` names the same holder, as only its owner may click them. The panels.css and search.js
// assets and the page's search box are not sent: the client's browse window draws the page without them.
// DEVIATION(DV1371): the rights an admin may give, take or edit are the ones tg allows (can_edit_rights_flags) that the admin also holds,
// no change may give the editing admin a right the admin did not hold, the rights are asked again after every prompt, and every link's
// value is checked. tg's bitfield picker (an HTML checkbox page) is a list prompt that toggles one right at a time, and the logging page's
// search form is links that prompt for each field.

// tg: code/modules/admin/permissionedit.dm:1  ADMIN_VERB(edit_admin_permissions, R_PERMISSIONS, "Permissions Panel", "Edit admin permissions.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_edit_admin_permissions : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        await user.holder.edit_admin_permissions(PERMISSIONS_PAGE_PERMISSIONS);
        BLACKBOX_LOG_ADMIN_VERB("Permissions Panel");
    }
}

public partial class datum_admins : datum
{
    private const int PERMISSIONS_LOGS_PER_PAGE = 20;
    private const string RANK_DONE = ":) I'm Done";
    private const int MAX_RANK_NAME_LENGTH = 32; // tg's admin_ranks.rank column is varchar(32)

    /// List of all the actions you have ever been able to take in admin logs, keep in parity with the
    /// operation enum in the admin_log table
    // tg: code/modules/admin/permissionedit.dm:7  GLOBAL_LIST_INIT(permission_action_types, ...)
    public static readonly System.Collections.Immutable.ImmutableArray<string> permission_action_types = System.Collections.Immutable.ImmutableArray.Create(
        PERMISSIONS_ACTION_ADMIN_ADDED,
        PERMISSIONS_ACTION_ADMIN_REMOVED,
        PERMISSIONS_ACTION_ADMIN_RANK_CHANGED,
        PERMISSIONS_ACTION_RANK_ADDED,
        PERMISSIONS_ACTION_RANK_REMOVED,
        PERMISSIONS_ACTION_RANK_CHANGED,
        PERMISSIONS_ACTION_NONE);

    // ---- the checks of DV1371 ----

    // The editing admin still holds this datum as an active admin with the rights the edit needs (asked again after every prompt).
    private bool may_edit_permissions(bool use_db = false)
    {
        client c = usr?.client;
        return c != null && c.holder == this && owner == c && Dm.truthy(check_rights_for(c, R_PERMISSIONS)) && (!use_db || Dm.truthy(check_rights_for(c, R_DBRANKS)));
    }

    // The rights this admin may give, take or edit: tg's can_edit_rights_flags, of the ones the admin holds.
    private int editable_rights() => (int)Dm.num(can_edit_rights_flags()) & (int)Dm.num(rank_flags());

    // Whether the admin may edit all of a rank's rights.
    private bool may_edit_rank(datum_admin_rank rank) => ((int)rank.rights & editable_rights()) == (int)rank.rights;

    // Refuses (and reports) a change that would leave this admin with a right it does not hold now.
    private bool raises_own_rights(int flags_after)
    {
        if ((flags_after & ~(int)Dm.num(rank_flags())) == 0)
            return false;
        message_admins(Dm.text("[] attempted to raise their own admin rights through the permissions panel.", key_name_admin(usr)));
        log_admin(Dm.text("[] attempted to raise their own admin rights through the permissions panel.", key_name(usr)));
        to_chat(usr, span_adminprefix("You cannot give yourself rights you do not hold."), confidential: TRUE);
        return true;
    }

    // The holder of a ckey, active or deadmined, or null.
    private static datum_admins admin_holder_of(string admin_ckey)
        => GLOB.admin_datums[admin_ckey] as datum_admins ?? GLOB.deadmins[admin_ckey] as datum_admins;

    // A key from a link or a prompt: its ckey, or null when it is empty or longer than a key can be.
    private static string valid_ckey(object key)
    {
        string c = ckey(key);
        return c is { Length: > 0 and <= 32 } ? c : null;
    }

    // A new rank's name: trimmed, at most the database column's length, and without "+", which joins the ranks of an admin.
    private static string valid_rank_name(object name)
    {
        string text = Dm.str(trim(name))?.Trim();
        return text is { Length: > 0 and <= MAX_RANK_NAME_LENGTH } && !text.Contains('+', StringComparison.Ordinal) ? text : null;
    }

    private static bool rank_exists(string name) => Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks).Any(r => r.name == name);

    // tg's warn_execute: the user is told a query failed
    private static void sql_failed() => to_chat(usr, span_danger("A SQL error occurred during this operation, check the server logs."), confidential: TRUE);

    private void log_permission_change(IAdminSql sql, string operation, string target, string log)
    {
        if (!sql.LogAdminChange(Dm.str(GLOB.round_id), usr.ckey, usr.client?.address as string, operation, target, log))
            sql_failed();
    }

    /// input_bitfield (browser.dm:335) of the admin flags with its allowed_edit_field: a list prompt that toggles one right at a time until
    /// Save; the rights outside the allowed field keep their value whatever is chosen. Null when cancelled or the rights were lost meanwhile.
    private async DmTask<object> input_admin_flags(string title, int current_value, int allowed_edit_field)
    {
        DmList bitflags = get_valid_bitflags("admin_flags") as DmList;
        int value = current_value;
        while (true)
        {
            var choices = new List<(string Label, int Bit)>();
            foreach (object bit_name in Dm.each(bitflags))
            {
                int bit = (int)Dm.num(bitflags[bit_name]);
                if ((allowed_edit_field & bit) != 0)
                    choices.Add((((value & bit) != 0 ? "[x] " : "[ ] ") + Dm.str(bit_name), bit));
            }
            if (choices.Count == 0)
            {
                to_chat(usr, span_adminprefix("You are not allowed to change any rights."), confidential: TRUE);
                return null;
            }
            DmList items = Dm.list("Save");
            foreach ((string label, _) in choices)
                Dm.append(ref items, label);
            object picked = await tgui_input_list(usr, Dm.text("[]<br>Now: []", title, rights2text(value, " ")), "admin_flags", items);
            if (picked == null || !may_edit_permissions())
                return null;
            if (Dm.eq(picked, "Save"))
                return value;
            foreach ((string label, int bit) in choices)
            {
                if (Dm.eq(picked, label))
                    value ^= bit;
            }
            value = (current_value & ~allowed_edit_field) | (value & allowed_edit_field);
        }
    }

    // tg: code/modules/admin/permissionedit.dm:17
    public virtual async DmTask edit_admin_permissions(object action, object log_target = null, object log_actor = null, object log_operation = null, object log_page = null)
    {
        if (!Dm.truthy(check_rights(R_PERMISSIONS)))
            return;
        // tg: :20-21  the permissions assets (panels.css, search.js): not sent, the browse window draws the page without them
        var output = new List<string>();

        string new_line = " | ";
        if (Dm.eq(action, PERMISSIONS_PAGE_PERMISSIONS))
            new_line = "<br>";

        string Tab(string keys, int page, string label) => Dm.text("<a href='byond://?_src_=holder;[];[]'>[]</a>", HrefToken(), keys, Dm.eq(action, page) ? "<b>[" + label + "]</b>" : "[" + label + "]");
        output.Add(Tab("editrightsbrowser=1", PERMISSIONS_PAGE_PERMISSIONS, "Permissions"));
        output.Add(new_line + Tab("editrightsbrowserranks=1", PERMISSIONS_PAGE_RANKS, "Ranks"));
        output.Add(new_line + Tab("editrightsbrowserlogging=1;editrightslogpage=0", PERMISSIONS_PAGE_LOGGING, "Logging"));
        output.Add(new_line + Tab("editrightsbrowserhousekeep=1", PERMISSIONS_PAGE_HOUSEKEEPING, "Housekeeping"));

        if (!Dm.eq(action, PERMISSIONS_PAGE_PERMISSIONS))
            output.Add("<hr style='background:#000000; border:0; height:3px'>");

        if (Dm.eq(action, PERMISSIONS_PAGE_PERMISSIONS))
        {
            output.Add(Dm.text("""
                <head><meta http-equiv='Content-Type' content='text/html; charset=UTF-8'><title>Permissions Panel</title></head>
                <body><div id='main'><table id='searchable' cellspacing='0'>
                <tr class='title'>
                <th style='width:150px;'>CKEY <a class='small' href='byond://?_src_=holder;[];editrights=add'>[+]</a></th>
                <th style='width:125px;'>RANK</th>
                <th>PERMISSIONS</th>
                </tr>
                """, HrefToken()));
            var admin_ckeys = new List<object>();
            admin_ckeys.AddRange(Dm.each(GLOB.admin_datums));
            admin_ckeys.AddRange(Dm.each(GLOB.deadmins));
            foreach (object listed_ckey in admin_ckeys)
            {
                object admin_ckey = listed_ckey;
                var admin_datum = GLOB.admin_datums[admin_ckey] as datum_admins;
                if (admin_datum == null)
                {
                    admin_datum = GLOB.deadmins[admin_ckey] as datum_admins;
                    if (admin_datum == null)
                        continue;
                }
                if (admin_datum.owner != null)
                    admin_ckey = admin_datum.owner.key;

                string key_href = url_encode(admin_ckey);
                string Link(string task, string text) => Dm.text("<a class='small' href='byond://?_src_=holder;[];editrights=[];key=[]'>[]</a>", HrefToken(), task, key_href, text);
                string deadmin_link = Dm.truthy(admin_datum.deadmined) ? Link("activate", "[RA]") : Link("deactivate", "[DA]");

                string verify_link = "";
                if (Dm.truthy(admin_datum.blocked_by_2fa))
                    verify_link = Link("verify", "[2FA VERIFY]");

                output.Add(Dm.text("""
                    <tr>
                    <td style='text-align:center;'>[]<br> [] [] [] []</td>
                    <td><a href='byond://?_src_=holder;[];editrights=rank;key=[]'>[]</a></td>
                    <td>[]</td>
                    </tr>
                    """, html_encode(admin_ckey), deadmin_link, Link("remove", "[-]"), Link("sync", "[SYNC TGDB]"), verify_link,
                    HrefToken(), key_href, html_encode(admin_datum.rank_names()), Link("permissions", Dm.str(rights2text(admin_datum.rank_flags(), " ")))));
            }
            output.Add("</table></div></body>");
        }
        else if (Dm.eq(action, PERMISSIONS_PAGE_RANKS))
        {
            bool creation_meaningful = Dm.truthy(check_rights(R_PERMISSIONS)) && editable_rights() != NONE;
            output.Add("<head><meta http-equiv='Content-Type' content='text/html; charset=UTF-8'><title>Permissions Panel</title></head>");
            if (creation_meaningful)
                output.Add(Dm.text("<a href='byond://?_src_=holder;[];editrightsbrowserranks=1;editrightsaddrank=1'>[Create Rank]</a>", HrefToken()));
            output.Add("<hr style='background:#000000; border:0; height:3px'>");
            IAdminSql sql = admin_sql();
            // First we're gonna collect admins by rank, for sorting purposes
            List<AdminRow> query_extract_admins = sql?.Admins();
            if (query_extract_admins == null)
            {
                sql_failed();
                return;
            }
            var admins_by_rank = new Dictionary<string, HashSet<string>>();
            void Held(string rank_name, string key)
            {
                if (!admins_by_rank.TryGetValue(rank_name, out HashSet<string> keys))
                    admins_by_rank[rank_name] = keys = new HashSet<string>();
                keys.Add(key);
            }
            foreach (AdminRow row in query_extract_admins)
            {
                foreach (datum_admin_rank composed_rank in Dm.each_cast<datum_admin_rank>(ranks_from_rank_name(row.Rank)))
                    Held(composed_rank.name, row.Key);
            }
            foreach (object stored_key in Dm.each(GLOB.admin_datums))
            {
                var live_holder = GLOB.admin_datums[stored_key] as datum_admins;
                foreach (datum_admin_rank composed_rank in Dm.each_cast<datum_admin_rank>(live_holder?.ranks))
                    Held(composed_rank.name, Dm.str(stored_key));
            }

            // Then, pull the full list of DB ranks
            List<AdminRankRow> query_extract_ranks = sql.AdminRanks();
            if (query_extract_ranks == null)
            {
                sql_failed();
                return;
            }
            var all_ranks = new Dictionary<string, AdminRankRow>();
            foreach (AdminRankRow row in query_extract_ranks)
                all_ranks[row.Rank] = row;
            foreach (datum_admin_rank rank in Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks))
            {
                // This does technically potentially mask local edits? to db ranks if that is even possible (should not be), but I prefer to be honest about longterm values.
                if (all_ranks.ContainsKey(rank.name))
                    continue;
                all_ranks[rank.name] = new AdminRankRow(rank.name, (long)rank.include_rights, (long)rank.exclude_rights, (long)rank.can_edit_rights);
            }

            foreach (string rank_name in all_ranks.Keys.Order(StringComparer.OrdinalIgnoreCase))
            {
                DmList rank_datums = ranks_from_rank_name(rank_name);
                if (rank_datums.len == 0 || rank_datums[1] is not datum_admin_rank rank_datum)
                    continue;
                AdminRankRow rank_info = all_ranks[rank_name];
                int held_by = admins_by_rank.TryGetValue(rank_name, out HashSet<string> holders) ? holders.Count : 0;

                bool modify_might_be_allowed = false;
                bool delete_might_be_allowed = false;
                if ((Dm.eq(rank_datum.source, RANK_SOURCE_DB) && Dm.truthy(check_rights(R_DBRANKS, FALSE))) || Dm.eq(rank_datum.source, RANK_SOURCE_TEMPORARY))
                {
                    modify_might_be_allowed = true;
                    delete_might_be_allowed = true;
                }
                if (held_by != 0)
                    delete_might_be_allowed = false;
                if (!may_edit_rank(rank_datum))
                {
                    modify_might_be_allowed = false;
                    delete_might_be_allowed = false;
                }
                string rank_href = url_encode(rank_name);
                output.Add(Dm.text("""
                    <b>[]</b>[][]
                    <br>Source: []
                    <br>Held By: []
                    <br>Permissions: []
                    <br>Denied: []
                    <br>Allowed to edit: []
                    <hr style='background:#000000; border:0; height:1px'>
                    """, html_encode(rank_name),
                    modify_might_be_allowed ? Dm.text(" | <a href='byond://?_src_=holder;[];editrightsbrowserranks=1;editrightseditrank=[]'>[Edit]</a>", HrefToken(), rank_href) : "",
                    delete_might_be_allowed ? Dm.text(" | <a href='byond://?_src_=holder;[];editrightsbrowserranks=1;editrightsremoverank=[]'>[Delete]</a>", HrefToken(), rank_href) : "",
                    rank_datum.pretty_print_source(), held_by, rights2text((float)rank_info.Flags, " ", "+"), rights2text((float)rank_info.ExcludeFlags, " ", "-"),
                    rights2text((float)rank_info.CanEditFlags, " ", "*")));
            }
        }
        else if (Dm.eq(action, PERMISSIONS_PAGE_LOGGING))
        {
            output.Add("<head><meta http-equiv='Content-Type' content='text/html; charset=UTF-8'><title>Permissions Panel</title></head>");
            string target = Dm.str(log_target) ?? "";
            string actor = Dm.str(log_actor) ?? "";
            string operation = log_operation == null ? null : Dm.str(log_operation);
            if (operation == PERMISSIONS_ACTION_NONE || !permission_action_types.Contains(operation))
                operation = null;
            int selected_page = 0;
            if (Dm.truthy(log_page))
                selected_page = Math.Clamp((int)(text2num(log_page) ?? 0), 0, 1000000);

            // tg's search form (:216): its three fields as links that prompt for a value, and the search as it stands (DV1371)
            string search_keys = Dm.text("editrightslogtarget=[];editrightslogactor=[];editrightslogoperation=[]", url_encode(target), url_encode(actor), url_encode(operation ?? ""));
            string Field(string field, string label, string value) => Dm.text("<b>[]: </b><a href='byond://?_src_=holder;[];editrightslogfield=[];[]'>[]</a> ", label, HrefToken(), field, search_keys, value is { Length: > 0 } ? html_encode(value) : "[any]");
            output.Add(Field("target", "Ckey Modified", target) + Field("actor", "Acting Admin", actor) + Field("operation", "Action", operation));

            IAdminSql sql = admin_sql();
            var search = new AdminLogSearch(target, actor, operation);
            long? query_count_admin_logs = sql?.CountAdminLogs(search);
            if (query_count_admin_logs == null)
            {
                sql_failed();
                return;
            }
            long log_count = query_count_admin_logs.Value;

            if (log_count > PERMISSIONS_LOGS_PER_PAGE)
            {
                output.Add("<br><b>Page: </b>");
                int page_count = 0;
                while (log_count > 0)
                {
                    output.Add(Dm.text("|<a href='byond://?_src_=holder;[];editrightsbrowserlogging=1;[];editrightslogpage=[]'>[]</a>", HrefToken(), search_keys, page_count,
                        page_count == selected_page ? "<b>[" + page_count + "]</b>" : "[" + page_count + "]"));
                    log_count -= PERMISSIONS_LOGS_PER_PAGE;
                    page_count++;
                }
                output.Add("|");
            }
            List<AdminLogRow> query_search_admin_logs = sql.SearchAdminLogs(search, PERMISSIONS_LOGS_PER_PAGE * selected_page, PERMISSIONS_LOGS_PER_PAGE);
            if (query_search_admin_logs == null)
            {
                sql_failed();
                return;
            }
            bool action_found = false;
            foreach (AdminLogRow row in query_search_admin_logs)
            {
                if (!action_found)
                {
                    action_found = true;
                    output.Add("<hr style='background:#000000; border:0; height:3px'>");
                }
                output.Add(Dm.text("""
                    <p style='margin:0px'>
                    <b>[] | Round ID [] | Admin [] | Operation [] on []</b>
                    <br>[]
                    </p>
                    <hr style='background:#000000; border:0; height:3px'>
                    """, html_encode(row.Datetime), html_encode(row.RoundId), html_encode(row.AdminKey), html_encode(row.Operation), html_encode(row.Target), html_encode(row.Log)));
            }
        }
        else if (Dm.eq(action, PERMISSIONS_PAGE_HOUSEKEEPING))
        {
            output.Add("<head><meta http-equiv='Content-Type' content='text/html; charset=UTF-8'><title>Permissions Panel</title></head>");

            // We're gonna sanity check admin rank info, yea?
            // We're pulling from the db as a source of truth here, instead of trusting the local lists
            // First, pull all admin ranks which are used
            IAdminSql sql = admin_sql();
            List<AdminRow> query_extract_admins = sql?.Admins();
            if (query_extract_admins == null)
            {
                sql_failed();
                return;
            }
            var admins_by_rank = new Dictionary<string, List<string>>();
            foreach (AdminRow row in query_extract_admins)
            {
                // tg's ranks_from_rank_name drops the names no rank has, so a rank that does not exist at all is never listed here; the whole
                // name is the admin's rank, and each of its parts that is not in the database counts
                foreach (string part in row.Rank.Split('+'))
                {
                    if (!admins_by_rank.TryGetValue(part, out List<string> keys))
                        admins_by_rank[part] = keys = new List<string>();
                    keys.Add(row.Key);
                }
            }

            // Then, pull the full list of DB ranks to purity check against
            List<AdminRankRow> query_extract_ranks = sql.AdminRanks();
            if (query_extract_ranks == null)
            {
                sql_failed();
                return;
            }
            var all_db_ranks = query_extract_ranks.ToDictionary(r => r.Rank);

            output.Add("<h3>Admin ckeys with invalid ranks</h3>");
            List<string> invalid_admin_ranks = admins_by_rank.Keys.Where(r => !all_db_ranks.ContainsKey(r)).ToList();
            if (invalid_admin_ranks.Count > 0) // Add a nice leader to the output
                output.Add("<hr style='background:#000000; border:0; height:1px'>");
            else
                output.Add("No invalid ranks found.");

            foreach (string illegal_rank in invalid_admin_ranks)
            {
                foreach (string misapplied_admin in admins_by_rank[illegal_rank])
                {
                    string key_href = url_encode(misapplied_admin);
                    output.Add(Dm.text("""
                        [] has the non-existent rank [] |
                        <a href='byond://?_src_=holder;[];editrightsbrowserhousekeep=1;editrightschange=[]'>[Change Rank]</a> |
                        <a href='byond://?_src_=holder;[];editrightsbrowserhousekeep=1;editrightsremove=[]'>[Remove]</a>
                        <hr style='background:#000000; border:0; height:1px'>
                        """, html_encode(misapplied_admin), html_encode(illegal_rank), HrefToken(), key_href, HrefToken(), key_href));
                }
            }

            output.Add("<h3>Unused DB Ranks</h3>");
            List<string> unused_ranks = all_db_ranks.Keys.Where(r => !admins_by_rank.ContainsKey(r)).Order(StringComparer.OrdinalIgnoreCase).ToList();
            if (unused_ranks.Count > 0)
                output.Add("<hr style='background:#000000; border:0; height:1px'>");
            else
                output.Add("No unused ranks found.");

            foreach (string unused_rank in unused_ranks)
            {
                DmList rank_datums = ranks_from_rank_name(unused_rank);
                var rank_datum = rank_datums.len > 0 ? rank_datums[1] as datum_admin_rank : null;
                AdminRankRow rank_info = all_db_ranks[unused_rank];

                // tg's second test is inverted (it hides the link exactly when the admin may edit the rank); remove_rank checks it anyway
                bool delete_might_be_allowed = rank_datum != null && Dm.eq(rank_datum.source, RANK_SOURCE_DB) && Dm.truthy(check_rights(R_DBRANKS, FALSE)) && may_edit_rank(rank_datum);
                output.Add(Dm.text("""
                    Rank [] is not held by any admin[]
                    <br>Source: []
                    <br>Permissions: []
                    <br>Denied: []
                    <br>Allowed to edit: []
                    <hr style='background:#000000; border:0; height:1px'>
                    """, html_encode(unused_rank),
                    delete_might_be_allowed ? Dm.text(" | <a href='byond://?_src_=holder;[];editrightsbrowserhousekeep=1;editrightsremoverank=[]'>[Delete]</a>", HrefToken(), url_encode(unused_rank)) : "",
                    rank_datum?.pretty_print_source() ?? "Not loaded", rights2text((float)rank_info.Flags, " ", "+"), rights2text((float)rank_info.ExcludeFlags, " ", "-"),
                    rights2text((float)rank_info.CanEditFlags, " ", "*")));
            }
        }

        if (QDELETED(usr))
            return;
        ClientSeam.Browse(usr, Dm.text("<!DOCTYPE html><html>[]</html>", string.Concat(output)), "window=editrights;size=1000x650"); // usr << browse(...)
        await DmTask.CompletedTask;
    }

    // The logging page's search fields (tg's form, :216): the admin types or picks a field's value and the page searches again (DV1371).
    public virtual async DmTask edit_rights_log_field(DmList href_list)
    {
        if (!may_edit_permissions())
            return;
        string field = Dm.str(href_list["editrightslogfield"]);
        object target = href_list["editrightslogtarget"], actor = href_list["editrightslogactor"], operation = href_list["editrightslogoperation"];
        object entered;
        switch (field)
        {
            case "target":
            case "actor":
                entered = await tgui_input_text(usr, field == "target" ? "Ckey Modified" : "Acting Admin", "Permissions Panel", field == "target" ? target : actor, 32, encode: FALSE);
                break;
            case "operation":
                entered = await tgui_input_list(usr, "Action", "Permissions Panel", Dm.list(permission_action_types.Cast<object>().ToArray()));
                break;
            default:
                return;
        }
        if (entered == null || !may_edit_permissions())
            return;
        await edit_admin_permissions(PERMISSIONS_PAGE_LOGGING, field == "target" ? entered : target, field == "actor" ? entered : actor, field == "operation" ? entered : operation, 0);
    }

    // tg: code/modules/admin/permissionedit.dm:386
    public virtual async DmTask edit_rights_topic(DmList href_list)
    {
        if (!Dm.truthy(check_rights(R_PERMISSIONS)))
        {
            message_admins(Dm.text("[] attempted to edit admin permissions without sufficient rights.", key_name_admin(usr)));
            log_admin(Dm.text("[] attempted to edit admin permissions without sufficient rights.", key_name(usr)));
            return;
        }
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Admin Edit blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }
        // tg: :394-395  the common assets: not sent (see the top of the file)
        string task = Dm.str(href_list["editrights"]);
        if (task is not ("add" or "remove" or "rank" or "permissions" or "activate" or "deactivate" or "sync" or "verify"))
            return;
        // the add link names no key: a new admin's key is always typed, so a forged key cannot make a second holder for an admin
        object admin_key = task == "add" ? null : href_list["key"];
        string admin_ckey = task == "add" ? null : valid_ckey(admin_key);
        if (task != "add" && admin_ckey == null)
            return;

        datum_admins target_admin_datum = admin_ckey == null ? null : admin_holder_of(admin_ckey);
        if (target_admin_datum == null && task != "add")
            return;
        bool use_db = false;
        bool skip = false;
        bool legacy_only = false;
        if (task is "activate" or "deactivate" or "sync" or "verify" or "permissions")
            skip = true;
        if (!Dm.truthy(config.Get(typeof(datum_config_entry_flag_admin_legacy_system))) && Dm.truthy(config.Get(typeof(datum_config_entry_flag_protect_legacy_admins))) && task == "rank")
        {
            if (Dm.@in(admin_ckey, GLOB.protected_admins))
            {
                to_chat(usr, span_adminprefix("Editing the rank of this admin is blocked by server configuration."), confidential: TRUE);
                return;
            }
        }
        if (!Dm.truthy(config.Get(typeof(datum_config_entry_flag_admin_legacy_system))) && Dm.truthy(config.Get(typeof(datum_config_entry_flag_protect_legacy_ranks))) && task == "permissions")
        {
            if (Dm.each_cast<datum_admin_rank>(target_admin_datum.ranks).Any(r => Dm.@in(r, GLOB.protected_ranks)))
            {
                to_chat(usr, span_adminprefix("Editing the flags of this rank is blocked by server configuration."), confidential: TRUE);
                return;
            }
        }
        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_load_legacy_ranks_only))) && task is "add" or "rank" or "permissions")
        {
            to_chat(usr, span_adminprefix("Database rank loading is disabled, only temporary changes can be made to a rank's permissions and permanently creating a new rank is blocked."), confidential: TRUE);
            legacy_only = true;
        }

        if (Dm.truthy(check_rights(R_DBRANKS, FALSE)) && !skip)
        {
            if (admin_sql() == null) // !SSdbcore.Connect()
            {
                to_chat(usr, span_danger("Unable to connect to database, changes are temporary only."), confidential: TRUE);
                use_db = false;
            }
            else
            {
                object choice = await tgui_alert(usr, "Permanent changes are saved to the database for future rounds, temporary changes will affect only the current round", "Permanent or Temporary?", Dm.list("Permanent", "Temporary", "Cancel"));
                if (choice == null || Dm.eq(choice, "Cancel"))
                    return;
                use_db = Dm.eq(choice, "Permanent");
                if (!may_edit_permissions(use_db))
                    return;
                // the target may have changed while the admin chose
                target_admin_datum = admin_ckey == null ? null : admin_holder_of(admin_ckey);
                if (target_admin_datum == null && task != "add")
                    return;
            }
            if (QDELETED(usr))
                return;
        }

        if (target_admin_datum != null && task is not ("sync" or "verify") && !Dm.truthy(check_if_greater_rights_than_holder(target_admin_datum)))
        {
            message_admins(Dm.text("[] attempted to change the rank of [] without sufficient rights.", key_name_admin(usr), admin_key));
            log_admin(Dm.text("[] attempted to change the rank of [] without sufficient rights.", key_name(usr), admin_key));
            return;
        }
        switch (task)
        {
            case "add":
                admin_ckey = await add_admin(admin_ckey, admin_key, use_db);
                if (admin_ckey == null)
                    return;

                if (!Dm.truthy(admin_key)) // Prevents failures in logging admin rank changes.
                    admin_key = admin_ckey;

                await change_admin_rank(admin_ckey, admin_key, use_db, null, legacy_only);
                break;
            case "remove":
                await remove_admin(admin_ckey, admin_key, use_db, target_admin_datum);
                break;
            case "rank":
                await change_admin_rank(admin_ckey, admin_key, use_db, target_admin_datum, legacy_only);
                break;
            case "permissions":
                await change_admin_flags(admin_ckey, admin_key, target_admin_datum);
                break;
            case "activate":
                force_readmin(admin_key, target_admin_datum);
                break;
            case "deactivate":
                force_deadmin(admin_key, target_admin_datum);
                break;
            case "sync":
                sync_lastadminrank(admin_ckey, admin_key, target_admin_datum);
                break;
            case "verify":
                // tg: :465-469  the 2FA verification; blocked_by_2fa is never set without the database's admin connections (holder2.cs)
                if (!Dm.truthy(target_admin_datum.blocked_by_2fa))
                    return;
                string msg = Dm.text("has authenticated []", admin_ckey);
                message_admins(Dm.text("[] []", key_name_admin(usr), msg));
                log_admin(Dm.text("[] []", key_name(usr), msg));
                target_admin_datum.bypass_2fa = TRUE;
                target_admin_datum.associate(GLOB.directory[admin_ckey] as client);
                break;
        }
        if (may_edit_permissions())
            await edit_admin_permissions(PERMISSIONS_PAGE_PERMISSIONS);
    }

    // tg: code/modules/admin/topic.dm:66-71  the housekeeping page's Change Rank and Remove of a key in the database's admin table. tg hands the
    // key to change_admin_rank and remove_admin as it is; here a live holder of the key goes with it and needs the greater rights check, as
    // the permissions page's links do (DV1371).
    public virtual async DmTask edit_rights_housekeep(DmList href_list)
    {
        if (!may_edit_permissions(use_db: true))
            return;
        bool change = Dm.truthy(href_list["editrightschange"]);
        object admin_key = change ? href_list["editrightschange"] : href_list["editrightsremove"];
        string admin_ckey = valid_ckey(admin_key);
        if (admin_ckey == null)
            return;
        datum_admins target_holder = admin_holder_of(admin_ckey);
        if (target_holder != null && !Dm.truthy(check_if_greater_rights_than_holder(target_holder)))
        {
            message_admins(Dm.text("[] attempted to change the rank of [] without sufficient rights.", key_name_admin(usr), admin_key));
            log_admin(Dm.text("[] attempted to change the rank of [] without sufficient rights.", key_name(usr), admin_key));
            return;
        }
        if (change && Dm.truthy(config.Get(typeof(datum_config_entry_flag_protect_legacy_admins))) && Dm.@in(admin_ckey, GLOB.protected_admins))
        {
            to_chat(usr, span_adminprefix("Editing the rank of this admin is blocked by server configuration."), confidential: TRUE);
            return;
        }
        if (change)
            await change_admin_rank(admin_ckey, admin_key, true, target_holder, Dm.truthy(config.Get(typeof(datum_config_entry_flag_load_legacy_ranks_only))));
        else
            await remove_admin(admin_ckey, admin_key, true, target_holder);
    }

    // tg: code/modules/admin/permissionedit.dm:472
    // The ckey added (or given), or null when nothing is to be done.
    public virtual async DmTask<string> add_admin(string admin_ckey, object admin_key, bool use_db)
    {
        if (!may_edit_permissions(use_db))
            return null;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Admin Addition blocked: Advanced ProcCall detected."), confidential: TRUE);
            return null;
        }
        string dot;
        if (admin_ckey != null)
            dot = admin_ckey;
        else
        {
            admin_key = await tgui_input_text(usr, "New admin's key", "Admin key", null, 32, encode: FALSE);
            if (!may_edit_permissions(use_db))
                return null;
            dot = valid_ckey(admin_key);
        }
        if (dot == null)
            return null;
        if (admin_ckey == null && admin_holder_of(dot) != null)
        {
            to_chat(usr, span_danger(Dm.text("[] is already an admin.", html_encode(admin_key))), confidential: TRUE);
            return null;
        }
        if (!use_db)
            return dot;
        IAdminSql sql = admin_sql();
        //if an admin exists without a datum they won't be caught by the above
        List<AdminRow> query_admin_in_db = sql?.Admins();
        if (query_admin_in_db == null)
        {
            sql_failed();
            return null;
        }
        if (query_admin_in_db.Any(a => a.Ckey == dot))
        {
            to_chat(usr, span_danger(Dm.text("[] already listed in admin database. Check the Housekeeping tab if they don't appear in the list of admins.", html_encode(admin_key))), confidential: TRUE);
            return null;
        }
        if (!sql.AddAdmin(dot))
        {
            sql_failed();
            return null;
        }
        log_permission_change(sql, PERMISSIONS_ACTION_ADMIN_ADDED, dot, Dm.text("New admin added: []", dot));
        return dot;
    }

    // tg: code/modules/admin/permissionedit.dm:517
    public virtual async DmTask remove_admin(string admin_ckey, object admin_key, bool use_db, datum_admins target_holder)
    {
        if (!may_edit_permissions(use_db))
            return;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Admin Removal blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }
        if (!Dm.eq(await tgui_alert(usr, Dm.text("Are you sure you want to remove []?", admin_ckey), "Confirm Removal", Dm.list("Do it", "Cancel")), "Do it"))
            return;
        if (!may_edit_permissions(use_db) || (target_holder != null && !Dm.truthy(check_if_greater_rights_than_holder(target_holder))))
            return;
        Dm.remove(ref GLOB.admin_datums, admin_ckey);
        Dm.remove(ref GLOB.deadmins, admin_ckey);
        target_holder?.disassociate();
        string m1 = Dm.text("[] removed [] from the admins list []", key_name_admin(usr), admin_key, use_db ? "permanently" : "temporarily");
        string m2 = Dm.text("[] removed [] from the admins list []", key_name(usr), admin_key, use_db ? "permanently" : "temporarily");

        if (!use_db)
        {
            message_admins(m1);
            log_admin(m2);
            return;
        }
        IAdminSql sql = admin_sql();
        if (sql == null || !sql.RemoveAdmin(admin_ckey))
        {
            sql_failed();
            return;
        }
        message_admins(m1);
        log_admin(m2);
        log_permission_change(sql, PERMISSIONS_ACTION_ADMIN_REMOVED, admin_ckey, Dm.text("Admin removed: []", admin_ckey));
        sync_lastadminrank(admin_ckey, admin_key);
    }

    // tg: code/modules/admin/permissionedit.dm:555
    public virtual void force_readmin(object admin_key, datum_admins target_holder)
    {
        if (target_holder == null || !Dm.truthy(target_holder.deadmined))
            return;
        target_holder.activate();
        message_admins(Dm.text("[] forcefully readmined []", key_name_admin(usr), admin_key));
        log_admin(Dm.text("[] forcefully readmined []", key_name(usr), admin_key));
    }

    // tg: code/modules/admin/permissionedit.dm:562
    public virtual void force_deadmin(object admin_key, datum_admins target_holder)
    {
        if (target_holder == null || Dm.truthy(target_holder.deadmined))
            return;
        message_admins(Dm.text("[] forcefully deadmined []", key_name_admin(usr), admin_key));
        log_admin(Dm.text("[] forcefully deadmined []", key_name(usr), admin_key));
        target_holder.deactivate(); //after logs so the deadmined admin can see the message.
    }

    // tg: code/modules/admin/permissionedit.dm:573
    public virtual object auto_deadmin()
    {
        if (Dm.truthy(owner.is_localhost()))
            return FALSE;
        // tg: :576-577  the bypass_deadmin_in_centcom toggle of an admin on the CentCom level: an admin preference (not ported), its default
        // FALSE

        to_chat(owner, span_interface("You are now a normal player."), confidential: TRUE);
        client old_owner = owner;
        deactivate();
        message_admins(Dm.text("[] deadmined via auto-deadmin config.", old_owner));
        log_admin(Dm.text("[] deadmined via auto-deadmin config.", old_owner));
        return TRUE;
    }

    // tg: code/modules/admin/permissionedit.dm:588
    public virtual async DmTask change_admin_rank(string admin_ckey, object admin_key, bool use_db, datum_admins target_holder, bool legacy_only)
    {
        if (!may_edit_permissions(use_db))
            return;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Rank Modification blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }

        string rank_type = use_db ? RANK_SOURCE_DB : RANK_SOURCE_TEMPORARY;

        var rank_names = new List<string>();
        var rank_by_name = new Dictionary<string, datum_admin_rank>();
        if (!use_db || !legacy_only)
            rank_names.Add("*New Rank*");
        foreach (datum_admin_rank admin_rank in Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks))
        {
            if (!may_edit_rank(admin_rank))
                continue;
            if (use_db && !Dm.eq(admin_rank.source, RANK_SOURCE_DB) && !Dm.eq(admin_rank.source, RANK_SOURCE_TXT))
                continue;
            if (rank_by_name.TryAdd(admin_rank.name, admin_rank))
                rank_names.Add(admin_rank.name);
        }

        var new_rank_names = new List<string>();
        var custom_ranks = new List<datum_admin_rank>();

        while (true)
        {
            var display_rank_names = new List<string> { RANK_DONE };

            if (new_rank_names.Count > 0)
            {
                display_rank_names.Add("** SELECTED **");
                display_rank_names.AddRange(new_rank_names);
                display_rank_names.Add("---------");
            }

            foreach (string rank_name in rank_names)
            {
                if (!display_rank_names.Contains(rank_name))
                    display_rank_names.Add(rank_name);
            }

            object next_rank = await tgui_input_list(usr, Dm.text("Please select a rank, or select [] if you are finished.", RANK_DONE), "Admin rank", Dm.list(display_rank_names.Cast<object>().ToArray()));

            if (next_rank == null || !may_edit_permissions(use_db))
                return;

            if (Dm.eq(next_rank, RANK_DONE))
                break;

            string next = Dm.str(next_rank);
            // They clicked "** SELECTED **" or something silly.
            if (!rank_names.Contains(next))
                continue;

            if (new_rank_names.Contains(next))
            {
                new_rank_names.Remove(next);
                continue;
            }

            if (next == "*New Rank*")
            {
                object typed = await tgui_input_text(usr, "Please input a new rank", "New custom rank", null, MAX_RANK_NAME_LENGTH, encode: FALSE);
                if (typed == null || !may_edit_permissions(use_db))
                    return;
                string new_rank_name = valid_rank_name(typed);
                if (new_rank_name == null)
                {
                    to_chat(usr, span_adminprefix(Dm.text("A rank's name has 1 to [] characters and no \"+\".", MAX_RANK_NAME_LENGTH)), confidential: TRUE);
                    continue;
                }

                // tg checks only the ranks offered; any rank of the name makes the new one ambiguous
                if (rank_by_name.ContainsKey(new_rank_name) || rank_exists(new_rank_name))
                    continue;

                datum_admin_rank custom_rank = target_holder != null
                    ? Dm.@new<datum_admin_rank>(new_rank_name, rank_type, target_holder.rank_flags())
                    : Dm.@new<datum_admin_rank>(new_rank_name, rank_type);

                if (QDELETED(custom_rank))
                    continue;
                Dm.append(ref GLOB.admin_ranks, custom_rank);
                custom_ranks.Add(custom_rank);
                rank_by_name[new_rank_name] = custom_rank;
                rank_names.Add(new_rank_name);
                next = new_rank_name;
            }

            new_rank_names.Add(next);
        }

        // the target may have changed while the admin chose
        if (target_holder != null && (admin_holder_of(admin_ckey) != target_holder || !Dm.truthy(check_if_greater_rights_than_holder(target_holder))))
            return;
        if (target_holder == null && admin_holder_of(admin_ckey) != null)
        {
            to_chat(usr, span_danger(Dm.text("[] is already an admin.", html_encode(admin_key))), confidential: TRUE);
            return;
        }

        DmList new_ranks = Dm.list();
        int new_flags = NONE;
        foreach (string name in new_rank_names)
        {
            datum_admin_rank rank = rank_by_name[name];
            // a new custom rank holds the admin's own rights (or tg's default), which the greater rights check covered
            if (!custom_ranks.Contains(rank) && !may_edit_rank(rank))
            {
                to_chat(usr, span_adminprefix(Dm.text("You don't have edit rights to all the rights of the rank [].", html_encode(name))), confidential: TRUE);
                return;
            }
            Dm.append(ref new_ranks, rank);
            new_flags |= (int)rank.rights;
        }
        if (target_holder == this && raises_own_rights(new_flags))
            return;

        object joined_rank = join_admin_ranks(new_ranks);
        string m1 = Dm.text("[] edited the admin rank of [] to [] []", key_name_admin(usr), admin_key, joined_rank, use_db ? "permanently" : "temporarily");
        string m2 = Dm.text("[] edited the admin rank of [] to [] []", key_name(usr), admin_key, joined_rank, use_db ? "permanently" : "temporarily");
        if (use_db)
        {
            IAdminSql sql = admin_sql();
            //if a player was tempminned before having a permanent change made to their rank they won't yet be in the db
            List<AdminRow> query_admin_in_db = sql?.Admins();
            if (query_admin_in_db == null)
            {
                sql_failed();
                return;
            }
            object old_rank;
            AdminRow existing = query_admin_in_db.FirstOrDefault(a => a.Ckey == admin_ckey);
            if (existing == null)
            {
                await add_admin(admin_ckey, admin_key, true);
                old_rank = "NEW ADMIN";
            }
            else
                old_rank = existing.Rank;

            List<AdminRankRow> db_ranks = sql.AdminRanks();
            if (db_ranks == null)
            {
                sql_failed();
                return;
            }
            foreach (datum_admin_rank custom_rank in custom_ranks)
            {
                //similarly if a temp rank is created it won't be in the db if someone is permanently changed to it
                if (db_ranks.Any(r => r.Rank == custom_rank.name))
                    continue;
                if (!sql.AddAdminRank(new AdminRankRow(custom_rank.name, 0, 0, 0)))
                {
                    sql_failed();
                    return;
                }
                log_permission_change(sql, PERMISSIONS_ACTION_RANK_ADDED, custom_rank.name, Dm.text("New rank added: []", custom_rank.name));
            }
            if (!sql.SetAdminRank(admin_ckey, Dm.str(joined_rank)))
            {
                sql_failed();
                return;
            }
            message_admins(m1);
            log_admin(m2);
            log_permission_change(sql, PERMISSIONS_ACTION_ADMIN_RANK_CHANGED, admin_ckey, Dm.text("Rank of [] changed from [] to []", admin_ckey, old_rank, joined_rank));
        }
        else
        {
            message_admins(m1);
            log_admin(m2);
        }
        if (target_holder != null) //they were previously an admin
        {
            target_holder.disassociate(); //existing admin needs to be disassociated
            target_holder.ranks = new_ranks; //set the admin_rank as our rank
            target_holder.bypass_2fa = TRUE; // Another admin has cleared us
            target_holder.associate(GLOB.directory[admin_ckey] as client);
        }
        else
        {
            target_holder = Dm.@new<datum_admins>(new_ranks, admin_ckey); //new admin
            target_holder.bypass_2fa = TRUE; // Another admin has cleared us
            target_holder.activate();
        }
    }

    /// Changes, for this round only, the flags a particular admin gets to use
    // tg: code/modules/admin/permissionedit.dm:757
    public virtual async DmTask change_admin_flags(string admin_ckey, object admin_key, datum_admins admin_holder)
    {
        if (!may_edit_permissions())
            return;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Rank Modification blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }
        object picked = await input_admin_flags(Dm.text("Admin rights<br>This will affect only the current admin ([]), temporarily", admin_ckey),
            (int)Dm.num(admin_holder.rank_flags()), editable_rights());
        if (picked == null)
            return;
        // the target may have changed while the admin chose
        if (admin_holder_of(admin_ckey) != admin_holder || !Dm.truthy(check_if_greater_rights_than_holder(admin_holder)))
            return;
        int allowed = editable_rights();
        int new_flags = ((int)Dm.num(admin_holder.rank_flags()) & ~allowed) | ((int)Dm.num(picked) & allowed);
        if (admin_holder == this && raises_own_rights(new_flags))
            return;

        client admin_client = GLOB.directory[admin_ckey] as client;
        admin_holder.disassociate();

        if (Dm.truthy(findtext(admin_holder.rank_names(), Dm.text("([])", admin_ckey))))
        {
            var rank = admin_holder.ranks[1] as datum_admin_rank;
            rank.rights = new_flags;
            rank.include_rights = new_flags;
            rank.exclude_rights = NONE;
        }
        else
        {
            // Not a modified subrank, need to duplicate the admin_rank datum to prevent modifying others too.
            var new_admin_rank = Dm.@new<datum_admin_rank>(
                /* init_name = */ Dm.text("[]([])", admin_holder.rank_names(), admin_ckey),
                /* init_source = */ RANK_SOURCE_TEMPORARY,
                /* init_rights = */ new_flags,
                // rank_flags() includes the exclude rights, so we no longer need to handle them separately.
                /* init_exclude_rights = */ NONE,
                /* init_edit_rights = */ admin_holder.can_edit_rights_flags());

            admin_holder.ranks = Dm.list(new_admin_rank);
        }

        string log = Dm.text("[] has updated the admin rights of [] into []", key_name(usr), admin_ckey, rights2text(new_flags));
        message_admins(log);
        log_admin(log);

        admin_holder.associate(admin_client);
    }

    /// Polls usr for a new rank to add to either JUST this round, or the DB
    // tg: code/modules/admin/permissionedit.dm:806
    public virtual async DmTask add_rank()
    {
        if (!Dm.truthy(check_rights(R_PERMISSIONS)))
        {
            to_chat(usr, span_adminprefix("You don't have the permissions for this."), confidential: TRUE);
            return;
        }
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Rank Addition blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }
        if (editable_rights() == NONE)
        {
            to_chat(usr, span_adminprefix("You are not allowed to add any rights."), confidential: TRUE);
            return;
        }

        object typed = await tgui_input_text(usr, "Please input a new rank", "New custom rank", null, MAX_RANK_NAME_LENGTH, encode: FALSE);
        if (typed == null || !may_edit_permissions())
            return;
        string new_rank_name = valid_rank_name(typed);
        if (new_rank_name == null)
        {
            to_chat(usr, span_adminprefix(Dm.text("A rank's name has 1 to [] characters and no \"+\".", MAX_RANK_NAME_LENGTH)), confidential: TRUE);
            return;
        }

        if (ranks_from_rank_name(new_rank_name).len > 0)
        {
            to_chat(usr, span_adminprefix("A rank by this name already exists, sorry!."), confidential: TRUE);
            return;
        }

        object rights = await input_admin_flags(Dm.text("New rights for []", new_rank_name), NONE, editable_rights());
        if (rights == null)
            return;
        object excluded_rights = await input_admin_flags(Dm.text("New excluded rights for []", new_rank_name), NONE, editable_rights());
        if (excluded_rights == null)
            return;
        object edit_rights = await input_admin_flags(Dm.text("New editing rights for []", new_rank_name), NONE, editable_rights());
        if (edit_rights == null)
            return;

        bool use_db = false;
        if (Dm.truthy(check_rights(R_DBRANKS, FALSE)))
        {
            if (admin_sql() == null) // !SSdbcore.Connect()
            {
                to_chat(usr, span_danger("Unable to connect to database, changes are temporary only."), confidential: TRUE);
                use_db = false;
            }
            else
            {
                object use_db_response = await tgui_alert(usr, "Permanent changes are saved to the database for future rounds, temporary changes will affect only the current round", "Permanent or Temporary?", Dm.list("Permanent", "Temporary", "Cancel"));
                if (use_db_response == null || Dm.eq(use_db_response, "Cancel"))
                    return;
                use_db = Dm.eq(use_db_response, "Permanent");
            }
            if (QDELETED(usr))
                return;
        }
        // the rights asked again, and the name, after the prompts
        if (!may_edit_permissions(use_db) || rank_exists(new_rank_name))
            return;
        int allowed = editable_rights();
        int r = (int)Dm.num(rights) & allowed, ex = (int)Dm.num(excluded_rights) & allowed, ed = (int)Dm.num(edit_rights) & allowed;

        var custom_rank = Dm.@new<datum_admin_rank>(new_rank_name, use_db ? RANK_SOURCE_DB : RANK_SOURCE_TEMPORARY, r, ex, ed);
        if (QDELETED(custom_rank))
        {
            to_chat(usr, span_danger("Rank creation failed, check runtimes."), confidential: TRUE);
            return;
        }

        Dm.append(ref GLOB.admin_ranks, custom_rank);

        string m1 = Dm.text("[] created the new [] rank []", key_name_admin(usr), use_db ? "permanent" : "temporary", new_rank_name);
        string m2 = Dm.text("[] created the new [] rank []", key_name(usr), use_db ? "permanent" : "temporary", new_rank_name);

        if (!use_db)
        {
            message_admins(m1);
            log_admin(m2);
            return;
        }
        IAdminSql sql = admin_sql();
        // Shit check for conflicts
        List<AdminRankRow> query_rank_in_db = sql?.AdminRanks();
        if (query_rank_in_db == null)
        {
            sql_failed();
            return;
        }
        if (query_rank_in_db.Any(row => row.Rank == custom_rank.name))
            return;
        if (!sql.AddAdminRank(new AdminRankRow(custom_rank.name, r, ex, ed)))
        {
            sql_failed();
            return;
        }
        message_admins(m1);
        log_admin(m2);
        log_permission_change(sql, PERMISSIONS_ACTION_RANK_ADDED, custom_rank.name, Dm.text("New rank added: [] ([]) ([]) ([])", custom_rank.name, r, ex, ed));
    }

    /// Removes a rank from the db/temp loading
    // tg: code/modules/admin/permissionedit.dm:920
    public virtual async DmTask remove_rank(object admin_rank)
    {
        if (!Dm.truthy(admin_rank))
            return;
        if (!Dm.truthy(check_rights(R_PERMISSIONS)))
        {
            message_admins(Dm.text("[] attempted to remove a rank without sufficient rights.", key_name_admin(usr)));
            log_admin(Dm.text("[] attempted to remove a rank without sufficient rights.", key_name(usr)));
            return;
        }
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Rank Deletion blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }
        foreach (datum_admin_rank R in Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks))
        {
            if (Dm.eq(R.name, admin_rank) && !may_edit_rank(R))
            {
                to_chat(usr, span_adminprefix("You don't have edit rights to all the rights this rank has, rank deletion not permitted."), confidential: TRUE);
                return;
            }
        }

        DmList target_ranks = ranks_from_rank_name(admin_rank);
        if (target_ranks == null || target_ranks.len != 1)
            return;
        var target_rank = target_ranks[1] as datum_admin_rank;
        if (target_rank == null || !Dm.eq(target_rank.name, admin_rank))
            return;

        bool local_only_deletion;
        switch (target_rank.source)
        {
            case RANK_SOURCE_LOCAL:
                to_chat(usr, span_adminprefix("Localhost rank cannot be deleted."), confidential: TRUE);
                return;
            // This handles protected ranks on its own
            case RANK_SOURCE_TXT:
                to_chat(usr, span_adminprefix("Text ranks cannot be meaningfully deleted, go modify admin_ranks.txt"), confidential: TRUE);
                return;
            case RANK_SOURCE_BACKUP:
                to_chat(usr, span_adminprefix("Backup ranks cannot usefully be deleted, as they are stored in a temp json, go uh... edit that? I guess?."), confidential: TRUE);
                return;
            case RANK_SOURCE_TEMPORARY:
                local_only_deletion = true;
                break;
            case RANK_SOURCE_DB:
                local_only_deletion = false;
                break;
            default:
                return;
        }

        if (!local_only_deletion && Dm.truthy(config.Get(typeof(datum_config_entry_flag_load_legacy_ranks_only))))
        {
            to_chat(usr, span_adminprefix("Database Rank deletion not permitted while database rank loading is disabled, deleting our local copy."), confidential: TRUE);
            local_only_deletion = true;
        }
        // a database rank is deleted from the database only by an admin who may edit it there
        if (!local_only_deletion && !Dm.truthy(check_rights(R_DBRANKS, FALSE)))
            return;

        IAdminSql sql = admin_sql();
        if (!local_only_deletion)
        {
            List<AdminRow> query_admins_with_rank = sql?.Admins();
            if (query_admins_with_rank == null)
            {
                sql_failed();
                return;
            }
            if (query_admins_with_rank.Any(a => a.Rank == Dm.str(admin_rank)))
            {
                to_chat(usr, span_danger("Error: Rank deletion attempted while db rank still used; Tell a coder, this shouldn't happen."), confidential: TRUE);
                return;
            }
        }

        if (rank_in_use(target_rank))
        {
            to_chat(usr, span_danger("Error: Rank deletion attempted while rank still used; Tell a coder, this shouldn't happen."), confidential: TRUE);
            return;
        }

        if (!Dm.eq(await tgui_alert(usr, Dm.text("Are you sure you want to remove []?", admin_rank), "Confirm Removal", Dm.list("Do it", "Cancel")), "Do it"))
            return;
        // asked again after the prompt: the rights, and that nobody took the rank meanwhile
        if (!may_edit_permissions(!local_only_deletion) || !may_edit_rank(target_rank) || rank_in_use(target_rank) || !Dm.@in(target_rank, GLOB.admin_ranks))
            return;

        string m1 = Dm.text("[] removed rank [] []", key_name_admin(usr), admin_rank, local_only_deletion ? "temporarially" : "permanently");
        string m2 = Dm.text("[] removed rank [] []", key_name(usr), admin_rank, local_only_deletion ? "temporarially" : "permanently");
        Dm.remove(ref GLOB.admin_ranks, target_rank);
        qdel(target_rank);

        if (local_only_deletion)
        {
            message_admins(m1);
            log_admin(m2);
            return;
        }
        if (!sql.RemoveAdminRank(Dm.str(admin_rank)))
        {
            sql_failed();
            return;
        }
        message_admins(m1);
        log_admin(m2);
        log_permission_change(sql, PERMISSIONS_ACTION_RANK_REMOVED, Dm.str(admin_rank), Dm.text("Rank removed: []", admin_rank));
    }

    // whether any admin, active or deadmined, holds the rank (tg asks the active ones)
    private static bool rank_in_use(datum_admin_rank rank)
    {
        foreach (DmList list in new[] { GLOB.admin_datums, GLOB.deadmins })
        {
            foreach (object admin_name in Dm.each(list))
            {
                if (list[admin_name] is datum_admins existing_min && Dm.@in(rank, existing_min.ranks))
                    return true;
            }
        }
        return false;
    }

    /// Changes the flags on either a DB or local rank
    // tg: code/modules/admin/permissionedit.dm:1013
    public virtual async DmTask change_rank(object admin_rank)
    {
        if (!Dm.truthy(admin_rank))
            return;
        if (!Dm.truthy(check_rights(R_PERMISSIONS)))
        {
            message_admins(Dm.text("[] attempted to edit rank permissions without sufficient rights.", key_name_admin(usr)));
            log_admin(Dm.text("[] attempted to edit rank permissions without sufficient rights.", key_name(usr)));
            return;
        }
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Rank Edit blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }

        DmList target_ranks = ranks_from_rank_name(admin_rank);
        if (target_ranks == null || target_ranks.len != 1)
            return;
        var target_rank = target_ranks[1] as datum_admin_rank;
        if (target_rank == null || !Dm.eq(target_rank.name, admin_rank)) // Somehow
        {
            to_chat(usr, span_adminprefix("Passed rank does not match target, somehow."), confidential: TRUE);
            return;
        }
        if (!may_edit_rank(target_rank))
        {
            to_chat(usr, span_adminprefix("You don't have edit rights to all the rights this rank has, you aren't allowed to modify it."), confidential: TRUE);
            return;
        }

        bool attempt_db;
        switch (target_rank.source)
        {
            case RANK_SOURCE_LOCAL:
                to_chat(usr, span_adminprefix("Localhost rank cannot be modified."), confidential: TRUE);
                return;
            // This handles protected ranks on its own
            case RANK_SOURCE_TXT:
                to_chat(usr, span_adminprefix("Text ranks cannot be meaningfully modified, go modify admin_ranks.txt"), confidential: TRUE);
                return;
            case RANK_SOURCE_BACKUP:
                to_chat(usr, span_adminprefix("Backup ranks cannot usefully be modified, as they are stored in a temp json, go uh... edit that? I guess?."), confidential: TRUE);
                return;
            // For completeness
            case RANK_SOURCE_TEMPORARY:
                attempt_db = false;
                break;
            case RANK_SOURCE_DB:
                if (!Dm.truthy(check_rights(R_DBRANKS, FALSE)))
                {
                    message_admins(Dm.text("[] attempted to edit db rank permissions without sufficient rights.", key_name_admin(usr)));
                    log_admin(Dm.text("[] attempted to edit db rank permissions without sufficient rights.", key_name(usr)));
                    return;
                }
                attempt_db = true;
                break;
            default:
                return;
        }

        // We do not block editing ranks on protected admins which are not also protected
        // This means an admin could in theory bypass protections if they modified a linked rank (such as game admin) which is not also protected
        // It might be wise to make the permissions afforded by protected ranks inviolable. I'm unsure.
        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_load_legacy_ranks_only))))
        {
            to_chat(usr, span_adminprefix("Database rank loading is disabled, only temporary changes can be made to a rank's permissions."), confidential: TRUE);
            attempt_db = false;
        }

        bool use_db = false;
        IAdminSql sql = admin_sql();
        if (attempt_db)
        {
            if (sql == null) // !SSdbcore.Connect()
            {
                to_chat(usr, span_danger("Unable to connect to database, canceling."), confidential: TRUE);
                return;
            }
            use_db = true;
        }

        // Similarly, I want to shit check flags. This is sort of... paranoid but I want to be careful here
        int working_rights;
        int working_exclude_rights;
        int working_can_edit_rights;

        // Not allowed to permenantly edit a rank if it isn't IN the db already
        // This is a real shitcheck but just to be sure
        if (use_db)
        {
            List<AdminRankRow> query_db_rank_info = sql.AdminRanks();
            if (query_db_rank_info == null)
            {
                sql_failed();
                return;
            }
            AdminRankRow row = query_db_rank_info.FirstOrDefault(r => r.Rank == Dm.str(admin_rank));
            if (row == null) // Couldn't find anything, no db memes then
            {
                to_chat(usr, span_adminprefix("Rank does not exist in database, exiting."), confidential: TRUE);
                return;
            }
            working_rights = (int)row.Flags;
            working_exclude_rights = (int)row.ExcludeFlags;
            working_can_edit_rights = (int)row.CanEditFlags;
        }
        else
        {
            working_rights = (int)target_rank.include_rights;
            working_exclude_rights = (int)target_rank.exclude_rights;
            working_can_edit_rights = (int)target_rank.can_edit_rights;
        }

        while (true)
        {
            object what_to_edit = await tgui_input_list(usr, "What do you want to edit", "Rank Editing", Dm.list("Rights", "Excluded Rights", "Edit Rights", "Finished"));
            if (!may_edit_permissions(use_db))
                return;
            int existing_flags;
            string pretty_name;
            string column;
            switch (Dm.str(what_to_edit))
            {
                case "Rights":
                    existing_flags = working_rights;
                    pretty_name = "rights";
                    column = "flags";
                    break;
                case "Excluded Rights":
                    existing_flags = working_exclude_rights;
                    pretty_name = "excluded rights";
                    column = "exclude_flags";
                    break;
                case "Edit Rights":
                    existing_flags = working_can_edit_rights;
                    pretty_name = "editing rights";
                    column = "can_edit_flags";
                    break;
                default:
                    return;
            }
            object picked = await input_admin_flags(Dm.text("Editing [] []", target_rank.name, what_to_edit), existing_flags, editable_rights());
            if (picked == null)
            {
                to_chat(usr, span_adminprefix("Canceled editing rank."), confidential: TRUE);
                return;
            }
            // asked again after the prompt: the rights, and the rank itself
            if (!may_edit_permissions(use_db) || !may_edit_rank(target_rank) || !Dm.@in(target_rank, GLOB.admin_ranks))
                return;
            int allowed = editable_rights();
            int new_flags = (existing_flags & ~allowed) | ((int)Dm.num(picked) & allowed);

            int include = column == "flags" ? new_flags : (int)target_rank.include_rights;
            int exclude = column == "exclude_flags" ? new_flags : (int)target_rank.exclude_rights;
            // tg sets include_rights and exclude_rights but leaves rights as it was until the next load; here the rank's rights follow at once
            int new_rights = include & ~exclude;
            if (Dm.@in(target_rank, ranks))
            {
                int own_after = new_rights;
                foreach (datum_admin_rank held in Dm.each_cast<datum_admin_rank>(ranks))
                {
                    if (held != target_rank)
                        own_after |= (int)held.rights;
                }
                if (raises_own_rights(own_after))
                    return;
            }

            // Gotta turn it off and on again
            var impacted_admins_to_client = new List<(datum_admins Admin, client Client)>();
            foreach (object admin_key in Dm.each(GLOB.admin_datums))
            {
                var checking = GLOB.admin_datums[admin_key] as datum_admins;
                if (checking?.owner == null)
                    continue;
                if (!Dm.@in(target_rank, checking.ranks))
                    continue;
                impacted_admins_to_client.Add((checking, checking.owner));
            }
            foreach ((datum_admins checking, _) in impacted_admins_to_client)
                checking.disassociate();

            switch (column)
            {
                case "flags":
                    target_rank.include_rights = new_flags;
                    working_rights = new_flags;
                    break;
                case "exclude_flags":
                    target_rank.exclude_rights = new_flags;
                    working_exclude_rights = new_flags;
                    break;
                default:
                    target_rank.can_edit_rights = new_flags;
                    working_can_edit_rights = new_flags;
                    break;
            }
            target_rank.rights = new_rights;

            string log = Dm.text("[] has [] updated the [] of the [] rank to []", key_name(usr), use_db ? "permenantly" : "temporarially", pretty_name, admin_rank, rights2text(new_flags));
            message_admins(log);
            log_admin(log);

            foreach ((datum_admins modified, client modified_client) in impacted_admins_to_client)
                modified.associate(modified_client);

            if (!use_db)
                continue;

            // Only one at a time to avoid carrying over temp changes
            // Doing it as we are does technically mean conflicts can occur, but that's rare enough I'm ok with it
            // (tg's switch names the third case "Editing Rights", so its editing rights were never saved; here they are)
            if (!sql.SetAdminRankFlags(Dm.str(admin_rank), column, new_flags))
            {
                sql_failed();
                return;
            }
            log_permission_change(sql, PERMISSIONS_ACTION_RANK_CHANGED, Dm.str(admin_rank), Dm.text("Rank changed: []", admin_rank));
        }
    }

    // tg: code/modules/admin/permissionedit.dm:1193
    public virtual void sync_lastadminrank(object admin_ckey, object admin_key, datum_admins target_holder = null)
    {
        string sqlrank = "Player";
        if (target_holder != null)
            sqlrank = Dm.str(target_holder.rank_names());
        IAdminSql sql = admin_sql();
        if (sql == null || !sql.SetLastAdminRank(Dm.str(admin_ckey), sqlrank))
        {
            sql_failed();
            return;
        }
        to_chat(usr, span_admin(Dm.text("Sync of [] successful.", html_encode(admin_key))), confidential: TRUE);
    }
}
