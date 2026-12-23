// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/meteors/meteor_wave_events.dm, stray_meteor_event.dm,
// dark_matteor_event.dm; code/modules/events/dust.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_events_meteors_meteor_wave_events;

namespace Anomaly.Core.Tg;

// Gaps E2b (D327): the meteor events whole: the meteor waves (normal, threatening, catastrophic, meaty, the major space dust), the
// stray meteor, the dark matt-eor (admin only, weight 0) and the minor space dust. The admins' setups (the stray meteor's type, the
// dark matt-eor's warning) wait for the admin event panel as the other events' do (not-translated.md). The var blocks are generated
// (D111).

// tg: code/modules/events/meteors/meteor_wave_events.dm:13
public partial class datum_round_event_meteor_wave : datum_round_event
{
    // tg: code/modules/events/meteors/meteor_wave_events.dm:21
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (wave_type == null)
            determine_wave_type();
    }

    // tg: code/modules/events/meteors/meteor_wave_events.dm:26
    public virtual void determine_wave_type()
    {
        if (!Dm.truthy(wave_name))
            wave_name = (string)pick_weight(Dm.list(
                Dm.kv("normal", 50),
                Dm.kv("threatening", 40),
                Dm.kv("catastrophic", 10)));
        switch (wave_name)
        {
            case "normal":
                wave_type = GLOB.meteors_normal;
                break;
            case "threatening":
                wave_type = GLOB.meteors_threatening;
                break;
            case "catastrophic":
                if (Dm.truthy(check_holidays(HALLOWEEN)))
                    wave_type = GLOB.meteorsSPOOKY;
                else
                    wave_type = GLOB.meteors_catastrophic;
                break;
            case "meaty":
                wave_type = GLOB.meateors;
                break;
            case "space dust":
                wave_type = GLOB.meteors_dust;
                break;
            case "halloween":
                wave_type = GLOB.meteorsSPOOKY;
                break;
            default:
                // WARNING(MSG) (__HELPERS/logging/_logging.dm:2), expanded inline (rules 11.1 (d), (f): src, usr, __FILE__, __LINE__)
                warning(Dm.text("[] in [] at line [] src: [] usr: [].", Dm.text("Wave name of [] not recognised.", wave_name),
                    "code/modules/events/meteors/meteor_wave_events.dm", 50, this, usr));
                kill();
                break;
        }
    }

    // tg: code/modules/events/meteors/meteor_wave_events.dm:53
    public override async DmTask announce__proc(object fake = null)
    {
        priority_announce(I18n.T(Tx.meteors_have_been_detected_on_collision), I18n.T(Tx.meteor_alert), ANNOUNCER_METEORS);
    }

    // tg: code/modules/events/meteors/meteor_wave_events.dm:56
    public override async DmTask tick()
    {
        if (activeFor % 3 == 0) // ISMULTIPLE(activeFor, 3)
            spawn_meteors(5, wave_type); //meteor list types defined in gamemode/meteor/meteors.dm
    }
}

// tg: code/modules/events/meteors/meteor_wave_events.dm:95
public partial class datum_round_event_meteor_wave_meaty : datum_round_event_meteor_wave
{
    // tg: code/modules/events/meteors/meteor_wave_events.dm:98
    public override async DmTask announce__proc(object fake = null)
    {
        priority_announce(I18n.T(Tx.meaty_ores_have_been_detected_on_collisi), I18n.T(Tx.oh_crap_get_the_mop), ANNOUNCER_METEORS);
    }
}

// tg: code/modules/events/meteors/meteor_wave_events.dm:110
public partial class datum_round_event_meteor_wave_dust_storm : datum_round_event_meteor_wave
{
    // tg: code/modules/events/meteors/meteor_wave_events.dm:114
    public override async DmTask announce__proc(object fake = null)
    {
        var reasons = Dm.list();

        Dm.append(reasons, I18n.T(Tx.is_passing_through_a_debris_cloud_expect, station_name()));

        Dm.append(reasons, I18n.T(Tx.nanotrasen_superweapons_division_is_test,
            pick("field", "projection", "nova", "super-colliding", "reactive"),
            pick("cannon", "artillery", "tank", "cruiser", "[REDACTED]")));

        Dm.append(reasons, I18n.T(Tx.a_neighbouring_station_is_throwing_rocks));

        Dm.append(reasons, I18n.T(Tx.s_orbit_is_passing_through_a_cloud, station_name()));

        Dm.append(reasons, I18n.T(Tx.a_large_meteoroid_on_intercept_course_wi, station_name()));

        Dm.append(reasons, I18n.T(Tx.has_hit_a_particularly_rough_patch_of, station_name()));

        priority_announce(pick(reasons), I18n.T(Tx.collision_alert));
    }
}

