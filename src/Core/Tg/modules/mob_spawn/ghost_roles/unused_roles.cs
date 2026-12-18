// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/ghost_roles/unused_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The roles no map places: an admin spawns them. The var blocks are generated.

//i couldn't find any map that uses these, so they're delegated to admin events for now.

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:4
public partial class obj_effect_mob_spawn_ghost_role_human_prisoner_transport : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:17
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        DmList crimes = Dm.list("murder", "larceny", "embezzlement", "unionization", "dereliction of duty", "kidnapping", "gross incompetence", "grand theft", "collaboration with the Syndicate",
            "worship of a forbidden deity", "interspecies relations", "mutiny");
        flavour_text += Dm.text("[]. but regardless of that, it seems like your crime doesn't matter now. You don't know where you are, but you know that it's out to kill you, and you're not going to lose this opportunity. Find a way to get out of this mess and back to where you rightfully belong - your [].",
            pick(crimes), pick("house", "apartment", "spaceship", "station"));
        return dot;
    }

    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:24
    public override object Destroy(float? force = null)
    {
        Dm.@new<obj_structure_fluff_empty_sleeper_syndicate>(get_turf(this));
        return base.Destroy(force);
    }

    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:28
    [DmParams("spawned_human", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        Waiting.NoSleep(spawned_mob.fully_replace_character_name(null, Dm.text("NTP #LL-0[]", Dm.rand(111, 999)))); //Nanotrasen Prisoner #Lavaland-(numbers)
    }
}

//spawners for the space hotel, which isn't currently in the code but heyoo secret away missions or something

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:43
public partial class obj_effect_mob_spawn_ghost_role_human_hotel_staff : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:86
    public override object Destroy(float? force = null)
    {
        Dm.@new<obj_structure_fluff_empty_sleeper_syndicate>(get_turf(this));
        return base.Destroy(force);
    }
}

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:101
public partial class datum_outfit_syndicate_empty : datum_outfit
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:113
    [DmParams("H", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        await DmTask.CompletedTask;
        H.add_faction(ROLE_SYNDICATE);
    }
}

//For ghost bar.
// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:117
public partial class obj_effect_mob_spawn_ghost_role_human_space_bar_patron : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:127
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        // tg keeps going on a closed alert (null is not "No"): the mob is deleted then too.
        object despawn = await tgui_alert(usr, I18n.T("Return to cryosleep? (Warning, Your mob will be deleted!)"), null, Dm.list("Yes", "No"));
        if (Dm.eq(despawn, "No") || loc == null || !Dm.truthy(await Adjacent(user)))
            return null;
        user.visible_message(span_notice(I18n.T("[] climbs back into cryosleep...", user.name)));
        qdel(user);
        return null;
    }
}

//Timeless prisons: Spawns in Wish Granter prisons in lavaland. Ghosts become age-old users of the Wish Granter and are advised to seek repentance for their past.
// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:144
public partial class obj_effect_mob_spawn_ghost_role_human_exile : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:156
    public override object Destroy(float? force = null)
    {
        Dm.@new<obj_structure_fluff_empty_sleeper>(get_turf(this));
        return base.Destroy(force);
    }

    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:160
    [DmParams("new_spawn", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        Waiting.NoSleep(spawned_mob.fully_replace_character_name(null, Dm.text("Wish Granter's Victim ([])", Dm.rand(1, 999))));
        float wish = Dm.rand(1, 4);
        string message = "";
        switch (wish)
        {
            case 1:
                message = I18n.T("<b>You wished to kill, and kill you did. You've lost track of how many, but the spark of excitement that murder once held has winked out. You feel only regret.</b>");
                break;
            case 2:
                message = I18n.T("<b>You wished for unending wealth, but no amount of money was worth this existence. Maybe charity might redeem your soul?</b>");
                break;
            case 3:
                // tg reads the spawner's gender here, not the new mob's, so it is always the queen.
                message = I18n.T("<b>You wished for power. Little good it did you, cast out of the light. You are the [] of a hell that holds no subjects. You feel only remorse.</b>", Dm.eq(gender, MALE) ? I18n.T("king") : I18n.T("queen"));
                break;
            case 4:
                message = I18n.T("<b>You wished for immortality, even as your friends lay dying behind you. No matter how many times you cast yourself into the lava, you awaken in this room again within a few days. There is no escape.</b>");
                break;
        }
        to_chat(spawned_mob, span_infoplain(message));
    }
}

//space doctor, a rat with cancer, and bessie from an old removed lavaland ruin.

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:210
public partial class obj_effect_mob_spawn_ghost_role_human_doctor_alive : obj_effect_mob_spawn_ghost_role_human_doctor
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:210
    [DmParams("doctor")]
    public override void equip(mob_living spawned_mob = null)
    {
        base.equip(spawned_mob);
        // Remove radio and PDA so they wouldn't annoy station crew.
        foreach (Type del_type in new[] { typeof(obj_item_modular_computer_pda), typeof(obj_item_radio_headset) })
            qdel(Dm.locate_type(del_type, spawned_mob));
    }
}

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:237
public partial class obj_effect_mob_spawn_cow : obj_effect_mob_spawn
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:237
    [DmParams("spawned_mob", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        gender = FEMALE; // tg sets the spawner's gender, not the cow's
    }
}

//Forgotten syndicate ship

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:270
public partial class obj_effect_mob_spawn_ghost_role_human_syndicatespace : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:282
    [DmParams("new_spawn", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        spawned_mob.grant_language(typeof(datum_language_codespeak), source: LANGUAGE_MIND);
        var spawn_job = SSjob.get_job_type(spawner_job_path) as datum_job;
        object policy = get_policy(spawn_job.policy_index);
        if (Dm.truthy(policy))
            to_chat(spawned_mob, span_bold(Dm.text("[]", policy)));
    }
}

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:291
public partial class obj_effect_mob_spawn_ghost_role_human_syndicatespace_captain : obj_effect_mob_spawn_ghost_role_human_syndicatespace
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:300
    public override object Destroy(float? force = null)
    {
        Dm.@new<obj_structure_fluff_empty_sleeper_syndicate_captain>(get_turf(this));
        return base.Destroy(force);
    }
}

// tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:310
public partial class datum_outfit_syndicatespace : datum_outfit
{
    // tg: code/modules/mob_spawn/ghost_roles/unused_roles.dm:322
    [DmParams("syndie_scum", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        await DmTask.CompletedTask;
        H.add_faction(ROLE_SYNDICATE);
    }
}
