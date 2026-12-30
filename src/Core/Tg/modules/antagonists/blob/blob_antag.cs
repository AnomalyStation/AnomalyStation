// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blob_antag.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blob_blob_antag;

namespace Anomaly.Core.Tg;

// The whole file: the blob antagonist (its report with the overmind's largest size, greeting, objective, preview picture, info window
// data, antag panel status), the infected host's Pop action and the infection's antagonist with its preview, and who a blob can attack
// (/atom, /mob/living and the phased mob's can_blob_attack). The var blocks are generated.

// tg: code/modules/antagonists/blob/blob_antag.dm:1
public partial class datum_antagonist_blob : datum_antagonist
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:18
    public override object roundend_report()
    {
        object basic_report = base.roundend_report();
        //Display max blobpoints for blebs that lost
        if (isovermind(owner.current)) //embarrasing if not
        {
            mob_eye_blob overmind = owner.current as mob_eye_blob;
            if (!Dm.truthy(overmind.victory_in_progress)) //if it won this doesn't really matter
            {
                string point_report = I18n.T(Tx.took_over_tiles_at_the_height_of, owner.name, overmind.max_count);
                return Dm.add(basic_report, point_report);
            }
        }
        return basic_report;
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:28
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
        if (!isovermind(owner.current))
            to_chat(owner.current, span_notice(I18n.T(Tx.use_the_pop_ability_to_place_your)));
        else
            has_already_popped = TRUE;
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:36
    public override async DmTask on_gain()
    {
        create_objectives();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:40
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        QDEL_NULL(ref pop_action);
        await base.remove_innate_effects(mob_override);
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:44
    public override async DmTask<object> get_preview_icon()
    {
        Type reactive_spines = typeof(datum_blobstrain_reagent_reactive_spines);

        icon icon = Dm.icon(Dm.resource("icons/mob/nonhuman-player/blob.dmi"), "blob_core"); // uni_icon: the port's icons are BYOND's
        icon.Blend(Dm.initial(reactive_spines, (datum_blobstrain_reagent_reactive_spines p) => p.color), ICON_MULTIPLY);
        icon.Blend(Dm.icon(Dm.resource("icons/mob/nonhuman-player/blob.dmi"), "blob_core_overlay"), ICON_OVERLAY);
        icon.Scale(ANTAGONIST_PREVIEW_ICON_SIZE, ANTAGONIST_PREVIEW_ICON_SIZE);

        return icon;
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:55
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();

        data["objectives"] = get_objectives();

        if (!isovermind(user))
            return data;
        mob_eye_blob blob = user as mob_eye_blob;
        datum_blobstrain blobstrain = blob.blobstrain;

        if (blobstrain == null)
            return data;

        data["color"] = blobstrain.color;
        data["description"] = blobstrain.description;
        data["effects"] = blobstrain.effectdesc;
        data["name"] = blobstrain.name;

        return data;
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:75
    public virtual void create_objectives()
    {
        datum_objective_blob_takeover main = Dm.@new<datum_objective_blob_takeover>();
        main.owner = owner;
        Dm.append(ref objectives, main);
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:80
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        if (isovermind(owner.current) || Dm.truthy(has_already_popped))
            return FALSE;
        if (pop_action == null)
            pop_action = Dm.@new<datum_action_innate_blobpop>();
        await pop_action.Grant(owner.current);
        return null;
    }
}

// tg: code/modules/antagonists/blob/blob_antag.dm:92
/// Non-overminds get this on blob antag assignment
public partial class datum_action_innate_blobpop : datum_action_innate
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:101
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object result = await base.Grant(grant_to, __extra);
        if (owner != null)
        {
            _addtimer(Dm.@new<datum_callback>(this, nameof(Activate), TRUE), autoplace_time, TIMER_UNIQUE | TIMER_OVERRIDE, file: "code/modules/antagonists/blob/blob_antag.dm", line: 104);
            to_chat(owner, span_bolddanger(I18n.T(Tx.you_will_automatically_pop_and_place_you, DisplayTimeText(autoplace_time))));
        }
        return result;
    }

    /// Activate with its timer_activated argument: the callback of Grant's timer passes TRUE (a call by name takes the overload with the most parameters)
    // tg: code/modules/antagonists/blob/blob_antag.dm:108
    public virtual async DmTask<object> Activate(object timer_activated)
    {
        return await pop(Dm.truthy(timer_activated) ? TRUE : FALSE);
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:108
    public override async DmTask<object> Activate()
    {
        return await pop(FALSE);
    }

    // tg: code/modules/antagonists/blob/blob_antag.dm:108  (Activate's timer_activated argument)
    public virtual async DmTask<object> pop(float timer_activated)
    {
        mob_living old_body = owner as mob_living;
        if (owner == null)
            return null;

        datum_antagonist_blob blobtag = owner.mind.has_antag_datum(typeof(datum_antagonist_blob)) as datum_antagonist_blob;
        if (blobtag == null)
        {
            await Remove(owner);
            return null;
        }

        bool ok = true;
        turf target_turf = get_turf(owner) as turf;
        if (Dm.truthy(target_turf.density))
        {
            to_chat(owner, span_warning(I18n.T(Tx.this_spot_is_too_dense_to_place)));
            ok = false;
        }
        area target_area = get_area(target_turf) as area;
        if (isspaceturf(target_turf) || !Dm.truthy(Dm.bitand(target_area?.area_flags, BLOBS_ALLOWED)) || !Dm.truthy(is_station_level(target_turf.z)))
        {
            to_chat(owner, span_warning(I18n.T(Tx.you_cannot_place_your_core_here)));
            ok = false;
        }

        float placement_override = BLOB_FORCE_PLACEMENT;
        if (!ok)
        {
            if (!Dm.truthy(timer_activated))
                return FALSE;
            placement_override = BLOB_RANDOM_PLACEMENT;
            to_chat(owner, span_warning(I18n.T(Tx.because_your_current_location_is_an_inva)));
        }

        mob_eye_blob blob_cam = Dm.@new<mob_eye_blob>(get_turf(old_body), blobtag.starting_points_human_blob);
        await owner.mind.transfer_to(blob_cam);
        await old_body.gib();
        await blob_cam.place_blob_core(placement_override, TRUE);
        playsound(get_turf(blob_cam), "sound/music/antag/blobalert.ogg", 50, FALSE);
        blobtag.has_already_popped = TRUE;

        notify_ghosts(
            I18n.T(Tx.a_blob_host_has_burst_in, get_area_name(blob_cam.blob_core)),
            source: blob_cam.blob_core,
            ghost_sound: "sound/music/antag/blobalert.ogg",
            header: I18n.T(Tx.blob_awakening),
            notify_volume: 75);
        return TRUE;
    }
}

// tg: code/modules/antagonists/blob/blob_antag.dm:156
/// A subtype of blob meant to represent the infective version.
public partial class datum_antagonist_blob_infection : datum_antagonist_blob
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:162
    public override async DmTask<object> get_preview_icon()
    {
        icon blob_icon = await base.get_preview_icon() as icon;

        Type reactive_spines = typeof(datum_blobstrain_reagent_reactive_spines);
        icon blob_head = Dm.icon(Dm.resource("icons/mob/nonhuman-player/blob.dmi"), "blob_head");
        blob_head.Blend(Dm.initial(reactive_spines, (datum_blobstrain_reagent_reactive_spines p) => p.complementary_color), ICON_MULTIPLY);

        icon human_icon = await render_preview_outfit(typeof(datum_outfit_job_miner)) as icon;
        human_icon.Blend(blob_head, ICON_OVERLAY);
        // change_opacity(0.7): the alpha channel scaled
        human_icon.MapColors(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0.7f, 0, 0, 0, 0);

        blob_icon.Blend(finish_preview_icon(human_icon) as icon, ICON_OVERLAY);

        return blob_icon;
    }
}

