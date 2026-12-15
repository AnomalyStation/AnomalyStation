using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The revenant's spells (revenant_abilities.dm, revenant_skill.dm): each starts locked behind an essence price paid from the
/// essence it harvested, then costs essence to cast and reveals and stuns the revenant; Defile, Overload Lights, Blight,
/// Malfunction, Haunt Object, Vortex and Scatter take effect on the tiles around it, and Transmit whispers to one mob.
/// </summary>
public class RevenantSpellsTests
{
    private static (AudioRoom R, mob_living_basic_revenant Rev, Feed Feed) Room(ulong seed)
    {
        var r = new AudioRoom(15, 11, seed: seed);
        TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/revenant_names.json" });
        Feed feed = Listen(r);
        r.Join(2, 8, "Witness"); // the visible messages reach players only
        var rev = Place<mob_living_basic_revenant>(r, 5, 5);
        return (r, rev, feed);
    }

    private static T Spell<T>(AudioRoom r, mob_living_basic_revenant rev) where T : datum_action
        => r.In(() => Dm.locate<T>(rev.actions));

    private static datum_component_revenant_ability Skill(AudioRoom r, datum_action spell)
        => r.In(() => spell.GetComponent(typeof(datum_component_revenant_ability)) as datum_component_revenant_ability);

    // Pays the unlock price from harvested essence with the spell's own first click, as a player does
    private static void Unlock(AudioRoom r, mob_living_basic_revenant rev, datum_action spell)
    {
        rev.essence_excess = 500;
        Cast(r, rev, spell);
        Assert.Equal(FALSE, Skill(r, spell).locked);
    }

    private static void Cast(AudioRoom r, mob_living_basic_revenant rev, datum_action spell)
    {
        r.Command(() => Waiting.Detach(spell.Trigger(rev)));
        r.Step(2);
    }

