using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Blob;

/// <summary>
/// The blob's nine other strains and their reagents (code/modules/antagonists/blob/blobstrains/): each strain's reagent on a
/// crewman, with its main hook, and the list of strains an overmind may roll. Numbers are tg's: a blob attack exposes a mob to
/// BLOB_REAGENTATK_VOL (25) of the reagent.
/// </summary>
public class BlobStrainTests
{
    private const int W = 21, H = 15;
    private const float Volume = BLOB_REAGENTATK_VOL;

    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(W, H, seed: seed);
        // the toy room's level and area are the station's, as the other blob tests set them up
        r.In(() =>
        {
            GLOB.station_levels_cache.len = 1;
            GLOB.station_levels_cache[1] = TRUE;
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            var room = (area)get_area(locate(2, 2, 1));
            room.area_flags = Dm.bitor(room.area_flags, BLOBS_ALLOWED);
            GLOB.the_station_areas = Dm.list(room.type);
            SSshuttle.emergency = Dm.@new<obj_docking_port_mobile_emergency>(locate(1, H - 1, 1));
        });
        r.Step(Second);
        return r;
    }

    /// <summary>An overmind of the strain whose core stands on (10, 7).</summary>
    private static mob_eye_blob Placed(AudioRoom r, Type strain)
    {
        mob_eye_blob om = r.In(() => Dm.@new<mob_eye_blob>(locate(10, 7, 1)));
        r.In(() => Waiting.NoSleep(om.set_strain(strain)));
        r.In(() => Waiting.NoSleep(om.place_blob_core(BLOB_FORCE_PLACEMENT, TRUE)));
        Assert.NotNull(r.In(() => om.blob_core));
        return om;
    }

    private static obj_structure_blob_normal Tile(AudioRoom r, int x, int y, mob_eye_blob om)
        => r.In(() => Dm.@new<obj_structure_blob_normal>(locate(x, y, 1), om));

    private static void Attack(AudioRoom r, mob_eye_blob om, mob_living victim, DmList nearby = null)
        => r.In(() => Waiting.NoSleep(om.blobstrain.attack_living(victim, nearby)));

    private static float Loss(AudioRoom r, Func<float> read) => r.In(() => read());

    /// <summary>tg's own runtime only: a blob's reagent has no holder, so the base expose_mob raises at holder.chem_temp when its
    /// vapour reaches a mob with reagents; the strain's own damage after it still lands.</summary>
    private static void AssertOnlyTheHolderlessReagentRuntime(AudioRoom r)
        => Assert.True(r.Room.Runtimes.All(e => e is NullReferenceException && e.StackTrace.Contains("datum_reagent.expose_mob", StringComparison.Ordinal)), string.Join("\n", r.Room.RuntimeText));

    private static object Reaction(AudioRoom r, mob_eye_blob om, obj_structure_blob b, float damage, string type, string flag)
        => r.In(() => Waiting.NoSleep(om.blobstrain.damage_reaction(b, damage, type, flag)));

    [Fact]
    public void ValidBlobstrainsHoldsAllOfTgsStrainsAndTheirTypesAreLive()
    {
        var r = Room(19790);
        var strains = r.In(() => Dm.each_cast<Type>(GLOB.valid_blobstrains).ToHashSet());
        Type[] expected =
        {
            typeof(datum_blobstrain_reagent_blazing_oil), typeof(datum_blobstrain_reagent_cryogenic_poison), typeof(datum_blobstrain_reagent_electromagnetic_web),
            typeof(datum_blobstrain_reagent_energized_jelly), typeof(datum_blobstrain_reagent_explosive_lattice), typeof(datum_blobstrain_reagent_pressurized_slime),
            typeof(datum_blobstrain_reagent_regenerative_materia), typeof(datum_blobstrain_reagent_distributed_neurons), typeof(datum_blobstrain_debris_devourer),
            typeof(datum_blobstrain_reagent_reactive_spines), typeof(datum_blobstrain_reagent_replicating_foam), typeof(datum_blobstrain_reagent_synchronous_mesh),
            typeof(datum_blobstrain_reagent_networked_fibers), typeof(datum_blobstrain_reagent_shifting_fragments),
        };
        Assert.Equal(expected.ToHashSet(), strains);
        Assert.Empty(strains.Where(t => t.IsDefined(typeof(DmInertAttribute), inherit: false)).Select(t => t.Name));
        // every reagent strain's reagent is live too
        Assert.Empty(strains.Select(t => Dm.initial(t, (datum_blobstrain p) => (p as datum_blobstrain_reagent)?.reagent) as Type)
            .Where(t => t != null && t.IsDefined(typeof(DmInertAttribute), inherit: false)).Select(t => t.Name));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void BlazingOilSetsTheTargetOnFireBurnsItAndFlaresWhenBurnt()
    {
        var r = Room(19791);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_blazing_oil));
        var b = Tile(r, 11, 7, om);
        Attack(r, om, bob);
        // 0.8 of the volume as burn damage, round(volume / 10) fire stacks, and the target burns
        Assert.Equal(0.8f * Volume, Loss(r, () => Dm.num(bob.get_fire_loss())), 0.05f);
        Assert.True(r.In(() => bob.fire_stacks) >= 2);
        Assert.True(r.In(() => bob.on_fire) > 0);
        // a burn hit makes a flame on open ground around the tile; fire itself does no damage
        Assert.Equal(0, Convert.ToSingle(Reaction(r, om, b, 10, BURN, FIRE)));
        for (int i = 0; i < 6; i++)
            Reaction(r, om, b, 10, BURN, MELEE);
        Assert.True(r.In(() => Dm.each<obj_effect_hotspot>(range(1, b)).Any()));
        // water (an extinguish) hurts it for 4.5 burn before its resist
        float before = r.In(() => Dm.num(b.get_integrity()));
        r.In(() => Waiting.NoSleep(om.blobstrain.extinguish_reaction(b)));
        Assert.True(r.In(() => Dm.num(b.get_integrity())) < before);
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void CryogenicPoisonInjectsFreezingChemicalsThatHurtOverTime()
    {
        var r = Room(19792);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_cryogenic_poison));
        Attack(r, om, bob);
        Assert.Equal(0.2f * Volume, Loss(r, () => Dm.num(bob.get_brute_loss())), 0.05f);
        foreach (Type t in new[] { typeof(datum_reagent_consumable_frostoil), typeof(datum_reagent_consumable_ice), typeof(datum_reagent_blob_cryogenic_poison) })
            Assert.True(r.In(() => Dm.truthy(((datum_reagents)bob.reagents).has_reagent(t))), t.Name);
        // the poison itself deals 0.25 each of brute, burn and toxin per metabolized unit and tick
        var poison = r.In(() => Dm.@new<datum_reagent_blob_cryogenic_poison>());
        float brute = Loss(r, () => Dm.num(bob.get_brute_loss())), burn = Loss(r, () => Dm.num(bob.get_fire_loss())), tox = Loss(r, () => Dm.num(bob.get_tox_loss()));
        object result = r.In(() => Waiting.NoSleep(poison.on_mob_life(bob, 1f, 2f)));
        Assert.Equal(UPDATE_MOB_HEALTH, result);
        Assert.Equal(brute + 0.5f, Loss(r, () => Dm.num(bob.get_brute_loss())), 0.05f);
        Assert.Equal(burn + 0.5f, Loss(r, () => Dm.num(bob.get_fire_loss())), 0.05f);
        Assert.Equal(tox + 0.5f, Loss(r, () => Dm.num(bob.get_tox_loss())), 0.05f);
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void ElectromagneticWebBurnsIsFragileAndPulsesAnEmpWhenItDies()
    {
        var r = Room(19793);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_electromagnetic_web));
        var b = Tile(r, 11, 7, om);
        Attack(r, om, bob);
        Assert.Equal(Volume, Loss(r, () => Dm.num(bob.get_fire_loss())), 0.05f);
        // brute is divided by the tile's resist (full value), anything else takes a quarter more
        Assert.Equal(10f / r.In(() => b.brute_resist), Convert.ToSingle(Reaction(r, om, b, 10, BRUTE, MELEE)), 0.001f);
        Assert.Equal(12.5f, Convert.ToSingle(Reaction(r, om, b, 10, BURN, LASER)), 0.001f);
        // killed by a melee blow it sends a pulse over the tiles around it: a cell beside it is drained, one far away is not
        var near = r.In(() =>
        {
            var c = Dm.@new<obj_item_stock_parts_power_store_cell>(locate(11, 8, 1));
            c.maxcharge = 10 * STANDARD_CELL_CHARGE;
            c.charge = c.maxcharge;
            return c;
        });
        var far = r.In(() =>
        {
            var c = Dm.@new<obj_item_stock_parts_power_store_cell>(locate(18, 12, 1));
            c.maxcharge = 10 * STANDARD_CELL_CHARGE;
            c.charge = c.maxcharge;
            return c;
        });
        r.In(() => Waiting.NoSleep(b.take_damage(10000, BRUTE, MELEE)));
        Assert.True(r.In(() => QDELETED(b)));
        Assert.True(r.In(() => near.charge) < r.In(() => near.maxcharge));
        Assert.Equal(r.In(() => far.maxcharge), r.In(() => far.charge));
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void EnergizedJellySuffocatesAndExhaustsIgnoresTeslaAndFearsEmps()
    {
        var r = Room(19794);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_energized_jelly));
        var b = Tile(r, 11, 7, om);
        float breath = r.In(() => bob.losebreath);
        Attack(r, om, bob);
        Assert.Equal(0.6f * Volume, Loss(r, () => Dm.num(bob.get_oxy_loss())), 0.05f);
        Assert.Equal(1.2f * Volume, Loss(r, () => Dm.num(bob.get_stamina_loss())), 0.05f);
        Assert.True(r.In(() => bob.losebreath) == breath + 5, $"losebreath {breath} -> {r.In(() => bob.losebreath)}, stat {r.In(() => bob.stat)}");
        // tesla bolts do nothing to it
        Assert.False(r.In(() => Dm.truthy(om.blobstrain.tesla_reaction(b, 100000f))));
        float before = r.In(() => Dm.num(b.get_integrity()));
        r.In(() => Waiting.NoSleep(b.zap_act(100000f, 0)));
        Assert.Equal(before, r.In(() => Dm.num(b.get_integrity())));
        // an EMP burns it for (30 to 50) minus 10 to 15 a severity step
        r.In(() => Waiting.NoSleep(b.emp_act(EMP_HEAVY)));
        Assert.True(r.In(() => Dm.num(b.get_integrity())) < before);
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void ExplosiveLatticeBlastsTheTargetAndItsNeighboursAndResistsBombs()
    {
        var r = Room(19795);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_living_carbon_human carl = r.Join(13, 7, "Carl");
        mob_living_carbon_human dave = r.Join(16, 7, "Dave");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_explosive_lattice));
        var b = Tile(r, 11, 7, om);
        Attack(r, om, bob);
        // the target takes 0.35 of the volume in brute and in burn, the mob a tile away 0.25, and the one further off nothing; an
        // explosion shows on the target's tile
        Assert.Equal(0.35f * Volume, Loss(r, () => Dm.num(bob.get_brute_loss())), 0.1f);
        Assert.Equal(0.35f * Volume, Loss(r, () => Dm.num(bob.get_fire_loss())), 0.1f);
        Assert.Equal(0.25f * Volume, Loss(r, () => Dm.num(carl.get_brute_loss())), 0.1f);
        Assert.Equal(0.25f * Volume, Loss(r, () => Dm.num(carl.get_fire_loss())), 0.1f);
        Assert.Equal(0f, Loss(r, () => Dm.num(dave.get_brute_loss())));
        Assert.NotNull(r.In(() => Dm.locate<obj_effect_temp_visual_explosion_fast>(get_turf(bob))));
        // bombs do nothing to it, fire and energy a half more
        Assert.Equal(0, Convert.ToSingle(Reaction(r, om, b, 10, BRUTE, BOMB)));
        Assert.Equal(15f, Convert.ToSingle(Reaction(r, om, b, 10, BURN, FIRE)), 0.001f);
        // a spore dying a tile from Dave hurts him for 10 + 10 per cloud size, split between brute and burn, and plays the blast
        var spore = r.In(() => Waiting.NoSleep(om.create_spore(locate(15, 7, 1) as turf)) as mob_living_basic_blob_minion_spore);
        float brute = Loss(r, () => Dm.num(dave.get_brute_loss()));
        r.In(() => Waiting.NoSleep(om.blobstrain.on_sporedeath(spore, 1)));
        Assert.Equal(brute + 20f / 2, Loss(r, () => Dm.num(dave.get_brute_loss())), 0.1f); // 20 at one tile, split in two
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/effects/explosion/explosion2.ogg");
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void PressurizedSlimeSoaksAndExhaustsAndMakesTheFloorSlippery()
    {
        var r = Room(19796);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_pressurized_slime));
        var b = Tile(r, 11, 7, om);
        Attack(r, om, bob);
        Assert.Equal(0.4f * Volume, Loss(r, () => Dm.num(bob.get_brute_loss())), 0.05f);
        Assert.Equal(0.4f * Volume, Loss(r, () => Dm.num(bob.get_oxy_loss())), 0.05f);
        Assert.Equal(Volume, Loss(r, () => Dm.num(bob.get_stamina_loss())), 0.05f);
        // brute hits do half damage; any hit but fire wets the tiles around the blob and puts out what burns there
        mob_living_carbon_human carl = r.Join(11, 8, "Carl");
        r.In(() => { Waiting.NoSleep(carl.adjust_fire_stacks(5)); carl.ignite_mob(); });
        Assert.True(r.In(() => carl.on_fire) > 0);
        Assert.Equal(5f, Convert.ToSingle(Reaction(r, om, b, 10, BRUTE, MELEE)), 0.001f);
        r.In(() => Waiting.NoSleep(((datum_blobstrain_reagent_pressurized_slime)om.blobstrain).extinguisharea(b, 100)));
        Assert.NotNull(r.In(() => locate(11, 8, 1).GetComponent(typeof(datum_component_wet_floor))));
        Assert.NotNull(r.In(() => locate(12, 7, 1).GetComponent(typeof(datum_component_wet_floor))));
        Assert.Null(r.In(() => locate(15, 7, 1).GetComponent(typeof(datum_component_wet_floor))));
        Assert.Equal(0, r.In(() => carl.on_fire));
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void RegenerativeMateriaPoisonsMakesTheVictimFeelHealthyAndHealsTheCore()
    {
        var r = Room(19797);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_regenerative_materia));
        Attack(r, om, bob);
        Assert.Equal(0.7f * Volume, Loss(r, () => Dm.num(bob.get_tox_loss())), 0.05f);
        Assert.True(r.In(() => Dm.truthy(((datum_reagents)bob.reagents).has_reagent(typeof(datum_reagent_blob_regenerative_materia)))));
        Assert.True(r.In(() => Dm.truthy(((datum_reagents)bob.reagents).has_reagent(typeof(datum_reagent_toxin_spore)))));
        // the reagent poisons while it lasts, and while it does the victim's health display lies
        var reagent = r.In(() => Dm.@new<datum_reagent_blob_regenerative_materia>());
        r.In(() => Waiting.NoSleep(reagent.on_mob_metabolize(bob)));
        Assert.True(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_grouped_screwy_hud_fake_healthy)))));
        float tox = Loss(r, () => Dm.num(bob.get_tox_loss()));
        Assert.Equal(UPDATE_MOB_HEALTH, r.In(() => Waiting.NoSleep(reagent.on_mob_life(bob, 1f, 2f))));
        Assert.Equal(tox + 1f, Loss(r, () => Dm.num(bob.get_tox_loss())), 0.05f);
        r.In(() => Waiting.NoSleep(reagent.on_mob_end_metabolize(bob)));
        Assert.False(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_grouped_screwy_hud_fake_healthy)))));
        // the core heals 18 more a second and the blob earns 1 more resource
        Assert.Equal(18f, r.In(() => om.blobstrain.core_regen_bonus));
        Assert.Equal(1f, r.In(() => om.blobstrain.point_rate_bonus));
        r.In(() => Waiting.NoSleep(om.blob_core.take_damage(50, BRUTE, MELEE)));
        float hurt = r.In(() => Dm.num(om.blob_core.get_integrity()));
        r.In(() => Waiting.NoSleep(om.blobstrain.core_process()));
        Assert.Equal(hurt + BLOB_CORE_HP_REGEN + 18f, r.In(() => Dm.num(om.blob_core.get_integrity())), 0.05f);
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void DistributedNeuronsKillsTheUnconsciousAndMakesThemSporesAndFreesWeakSporesFromDyingTiles()
    {
        var r = Room(19798);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_reagent_distributed_neurons));
        var b = Tile(r, 11, 7, om);
        r.In(() => om.add_points(50));
        float points = r.In(() => om.blob_points);
        // a waking crewman only takes toxin damage
        Attack(r, om, bob);
        Assert.Equal(0.6f * Volume, Loss(r, () => Dm.num(bob.get_tox_loss())), 0.05f);
        Assert.NotEqual(DEAD, r.In(() => bob.stat));
        // one who is asleep is killed, and for 5 resources raised as the blob's spore
        r.In(() => { ADD_TRAIT(bob, TRAIT_KNOCKEDOUT, "test"); return 0; });
        Attack(r, om, bob);
        Assert.Equal(DEAD, r.In(() => bob.stat));
        Assert.Equal(points - 5, r.In(() => om.blob_points), 0.01f);
        Assert.True(r.In(() => Dm.each(om.blob_mobs).Any(m => m is mob_living_basic_blob_minion_zombie)));
        // a tile that a small hit would kill sometimes lets a weak spore go (15% each time)
        r.In(() => b.update_integrity(5));
        for (int i = 0; i < 80; i++)
            Reaction(r, om, b, 10, BRUTE, MELEE);
        Assert.True(r.In(() => Dm.each(om.blob_mobs).Any(m => m is mob_living_basic_blob_minion_spore_minion_weak)));
        AssertOnlyTheHolderlessReagentRuntime(r);
    }

    [Fact]
    public void DebrisDevourerSwallowsItemsAndThrowsThemAndSoftensBlows()
    {
        var r = Room(19799);
        mob_living_carbon_human bob = r.Join(12, 7, "Bob");
        mob_eye_blob om = Placed(r, typeof(datum_blobstrain_debris_devourer));
        var b = Tile(r, 11, 7, om);
        // growing over a loose item takes it into the core
        var junk = r.In(() => Dm.@new<obj_item_pen>(locate(9, 7, 1)));
        turf onto = r.In(() => locate(9, 7, 1));
        r.In(() => Waiting.NoSleep(om.blobstrain.expand_reaction(b, null, onto, om)));
        Assert.Same(om.blob_core, r.In(() => junk.loc));
        // with plenty of debris per blob the strain throws some at its target, and each blow is softened by up to 10
        r.In(() =>
        {
            for (int i = 0; i < 12; i++)
                Dm.@new<obj_item_pen>(om.blob_core);
        });
        int held = r.In(() => (int)om.blob_core.contents.len);
        Assert.Equal(1 + 12, held);
        Assert.Equal(10f, Convert.ToSingle(Reaction(r, om, b, 20, BRUTE, MELEE)), 0.001f);
        var nearby = r.In(() => Dm.list(b));
        Attack(r, om, bob, nearby);
        Assert.Equal(held - 1, r.In(() => (int)om.blob_core.contents.len));
        // a crewman looking at the blob is told how much the debris softens its blows
        var lines = r.In(() => Dm.each(om.blobstrain.examine(bob)).Select(Dm.str).ToList());
        Assert.Contains(lines, l => l.Contains("reducing incoming damage by a medium amount", StringComparison.Ordinal));
        AssertOnlyTheHolderlessReagentRuntime(r);
    }
}
