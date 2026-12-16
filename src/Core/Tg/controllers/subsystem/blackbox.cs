// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/blackbox.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file but Recover (rules 13). The round's statistics are kept in memory as tg keeps them and written, with the deaths, the
// citations, the manifest and the population count, through the host's database (BlackboxDatabaseSeam); without one nothing is written,
// as tg without a database. The playtime tally and the ticket log go through the admin tables (AdminSqlSeam).

// tg: code/controllers/subsystem/blackbox.dm:1 SUBSYSTEM_DEF(blackbox)
[DmPath("/datum/controller/subsystem/blackbox")]
public partial class datum_controller_subsystem_blackbox : datum_controller_subsystem
{
    // tg: code/controllers/subsystem/blackbox.dm:2
    public datum_controller_subsystem_blackbox()
    {
        name = "Blackbox";
        wait = 6000;
        runlevels = Dm.num(Dm.bitor(RUNLEVEL_GAME, RUNLEVEL_POSTGAME));
    }

    // tg: code/controllers/subsystem/blackbox.dm:20
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        triggertime = world.time;
        record_feedback("amount", "random_seed", datum_controller_master.random_seed);
        // DM_VERSION, DM_BUILD and the world's BYOND version are the version and build the port's engine reports (rules 1.7)
        record_feedback("amount", "dm_version", client.EngineByondVersion);
        record_feedback("amount", "dm_build", client.EngineByondBuild);
        record_feedback("amount", "byond_version", client.EngineByondVersion);
        record_feedback("amount", "byond_build", client.EngineByondBuild);
        return SS_INIT_SUCCESS;
    }

    //poll population
    // tg: code/controllers/subsystem/blackbox.dm:29
    public override async DmTask fire(float? resumed = null, params object[] __extra)
    {
        resumed ??= FALSE;
        CheckPlayerCount();

        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_use_exp_tracking))))
        {
            if ((triggertime < 0) || (world.time > (triggertime + 3000))) //subsystem fires once at roundstart then once every 10 minutes. a 5 min check skips the first fire. The <0 is midnight rollover check
                update_exp(10);
        }
    }

    // tg: code/controllers/subsystem/blackbox.dm:38
    public virtual void CheckPlayerCount()
    {
        IBlackboxDatabase database = BlackboxDatabaseSeam.Current; // SSdbcore.Connect()
        if (database == null)
            return;
        float playercount = LAZYLEN(GLOB.player_list);
        float admincount = length(GLOB.admins);
        database.RecordPopulation((long)playercount, (long)admincount, round_id_text());
    }

    // GLOB.round_id as the database's round_id column takes it
    private static string round_id_text() => GLOB.round_id == null ? null : Dm.str(GLOB.round_id);

    // tg: code/controllers/subsystem/blackbox.dm:65
    public override object vv_get_var(object var_name = null)
    {
        if (Dm.eq(var_name, nameof(feedback_list)))
            return debug_variable(var_name, deep_copy_list(feedback_list), 0, this);
        return base.vv_get_var(var_name);
    }

    //Recorded on subsystem shutdown
    // tg: code/controllers/subsystem/blackbox.dm:81
    public virtual void FinalFeedback()
    {
        record_feedback("tally", "ahelp_stats", length(GLOB.ahelp_tickets?.active_tickets), "unresolved");
        foreach (obj_machinery_telecomms_message_server messages in Dm.each_cast<obj_machinery_telecomms_message_server>(GLOB.telecomm_machines))
        {
            if (Dm.truthy(length(messages.pda_msgs)))
                record_feedback("tally", "radio_usage", length(messages.pda_msgs), "PDA");
            if (Dm.truthy(length(messages.rc_msgs)))
                record_feedback("tally", "radio_usage", length(messages.rc_msgs), "request console");
        }

        foreach (datum_persistent_client PC in Dm.each<datum_persistent_client>(GLOB.persistent_clients))
            record_feedback("tally", "client_byond_version", 1, PC.full_byond_version());
    }

    // tg: code/controllers/subsystem/blackbox.dm:92
    public override async DmTask Shutdown()
    {
        @sealed = FALSE;
        FinalFeedback();

        IBlackboxDatabase database = BlackboxDatabaseSeam.Current; // SSdbcore.Connect()
        if (database == null)
            return;

        var sqlrowlist = new List<FeedbackRow>();
        foreach (object key in Dm.each(feedback_list))
        {
            var FV = (datum_feedback_variable)feedback_list[key];
            sqlrowlist.Add(new FeedbackRow(Dm.str(FV.key), Dm.str(FV.key_type), (int)Dm.num(versions[FV.key] is var version && Dm.truthy(version) ? version : 1),
                json_encode(FV.json)));
        }

        if (sqlrowlist.Count == 0)
            return;

        database.SaveFeedback(round_id_text(), sqlrowlist); // SSdbcore.MassInsert(feedback, ..., ignore_errors = TRUE, special_columns = datetime NOW())
    }

    // tg: code/controllers/subsystem/blackbox.dm:119
    public virtual object Seal()
    {
        if (Dm.truthy(@sealed))
            return FALSE;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
            message_admins(Dm.text("[] sealed the blackbox!", key_name_admin(usr)));
        log_game(Dm.text("Blackbox sealed[].", Dm.truthy(IsAdminAdvancedProcCall()) ? Dm.text(" by []", key_name(usr)) : ""));
        @sealed = TRUE;
        return TRUE;
    }

    // tg: code/controllers/subsystem/blackbox.dm:128
    public virtual void LogBroadcast(object freq = null)
    {
        if (Dm.truthy(@sealed))
            return;
        string channel = (int)Dm.num(freq) switch
        {
            FREQ_COMMON => "common",
            FREQ_SCIENCE => "science",
            FREQ_COMMAND => "command",
            FREQ_MEDICAL => "medical",
            FREQ_ENGINEERING => "engineering",
            FREQ_SECURITY => "security",
            FREQ_SYNDICATE => "syndicate",
            FREQ_SERVICE => "service",
            FREQ_SUPPLY => "supply",
            FREQ_CENTCOM => "centcom",
            FREQ_AI_PRIVATE => "ai private",
            FREQ_ENTERTAINMENT => "entertainment",
            FREQ_CTF_RED => "CTF red team",
            FREQ_CTF_BLUE => "CTF blue team",
            FREQ_CTF_GREEN => "CTF green team",
            FREQ_CTF_YELLOW => "CTF yellow team",
            _ => "other",
        };
        record_feedback("tally", "radio_usage", 1, channel);
    }

    // tg: code/controllers/subsystem/blackbox.dm:167
    public virtual datum_feedback_variable find_feedback_datum(object key = null, object key_type = null)
    {
        if (feedback_list[key] is datum_feedback_variable FV)
            return FV;
        FV = Dm.@new<datum_feedback_variable>(key, key_type);
        feedback_list[key] = FV;
        return FV;
    }

    // tg: code/controllers/subsystem/blackbox.dm:295
    public virtual void LogAhelp(object ticket = null, object action = null, object message = null, object recipient = null, object sender = null, object urgent = null)
    {
        urgent ??= FALSE;
        IAdminSql sql = admin_sql(); // SSdbcore.Connect()
        if (sql == null)
            return;
        sql.LogTicket((long)Dm.num(ticket), Dm.str(action), Dm.str(message) ?? "", recipient == null ? null : Dm.str(recipient), sender == null ? null : Dm.str(sender),
            GLOB.round_id == null ? null : Dm.str(GLOB.round_id), Dm.truthy(urgent));
    }

    // tg: code/modules/jobs/job_exp.dm:70
    public virtual object update_exp(object mins = null)
    {
        if (admin_sql() == null) // SSdbcore.Connect()
            return -1;
        foreach (client L in Dm.each<client>(GLOB.clients))
        {
            if (Dm.truthy(L.is_afk()))
                continue;
            L.update_exp_list(mins);
        }
        return null;
    }

    // tg: code/modules/jobs/job_exp.dm:75
    public virtual void update_exp_db()
    {
        DmList old_minutes = GLOB.exp_to_update;
        GLOB.exp_to_update = null;
        IAdminSql sql = admin_sql();
        if (sql == null || old_minutes == null)
            return;
        // SSdbcore.MassInsert(role_time, old_minutes, duplicate_key = "ON DUPLICATE KEY UPDATE minutes = minutes + VALUES(minutes)")
        var rows = new List<(string Ckey, string Job, long Minutes)>();
        foreach (DmList row in Dm.each<DmList>(old_minutes))
            rows.Add((Dm.str(row["ckey"]), Dm.str(row["job"]), (long)Dm.num(row["minutes"])));
        sql.AddRoleTimes(rows);
    }

    // The New() that SUBSYSTEM_DEF(blackbox) defines (__DEFINES/MC.dm), with NEW_SS_GLOBAL(SSblackbox) (__DEFINES/MC.dm:29)
    // expanded inline (it reads src).
    // tg: code/controllers/subsystem/blackbox.dm:1
    public override async DmTask New(params object[] __extra)
    {
        if (SSblackbox != this)
        {
            if (SSblackbox is datum_controller_subsystem_blackbox)
            {
                Recover();
                qdel(SSblackbox);
            }
            SSblackbox = this;
        }
        PreInit();
    }

    // tg: code/controllers/subsystem/blackbox.dm:175-230 describe the five formats of the feedback data and their JSON
    // tg: code/controllers/subsystem/blackbox.dm:231
    public virtual void record_feedback(object key_type = null, object key = null, object increment = null, object data = null, object overwrite = null)
    {
        if (Dm.truthy(@sealed) || !Dm.truthy(key_type) || !istext(key) || !isnum(Dm.truthy(increment) ? increment : !Dm.truthy(data))) // tg's isnum(increment || !data)
            return;
        datum_feedback_variable FV = find_feedback_datum(key, key_type);
        switch (key_type as string)
        {
            case "text":
                if (!istext(data))
                    return;
                if (!islist(FV.json["data"]))
                    FV.json["data"] = Dm.list();
                if (Dm.truthy(overwrite))
                    FV.json["data"] = data;
                else
                    Dm.combine_at(FV.json, "data", data);
                break;
            case "amount":
                Dm.append_at(FV.json, "data", increment);
                break;
            case "tally":
                if (!islist(FV.json["data"]))
                    FV.json["data"] = Dm.list();
                Dm.append_at((DmList)FV.json["data"], Dm.text("[]", data), increment);
                break;
            case "nested tally":
                if (!islist(data))
                    return;
                if (!islist(FV.json["data"]))
                    FV.json["data"] = Dm.list();
                FV.json["data"] = record_feedback_recurse_list((DmList)FV.json["data"], (DmList)data, increment);
                break;
            case "associative":
            {
                if (data is not DmList list)
                    return;
                if (!islist(FV.json["data"]))
                    FV.json["data"] = Dm.list();
                var all = (DmList)FV.json["data"];
                string pos = Dm.text("[]", length(all) + 1);
                var entry = Dm.list();
                all[pos] = entry;
                foreach (object i in Dm.each(list))
                {
                    if (islist(list[i]))
                        entry[Dm.text("[]", i)] = list[i];
                    else
                        entry[Dm.text("[]", i)] = Dm.text("[]", list[i]);
                }
                break;
            }
            default:
                throw Dm.CRASH(Dm.text("Invalid feedback key_type: []", key_type), "code/controllers/subsystem/blackbox.dm", 270);
        }
    }

    // tg: code/controllers/subsystem/blackbox.dm:272
    public virtual DmList record_feedback_recurse_list(DmList L = null, DmList key_list = null, object increment = null, float depth = 1)
    {
        if (depth == key_list.len)
        {
            if (Dm.truthy(L.Find(key_list[depth])))
                Dm.append_at(L, Dm.text("[]", key_list[depth]), increment);
            else
                L[key_list[depth]] = increment; // L += list(key_list[depth] = increment)
        }
        else
        {
            if (!Dm.truthy(L.Find(key_list[depth])))
                L[key_list[depth]] = Dm.list(); // L += list(key_list[depth] = list())
            // L["[key_list[depth-1]]"] = .(L["[key_list[depth]]"], key_list, increment, ++depth): the left side's index is read after
            // the arguments' ++depth, so it is this depth's key
            string key = Dm.text("[]", key_list[depth]);
            L[key] = record_feedback_recurse_list((DmList)L[key], key_list, increment, depth + 1);
        }
        return L;
    }

    // tg: code/controllers/subsystem/blackbox.dm:317
    public virtual void ReportDeath(mob_living L = null)
    {
        if (Dm.truthy(@sealed))
            return;
        if (L == null || !Dm.truthy(L.key) || L.mind == null)
            return;

        bool did_they_suicide = HAS_TRAIT_FROM(L, TRAIT_SUICIDED, REF(L)); // simple boolean, did they suicide (true) or not (false)

        if (!did_they_suicide && first_death.len == 0)
        {
            first_death["name"] = Dm.text("[]", Dm.eq(L.real_name, L.name) ? L.real_name : Dm.text("[] as []", L.real_name, L.name));
            first_death["role"] = null;
            first_death["role"] = L.mind.assigned_role?.title;
            first_death["area"] = AREACOORD(L);
            first_death["damage"] = Dm.text("<font color='#FF5555'>[]</font>/<font color='orange'>[]</font>/<font color='lightgreen'>[]</font>/<font color='lightblue'>[]</font>",
                L.get_brute_loss(), L.get_fire_loss(), L.get_tox_loss(), L.get_oxy_loss());
            first_death["last_words"] = L.last_words;
        }

        IBlackboxDatabase database = BlackboxDatabaseSeam.Current; // SSdbcore.Connect()
        if (database == null)
            return;

        object brain = L.get_organ_loss(ORGAN_SLOT_BRAIN);
        database.ReportDeath(new DeathRow(
            Pod: Dm.str(get_area_name(L, TRUE)),
            X: Dm.num(L.x), Y: Dm.num(L.y), Z: Dm.num(L.z),
            MapName: SSmapping?.current_map?.map_name,
            RoundId: round_id_text(),
            Job: Dm.str(L.mind.assigned_role?.title),
            Special: jointext(L.mind.get_special_roles(), " | "),
            Name: Dm.str(L.real_name),
            Key: Dm.str(L.ckey),
            LastAttackerName: L.lastattacker == null ? null : Dm.str(L.lastattacker),
            LastAttackerKey: L.lastattackerckey == null ? null : Dm.str(L.lastattackerckey),
            Brute: Dm.num(L.get_brute_loss()),
            Fire: Dm.num(L.get_fire_loss()),
            Brain: Dm.truthy(brain) ? Dm.num(brain) : BRAIN_DAMAGE_DEATH, //get_organ_loss returns null without a brain but a value is required for this column
            Oxy: Dm.num(L.get_oxy_loss()),
            Tox: Dm.num(L.get_tox_loss()),
            Stamina: Dm.num(L.get_stamina_loss()),
            LastWords: L.last_words == null ? null : Dm.str(L.last_words),
            Suicide: did_they_suicide));
    }

    // tg: code/controllers/subsystem/blackbox.dm:368
    public virtual void ReportCitation(object citation = null, object sender = null, object sender_ic = null, object recipient = null, object message = null,
        object description = null, object fine = null, object paid = null)
    {
        fine ??= 0;
        paid ??= 0;
        string action = "Citation Created";
        if (!Dm.truthy(fine))
            action = "Crime Created";
        BlackboxDatabaseSeam.Current?.ReportCitation(new CitationRow(round_id_text(), Dm.str(citation), action, Opt(sender), Opt(sender_ic), Opt(recipient),
            Opt(message), Opt(description), Dm.num(fine), Dm.num(paid)));
    }

    private static string Opt(object value) => value == null ? null : Dm.str(value);

    // tg: code/controllers/subsystem/blackbox.dm:420
    public virtual void ReportRoundstartManifest(DmList characters = null)
    {
        IBlackboxDatabase database = BlackboxDatabaseSeam.Current;
        if (database == null)
            return;
        var query_rows = new List<ManifestRow>();
        foreach (object mob_ckey in Dm.each(characters))
        {
            var new_character = characters[mob_ckey] as mob_living;
            query_rows.Add(new ManifestRow(round_id_text(), Dm.str(mob_ckey), Dm.str(new_character.real_name), Opt(new_character.mind?.assigned_role?.title),
                Dm.str(english_list(new_character.mind?.get_special_roles() as DmList, nothing_text: "NONE")), false));
        }
        database.ReportManifest(query_rows);
    }

    // tg: code/controllers/subsystem/blackbox.dm:437
    public virtual void ReportManifest(object ckey = null, object character = null, object job = null, object special = null, object latejoin = null)
        => BlackboxDatabaseSeam.Current?.ReportManifest(new[] { new ManifestRow(round_id_text(), Opt(ckey), Opt(character), Opt(job), Opt(special), Dm.truthy(latejoin)) });
}

