// Translated from tgstation (snapshot 1d99bd7f): code/datums/json_savefile.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL (M10 slice F: the preferences' savefile): the tree, its entries, load and save through the world's file seam (rust-g's
// file_read and file_write). Not translated: import_byond_savefile (the BYOND savefile
// migration; no BYOND savefiles exist) and the JSON export to the client (ftp, an admin and player download).

/**
 * A savefile implementation that handles all data using json.
 * Also saves it using JSON too, fancy.
 * If you pass in a null path, it simply acts as a memory tree instead, and cannot be saved.
 */
// tg: code/datums/json_savefile.dm:6
[DmPath("/datum/json_savefile")]
public partial class datum_json_savefile : datum
{
    // tg: code/datums/json_savefile.dm:16
    public override async DmTask New(params object[] __extra)
    {
        object path = __extra.Length > 0 ? __extra[0] : null;
        this.path = Dm.str(path);
        tree = Dm.list();
        if (Dm.truthy(path) && Dm.truthy(fexists(path)))
            load();
    }

    /**
     * Gets an entry from the json tree, with an optional default value.
     * If no key is specified it throws the entire tree at you instead
     */
    // tg: code/datums/json_savefile.dm:26
    public virtual object get_entry(object key = null, object default_value = null)
    {
        if (!Dm.truthy(key))
            return tree;
        return Dm.@in(key, tree) ? tree[key] : default_value;
    }

    /// Sets an entry in the tree to the given value
    // tg: code/datums/json_savefile.dm:32
    public virtual void set_entry(object key = null, object value = null)
    {
        tree[key] = value;
        if (Dm.truthy(auto_save))
            save();
    }

    /// Removes the given key from the tree
    // tg: code/datums/json_savefile.dm:38
    public virtual void remove_entry(object key = null)
    {
        if (Dm.truthy(key))
            Dm.remove(ref tree, key);
        if (Dm.truthy(auto_save))
            save();
    }

    /// Wipes the entire tree
    // tg: code/datums/json_savefile.dm:45
    public virtual void wipe()
    {
        tree?.Cut();
    }

    // tg: code/datums/json_savefile.dm:48
    public virtual object load()
    {
        if (!Dm.truthy(path) || !Dm.truthy(fexists(path)))
            return FALSE;
        try
        {
            tree = Dm.json_decode(rustg_file_read(path)) as DmList ?? Dm.list();
            return TRUE;
        }
        catch (DmRuntimeException err)
        {
            stack_trace(Dm.text("failed to load json savefile at '[]': []", path, err.Message), "code/datums/json_savefile.dm", 54);
            return FALSE;
        }
    }

    // tg: code/datums/json_savefile.dm:57
    public virtual void save()
    {
        if (Dm.truthy(path))
            rustg_file_write(Dm.json_encode(tree, JSON_PRETTY_PRINT), path);
    }
}

// tg: code/datums/json_savefile.dm:14  GENERAL_PROTECT_DATUM(/datum/json_savefile)
public partial class datum_json_savefile
{
    // tg: code/__DEFINES/_protect.dm:4
    public override object can_vv_get(object var_name = null) => FALSE;

    // tg: code/__DEFINES/_protect.dm:7
    public override DmTask<object> vv_edit_var(object var_name = null, object var_value = null) => DmTask<object>.FromResult(FALSE);

    // tg: code/__DEFINES/_protect.dm:10 (WrapAdminProcCall asks it before an admin's proc call)
    public override object CanProcCall(object procname = null) => FALSE;
}

public partial class datum_json_savefile : datum
{
    /// Proc that handles generating a JSON file (prettified if 515 and over!) of a user's preferences and showing it to them.
    /// Requester is passed in to the ftp() and tgui_alert() procs, and account_name is just used to generate the filename.
    // tg: code/datums/json_savefile.dm:90
    public virtual async DmTask export_json_to_client(mob requester = null, object account_name = null)
    {
        if (requester == null || !Dm.truthy(path))
            return;

        if (!Dm.truthy(await json_export_checks(requester)))
            return;

        download_cooldown = Dm.world.time + Dm.num(requester.client.config.Get(typeof(datum_config_entry_number_seconds_cooldown_for_preferences_export))) * SECONDS; // COOLDOWN_START
        string file_name = Dm.text("[]preferences_[].json", Dm.truthy(account_name) ? Dm.text("[]_", account_name) : "", time2text(Dm.world.timeofday, "MMM_DD_YYYY_hh-mm-ss", TIMEZONE_UTC));
        // DEVIATION: the working file is one per ckey and stays until the next export: the host reads a file offered with ftp() after the tick (see send_exported_map)
        string temporary_file_storage = Dm.text("data/preferences_export_working_directory/[].json", requester.ckey);

        if (!Dm.truthy(text2file(json_encode(tree, JSON_PRETTY_PRINT), temporary_file_storage)))
        {
            await tgui_alert(requester, "Failed to export preferences to JSON! You might need to try again later.", "Export Preferences JSON");
            return;
        }

        requester.client.ftp(temporary_file_storage, file_name); // DIRECT_OUTPUT(requester, ftp(exportable_json, file_name))
    }

    /// Proc that just handles all of the checks for exporting a preferences file, returns TRUE if all checks are passed, FALSE otherwise.
    /// Just done like this to make the code in the export_json_to_client() proc a bit cleaner.
    // tg: code/datums/json_savefile.dm:111
    public virtual async DmTask<object> json_export_checks(mob requester = null)
    {
        if (download_cooldown >= Dm.world.time) // !COOLDOWN_FINISHED
        {
            await tgui_alert(requester, Dm.text("You must wait [] before exporting your preferences again!", DisplayTimeText(download_cooldown - Dm.world.time)), "Export Preferences JSON");
            return FALSE;
        }

        if (Dm.eq(await tgui_alert(requester, "Are you sure you want to export your preferences as a JSON file? This will save to a file on your computer.", "Export Preferences JSON", Dm.list("Cancel", "Yes")), "Yes"))
            return TRUE;

        return FALSE;
    }

    // tg: code/datums/json_savefile.dm:62
    public override object serialize_list(DmList options = null, DmList semvers = null)
    {
        // SHOULD_CALL_PARENT(FALSE): the tree itself
        if (semvers != null)
            semvers[type] = "1.0.0"; // SET_SERIALIZATION_SEMVER
        return tree.Copy();
    }
}
