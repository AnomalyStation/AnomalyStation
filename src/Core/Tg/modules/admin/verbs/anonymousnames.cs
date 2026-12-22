// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/anonymousnames.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

public partial class datum_controller_global_vars
{
    public datum_anonymous_theme current_anonymous_theme;
}

public partial class client
{
    // tg: code/modules/admin/verbs/anonymousnames.dm:10  GAME_VERB_PROC(/client, anon_names, "Setup Anonymous Names", "Admin.Events")
    public virtual async DmTask anon_names()
    {
        if (GLOB.current_anonymous_theme != null)
        {
            if (!Dm.eq(await tgui_alert(usr, "Anon mode is currently enabled. Disable?", "cold feet", Dm.list("Disable Anon Names", "Keep it Enabled")), "Disable Anon Names"))
                return;
            message_admins(span_adminnotice(Dm.text("[] has disabled anonymous names.", key_name_admin(usr))));
            qdel(GLOB.current_anonymous_theme);
            GLOB.current_anonymous_theme = null;
            return;
        }
        DmList input_list = Dm.list("Cancel");
        foreach (Type theme in Dm.each_cast<Type>(typesof(typeof(datum_anonymous_theme)) as DmList))
            input_list[Dm.str(Dm.initial(theme, (datum_anonymous_theme t) => t.name))] = theme;
        object result = await tgui_input_list(usr, "Choose an anonymous theme", "going dark", input_list);
        if (usr == null || !Dm.truthy(result) || Dm.eq(result, "Cancel"))
            return;
        var chosen_theme = (Type)input_list[result];
        object extras_enabled = "No";
        object alert_players = "No";
        if (SSticker.current_state > GAME_STATE_PREGAME) //before anonnames is done, for asking a sleep
        {
            if (Dm.truthy(Dm.initial(chosen_theme, (datum_anonymous_theme t) => t.extras_enabled)))
                extras_enabled = await tgui_alert(usr, extras_enabled, "extras", Dm.list("Yes", "No"));
            alert_players = await tgui_alert(usr, "Alert crew? These are IC Themed FROM centcom.", "announcement", Dm.list("Yes", "No"));
        }
        GLOB.current_anonymous_theme = (datum_anonymous_theme)await Dm.new_async(chosen_theme,
            Dm.eq(extras_enabled, "Yes") ? TRUE : FALSE, Dm.eq(alert_players, "Yes") ? TRUE : FALSE);
        message_admins(span_adminnotice(Dm.text("[] has enabled anonymous names. THEME: [].", key_name_admin(usr), GLOB.current_anonymous_theme)));
    }
}

// tg: code/modules/admin/verbs/anonymousnames.dm:48
public partial class datum_anonymous_theme : datum
{
    // tg: code/modules/admin/verbs/anonymousnames.dm:48
    [DmParams("extras_enabled", "alert_players")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        extras_enabled = Dm.arg(__extra, 0) ?? FALSE;
        if (Dm.truthy(extras_enabled))
            theme_extras();
        if (Dm.truthy(Dm.arg(__extra, 1) ?? TRUE))
            announce_to_all_players();
        await anonymous_all_players();
    }

    // tg: code/modules/admin/verbs/anonymousnames.dm:57
    public override object Destroy(float? force = null)
    {
        Waiting.NoSleep(restore_all_players());
        return base.Destroy(force);
    }

    // tg: code/modules/admin/verbs/anonymousnames.dm:64
    public virtual void theme_extras() { }
    // tg: code/modules/admin/verbs/anonymousnames.dm:70
    public virtual async DmTask player_extras(mob_living player) { }

    // tg: code/modules/admin/verbs/anonymousnames.dm:78
    public virtual void announce_to_all_players() =>
        priority_announce(I18n.T("A recent bureaucratic error in the Organic Resources Department has resulted in a necessary full recall of all identities and names until further notice."),
            I18n.T("Identity Loss"), ((datum_centcom_announcer)SSstation.announcer).get_rand_alert_sound());

