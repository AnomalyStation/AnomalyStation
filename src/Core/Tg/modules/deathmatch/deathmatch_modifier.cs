// Translated from tgstation (snapshot 1d99bd7f): code/modules/deathmatch/deathmatch_modifier.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_deathmatch_deathmatch_modifier;

namespace Anomaly.Core.Tg;

// The var block is generated.

/// <summary>Deathmatch modifiers are little options the host can choose to spice the match a bit.</summary>
// tg: code/modules/deathmatch/deathmatch_modifier.dm:2
[DmPath("/datum/deathmatch_modifier")]
public partial class datum_deathmatch_modifier : datum
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:4
    public string name = "Unnamed Modifier";

    /// <summary>Whether or not this modifier can be selected, for both host and player-selected modifiers.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:17
    public virtual object selectable(datum_deathmatch_lobby lobby = null)
    {
        if (!Dm.truthy(random_exempted) && Dm.@in(typeof(datum_deathmatch_modifier_random), lobby.modifiers))
            return FALSE;
        if (Dm.length(Dm.bitand(lobby.modifiers, blacklisted_modifiers)) != 0)
            return FALSE;
        if (map_incompatible(lobby.map))
            return FALSE;
        foreach (object modpath in Dm.each(lobby.modifiers))
        {
            if (Dm.@in(GetType(), ((datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modpath]).blacklisted_modifiers))
                return FALSE;
        }
        return TRUE;
    }

    /// <summary>Returns TRUE if map.type is in our blacklisted maps, FALSE otherwise.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:30
    public virtual bool map_incompatible(datum_lazy_template_deathmatch map = null)
    {
        return map != null && Dm.@in(map.GetType(), blacklisted_maps);
    }

    /// <summary>Called when selecting the deathmatch modifier.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:37
    public virtual void on_select(datum_deathmatch_lobby lobby = null)
    {
    }

    /// <summary>When the host changes his mind and unselects it.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:41
    public virtual void unselect(datum_deathmatch_lobby lobby = null)
    {
    }

    /// <summary>Called when the host chooses to change map. Returns FALSE if the new map is incompatible, TRUE otherwise.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:45
    public virtual object on_map_changed(datum_deathmatch_lobby lobby = null)
    {
        if (map_incompatible(lobby.map))
        {
            lobby.unselect_modifier(this);
            return FALSE;
        }
        return TRUE;
    }

    /// <summary>Called as the game is about to start.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:52
    public virtual async DmTask on_start_game(datum_deathmatch_lobby lobby = null)
    {
    }

    /// <summary>Called as the game has ended, right before the reservation is deleted.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:56
    public virtual async DmTask on_end_game(datum_deathmatch_lobby lobby = null)
    {
    }

    /// <summary>Apply the modifier to the newly spawned player as the game is about to start.</summary>
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:60
    public virtual async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
    }
}

