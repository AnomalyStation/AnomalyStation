using System.Reflection;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A loaded gun fires along the crosshair whatever is or is not under it, as in any shooter: a wall 60 tiles off, open space, the sky, the map's edge, the ceiling,
/// one's own feet, a wall or a thing at arm's length, a window, a man, another floor through a hole, standing or on the run. The presses and the held trigger are a
/// real client session's against a real server, with the targets that the client's own picker names; every kind of firearm is tried, and at the far wall every type.
/// </summary>
public class GunsFireAlongTheCrosshairGameplayTests(ITestOutputHelper output)
{
    /// <summary>One gun of each kind that fires by its own rules.</summary>
    public static readonly Type[] Kinds =
    [
        typeof(obj_item_gun_ballistic_automatic_pistol), typeof(obj_item_gun_ballistic_automatic_pistol_aps), typeof(obj_item_gun_ballistic_automatic_pistol_deagle),
        typeof(obj_item_gun_ballistic_revolver), typeof(obj_item_gun_ballistic_revolver_c38_detective),
        typeof(obj_item_gun_ballistic_shotgun), typeof(obj_item_gun_ballistic_shotgun_doublebarrel), typeof(obj_item_gun_ballistic_shotgun_automatic_combat), typeof(obj_item_gun_ballistic_shotgun_bulldog),
        typeof(obj_item_gun_ballistic_rifle_boltaction), typeof(obj_item_gun_ballistic_rifle_sniper_rifle), typeof(obj_item_gun_ballistic_rifle_rebarxbow_syndie),
        typeof(obj_item_gun_ballistic_automatic_wt550), typeof(obj_item_gun_ballistic_automatic_tommygun), typeof(obj_item_gun_ballistic_automatic_proto), typeof(obj_item_gun_ballistic_automatic_mini_uzi),
        typeof(obj_item_gun_ballistic_automatic_c20r_unrestricted), typeof(obj_item_gun_ballistic_automatic_m90_unrestricted), typeof(obj_item_gun_ballistic_automatic_ar),
        typeof(obj_item_gun_ballistic_automatic_l6_saw_unrestricted), typeof(obj_item_gun_energy_minigun),
        typeof(obj_item_gun_ballistic_revolver_grenadelauncher_unrestricted), typeof(obj_item_gun_ballistic_rocketlauncher_unrestricted),
        typeof(obj_item_gun_ballistic_automatic_pistol_toy), typeof(obj_item_gun_ballistic_automatic_toy), typeof(obj_item_gun_ballistic_shotgun_toy_crossbow), typeof(obj_item_gun_ballistic_automatic_l6_saw_toy_unrestricted),
        typeof(obj_item_gun_ballistic_bow_longbow),
        typeof(obj_item_gun_energy_laser), typeof(obj_item_gun_energy_e_gun), typeof(obj_item_gun_energy_taser), typeof(obj_item_gun_energy_disabler), typeof(obj_item_gun_energy_disabler_smg),
        typeof(obj_item_gun_energy_laser_cybersun_unrestricted), typeof(obj_item_gun_energy_laser_musket_repeater), typeof(obj_item_gun_energy_laser_scatter), typeof(obj_item_gun_energy_pulse), typeof(obj_item_gun_energy_ionrifle),
        typeof(obj_item_gun_energy_lasercannon), typeof(obj_item_gun_energy_printer), typeof(obj_item_gun_energy_tesla_cannon), typeof(obj_item_gun_energy_photon),
        typeof(obj_item_gun_energy_recharge_kinetic_accelerator), typeof(obj_item_gun_energy_recharge_ebow), typeof(obj_item_gun_energy_plasmacutter), typeof(obj_item_gun_energy_temperature),
        typeof(obj_item_gun_magic_wand_fireball), typeof(obj_item_gun_magic_wand_arcane_barrage), typeof(obj_item_gun_magic_staff_chaos), typeof(obj_item_gun_magic_hook_debug),
        typeof(obj_item_gun_syringe), typeof(obj_item_gun_syringe_rapidsyringe), typeof(obj_item_gun_syringe_blowgun), typeof(obj_item_gun_chem),
    ];