    // tg: code/modules/admin/verbs/anonymousnames.dm:86
    public async DmTask anonymous_all_players()
    {
        foreach (var player in Dm.each<mob_living>(GLOB.player_list))
        {
            if (player.mind == null || (!ishuman(player) && !issilicon(player)) || !Dm.eq(player.mind.assigned_role.faction, FACTION_STATION))
                continue;
            if (issilicon(player))
            {
                await player.fully_replace_character_name(player.real_name, anonymous_ai_name(isAI(player) ? TRUE : FALSE));
                return;
            }
            var human = (mob_living_carbon_human)player;
            var original_name = human.real_name;
            await randomize_human_normie(human);
            await player.fully_replace_character_name(original_name, anonymous_name(player));
            if (Dm.truthy(extras_enabled))
                await player_extras(player);
            human.dna.update_dna_identity();
        }
    }

    // tg: code/modules/admin/verbs/anonymousnames.dm:106
    public async DmTask restore_all_players()
    {
        priority_announce(I18n.T("Names and Identities have been restored."), I18n.T("Identity Restoration"), ((datum_centcom_announcer)SSstation.announcer).get_rand_alert_sound());
        foreach (var player in Dm.each<mob_living>(GLOB.player_list))
        {
            if (player.mind == null || (!ishuman(player) && !issilicon(player)) || !Dm.eq(player.mind.assigned_role.faction, FACTION_STATION))
                continue;
            var old_name = player.real_name;
            if (issilicon(player))
                Waiting.Detach(player.apply_pref_name(isAI(player) ? typeof(datum_preference_name_ai) : typeof(datum_preference_name_cyborg), player.client));
            else
            {
                player.client.prefs.apply_prefs_to((mob_living_carbon_human)player);
                await player.fully_replace_character_name(old_name, player.real_name);
            }
        }
    }

    // tg: code/modules/admin/verbs/anonymousnames.dm:129
    public virtual object anonymous_name(mob target) =>
        generate_random_name_species_based(target.gender, TRUE, target.client.prefs.read_preference(typeof(datum_preference_choiced_species)));

    // tg: code/modules/admin/verbs/anonymousnames.dm:145
    public virtual object anonymous_ai_name(float is_ai = FALSE) => pick(GLOB.ai_names);
}

// tg: code/modules/admin/verbs/anonymousnames.dm:174
public partial class datum_anonymous_theme_wizards : datum_anonymous_theme
{
    // tg: code/modules/admin/verbs/anonymousnames.dm:173
    public override async DmTask player_extras(mob_living player)
    {
        var path = (Type)pick(Dm.list(typeof(obj_item_storage_box_wizard_kit), typeof(obj_item_storage_box_wizard_kit_red),
            typeof(obj_item_storage_box_wizard_kit_yellow), typeof(obj_item_storage_box_wizard_kit_magusred),
            typeof(obj_item_storage_box_wizard_kit_magusblue), typeof(obj_item_storage_box_wizard_kit_black)));
        await player.put_in_hands((obj_item)Dm.@new(path));
    }

    // tg: code/modules/admin/verbs/anonymousnames.dm:184
    public override void announce_to_all_players() =>
        priority_announce(I18n.T("Your station has been caught by a Wizard Federation Memetic Hazard. You are not y0urself, and yo% a2E 34!NOT4--- Welcome to the Academy, apprentices!"),
            I18n.T("Memetic Hazard"), ((datum_centcom_announcer)SSstation.announcer).get_rand_alert_sound());

    // tg: code/modules/admin/verbs/anonymousnames.dm:187
    public override object anonymous_name(mob target) => Dm.text("[] []", pick(GLOB.wizard_first), pick(GLOB.wizard_second));

    // tg: code/modules/admin/verbs/anonymousnames.dm:192
    public override object anonymous_ai_name(float is_ai = FALSE) =>
        Dm.text("Crystallized Knowledge [] +[]", Dm.truthy(is_ai) ? "Nexus" : "Sliver", rand(1, 99));
}

