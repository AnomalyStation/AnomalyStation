// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/charter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_charter;

namespace Anomaly.Core.Tg;

// The whole file (gaps J3, D298): a proposed name goes to the admins with its REJECT link and is approved by its timer unless an admin
// rejects it. The var blocks are generated.

// tg: code/game/objects/items/charter.dm:2
public partial class obj_item_station_charter : obj_item
{
    // tg: code/game/objects/items/charter.dm:15  var/static/regex/standard_station_regex
    private static ref regex standard_station_regex => ref TgState.Current.obj_item_station_charter__standard_station_regex;

    // tg: code/game/objects/items/charter.dm:17
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (standard_station_regex == null)
        {
            object prefixes = jointext(GLOB.station_prefixes, "|");
            object names = jointext(GLOB.station_names, "|");
            object suffixes = jointext(GLOB.station_suffixes, "|");
            object numerals = jointext(GLOB.station_numerals, "|");
            string regexstr = Dm.text("^(([]) )?(([]) ?)([]) ([])$", prefixes, names, suffixes, numerals);
            standard_station_regex = Dm.regex(regexstr);
        }
        return dot;
    }

    // tg: code/game/objects/items/charter.dm:27
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(used))
        {
            to_chat(user, span_warning(I18n.T(Tx.the_has_already_been_named, name_type)));
            return null;
        }
        if (!Dm.truthy(ignores_timeout) && (Dm.num(world.time) - SSticker.round_start_time > STATION_RENAME_TIME_LIMIT)) //5 minutes
        {
            to_chat(user, span_warning(I18n.T(Tx.the_crew_has_already_settled_into_the, name_type)));
            return null;
        }
        if (Dm.truthy(response_timer_id))
        {
            to_chat(user, span_warning(I18n.T(Tx.youre_still_waiting_for_approval_from_yo)));
            return null;
        }

        object new_name = await tgui_input_text(user, I18n.T(Tx.what_do_you_want_to_name_keep, station_name()), I18n.T(Tx.station_name), max_length: MAX_CHARTER_LEN);

        if (Dm.truthy(response_timer_id))
        {
            to_chat(user, span_warning(I18n.T(Tx.youre_still_waiting_for_approval_from_yo)));
            return null;
        }

        if (!Dm.truthy(new_name))
            return null;
        user.log_message(Dm.text("has proposed to name the station as []", new_name), LOG_GAME);

        if (Dm.truthy(standard_station_regex.Find(new_name)))
        {
            to_chat(user, span_notice(I18n.T(Tx.your_name_has_been_automatically_approve)));
            await rename_station(new_name, user.name, user.real_name, key_name(user));
            return null;
        }

        to_chat(user, span_notice(I18n.T(Tx.your_name_has_been_sent_to_your)));
        // Autoapproves after a certain time
        response_timer_id = _addtimer(Dm.@new<datum_callback>(this, nameof(rename_station), new_name, user.name, user.real_name, key_name(user)), approval_time, TIMER_STOPPABLE, file: "code/game/objects/items/charter.dm", line: 59);
        to_chat(GLOB.admins,
            span_adminnotice(Dm.text("<b><font color=orange>CUSTOM STATION RENAME:</font></b>[] proposes to rename the [] to [] (will autoapprove in []). [] (<A href='byond://?_src_=holder;[];reject_custom_name=[]'>REJECT</A>) []", ADMIN_LOOKUPFLW(user), name_type, new_name, DisplayTimeText(approval_time), ADMIN_SMITE(user), HrefToken(forceGlobal: TRUE), REF(this), ADMIN_CENTCOM_REPLY(user))),
            type: MESSAGE_TYPE_PRAYER);
        foreach (client admin_client in Dm.each<client>(GLOB.admins))
        {
            if (((int)Dm.num(admin_client.prefs.toggles) & SOUND_ADMINHELP) != 0)
            {
                window_flash(admin_client, ignorepref: TRUE);
                Dm.output_to(admin_client, sound(Dm.resource("sound/effects/gong.ogg"))); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
            }
        }
        return null;
    }

    // tg: code/game/objects/items/charter.dm:68
    public virtual void reject_proposed(object user = null)
    {
        if (!Dm.truthy(user))
            return;
        if (!Dm.truthy(response_timer_id))
            return;
        turf T = get_turf(this);
        T.visible_message(span_warning(I18n.T(Tx.the_proposed_changes_disappear_from_it_l, this)));
        string m = Dm.text("[] has rejected the proposed station name.", key_name(user));

        message_admins(m);
        log_admin(m);

        deltimer(response_timer_id);
        response_timer_id = null;
    }

    // tg: code/game/objects/items/charter.dm:84
    public virtual async DmTask rename_station(object designation = null, object uname = null, object ureal_name = null, object ukey = null)
    {
        set_station_name(designation);
        minor_announce(I18n.T(Tx.has_designated_your_station_as, ureal_name, html_decode(station_name())), I18n.T(Tx.captains_charter)); //decode station_name to avoid minor_announce double encode
        log_game(Dm.text("[] has renamed the station as [].", ukey, station_name()));

        name = I18n.Kept(Tx.station_charter_for, station_name());
        desc = I18n.Kept(Tx.an_official_document_entrusting_the_gove, station_name(), uname);
        SSblackbox.record_feedback("text", "station_renames", 1, Dm.text("[]", station_name()));
        if (!Dm.truthy(unlimited_uses))
            used = TRUE;
    }
}

// tg: code/game/objects/items/charter.dm:102
public partial class obj_item_station_charter_banner : obj_item_station_charter
{
    // tg: code/game/objects/items/charter.dm:113
    public override async DmTask rename_station(object designation = null, object uname = null, object ureal_name = null, object ukey = null)
    {
        set_station_name(designation);
        minor_announce(I18n.T(Tx.has_designated_the_as, ureal_name, name_type, html_decode(station_name())), I18n.T(Tx.captains_banner)); //decode station_name to avoid minor_announce double encode
        log_game(Dm.text("[] has renamed the [] as [].", ukey, name_type, station_name()));
        name = I18n.Kept(Tx.banner_of, station_name());
        desc = I18n.Kept(Tx.the_banner_bears_the_official_coat_of, station_name(), uname);
        SSblackbox.record_feedback("text", "station_renames", 1, Dm.text("[]", station_name()));
        if (!Dm.truthy(unlimited_uses))
            used = TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/game/objects/items/charter.dm:15
    internal regex obj_item_station_charter__standard_station_regex;
}
