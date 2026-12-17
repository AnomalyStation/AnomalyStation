// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/admin_ranks.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Generic;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The admin ranks and admins of tg's text files (config/admin_ranks.txt, config/admins.txt, which the host writes into the world's file
// seam) and of the database's admin and admin_ranks tables (the host's database, AdminSqlSeam; SQL is rules 13), loaded as tg's SQL system
// does when ADMIN_LEGACY_SYSTEM is off. DEVIATION(DV193): the admins backup json (save_admin_backup, the load from it when the database
// fails) is not ported: the host's database is a local file. The admin proc call guards (IsAdminAdvancedProcCall) stay (the proc call
// verbs are in callproc.cs).

public partial class datum_controller_global_vars
{
    // tg: code/modules/admin/admin_ranks.dm:1  GLOBAL_LIST_EMPTY(admin_ranks) //list of all admin_rank datums
    public DmList admin_ranks;

    // tg: code/modules/admin/admin_ranks.dm:1
    public void InitGlobaladmin_ranks__d0()
    {
        admin_ranks = Dm.list();
        Dm.append(ref gvars_datum_init_order, "admin_ranks");
    }

    // tg: code/modules/admin/admin_ranks.dm:2  GLOBAL_PROTECT(admin_ranks)
    public virtual void InitGlobaladmin_ranks()
    {
        InitGlobaladmin_ranks__d0();
        gvars_datum_protected_varlist["admin_ranks"] = TRUE;
    }

    // tg: code/modules/admin/admin_ranks.dm:4  GLOBAL_LIST_EMPTY(protected_ranks) //admin ranks loaded from txt
    public DmList protected_ranks;

    // tg: code/modules/admin/admin_ranks.dm:4
    public void InitGlobalprotected_ranks__d0()
    {
        protected_ranks = Dm.list();
        Dm.append(ref gvars_datum_init_order, "protected_ranks");
    }

    // tg: code/modules/admin/admin_ranks.dm:5  GLOBAL_PROTECT(protected_ranks)
    public virtual void InitGlobalprotected_ranks()
    {
        InitGlobalprotected_ranks__d0();
        gvars_datum_protected_varlist["protected_ranks"] = TRUE;
    }
}

// tg: code/modules/admin/admin_ranks.dm:7
[DmPath("/datum/admin_rank")]
public partial class datum_admin_rank : datum
{
    /// Rank name, key'd to the db
    public string name = "NoRank";
    /// Rank source, see RANK_SOURCE_TXT and friends
    public object source = null;
    /// Our functional rights, these are what we actually use in game
    public float rights = R_DEFAULT;
    /// Rights we're allowed to use, pre filtering
    public float include_rights = NONE;
    /// These are the rights of include_rights we aren't allowed to use. Frankly I have no idea why this exists
    public float exclude_rights = NONE;
    /// Rights we're allowed to edit on other folks, impact of this is dependent on R_PERMISSIONS and R_DBRANKS
    public float can_edit_rights = NONE;