// tg: code/modules/admin/verbs/anonymousnames.dm:151
public partial class datum_anonymous_theme_employees : datum_anonymous_theme
{
    // tg: code/modules/admin/verbs/anonymousnames.dm:151
    public override void announce_to_all_players() =>
        priority_announce(I18n.T("As punishment for this station's poor productivity when compared to neighbor stations, names and identities will be restricted until further notice."),
            I18n.T("Finance Report"), ((datum_centcom_announcer)SSstation.announcer).get_rand_alert_sound());

    // tg: code/modules/admin/verbs/anonymousnames.dm:154
    public override object anonymous_name(mob target)
    {
        string name = Dm.truthy(Dm.bitand(target.mind.assigned_role.job_flags, JOB_HEAD_OF_STAFF)) ? "Manager " : "Employee ";
        for (int i = 1; i <= 6; i++)
            name += prob(30) || i == 1 ? ascii2text(rand(65, 90)) : ascii2text(rand(48, 57)); // A - Z, 0 - 9
        return name;
    }

    // tg: code/modules/admin/verbs/anonymousnames.dm:164
    public override object anonymous_ai_name(float is_ai = FALSE) =>
        Dm.text("Employee [] [] []", Dm.truthy(is_ai) ? "Core" : JOB_ASSISTANT, capitalize(pick(GLOB.ing_verbs)), pick(GLOB.phonetic_alphabet));
}

// tg: code/modules/admin/verbs/anonymousnames.dm:198
public partial class datum_anonymous_theme_spider_clan : datum_anonymous_theme
{
    // tg: code/modules/admin/verbs/anonymousnames.dm:198
    public override object anonymous_name(mob target) => Dm.text("[] []", pick(GLOB.ninja_titles), pick(GLOB.ninja_names));

    // tg: code/modules/admin/verbs/anonymousnames.dm:201
    public override void announce_to_all_players() =>
        priority_announce(I18n.T("Your station has been sold out to the Spider Clan. Your new designations will be applied now."),
            I18n.T("New Management"), ((datum_centcom_announcer)SSstation.announcer).get_rand_alert_sound());

    // tg: code/modules/admin/verbs/anonymousnames.dm:204
    public override object anonymous_ai_name(float is_ai = FALSE)
    {
        object posibrain_name = pick(GLOB.posibrain_names);
        if (Dm.truthy(is_ai))
            return Dm.text("Shaolin Templemaster []", posibrain_name);
        object martial_prefix = capitalize(pick(GLOB.martial_prefix));
        object martial_style = pick(Dm.list("Monkey", "Tiger", "Viper", "Mantis", "Crane", "Panda", "Bat", "Bear", "Centipede", "Frog"));
        return Dm.text("\"[] []\" []", martial_prefix, martial_style, posibrain_name);
    }
}

// tg: code/modules/admin/verbs/anonymousnames.dm:217
public partial class datum_anonymous_theme_station : datum_anonymous_theme
{
    // tg: code/modules/admin/verbs/anonymousnames.dm:217
    public override void theme_extras() => set_station_name(Dm.text("[] []", pick(GLOB.first_names), pick(GLOB.last_names)));

    // tg: code/modules/admin/verbs/anonymousnames.dm:220
    public override void announce_to_all_players() =>
        priority_announce(I18n.T("Confirmed level 9 reality error event near []. All personnel must try their best to carry on, as to not trigger more reality events by accident.", station_name()),
            I18n.T("Central Command Higher Dimensional Affairs"), Dm.resource("sound/announcer/notice/notice1.ogg"));

    // tg: code/modules/admin/verbs/anonymousnames.dm:223
    public override object anonymous_name(mob target) => new_station_name();

    // tg: code/modules/admin/verbs/anonymousnames.dm:226
    public override object anonymous_ai_name(float is_ai = FALSE) => new_station_name();
}