    [Fact]
    public void The_spells_start_locked_and_unlock_for_their_essence_price()
    {
        var (r, rev, feed) = Room(19500);
        var defile = Spell<datum_action_cooldown_spell_aoe_revenant_defile>(r, rev);
        Assert.NotNull(defile);
        Assert.Equal("Defile (10SE)", defile.name);
        Assert.Equal("Overload Lights (25SE)", Spell<datum_action_cooldown_spell_aoe_revenant_overload>(r, rev).name);
        Assert.Equal("Malfunction (125SE)", Spell<datum_action_cooldown_spell_aoe_revenant_malfunction>(r, rev).name);
        Assert.Equal("Blight (75SE)", Spell<datum_action_cooldown_spell_aoe_revenant_blight>(r, rev).name);
        Assert.Equal("Haunt Object (30SE)", Spell<datum_action_cooldown_spell_aoe_revenant_haunt_object>(r, rev).name);
        Assert.Equal("Vortex (45SE)", Spell<datum_action_cooldown_spell_aoe_revenant_vortex>(r, rev).name);
        Assert.Equal("Scatter (60SE)", Spell<datum_action_cooldown_spell_aoe_revenant_vortex_scatter>(r, rev).name);
        Assert.NotNull(Spell<datum_action_cooldown_spell_list_target_telepathy_revenant>(r, rev));

        // no harvested essence: still locked, and its price is named
        rev.essence_excess = 0;
        Cast(r, rev, defile);
        Assert.Equal(TRUE, Skill(r, defile).locked);
        Assert.True(feed.Any("You don't have enough essence to unlock Defile!"));

        // the first click with enough pays the price and casts nothing: the essence pool stays whole
        rev.essence_excess = 25;
        Cast(r, rev, defile);
        Assert.Equal(FALSE, Skill(r, defile).locked);
        Assert.Equal(15f, rev.essence_excess);
        Assert.Equal(75f, rev.essence);
        Assert.Equal("Defile (30E)", defile.name);
        Assert.True(feed.Any("You have unlocked Defile!"));
        Assert.False(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_locked_spell_names_its_price_only_on_a_click()
    {
        var (r, rev, feed) = Room(19488);
        var defile = Spell<datum_action_cooldown_spell_aoe_revenant_defile>(r, rev);
        rev.essence_excess = 0;
        static int Warnings(Feed feed) => feed.Chat.Count(line => line.Html?.Contains("You don't have enough essence to unlock") == true);
        // the button's availability check and its rebuild are quiet (IsAvailable's feedback defaults to FALSE, action.dm)
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(defile.IsAvailable()))));
        r.In(() => Waiting.NoSleep(defile.build_all_button_icons()));
        r.Step(Second);
        Assert.Equal(0, Warnings(feed));
        // a click is a cast attempt: the price is named once
        Cast(r, rev, defile);
        Assert.Equal(1, Warnings(feed));
        Assert.Equal(TRUE, Skill(r, defile).locked);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Defile_dispels_salt_and_blessings_and_reveals_and_stuns_its_caster()
    {
        var (r, rev, _) = Room(19501);
        var defile = Spell<datum_action_cooldown_spell_aoe_revenant_defile>(r, rev);
        Unlock(r, rev, defile);
        var salt = Place<obj_effect_decal_cleanable_food_salt>(r, 6, 5);
        turf blessed = r.In(() => locate(4, 5, 1));
        r.In(() => Waiting.NoSleep(blessed.AddElement(typeof(datum_element_blessed_turf))));
        Assert.True(r.In(() => HAS_TRAIT(blessed, TRAIT_TURF_BLESSED)));

        Cast(r, rev, defile);

        Assert.True(QDELETED(salt));
        Assert.False(r.In(() => HAS_TRAIT(blessed, TRAIT_TURF_BLESSED)));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_temp_visual_revenant), locate(6, 5, 1))));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_temp_visual_revenant), blessed)));
        Assert.Equal(45f, rev.essence); // 75 less its 30 essence
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED)));
        Assert.NotNull(r.In(() => rev.has_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant))));
        Assert.Equal((float)INVISIBILITY_NONE, rev.invisibility);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Overload_flares_a_lit_light_and_shocks_the_humans_near_it_two_seconds_later()
    {
        var (r, rev, feed) = Room(19502);
        var spell = Spell<datum_action_cooldown_spell_aoe_revenant_overload>(r, rev);
        Unlock(r, rev, spell);
        var light = Place<obj_machinery_light>(r, 7, 5);
        light.on = TRUE;
        mob_living_carbon_human victim = r.Dummy(8, 5);
        float before = r.In(() => Dm.num(victim.get_fire_loss()));

        Cast(r, rev, spell);
        Assert.True(feed.Any("suddenly flares brightly and begins to spark!"));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_temp_visual_revenant), locate(7, 5, 1))));
        r.Step(3 * Second);

        Assert.True(r.In(() => Dm.num(victim.get_fire_loss())) > before);
        Assert.Equal(35f, rev.essence); // 75 less its 40 essence
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Blight_gives_a_human_the_revenant_blight_and_darkens_their_hair()
    {
        var (r, rev, feed) = Room(19503);
        var spell = Spell<datum_action_cooldown_spell_aoe_revenant_blight>(r, rev);
        Unlock(r, rev, spell);
        mob_living_carbon_human victim = r.Dummy(6, 5);

        Cast(r, rev, spell);

        Assert.NotNull(r.In(() => Dm.locate<datum_disease_revblight>(victim.diseases)));
        Assert.Equal("#1d2953", r.In(() => Dm.str((victim.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head).override_hair_color)));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_temp_visual_revenant), locate(6, 5, 1))));
        Assert.Equal(25f, rev.essence);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Malfunction_fills_a_humans_mind_with_static()
    {
        var (r, rev, _) = Room(19504);
        var spell = Spell<datum_action_cooldown_spell_aoe_revenant_malfunction>(r, rev);
        Unlock(r, rev, spell);
        rev.essence = 75;
        mob_living_carbon_human victim = r.Dummy(6, 5);

        Cast(r, rev, spell);

        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_temp_visual_revenant), locate(6, 5, 1))));
        Assert.Equal(15f, rev.essence); // 75 less its 60 essence
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Haunt_object_makes_an_item_beside_it_float_and_glow()
    {
        var (r, rev, feed) = Room(19505);
        var spell = Spell<datum_action_cooldown_spell_aoe_revenant_haunt_object>(r, rev);
        Unlock(r, rev, spell);
        var wrench = Place<obj_item_wrench>(r, 6, 5); // one tile away: certain (150%)

        Cast(r, rev, spell);

        Assert.NotNull(r.In(() => wrench.GetComponent(typeof(datum_component_haunted_item))));
        Assert.IsAssignableFrom<datum_ai_controller_haunted>(wrench.ai_controller);
        Assert.True(feed.Any("begins to float and twirl into the air as it glows a ghastly purple!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Vortex_empties_a_box_beside_it_and_scatter_does_too()
    {
        var (r, rev, _) = Room(19506);
        var vortex = Spell<datum_action_cooldown_spell_aoe_revenant_vortex>(r, rev);
        Unlock(r, rev, vortex);
        var box = Place<obj_item_storage_box>(r, 6, 5);
        r.In(() => { Dm.@new<obj_item_wrench>(box); Dm.@new<obj_item_screwdriver>(box); });
        Assert.Equal(2, r.In(() => box.contents.Count));

        Cast(r, rev, vortex);
        Assert.Equal(0, r.In(() => box.contents.Count));
        Assert.Equal(45f, rev.essence);

        r.Step(10 * Second); // the stun from the vortex wears off
        var scatter = Spell<datum_action_cooldown_spell_aoe_revenant_vortex_scatter>(r, rev);
        Unlock(r, rev, scatter);
        rev.essence = 75;
        var box2 = Place<obj_item_storage_box>(r, 4, 5);
        r.In(() => Dm.@new<obj_item_wrench>(box2));
        Cast(r, rev, scatter);
        Assert.Equal(0, r.In(() => box2.contents.Count));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Transmit_whispers_to_one_mob_and_a_dormant_revenant_reaches_only_its_neighbours()
    {
        var (r, rev, feed) = Room(19507);
        var transmit = Spell<datum_action_cooldown_spell_list_target_telepathy_revenant>(r, rev);
        mob_living_carbon_human near = r.Dummy(6, 5);
        mob_living_carbon_human far = r.Dummy(9, 5);

        DmList targets = r.In(() => transmit.get_list_targets(rev, transmit.target_radius));
        Assert.True(Dm.@in(near, targets) && Dm.@in(far, targets));
        rev.dormant = TRUE;
        targets = r.In(() => transmit.get_list_targets(rev, transmit.target_radius));
        Assert.True(Dm.@in(near, targets));
        Assert.False(Dm.@in(far, targets));
        rev.dormant = FALSE;

        transmit.message = "the walls remember";
        r.In(() => Waiting.NoSleep(transmit.cast(near)));
        Assert.Contains(feed.Chat, c => c.Target == near && c.Html.Contains("You hear a voice in your head...", StringComparison.Ordinal)
            && c.Html.Contains("the walls remember", StringComparison.Ordinal));
        Assert.Contains(feed.Chat, c => c.Target == rev && c.Html.Contains("You transmit to", StringComparison.Ordinal));
        r.AssertNoRuntimes();
    }
}
