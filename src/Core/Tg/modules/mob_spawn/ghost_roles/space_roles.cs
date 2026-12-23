// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/ghost_roles/space_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_spawn_ghost_roles_space_roles;

namespace Anomaly.Core.Tg;

// Partial: the old station's cryogenic pods (the ancient crew: their wake-up call to the ghosts and the used pod they leave
// behind), their outfits (data), the asteroid comms agent, who is a hostile syndicate trooper most of the time, and the battlecruiser's
// spawners (one place per ghost, the antagonist datum given on the ship's team). The var blocks are generated.

//Ancient cryogenic sleepers. Players become NT crewmen from a hundred year old space station, now on the verge of collapse.
// tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:2
public partial class obj_effect_mob_spawn_ghost_role_human_oldstation : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:19
    [DmParams("mob_possessor", "newname", "apply_prefs")]
    public override object create(mob mob_possessor = null, object newname = null, object apply_prefs = null)
    {
        object dot = base.create(mob_possessor, newname, apply_prefs);
        if (!Dm.truthy(dot))
            return dot;
        notify_ghosts(
            I18n.T(Tx.someone_just_woke_up_on_charlie_station),
            source: dot as atom, //the spawned mob
            header: I18n.T(Tx.join_in_help_out),
            click_interact: TRUE,
            notify_flags: NOTIFY_CATEGORY_NOFLASH);
        return dot;
    }

    // tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:31
    public override object Destroy(float? force = null)
    {
        Dm.@new<obj_structure_showcase_machinery_oldpod_used>(drop_location());
        return base.Destroy(force);
    }
}

///asteroid comms agent

// tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:87
public partial class obj_effect_mob_spawn_ghost_role_human_lavaland_syndicate_comms_space : obj_effect_mob_spawn_ghost_role_human_lavaland_syndicate_comms
{
    // tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:91
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (prob(85)) //only has a 15% chance of existing, otherwise it'll just be a NPC syndie.
        {
            Dm.@new<mob_living_basic_trooper_syndicate_ranged>(get_turf(this));
            return INITIALIZE_HINT_QDEL;
        }
        return dot;
    }
}

///battlecruiser stuff

// tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:115
public partial class obj_effect_mob_spawn_ghost_role_human_syndicate_battlecruiser : obj_effect_mob_spawn_ghost_role_human_syndicate
{
    // tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:115
    public override object allow_spawn(mob user = null, object silent = null)
    {
        silent ??= FALSE;
        if (!Dm.@in(user.ckey, antag_team.players_spawned))
            return TRUE;
        if (!Dm.truthy(silent))
            to_chat(user, span_boldwarning(I18n.T(Tx.you_have_already_used_up_your_chance)));
        return FALSE;
    }

    // tg: code/modules/mob_spawn/ghost_roles/space_roles.dm:122
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        if (spawned_mob.mind == null)
            Waiting.NoSleep(spawned_mob.mind_initialize());
        datum_mind mob_mind = spawned_mob.mind;
        Waiting.NoSleep(mob_mind.add_antag_datum(antag_datum_to_give, antag_team));
        Dm.append(ref antag_team.players_spawned, spawned_mob.ckey);
    }
}