    // tg: code/modules/admin/admin_ranks.dm:21
    public override async DmTask New(params object[] __extra)
    {
        object init_name = __extra.Length > 0 ? __extra[0] : null;
        object init_source = __extra.Length > 1 ? __extra[1] : null;
        object init_rights = __extra.Length > 2 ? __extra[2] : null;
        object init_exclude_rights = __extra.Length > 3 ? __extra[3] : null;
        object init_edit_rights = __extra.Length > 4 ? __extra[4] : null;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            alert_to_permissions_elevation_attempt(usr);
            if (Dm.eq(name, "NoRank")) //only del if this is a true creation (and not just a New() proc call), other wise trialmins/coders could abuse this to deadmin other admins
            {
                _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), this), 0, file: "code/modules/admin/admin_ranks.dm", line: 25); // QDEL_IN(src, 0), inline (rules 11.1 (f))
                throw Dm.CRASH("Admin proc call creation of admin datum", "code/modules/admin/admin_ranks.dm", 26);
            }
            return;
        }
        name = init_name as string;
        source = init_source;
        if (!Dm.truthy(source))
        {
            qdel(this);
            throw Dm.CRASH("Admin rank created without a source.", "code/modules/admin/admin_ranks.dm", 32);
        }
        if (!Dm.truthy(name))
        {
            qdel(this);
            throw Dm.CRASH("Admin rank created without name.", "code/modules/admin/admin_ranks.dm", 35);
        }
        if (Dm.truthy(init_rights))
            rights = Dm.num(init_rights);
        include_rights = rights;
        if (Dm.truthy(init_exclude_rights))
        {
            exclude_rights = Dm.num(init_exclude_rights);
            rights = (int)rights & ~(int)exclude_rights;
        }
        if (Dm.truthy(init_edit_rights))
            can_edit_rights = Dm.num(init_edit_rights);
    }

    // tg: code/modules/admin/admin_ranks.dm:45
    public override object Destroy(float? force = null)
    {
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            alert_to_permissions_elevation_attempt(usr);
            return QDEL_HINT_LETMELIVE;
        }
        return base.Destroy(force);
    }

    // Adds/removes rights to this admin_rank
    // tg: code/modules/admin/admin_ranks.dm:63
    public virtual void process_keyword(object group = null, object group_count = null, datum_admin_rank previous_rank = null)
    {
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            alert_to_permissions_elevation_attempt(usr);
            return;
        }
        DmList keywords = splittext(group, " ");
        int flag = 0;
        foreach (object k in Dm.each(keywords))
        {
            switch (k as string)
            {
                case "BUILD": flag = R_BUILD; break;
                case "ADMIN": flag = R_ADMIN; break;
                case "BAN": flag = R_BAN; break;
                case "FUN": flag = R_FUN; break;
                case "SERVER": flag = R_SERVER; break;
                case "DEBUG": flag = R_DEBUG; break;
                case "PERMISSIONS": flag = R_PERMISSIONS; break;
                case "POSSESS": flag = R_POSSESS; break;
                case "STEALTH": flag = R_STEALTH; break;
                case "POLL": flag = R_POLL; break;
                case "VAREDIT": flag = R_VAREDIT; break;
                case "EVERYTHING": flag = R_EVERYTHING; break;
                case "SOUND": flag = R_SOUND; break;
                case "SPAWN": flag = R_SPAWN; break;
                case "AUTOADMIN": flag = R_AUTOADMIN; break;
                case "DBRANKS": flag = R_DBRANKS; break;
                case "@":
                    if (previous_rank != null)
                    {
                        switch ((int)Dm.num(group_count))
                        {
                            case 1: flag = (int)previous_rank.include_rights; break;
                            case 2: flag = (int)previous_rank.exclude_rights; break;
                            case 3: flag = (int)previous_rank.can_edit_rights; break;
                        }
                    }
                    else
                    {
                        continue;
                    }
                    break;
            }
            switch ((int)Dm.num(group_count))
            {
                case 1:
                    rights = (int)rights | flag;
                    include_rights = (int)include_rights | flag;
                    break;
                case 2:
                    rights = (int)rights & ~flag;
                    exclude_rights = (int)exclude_rights | flag;
                    break;
                case 3:
                    can_edit_rights = (int)can_edit_rights | flag;
                    break;
            }
        }
    }
}

public partial class datum_admin_rank
{
    // tg: code/modules/admin/admin_ranks.dm:124
    public virtual object pretty_print_source()
    {
        switch (source)
        {
            case RANK_SOURCE_LOCAL:
                return "Localhost";
            case RANK_SOURCE_TXT:
                return "admin_ranks.txt";
            case RANK_SOURCE_DB:
                return "Database";
            case RANK_SOURCE_BACKUP:
                return "Backup JSON";
            case RANK_SOURCE_TEMPORARY:
                return "Temporary";
        }
        return null;
    }
}

