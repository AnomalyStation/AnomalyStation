using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Interface;

/// <summary>
/// The types' own View Variables hooks: the vv_edit_var side effects (an anomaly made immortal stops its countdown, a self-charging
/// energy gun processes, a sawn-off shotgun and an uncapped lipstick redraw, a label renames its item, a law rack with fewer slots
/// drops its extra modules, a song clamps its volume, the dreams sect protects its chaplains, a ruleset refuses its config tag), the
/// awakened plushie's complaint at an admin's edit (COMSIG_GLOB_VAR_EDIT), the dropdowns of every type that adds options
/// (narsie.dm:128, vine_controller.dm:49, carbon.dm:899 and the bases), and the dropdown actions: Delete Vines and the removal of
/// deadchat control.
/// </summary>
public class ViewVariablesTypeHookTests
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

    private static object Edit(AudioRoom r, datum target, string var, object value)
        => r.In(() => Waiting.NoSleep(target.vv_edit_var(var, value)));

    /// <summary>A View Variables dropdown action of the admin bob (usr), which may wait on a prompt.</summary>
    private static void Topic(AudioRoom r, mob admin, datum target, string key)
    {
        r.Command(() =>
        {
            mob caller = usr;
            usr = admin;
            try { Waiting.Detach(target.vv_do_topic(Dm.list(Dm.kv(key, "1")))); }
            finally { usr = caller; }
        });
        r.Step(2);
    }

    private static void Answer(AudioRoom r, mob who, string iface, string act, DmList payload)
    {
        r.Step(2);
        var open = r.In(() => Dm.each_cast<datum_tgui>(who.tgui_open_uis).Select(u => Dm.str(u.@interface)).ToList());
        Assert.True(open.Contains(iface), "no " + iface + " open; open: " + string.Join(", ", open));
        string window = r.In(() => Dm.str(Dm.each_cast<datum_tgui>(who.tgui_open_uis).Last(u => Dm.str(u.@interface) == iface).window.id));
        r.Command(() => ClientSeam.TguiMessage(who.client, window, act, payload));
        r.Step(4);
    }

    private static List<string> Options(AudioRoom r, datum target)
        => r.In(() => Dm.each<DmList>((DmList)target.vv_get_dropdown()).Select(o => Dm.str(o[2])).ToList());

    [Fact]
    public void EveryHookedTypesDropdownBuilds()
    {
        var (r, _, bob) = Room(20000);
        var narsie = r.In(() => Dm.@new<obj_narsie>(locate(12, 6, 1)));
        var vines = r.In(() => Dm.@new<datum_spacevine_controller>(locate(8, 6, 1), Dm.list(), null, null));
        var monkey = r.In(() => Dm.@new<mob_living_carbon_human_species_monkey>(locate(5, 6, 1)));
        var mouse = r.In(() => Dm.@new<mob_living_basic_mouse>(locate(6, 6, 1)));
        var crowbar = r.In(() => Dm.@new<obj_item_crowbar>(locate(4, 4, 1)));
        var weakref = r.In(() => WEAKREF(crowbar));

        Assert.Contains("Begin Nar'Sie Roundender", Options(r, narsie));
        Assert.Contains("--- /narsie ---", Options(r, narsie));
        Assert.Contains("Delete Vines", Options(r, vines));
        Assert.Contains("Modify bodypart", Options(r, monkey));
        List<string> human = Options(r, bob);
        Assert.Contains("Modify bodypart", human);
        Assert.Contains("Set Species", human);
        Assert.Contains("Start/Stop Deadchat Plays", Options(r, mouse));
        Assert.Contains("Mark Object", Options(r, crowbar));
        Assert.Contains("Mark Object", Options(r, (datum)weakref));
        Assert.Contains("Mark Object", Options(r, r.In(() => (turf)locate(3, 3, 1))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheEditsDoWhatTheTypesHookOnThem()
    {
        var (r, _, bob) = Room(20001);

        // an anomaly made immortal stops its countdown, and mortal again starts it
        var anomaly = r.In(() => Dm.@new<obj_effect_anomaly_flux>(locate(12, 6, 1)));
        Assert.True(r.In(() => Dm.truthy(anomaly.countdown.started)));
        Edit(r, anomaly, "immortal", TRUE);
        Assert.False(r.In(() => Dm.truthy(anomaly.countdown.started)));
        Edit(r, anomaly, "immortal", FALSE);
        Assert.True(r.In(() => Dm.truthy(anomaly.countdown.started)));

        // an energy gun made self-charging processes
        var laser = r.In(() => Dm.@new<obj_item_gun_energy_laser>(locate(4, 4, 1)));
        Assert.False(r.In(() => Dm.@in(laser, SSobj.processing)));
        Edit(r, laser, "selfcharge", TRUE);
        Assert.True(r.In(() => Dm.@in(laser, SSobj.processing)));
        Edit(r, laser, "selfcharge", FALSE);
        Assert.False(r.In(() => Dm.@in(laser, SSobj.processing)));

        // a shotgun edited sawn-off redraws as one
        var shotgun = r.In(() => Dm.@new<obj_item_gun_ballistic_shotgun_riot>(locate(4, 4, 1)));
        Edit(r, shotgun, "sawn_off", TRUE);
        Assert.EndsWith("_sawn", r.In(() => Dm.str(shotgun.icon_state)));

        // a lipstick edited open shows uncapped
        var lipstick = r.In(() => Dm.@new<obj_item_lipstick>(locate(4, 4, 1)));
        Edit(r, lipstick, "open", TRUE);
        Assert.EndsWith("_uncap", r.In(() => Dm.str(lipstick.icon_state)));

        // an injector edited used shows empty
        var injector = r.In(() => Dm.@new<obj_item_dnainjector_clumsymut>(locate(4, 4, 1)));
        Edit(r, injector, "used", TRUE);
        Assert.EndsWith("0", r.In(() => Dm.str(injector.icon_state)));

        // a label's edited text renames it through update_label_name, and the edit is flagged
        var label = r.In(() => Dm.@new<obj_item_label>(locate(4, 4, 1)));
        Assert.Equal(1f, Dm.num(Edit(r, label, "label_name", "Hello")));
        Assert.Contains("Hello", r.In(() => Dm.str(label.name)));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(label.datum_flags, DF_VAR_EDITED))));

        // a law rack cut to three slots drops the module in its fifth
        var rack = r.In(() => Dm.@new<obj_machinery_ai_law_rack>(locate(10, 4, 1)));
        var module = r.In(() =>
        {
            var m = Dm.@new<obj_item_ai_module_law_supplied_freeform>(rack);
            rack.ai_modules[5] = m;
            return m;
        });
        Edit(r, rack, "law_slots", 3);
        Assert.Equal(3, r.In(() => rack.ai_modules.len));
        Assert.Same(r.In(() => get_turf(rack)), r.In(() => module.loc));

        // a song's volume goes through set_volume's clamp
        var synth = r.In(() => Dm.@new<obj_item_instrument_piano_synth>(locate(5, 4, 1)));
        Edit(r, synth.song, "volume", 500);
        Assert.Equal(r.In(() => Dm.num(synth.song.max_volume)), r.In(() => Dm.num(synth.song.volume)));

        // the dreams sect's protection, switched on, protects every chaplain
        r.In(() => bob.mind.holy_role = HOLY_ROLE_PRIEST);
        var sect = r.In(() => Dm.@new<datum_religion_sect_dreams>());
        Edit(r, sect, "dream_protection", TRUE);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_dream_protection))));
        Edit(r, sect, "dream_protection", FALSE);
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_dream_protection))));

        // the dynamic rulesets refuse an edit of their config tag
        var ruleset = r.In(() => Dm.each<datum_dynamic_ruleset>(Dm.list(Dm.@new<datum_dynamic_ruleset_roundstart_traitor>(Dm.list()))).Single());
        Assert.Equal(0f, Dm.num(Edit(r, ruleset, "config_tag", "Other")));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnAwakenedPlushieComplainsAtAnAdminsEdit()
    {
        var (r, feed, bob) = Room(20002);
        var plushie = r.In(() =>
        {
            var p = Dm.@new<obj_item_toy_plush>(locate(3, 2, 1));
            Waiting.NoSleep(p.AddComponent(typeof(datum_component_edit_complainer)));
            return p;
        });
        var crowbar = r.In(() => Dm.@new<obj_item_crowbar>(locate(4, 4, 1)));
        r.Command(() =>
        {
            mob caller = usr;
            usr = bob;
            try { Waiting.Detach(bob.client.modify_variables(crowbar, "name", 1)); }
            finally { usr = caller; }
        });
        r.Step(2);
        Answer(r, bob, "TextInputModal", "act/submit", Dm.list(Dm.kv("entry", "Edited Crowbar")));
        Assert.Equal("Edited Crowbar", r.In(() => crowbar.name));
        r.Step(Second);
        Assert.True(feed.Chat.Any(c => c.Html != null && c.Html.Contains(plushie.name, StringComparison.Ordinal)), "the plushie said nothing");
    }

    [Fact]
    public void DeleteVinesPurgesTheCluster()
    {
        var (r, _, bob) = Room(20003);
        var master = r.In(() =>
        {
            var c = Dm.@new<datum_spacevine_controller>(locate(8, 6, 1), Dm.list(), null, null);
            STOP_PROCESSING(SSobj, c);
            return c;
        });
        var first = r.In(() => Dm.each<obj_structure_spacevine>(master.vines).Single());
        var second = r.In(() => (obj_structure_spacevine)Waiting.NoSleep(master.spawn_spacevine_piece(locate(9, 6, 1) as turf, first)));

        // No keeps them
        Topic(r, bob, master, VV_HK_SPACEVINE_PURGE);
        Answer(r, bob, "AlertModal", "act/choose", Dm.list(Dm.kv("choice", "No")));
        Assert.False(r.In(() => QDELETED(first)));

        Topic(r, bob, master, VV_HK_SPACEVINE_PURGE);
        Answer(r, bob, "AlertModal", "act/choose", Dm.list(Dm.kv("choice", "Yes")));
        Assert.True(r.In(() => QDELETED(first) && QDELETED(second)));
        Assert.True(r.In(() => QDELETED(master)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheDeadchatDropdownRemovesDeadchatControl()
    {
        var (r, _, bob) = Room(20004);
        var mouse = r.In(() => Dm.@new<mob_living_basic_mouse>(locate(6, 6, 1)));
        r.In(() => Waiting.NoSleep(mouse.deadchat_plays()));
        Assert.NotNull(r.In(() => mouse.GetComponent(typeof(datum_component_deadchat_control))));

        // the component takes the shared option over (COMPONENT_VV_HANDLED): its own prompt, not the movable's "Allow"
        Topic(r, bob, mouse, VV_HK_DEADCHAT_PLAYS);
        Answer(r, bob, "AlertModal", "act/choose", Dm.list(Dm.kv("choice", "Cancel")));
        Assert.NotNull(r.In(() => mouse.GetComponent(typeof(datum_component_deadchat_control))));

        Topic(r, bob, mouse, VV_HK_DEADCHAT_PLAYS);
        Answer(r, bob, "AlertModal", "act/choose", Dm.list(Dm.kv("choice", "Remove")));
        Assert.Null(r.In(() => mouse.GetComponent(typeof(datum_component_deadchat_control))));
        r.AssertNoRuntimes();
    }
}
