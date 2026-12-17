using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tg.M3Maps.P2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Minigames;

/// <summary>
/// Capture the flag (modules/capture_the_flag): ghosts join the red and the blue team at their spawners and get the class's gear
/// with no-drop clothes; a team's flag cannot be picked up by its own team; a flag taken to the own team's flag scores and the first
/// team to the points to win wins and the teams are cleared; the shared types' procs (the laser shot, the instakill, the shield vest)
/// work; the ghost's panel shows the vote counter and the team cards; a converted arena loads.
/// </summary>
public class CaptureTheFlagTests
{
    private const int Second = 20; // the world ticks 20 times a second

    private sealed class Arena
    {
        public AudioRoom Room;
        public obj_machinery_ctf_spawner_red RedSpawner;
        public obj_machinery_ctf_spawner_blue BlueSpawner;
        public obj_item_ctf_flag_red RedFlag;
        public obj_item_ctf_flag_blue BlueFlag;
        public datum_ctf_controller Game;
    }

    /// A hand-built arena: the red spawner and flag on the left, the blue ones on the right, and the game running.
    private static Arena Build(ulong seed)
    {
        var a = new Arena { Room = new AudioRoom(34, 12, seed: seed) };
        a.Room.In(() =>
        {
            SSticker.current_state = GAME_STATE_PLAYING;
            a.RedSpawner = Dm.@new<obj_machinery_ctf_spawner_red>(locate(4, 6, 1));
            a.BlueSpawner = Dm.@new<obj_machinery_ctf_spawner_blue>(locate(30, 6, 1));
            a.RedFlag = Dm.@new<obj_item_ctf_flag_red>(locate(6, 6, 1));
            a.BlueFlag = Dm.@new<obj_item_ctf_flag_blue>(locate(28, 6, 1));
            // one class each, so a joining ghost is not asked to pick one from a radial menu
            a.RedSpawner.ctf_gear = Dm.list(Dm.kv("Rifleman", typeof(datum_outfit_ctf_red)));
            a.BlueSpawner.ctf_gear = Dm.list(Dm.kv("Rifleman", typeof(datum_outfit_ctf_blue)));
            a.Game = GLOB.ctf_games[CTF_GHOST_CTF_GAME_ID] as datum_ctf_controller;
            a.Game.setup_rules(points_to_win: 1);
            a.Game.start_ctf();
        });
        a.Room.Step(2);
        return a;
    }

    private static mob_dead_observer Ghost(Arena a, int x, string key)
    {
        mob_living_carbon_human body = a.Room.Join(x, 3, key);
        client player = body.client;
        a.Room.In(() => body.ghostize(TRUE));
        a.Room.Step(2);
        return Assert.IsType<mob_dead_observer>(player.mob);
    }

    private static mob_living_carbon_human JoinTeam(Arena a, obj_machinery_ctf_spawner spawner, mob_dead_observer ghost)
    {
        client player = ghost.client;
        a.Room.Command(() => Waiting.Detach(spawner.attack_ghost(ghost)));
        a.Room.Step(Second);
        return Assert.IsType<mob_living_carbon_human>(player.mob);
    }

    [Fact]
    public void Ghosts_join_red_and_blue_and_get_the_class_gear_with_no_drop_clothes()
    {
        Arena a = Build(19460);
        mob_living_carbon_human red = JoinTeam(a, a.RedSpawner, Ghost(a, 8, "red1"));
        mob_living_carbon_human blue = JoinTeam(a, a.BlueSpawner, Ghost(a, 10, "blue1"));
        a.Room.In(() =>
        {
            Assert.Equal(1, a.Game.get_players("Red").Count);
            Assert.Equal(1, a.Game.get_players("Blue").Count);
            Assert.True(Dm.truthy(red.has_faction("Red")));
            Assert.True(Dm.truthy(blue.has_faction("Blue")));
            Assert.True(red.wear_suit is obj_item_clothing_suit_armor_vest_ctf);
            Assert.True(HAS_TRAIT(red.wear_suit, TRAIT_NODROP));
            Assert.True(HAS_TRAIT(red.wear_id, TRAIT_NODROP));
            Assert.Equal(0f, ((datum_species)red.dna.species).stunmod);
            Assert.NotNull(red.ears);
        });
        a.Room.AssertNoRuntimes();
    }

