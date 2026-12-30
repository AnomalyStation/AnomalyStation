using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What a player fires, sprays or throws besides a gun in hand goes off along the crosshair too, whatever is or is not under it: the projectile spells, an extinguisher, a
/// spray bottle, a flamethrower, a pie cannon, a thrown thing, laser eyes, a manned turret, a MODsuit's shooting modules, every weapon of an exosuit and a cyborg's guns.
/// A real client session presses the button, as in <see cref="GunsFireAlongTheCrosshairGameplayTests"/>.
/// </summary>
public class LaunchersFireAlongTheCrosshairGameplayTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(Place.FarWall)]
    [InlineData(Place.Ceiling)]
    [InlineData(Place.OpenSpace)]
    [InlineData(Place.Sky)]
    [InlineData(Place.OwnFeet)]
    [InlineData(Place.WallAtTheNose)]
    [InlineData(Place.FarMan)]
    [InlineData(Place.DownAHole)]
    [InlineData(Place.UpAHole)]
    public void Whatever_else_shoots_goes_off_along_the_crosshair(Place place)
    {
        using var range = new Range(place, 4400 + (ulong)place);
        range.Spells();
        range.HeldThings();
        range.Suit();
        range.Turret();
        range.Exosuit();
        range.Cyborg();
        range.AssertAll(output);
    }

    [Fact]
    public void An_exosuits_held_machine_gun_keeps_firing_where_the_crosshair_turns()
    {
        using var range = new Range(Place.OnTheRun, 4450);
        range.HeldMachineGun();
        range.AssertAll(output);
    }

    private static IEnumerable<Type> LiveSubtypes(Type of) => of.Assembly.GetTypes()
        .Where(t => t.IsSubclassOf(of) && !Attribute.IsDefined(t, typeof(DmInertAttribute), inherit: false)).OrderBy(t => t.Name, StringComparer.Ordinal);

    private sealed class Range(Place place, ulong seed) : CrosshairRange(place, seed)
    {
        private readonly List<string> _wrong = new(), _told = new();
        private readonly Dictionary<long, (string Type, FlightArc Arc)> _flown = new();
        private int _all;
        private bool _listens;

        private bool Weightless => _place is Place.OpenSpace or Place.Sky;

        private void In(Action act)
        {
            using (_w.World.Enter())
                act();
        }

        private T In<T>(Func<T> f)
        {
            using (_w.World.Enter())
                return f();
        }

        // One press of the button: `left`, what the launcher has to spend, must go down, or, when that is null, a projectile must leave; all of them along the crosshair, give or
        // take the launcher's own spread
        private void Shoot(string name, ClickButton button = ClickButton.Left, Func<double> left = null, double spread = 0, Action press = null)
        {
            if (!_listens)
                _alice.Client.ServerTextReceived += t => _told.Add(t.ToString());
            _listens = true;
            _told.Clear();
            _all++;
            _log.Shots.Clear();
            _flown.Clear();
            long pressed = _w.World.Tick, held = In(() => (_mob.get_active_held_item() as atom)?.dm_id ?? 0);
            var lying = _alice.Client.Replica.Entities.Select(e => e.Id).Where(id => id != held).ToHashSet(); // (a blast throws it about)
            int errors = Runtimes();
            double before = 0, after = 0;
            In(() =>
            {
                Waiting.NoSleep(_mob.SetAllImmobility(0));
                foreach (mob_living shooter in new[] { _mob, _w.MobOf(_alice) as mob_living })
                {
                    shooter.next_click = 0;
                    shooter.next_move = 0;
                    if (shooter.client is { } player)
                        player.click_intercept_time = 0;
                }
                before = left?.Invoke() ?? 0;
            });
            var aims = new List<(long Tick, double Yaw, double Pitch, double Far)> { (_w.World.Tick, Look(0).Yaw, Look(0).Pitch, 0) };
            if (press == null)
                aims = Pull(button, 1);
            else
                press();
            _w.Run(12, _ =>
            {
                foreach (ReplicaEntity thing in _alice.Client.Replica.Entities)
                    if (!lying.Contains(thing.Id) && thing.TypePath.StartsWith("/obj/item", StringComparison.Ordinal) && (thing.State.Flags & EntityFlags.Thrown) != 0
                        && thing.State.Flight is { IsMoving: true } arc && arc.StartTick >= pressed && Math.Max(Math.Abs(arc.X0 - _stand.X), Math.Abs(arc.Y0 - _stand.Y)) < 2)
                        _flown.TryAdd(thing.Id, (thing.TypePath, arc));
            });
            In(() =>
            {
                after = left?.Invoke() ?? 0;
                foreach (long id in _flown.Keys) // before it goes off among the next ones
                    if (_w.World.Objects.TryGet(id, out object grenade))
                        qdel(grenade);
            });
            string fault = left == null ? _log.Shots.Count == 0 ? "did not fire" : null : after >= before ? $"did not go off (it holds {after:0.##} of {before:0.##})" : null;
            fault ??= OffTheCrosshair(aims, spread) ?? AstrayThrow(aims[0].Yaw);
            if (Runtimes() != errors)
                fault = (fault ?? "fired") + Errors(errors);
            if (fault != null)
                _wrong.Add($"{name}: {fault} [{string.Join(" | ", _told.TakeLast(3))}]"); // (what she was told)
        }

        // What a launcher that fires no projectile threw more than 8 degrees off the crosshair's compass bearing, or null (up and down a throw is an arc)
        private string AstrayThrow(double yaw)
        {
            if (_log.Shots.Count > 0 || _flown.Count == 0)
                return null;
            var (type, arc) = _flown.Values.MinBy(f => f.Arc.StartTick);
            double off = Math.Abs(Math.IEEERemainder(Math.Atan2(arc.VX, arc.VY) * 180 / Math.PI - yaw, 360));
            return off > 8 && arc.VX * arc.VX + arc.VY * arc.VY > 0.01 ? $"threw {type} {off:0} degrees off the crosshair's bearing" : null;
        }

        // Alice back on her spot, whole, with empty hands
        private void Back()
        {
            In(() =>
            {
                foreach (obj_item held in Dm.each_cast<obj_item>(_mob.held_items).Where(i => i != null).ToList())
                    qdel(held);
                Waiting.Detach(_mob.revive(HEAL_ALL, force_grab_ghost: FALSE));
                Waiting.NoSleep(_mob.SetAllImmobility(0));
                Waiting.NoSleep(_mob.forceMove(locate(_stand.X, _stand.Y, _stand.Z)));
            });
            _w.Run(5);
        }

        public void Spells()
        {
            foreach (Type type in LiveSubtypes(typeof(datum_action_cooldown_spell_pointed_projectile)))
            {
                if (type == typeof(datum_action_cooldown_spell_pointed_projectile_cybersun_barrage))
                    continue; // it marks a tile first and strikes that
                if (_place == Place.WallAtTheNose && type.IsAssignableTo(typeof(datum_action_cooldown_spell_pointed_projectile_furious_steel)))
                    continue; // tg's: what is in reach is punched instead
                datum_action_cooldown_spell_pointed_projectile spell = null;
                In(() =>
                {
                    spell = (datum_action_cooldown_spell_pointed_projectile)Dm.@new(type);
                    spell.spell_requirements = NONE;
                    Waiting.NoSleep(spell.Grant(_mob));
                    Waiting.NoSleep(spell.set_click_ability(_mob));
                });
                _w.Run(2);
                Shoot(type.Name["datum_action_cooldown_".Length..], spread: 15);
                In(() => qdel(spell));
                Back();
            }
        }

        private T Give<T>() where T : obj_item
        {
            T item = null;
            In(() => Waiting.NoSleep(_mob.put_in_active_hand(item = Dm.@new<T>(get_turf(_mob)))));
            _w.Run(2);
            return item;
        }

        public void HeldThings()
        {
            _picker.PickEmptyCeilings = _picker.EmptyCeilingsYield = true; // the client's pick with anything but a gun in hand

            var extinguisher = Give<obj_item_extinguisher>();
            extinguisher.safety = FALSE;
            Shoot("extinguisher", left: () => Dm.num(((datum_reagents)extinguisher.reagents).total_volume));
            Back();

            var spray = Give<obj_item_reagent_containers_spray_cleaner>();
            Shoot("spray bottle", left: () => Dm.num(((datum_reagents)spray.reagents).total_volume));
            Back();

            if (_place is Place.FarWall or Place.FarMan) // tg's flame goes from tile to tile of a floor with air over it, sparing the shooter's own
            {
                var flamethrower = Give<obj_item_flamethrower_full_tank>();
                flamethrower.lit = TRUE;
                Smother(); // what the spells before have set on fire
                Shoot("flamethrower", left: () => Dm.num(((datum_gas_mixture)Waiting.NoSleep(flamethrower.ptank.return_air())).total_moles()));
                int burnt = In(() => Enumerable.Range(1, 40).LastOrDefault(i => Dm.locate_type(typeof(obj_effect_hotspot), locate(_stand.X + i, _stand.Y, _stand.Z)) != null));
                if (burnt != 7) // as far as tg's screen
                    _wrong.Add($"flamethrower: its flame went {burnt} tiles");
                Smother();
                Back();
            }

            var cannon = Give<obj_item_pneumatic_cannon_pie>();
            In(() => Waiting.Detach(cannon.fill_with_type(typeof(obj_item_food_pie_cream), 3)));
            Shoot("pie cannon", left: () => Dm.num(cannon.loadedItems.len));
            Back();

            var crusher = Give<obj_item_kinetic_crusher>();
            In(() => Waiting.Detach(crusher.attack_self(_mob))); // in both hands
            _w.Run(2);
            Shoot("kinetic crusher", ClickButton.Right);
            Back();

            var rifle = Give<obj_item_gun_ballistic_automatic_m90_unrestricted>();
            Shoot("m90's grenade", ClickButton.Right);
            Back();

            var launcher = Give<obj_item_gun_grenadelauncher>();
            In(() => launcher.grenades.Add(Dm.@new<obj_item_grenade_smokebomb>(launcher)));
            Shoot("grenade launcher", left: () => Dm.num(launcher.grenades.len));
            Back();

            if (_place == Place.FarMan) // it heals the one under the crosshair, up to eight tiles off
            {
                In(() => Waiting.NoSleep(_thing.forceMove(locate(_stand.X + 7, _stand.Y, _stand.Z))));
                var beam = Give<obj_item_gun_medbeam>();
                Shoot("medical beam", left: () => beam.current_target == _thing ? 0 : 1);
                Back();
            }

            var thrown = Give<obj_item_wrench>();
            Shoot("a throw", left: () => Dm.truthy(_mob.is_holding(thrown)) ? 1 : 0, press: () =>
            {
                var (target, aim) = Under(Look(0).Yaw, Look(0).Pitch);
                _alice.Session.Throw(target, aim);
            });
            Back();

            _picker.PickEmptyCeilings = false;
            if (_place is not (Place.OwnFeet or Place.WallAtTheNose or Place.Ceiling or Place.DownAHole or Place.UpAHole)) // bare hands do their own work in reach
            {
                In(() =>
                {
                    Waiting.NoSleep(_mob.dna.add_mutation(typeof(datum_mutation_laser_eyes), "test"));
                    _mob.set_combat_mode(TRUE);
                });
                Shoot("laser eyes");
                In(() =>
                {
                    Waiting.NoSleep(_mob.dna.remove_mutation(typeof(datum_mutation_laser_eyes), "test"));
                    _mob.set_combat_mode(FALSE);
                });
            }
        }

        private void Smother() => In(() =>
        {
            foreach (int i in Enumerable.Range(0, 41))
                qdel(Dm.locate_type(typeof(obj_effect_hotspot), locate(_stand.X + i, _stand.Y, _stand.Z)));
        });

        public void Turret()
        {
            obj_machinery_deployable_turret_hmg turret = null;
            In(() =>
            {
                turret = Dm.@new<obj_machinery_deployable_turret_hmg>(get_turf(_mob));
                Waiting.Detach(turret.user_buckle_mob(_mob, _mob));
            });
            _w.Run(4);
            Shoot("manned turret");
            In(() =>
            {
                Waiting.Detach(turret.unbuckle_mob(_mob, TRUE));
                qdel(turret);
            });
            Back();
        }

        public void Suit()
        {
            obj_item_mod_control_pre_equipped_administrative suit = null;
            In(() =>
            {
                qdel(_mob.back);
                suit = Dm.@new<obj_item_mod_control_pre_equipped_administrative>(get_turf(_mob));
                Waiting.NoSleep(_mob.equip_to_slot_or_del(suit, ITEM_SLOT_BACK));
                suit.complexity_max = 99;
                Waiting.Detach(suit.quick_deploy(_mob));
            });
            _w.Run(4);
            In(() => Waiting.Detach(suit.toggle_activate(_mob)));
            _w.Run(4 * Second);
            var modules = new List<Type> { typeof(obj_item_mod_module_flamethrower), typeof(obj_item_mod_module_energy_net), typeof(obj_item_mod_module_tem), typeof(obj_item_mod_module_organizer) };
            if (Weightless)
                modules.Add(typeof(obj_item_mod_module_tether)); // works there only
            foreach (Type type in modules)
            {
                obj_item_mod_module module = null;
                In(() =>
                {
                    module = (obj_item_mod_module)Dm.@new(type, get_turf(_mob));
                    if (module is obj_item_mod_module_organizer organizer)
                        organizer.organ_list.Add(Dm.@new<obj_item_organ_heart>(organizer));
                    Waiting.Detach(suit.install(module));
                });
                _w.Run(2);
                In(() => Waiting.Detach(module.on_select(_mob)));
                _w.Run(4);
                Shoot("suit's " + type.Name["obj_item_mod_module_".Length..], ClickButton.Middle);
                In(() =>
                {
                    if (Dm.truthy(module.active))
                        Waiting.Detach(module.deactivate(_mob));
                });
                _w.Run(2);
                In(() => qdel(module));
            }
            In(() => qdel(suit));
            Back();
        }

        // An exosuit with no weapon and its safety off, with her in it
        private obj_vehicle_sealed_mecha Board()
        {
            obj_vehicle_sealed_mecha_marauder mech = null;
            In(() =>
            {
                mech = Dm.@new<obj_vehicle_sealed_mecha_marauder>(get_turf(_mob));
                mech.resistance_flags = Dm.bitor(mech.resistance_flags, INDESTRUCTIBLE);
                mech.weapons_safety = FALSE;
                foreach (obj_item_mecha_parts_mecha_equipment part in Dm.each_cast<obj_item_mecha_parts_mecha_equipment>(mech.flat_equipment).Where(p => p is obj_item_mecha_parts_mecha_equipment_weapon).ToList())
                    qdel(part);
                _log.RegisterSignal(mech, COMSIG_PROJECTILE_FIRER_BEFORE_FIRE, nameof(datum_test_shot_log.on_fire)); // (the exosuit is its shots' firer)
                Waiting.Detach(mech.mob_enter(_mob));
            });
            _w.Run(Second);
            return mech;
        }

        // the weapon on the left arm, the left button's
        private obj_item_mecha_parts_mecha_equipment_weapon Mount(obj_vehicle_sealed_mecha mech, Type type)
        {
            obj_item_mecha_parts_mecha_equipment_weapon weapon = null;
            In(() =>
            {
                weapon = (obj_item_mecha_parts_mecha_equipment_weapon)Dm.@new(type, get_turf(mech));
                Waiting.Detach(weapon.attach(mech, FALSE));
                mech.cell.charge = mech.cell.maxcharge;
                mech.equipment_disabled = 0; // (by its own ion gun)
            });
            _w.Run(2);
            return weapon;
        }

        // Its machine gun fires three rounds a second: burst after burst while the button is down, each round where the crosshair then is
        public void HeldMachineGun()
        {
            obj_item_mecha_parts_mecha_equipment_weapon gun = Mount(Board(), typeof(obj_item_mecha_parts_mecha_equipment_weapon_ballistic_lmg));
            var aims = Pull(ClickButton.Left, 3 * Second);
            _w.Run(Second);
            _all++;
            if (_log.Shots.Count is < 8 or > 12)
                _wrong.Add($"machine gun: {_log.Shots.Count} rounds in three seconds");
            if (OffTheCrosshair(aims, gun.variance) is string off)
                _wrong.Add("machine gun: " + off);
        }

        public void Exosuit()
        {
            obj_vehicle_sealed_mecha mech = Board();
            foreach (Type type in LiveSubtypes(typeof(obj_item_mecha_parts_mecha_equipment_weapon)))
            {
                if (type == typeof(obj_item_mecha_parts_mecha_equipment_weapon_energy_thermal))
                    continue; // the base of the heat guns, which nobody can get: it has a casing for a projectile
                obj_item_mecha_parts_mecha_equipment_weapon weapon = Mount(mech, type);
                if (weapon.projectile == null || !Dm.truthy(Dm.bitand(weapon.range, MECHA_RANGED)))
                {
                    In(() => qdel(weapon));
                    continue;
                }
                bool thrown = weapon is obj_item_mecha_parts_mecha_equipment_weapon_ballistic_launcher;
                Shoot("exosuit's " + type.Name["obj_item_mecha_parts_mecha_equipment_weapon_".Length..],
                    left: thrown ? () => Dm.num(((obj_item_mecha_parts_mecha_equipment_weapon_ballistic)weapon).projectiles) : null, spread: weapon.variance);
                In(() =>
                {
                    Waiting.Detach(weapon.detach(get_turf(mech)));
                    qdel(weapon);
                    Waiting.NoSleep(mech.forceMove(locate(_stand.X, _stand.Y, _stand.Z))); // (in space the shot carries it off)
                });
                _w.Run(5);
            }
            In(() => Waiting.Detach(mech.mob_exit(_mob, TRUE, TRUE)));
            _w.Run(4);
            In(() => qdel(mech));
            Back();
        }

        public void Cyborg()
        {
            mob_living_silicon_robot borg = null;
            In(() => borg = Waiting.NoSleep(_mob.Robotize()) as mob_living_silicon_robot);
            _w.Run(2 * Second);
            In(() =>
            {
                ADD_TRAIT(borg, TRAIT_GODMODE, "test");
                _log.RegisterSignal(borg, COMSIG_PROJECTILE_FIRER_BEFORE_FIRE, nameof(datum_test_shot_log.on_fire));
            });
            foreach (Type type in new[] { typeof(obj_item_gun_energy_laser_cyborg), typeof(obj_item_gun_energy_disabler_cyborg), typeof(obj_item_gun_energy_printer), typeof(obj_item_gun_ballistic_revolver_grenadelauncher_cyborg) })
            {
                obj_item_gun gun = null;
                In(() =>
                {
                    Waiting.NoSleep(borg.forceMove(locate(_stand.X, _stand.Y, _stand.Z)));
                    gun = (obj_item_gun)Dm.@new(type, borg.model);
                    Waiting.Detach(borg.model.add_module(gun, TRUE, TRUE));
                    Waiting.Detach(borg.activate_module(gun));
                    borg.select_module(1);
                });
                _w.Run(5);
                Shoot("cyborg's " + type.Name["obj_item_gun_".Length..], spread: 2 * gun.spread);
                In(() => qdel(gun));
                _w.Run(2);
            }
        }

        public void AssertAll(ITestOutputHelper output)
        {
            foreach (string line in _wrong)
                output.WriteLine(line);
            Assert.True(_wrong.Count == 0, $"{_place}: {_wrong.Count} of {_all}: " + string.Join("; ", _wrong));
        }
    }
}
