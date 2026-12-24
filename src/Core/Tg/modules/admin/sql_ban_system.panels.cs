// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/sql_ban_system.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Globalization;
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_admin_sql_ban_system_panels;
using Notice = Anomaly.Core.Tg.Texts.misc_server;

namespace Anomaly.Core.Tg;

// The banning and unbanning panels (sql_ban_system.dm:187-1105). Their queries are the host database's (AdminSqlSeam, rules 13);
// without one, SSdbcore.Connect() fails and the panels say so, as tg's. DEVIATION(DV1370): tg's banning panel is an HTML form the client's
// browse window cannot draw (it has links only): the panel is a page of links over a draft the admin datum keeps, each field a toggle or
// a prompt, and its Submit link hands the draft to ban_parse_href as the form's fields, so tg's checks and errors run as they are. The
// port's clients have no computer id: the panel has no CID fields, and the IP of the key's last connection is ticked in their place.

public partial class datum_admins
{
    private const int MAX_ADMINBANS_PER_ADMIN = 1;
    private const int MAX_ADMINBANS_PER_HEADMIN = 3;
    private const int MAX_REASON_LENGTH = 600;

    private static readonly System.Collections.Immutable.ImmutableArray<string> BAN_INTERVALS = System.Collections.Immutable.ImmutableArray.Create("SECOND", "MINUTE", "HOUR", "DAY", "WEEK", "MONTH", "YEAR");
    private static readonly System.Collections.Immutable.ImmutableArray<string> BAN_INTERVAL_NAMES = System.Collections.Immutable.ImmutableArray.Create("Seconds", "Minutes", "Hours", "Days", "Weeks", "Months", "Years");

    /// The banning panel's form as the admin has filled it so far, by tg's form field names; its "roles" are the ticked role boxes.
    public DmList ban_form;

    // tg: :344-410  the role boxes of the panel, by group: the joinable departments' jobban jobs, then the abstract, ghost and antagonist roles
    private static List<(string Group, List<string> Roles)> ban_panel_roles()
    {
        var groups = new List<(string, List<string>)>();
        foreach (datum_job_department department in Dm.each<datum_job_department>(SSjob.joinable_departments))
        {
            var jobs = new List<string>();
            foreach (datum_job job_datum in Dm.each<datum_job>(department.get_jobban_jobs()))
                jobs.Add(Dm.str(job_datum.title));
            groups.Add((department.department_name, jobs));
        }
        groups.Add(("Abstract", new List<string> { "Appearance", "Emote", "Deadchat", "OOC", "Urgent Adminhelp" }));
        groups.Add(("Ghost and Other Roles", new List<string>
        {
            ROLE_PAI, ROLE_BOT, ROLE_BRAINWASHED, ROLE_DEATHSQUAD, ROLE_DRONE, ROLE_LAVALAND, ROLE_MIND_TRANSFER, ROLE_POSIBRAIN, ROLE_SENTIENCE,
            ROLE_RECOVERED_CREW,
        }));
        groups.Add(("Antagonist Positions", new List<string>
        {
            ROLE_ABDUCTOR, ROLE_ALIEN, ROLE_BLOB, ROLE_BLOOD_WORM, ROLE_BROTHER, ROLE_CHANGELING, ROLE_CULTIST, ROLE_FUGITIVE, ROLE_FUGITIVE_HUNTER,
            ROLE_GLITCH, ROLE_HERETIC, ROLE_HIVE, ROLE_MALF, ROLE_NINJA, ROLE_OPERATIVE, ROLE_CLOWN_OPERATIVE, ROLE_OVERTHROW, ROLE_PARADOX_CLONE,
            ROLE_REV, ROLE_REVENANT, ROLE_REV_HEAD, ROLE_SPACE_DRAGON, ROLE_SPIDER, ROLE_SPY, ROLE_SYNDICATE, ROLE_TRAITOR, ROLE_VOIDWALKER, ROLE_WIZARD,
        }));
        return groups;
    }

    // tg: code/modules/admin/sql_ban_system.dm:187
    public virtual void ban_panel(object player_key = null, object player_ip = null, object player_cid = null, object role = null, object duration = null,
        object applies_to_admins = null, object reason = null, object edit_id = null, object page = null, object admin_key = null)
    {
        duration ??= 1440;
        if (Dm.eq(duration, BAN_PANEL_PERMANENT))
            duration = null;
        if (!Dm.truthy(check_rights(R_BAN)))
            return;

        // the form's initial values (tg's input defaults)
        DmList form = Dm.list();
        form["keycheck"] = Dm.truthy(player_key) ? 1 : 0;
        form["keytext"] = player_key;
        form["ipcheck"] = 1; // in place of the CID box, which tg ticks for every ban
        form["iptext"] = player_ip;
        form["lastconn"] = 1; // (isnull(duration) && !player_ip) || !player_cid: there is never a CID
        form["applyadmins"] = Dm.truthy(applies_to_admins) ? 1 : 0;
        form["radioduration"] = duration == null ? "permanent" : Dm.truthy(duration) ? "temporary" : null;
        form["duration"] = duration;
        form["intervaltype"] = "MINUTE";
        form["radioban"] = Dm.eq(role, "Server") ? "server" : "role";
        form["radioseverity"] = null;
        form["reason"] = reason;
        form["roles"] = Dm.list();
        if (Dm.truthy(edit_id))
        {
            form["mirroredit"] = 0;
            form["editid"] = edit_id;
            form["oldkey"] = player_key;
            form["oldip"] = player_ip;
            form["oldcid"] = player_cid;
            form["oldapplies"] = applies_to_admins;
            form["oldduration"] = duration;
            form["oldreason"] = reason;
            form["page"] = page;
            form["adminkey"] = admin_key;
            form["role"] = role;
        }
        ban_form = form;
        ban_panel_draw();
    }

