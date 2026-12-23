// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/sound_emitter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_admin_sound_emitter;

namespace Anomaly.Core.Tg;

// The whole file: the admin's sound emitter. A ghost with the sound right clicks it to open its edit window (label, sound, volume,
// mode, range, radius, play); Alt-click plays it at once. DEVIATION(DV1039): the sound file is one of the game's own sounds, picked by
// its path (tg: input as null|sound, an upload from the admin's computer).

// tg: code/modules/admin/sound_emitter.dm:10
public partial class obj_effect_sound_emitter : obj_effect
{
    // tg: code/modules/admin/sound_emitter.dm:25
    public override object Destroy(float? force = null)
    {
        if (!Dm.truthy(force))
            return QDEL_HINT_LETMELIVE;
        return base.Destroy(force);
    }

    // tg: code/modules/admin/sound_emitter.dm:30
    public override async DmTask<object> singularity_act()
    {
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/admin/sound_emitter.dm:33
    public override async DmTask<object> singularity_pull(atom singularity = null, object current_size = null)
    {
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/admin/sound_emitter.dm:36
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (!Dm.truthy(isobserver(user)))
            return dot;
        Dm.append(ref dot, Dm.text("[] []", span_boldnotice(I18n.T(Tx.sound_file)), Dm.truthy(sound_file) ? sound_file : "None chosen"));
        Dm.append(ref dot, span_boldnotice(I18n.T(Tx.mode, motus_operandi)));
        Dm.append(ref dot, span_boldnotice(I18n.T(Tx.range, emitter_range)));
        Dm.append(ref dot, I18n.T(Tx.sound_is_playing_at_volume, sound_volume));
        if (user.client?.holder != null)
            Dm.append(ref dot, I18n.T(Tx.alt_click_it_to_quickly_activate_it));
        return dot;
    }

    // ATTACK GHOST IGNORING PARENT RETURN VALUE
    // tg: code/modules/admin/sound_emitter.dm:47
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        if (!Dm.truthy(check_rights_for(user.client, R_SOUND)))
        {
            user.examinate(this);
            return null;
        }
        edit_emitter(user);
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/admin/sound_emitter.dm:53
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        if (!Dm.truthy(check_rights_for(user.client, R_SOUND)))
            return CLICK_ACTION_BLOCKING;

        activate(user);
        to_chat(user, span_notice("Sound emitter activated."), confidential: TRUE);
        await DmTask.CompletedTask;
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/modules/admin/sound_emitter.dm:61
    public virtual void edit_emitter(mob user = null)
    {
        string dat = "";
        dat += Dm.text("<b>Label:</b> <a href='byond://?src=[];edit_label=1'>[]</a><br>", REF(this), Dm.truthy(maptext) ? maptext : "No label set!");
        dat += "<br>";
        dat += Dm.text("<b>Sound File:</b> <a href='byond://?src=[];edit_sound_file=1'>[]</a><br>", REF(this), Dm.truthy(sound_file) ? sound_file : "No file chosen!");
        dat += Dm.text("<b>Volume:</b> <a href='byond://?src=[];edit_volume=1'>[]%</a><br>", REF(this), sound_volume);
        dat += "<br>";
        dat += Dm.text("<b>Mode:</b> <a href='byond://?src=[];edit_mode=1'>[]</a><br>", REF(this), motus_operandi);
        if (motus_operandi != "local")
            dat += Dm.text("<b>Range:</b> <a href='byond://?src=[];edit_range=1'>[]</a>[]<br>", REF(this), emitter_range, emitter_range == "radius" ? Dm.text("<a href='byond://?src=[];edit_radius=1'>[]-tile radius</a>", REF(this), play_radius) : "");
        dat += "<br>";
        dat += Dm.text("<a href='byond://?src=[];play=1'>Play Sound</a> (interrupts other sound emitter sounds)", REF(this));
        datum_browser popup = Dm.@new<datum_browser>(user, "emitter", "", 500, 600);
        popup.set_content(dat);
        popup.open();
    }

    // tg: code/modules/admin/sound_emitter.dm:78
    public override async DmTask<object> Topic(object href = null, DmList href_list = null)
    {
        await base.Topic(href, href_list);
        if (usr == null || usr.client == null || !Dm.truthy(check_rights_for(usr.client, R_SOUND)))
            return null;
        mob user = usr;
        if (Dm.truthy(href_list["edit_label"]))
        {
            object new_label = await tgui_input_text(user, "Choose a new label", "Sound Emitter", max_length: MAX_NAME_LEN);
            if (!Dm.truthy(new_label))
                return null;
            maptext = MAPTEXT(new_label);
            to_chat(user, span_notice(Dm.text("Label set to [].", maptext)), confidential: TRUE);
        }
        if (Dm.truthy(href_list["edit_sound_file"]))
        {
            object new_file = await pick_game_sound(user, "Choose a sound file.", "Sound Emitter"); // input() as null|sound (DV1039)
            if (!Dm.truthy(new_file))
                return null;
            sound_file = new_file;
            to_chat(user, span_notice(Dm.text("New sound file set to [].", sound_file)), confidential: TRUE);
        }
        if (Dm.truthy(href_list["edit_volume"]))
        {
            object new_volume = await tgui_input_number(user, "Choose a volume", "Sound Emitter", sound_volume, 100);
            if (!Dm.truthy(new_volume))
                return null;
            sound_volume = Dm.num(new_volume);
            to_chat(user, span_notice(Dm.text("Volume set to []%.", sound_volume)), confidential: TRUE);
        }
        if (Dm.truthy(href_list["edit_mode"]))
        {
            DmList mode_list = Dm.list();
            mode_list["Local (normal sound)"] = "local";
            mode_list["Direct (not affected by environment/location)"] = "direct";
            object new_mode = await tgui_input_list(user, "Choose a new mode", "Sound Emitter", mode_list);
            if (!Dm.truthy(new_mode))
                return null;
            motus_operandi = Dm.str(mode_list[new_mode]);
            to_chat(user, span_notice(Dm.text("Mode set to [].", motus_operandi)), confidential: TRUE);
        }
        if (Dm.truthy(href_list["edit_range"]))
        {
            DmList range_list = Dm.list();
            range_list["Radius (all mobs within a radius)"] = "radius";
            range_list["Z-Level (all mobs on the same z)"] = "zlevel";
            range_list["Global (all players)"] = "global";
            object new_range = await tgui_input_list(user, "Choose a new range", "Sound Emitter", range_list);
            if (!Dm.truthy(new_range))
                return null;
            emitter_range = Dm.str(range_list[new_range]);
            to_chat(user, span_notice(Dm.text("Range set to [].", emitter_range)), confidential: TRUE);
        }
        if (Dm.truthy(href_list["edit_radius"]))
        {
            object new_radius = await tgui_input_number(user, "Choose a radius", "Sound Emitter", sound_volume, 127);
            if (!Dm.truthy(new_radius))
                return null;
            play_radius = Dm.num(new_radius);
            to_chat(user, span_notice(Dm.text("Audible radius set to [].", play_radius)), confidential: TRUE);
        }
        if (Dm.truthy(href_list["play"]))
            activate(user);
        edit_emitter(user); // Refresh the UI to see our changes
        return null;
    }

    // tg: code/modules/admin/sound_emitter.dm:132
    public virtual void activate(mob user = null)
    {
        DmList hearing_mobs = Dm.list();
        if (motus_operandi == "local")
        {
            playsound(this, sound_file, sound_volume, FALSE);
            return;
        }
        switch (emitter_range)
        {
            case "radius":
                foreach (mob M in Dm.each<mob>(GLOB.player_list))
                    if (get_dist(this, M) <= play_radius)
                        Dm.append(hearing_mobs, M);
                break;
            case "zlevel":
                foreach (mob M in Dm.each<mob>(GLOB.player_list))
                    if (M.z == z)
                        Dm.append(hearing_mobs, M);
                break;
            case "global":
                hearing_mobs = GLOB.player_list.Copy();
                break;
        }
        foreach (mob M in Dm.each<mob>(hearing_mobs))
        {
            float pref_volume = Dm.num(M.client.prefs.read_preference(typeof(datum_preference_numeric_volume_sound_midi)));
            if (pref_volume > 0)
                M.playsound_local(M, sound_file, sound_volume * (pref_volume / 100), FALSE, channel: CHANNEL_ADMIN, pressure_affected: FALSE);
        }
        if (user != null)
            log_admin(Dm.text("[] activated a sound emitter with file \"[]\" at []", ADMIN_LOOKUPFLW(user), sound_file, AREACOORD(this)));
        flick("shield1", this);
    }
}