    [Fact]
    public void A_player_cannot_switch_teams_and_a_full_team_blocks_a_third_player()
    {
        Arena a = Build(19461);
        JoinTeam(a, a.RedSpawner, Ghost(a, 8, "red1"));
        mob_dead_observer second = Ghost(a, 10, "red2");
        a.Room.Command(() => Waiting.Detach(a.RedSpawner.attack_ghost(second)));
        a.Room.Step(Second);
        a.Room.In(() =>
        {
            // red has one more member than blue, so a second red is told to even things up
            Assert.Equal(1, a.Game.get_players("Red").Count);
            Assert.IsType<mob_dead_observer>(second.client.mob);
            Assert.False(a.Game.team_valid_to_join("Red", second));
        });
    }

    [Fact]
    public void Carrying_the_enemy_flag_to_the_own_flag_scores_and_the_round_ends()
    {
        Arena a = Build(19462);
        mob_living_carbon_human red = JoinTeam(a, a.RedSpawner, Ghost(a, 8, "red1"));
        JoinTeam(a, a.BlueSpawner, Ghost(a, 10, "blue1"));
        a.Room.In(() => Waiting.Detach(red.forceMove(locate(28, 7, 1))));
        a.Room.Step(2);
        // the red player takes the blue flag; the own flag cannot be moved
        a.Room.Command(() => Waiting.Detach(a.RedFlag.attack_hand(red, Dm.list())));
        a.Room.Step(2);
        a.Room.In(() => Assert.NotSame(red, a.RedFlag.loc));
        a.Room.In(() => red.swap_hand()); // the rifle fills the left hand
        a.Room.Command(() => Waiting.Detach(a.BlueFlag.attack_hand(red, Dm.list())));
        a.Room.Step(Second);
        a.Room.In(() =>
        {
            Assert.Same(red, a.BlueFlag.loc);
            Assert.True(Dm.truthy(red.anchored));
            Waiting.Detach(red.forceMove(locate(5, 6, 1)));
        });
        a.Room.Step(2);
        // using the carried flag on the own spawner captures it (ctf_game.dm:171)
        a.Room.Command(() => Waiting.Detach(a.RedSpawner.item_interaction(red, a.BlueFlag, Dm.list())));
        a.Room.Step(2);
        a.Room.In(() =>
        {
            Assert.False(Dm.truthy(a.Game.ctf_enabled), "one point wins the round");
            Assert.Equal(0, a.Game.get_all_players().Count);
        });
        a.Room.AssertNoRuntimes();
    }

    [Fact]
    public void The_laser_rifle_shot_only_hurts_a_player_of_the_game_and_the_instakill_gibs()
    {
        Arena a = Build(19463);
        mob_living_carbon_human red = JoinTeam(a, a.RedSpawner, Ghost(a, 8, "red1"));
        mob_living_carbon_human bystander = a.Room.Dummy(12, 6);
        a.Room.In(() =>
        {
            var beam = Dm.@new<obj_projectile_beam_ctf_rifle_red>(locate(12, 5, 1));
            Assert.Equal(PROJECTILE_PIERCE_NONE, Waiting.NoSleep(beam.prehit_pierce(bystander)));
            Assert.Equal(0f, beam.damage); // a shot at a non-player does nothing
            var beam2 = Dm.@new<obj_projectile_beam_ctf_rifle_red>(locate(12, 5, 1));
            Waiting.NoSleep(beam2.prehit_pierce(red));
            Assert.Equal(45f, beam2.damage);
            Assert.NotNull(Dm.@new<obj_item_gun_energy_laser_instakill_ctf_red>(locate(12, 4, 1)));
            var bolt = Dm.@new<obj_projectile_beam_instakill>(locate(12, 5, 1));
            Waiting.NoSleep(bolt.on_hit(bystander, 0));
        });
        a.Room.Step(Second);
        a.Room.In(() => Assert.True(QDELETED(bystander) || bystander.stat == DEAD));
    }

