using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Interface;

/// <summary>
/// The View Variables dropdown actions that open pickers: Give Hallucination and Give Delusion Hallucination (living.dm:2972, :2988),
/// Give Guardian Spirit to a picked player (:3002), Copy Outfit and the copy's var edits on a wearer (human.dm:742, vv_outfit.dm), Apply
/// DNA Infusion (human.dm:823), a steal objective's custom target by type search (objective.dm:665), and the variable editors opened
/// from the antagonist panel and Dynamic's panel (_mind.dm:256, dynamic_admin.dm:137); Modify Traits (admin.dm:104), Toggle Godmode
/// (admingame.dm:226), Show Hiddenprints (hiddenprints.dm), Modify Armor (atom_vv.dm:87), Navigate To Marked Object (living.dm:2286) and
/// Offer Control to Ghosts (mob_helpers.dm:369); Edit Color as Matrix and a colour matrix value (color_matrix_editor.dm) and Test Matrices
/// (nobody_wants_to_learn_matrix_math.dm).
/// </summary>
public class ViewVariablesPickerTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob) Room(ulong seed)
    {
        var r = new AudioRoom(16, 9, seed: seed);
        r.In(() => (get_area(locate(5, 5, 1)) as area).requires_power = Dm.FALSE);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(2, 2, "Bob");
        r.In(() => Dm.@new<datum_admins>(
            Dm.list(Dm.@new<datum_admin_rank>("!localhost!", RANK_SOURCE_LOCAL, R_EVERYTHING, R_DBRANKS, R_EVERYTHING)), bob.ckey, 1, 1));
        r.Step(Second);
        return (r, feed, bob);
    }

    /// <summary>Runs an admin action as the admin (usr); it may wait on prompts.</summary>
    private static void AsAdmin(AudioRoom r, mob admin, Func<DmTask> action)
    {
        r.Command(() =>
        {
            mob caller = usr;
            usr = admin;
            try { Waiting.Detach(action()); }
            finally { usr = caller; }
        });
        r.Step(2);
    }

    private static void Topic(AudioRoom r, mob admin, datum target, string key)
        => AsAdmin(r, admin, async () => await target.vv_do_topic(Dm.list(Dm.kv(key, "1"))));

    private static datum_tgui Open(AudioRoom r, mob who, string iface)
    {
        r.Step(2);
        var open = r.In(() => Dm.each_cast<datum_tgui>(who.tgui_open_uis).ToList());
        datum_tgui ui = open.LastOrDefault(u => Dm.str(u.@interface) == iface);
        Assert.True(ui != null, "no " + iface + " open; open: " + string.Join(", ", open.Select(u => Dm.str(u.@interface))));
        return ui;
    }

    private static void Act(AudioRoom r, mob who, string iface, string act, DmList payload)
    {
        datum_tgui ui = Open(r, who, iface);
        string window = r.In(() => Dm.str(ui.window.id));
        r.Command(() => ClientSeam.TguiMessage(who.client, window, "act/" + act, payload));
        r.Step(4);
    }

    private static void Pick(AudioRoom r, mob who, string endsWith)
    {
        datum_tgui ui = Open(r, who, "ListInputWindow");
        string entry = r.In(() => Dm.each(((datum_tgui_list_input)ui.src_object).items).Select(Dm.str).Single(t => t.EndsWith(endsWith, StringComparison.Ordinal)));
        Act(r, who, "ListInputWindow", "submit", Dm.list(Dm.kv("entry", entry)));
    }

    private static void Text(AudioRoom r, mob who, string text) => Act(r, who, "TextInputModal", "submit", Dm.list(Dm.kv("entry", text)));

    private static void Choose(AudioRoom r, mob who, string choice) => Act(r, who, "AlertModal", "choose", Dm.list(Dm.kv("choice", choice)));

    private static List<datum_hallucination> HallucinationsOf(AudioRoom r, mob_living who)
        => r.In(() => Dm.each<datum_hallucination>(GLOB.all_ongoing_hallucinations).Where(h => h.hallucinator == who).ToList());

    [Fact]
    public void TheHallucinationAndDelusionGiversCauseThePickedOne()
    {
        var (r, feed, bob) = Room(20060);
        var alice = r.Join(5, 2, "Alice");

        Topic(r, bob, alice, VV_HK_GIVE_HALLUCINATION);
        Pick(r, bob, "/datum/hallucination/delusion/preset/carp");
        Assert.Contains(HallucinationsOf(r, alice), h => h is datum_hallucination_delusion_preset_carp);
        Assert.True(feed.Any("a hallucination. (Type: /datum/hallucination/delusion/preset/carp)"));

        // the delusion: its type, a duration and four yes-or-no questions
        Topic(r, bob, alice, VV_HK_GIVE_DELUSION_HALLUCINATION);
        Pick(r, bob, "/datum/hallucination/delusion/preset/monkey");
        Act(r, bob, "NumberInputModal", "submit", Dm.list(Dm.kv("entry", 20)));
        Choose(r, bob, "Yes");
        Choose(r, bob, "No");
        Choose(r, bob, "No");
        Choose(r, bob, "No");
        var monkey = HallucinationsOf(r, alice).OfType<datum_hallucination_delusion_preset_monkey>().Single();
        Assert.Equal(20 * 10f, r.In(() => Dm.num(monkey.duration)));
        Assert.True(r.In(() => Dm.truthy(monkey.affects_us)));
        Assert.False(r.In(() => Dm.truthy(monkey.affects_others)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheGuardianGiverPutsThePickedPlayerInTheGuardian()
    {
        var (r, _, bob) = Room(20061);
        var alice = r.Join(5, 2, "Alice");
        var carol = r.Join(7, 2, "Carol");
        client carolClient = r.In(() => carol.client);

        Topic(r, bob, alice, VV_HK_GIVE_GUARDIAN_SPIRIT);
        Pick(r, bob, r.In(() => Dm.text("[]", carolClient)));
        Choose(r, bob, "Yes"); // delete Carol's old mob
        Pick(r, bob, "/mob/living/basic/guardian/standard");
        Pick(r, bob, GUARDIAN_THEME_CARP);
        Text(r, bob, "Sparky");
        Act(r, bob, "ColorPickerModal", "submit", Dm.list(Dm.kv("entry", "#ff0000")));
        Choose(r, bob, "Yes");
        r.Step(Second);

        var guardian = r.In(() => Dm.each<mob_living_basic_guardian>(alice.get_all_linked_holoparasites()).Single());
        Assert.IsType<mob_living_basic_guardian_standard>(guardian);
        Assert.Equal("Sparky", r.In(() => Dm.str(guardian.real_name)));
        Assert.Same(carolClient, r.In(() => guardian.client));
        Assert.IsType<datum_guardian_fluff_carp>(r.In(() => guardian.theme));
        Assert.True(r.In(() => QDELETED(carol)));
    }

    [Fact]
    public void CopyOutfitKeepsTheWornItemsAndTheirEdits()
    {
        var (r, _, bob) = Room(20062);
        r.In(() => Waiting.NoSleep(bob.equipOutfit(typeof(datum_outfit_job_assistant))));
        var uniform = r.In(() => bob.get_item_by_slot(ITEM_SLOT_ICLOTHING) as obj_item);
        Assert.NotNull(uniform);
        r.In(() => Waiting.NoSleep(uniform.vv_edit_var("desc", "A very edited jumpsuit.")));

        Topic(r, bob, bob, VV_HK_COPY_OUTFIT);
        Text(r, bob, "Edited Assistant");
        var outfit = r.In(() => Dm.each<datum_outfit_varedit>(GLOB.custom_outfits).Single());
        Assert.Equal("Edited Assistant", outfit.name);
        Assert.Equal(r.In(() => uniform.type), outfit.uniform);

        // worn by someone else, the copy brings the jumpsuit's edit along
        var dummy = r.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 6, 1)));
        r.In(() => Waiting.NoSleep(dummy.equipOutfit(outfit)));
        Assert.Equal("A very edited jumpsuit.", r.In(() => Dm.str((dummy.get_item_by_slot(ITEM_SLOT_ICLOTHING) as obj_item)?.desc)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ApplyDnaInfusionGivesThePickedEntrysOrgans()
    {
        var (r, feed, bob) = Room(20063);
        var alice = r.Join(5, 2, "Alice");

        Topic(r, bob, alice, VV_HK_APPLY_DNA_INFUSION);
        Pick(r, bob, "(/datum/infuser_entry/rat)");
        r.Step(Second);
        Assert.NotNull(r.In(() => alice.get_organ_by_type(typeof(obj_item_organ_heart_rat))));
        Assert.True(feed.Any("Successfully applied DNA Infusion"));
    }

    [Fact]
    public void AStealObjectivesCustomTargetIsFoundByTypeSearch()
    {
        var (r, _, bob) = Room(20064);
        var objective = r.In(() => Dm.@new<datum_objective_steal>());

        AsAdmin(r, bob, async () => await objective.admin_edit(bob));
        Pick(r, bob, "custom");
        Text(r, bob, "crowbar/large/old");
        Text(r, bob, "the old crowbar");
        Assert.Equal(typeof(obj_item_crowbar_large_old), r.In(() => objective.steal_target));
        Assert.Equal("Steal the old crowbar.", r.In(() => Dm.str(objective.explanation_text)));
    }

    [Fact]
    public void TheAntagonistPanelAndDynamicOpenTheVariableEditor()
    {
        var (r, _, bob) = Room(20065);
        var alice = r.Join(5, 2, "Alice");
        var antag = r.In(() => Waiting.NoSleep(alice.mind.add_antag_datum(typeof(datum_antagonist_custom))) as datum_antagonist);
        Assert.NotNull(antag);

        AsAdmin(r, bob, async () => await alice.mind.Topic(null, Dm.list(Dm.kv("open_antag_vv", Dm.@ref(antag)))));
        Assert.True(r.In(() => bob.client.vv_panels?[Dm.@ref(antag)] != null));

        var panel = r.In(() => Dm.@new<datum_dynamic_panel>());
        AsAdmin(r, bob, async () => await panel.ui_act("dynamic_vv", Dm.list(), r.In(() => Dm.@new<datum_tgui>(bob, panel, "DynamicAdmin")), null));
        Assert.True(r.In(() => bob.client.vv_panels?[Dm.@ref(SSdynamic)] != null));
    }
    [Fact]
    public void ModifyTraitsAddsAnAdminGrantedTraitAndRemovesIt()
    {
        var (r, _, bob) = Room(20066);
        var alice = r.Join(5, 2, "Alice");

        Topic(r, bob, alice, VV_HK_MODIFY_TRAITS);
        Pick(r, bob, "Add");
        Pick(r, bob, "TRAIT_PUSHIMMUNE");
        Assert.True(r.In(() => HAS_TRAIT_FROM(alice, TRAIT_PUSHIMMUNE, TRAIT_ADMIN_GRANTED)));

        // removing lists the traits the datum has by their names, then asks for all sources or one
        Topic(r, bob, alice, VV_HK_MODIFY_TRAITS);
        Pick(r, bob, "Remove");
        Pick(r, bob, "TRAIT_PUSHIMMUNE");
        Pick(r, bob, "All");
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_PUSHIMMUNE)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ToggleGodmodeFlipsTheAdminsGodmodeTrait()
    {
        var (r, feed, bob) = Room(20067);
        var alice = r.Join(5, 2, "Alice");

        Topic(r, bob, alice, VV_HK_GODMODE);
        Assert.True(r.In(() => HAS_TRAIT_FROM(alice, TRAIT_GODMODE, ADMIN_TRAIT)));
        Assert.True(feed.Any("Toggled ON"));
        Assert.True(feed.Any("nodamage to On"));

        Topic(r, bob, alice, VV_HK_GODMODE);
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_GODMODE)));
        Assert.True(feed.Any("Toggled OFF"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ShowHiddenprintsOpensTheLogOfWhoTouchedIt()
    {
        var (r, _, bob) = Room(20068);
        var alice = r.Join(5, 2, "Alice");
        var crowbar = r.In(() => Dm.@new<obj_item_crowbar>(locate(6, 6, 1)));
        r.In(() => crowbar.add_hiddenprint(alice));
        Take(bob);

        Topic(r, bob, crowbar, VV_HK_SHOW_HIDDENPRINTS);
        string window = r.In(() => Dm.text("view_hiddenprints_[]", REF(crowbar)));
        TguiOutput page = Take(bob).LastOrDefault(o => o.Kind == TguiOutputKind.Browse && o.WindowId == window);
        Assert.NotNull(page);
        Assert.Contains("Ckey: " + r.In(() => Dm.str(alice.ckey)), page.Json);
        Assert.Contains("A log of every player who has touched", page.Json);

        // nobody's prints: the log says so
        var wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(6, 6, 1)));
        Topic(r, bob, wrench, VV_HK_SHOW_HIDDENPRINTS);
        Assert.Contains(Take(bob), o => o.Kind == TguiOutputKind.Browse && o.Json.Contains("Nobody has touched this yet!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ModifyArmorAsksEachRatingAndSetsTheNewArmor()
    {
        var (r, feed, bob) = Room(20069);
        var helmet = r.In(() => Dm.@new<obj_item_clothing_head_helmet>(locate(6, 6, 1)));

        // one prompt per rating, in ARMOR_LIST_ALL's order: acid, bio, bomb, bullet, consume, energy, fire, laser, melee, wound
        Topic(r, bob, helmet, VV_HK_ARMOR_MOD);
        string[] typed = { "1", "2", "3", "4", "5", "6", "7", "8", "42", "not a number" };
        foreach (string t in typed)
            Text(r, bob, t);
        Assert.Equal(42f, r.In(() => Dm.num(helmet.get_armor_rating(MELEE))));
        Assert.Equal(1f, r.In(() => Dm.num(helmet.get_armor_rating(ACID))));
        Assert.Equal(0f, r.In(() => Dm.num(helmet.get_armor_rating(WOUND)))); // text2num's null
        Assert.True(feed.Any("modified the armor on"));

        // a cancelled prompt leaves the armor as it was
        Topic(r, bob, helmet, VV_HK_ARMOR_MOD);
        Act(r, bob, "TextInputModal", "cancel", Dm.list());
        Assert.Equal(42f, r.In(() => Dm.num(helmet.get_armor_rating(MELEE))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void NavigateToMarkedLinesAPathToTheAdminsMarkedAtom()
    {
        var (r, feed, bob) = Room(20070);

        Topic(r, bob, bob, VV_HK_NAVIGATE_TO_MARKED_OBJECT);
        Assert.True(feed.Any("You don't have any object marked."));

        r.In(() => bob.client.holder.marked_datum = locate(8, 2, 1) as datum);
        Topic(r, bob, bob, VV_HK_NAVIGATE_TO_MARKED_OBJECT);
        r.Step(Second);
        Assert.NotEmpty(r.In(() => Dm.each<image>(bob.client.navigation_images).ToList()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OfferControlToGhostsPutsTheVolunteerInTheMob()
    {
        var (r, feed, bob) = Room(20071);
        var carolBody = r.Join(7, 2, "Carol");
        client carol = r.In(() => carolBody.client);
        r.In(() => carolBody.ghostize(Dm.TRUE));
        r.Step(2);
        var ghost = Assert.IsType<mob_dead_observer>(r.In(() => carol.mob));
        var body = r.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 6, 1)));

        Topic(r, bob, body, VV_HK_OFFER_GHOSTS);
        datum_candidate_poll poll = r.In(() => Dm.each<datum_candidate_poll>(SSpolling.currently_polling).Single());
        r.In(() => poll.sign_up(ghost, Dm.TRUE));
        r.Step(11 * Second);
        Assert.Same(carol, r.In(() => body.client));
        Assert.True(feed.Any("has taken control of"));

        // a ghost cannot be offered
        Topic(r, bob, ghost, VV_HK_OFFER_GHOSTS);
        Assert.True(feed.Any("You can't give ghosts control of a ghost."));
    }

    private static DmList Matrix(params float[] values) => Dm.list(values.Cast<object>().ToArray());

    [Fact]
    public void EditColorAsMatrixPaintsThePreviewAndConfirmWritesTheColor()
    {
        var (r, feed, bob) = Room(20072);
        var thing = r.In(() => Dm.@new<obj_item_toy_crayon_red>(locate(5, 5, 1)));
        r.In(() => thing.color = "#ff0000");

        Topic(r, bob, thing, VV_HK_EDIT_COLOR_MATRIX);
        datum_tgui ui = Open(r, bob, "ColorMatrixEditor");
        var editor = r.In(() => (datum_color_matrix_editor)ui.src_object);
        // the hex colour becomes its diagonal matrix, and the preview holds the crayon's look painted with it
        Assert.Equal(new float[] { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0 }, r.In(() => Dm.each(editor.current_color).Select(v => Dm.num(v)).ToArray()));
        Assert.Equal(r.In(() => Dm.str(thing.icon_state)), r.In(() => Dm.str(editor.proxy_view.icon_state)));
        Assert.StartsWith("color_matrix_proxy_", r.In(() => Dm.str(editor.proxy_view.assigned_map)));

        DmList grey = r.In(() => COLOR_MATRIX_GRAYSCALE());
        Act(r, bob, "ColorMatrixEditor", "transition_color", Dm.list(Dm.kv("color", grey)));
        Assert.Equal(0.59f, r.In(() => Dm.num(((DmList)editor.proxy_view.color)[5])), 3);

        // a forged matrix is ignored
        Act(r, bob, "ColorMatrixEditor", "transition_color", Dm.list(Dm.kv("color", Matrix(1, 2, 3))));
        Assert.Equal(20, r.In(() => editor.current_color.len));

        Act(r, bob, "ColorMatrixEditor", "confirm", Dm.list());
        r.Step(4);
        Assert.Equal(0.33f, r.In(() => Dm.num(((DmList)thing.color)[1])), 3);
        Assert.True(r.In(() => QDELETED(editor)));
        Assert.DoesNotContain(r.In(() => Dm.each_cast<datum_tgui>(bob.tgui_open_uis).ToList()), u => Dm.str(u.@interface) == "ColorMatrixEditor");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AColorMatrixValueComesFromTheEditorShowingTheTestSprite()
    {
        var (r, feed, bob) = Room(20073);
        DmList value = null;
        AsAdmin(r, bob, async () => value = await bob.client.vv_get_value(VV_COLOR_MATRIX));

        datum_tgui ui = Open(r, bob, "ColorMatrixEditor");
        var editor = r.In(() => (datum_color_matrix_editor)ui.src_object);
        Assert.Equal("colors", r.In(() => Dm.str(editor.proxy_view.icon_state)));

        Act(r, bob, "ColorMatrixEditor", "transition_color", Dm.list(Dm.kv("color", r.In(() => COLOR_MATRIX_INVERT()))));
        Act(r, bob, "ColorMatrixEditor", "confirm", Dm.list());
        r.Step(4);
        Assert.NotNull(value);
        Assert.Equal(VV_COLOR_MATRIX, r.In(() => Dm.str(value["class"])));
        Assert.Equal(-1f, r.In(() => Dm.num(((DmList)value["value"])[1])));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TestMatricesScalesEditsAndRejectsAForgedComponent()
    {
        var (r, feed, bob) = Room(20074);
        var thing = r.In(() => Dm.@new<obj_item_toy_crayon_red>(locate(5, 5, 1)));

        Topic(r, bob, thing, VV_HK_TEST_MATRIXES);
        Act(r, bob, "MatrixMathTester", "scale", Dm.list(Dm.kv("x", 2), Dm.kv("y", 3)));
        Assert.Equal((2f, 3f), r.In(() => (((matrix)thing.transform).a, ((matrix)thing.transform).e)));

        Act(r, bob, "MatrixMathTester", "change_var", Dm.list(Dm.kv("var_name", "c"), Dm.kv("var_value", 5)));
        Assert.Equal(5f, r.In(() => ((matrix)thing.transform).c));

        Act(r, bob, "MatrixMathTester", "change_var", Dm.list(Dm.kv("var_name", "vars"), Dm.kv("var_value", 1)));
        Assert.True(feed.Any("Your edit was rejected"));
        Assert.Equal(5f, r.In(() => ((matrix)thing.transform).c));

        // movables start with PIXEL_SCALE (atoms_movable.dm:5), so the toggle clears it
        Act(r, bob, "MatrixMathTester", "toggle_pixel", Dm.list());
        Assert.False(r.In(() => Dm.truthy(Dm.bitand(thing.appearance_flags, Dm.PIXEL_SCALE))));

        datum_tgui ui = Open(r, bob, "MatrixMathTester");
        var tester = r.In(() => ui.src_object);
        r.In(() => { ui.close(); });
        r.Step(2);
        Assert.True(r.In(() => QDELETED(tester)));
        r.AssertNoRuntimes();
    }
}