// tg: code/modules/events/meteors/stray_meteor_event.dm:15
public partial class datum_round_event_stray_meteor : datum_round_event
{
    // tg: code/modules/events/meteors/stray_meteor_event.dm:21
    public override async DmTask<object> start()
    {
        if (Dm.truthy(chosen_meteor))
        {
            var chosen_meteor_list = Dm.list();
            chosen_meteor_list[chosen_meteor] = 1;
            spawn_meteor(chosen_meteor_list);
        }
        else
            spawn_meteor(GLOB.meteors_stray);
        return null;
    }

    // tg: code/modules/events/meteors/stray_meteor_event.dm:29
    public override async DmTask announce__proc(object fake = null)
    {
        if (Dm.length(GLOB.meteor_list) > 0)
        {
            var detected_meteor = (obj_effect_meteor)pick(GLOB.meteor_list); //If we accidentally pick a meteor not spawned by the event, we're still technically not wrong
            object sensor_name = detected_meteor.signature;
            priority_announce(I18n.T(Tx.our_sensors_have_detected_an_incoming_si, sensor_name, GLOB.station_name), I18n.T(Tx.meteor_alert));
        }
    }
}

// tg: code/modules/events/meteors/dark_matteor_event.dm:11
public partial class datum_round_event_dark_matteor : datum_round_event
{
    // tg: code/modules/events/meteors/dark_matteor_event.dm:14
    public override async DmTask<object> start()
    {
        mob_living target = null;
        foreach (mob_living potential_target in Dm.each_cast<mob_living>(GLOB.mob_living_list))
        {
            if (!Dm.truthy(is_station_level(potential_target.z)))
                continue;
            turf target_turf = get_turf(potential_target);
            if (isgroundlessturf(target_turf))
                continue;
            target = potential_target;
            break;
        }
        //if target was never chosen the target is null aka the matteor will act as spacedust (and can technically miss)
        spawn_meteor(Dm.list(Dm.kv(typeof(obj_effect_meteor_dark_matteor), 1)), null, target, distance_from_edge: 10);
        return null;
    }

    // tg: code/modules/events/meteors/dark_matteor_event.dm:27
    public override async DmTask announce__proc(object fake = null)
    {
        priority_announce(I18n.T(Tx.warning_excessive_tampering_of_meteor_sa, GLOB.station_name),
            I18n.T(Tx.meteor_alert), Dm.resource("sound/announcer/alarm/airraid.ogg"));
    }
}

// tg: code/modules/events/dust.dm:12
public partial class datum_round_event_space_dust : datum_round_event
{
    // tg: code/modules/events/dust.dm:17
    public override async DmTask<object> start()
    {
        spawn_meteors(1, GLOB.meteors_dust);
        return null;
    }
}

// tg: code/modules/events/meteors/stray_meteor_event.dm:35
public partial class datum_event_admin_setup_listed_options_stray_meteor : datum_event_admin_setup_listed_options
{
    // tg: code/modules/events/meteors/stray_meteor_event.dm:39
    public override object get_list()
    {
        return subtypesof(typeof(obj_effect_meteor));
    }

    // tg: code/modules/events/meteors/stray_meteor_event.dm:42
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_stray_meteor)@event).chosen_meteor = chosen;
        return null;
    }
}

// tg: code/modules/events/meteors/dark_matteor_event.dm:30
public partial class datum_event_admin_setup_warn_admin_dark_matteor : datum_event_admin_setup_warn_admin
{
    // tg: code/modules/events/meteors/dark_matteor_event.dm:34
    public override object should_warn()
    {
        return TRUE;
    }
}
