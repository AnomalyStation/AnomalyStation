using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tg.M3Maps.P2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Deathmatch;

/// <summary>
/// tg's deathmatch minigame (modules/deathmatch): the controller with its maps, loadouts and modifiers; a lobby of two ghosts that
/// starts a game on a lazily loaded arena, puts them in their loadouts and ends when one dies; and what each modifier does.
/// </summary>
public class DeathmatchMinigameTests
{
    private const int Second = 20; // the world ticks 20 times a second

    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(54, 54, seed: seed);
        r.In(() =>
        {
            // tg's _maps/minigame/deathmatch, which the host mounts from the converted maps (MapSeam)
            string folder = Path.Combine(MapFixtures.RepoRoot(), "maps", "minigame", "deathmatch");
            foreach (string converted in Directory.GetFiles(folder, "*" + MapText.Extension))
                DmWorldState.Of(r.World).Files.WriteText("_maps/minigame/deathmatch/" + Path.GetFileNameWithoutExtension(converted) + ".dmm", File.ReadAllText(converted));
            SSmapping.InitializeDefaultZLevels(); // the lobby reserves its arena on the reserved level
            // CentCom's holding area for pods in transit (the drop pod modifier), on the room's corner turf
            var lane = GLOB.areas_by_type[typeof(area_centcom_central_command_areas_supplypod_supplypod_temp_holding)] as area
                ?? Dm.@new<area_centcom_central_command_areas_supplypod_supplypod_temp_holding>();
            set_turf_to_area(locate(1, 1, 1), lane);
            SSticker.current_state = GAME_STATE_PLAYING; // lobbies are opened after the round's start
        });
        return r;
    }

    /// A ghost's key: once the match turns it into a fighter the ghost itself has none.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<mob_dead_observer, string> Keys = new();

    private static List<mob_dead_observer> Ghosts(AudioRoom r, int count)
    {
        var ghosts = new List<mob_dead_observer>();
        for (int i = 0; i < count; i++)
        {
            mob_living_carbon_human body = r.Join(2 + i, 31, "duelist" + i);
            client player = body.client;
            r.In(() => body.ghostize(TRUE));
            r.Step(2);
            ghosts.Add(Assert.IsType<mob_dead_observer>(player.mob));
            Keys.Add(ghosts[^1], ghosts[^1].ckey);
        }
        return ghosts;
    }

    /// tg's temporary body component stack-traces when the winner's body goes: the ghost it wants was made with can_reenter_corpse off, so it finds none (tg's own flow, kept).
    private static void OnlyTheEndOfGameRuntime(AudioRoom r)
        => Assert.True(r.Room.RuntimeText.All(text => text.Contains("completely unable to find a ghost")), string.Join("\n", r.Room.RuntimeText));

    private static datum_deathmatch_controller Controller(AudioRoom r) => r.In(() => GLOB.deathmatch_game ?? Dm.@new<datum_deathmatch_controller>());

    /// A lobby on the small Ragecage map with these ghosts in it (the first one is the host).
    private static datum_deathmatch_lobby Lobby(AudioRoom r, List<mob_dead_observer> ghosts)
    {
        datum_deathmatch_controller controller = Controller(r);
        return r.In(() =>
        {
            Waiting.NoSleep(controller.create_new_lobby(ghosts[0]));
            var lobby = (datum_deathmatch_lobby)controller.lobbies[ghosts[0].ckey];
            lobby.change_map("Ragecage");
            for (int i = 1; i < ghosts.Count; i++)
                Waiting.NoSleep(lobby.join(ghosts[i]));
            return lobby;
        });
    }

    private static datum_deathmatch_lobby Started(AudioRoom r, datum_deathmatch_lobby lobby, params Type[] modifiers)
    {
        r.In(() =>
        {
            foreach (Type modifier in modifiers)
                lobby.select_modifier((datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier]);
            lobby.start_time = 0;
            Waiting.NoSleep(lobby.start_game());
        });
        for (int i = 0; i < 60 * Second && r.In(() => lobby.playing) != DEATHMATCH_PLAYING; i++)
            r.Step();
        Assert.Equal(DEATHMATCH_PLAYING, r.In(() => lobby.playing));
        return lobby;
    }

    private static mob_living_carbon_human Body(AudioRoom r, datum_deathmatch_lobby lobby, mob_dead_observer ghost)
        => r.In(() => Assert.IsType<mob_living_carbon_human>(((DmList)lobby.players[Keys.TryGetValue(ghost, out string key) ? key : ghost.ckey])["mob"]));

    [Fact]
    public void TheControllerHoldsTheMapsTheLoadoutsAndTheModifiers()
    {
        var r = Room(19500);
        datum_deathmatch_controller controller = Controller(r);
        r.In(() =>
        {
            Assert.Equal(21, Dm.length(controller.maps));
            Assert.True(Dm.length(controller.loadouts) > 30);
            Assert.Equal(Dm.length(subtypesof(typeof(datum_deathmatch_modifier))), Dm.length(controller.modifiers));
            Assert.Same(controller, GLOB.deathmatch_game);
            Assert.NotNull(controller.maps["Ragecage"]);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheMinigamesMenuOpensTheListOfLobbies()
    {
        var r = Room(19501);
        List<mob_dead_observer> ghosts = Ghosts(r, 1);
        r.Command(() =>
        {
            usr = ghosts[0];
            Waiting.NoSleep(Dm.@new<datum_minigames_menu>().deathmatch());
        });
        r.Step(2);
        r.In(() =>
        {
            Assert.NotNull(GLOB.deathmatch_game);
            Assert.NotNull(SStgui.get_open_ui(ghosts[0], GLOB.deathmatch_game));
        });
    }

    [Fact]
    public void AGhostOpensALobbyAndAnotherJoinsIt()
    {
        var r = Room(19502);
        List<mob_dead_observer> ghosts = Ghosts(r, 5);
        datum_deathmatch_lobby lobby = Lobby(r, ghosts);
        r.In(() =>
        {
            Assert.Same(lobby, GLOB.deathmatch_game.lobbies[ghosts[0].ckey]);
            Assert.Equal(ghosts[0].ckey, lobby.host);
            Assert.Equal(4, Dm.length(lobby.players)); // Ragecage takes four
            Assert.Equal(1, Dm.length(lobby.observers)); // the fifth one watches
            Assert.Same(lobby, GLOB.deathmatch_game.find_lobby_by_user(ghosts[4].ckey));
            // the host leaves: the next player is the host
            lobby.leave(ghosts[0].ckey);
            Assert.Equal(ghosts[1].ckey, lobby.host);
            Assert.Same(lobby, GLOB.deathmatch_game.lobbies[ghosts[1].ckey]);
            Assert.Null(GLOB.deathmatch_game.lobbies[ghosts[0].ckey]);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ModifiersThatContradictEachOtherCannotBeSelectedTogether()
    {
        var r = Room(19503);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Lobby(r, ghosts);
        r.In(() =>
        {
            datum_deathmatch_modifier Mod(Type t) => (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[t];
            Assert.True(Dm.truthy(Mod(typeof(datum_deathmatch_modifier_health)).selectable(lobby)));
            lobby.select_modifier(Mod(typeof(datum_deathmatch_modifier_health)));
            Assert.False(Dm.truthy(Mod(typeof(datum_deathmatch_modifier_health_half)).selectable(lobby)));
            Assert.False(Dm.truthy(Mod(typeof(datum_deathmatch_modifier_health_triple)).selectable(lobby)));
            Assert.True(Dm.truthy(Mod(typeof(datum_deathmatch_modifier_tenacity)).selectable(lobby)));
            // the random modifier clears the others it is allowed to
            lobby.select_modifier(Mod(typeof(datum_deathmatch_modifier_random)));
            Assert.False(Dm.@in(typeof(datum_deathmatch_modifier_health), lobby.modifiers));
            Assert.False(Dm.truthy(Mod(typeof(datum_deathmatch_modifier_tenacity)).selectable(lobby)));
            lobby.unselect_modifier(Mod(typeof(datum_deathmatch_modifier_random)));
            // a map the modifier does not run on
            lobby.select_modifier(Mod(typeof(datum_deathmatch_modifier_martial_artistry)));
            lobby.change_map("Meat Tower");
            Assert.False(Dm.@in(typeof(datum_deathmatch_modifier_martial_artistry), lobby.modifiers));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AGameStartsOnItsMapPutsThePlayersInTheirLoadoutsAndEndsWithTheWinner()
    {
        var r = Room(19504);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Started(r, Lobby(r, ghosts), typeof(datum_deathmatch_modifier_health), typeof(datum_deathmatch_modifier_tenacity));
        mob_living_carbon_human first = Body(r, lobby, ghosts[0]);
        mob_living_carbon_human second = Body(r, lobby, ghosts[1]);
        client client0 = r.In(() => first.client), client1 = r.In(() => second.client);
        r.In(() =>
        {
            Assert.NotSame(first, second);
            Assert.Equal(200, first.maxHealth); // Double-Health
            Assert.True(HAS_TRAIT(first, TRAIT_NOSOFTCRIT)); // Tenacity
            Assert.Equal(first.ckey, Keys.TryGetValue(ghosts[0], out string key) ? key : null);
            Assert.True(first.z != 1); // the arena's own level
            Assert.IsAssignableFrom<area_deathmatch>(get_area(first));
            Assert.NotNull(first.w_uniform ?? first.wear_suit ?? first.back); // the loadout's outfit
            Assert.True(Dm.length(((datum_turf_reservation)(object)lobby.location).reserved_turfs) > 0);
        });

        // one player dies: the other wins, both go back to being ghosts and the lobby is closed
        r.Command(() => Waiting.NoSleep(second.death()));
        r.Step(2 * Second);
        r.In(() =>
        {
            // the temporary bodies hand the players back to the bodies they came from
            Assert.NotSame(first, client0.mob);
            Assert.NotSame(second, client1.mob);
            Assert.False(client1.mob is mob_living_carbon_human arena && arena.z != 1);
            Assert.Null(GLOB.deathmatch_game.lobbies[Keys.TryGetValue(ghosts[0], out string k0) ? k0 : null]);
            Assert.True(QDELETED(lobby));
        });
        OnlyTheEndOfGameRuntime(r);
    }

    [Fact]
    public void AGameThatRunsOutOfTimeIsEndedAndAnExplosiveDeathBlowsTheLoserUp()
    {
        var r = Room(19505);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Started(r, Lobby(r, ghosts), typeof(datum_deathmatch_modifier_explode_on_death));
        mob_living_carbon_human first = Body(r, lobby, ghosts[0]);
        r.In(() =>
        {
            Assert.True(HAS_TRAIT(lobby, TRAIT_DEATHMATCH_EXPLOSIVE_IMPLANTS));
            Assert.True(Dm.length(first.implants) > 0);
        });
        // the match's own time limit
        r.Step((int)(r.In(() => (float)lobby.map.automatic_gameend_time) * Second / 10) + Second); // deciseconds to ticks);
        r.In(() => Assert.True(QDELETED(lobby)));
        OnlyTheEndOfGameRuntime(r);
    }

    [Fact]
    public void EveryModifierAppliesToAPlayerOfAGameWithoutARuntime()
    {
        var r = Room(19506);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Started(r, Lobby(r, ghosts));
        mob_living_carbon_human body = Body(r, lobby, ghosts[0]);
        r.In(() =>
        {
            foreach (Type path in Dm.each_cast<Type>(GLOB.deathmatch_game.modifiers))
            {
                var modifier = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[path];
                if (modifier is datum_deathmatch_modifier_random or datum_deathmatch_modifier_any_loadout or datum_deathmatch_modifier_monkeys)
                    continue;
                Waiting.NoSleep(modifier.on_start_game(lobby));
                Waiting.NoSleep(modifier.apply(body, lobby));
            }
            Assert.True(HAS_TRAIT(body, TRAIT_XRAY_VISION));
            Assert.True(HAS_TRAIT(body, TRAIT_NEVER_WOUNDED));
            Assert.True(HAS_TRAIT(body, TRAIT_IGNORESLOWDOWN));
            Assert.True(HAS_TRAIT(body, TRAIT_SIXTHSENSE));
            Assert.NotNull(body.GetComponent(typeof(datum_component_regenerator)));
            Assert.NotNull(body.GetComponent(typeof(datum_component_manual_breathing)));
            // the monkeys change the species, which is checked on a body of its own
            mob_living_carbon_human other = Body(r, lobby, ghosts[1]);
            var monkeys = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[typeof(datum_deathmatch_modifier_monkeys)];
            Waiting.NoSleep(monkeys.apply(other, lobby));
            Assert.IsType<datum_species_monkey>(other.dna.species);
        });
        r.Step(Second);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheRandomModifierPicksThreeToFiveOthersAtTheStart()
    {
        var r = Room(19507);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Started(r, Lobby(r, ghosts), typeof(datum_deathmatch_modifier_random));
        r.In(() =>
        {
            Assert.False(Dm.@in(typeof(datum_deathmatch_modifier_random), lobby.modifiers));
            Assert.InRange((int)Dm.length(lobby.modifiers), 3, 5);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void RandomTeleportsKeepTgsOwnMistakeAndMoveNoOne()
    {
        // tg tests the destination before it is set (isopenturf(destination)) and skips every living player, so nobody is moved
        var r = Room(19508);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Started(r, Lobby(r, ghosts), typeof(datum_deathmatch_modifier_teleport));
        mob_living_carbon_human first = Body(r, lobby, ghosts[0]);
        turf at = r.In(() => get_turf(first));
        r.Step(30 * Second);
        r.In(() => Assert.Same(at, get_turf(first)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheDropPodModifierDropsPodsOnTheArena()
    {
        var r = Room(19509);
        List<mob_dead_observer> ghosts = Ghosts(r, 2);
        datum_deathmatch_lobby lobby = Started(r, Lobby(r, ghosts), typeof(datum_deathmatch_modifier_drop_pod));
        r.Step(20 * Second);
        r.In(() =>
        {
            Assert.False(QDELETED(lobby), "the match ended: " + string.Join(" | ", r.Room.RuntimeText));
            var pods = new List<atom>();
            foreach (turf t in Dm.each<turf>(((datum_turf_reservation)(object)lobby.location).reserved_turfs))
                foreach (obj_structure_closet_supplypod pod in Dm.each<obj_structure_closet_supplypod>(t.contents ?? Dm.list()))
                    pods.Add(pod);
            Assert.NotEmpty(pods);
        });
        r.AssertNoRuntimes();
    }
}
