// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/getlogs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. DEVIATION(DV1623): the chosen log file is only viewed in game. tg's View / Open / Download alert is gone with
// its Open (BYOND's run() in the admin's own text editor) and Download (BYOND's ftp()): the server's files never leave it but as
// the view. The view shows the file's newest MaxViewedLogChars characters, as the round log viewer sends a bounded part (DV1040),
// since a log of several megabytes would be over a window's payload cap.

// tg: code/modules/admin/verbs/getlogs.dm:1  ADMIN_VERB(get_server_logs, R_ADMIN, "Get Server Logs", "View or retrieve logfiles.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_get_server_logs : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        await user.browseserverlogs();
    }
}

// tg: code/modules/admin/verbs/getlogs.dm:4  ADMIN_VERB(get_current_logs, R_ADMIN, "Get Current Logs", "View or retrieve logfiles for the current round.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_get_current_logs : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        await user.browseserverlogs(current: TRUE);
    }
}

public partial class client
{
    /// <summary>The most characters of a log file the view shows: its end, where the newest entries are.</summary>
    public const int MaxViewedLogChars = 65536;

    // tg: code/modules/admin/verbs/getlogs.dm:7
    public async DmTask browseserverlogs(object current = null)
    {
        current ??= FALSE;
        object path = await browse_files(Dm.truthy(current) ? BROWSE_ROOT_CURRENT_LOGS : BROWSE_ROOT_ALL_LOGS);
        if (!Dm.truthy(path))
            return;

        if (file_spam_check())
            return;

        message_admins(Dm.text("[] accessed file: []", key_name_admin(this), path));
        string text = file2text(file(path)) ?? "";
        string shown = text.Length <= MaxViewedLogChars ? text
            : Dm.text("(the last [] of [] characters)\n", MaxViewedLogChars, text.Length) + text.Substring(text.Length - MaxViewedLogChars);
        ClientSeam.Browse(this,
            Dm.text("<!DOCTYPE html><html><head><meta http-equiv='Content-Type' content='text/html; charset=UTF-8'><meta http-equiv='X-UA-Compatible' content='IE=edge'></head><body><pre style='word-wrap: break-word;'>[]</pre></body></html>", html_encode(shown)), // HTML_SKELETON
            list2params(Dm.list(("window", Dm.text("viewfile.[]", path)))));
        to_chat(this, Dm.text("Attempting to send [], this may take a fair few minutes if the file is very large.", path), confidential: TRUE);
    }
}