// tg: code/controllers/subsystem/blackbox.dm:286
[DmPath("/datum/feedback_variable")]
public partial class datum_feedback_variable : datum
{
    public object key_type; // tg: code/controllers/subsystem/blackbox.dm:288 (text: the variable's format)
    // tg: code/controllers/subsystem/blackbox.dm:289. Out of the state hash: the records are written out and never read in play,
    // and the time track's records carry the host's real time, which a replay of the round does not share.
    [NotHashed] public DmList json;

    // tg: code/controllers/subsystem/blackbox.dm:289 (object-creating default, rules 10.2)
    protected internal override void dm_init_vars()
    {
        base.dm_init_vars();
        json = Dm.list();
    }

    // tg: code/controllers/subsystem/blackbox.dm:291
    [DmParams("new_key", "new_key_type")]
    public override async DmTask New(params object[] __extra)
    {
        key = Dm.arg(__extra, 0);
        key_type = Dm.arg(__extra, 1);
    }
}

public sealed partial class TgState
{
    // tg: code/controllers/subsystem/blackbox.dm:1  SUBSYSTEM_DEF(blackbox): GLOBAL_REAL(SSblackbox, /datum/controller/subsystem/blackbox)
    internal datum_controller_subsystem_blackbox SSblackbox;
}

public static partial class GlobalProcs
{
    public static ref datum_controller_subsystem_blackbox SSblackbox => ref TgState.Current.SSblackbox;
}

public partial class datum_controller_subsystem_blackbox
{
    // tg: code/controllers/subsystem/blackbox.dm:70
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        switch (var_name as string)
        {
            case "feedback_list":
                return FALSE;
            case "sealed":
                if (Dm.truthy(var_value))
                    return Seal();
                return FALSE;
        }
        return await base.vv_edit_var(var_name, var_value);
    }
}