    private void ban_panel_draw()
    {
        DmList form = ban_form;
        if (form == null)
            return;
        bool edit = Dm.truthy(form["editid"]);
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        string Link(string keys, string text) => Dm.text("<a href='byond://?_src_=holder;[];[]'>[]</a>", HrefToken(), keys, text);
        string Box(string field, string label) => Link("banpanelfield=" + field, Dm.truthy(form[field]) ? "[x]" : "[ ]") + " " + label;
        string Radio(string field, string value, string label) => (edit && field is "radioban" or "radioseverity")
            ? (Dm.eq(form[field], value) ? "(o) " : "( ) ") + label
            : Link("banpanelfield=" + field + ";banpanelvalue=" + value, Dm.eq(form[field], value) ? "(o)" : "( )") + " " + label;
        string Text(string field, string empty) => Link("banpanelfield=" + field, Dm.truthy(form[field]) ? Dm.str(form[field]) : empty);

        var output = new List<string>
        {
            Box("keycheck", "Key: ") + Text("keytext", "(none)"),
            " " + Box("ipcheck", "IP: ") + Text("iptext", "(none)"),
            "<br>" + Box("lastconn", "Use IP from last connection of key"),
            " " + Box("applyadmins", "Applies to Admins"),
            " " + Link("banpanelsubmit=1", "Submit"),
            "<hr><b>Duration type</b><br>" + Radio("radioduration", "permanent", "Permanent") + "<br>" + Radio("radioduration", "temporary", "Temporary")
                + " " + Text("duration", "(duration)") + " "
                + Link("banpanelfield=intervaltype", BAN_INTERVAL_NAMES[Math.Max(0, BAN_INTERVALS.IndexOf(Dm.str(form["intervaltype"])))]),
            "<br><b>Ban type</b><br>" + Radio("radioban", "server", "Server") + "<br>" + Radio("radioban", "role", "Role"),
            "<br><b>Severity</b><br>" + Radio("radioseverity", "none", "None") + " " + Radio("radioseverity", "medium", "Medium") + "<br>"
                + Radio("radioseverity", "minor", "Minor") + " " + Radio("radioseverity", "high", "High"),
            "<br><b>Reason</b><br>" + Text("reason", "(no reason)"),
        };
        if (edit)
        {
            output.Add("<br>" + Box("mirroredit", "Mirror edits to matching bans"));
            output.Add("<br>When ticked, edits here will also affect bans created with matching ckey, IP, CID and time. Use this to edit all role bans which were made at the same time.");
        }
        else
        {
            //there's not always a client to use the bancache of so to avoid many individual queries from using is_banned_form we'll build a cache to use here
            var banned_from = new HashSet<string>(StringComparer.Ordinal);
            if (Dm.truthy(form["keytext"]))
            {
                // SELECT role FROM ban WHERE ckey = :player_ckey AND role <> 'server' AND unbanned_datetime IS NULL AND (expiration_time IS NULL OR expiration_time > NOW())
                var rows = sql.ActiveRoleBans(new[] { ckey(form["keytext"]) });
                if (rows == null)
                    return;
                foreach ((string _, string banned_role, bool _) in rows)
                {
                    if (!string.Equals(banned_role, "server", StringComparison.OrdinalIgnoreCase))
                        banned_from.Add(banned_role);
                }
            }
            DmList chosen = form["roles"] as DmList;
            foreach ((string group, List<string> roles) in ban_panel_roles())
            {
                output.Add(Dm.text("<hr><b>[]</b> ", Link("banpanelgroup=" + url_encode(group), group)));
                int break_counter = 0;
                foreach (string job_name in roles)
                {
                    if (break_counter > 0 && break_counter % 5 == 0)
                        output.Add("<br>");
                    break_counter++;
                    string label = banned_from.Contains(job_name) ? Dm.text("<font color='red'>[] (banned)</font>", job_name) : job_name;
                    output.Add(Link("banpanelrole=" + url_encode(job_name), Dm.@in(job_name, chosen) ? "[x]" : "[ ]") + " " + label + " ");
                }
            }
        }
        var panel = Dm.@new<datum_browser>(usr, "banpanel", "Banning Panel", 910, edit ? 240 : 620);
        panel.set_content(string.Concat(output));
        panel.open();
    }

