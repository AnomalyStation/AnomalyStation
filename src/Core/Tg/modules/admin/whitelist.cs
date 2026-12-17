// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/whitelist.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The player whitelist of config/whitelist.txt (USEWHITELIST): its load, its check (the host refuses a connecting key that is not on it, as
// world/IsBanned does) and the Whitelist CKey verb, which adds a key to the list and the file.

public partial class datum_controller_global_vars
{
    // tg: code/modules/admin/whitelist.dm:3  GLOBAL_LIST(whitelist)
    public DmList whitelist;

    // tg: code/modules/admin/whitelist.dm:3  (GLOBAL_UNMANAGED(whitelist), __DEFINES/__globals.dm:11)
    public virtual void InitGlobalwhitelist()
    {
        return;
    }
}

public static partial class GlobalProcs
{
    internal static string WHITELISTFILE => Dm.text("[]/whitelist.txt", config.directory);

    // tg: code/modules/admin/whitelist.dm:5
    public static void load_whitelist()
    {
        GLOB.whitelist = Dm.list();
        foreach (object line in Dm.each(world.file2list(WHITELISTFILE) as DmList))
        {
            if (!Dm.truthy(line))
                continue;
            if (Dm.truthy(findtextEx(line, "#", 1, 2)))
                continue;
            Dm.append(ref GLOB.whitelist, ckey(line));
        }

        if (GLOB.whitelist.len == 0)
            GLOB.whitelist = null;
    }

    // tg: code/modules/admin/whitelist.dm:17
    public static bool check_whitelist(object ckey)
    {
        if (GLOB.whitelist == null)
            return false;
        return Dm.@in(ckey, GLOB.whitelist);
    }
}

// tg: code/modules/admin/whitelist.dm:22  ADMIN_VERB(whitelist_player, R_BAN, "Whitelist CKey", "Adds a ckey to the Whitelist file.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_whitelist_player : datum_admin_verb
{
    // tg: code/modules/admin/whitelist.dm:38  ADMIN_VERB_CUSTOM_EXIST_CHECK(whitelist_player)
    public override object __avd_check_should_exist() => config.Get(typeof(datum_config_entry_flag_usewhitelist));

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object input_ckey = await tgui_input_text(user, "CKey to whitelist: (Adds CKey to the whitelist.txt)", "Whitelist CKey", null, 32, encode: FALSE);
        // The ckey proc "santizies" it to be its "true" form
        string canon_ckey = ckey(input_ckey);
        if (!Dm.truthy(input_ckey) || !Dm.truthy(canon_ckey))
            return;
        // the prompt waited: the right is asked again
        if (!Dm.truthy(check_rights_for(user, R_BAN)))
            return;
        // Dont add them to the whitelist if they are already in it
        if (check_whitelist(canon_ckey))
            return;

        GLOB.whitelist ??= Dm.list();
        Dm.append(ref GLOB.whitelist, canon_ckey);
        // the canonical ckey goes into the file (tg writes the text as typed, which may hold a line break)
        rustg_file_append(Dm.text("\n[]", canon_ckey), WHITELISTFILE);

        message_admins(Dm.text("[] has been whitelisted by []", html_encode(input_ckey), key_name(user)));
        log_admin(Dm.text("[] has been whitelisted by []", html_encode(input_ckey), key_name(user)));
        BLACKBOX_LOG_ADMIN_VERB("Whitelist CKey");
    }
}