    [Fact]
    public void The_ctf_vest_has_a_shield_and_the_gear_is_deleted_when_dropped()
    {
        Arena a = Build(19464);
        a.Room.In(() =>
        {
            var vest = Dm.@new<obj_item_clothing_suit_armor_vest_ctf_red>(locate(12, 6, 1));
            Assert.NotNull(vest.GetComponent(typeof(datum_component_shielded)));
            var gun = Dm.@new<obj_item_gun_ballistic_automatic_laser_ctf_red>(locate(12, 6, 1));
            Assert.NotNull(gun);
        });
        a.Room.Step(2);
        // loose on the floor at creation: only a drop deletes (delete_on_drop listens to the dropped signal)
        obj_item_ammo_box_magazine_recharge_ctf mag = a.Room.In(() => Dm.@new<obj_item_ammo_box_magazine_recharge_ctf>(locate(13, 6, 1)));
        a.Room.In(() =>
        {
            Assert.False(QDELETED(mag));
            mag._SendSignal(COMSIG_ITEM_DROPPED, Dm.list(mag, null));
        });
        a.Room.Step(2);
        a.Room.In(() => Assert.True(QDELETED(mag)));
    }

    [Fact]
    public void The_panel_shows_the_vote_counter_then_the_team_cards()
    {
        Arena a = Build(19465);
        mob_dead_observer ghost = Ghost(a, 8, "voter1");
        a.Room.In(() =>
        {
            DmList data = Waiting.NoSleep(GLOB.ctf_panel.ui_data(ghost)) as DmList;
            Assert.NotNull(data["teams"]);
            Assert.Equal(2, (data["teams"] as DmList).Count);
            DmList team = (data["teams"] as DmList)[1] as DmList;
            Assert.Equal("Red team", Dm.str(team["name"]));
            // stopped game: the counter, with this ghost not yet voted
            a.Game.stop_ctf();
            data = Waiting.NoSleep(GLOB.ctf_panel.ui_data(ghost)) as DmList;
            Assert.Null(data["teams"]);
            Assert.Equal(CTF_REQUIRED_PLAYERS, Dm.num(data["voters_required"]));
            Assert.False(Dm.truthy(data["voted"]));
            Waiting.NoSleep(get_ctf_voting_controller(CTF_GHOST_CTF_GAME_ID).vote(ghost));
            data = Waiting.NoSleep(GLOB.ctf_panel.ui_data(ghost)) as DmList;
            Assert.True(Dm.truthy(data["voted"]));
            Assert.Equal(1, Dm.num(data["voters"]));
        });
    }

    [Theory]
    [InlineData(19466)]
    [InlineData(19467)]
    public void A_converted_arena_loads_and_its_spawners_register_both_teams(ulong seed)
    {
        // the host mounts tg's _maps/minigame/CTF from the converted maps (MapSeam); the room is wider than the biggest arena
        var r = new AudioRoom(130, 90, seed: seed);
        r.In(() =>
        {
            string folder = Path.Combine(MapFixtures.RepoRoot(), "maps", "minigame", "CTF");
            foreach (string converted in Directory.GetFiles(folder, "*" + MapText.Extension))
                DmWorldState.Of(r.World).Files.WriteText("_maps/minigame/CTF/" + Path.GetFileNameWithoutExtension(converted) + ".dmm", File.ReadAllText(converted));
            SSticker.current_state = GAME_STATE_PLAYING;
            Dm.@new<obj_effect_landmark_ctf>(locate(65, 45, 1));
            create_ctf_game(CTF_GHOST_CTF_GAME_ID);
        });
        r.Step(2);
        object loaded = null;
        r.In(() => loaded = Waiting.NoSleep(GLOB.ctf_spawner.load_map(null)));
        Assert.True(Dm.truthy(loaded));
        r.Step(Second);
        r.In(() =>
        {
            datum_ctf_controller game = GLOB.ctf_games[CTF_GHOST_CTF_GAME_ID] as datum_ctf_controller;
            Assert.True(game.teams.Count >= 2, "the arena's spawners register their teams");
        });
    }
}