    /// <summary>The guns that by a rule of their own do not fire at a wall when a hand pulls the trigger, and that rule.</summary>
    private static readonly Dictionary<Type, string> Refuse = new()
    {
        [typeof(obj_item_gun_ballistic_automatic_pistol_stickman)] = "it slips out of the hand",
        [typeof(obj_item_gun_ballistic_revolver_grenadelauncher_underbarrel)] = "it is a part of another gun",
        [typeof(obj_item_gun_ballistic_revolver_russian)] = "it fires at its holder only",
        [typeof(obj_item_gun_ballistic_revolver_russian_soul)] = "it fires at its holder only",
        [typeof(obj_item_gun_blastcannon)] = "it needs a bomb",
        [typeof(obj_item_gun_energy_dueling)] = "it fires in a duel only",
        [typeof(obj_item_gun_energy_e_gun_turret)] = "a turret's gun has no trigger",
        [typeof(obj_item_gun_energy_event_horizon)] = "it fires through its scope only",
        [typeof(obj_item_gun_energy_recharge_shrink_ray_one_shot)] = "a shot costs more than its cell holds",
        [typeof(obj_item_gun_grenadelauncher)] = "it throws its grenade",
        [typeof(obj_item_gun_magic)] = "the base of the wands and staffs has no spell",
        [typeof(obj_item_gun_medbeam)] = "it heals somebody",
        [typeof(obj_item_gun_medbeam_mech)] = "it heals somebody",
        [typeof(obj_item_gun_medbeam_mod)] = "it heals somebody",
    };

    /// <summary>What takes a gun, opens or answers when a hand with a gun in it uses it, and what does not.</summary>
    private static readonly Type[] Things =
    [
        typeof(obj_structure_table), typeof(obj_structure_rack), typeof(obj_structure_closet), typeof(obj_structure_closet_secure_closet_armory1), typeof(obj_structure_closet_crate), typeof(obj_structure_guncase),
        typeof(obj_structure_displaycase), typeof(obj_structure_safe), typeof(obj_structure_filingcabinet), typeof(obj_structure_extinguisher_cabinet), typeof(obj_structure_bed), typeof(obj_structure_grille),
        typeof(obj_structure_girder), typeof(obj_structure_window_reinforced_fulltile), typeof(obj_structure_guillotine), typeof(obj_structure_altar_of_gods), typeof(obj_structure_reagent_dispensers_fueltank),
        typeof(obj_machinery_recharger), typeof(obj_machinery_computer_crew), typeof(obj_machinery_vending_cola), typeof(obj_machinery_door_airlock), typeof(obj_machinery_disposal_bin), typeof(obj_machinery_autolathe),
        typeof(obj_machinery_washing_machine), typeof(obj_machinery_microwave), typeof(obj_machinery_photocopier), typeof(obj_machinery_power_apc), typeof(obj_machinery_suit_storage_unit), typeof(obj_machinery_biogenerator),
        typeof(obj_machinery_smartfridge), typeof(obj_item_storage_backpack), typeof(obj_item_storage_toolbox), typeof(obj_item_gun_ballistic_automatic_pistol), typeof(obj_item_modular_computer_pda),
    ];