// tg: code/modules/antagonists/blob/blob_antag.dm:148
public partial class datum_antagonist_blob : datum_antagonist
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:148
    public override object antag_listing_status()
    {
        object dot = base.antag_listing_status();
        if (owner?.current != null)
        {
            mob_eye_blob blob_cam = owner.current as mob_eye_blob;
            if (blob_cam is mob_eye_blob)
                Dm.append(ref dot, Dm.text("(Progress: []/[])", length(blob_cam.blobs_legit), blob_cam.blobwincount));
        }
        return dot;
    }
}

// tg: code/modules/antagonists/blob/blob_antag.dm:176
public partial class atom
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:176
    public virtual object can_blob_attack()
    {
        // (nor what went with the thing struck before it, a meter with its pipe: the error for striking it again would end the node's whole pulse, in tg only that blow)
        return Dm.num(!(QDELETED(this) || HAS_TRAIT(this, TRAIT_MAGICALLY_PHASED)));
    }
}

// tg: code/modules/antagonists/blob/blob_antag.dm:179
public partial class mob_living : mob
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:179
    public override object can_blob_attack()
    {
        object dot = base.can_blob_attack();
        if (!Dm.truthy(dot))
            return dot;
        return Dm.not(incorporeal_move);
    }
}

// tg: code/modules/antagonists/blob/blob_antag.dm:185
public partial class obj_effect_dummy_phased_mob : obj_effect_dummy
{
    // tg: code/modules/antagonists/blob/blob_antag.dm:185
    public override object can_blob_attack()
    {
        return FALSE;
    }
}