public static partial class GlobalProcs
{
    /// Loads admin ranks.
    ///	Return a list containing the backup data if they were loaded from the database backup json
    // tg: code/modules/admin/admin_ranks.dm:139
    public static object load_admin_ranks(object dbfail = null, object no_update = null)
    {
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Admin Reload blocked: Advanced ProcCall detected."), confidential: TRUE);
            return null;
        }
        GLOB.admin_ranks.Cut();
        GLOB.protected_ranks.Cut();
        //load text from file and process each entry
        string ranks_text = file2text(Dm.text("[]/admin_ranks.txt", config.directory));
        datum_admin_rank previous_rank = null;
        regex admin_ranks_regex = Dm.@new<regex>(@"^Name\s*=\s*(.+?)\s*\n+Include\s*=\s*([\l @]*?)\s*\n+Exclude\s*=\s*([\l @]*?)\s*\n+Edit\s*=\s*([\l @]*?)\s*\n*$", "gm");
        while (Dm.truthy(admin_ranks_regex.Find(ranks_text)))
        {
            var txt_rank = Dm.@new<datum_admin_rank>(admin_ranks_regex.group[1], RANK_SOURCE_TXT);
            if (QDELETED(txt_rank))
                continue;
            int count = 1;
            foreach (object i in Dm.each(Dm.sub(admin_ranks_regex.group, admin_ranks_regex.group[1])))
            {
                if (Dm.truthy(i))
                    txt_rank.process_keyword(i, count, previous_rank);
                count++;
            }
            Dm.append(ref GLOB.admin_ranks, txt_rank);
            Dm.append(ref GLOB.protected_ranks, txt_rank);
            previous_rank = txt_rank;
        }
        if (sql_admin_system() && !Dm.truthy(dbfail))
        {
            if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_load_legacy_ranks_only))))
            {
                if (!Dm.truthy(no_update))
                    sync_ranks_with_db();
            }
            else
            {
                List<AdminRankRow> query_load_admin_ranks = admin_sql()?.AdminRanks();
                if (query_load_admin_ranks == null)
                {
                    message_admins("Error loading admin ranks from database. Loading from backup.");
                    log_sql("Error loading admin ranks from database. Loading from backup.");
                    dbfail = TRUE;
                }
                else
                {
                    foreach (AdminRankRow row in query_load_admin_ranks)
                    {
                        bool skip = false;
                        foreach (datum_admin_rank R in Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks))
                        {
                            if (Dm.eq(R.name, row.Rank)) //this rank was already loaded from txt override
                            {
                                skip = true;
                                break;
                            }
                        }
                        if (skip)
                            continue;
                        var db_rank = Dm.@new<datum_admin_rank>(row.Rank, RANK_SOURCE_DB, (float)row.Flags, (float)row.ExcludeFlags, (float)row.CanEditFlags);
                        if (QDELETED(db_rank))
                            continue;
                        Dm.append(ref GLOB.admin_ranks, db_rank);
                    }
                }
            }
        }
        // tg: :189-206  the ranks of the admins backup json when the database failed (DV193: no backup)
        if (Dm.truthy(dbfail))
        {
            log_world("Unable to locate admins backup file.");
            return FALSE;
        }
        return null;
    }

    /// Converts a rank name (such as "Coder+Moth") into a list of /datum/admin_rank
    // tg: code/modules/admin/admin_ranks.dm:219
    public static DmList ranks_from_rank_name(object rank_name = null)
    {
        DmList rank_names = splittext(rank_name, "+");
        DmList ranks = Dm.list();

        foreach (datum_admin_rank rank in Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks))
        {
            if (Dm.@in(rank.name, rank_names))
            {
                Dm.remove(ref rank_names, rank.name);
                Dm.append(ref ranks, rank);

                if (rank_names.len == 0)
                    break;
            }
        }

        if (rank_names.len > 0)
            log_config(Dm.text("Admin rank names were invalid: []", jointext(ranks, ", ")));

        return ranks;
    }

    /// Takes a list of rank names and joins them with +
    // tg: code/modules/admin/admin_ranks.dm:237
    public static object join_admin_ranks(DmList ranks = null)
    {
        DmList names = Dm.list();

        foreach (datum_admin_rank rank in Dm.each_cast<datum_admin_rank>(ranks))
            Dm.append(ref names, rank.name);

        return jointext(names, "+");
    }

    /// (Re)Loads the admin list.
    /// returns TRUE if database admins had to be loaded from the backup json
    // tg: code/modules/admin/admin_ranks.dm:247
    public static object load_admins(object no_update = null, object initial = null)
    {
        initial ??= FALSE;
        if (!Dm.truthy(initial))
        {
            if (!Dm.truthy(Waiting.NoSleep(config.PreConfigReload()))) // no sleep: its only wait is tgstation-server's event (not ported)
                return null;
        }

        object dbfail = null;
        // tg: :253-256  the database's failure to connect: the host's database is a local file, open whenever there is one; a world without
        // one (a replay's has the logged answers) loads as tg's legacy system does
        bool sql_admins = sql_admin_system();
        //clear the datums references
        GLOB.admin_datums.Cut();
        foreach (client C in Dm.each_cast<client>(GLOB.admins))
        {
            C.remove_admin_verbs();
            C.holder = null;
        }
        GLOB.admins.Cut();
        GLOB.protected_admins.Cut();
        GLOB.deadmins.Cut();
        object backup_file_json = load_admin_ranks(dbfail, no_update);
        dbfail = backup_file_json != null; // FALSE when the ranks' load failed: there is no backup json (DV193)
        //Clear profile access
        // tg: :267-268  world.SetConfig("APP/admin", A, null): BYOND's profiler access (not ported)
        DmList rank_names = Dm.list();
        foreach (datum_admin_rank R in Dm.each_cast<datum_admin_rank>(GLOB.admin_ranks))
            rank_names[R.name] = R;
        //ckeys listed in admins.txt are always made admins before sql loading is attempted
        string admins_text = file2text(Dm.text("[]/admins.txt", config.directory));
        regex admins_regex = Dm.@new<regex>(@"^(?!#)(.+?)\s+=\s+(.+)", "gm");

        while (Dm.truthy(admins_regex.Find(admins_text)))
        {
            object admin_key = admins_regex.group[1];
            object admin_rank = admins_regex.group[2];
            Dm.@new<datum_admins>(ranks_from_rank_name(admin_rank), ckey(admin_key), FALSE, TRUE);
        }

        if (sql_admins && !Dm.truthy(dbfail))
        {
            List<AdminRow> query_load_admins = admin_sql().Admins();
            if (query_load_admins == null)
            {
                message_admins("Error loading admins from database. Loading from backup.");
                log_sql("Error loading admins from database. Loading from backup.");
                dbfail = 1;
            }
            else
            {
                foreach (AdminRow row in query_load_admins)
                {
                    string admin_ckey = ckey(row.Ckey);
                    object admin_rank = row.Rank;
                    object admin_feedback = row.Feedback;
                    bool skip = false;

                    DmList admin_ranks = ranks_from_rank_name(admin_rank);

                    if (admin_ranks.len == 0)
                    {
                        message_admins(Dm.text("[] loaded with invalid admin rank [].", admin_ckey, admin_rank));
                        skip = true;
                    }
                    if (Dm.truthy(GLOB.admin_datums[admin_ckey]) || Dm.truthy(GLOB.deadmins[admin_ckey]))
                        skip = true;
                    if (!skip)
                    {
                        var admin_holder = Dm.@new<datum_admins>(admin_ranks, admin_ckey);
                        admin_holder.cached_feedback_link = Dm.truthy(admin_feedback) ? admin_feedback : NO_FEEDBACK_LINK;
                    }
                }
            }
            if (!Dm.truthy(no_update))
            {
                // tg: :308  save_admin_backup(): the admins backup json (DV193)
                sync_admins_with_db();
            }
        }
        // tg: :311-329  the admins of the backup json when the database failed (DV193: no backup)
        return dbfail;
    }

    // tg's SQL admin system: ADMIN_LEGACY_SYSTEM off, and a database to keep the admins in
    public static bool sql_admin_system() => !Dm.truthy(config.Get(typeof(datum_config_entry_flag_admin_legacy_system))) && admin_sql() != null;

    // tg: code/modules/admin/admin_ranks.dm:337
    // The MassInsert of the text ranks happens in sync_admins_with_db's one transaction (SyncAdmins); this call alone mirrors them too.
    // update_everything_flag_in_db (:351) is not needed: the host's columns hold R_EVERYTHING as it is (tg's works around MySQL's).
    public static void sync_ranks_with_db()
    {
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Admin rank DB Sync blocked: Advanced ProcCall detected."), confidential: TRUE);
            return;
        }
        admin_sql()?.SyncAdmins(protected_rank_rows(), []);
    }

    private static List<AdminRankRow> protected_rank_rows()
    {
        var sql_ranks = new List<AdminRankRow>();
        foreach (datum_admin_rank R in Dm.each_cast<datum_admin_rank>(GLOB.protected_ranks))
            sql_ranks.Add(new AdminRankRow(Dm.str(R.name), (long)R.include_rights, (long)R.exclude_rights, (long)R.can_edit_rights));
        return sql_ranks;
    }

    // tg: code/modules/admin/admin_ranks.dm:384
    public static void sync_admins_with_db()
    {
        if (Dm.truthy(IsAdminAdvancedProcCall()))
        {
            to_chat(usr, span_adminprefix("Admin rank DB Sync blocked: Advanced ProcCall detected."));
            return;
        }

        if (!sql_admin_system()) //we're already using legacy system so there's nothing to save
            return;
        var sql_admins = new List<(string, string)>();
        foreach (object holder_ckey in Dm.each(GLOB.protected_admins))
        {
            var holder = GLOB.protected_admins[holder_ckey] as datum_admins;
            if (holder != null)
                sql_admins.Add((Dm.str(holder.target), Dm.str(holder.rank_names())));
        }
        admin_sql().SyncAdmins(protected_rank_rows(), sql_admins);
    }
}

public partial class datum_admin_rank
{
    // tg: code/modules/admin/admin_ranks.dm:51
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        await DmTask.CompletedTask;
        return FALSE;
    }

    // tg: code/modules/admin/admin_ranks.dm:54
    public override object allow_mark_datum()
    {
        alert_to_permissions_elevation_attempt(usr);
        return FALSE;
    }

    // tg: code/modules/admin/admin_ranks.dm:58
    public override object can_vv_mark()
    {
        alert_to_permissions_elevation_attempt(usr);
        return FALSE;
    }
}