// Shared by the modifiers that keep the lobbies they run for: the processing list of lobbies (tg's lazylist signed_lobbies).
internal static class DeathmatchModifierLobbies
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:119 (on_select)
    internal static void Sign(datum_deathmatch_modifier modifier, ref DmList signed_lobbies, datum_deathmatch_lobby lobby)
    {
        if (signed_lobbies == null)
            START_PROCESSING(SSprocessing, modifier);
        LAZYADD(ref signed_lobbies, lobby);
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:132 (remove_lobby)
    internal static void Unsign(datum_deathmatch_modifier modifier, ref DmList signed_lobbies, datum_deathmatch_lobby lobby)
    {
        LAZYREMOVE(ref signed_lobbies, lobby);
        if (signed_lobbies == null)
            STOP_PROCESSING(SSprocessing, modifier);
    }

    /// <summary>tg's <c>pick(lobby.location.reserved_turfs)</c>.</summary>
    internal static turf RandomTurf(datum_deathmatch_lobby lobby) => (turf)Dm.pick(((datum_turf_reservation)(object)lobby.location).reserved_turfs);

    internal static DmList Turfs(datum_deathmatch_lobby lobby) => ((datum_turf_reservation)(object)lobby.location).reserved_turfs;
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:65
public partial class datum_deathmatch_modifier_health
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:70
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        player.maxHealth *= multiplier;
        player.health *= multiplier;
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:96
public partial class datum_deathmatch_modifier_tenacity
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:100
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        player.add_traits(Dm.list(TRAIT_NOSOFTCRIT, TRAIT_NOHARDCRIT, TRAIT_ANALGESIA, TRAIT_NO_DAMAGE_OVERLAY), DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:103
public partial class datum_deathmatch_modifier_no_wounds
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:107
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        ADD_TRAIT(player, TRAIT_NEVER_WOUNDED, DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:109
public partial class datum_deathmatch_modifier_no_knockdown
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:113
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        player.add_traits(Dm.list(TRAIT_STUNIMMUNE, TRAIT_SLEEPIMMUNE), DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:115
public partial class datum_deathmatch_modifier_no_slowdown
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:119
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        ADD_TRAIT(player, TRAIT_IGNORESLOWDOWN, DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:121
public partial class datum_deathmatch_modifier_teleport
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:127
    public override void on_select(datum_deathmatch_lobby lobby = null)
    {
        DeathmatchModifierLobbies.Sign(this, ref signed_lobbies, lobby);
        RegisterSignal(lobby, COMSIG_QDELETING, nameof(remove_lobby));
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:133
    public override void unselect(datum_deathmatch_lobby lobby = null)
    {
        remove_lobby(lobby);
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:136
    [SignalHandler]
    public virtual void remove_lobby(datum_deathmatch_lobby lobby = null, params object[] __extra)
    {
        UnregisterSignal(lobby, COMSIG_QDELETING);
        DeathmatchModifierLobbies.Unsign(this, ref signed_lobbies, lobby);
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:143
    // tg keeps its own mistakes here and so do we: players that are living mobs are skipped, and the destination is tested before it is
    // ever set, so no one is moved.
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!(teleport_cd <= world.time)) // COOLDOWN_FINISHED
            return null;

        foreach (datum_deathmatch_lobby lobby in Dm.each<datum_deathmatch_lobby>(signed_lobbies))
        {
            if (lobby.playing != DEATHMATCH_PLAYING || lobby.location == null)
                continue;
            foreach (object ckey in Dm.each(lobby.players))
            {
                var player = ((DmList)lobby.players[ckey])["mob"] as mob_living;
                if (player != null)
                    continue;
                turf destination = null;
                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    turf possible_destination = DeathmatchModifierLobbies.RandomTurf(lobby);
                    if (isopenturf(destination) && !isgroundlessturf(destination))
                    {
                        destination = possible_destination;
                        break;
                    }
                }
                if (destination == null)
                    continue;
                //I want this modifier to be compatible with 'Mounts' and 'Paraplegic' wheelchairs.
                atom_movable currently_buckled = player.buckled;
                Waiting.NoSleep(do_teleport(player, destination, 0, asoundin: Dm.resource("sound/effects/phasein.ogg"), forced: TRUE));
                if (currently_buckled != null && !Dm.truthy(currently_buckled.anchored))
                {
                    Waiting.NoSleep(do_teleport(currently_buckled, destination, 0, asoundin: Dm.resource("sound/effects/phasein.ogg"), forced: TRUE));
                    Waiting.NoSleep(currently_buckled.buckle_mob(player));
                }
            }
        }

        teleport_cd = world.time + rand(12 * SECONDS, 24 * SECONDS); // COOLDOWN_START
        return null;
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:168
public partial class datum_deathmatch_modifier_snail_crawl
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:172
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.AddElement(typeof(datum_element_lube_walking), Dm.named("require_resting", TRUE));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:174
public partial class datum_deathmatch_modifier_blinking_and_breathing
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:178
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.AddComponent(typeof(datum_component_manual_blinking));
        await player.AddComponent(typeof(datum_component_manual_breathing));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:181
public partial class datum_deathmatch_modifier_forcefield_trail
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:185
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.AddElement(typeof(datum_element_effect_trail), typeof(obj_effect_forcefield_cosmic_field_extrafast));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:187
public partial class datum_deathmatch_modifier_xray
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:192
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        ADD_TRAIT(player, TRAIT_XRAY_VISION, DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:194
public partial class datum_deathmatch_modifier_thermal
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:199
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        ADD_TRAIT(player, TRAIT_THERMAL_VISION, DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:201
public partial class datum_deathmatch_modifier_regen
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:205
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.AddComponent(typeof(datum_component_regenerator), Dm.named("regeneration_delay", 4 * SECONDS), Dm.named("brute_per_second", 2.5f),
            Dm.named("burn_per_second", 2.5f), Dm.named("tox_per_second", 2.5f));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:207
public partial class datum_deathmatch_modifier_nearsightness
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:211
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.become_nearsighted(DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:213
public partial class datum_deathmatch_modifier_ocelot
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:218
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        player.add_traits(Dm.list(TRAIT_NICE_SHOT, TRAIT_DOUBLE_TAP), DEATHMATCH_TRAIT);
        RegisterSignal(player, COMSIG_MOB_FIRED_GUN, nameof(reduce_spread));
        RegisterSignal(player, COMSIG_PROJECTILE_FIRER_BEFORE_FIRE, nameof(apply_ricochet));
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:230
    [SignalHandler]
    public virtual void reduce_spread(mob user = null, obj_item_gun gun_fired = null, object target = null, object @params = null, object zone_override = null, DmList bonus_spread_values = null)
    {
        bonus_spread_values[MIN_BONUS_SPREAD_INDEX] = Dm.num(bonus_spread_values[MIN_BONUS_SPREAD_INDEX]) - 50;
        bonus_spread_values[MAX_BONUS_SPREAD_INDEX] = Dm.num(bonus_spread_values[MAX_BONUS_SPREAD_INDEX]) - 50;
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:235
    [SignalHandler]
    public virtual void apply_ricochet(mob user = null, obj_projectile projectile = null, datum fired_from = null, atom clicked_atom = null)
    {
        projectile.ricochets_max += 2;
        projectile.min_ricochets += 2;
        projectile.ricochet_incidence_leeway = 0;
        projectile.accuracy_falloff = 0;
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:241
public partial class datum_deathmatch_modifier_stormtrooper
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:246
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        RegisterSignal(player, COMSIG_MOB_FIRED_GUN, nameof(increase_spread));
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:249
    [SignalHandler]
    public virtual void increase_spread(mob user = null, obj_item_gun gun_fired = null, object target = null, object @params = null, object zone_override = null, DmList bonus_spread_values = null)
    {
        bonus_spread_values[MIN_BONUS_SPREAD_INDEX] = Dm.num(bonus_spread_values[MIN_BONUS_SPREAD_INDEX]) + 10;
        bonus_spread_values[MAX_BONUS_SPREAD_INDEX] = Dm.num(bonus_spread_values[MAX_BONUS_SPREAD_INDEX]) + 35;
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:254
public partial class datum_deathmatch_modifier_four_hands
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:258
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.change_number_of_hands(4);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:260
public partial class datum_deathmatch_modifier_paraplegic
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:264
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.gain_trauma(typeof(datum_brain_trauma_severe_paralysis_paraplegic), TRAUMA_RESILIENCE_ABSOLUTE);
        ///Mounts are being used. Do not spawn wheelchairs.
        if (Dm.@in(typeof(datum_deathmatch_modifier_mounts), lobby.modifiers))
            return;
        var wheels = (obj_vehicle_ridden_wheelchair_motorized_improved)Dm.@new(typeof(obj_vehicle_ridden_wheelchair_motorized_improved), player.loc);
        await wheels.setDir(player.dir);
        await wheels.buckle_mob(player);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:273
public partial class datum_deathmatch_modifier_mounts
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:277
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        ///We do a bit of fun over balance here, some mounts may be better than others.
        var mount_path = (Type)pick(Dm.list(
            typeof(mob_living_basic_carp),
            typeof(mob_living_basic_pony),
            typeof(mob_living_basic_pony_syndicate),
            typeof(mob_living_basic_pig),
            typeof(mob_living_basic_cow),
            typeof(mob_living_basic_cow_moonicorn),
            typeof(mob_living_basic_mining_wolf),
            typeof(mob_living_basic_mining_goldgrub),
            typeof(mob_living_basic_mining_goliath_deathmatch)));
        var mount = (mob_living_basic)Dm.@new(mount_path, player.loc);
        await mount.tamed(player, null);
        await mount.befriend(player);
        await mount.buckle_mob(player);
        if (HAS_TRAIT(lobby, TRAIT_DEATHMATCH_EXPLOSIVE_IMPLANTS))
        {
            var implant = (obj_item_implant_explosive_deathmatch)Dm.@new(typeof(obj_item_implant_explosive_deathmatch));
            await implant.implant(mount, null, silent: TRUE, force: TRUE);
        }
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:300
public partial class datum_deathmatch_modifier_no_gravity
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:305
    public override async DmTask on_start_game(datum_deathmatch_lobby lobby = null)
    {
        Waiting.Detach(set_gravity(lobby)); // ASYNC
    }

    private static async DmTask set_gravity(datum_deathmatch_lobby lobby)
    {
        foreach (turf turf in Dm.each<turf>(DeathmatchModifierLobbies.Turfs(lobby)))
        {
            await turf.AddElement(typeof(datum_element_forced_gravity), 0);
            CHECK_TICK();
        }
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:311
    public override async DmTask on_end_game(datum_deathmatch_lobby lobby = null)
    {
        foreach (turf turf in Dm.each<turf>(DeathmatchModifierLobbies.Turfs(lobby)))
            turf.RemoveElement(typeof(datum_element_forced_gravity), 0);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:316
public partial class datum_deathmatch_modifier_drop_pod
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:331
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        populate_contents();
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:335
    public override void on_select(datum_deathmatch_lobby lobby = null)
    {
        DeathmatchModifierLobbies.Sign(this, ref signed_lobbies, lobby);
        RegisterSignal(lobby, COMSIG_QDELETING, nameof(remove_lobby));
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:341
    public override void unselect(datum_deathmatch_lobby lobby = null)
    {
        remove_lobby(lobby);
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:344
    [SignalHandler]
    public virtual void remove_lobby(datum_deathmatch_lobby lobby = null, params object[] __extra)
    {
        UnregisterSignal(lobby, COMSIG_QDELETING);
        DeathmatchModifierLobbies.Unsign(this, ref signed_lobbies, lobby);
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:351
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!(drop_pod_cd <= world.time)) // COOLDOWN_FINISHED
            return null;
        bool pod_spawned = false;
        foreach (datum_deathmatch_lobby lobby in Dm.each<datum_deathmatch_lobby>(signed_lobbies))
        {
            if (lobby.playing != DEATHMATCH_PLAYING || lobby.location == null)
                continue;
            float yet_to_spawn = amount is DmList ? rand(Dm.num(amount[1]), Dm.num(amount[2])) : 0;
            for (int attempt = 1; attempt <= 10; attempt++)
            {
                turf to_strike = DeathmatchModifierLobbies.RandomTurf(lobby);
                if (!isopenturf(to_strike) || isgroundlessturf(to_strike))
                    continue;
                atom_movable to_spawn = null;
                if (Dm.length(contents) != 0)
                {
                    var spawn_path = (Type)pick_weight(contents);
                    to_spawn = Dm.@new(spawn_path, to_strike) as atom_movable;
                    if (isliving(to_spawn) && HAS_TRAIT(lobby, TRAIT_DEATHMATCH_EXPLOSIVE_IMPLANTS))
                    {
                        var implant = (obj_item_implant_explosive_deathmatch)Dm.@new(typeof(obj_item_implant_explosive_deathmatch));
                        Waiting.NoSleep(implant.implant((mob_living)to_spawn, null, silent: TRUE, force: TRUE));
                    }
                }
                Waiting.NoSleep(podspawn(Dm.list(
                    Dm.kv("path", drop_pod_type),
                    Dm.kv("target", to_strike),
                    Dm.kv("spawn", to_spawn))));
                pod_spawned = true;
                yet_to_spawn--;
                if (yet_to_spawn == 0)
                    break;
            }
        }

        if (pod_spawned)
            drop_pod_cd = world.time + rand(Dm.num(interval[1]), Dm.num(interval[2])); // COOLDOWN_START
        return null;
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:383
    public virtual void populate_contents()
    {
        contents = typesof(typeof(mob_living_basic_trooper_syndicate)) as DmList;
        foreach (object typepath in Dm.each(contents)) //Make sure to set even weights for the keys or `pick_weight` won't work.
            contents[typepath] = 1;
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:389
public partial class datum_deathmatch_modifier_drop_pod_monsters
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:393
    public override void populate_contents()
    {
        contents = Dm.list(
            Dm.kv(typeof(mob_living_basic_ant), 2),
            Dm.kv(typeof(mob_living_basic_construct_proteon), 2),
            Dm.kv(typeof(mob_living_basic_dark_wizard), 2),
            Dm.kv(typeof(mob_living_basic_flesh_spider), 2),
            Dm.kv(typeof(mob_living_basic_garden_gnome), 2),
            Dm.kv(typeof(mob_living_basic_goose), 2),
            Dm.kv(typeof(mob_living_basic_killer_tomato), 2),
            Dm.kv(typeof(mob_living_basic_leaper), 1),
            Dm.kv(typeof(mob_living_basic_mega_arachnid), 1),
            Dm.kv(typeof(mob_living_basic_mining_goliath), 1),
            Dm.kv(typeof(mob_living_basic_mining_ice_demon), 1),
            Dm.kv(typeof(mob_living_basic_mining_ice_whelp), 1),
            Dm.kv(typeof(mob_living_basic_mining_lobstrosity), 1),
            Dm.kv(typeof(mob_living_basic_mining_mook), 2),
            Dm.kv(typeof(mob_living_basic_mouse_rat), 2),
            Dm.kv(typeof(mob_living_basic_vatbeast), 1),
            Dm.kv(typeof(mob_living_basic_spider_giant_nurse_scrawny), 2),
            Dm.kv(typeof(mob_living_basic_spider_giant_tarantula_scrawny), 2),
            Dm.kv(typeof(mob_living_basic_spider_giant_hunter_scrawny), 2),
            Dm.kv(typeof(mob_living_simple_animal_hostile_ooze), 1));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:416
public partial class datum_deathmatch_modifier_drop_pod_missiles
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:423
    public override void populate_contents()
    {
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:426
public partial class datum_deathmatch_modifier_explode_on_death
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:430
    public override async DmTask on_start_game(datum_deathmatch_lobby lobby = null)
    {
        ADD_TRAIT(lobby, TRAIT_DEATHMATCH_EXPLOSIVE_IMPLANTS, DEATHMATCH_TRAIT);
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:433
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        var implant = (obj_item_implant_explosive_deathmatch)Dm.@new(typeof(obj_item_implant_explosive_deathmatch));
        await implant.implant(player, null, silent: TRUE, force: TRUE);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:437
public partial class datum_deathmatch_modifier_helgrasp
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:441
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        float metabolism_rate = Dm.initial(typeof(datum_reagent_inverse_helgrasp_heretic), (datum_reagent p) => p.metabolization_rate);
        await ((datum_reagents)player.reagents).add_reagent(typeof(datum_reagent_inverse_helgrasp_heretic), Dm.initial(lobby.map, (datum_lazy_template_deathmatch p) => p.automatic_gameend_time) / metabolism_rate);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:444
public partial class datum_deathmatch_modifier_wasted
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:448
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.adjust_drunk_effect(rand(30, 35));
        float metabolism_rate = Dm.initial(typeof(datum_reagent_consumable_ethanol_jack_rose), (datum_reagent p) => p.metabolization_rate);
        await ((datum_reagents)player.reagents).add_reagent(typeof(datum_reagent_consumable_ethanol_jack_rose), Dm.initial(lobby.map, (datum_lazy_template_deathmatch p) => p.automatic_gameend_time) * 0.35f / metabolism_rate);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:452
public partial class datum_deathmatch_modifier_monkeys
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:456
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        //we don't call monkeyize(), because it'd set the player name to a generic "monkey(number)".
        player.set_species(typeof(datum_species_monkey));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:459
public partial class datum_deathmatch_modifier_inverted_movement
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:463
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await player.AddElement(typeof(datum_element_inverted_movement));
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:465
public partial class datum_deathmatch_modifier_minefield
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:469
    public override async DmTask on_start_game(datum_deathmatch_lobby lobby = null)
    {
        var mines = subtypesof(typeof(obj_effect_mine)) as DmList;
        Dm.remove(mines, Dm.list(
            typeof(obj_effect_mine_explosive), //too lethal.
            typeof(obj_effect_mine_kickmine), //will kick the client, lol
            typeof(obj_effect_mine_gas), //Just spawns oxygen.
            typeof(obj_effect_mine_gas_n2o))); //no sleeping please.

        ///1 every 11 turfs, but it will actually spawn fewer mines since groundless and closed turfs are skipped.
        float mines_to_spawn = Dm.length(DeathmatchModifierLobbies.Turfs(lobby)) * 0.09f;
        for (int iteration = 1; iteration <= mines_to_spawn; iteration++)
        {
            turf target_turf = DeathmatchModifierLobbies.RandomTurf(lobby);
            if (!isopenturf(target_turf) || isgroundlessturf(target_turf))
                continue;
            ///don't spawn mine next to player spawns.
            if (Dm.locate_type(typeof(obj_effect_landmark_deathmatch_player_spawn), range(1, target_turf)) != null)
                continue;
            ///skip belt loops or they'll explode right away.
            if (Dm.locate_type(typeof(obj_machinery_conveyor), target_turf.contents) != null)
                continue;
            var mine_path = (Type)pick(mines);
            Dm.@new(mine_path, target_turf);
        }
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:497
public partial class datum_deathmatch_modifier_random
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:502
    public override void on_select(datum_deathmatch_lobby lobby = null)
    {
        ///remove any other global modifier if chosen. It'll pick random ones when the time comes.
        foreach (object modpath in Dm.each(lobby.modifiers))
        {
            var modifier = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modpath];
            if (Dm.truthy(modifier.random_exempted))
                continue;
            modifier.unselect(lobby);
            Dm.remove(lobby.modifiers, modpath);
        }
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:510
    public override async DmTask on_start_game(datum_deathmatch_lobby lobby = null)
    {
        Dm.remove(lobby.modifiers, GetType()); //remove it before attempting to select other modifiers, or they'll fail.

        // tg caches the exempted-free pool in a `var/static`; it is rebuilt here, as the simulation keeps no static state
        var static_pool = (DmList)subtypesof(typeof(datum_deathmatch_modifier));
        foreach (object modpath in Dm.each(static_pool.Copy()))
        {
            if (Dm.truthy(Dm.initial(modpath, (datum_deathmatch_modifier p) => p.random_exempted)))
                Dm.remove(static_pool, modpath);
        }
        var modifiers_pool = static_pool.Copy();
        foreach (object modpath in Dm.each(modifiers_pool))
        {
            var modifier = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modpath];
            if (!Dm.truthy(modifier.selectable(lobby)))
                Dm.remove(modifiers_pool, modpath);
        }

        ///Pick global modifiers at random.
        for (int iteration = 1, n = (int)rand(3, 5); iteration <= n; iteration++)
        {
            var modifier = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[pick_n_take(modifiers_pool)];
            lobby.select_modifier(modifier);
            await modifier.on_start_game(lobby);
            Dm.remove(modifiers_pool, modifier); // tg subtracts the datum, not its path, so nothing is removed (kept as tg has it)
            Dm.remove(modifiers_pool, modifier.blacklisted_modifiers);
            if (Dm.length(modifiers_pool) == 0)
                return;
        }
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:536
public partial class datum_deathmatch_modifier_any_loadout
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:541
    public override object selectable(datum_deathmatch_lobby lobby = null)
    {
        object dot = base.selectable(lobby);
        if (!Dm.truthy(dot))
            return dot;
        return lobby.map.allowed_loadouts;
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:546
    public override void on_select(datum_deathmatch_lobby lobby = null)
    {
        lobby.loadouts = GLOB.deathmatch_game.loadouts;
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:549
    public override void unselect(datum_deathmatch_lobby lobby = null)
    {
        lobby.loadouts = lobby.map.allowed_loadouts;
    }

    // tg: code/modules/deathmatch/deathmatch_modifier.dm:552
    public override object on_map_changed(datum_deathmatch_lobby lobby = null)
    {
        if (lobby.loadouts == GLOB.deathmatch_game.loadouts) //This arena already allows any loadout for some reason.
            lobby.unselect_modifier(this);
        else
            lobby.loadouts = GLOB.deathmatch_game.loadouts;
        return null;
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:559
public partial class datum_deathmatch_modifier_hear_global_chat
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:564
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        player.add_traits(Dm.list(TRAIT_SIXTHSENSE, TRAIT_XRAY_HEARING), DEATHMATCH_TRAIT);
    }
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:566
public partial class datum_deathmatch_modifier_apply_quirks
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:570
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        if (player.client == null)
            return;

        await SSquirks.AssignQuirks(player, player.client);
    }
}

/// <summary>
/// DEVIATION(DV1425): the martial arts the random-martial-arts modifier picks from. tg also lists wrestling; it derives from
/// Goonstation's martial art and is not ported, so the other five keep tg's weights.
/// </summary>
internal static class DeathmatchMartialArts
{
    internal static DmList Weighted() => Dm.list(
        // common
        Dm.kv(typeof(datum_martial_art_cqc), 30),
        Dm.kv(typeof(datum_martial_art_the_sleeping_carp), 30),
        // uncommon
        Dm.kv(typeof(datum_martial_art_boxing_evil), 20),
        // LEGENDARY
        Dm.kv(typeof(datum_martial_art_plasma_fist), 5),
        Dm.kv(typeof(datum_martial_art_psychotic_brawling), 5)); // a complete meme. sometimes you just get hardstunned. sometimes you punch someone across the room
}

// tg: code/modules/deathmatch/deathmatch_modifier.dm:574
public partial class datum_deathmatch_modifier_martial_artistry
{
    // tg: code/modules/deathmatch/deathmatch_modifier.dm:585
    public override async DmTask apply(mob_living_carbon player = null, datum_deathmatch_lobby lobby = null)
    {
        await base.apply(player, lobby);

        var picked_art_path = (Type)pick_weight(DeathmatchMartialArts.Weighted());
        var instantiated_art = (datum_martial_art)Dm.@new(picked_art_path, player);

        if (instantiated_art is datum_martial_art_boxing)
            player.mind.adjust_experience(typeof(datum_skill_athletics), SKILL_EXP_LEGENDARY);

        await instantiated_art.teach(player);

        to_chat(player, span_revenboldnotice(I18n.T(Tx.your_martial_art_is, uppertext(instantiated_art.name))));
    }
}
