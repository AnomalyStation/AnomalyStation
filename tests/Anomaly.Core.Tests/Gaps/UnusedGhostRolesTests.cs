using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>
/// tg's ghost roles that no map places (an admin spawns them) and the species corpses, in a booted toy room: unused_roles.dm (the
/// prisoner transport, the hotel staff and its security, the space bar patron, the exile, the living doctor, the syndicate
/// operative's empty outfit, the bare cow spawner), away_roles.dm (the skeletal and undead guardians), species_corpses.dm:9-31
/// (the cerulean skeleton, the cerulean) and nonhuman_corpses.dm:4-13 (the dead slime). Carl, a joined player, takes each role.
/// </summary>
public class UnusedGhostRolesTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Carl) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human carl = r.Join(2, 2, "Carl");
        r.Step(Second);
        return (r, feed, carl);
    }

    private static string Diag(AudioRoom r, Feed feed) =>
        "chat: " + string.Join(" | ", feed.Chat.Select(c => c.Html)) + " runtimes: " + string.Join("\n", r.Room.RuntimeText);

    private static mob_living_carbon_human Take(AudioRoom r, obj_effect_mob_spawn spawner, mob who)
    {
        var made = r.In(() => (mob_living_carbon_human)spawner.create(who));
        r.Step(Second);
        return made;
    }

    private static T On<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.each<T>((locate(x, y, 1) as turf).contents).SingleOrDefault());

    [Fact]
    public void TheEscapedPrisonerWakesNumberedInPrisonOrangeAndLeavesAnEmptySleeper()
    {
        var (r, feed, carl) = Room(19350);
        var spawner = Place<obj_effect_mob_spawn_ghost_role_human_prisoner_transport>(r, 6, 4);
        Assert.Matches(@"convicted of .+\. but regardless .+ your (house|apartment|spaceship|station)\.$", r.In(() => spawner.flavour_text));
        Assert.Equal("sleeper_s", r.In(() => spawner.icon_state));

        var prisoner = Take(r, spawner, carl);
        Assert.Matches(@"^NTP #LL-0\d{3}$", r.In(() => Dm.str(prisoner.real_name)));
        Assert.Equal("Carl", r.In(() => Dm.str(prisoner.key)));
        Assert.IsType<obj_item_clothing_under_rank_prisoner>(r.In(() => prisoner.w_uniform));
        Assert.IsType<obj_item_clothing_shoes_sneakers_orange>(r.In(() => prisoner.shoes));

        r.In(() => qdel(spawner));
        r.Step(2);
        Assert.NotNull(On<obj_structure_fluff_empty_sleeper_syndicate>(r, 6, 4));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheHotelStaffAndItsSecurityAreMindshieldedAndHeldToTheHotel()
    {
        var (r, feed, carl) = Room(19351);
        mob_living_carbon_human dana = r.Join(2, 6, "Dana");
        r.Step(2);
        var staffSleeper = Place<obj_effect_mob_spawn_ghost_role_human_hotel_staff>(r, 6, 4);
        var guardSleeper = Place<obj_effect_mob_spawn_ghost_role_human_hotel_staff_security>(r, 8, 4);
        var staff = Take(r, staffSleeper, carl);
        var guard = Take(r, guardSleeper, dana);
        foreach (var worker in new[] { staff, guard })
        {
            var implants = r.In(() => Dm.each<object>(worker.implants).Select(i => i.GetType()).ToList());
            Assert.Contains(typeof(obj_item_implant_mindshield), implants);
            Assert.Contains(typeof(obj_item_implant_exile_noteleport), implants);
        }
        Assert.IsType<obj_item_clothing_under_misc_assistantformal>(r.In(() => staff.w_uniform));
        Assert.IsType<obj_item_clothing_suit_armor_vest_blueshirt>(r.In(() => guard.wear_suit));
        Assert.IsType<obj_item_clothing_head_helmet_blueshirt>(r.In(() => guard.head));
        Assert.IsType<datum_job_hotel_staff>(r.In(() => guard.mind.assigned_role));

        // a spawner gone (its one use taken) leaves an empty syndicate sleeper on its tile
        r.In(() => { qdel(staffSleeper); qdel(guardSleeper); });
        r.Step(2);
        Assert.NotNull(On<obj_structure_fluff_empty_sleeper_syndicate>(r, 6, 4));
        Assert.NotNull(On<obj_structure_fluff_empty_sleeper_syndicate>(r, 8, 4));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheSyndicateOperativesEmptyOutfitJoinsTheSyndicateFaction()
    {
        var (r, feed, carl) = Room(19352);
        var operative = Take(r, Place<obj_effect_mob_spawn_ghost_role_human_syndicate>(r, 6, 4), carl);
        Assert.Contains(ROLE_SYNDICATE, r.In(() => Dm.each(operative.faction).Select(f => Dm.str(f)).ToList()));
        Assert.IsType<obj_item_clothing_gloves_tackler_combat_insulated>(r.In(() => operative.gloves));
        Assert.IsType<obj_item_card_id_advanced_chameleon>(r.In(() => operative.wear_id));
        Assert.Contains(typeof(obj_item_implant_weapons_auth), r.In(() => Dm.each<object>(operative.implants).Select(i => i.GetType()).ToList()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ThePatronWhoClimbsBackIntoTheBarCryogenicsIsDeleted()
    {
        var (r, feed, carl) = Room(19353);
        var spawner = Place<obj_effect_mob_spawn_ghost_role_human_space_bar_patron>(r, 6, 4);
        var patron = Take(r, spawner, carl);
        Assert.False(r.In(() => QDELETED(spawner))); // infinite uses
        Assert.IsType<obj_item_clothing_neck_bowtie>(r.In(() => patron.wear_neck));

        // a clientless patron: tg's alert returns nothing, which is not "No", so the mob goes back into cryosleep
        var sleepy = r.In(() => Dm.@new<mob_living_carbon_human>(locate(5, 4, 1)));
        r.Step(2);
        r.In(() => Waiting.Detach(spawner.attack_hand(sleepy)));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(sleepy)));
        Assert.True(feed.Any("climbs back into cryosleep..."), Diag(r, feed));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheExileIsAShadowpersonWhoRemembersItsWish()
    {
        var (r, feed, carl) = Room(19354);
        var prison = Place<obj_effect_mob_spawn_ghost_role_human_exile>(r, 6, 4);
        var exile = Take(r, prison, carl);
        Assert.IsType<datum_species_shadow>(r.In(() => exile.dna.species));
        Assert.Matches(@"^Wish Granter's Victim \(\d+\)$", r.In(() => Dm.str(exile.real_name)));
        Assert.True(feed.Any("You wished"), Diag(r, feed));
        r.In(() => qdel(prison));
        r.Step(2);
        Assert.NotNull(On<obj_structure_fluff_empty_sleeper>(r, 6, 4));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheLivingDoctorKeepsNoRadioOrPda()
    {
        var (r, feed, carl) = Room(19355);
        var doctor = Take(r, Place<obj_effect_mob_spawn_ghost_role_human_doctor_alive>(r, 6, 4), carl);
        Assert.IsType<obj_item_clothing_under_rank_medical_doctor>(r.In(() => doctor.w_uniform));
        Assert.Null(r.In(() => doctor.ears));
        Assert.Null(r.In(() => Dm.locate<obj_item_modular_computer_pda>(doctor)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheSkeletalAndUndeadGuardiansAreBoundToTheirZone()
    {
        var (r, feed, carl) = Room(19356);
        mob_living_carbon_human dana = r.Join(2, 6, "Dana");
        r.Step(2);
        var skeleton = Take(r, Place<obj_effect_mob_spawn_ghost_role_human_skeleton>(r, 6, 4), carl);
        var zombie = Take(r, Place<obj_effect_mob_spawn_ghost_role_human_zombie>(r, 8, 4), dana);
        Assert.IsType<datum_species_skeleton>(r.In(() => skeleton.dna.species));
        Assert.IsType<datum_species_zombie>(r.In(() => zombie.dna.species));
        Assert.Equal("skeleton", r.In(() => Dm.str(skeleton.real_name)));
        Assert.Equal("zombie", r.In(() => Dm.str(zombie.real_name)));
        foreach (var guardian in new[] { skeleton, zombie })
        {
            var stuck = r.In(() => guardian.GetComponent(typeof(datum_component_stationstuck)) as datum_component_stationstuck);
            Assert.NotNull(stuck);
            Assert.Equal(PUNISHMENT_MURDER, r.In(() => stuck.punishment));
        }
        Assert.True(feed.Any("Were you reanimated to protect something?"), Diag(r, feed));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheBareCowSpawnerSetsItsOwnGender()
    {
        var (r, _, _) = Room(19357);
        var spawner = r.In(() => Dm.@new<obj_effect_mob_spawn_cow>(locate(6, 4, 1)));
        r.Step(2);
        var made = r.In(() => spawner.create());
        r.Step(2);
        Assert.Equal(FEMALE, r.In(() => Dm.str(spawner.gender))); // tg's special sets the spawner's gender, not the mob's
        Assert.NotNull(On<mob_living_basic_cockroach>(r, 6, 4));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCeruleanSkeletonGrowsItsBoneFishTailAndFrills()
    {
        var (r, _, _) = Room(19358);
        Place<obj_effect_mob_spawn_corpse_human_skeleton_cerulean>(r, 6, 4);
        var corpse = On<mob_living_carbon_human>(r, 6, 4);
        Assert.NotNull(corpse);
        Assert.Equal(DEAD, r.In(() => Dm.num(corpse.stat)));
        Assert.IsType<datum_species_skeleton>(r.In(() => corpse.dna.species));
        Assert.Equal("#fee5ca", r.In(() => Dm.str(corpse.dna.features[FEATURE_TAIL_FISH_COLOR])));
        Assert.NotNull(r.In(() => corpse.get_organ_by_type(typeof(obj_item_organ_tail_fish_cerulean_skeletal))));
        Assert.NotNull(r.In(() => corpse.get_organ_by_type(typeof(obj_item_organ_frills))));
        Assert.Equal(Dm.initial(typeof(datum_sprite_accessory_frills_aquatic), (datum_sprite_accessory p) => p.name),
            r.In(() => corpse.dna.features[FEATURE_FRILLS]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCeruleanCorpseBreathesWithFishLungsUnderItsFrills()
    {
        var (r, _, _) = Room(19359);
        Place<obj_effect_mob_spawn_corpse_human_cerulean>(r, 6, 4);
        var corpse = On<mob_living_carbon_human>(r, 6, 4);
        Assert.NotNull(corpse);
        Assert.IsType<datum_species_human_cerulean>(r.In(() => corpse.dna.species));
        Assert.IsType<obj_item_organ_lungs_fish>(r.In(() => corpse.get_organ_slot(ORGAN_SLOT_LUNGS)));
        Assert.NotNull(r.In(() => corpse.get_organ_by_type(typeof(obj_item_organ_frills))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheSlimeCorpseTakesItsSpawnersColour()
    {
        var (r, _, _) = Room(19360);
        Place<obj_effect_mob_spawn_corpse_slime>(r, 6, 4);
        var grey = On<mob_living_basic_slime>(r, 6, 4);
        Assert.IsType<datum_slime_type_grey>(r.In(() => grey.slime_type));
        Assert.Equal(DEAD, r.In(() => Dm.num(grey.stat)));

        var spawner = r.In(() => Dm.@new<obj_effect_mob_spawn_corpse_slime>(locate(8, 4, 1), TRUE)); // no_spawn
        r.In(() =>
        {
            spawner.slime_species = typeof(datum_slime_type_bluespace);
            spawner.create();
        });
        r.Step(2);
        var blue = On<mob_living_basic_slime>(r, 8, 4);
        Assert.IsType<datum_slime_type_bluespace>(r.In(() => blue.slime_type));
        Assert.Equal("bluespace-baby-dead", r.In(() => blue.icon_state));
        r.AssertNoRuntimes();
    }
}