    // The banning panel's links: a field toggled, set or typed, a role box or a group's boxes toggled, or the form submitted.
    public virtual async DmTask ban_panel_topic(DmList href_list)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        DmList form = ban_form;
        if (form == null)
            return;
        bool edit = Dm.truthy(form["editid"]);
        if (Dm.truthy(href_list["banpanelsubmit"]))
        {
            // the form's fields as a browser would send them: unticked boxes and empty radios are absent, the roles follow the delimiter
            DmList fields = Dm.list();
            foreach (string box in new[] { "keycheck", "ipcheck", "lastconn", "applyadmins", "mirroredit" })
            {
                if (Dm.truthy(form[box]))
                    fields[box] = "1";
            }
            foreach (string field in new[] { "keytext", "iptext", "duration", "intervaltype", "reason", "radioduration", "radioban", "radioseverity" })
            {
                if (form[field] != null)
                    fields[field] = Dm.str(form[field]);
            }
            if (edit)
            {
                foreach (string field in new[] { "editid", "oldkey", "oldip", "oldcid", "oldapplies", "oldduration", "oldreason", "page", "adminkey", "role" })
                    fields[field] = form[field] == null ? "" : Dm.str(form[field]);
            }
            else
            {
                fields["roleban_delimiter"] = "1";
                foreach (object chosen_role in Dm.each<object>(form["roles"] as DmList))
                    fields[chosen_role] = "1";
            }
            await ban_parse_href(fields);
            return;
        }
        if (href_list["banpanelrole"] is string role_name)
        {
            if (edit || !ban_panel_roles().Any(g => g.Roles.Contains(role_name)))
                return;
            DmList chosen = (DmList)form["roles"];
            if (Dm.@in(role_name, chosen))
                chosen.Remove(role_name);
            else
                chosen.Add(role_name);
            ban_panel_draw();
            return;
        }
        if (href_list["banpanelgroup"] is string group_name)
        {
            // tg's header_click_all_checkboxes: every box of the group follows the header's new state
            List<string> roles = edit ? null : ban_panel_roles().FirstOrDefault(g => g.Group == group_name).Roles;
            if (roles == null)
                return;
            DmList chosen = (DmList)form["roles"];
            bool all = roles.All(r => Dm.@in(r, chosen));
            foreach (string r in roles)
            {
                chosen.Remove(r);
                if (!all)
                    chosen.Add(r);
            }
            ban_panel_draw();
            return;
        }
        string field_name = Dm.str(href_list["banpanelfield"]);
        object current = form[field_name];
        object entered;
        mob user = usr;
        switch (field_name)
        {
            case "keycheck":
            case "ipcheck":
            case "lastconn":
            case "applyadmins":
                entered = Dm.truthy(current) ? 0 : 1;
                break;
            case "mirroredit":
                if (!edit)
                    return;
                entered = Dm.truthy(current) ? 0 : 1;
                break;
            case "radioduration":
            case "radioban":
            case "radioseverity":
            {
                string value = Dm.str(href_list["banpanelvalue"]);
                string[] allowed = field_name switch
                {
                    "radioduration" => new[] { "permanent", "temporary" },
                    "radioban" => new[] { "server", "role" },
                    _ => new[] { "none", "minor", "medium", "high" },
                };
                // tg's inputs for the ban type and severity are disabled when editing
                if (!allowed.Contains(value) || edit && field_name != "radioduration")
                    return;
                entered = value;
                break;
            }
            case "intervaltype":
            {
                entered = await tgui_input_list(user, "Duration unit", "Banning Panel", Dm.list(BAN_INTERVAL_NAMES.Cast<object>().ToArray()));
                int index = BAN_INTERVAL_NAMES.IndexOf(Dm.str(entered));
                if (index < 0)
                    return;
                entered = BAN_INTERVALS[index];
                break;
            }
            case "duration":
                entered = await tgui_input_number(user, "Duration", "Banning Panel", Dm.truthy(current) ? current : 1, 1000000, 1);
                if (entered == null)
                    return;
                break;
            case "keytext":
            case "iptext":
            case "reason":
                entered = await tgui_input_text(user, field_name switch { "keytext" => "Key", "iptext" => "IP", _ => "Reason" }, "Banning Panel",
                    Dm.truthy(current) ? html_decode(Dm.str(current)) : null, field_name == "reason" ? MAX_REASON_LENGTH : 64, field_name == "reason");
                if (entered == null)
                    return;
                break;
            default:
                return;
        }
        // the admin who answered is still allowed to, and the form is still the one asked about
        if (!Dm.truthy(check_rights(R_BAN)) || !ReferenceEquals(form, ban_form))
            return;
        form[field_name] = entered;
        ban_panel_draw();
    }

    // tg: code/modules/admin/sql_ban_system.dm:427
    public virtual async DmTask ban_parse_href(DmList href_list)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        if (admin_sql() == null) // !SSdbcore.Connect()
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        var error_state = new List<string>();
        object player_key = null;
        bool ip_check = false;
        object player_ip = null;
        bool cid_check = false;
        object player_cid = null;
        bool use_last_connection = false;
        bool applies_to_admins = false;
        object duration = null;
        object interval = null;
        object severity = null;
        object reason;
        bool mirror_edit = false;
        object edit_id = null;
        object old_key = null;
        object old_ip = null;
        object old_cid = null;
        object old_applies = null;
        object page = null;
        object admin_key = null;
        DmList changes = Dm.list();
        var roles_to_ban = new List<string>();
        if (Dm.truthy(href_list["keycheck"]))
        {
            player_key = href_list["keytext"];
            if (!Dm.truthy(player_key))
                error_state.Add("Key was ticked but none was provided.");
        }
        if (Dm.truthy(href_list["ipcheck"]))
            ip_check = true;
        if (Dm.truthy(href_list["cidcheck"]))
            cid_check = true;
        if (Dm.truthy(href_list["lastconn"]))
        {
            if (Dm.truthy(player_key))
                use_last_connection = true;
        }
        else
        {
            if (ip_check)
            {
                player_ip = href_list["iptext"];
                if (!Dm.truthy(player_ip) && !use_last_connection)
                    error_state.Add("IP was ticked but none was provided.");
            }
            if (cid_check)
            {
                player_cid = href_list["cidtext"];
                if (!Dm.truthy(player_cid) && !use_last_connection)
                    error_state.Add("CID was ticked but none was provided.");
            }
        }
        if (!use_last_connection && !Dm.truthy(player_ip) && !Dm.truthy(player_cid) && !Dm.truthy(player_key))
            error_state.Add("At least a key, IP or CID must be provided.");
        if (use_last_connection && !ip_check && !cid_check)
            error_state.Add("Use last connection was ticked, but neither IP nor CID was.");
        if (Dm.truthy(href_list["applyadmins"]))
            applies_to_admins = true;
        switch (Dm.str(href_list["radioduration"]))
        {
            case "permanent":
                duration = null;
                break;
            case "temporary":
                duration = href_list["duration"];
                interval = href_list["intervaltype"];
                if (!Dm.truthy(duration))
                    error_state.Add("Temporary ban was selected but no duration was provided.");
                break;
            default:
                error_state.Add("No duration was selected.");
                break;
        }
        reason = href_list["reason"];
        if (!Dm.truthy(reason))
            error_state.Add("No reason was provided.");
        if (Dm.num(length(reason)) > MAX_REASON_LENGTH)
            error_state.Add(Dm.text("Reason cannot be more than [] characters.", MAX_REASON_LENGTH));
        if (Dm.truthy(href_list["editid"]))
        {
            edit_id = href_list["editid"];
            if (Dm.truthy(href_list["mirroredit"]))
                mirror_edit = true;
            old_key = href_list["oldkey"];
            old_ip = href_list["oldip"];
            old_cid = href_list["oldcid"];
            page = href_list["page"];
            admin_key = href_list["adminkey"];
            if (!Dm.eq(player_key, old_key))
                changes["Key"] = Dm.text("[] to []", old_key, player_key);
            if (!Dm.eq(player_ip, old_ip))
                changes["IP"] = Dm.text("[] to []", old_ip, player_ip);
            if (!Dm.eq(player_cid, old_cid))
                changes["CID"] = Dm.text("[] to []", old_cid, player_cid);
            old_applies = text2num(href_list["oldapplies"]);
            if (!Dm.eq(applies_to_admins ? 1 : 0, old_applies))
                changes["Applies to admins"] = Dm.text("[] to []", old_applies, applies_to_admins ? 1 : 0);
            if (!Dm.eq(duration, href_list["oldduration"]))
                changes["Duration"] = Dm.text("[] MINUTE to [] []", href_list["oldduration"], duration, interval);
            if (!Dm.eq(reason, href_list["oldreason"]))
                changes["Reason"] = Dm.text("[]<br>to<br>[]", href_list["oldreason"], reason);
            if (Dm.num(length(changes)) == 0)
                error_state.Add("No changes were detected.");
            roles_to_ban.Add(Dm.str(href_list["role"]));
        }
        else
        {
            severity = href_list["radioseverity"];
            if (!Dm.truthy(severity))
                error_state.Add("No severity was selected.");
            switch (Dm.str(href_list["radioban"]))
            {
                case "server":
                    roles_to_ban.Add("Server");
                    break;
                case "role":
                {
                    //remove the role banner hidden input values
                    foreach (string group in new[] { "Command", "Security", "Engineering", "Medical", "Science", "Supply", "Silicon", "Abstract", "Service", "Ghost and Other Roles", "Antagonist Positions" })
                        href_list.Remove(group);
                    float delimiter_pos = Dm.num(href_list.Find("roleban_delimiter"));
                    if (Dm.num(length(href_list)) == delimiter_pos)
                        error_state.Add("Role ban was selected but no roles to ban were selected.");
                    else if (delimiter_pos == 0)
                        error_state.Add("roleban_delimiter not found in href. Report this to coders.");
                    else
                    {
                        //remove every list element before and including roleban_delimiter so we have a list of only the roles to ban
                        href_list.Cut(1, delimiter_pos + 1);
                        foreach (object key in Dm.each<object>(href_list)) //flatten into a list of only unique keys
                        {
                            if (!roles_to_ban.Contains(Dm.str(key)))
                                roles_to_ban.Add(Dm.str(key));
                        }
                    }
                    break;
                }
                default:
                    error_state.Add("No ban type was selected.");
                    break;
            }
        }
        if (error_state.Count > 0)
        {
            to_chat(usr, span_danger(Dm.text("Ban not [] because the following errors were present:\n[]", Dm.truthy(edit_id) ? "edited" : "created", string.Join("\n", error_state))), confidential: TRUE);
            return;
        }
        if (Dm.truthy(edit_id))
            await edit_ban(edit_id, player_key, ip_check, player_ip, cid_check, player_cid, use_last_connection, applies_to_admins, duration, interval, reason, mirror_edit, old_key, old_ip, old_cid, old_applies, admin_key, page, changes, roles_to_ban[0] == "Server");
        else
            await create_ban(player_key, ip_check, player_ip, cid_check, player_cid, use_last_connection, applies_to_admins, duration, interval, severity, reason, roles_to_ban);
    }

    // tg: code/modules/admin/sql_ban_system.dm:549
    public virtual async DmTask create_ban(object player_key, bool ip_check, object player_ip, bool cid_check, object player_cid, bool use_last_connection,
        bool applies_to_admins, object duration, object interval, object severity, object reason, List<string> roles_to_ban)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        string player_ckey = ckey(player_key);
        if (Dm.truthy(player_ckey))
        {
            // SELECT byond_key, INET_NTOA(ip), computerid FROM player WHERE ckey = :player_ckey
            BanPlayerRow row = sql.BanPlayer(player_ckey, null);
            if (row == null)
                return;
            if (row.Known)
            {
                player_key = row.Key;
                if (use_last_connection)
                {
                    if (ip_check)
                        player_ip = row.Ip;
                    // cid_check: the player table has no computer id
                }
            }
            else if (!Dm.eq(await tgui_alert(usr, use_last_connection
                ? Dm.text("[]/([]) has not been seen before, unable to use IP and CID from last connection. Are you sure you want to create a ban for them?", player_key, player_ckey)
                : Dm.text("[]/([]) has not been seen before, are you sure you want to create a ban for them?", player_key, player_ckey), "Unknown key", Dm.list("Yes", "No", "Cancel")), "Yes"))
                return;
            // the admin who answered is still allowed to
            if (!Dm.truthy(check_rights(R_BAN)))
                return;
        }
        string admin_ckey = usr.client.ckey;
        if (applies_to_admins && !can_place_additional_admin_ban(admin_ckey))
            return;
        string admin_ip = usr.client.address;
        object num_duration = text2num(duration);
        string interval_text = Dm.str(interval);
        if (!BAN_INTERVALS.Contains(interval_text))
            interval_text = "MINUTE";
        string time_message = Dm.text("[] []", num_duration, interval_text.ToLowerInvariant()); //no DisplayTimeText because our duration is of variable interval type
        if (Dm.num(num_duration) > 1) //pluralize the interval if necessary
            time_message += "s";
        bool is_server_ban = roles_to_ban[0] == "Server";
        string note_reason = Dm.text("Banned from [] [] - []", is_server_ban ? "the server" : " Roles: " + string.Join(", ", roles_to_ban),
            num_duration == null ? "permanently" : "for " + time_message, reason);
        var clients_online = Dm.each<client>(GLOB.clients).ToList();
        var admins_online = clients_online.Where(C => C.holder != null).ToList(); //deadmins aren't included since they wouldn't show up on adminwho
        string who = string.Join(", ", clients_online.Select(C => Dm.str(C.key)));
        string adminwho = string.Join(", ", admins_online.Select(C => Dm.str(C.key)));
        string kn = Dm.str(key_name(usr));
        string kna = Dm.str(key_name_admin(usr));

        var ban = new BanNew(Dm.str(GLOB.round_id), num_duration == null ? null : (double)Dm.num(num_duration), interval_text, applies_to_admins, Dm.str(reason),
            Dm.truthy(player_ckey) ? player_ckey : null, Dm.truthy(player_ip) ? Dm.str(player_ip) : null, admin_ckey, admin_ip, who, adminwho);
        if (!sql.CreateBans(ban, roles_to_ban))
            return;
        string target = ban_target_string(player_key, player_ip, player_cid);
        string msg = Dm.text("has created a [] [][] for [].", num_duration == null ? "permanent" : "temporary " + time_message, applies_to_admins ? "admin " : "",
            is_server_ban ? "server ban" : Dm.text("role ban from [] roles", roles_to_ban.Count), target);
        log_admin_private(Dm.text("[] [][] Reason: []", kn, msg, is_server_ban ? "" : " Roles: " + string.Join(", ", roles_to_ban), reason));
        message_admins(Dm.text("[] [][]\nReason: []", kna, msg, is_server_ban ? "" : " Roles: " + string.Join("\n", roles_to_ban), reason));
        // tg: :629-630  send2adminchat's BAN ALERT for an admin ban (the TGS relay, not ported)
        if (Dm.truthy(player_ckey))
            await create_message("note", player_ckey, admin_ckey, note_reason, null, null, 0, 0, null, 0, severity);

        string banned_from = is_server_ban ? "the server" : I18n.T(Tx.roles, english_list(Dm.list([.. roles_to_ban]), and_text: ", "));
        string lasts = num_duration == null ? null : I18n.T(Notice.ban_duration, num_duration, interval_text.ToLowerInvariant(), Dm.num(num_duration) > 1 ? "s" : "");
        string admin_shown = I18n.Verbatim(usr.client.key);
        string player_ban_notification = ban_notice(applies_to_admins ? I18n.T(Notice.you_have_been_admin_banned_by_from, admin_shown, banned_from) : I18n.T(Notice.you_have_been_banned_by_from, admin_shown, banned_from), reason, lasts, GLOB.round_id);
        string other_ban_notification = ban_notice(I18n.T(Notice.another_player_has_been_banned_by_from, admin_shown, banned_from), reason, lasts, GLOB.round_id);

        notify_all_banned_players(player_ckey, player_ip, player_cid, player_ban_notification, other_ban_notification, is_server_ban, applies_to_admins);

        datum_admin_help linked_ahelp_ticket = admin_ticket_log(player_ckey, Dm.text("[] []", kna, msg));

        if (is_server_ban && linked_ahelp_ticket != null)
            linked_ahelp_ticket.Resolve();
    }

    // tg's hrefs carry the values raw; here each is url-encoded, so a key, address or role holding ';' or '&' cannot add fields to the link
    private static string ban_href_value(object value) => value == null ? "" : url_encode(Dm.str(value));

    // tg: code/modules/admin/sql_ban_system.dm:650
    public virtual void unban_panel(object player_key = null, object admin_key = null, object player_ip = null, object player_cid = null, object page = null)
    {
        page ??= 0;
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        string search_keys = Dm.text("unbankey=[];unbanadminkey=[];unbanip=[]", ban_href_value(player_key), ban_href_value(admin_key), ban_href_value(player_ip));
        string Field(string field, string label, object value)
            => Dm.text("[]:<a href='byond://?_src_=holder;[];unbanpanelfield=[];[]'>[]</a> ", label, HrefToken(), field, search_keys, Dm.truthy(value) ? value : "(any)");
        var output = new List<string> { "<div class='searchbar'>" };
        // DEVIATION(DV1370): tg's search form is a link per field, each a prompt that searches again
        output.Add(Field("key", "Key", player_key) + Field("adminkey", "Admin Key", admin_key) + Field("ip", "IP", player_ip));
        output.Add("</div><div class='main'><hr>");
        if (Dm.truthy(player_key) || Dm.truthy(admin_key) || Dm.truthy(player_ip) || Dm.truthy(player_cid))
        {
            const int bansperpage = 10;
            int page_number = (int)Math.Clamp(Dm.num(text2num(page)), 0, 100000);
            var search = new BanSearch(Dm.truthy(player_key) ? ckey(player_key) : null, Dm.truthy(admin_key) ? ckey(admin_key) : null,
                Dm.truthy(player_ip) ? Dm.str(player_ip) : null);
            long? bancount = sql.CountBans(search);
            if (bancount == null)
                return;
            if (bancount > bansperpage)
            {
                output.Add("<b>Page: </b>");
                int pagecount = 1;
                var pagelist = new List<string>();
                for (long left = bancount.Value; left > 0; left -= bansperpage)
                {
                    pagelist.Add(Dm.text("<a href='byond://?_src_=holder;[];unbanpagecount=[];[]'>[]</a>", HrefToken(), pagecount - 1, search_keys,
                        pagecount - 1 == page_number ? Dm.text("<b>\\[[]\\]</b>", pagecount) : Dm.text("\\[[]\\]", pagecount)));
                    pagecount++;
                }
                output.Add(string.Join(" | ", pagelist));
            }
            List<BanPanelRow> rows = sql.SearchBans(search, bansperpage * page_number, bansperpage);
            if (rows == null)
                return;
            foreach (BanPanelRow b in rows)
            {
                string target = ban_target_string(b.Key, b.Ip, null);
                string applies = b.AppliesToAdmins ? "1" : "0";
                output.Add(Dm.text("<div class='banbox'><div class='header []'><b>[]</b>[] banned by <b>[]</b> from <b>[]</b> on <b>[]</b> during round <b>#[]</b>.<br>",
                    b.UnbannedTime != null ? "unbanned" : "banned", target, b.AppliesToAdmins ? " <b>ADMIN</b>" : "", b.AdminKey, b.Role, b.BanTime, b.RoundId));
                if (b.ExpirationTime == null)
                    output.Add("<b>Permanent ban</b>.");
                else
                    output.Add(Dm.text("Duration of <b>[]</b>, <b>[]</b> on <b>[]</b>.", DisplayTimeText((b.Duration ?? 0) * 600), b.Expired ? "expired" : "expires", b.ExpirationTime));
                if (b.UnbannedTime != null)
                    output.Add(Dm.text("<br>Unbanned by <b>[]</b> on <b>[]</b> during round <b>#[]</b>.", b.UnbannedKey, b.UnbannedTime, b.UnbannedRoundId));
                output.Add(Dm.text("</div><div class='container'><div class='reason'>[]</div><div class='edit'>", b.Reason));
                string Row(string prefix) => Dm.text("[]key=[];[]adminkey=[];[]ip=[];[]role=[];[]page=[]", prefix, ban_href_value(b.Key), prefix,
                    ban_href_value(b.AdminKey), prefix, ban_href_value(b.Ip), prefix, ban_href_value(b.Role), prefix, page_number);
                string un_or_reban_href = b.UnbannedTime != null
                    ? Dm.text("<a href='byond://?_src_=holder;[];rebanid=[];applies_to_admins=[];[]'>Reban</a>", HrefToken(), b.Id, applies, Row("reban"))
                    : Dm.text("<a href='byond://?_src_=holder;[];unbanid=[];[]'>Unban</a>", HrefToken(), b.Id, Row("unban"));
                output.Add(Dm.text("<a href='byond://?_src_=holder;[];editbanid=[];editbankey=[];editbanip=[];editbanrole=[];editbanduration=[];editbanadmins=[];editbanreason=[];editbanpage=[];editbanadminkey=[]'>Edit</a><br>[]",
                    HrefToken(), b.Id, ban_href_value(b.Key), ban_href_value(b.Ip), ban_href_value(b.Role), b.Duration, applies, ban_href_value(b.Reason), page_number,
                    ban_href_value(b.AdminKey), un_or_reban_href));
                if (b.Edited)
                    output.Add(Dm.text("<br><a href='byond://?_src_=holder;[];unbanlog=[]'>Edit log</a>", HrefToken(), b.Id));
                output.Add("</div></div></div>");
            }
            output.Add("</div>");
        }
        var unban_panel_window = Dm.@new<datum_browser>(usr, "unbanpanel", "Unbanning Panel", 850, 600);
        unban_panel_window.set_content(string.Concat(output));
        unban_panel_window.open();
    }

    // A search field of the unbanning panel: the admin types its value and the panel searches again.
    public virtual async DmTask unban_panel_field(DmList href_list)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        string field = Dm.str(href_list["unbanpanelfield"]);
        if (field is not ("key" or "adminkey" or "ip"))
            return;
        string current = Dm.str(href_list[field switch { "key" => "unbankey", "adminkey" => "unbanadminkey", _ => "unbanip" }]);
        object entered = await tgui_input_text(usr, field switch { "key" => "Key", "adminkey" => "Admin Key", _ => "IP" }, "Unbanning Panel", current, 64, encode: FALSE);
        if (entered == null || !Dm.truthy(check_rights(R_BAN)))
            return;
        unban_panel(field == "key" ? entered : href_list["unbankey"], field == "adminkey" ? entered : href_list["unbanadminkey"],
            field == "ip" ? entered : href_list["unbanip"], null);
    }

    // tg: code/modules/admin/sql_ban_system.dm:798
    public virtual async DmTask unban(object ban_id, object player_key, object player_ip, object player_cid, object role, object page, object admin_key)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        if (!long.TryParse(Dm.str(ban_id), NumberStyles.None, CultureInfo.InvariantCulture, out long id))
            return;
        string target = ban_target_string(player_key, player_ip, player_cid);
        // Make sure the only input that doesn't early return is "Yes" - This is the only situation in which we want the unban to proceed.
        if (!Dm.eq(await tgui_alert(usr, Dm.text("Please confirm unban of [] from [].", target, role), "Unban confirmation", Dm.list("Yes", "No")), "Yes"))
            return;
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        string kn = Dm.str(key_name(usr));
        string kna = Dm.str(key_name_admin(usr));
        string change_message = Dm.text("[] unbanned [] from [] on [] during round #[]<hr>", usr.client.key, target, role, ISOtime(), GLOB.round_id);
        if (!sql.LiftBan(id, usr.client.ckey, usr.client.address, Dm.str(GLOB.round_id), change_message))
            return;
        log_admin_private(Dm.text("[] has unbanned [] from [].", kn, target, role));
        message_admins(Dm.text("[] has unbanned [] from [].", kna, target, role));
        // tg indexes the directory by the key; it is keyed by ckey
        client C = Dm.truthy(player_key) ? GLOB.directory[ckey(player_key)] as client : null;
        if (C != null)
        {
            build_ban_cache(C);
            to_chat(C, span_boldannounce(I18n.T(Notice.has_removed_a_ban_for_your_key, I18n.Verbatim(usr.client.key), role)), confidential: TRUE);
        }
        foreach (client i in Dm.each<client>(GLOB.clients))
        {
            if (i == C)
                continue;
            if (Dm.truthy(player_ip) && Dm.eq(i.address, player_ip) || Dm.truthy(player_cid) && Dm.eq(i.computer_id, player_cid))
            {
                build_ban_cache(i);
                to_chat(i, span_boldannounce(I18n.T(Notice.has_removed_a_ban_for_your_ip, I18n.Verbatim(usr.client.key), role)), confidential: TRUE);
            }
        }
        unban_panel(player_key, admin_key, player_ip, player_cid, page);
    }

    /// Sometimes an admin did not intend to unban a player. This proc undoes an unbanning operation by setting the unbanned_ keys in the DB back to null.
    // tg: code/modules/admin/sql_ban_system.dm:838
    public virtual async DmTask reban(object ban_id, object applies_to_admins, object player_key, object player_ip, object player_cid, object role, object page, object admin_key)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        if (!long.TryParse(Dm.str(ban_id), NumberStyles.None, CultureInfo.InvariantCulture, out long id))
            return;

        string target = ban_target_string(player_key, player_ip, player_cid);
        // Make sure the only input that doesn't early return is "Yes" - This is the only situation in which we want the unban to proceed.
        if (!Dm.eq(await tgui_alert(usr, Dm.text("Please confirm undoing of unban of [] from [].", target, role), "Reban confirmation", Dm.list("Yes", "No")), "Yes"))
            return;
        if (!Dm.truthy(check_rights(R_BAN)))
            return;

        bool admin_ban = Dm.truthy(text2num(applies_to_admins));
        if (admin_ban && !can_place_additional_admin_ban(usr.client.ckey))
            return;

        string kn = Dm.str(key_name(usr));
        string kna = Dm.str(key_name_admin(usr));
        string change_message = Dm.text("[] re-activated ban of [] from [] on [] during round #[]<hr>", usr.client.key, target, role, ISOtime(), GLOB.round_id);
        if (!sql.Reban(id, change_message))
            return;
        log_admin_private(Dm.text("[] has rebanned [] from [].", kn, target, role));
        message_admins(Dm.text("[] has rebanned [] from [].", kna, target, role));

        string banned_player_message = span_boldannounce(I18n.T(Notice.has_reactivated_a_ban_for_your_key, I18n.Verbatim(usr.client.key), role));
        string banned_other_message = span_boldannounce(I18n.T(Notice.has_reactivated_a_ban_for_your_ip, I18n.Verbatim(usr.client.key), role));
        bool kick_banned_players = Dm.eq(role, "Server");

        notify_all_banned_players(ckey(player_key), player_ip, player_cid, banned_player_message, banned_other_message, kick_banned_players, admin_ban);
        unban_panel(player_key, admin_key, player_ip, player_cid, page);
    }

    // tg: code/modules/admin/sql_ban_system.dm:880
    public virtual async DmTask edit_ban(object ban_id, object player_key, bool ip_check, object player_ip, bool cid_check, object player_cid, bool use_last_connection,
        bool applies_to_admins, object duration, object interval, object reason, bool mirror_edit, object old_key, object old_ip, object old_cid, object old_applies,
        object admin_key, object page, DmList changes, bool is_server_ban)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        if (!long.TryParse(Dm.str(ban_id), NumberStyles.None, CultureInfo.InvariantCulture, out long id))
            return;
        string player_ckey = ckey(player_key);
        string bantime = null;
        if (Dm.truthy(player_ckey))
        {
            BanPlayerRow row = sql.BanPlayer(player_ckey, id);
            if (row == null)
                return;
            if (row.Known)
            {
                player_key = row.Key;
                bantime = row.BanTime;
                if (use_last_connection && ip_check)
                    player_ip = row.Ip;
            }
            else if (!Dm.eq(await tgui_alert(usr, use_last_connection
                ? Dm.text("[]/([]) has not been seen before, unable to use IP and CID from last connection. Are you sure you want to edit a ban for them?", player_key, player_ckey)
                : Dm.text("[]/([]) has not been seen before, are you sure you want to edit a ban for them?", player_key, player_ckey), "Unknown key", Dm.list("Yes", "No", "Cancel")), "Yes"))
                return;
            if (!Dm.truthy(check_rights(R_BAN)))
                return;
        }

        if (applies_to_admins && !Dm.eq(applies_to_admins ? 1 : 0, old_applies) && !can_place_additional_admin_ban(usr.client.ckey))
            return;

        string interval_text = Dm.str(interval);
        if (!BAN_INTERVALS.Contains(interval_text))
            interval_text = "MINUTE";

        var changes_text = new List<string>();
        var changes_keys = new List<string>();
        foreach (object i in Dm.each<object>(changes))
        {
            changes_text.Add(Dm.text("[]: []", i, changes[i]));
            changes_keys.Add(Dm.str(i));
        }
        string change_message = Dm.text("[] edited the following []<hr>", usr.client.key, string.Join(", ", changes_text));

        object num_duration = Dm.truthy(duration) ? text2num(duration) : null;
        var edit = new BanEdit(id, mirror_edit, num_duration == null ? null : (double)Dm.num(num_duration), interval_text, applies_to_admins, Dm.str(reason),
            Dm.truthy(player_ckey) ? player_ckey : null, Dm.truthy(player_ip) ? Dm.str(player_ip) : null, change_message, bantime,
            Dm.truthy(old_key) ? ckey(old_key) : null, Dm.truthy(old_ip) ? Dm.str(old_ip) : null);
        if (!sql.EditBans(edit))
            return;

        string changes_keys_text = string.Join(", ", changes_keys);
        string kn = Dm.str(key_name(usr));
        string kna = Dm.str(key_name_admin(usr));
        string whose = Dm.truthy(old_key) ? Dm.str(old_key) : Dm.text("[]-[]", old_ip, old_cid);
        log_admin_private(Dm.text("[] has edited the [] of a ban for [].", kn, changes_keys_text, whose)); //if a ban doesn't have a key it must have an ip and/or a cid to have reached this point normally
        message_admins(Dm.text("[] has edited the [] of a ban for [].", kna, changes_keys_text, whose));
        // tg: :973-974  send2adminchat's BAN ALERT when the ban's admin flag changed (the TGS relay, not ported)

        string player_edit_message = span_boldannounce(I18n.T(Notice.has_edited_a_ban_for_your_key, I18n.Verbatim(usr.client.key), changes_keys_text));
        string other_edit_message = span_boldannounce(I18n.T(Notice.has_edited_a_ban_for_your_ip, I18n.Verbatim(usr.client.key), changes_keys_text));

        bool kick_banned_players = is_server_ban && (Dm.truthy(changes["Key"]) || Dm.truthy(changes["IP"]) || Dm.truthy(changes["CID"]));

        notify_all_banned_players(player_ckey, player_ip, player_cid, player_edit_message, other_edit_message, kick_banned_players, applies_to_admins);

        unban_panel(player_key, null, null, null, page);
    }

    // tg: code/modules/admin/sql_ban_system.dm:993
    public virtual void ban_log(object ban_id = null)
    {
        if (!Dm.truthy(check_rights(R_BAN)))
            return;
        IAdminSql sql = admin_sql();
        if (sql == null)
        {
            to_chat(usr, span_danger("Failed to establish database connection."), confidential: TRUE);
            return;
        }
        if (!long.TryParse(Dm.str(ban_id), NumberStyles.None, CultureInfo.InvariantCulture, out long id))
            return;
        if (sql.BanEdits(id) is string edits)
        {
            var edit_log = Dm.@new<datum_browser>(usr, "baneditlog", "Ban edit log");
            edit_log.set_content(edits);
            edit_log.open();
        }
    }

    // tg: code/modules/admin/sql_ban_system.dm:1012
    public static string ban_target_string(object player_key, object player_ip, object player_cid)
    {
        if (Dm.truthy(player_key))
            return Dm.str(player_key);
        return Dm.text("[]/[]", Dm.truthy(player_ip) ? player_ip : "NULL", Dm.truthy(player_cid) ? player_cid : "NULL");
    }

    /**
     * Checks if the admin can place an additional admin ban.
     *
     * Returns FALSE if the query fails to execute.
     * Returns FALSE and notifies the admin in chat if they are at their max number of admin bans already.
     * Returns TRUE if an admin can place an additional admin ban.
     */
    // tg: code/modules/admin/sql_ban_system.dm:1037
    public virtual bool can_place_additional_admin_ban(object admin_ckey)
    {
        long? adminban_count = admin_sql()?.AdminBanCount(Dm.str(admin_ckey)); //count distinct bantime to treat rolebans made at the same time as one ban
        if (adminban_count == null)
            return false;
        int max_adminbans = MAX_ADMINBANS_PER_ADMIN;
        //edit rights are a more effective way to check hierarchical rank since many non-headmins have R_PERMISSIONS now
        if (Dm.truthy(check_rights(R_PERMISSIONS, show_msg: FALSE)) && ((int)Dm.num(can_edit_rights_flags()) & R_EVERYTHING) == R_EVERYTHING)
            max_adminbans = MAX_ADMINBANS_PER_HEADMIN;
        if (adminban_count >= max_adminbans)
        {
            to_chat(usr, span_danger(Dm.text("You've already logged [] admin ban(s) or more. Do not abuse this function!", max_adminbans)), confidential: TRUE);
            return false;
        }
        return true;
    }

    /// <summary>
    /// What a banned player is told: <paramref name="banned"/>, a text that says by whom and from what, then why, for how long (null: for good) and in which round.
    /// The chat translates a message by its elements, so what stands in one of them is one text.
    /// </summary>
    public static string ban_notice(string banned, object reason, string lasts, object round_id)
        => span_boldannounce(Dm.text("[]</span><br>[]", I18n.T(Notice.banned_and_why, banned, I18n.Verbatim(Dm.str(reason))),
            span_danger(lasts == null ? I18n.T(Notice.this_ban_is_permanent_the_round_id, round_id) : I18n.T(Notice.this_ban_is_temporary_the_round_id, lasts, round_id))));

    /// <summary><paramref name="message"/>, a <see cref="ban_notice"/>, with where the ban can be appealed under it.</summary>
    public static string ban_notice_with_appeal(string message)
        => span_boldannounce(Dm.text("[]<br><span class='danger'>[]", message, I18n.T(Notice.to_appeal_this_ban_go_to, config.Get(typeof(datum_config_entry_string_banappeals)) ?? I18n.T(Notice.no_ban_appeal_url_set))));

    /**
     * Notifies all banned players about their ban and gives them a link to appeal from the config. If it was a server ban, it also kicks them.
     *
     * If the banned player's ckey has a linked client on the server, it notifies them of the ban details and kicks them if it was a server ban.
     * If there is anyone else sharing the banned player's IP or CID, it notifies them of the ban details and kicks them if it was a server ban.
     *
     * Builds the ban cache for every client impacted by the ban.
     */
    // tg: code/modules/admin/sql_ban_system.dm:1079
    public virtual void notify_all_banned_players(object banned_player_ckey, object banned_player_ip, object banned_player_cid, string banned_player_message,
        string banned_other_message, bool kick_banned_players, bool applies_to_admins)
    {
        client player_client = Dm.truthy(banned_player_ckey) ? GLOB.directory[banned_player_ckey] as client : null;

        string kick_text = I18n.Kept(Tx.you_have_been_banned_by_from_the, I18n.Verbatim(usr?.client?.key));

        bool is_admin = false;
        if (player_client != null)
        {
            build_ban_cache(player_client);
            to_chat(player_client, ban_notice_with_appeal(banned_player_message), confidential: TRUE);
            if (GLOB.admin_datums[player_client.ckey] != null || Dm.truthy(GLOB.deadmins[player_client.ckey]))
                is_admin = true;
            if (kick_banned_players && (!is_admin || applies_to_admins))
            {
                ClientSeam.NotifyClientBanned(player_client, kick_text);
                qdel(player_client);
            }
        }

        foreach (client other_player_client in Dm.each<client>(GLOB.clients))
        {
            if (other_player_client == player_client)
                continue;
            // tg compares even an empty address or computer id: a client without one would match a ban without one
            if (Dm.truthy(banned_player_ip) && Dm.eq(other_player_client.address, banned_player_ip)
                || Dm.truthy(banned_player_cid) && Dm.eq(other_player_client.computer_id, banned_player_cid))
            {
                build_ban_cache(other_player_client);
                to_chat(other_player_client, ban_notice_with_appeal(banned_other_message), confidential: TRUE);
                if (GLOB.admin_datums[other_player_client.ckey] != null || Dm.truthy(GLOB.deadmins[other_player_client.ckey]))
                    is_admin = true;
                if (kick_banned_players && (!is_admin || applies_to_admins))
                {
                    ClientSeam.NotifyClientBanned(other_player_client, kick_text);
                    qdel(other_player_client);
                }
            }
        }
    }
}