    public static TheoryData<Place, bool> Places()
    {
        var rows = new TheoryData<Place, bool>();
        foreach (Place place in Enum.GetValues<Place>())
        {
            if (place is Place.ThingAtTheNose or Place.ManAtTheNose)
                continue;
            if (place != Place.OnTheRun)
                rows.Add(place, false);
            rows.Add(place, true);
        }
        return rows;
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void Every_kind_of_gun_fires_along_the_crosshair(Place place, bool held)
    {
        using var range = new Range(place, 4000 + (ulong)place);
        // a plasma cutter in reach of a window is its welder, unless in combat mode (the next test)
        range.AssertAll(Kinds.Where(k => k != typeof(obj_item_gun_energy_plasmacutter) || place is not (Place.WindowAtTheNose or Place.UnhittableAtTheNose)), held, output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void In_combat_mode_a_gun_fires_at_anything_in_reach(bool held)
    {
        using var range = new Range(Place.ThingAtTheNose, 4200);
        range.AssertAll([typeof(obj_item_gun_ballistic_automatic_pistol), typeof(obj_item_gun_ballistic_automatic_tommygun), typeof(obj_item_gun_ballistic_automatic_ar), typeof(obj_item_gun_energy_plasmacutter)],
            held, output, Things);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Every_gun_there_is_fires_at_a_wall_sixty_tiles_away(bool held)
    {
        using var range = new Range(Place.FarWall, 4100);
        range.AssertAll(typeof(obj_item_gun).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(obj_item_gun)) && !Attribute.IsDefined(t, typeof(DmInertAttribute), inherit: false))
            .OrderBy(t => t.Name, StringComparer.Ordinal), held, output);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void With_infinite_ammo_an_empty_gun_fires_and_stays_full(bool held)
    {
        using var range = new Range(Place.FarWall, 4300) { Infinite = true };
        range.AssertAll(Kinds.Where(k => !k.IsAssignableTo(typeof(obj_item_gun_syringe)) && k != typeof(obj_item_gun_chem)), held, output); // (syringes run out as ever)
    }

    [Theory]
    [InlineData(typeof(obj_item_gun_ballistic_automatic_pistol))]
    [InlineData(typeof(obj_item_gun_ballistic_rifle_boltaction))]
    [InlineData(typeof(obj_item_gun_energy_laser))]
    public void A_shot_at_the_far_wall_hits_the_man_who_stands_in_its_way_forty_tiles_off(Type gun)
    {
        using var range = new Range(Place.FarWall, 4500);
        range.AssertHits(gun, 40);
    }

    /// <summary>The first round leaves as soon as the press arrives, the others by the gun's own clock (in ticks of 50 ms), whatever the ping: none, 100 ms, one that wavers, over 200 ms.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public void A_held_trigger_keeps_an_even_rhythm_whatever_the_ping(int least, int most)
    {
        using var range = new Range(Place.OnTheRun, 4600, (least, most));
        range.AssertRhythm(most, output, (typeof(obj_item_gun_ballistic_automatic_tommygun), [2]), (typeof(obj_item_gun_ballistic_automatic_wt550), [6]), (typeof(obj_item_gun_ballistic_automatic_l6_saw_unrestricted), [4]),
            (typeof(obj_item_gun_energy_disabler_smg), [3]), (typeof(obj_item_gun_ballistic_automatic_m90_unrestricted), [4, 4, 8]), (typeof(obj_item_gun_ballistic_automatic_c20r_unrestricted), [4, 4, 8]));
    }

    /// <summary>
    /// The client shows a round in the frame of the press, and each round of a held trigger, before the server's word of it: the very rounds that the gun then fires, in the very ticks,
    /// and the server's flash, kick and sound of each are known for its own.
    /// </summary>
    [Theory]
    [InlineData(Place.FarWall, 0)]
    [InlineData(Place.FarWall, 2)]
    [InlineData(Place.FarWall, 4)]
    [InlineData(Place.WallAtTheNose, 2)]
    [InlineData(Place.OnTheRun, 2)]
    [InlineData(Place.ThingAtTheNose, 2)] // in combat mode
    [InlineData(Place.ManAtTheNose, 2)]
    public void What_the_client_shows_ahead_is_what_the_gun_fires(Place place, int latency)
    {
        using var range = new Range(place, 4700, (latency / 2, latency / 2));
        range.AssertShownAhead(Kinds, 30, output);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void The_client_shows_no_shot_of_an_empty_magazine(int latency)
    {
        using var range = new Range(Place.FarWall, 4800, (latency / 2, latency / 2));
        range.AssertShownAhead([typeof(obj_item_gun_ballistic_automatic_tommygun), typeof(obj_item_gun_ballistic_automatic_c20r_unrestricted), typeof(obj_item_gun_energy_disabler_smg)], 140, output);
    }

    private sealed class Range(Place place, ulong seed, (int Least, int Most) latency = default) : CrosshairRange(place, seed, latency)
    {
        private bool _infinite;

        /// <summary>The dev command's infinite ammo: her gun is emptied before she pulls the trigger.</summary>
        public bool Infinite
        {
            init
            {
                _infinite = value;
                using (_w.World.Enter())
                    DevCommands.InfiniteAmmo(_mob);
            }
        }

        // ---- the guns ----

        // The gun in her hand, loaded and ready, with a pin that lets anybody fire
        private obj_item_gun Arm(Type type)
        {
            obj_item_gun gun;
            using (_w.World.Enter())
            {
                if (type == typeof(obj_item_gun_energy_minigun))
                {
                    var pack = Dm.@new<obj_item_minigunpack>(get_turf(_mob));
                    Waiting.NoSleep(_mob.equip_to_slot_or_del(pack, ITEM_SLOT_BACK));
                    gun = pack.gun as obj_item_gun;
                    pack.armed = TRUE;
                }
                else
                    gun = (obj_item_gun)Dm.@new(type, get_turf(_mob));
                if (gun.pin is obj_item_firing_pin own && own.GetType() != typeof(obj_item_firing_pin))
                {
                    own.gun_remove();
                    qdel(own);
                }
                if (gun.pin == null)
                    Waiting.NoSleep(Dm.@new<obj_item_firing_pin>(gun).gun_insert(new_gun: gun, starting: TRUE));
                Waiting.NoSleep(_mob.put_in_inactive_hand(gun)); // a bow takes its arrow in the off hand
            }
            _w.Run(2);
            using (_w.World.Enter())
            {
                obj_item load = gun switch
                {
                    obj_item_gun_ballistic_bow { chambered: null } => Dm.@new<obj_item_ammo_casing_arrow>(get_turf(_mob)),
                    obj_item_gun_ballistic { magazine: null, accepted_magazine_type: Type box } => (obj_item)Dm.@new(box, get_turf(_mob)),
                    obj_item_gun_syringe_dna => Dm.@new<obj_item_dnainjector>(get_turf(_mob)),
                    obj_item_gun_syringe => Dm.@new<obj_item_reagent_containers_syringe>(get_turf(_mob)),
                    obj_item_gun_grenadelauncher => Dm.@new<obj_item_grenade_smokebomb>(get_turf(_mob)),
                    _ => null,
                };
                if (load != null)
                    Waiting.Detach(gun.item_interaction(_mob, load, Dm.list()));
                _mob.swap_hand();
            }
            _w.Run(2);
            using (_w.World.Enter())
            {
                if (gun is obj_item_gun_ballistic_bow { chambered: not null } or obj_item_gun_energy_tesla_cannon)
                    Waiting.Detach(gun.attack_self(_mob)); // draws the string, unfolds the stock
                if (gun is obj_item_gun_ballistic { magazine: obj_item_ammo_box_magazine box } filled)
                {
                    if (box.ammo_count() == 0)
                        box.top_off();
                    filled.chamber_round();
                }
                if (gun is obj_item_gun_energy_laser_musket { cell: obj_item_stock_parts_power_store_cell cell })
                    cell.charge = cell.maxcharge; // cranked
                if (gun is obj_item_gun_energy_wormhole_projector projector)
                    projector.firing_core = TRUE;
                if (gun is obj_item_gun_energy_gravity_gun gravity)
                    gravity.firing_core = TRUE;
                Waiting.Detach(gun.recharge_newshot());
            }
            // a stock unfolds, a kinetic accelerator charges
            _w.Run(gun is obj_item_gun_energy_tesla_cannon ? 2 * Second : 2);
            for (int waited = 0; waited < 6 * Second && !IsLoaded(gun); waited += 5)
                _w.Run(5);
            return gun;
        }

        private bool IsLoaded(obj_item_gun gun)
        {
            using (_w.World.Enter())
                return !QDELETED(gun) && (gun is not obj_item_gun_energy { cell: null }) && Dm.truthy(gun.can_shoot());
        }

        // the rounds left to fire, no spent casing among them; -1 for a gun that has no such number or fills by itself (a minigun from its pack)
        private static float RoundsOf(obj_item_gun gun) => gun switch
        {
            obj_item_gun_energy { selfcharge: not 0 } or obj_item_gun_energy { cell: obj_item_stock_parts_power_store_cell_infinite } or obj_item_gun_energy_recharge or obj_item_gun_energy_minigun => -1,
            obj_item_gun_ballistic_shotgun_bulldog { secondary_magazine: obj_item_ammo_box_magazine second } twice => (twice.dm_rounds_shown() ?? 0) + second.ammo_count(FALSE),
            _ => gun.dm_rounds_shown() ?? -1,
        };

        private static void Empty(obj_item_gun gun)
        {
            switch (gun)
            {
                case obj_item_gun_ballistic { magazine: obj_item_ammo_box_magazine box } filled and not obj_item_gun_ballistic_bow: // (a bow is drawn with its arrow on the string)
                    box.empty_magazine();
                    qdel(filled.chambered);
                    filled.chambered = null;
                    break;
                case obj_item_gun_energy { cell: obj_item_stock_parts_power_store_cell cell } drained:
                    cell.charge = 0;
                    drained.chambered = null;
                    break;
                case obj_item_gun_magic wand:
                    wand.charges = 0;
                    break;
            }
        }

        private void Reset(obj_item_gun gun)
        {
            _alice.Keys = MoveKeys.None;
            using (_w.World.Enter())
            {
                foreach (obj_item left in new[] { _mob.back, gun, _mob.get_active_held_item(), _mob.get_inactive_held_item() }.OfType<obj_item>().Distinct().ToList()) // (a minigun goes with its pack)
                {
                    if (QDELETED(left))
                        continue;
                    Waiting.Detach(_mob.dropItemToGround(left, TRUE));
                    qdel(left);
                }
                Waiting.Detach(_mob.revive(HEAL_ALL, force_grab_ghost: FALSE));
                _mob.remove_status_effect(typeof(datum_status_effect_pacify_visible)); // the wand of pacifism makes its user peaceful
                Waiting.NoSleep(_mob.SetAllImmobility(0));
                qdel(_mob.drift_handler); // (in space the recoil of all the guns before would carry her off)
                Waiting.NoSleep(_mob.forceMove(locate(_stand.X, _stand.Y, _stand.Z)));
            }
            _w.Run(5);
            using (_w.World.Enter())
            {
                _mob.next_click = 0;
                _mob.next_move = 0;
                _mob.client.click_intercept_time = 0;
            }
        }

        // One trigger pull as the game client makes it: MouseDown and the press's Click, a drag every tick while the button is down, MouseUp.
        // What is wrong with it, or null.
        private string Fire(Type type, bool held)
        {
            _log.Shots.Clear();
            int errors = Runtimes();
            obj_item_gun gun = Arm(type);
            if (!IsLoaded(gun))
            {
                Reset(gun);
                return "is not loaded" + Errors(errors);
            }
            float before, delay = 0, burst, pause, racked;
            bool unsure;
            using (_w.World.Enter())
            {
                before = RoundsOf(gun);
                racked = gun is obj_item_gun_ballistic { semi_auto: 0 } ? 1 : 0; // its spent shell stays in the chamber until a hand racks it
                burst = Math.Max(1, gun.burst_size);
                pause = (burst - 1) * gun.burst_delay + CLICK_CD_RANGE; // from one burst to the next
                unsure = burst > 1 && gun.burst_delay < world.tick_lag; // two rounds in one tick, the later one first: a burst may end a round early, as in tg
                if (gun.GetComponent(typeof(datum_component_automatic_fire)) is datum_component_automatic_fire automatic)
                    delay = automatic.autofire_shot_delay;
                if (_infinite)
                    Empty(gun);
            }
            if (_place == Place.OnTheRun)
                _alice.Keys = MoveKeys.Forward;

            const int hold = 30;
            var aims = Pull(ClickButton.Left, held ? hold : 1);
            _alice.Keys = MoveKeys.None;
            _w.Run(held ? 10 : 14);

            // the pellets of one casing leave together
            var rounds = _log.Shots.GroupBy(s => (s.Tick, s.Casing)).ToList();
            float spread, after;
            using (_w.World.Enter())
            {
                spread = QDELETED(gun) ? 0 : gun.spread;
                after = QDELETED(gun) || !Dm.truthy(_mob.is_holding(gun)) ? before - rounds.Count : RoundsOf(gun); // (some are thrown away once fired)
            }
            Reset(gun);
            string text = $"{rounds.Count} rounds ({_log.Shots.Count} projectiles) of {before}";
            if (rounds.Count == 0)
                return "did not fire" + Errors(errors);
            // held: an automatic gun by its rate, a burst gun burst after burst, any other gun one round
            float expected = !held ? burst : delay > 0 ? hold * 0.5f / Math.Max(1, delay) * burst : burst > 1 ? (1 + (int)(hold * 0.5f / pause)) * burst : 1;
            if (before > 0 && !_infinite)
                expected = Math.Min(expected, before);
            float slack = held && (delay > 0 || burst > 1) ? 1 + burst : unsure ? 1 : 0;
            if (Math.Abs(rounds.Count - expected) > slack)
                return $"fired {text}, not {expected:0.#}" + Errors(errors);
            if (before > 0 && (_infinite ? after < before - racked : before - after != rounds.Count))
                return $"fired {text} and used {before - after}";
            if (OffTheCrosshair(aims, spread * 2) is string off)
                return off;
            return Runtimes() != errors ? "fired" + Errors(errors) : null;
        }

        public void AssertHits(Type type, int tiles)
        {
            mob_living_carbon_human man;
            using (_w.World.Enter())
                man = Dm.@new<mob_living_carbon_human>(locate(_stand.X + tiles, _stand.Y, _stand.Z));
            Arm(type);
            Pull(ClickButton.Left, 1);
            _w.Run(4 * Second);
            Assert.Single(_log.Shots);
            Assert.True(man.health < man.maxHealth, "the shot went past");
        }

        // Three seconds of held fire: the ticks from round to round go through `beat` again and again
        public void AssertRhythm(int most, ITestOutputHelper output, params (Type Gun, int[] Beat)[] guns)
        {
            foreach ((Type type, int[] beat) in guns)
            {
                obj_item_gun gun = Arm(type);
                using (_w.World.Enter())
                    DevCommands.InfiniteAmmo(_mob);
                _log.Shots.Clear();
                long pressed = _w.World.Tick;
                Pull(ClickButton.Left, 3 * Second);
                _w.Run(Second);
                using (_w.World.Enter())
                    DevCommands.InfiniteAmmo(_mob);
                var ticks = _log.Shots.Select(s => s.Tick).ToList();
                var gaps = ticks.Zip(ticks.Skip(1), (a, b) => b - a).ToList();
                string told = $"{type.Name}: after {ticks[0] - pressed}, then {string.Join(' ', gaps)}";
                output.WriteLine(told);
                Assert.True(ticks[0] - pressed <= most + 2 && gaps.Sum() >= 50 && gaps.Select((g, i) => g == beat[i % beat.Length]).All(b => b), told);
                Reset(gun);
            }
        }

        /// <summary>The kinds whose shots the client cannot tell ahead.</summary>
        private static readonly Type[] Untold =
        [
            typeof(obj_item_gun_ballistic_bow_longbow), typeof(obj_item_gun_energy_minigun), typeof(obj_item_gun_energy_tesla_cannon), typeof(obj_item_gun_magic_wand_fireball),
            typeof(obj_item_gun_magic_wand_arcane_barrage), typeof(obj_item_gun_magic_staff_chaos), typeof(obj_item_gun_magic_hook_debug), typeof(obj_item_gun_syringe),
            typeof(obj_item_gun_syringe_rapidsyringe), typeof(obj_item_gun_syringe_blowgun), typeof(obj_item_gun_chem),
        ];

        public void AssertShownAhead(IEnumerable<Type> guns, int hold, ITestOutputHelper output)
        {
            if (_place is Place.ThingAtTheNose or Place.ManAtTheNose)
                Put(_place == Place.ManAtTheNose ? typeof(mob_living_carbon_human) : typeof(obj_structure_table));
            OwnShots shots = _alice.Session.Shots;
            var shown = new List<long>();
            var twice = new List<string>();
            string sound = null;
            shots.Fired += (gun, tick) =>
            {
                sound = gun.Sound;
                shown.Add(tick);
            };
            _alice.Client.Replica.SoundsReceived += events => twice.AddRange(events.Where(e => e.Kind == SoundKind.Play && !e.Positional && e.File == sound && !shots.Shown(ShotSign.Sound, e.File)).Select(e => e.File));
            _alice.Client.Spawned += e =>
            {
                if (ShotLook.KindOf(e.TypePath) == ShotKind.Firing && !shots.Shown(ShotSign.Flash))
                    twice.Add("flash");
            };
            var wrong = new List<string>();
            foreach (Type type in guns)
            {
                obj_item_gun gun = Arm(type);
                _w.Run(10);
                _log.Shots.Clear();
                shown.Clear();
                twice.Clear();
                if (_place == Place.OnTheRun)
                    _alice.Keys = MoveKeys.Forward;
                Pull(ClickButton.Left, hold, shoots: true);
                _w.Run(12);
                string untold = string.Join(' ', new[] { ShotSign.Flash, ShotSign.Kick, ShotSign.Sound }.Where(s => shots.Shown(s, sound)));
                _w.Run(8);
                var fired = _log.Shots.Select(s => s.Tick).Distinct().ToList();
                string text = $"{type.Name["obj_item_gun_".Length..]}: shown {string.Join(' ', shown.Select(t => t - fired.FirstOrDefault()))}, fired {string.Join(' ', fired.Select(t => t - fired.FirstOrDefault()))}"
                    + (twice.Count > 0 ? ", shown twice: " + string.Join(' ', twice) : "") + (untold.Length > 0 ? ", never told: " + untold : "");
                output.WriteLine(text);
                // a round of the very tick of the release may be fired or not: it is shown when the server tells of it
                int late = fired.Count(t => t - fired[0] >= hold && !shown.Contains(t));
                if (Untold.Contains(type) ? shown.Count > 0
                    : fired.Count == 0 || !shown.SequenceEqual(fired.SkipLast(late)) || late == 0 && twice.Count > 0 || untold.Length > 0)
                    wrong.Add(text);
                Reset(gun);
            }
            Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        }

        // The thing in reach before her
        private void Put(Type thing)
        {
            using (_w.World.Enter())
            {
                if (_thing != null)
                    qdel(_thing);
                _thing = (atom_movable)Dm.@new(thing, locate(_stand.X + 1, _stand.Y, _stand.Z));
                if (_thing is obj tough)
                    tough.resistance_flags = Dm.bitor(tough.resistance_flags, INDESTRUCTIBLE);
                else
                    ADD_TRAIT(_thing, TRAIT_GODMODE, "test");
            }
            _w.Run(2);
        }

        public void AssertAll(IEnumerable<Type> guns, bool held, ITestOutputHelper output, params Type[] things)
        {
            int all = 0;
            var wrong = new List<string>();
            foreach (Type thing in things.DefaultIfEmpty())
            {
                if (thing != null)
                    Put(thing);
                foreach (Type type in guns)
                {
                    all++;
                    string fault = Fire(type, held);
                    if (Refuse.TryGetValue(type, out string why))
                        fault = fault == null ? $"fires, though {why}" : null;
                    if (fault != null)
                        wrong.Add($"{type.Name["obj_item_gun_".Length..]}{(thing == null ? "" : " at " + thing.Name)}: {fault}");
                }
            }
            foreach (string line in wrong)
                output.WriteLine(line);
            Assert.True(wrong.Count == 0, $"{_place}, {(held ? "held" : "pressed")}: {wrong.Count} of {all} guns: " + string.Join("; ", wrong));
        }
    }
}
