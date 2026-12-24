using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Locale;

/// <summary>
/// Texts that code puts together from picked words keep the key of their sentence and the words as its values, while their English is what tg makes:
/// lines of the strings folder with a <c>@pick</c>, an ion storm's laws, what a hallucination says, a memory's story, a joined description, the mood after a death.
/// </summary>
public class PickedWordsTests
{
    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(24, 9, seed: seed);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root));
        return r;
    }

    // the text a record makes: what a client without the language would show
    private static string English(I18n.Record record) => Dm.text(record.Key.Template, record.Args.Select(arg => (object)(arg.Nested == null ? arg.Text : English(arg.Nested))).ToArray());

    [Fact]
    public void ALineOfTheStringsFolder_HasItsPickedWordsAsValues()
    {
        AudioRoom r = Room(9901);
        r.In(() =>
        {
            var keys = new HashSet<string>();
            for (int i = 0; i < 200; i++)
            {
                string mission = Dm.str(pick_list_replacements(SPY_OBJECTIVE_FILE, "objective_body"));
                Assert.DoesNotContain("@pick", mission);
                I18n.Record record = I18n.OfString(mission);
                Assert.Equal(mission, English(record));
                Assert.Equal(record.Key.Template.Split("[]").Length - 1, record.Args.Length);
                keys.Add(record.Key.Id);
            }
            Assert.True(keys.Count > 25, "all kinds of missions");
        });
    }

    [Fact]
    public void AnIonLaw_KeepsItsSentenceAndItsWords()
    {
        AudioRoom r = Room(9902);
        r.In(() =>
        {
            for (int i = 0; i < 300; i++)
            {
                string law = Dm.str(generate_ion_law());
                Assert.Equal(law, English(I18n.OfString(law)));
            }
        });
    }

    [Fact]
    public void ANamePutIntoALine_IsPutIntoItsValuesToo()
    {
        using (new World(118).Enter())
        {
            var line = new TextKey("test/line", "[]what are you hiding?", null);
            string said = I18n.Kept(line, "%TARGETNAME%, ");
            string named = I18n.Replaced(I18n.LeftOf(said, said.ToUpperInvariant()), "%TARGETNAME%", "Ann");
            Assert.Equal("Ann, WHAT ARE YOU HIDING?", named);
            I18n.Record record = I18n.OfString(named);
            Assert.Same(line, record.Key);
            Assert.Equal("Ann, ", Assert.Single(record.Args).Text);

            // the mark in the key's own words: the translation would show it
            string own = I18n.Kept(new TextKey("test/own", "%NAME% and []", null), "Bob");
            Assert.Null(I18n.OfString(I18n.Replaced(own, "%NAME%", "Ann")));
            string outer = I18n.Replaced(I18n.Kept(new TextKey("test/outer", "<b>[]</b>", null), own), "%NAME%", "Ann");
            Assert.Equal((I18n.ArgKind.Raw, "Ann and Bob"), (I18n.OfString(outer).Args[0].Kind, I18n.OfString(outer).Args[0].Text));
            Assert.Same(named, I18n.Replaced(named, "%NAME%", "Bob"));
        }
    }

    [Fact]
    public void WhatAHallucinationMakesAPlayerSay_IsTheGamesOwn()
    {
        AudioRoom r = Room(9903);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            I18n.SetRecording(World.Current, true);
            string line = Dm.str(pick_list_replacements("hallucination.json", "getout"));
            Assert.Equal(line, English(game_words(bob, line)));
            Assert.Null(game_words(bob, new string(line))); // the same words from the player
        });
    }

    [Fact]
    public void AStoryADescriptionAndAMood_AreMadeOfTextsWithKeys()
    {
        AudioRoom r = Room(9904);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob"), ann = r.Join(5, 4, "Ann");
        r.In(() =>
        {
            ann.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_chief_medical_officer)) as datum_job);
            bob.add_mob_memory(typeof(datum_memory_was_slipped), Dm.named("antagonist", "a banana peel"));
            var slip = (datum_memory)bob.mind.memories[typeof(datum_memory_was_slipped)];
            Assert.StartsWith("The slipping of ", Dm.str(slip.name));
            Assert.Same(Anomaly.Core.Tg.Texts.datums_memory_general_memories.the_slipping_of, I18n.OfString(Dm.str(slip.name)).Key);
            for (int i = 0; i < 20; i++)
            {
                string story = Dm.str(slip.generate_story(STORY_ENGRAVING, STORY_FLAG_DATED));
                I18n.Record told = I18n.OfString(story);
                Assert.Equal(story, English(told).Trim(), ignoreCase: true);
                Assert.All(told.Args.Where(piece => piece.Text.Length > 0), piece => Assert.NotNull(piece.Nested));
            }

            var ash = Dm.@new<obj_item_paper_bin_bundlenatural>(bob.loc);
            string desc = ((obj_item_stack_cable_coil)ash.binding_cable).desc;
            Assert.EndsWith(" Non-natural.", desc);
            Assert.Equal(2, I18n.OfString(desc).Args.Count(part => part.Nested != null));

            // the capital the code gives the finished line does not cost it its key
            var mood = (datum_mood_event)Dm.@new<datum_mood_event_conditional_see_death>("test");
            mood.owner = bob;
            Waiting.NoSleep(mood.add_effects(ann, FALSE, TRUE));
            Assert.Equal("The chief medical officer just exploded in front of me!!", Dm.str(mood.description));
            Assert.Equal("the chief medical officer", I18n.OfString(Dm.str(mood.description)).Args[0].Text);

            var donut = Dm.@new<obj_item_food_donut_plain>(bob.loc);
            donut.is_decorated = FALSE;
            donut.name = Dm.initial(donut, (atom p) => p.name);
            Waiting.NoSleep(donut.decorate_donut());
            Assert.Equal(("sprinkled", "donut"), (I18n.OfString(donut.name).Args[0].Text, I18n.OfString(donut.name).Args[1].Text));
        });
    }

    [Fact]
    public void AValueWithASpaceAfterIt_IsNotWrappedAgainWhenItIsShownAgain()
    {
        using (new World(119).Enter())
        {
            I18n.SetRecording(World.Current, true);
            var spaced = new TextKey("test/spaced", "[] ", null);
            for (int i = 0; i < 3; i++)
            {
                string text = I18n.T(spaced, new string("<img>"));
                Assert.Equal("<img> ", text);
                Assert.Equal(I18n.ArgKind.Raw, Assert.Single(I18n.Find(text).Args).Kind);
            }
            // a text of the game with nothing around it is still known by its value
            I18n.T(new TextKey("test/word", "<b>[]</b>", null), "x");
            Assert.Equal(I18n.ArgKind.Nested, I18n.Find(I18n.T(spaced, new string("<b>x</b>"))).Args[0].Kind);
        }
    }

    [Fact]
    public void BloodStainsDocksAreasAndQuirks_KeepTheirNamesAsValues()
    {
        AudioRoom r = Room(9906);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            I18n.SetRecording(World.Current, true);
            DmList blood = Dm.list(Dm.kv("Test DNA", get_blood_type(typeof(datum_blood_type_human_o_minus))));

            var bar = Dm.@new<obj_item_crowbar>(bob.loc);
            Waiting.NoSleep(bar.add_blood_DNA(blood));
            string name = Dm.str(bar.get_examine_name(bob));
            Assert.Equal("a blood-stained <em>pocket crowbar</em>", name);
            I18n.Record stained = I18n.Find(name).Args[0].Nested;
            Assert.Equal(["blood-stained", "<em>pocket crowbar</em>"], stained.Args.Select(arg => arg.Text));
            Assert.All(stained.Args, arg => Assert.NotNull(arg.Nested));

            var pool = Dm.@new<obj_effect_decal_cleanable_blood>(bob.loc);
            pool.dried = TRUE;
            pool.update_name();
            Assert.Equal("dried pool of blood", pool.name);
            Assert.Equal(["pool of", "blood"], I18n.OfString(pool.name).Args[1].Nested.Args.Select(arg => arg.Text));

            // an area's own name reaches a message with its key
            area hall = Dm.@new<area_station_hallway_primary_central>();
            Assert.Equal(I18n.ArgKind.Nested, I18n.Find(I18n.T(new TextKey("test/died", "[] died at []", null), "Bob", get_area_name(hall))).Args[1].Kind);

            var dock = Dm.@new<obj_docking_port_stationary>(bob.loc);
            dock.name = "port bay 2";
            var shuttle = Dm.@new<obj_docking_port_mobile>(bob.loc);
            shuttle.mode = SHUTTLE_RECHARGING;
            string status = Dm.str(shuttle.getStatusText());
            Assert.Equal(status, English(I18n.Find(status)));

            foreach (Type quirk in new[] { typeof(datum_quirk_clumsy), typeof(datum_quirk_light_drinker) })
                Waiting.Detach(bob.add_quirk(quirk));
            string quirks = Dm.str(bob.get_quirk_string());
            Assert.Equal("Clumsy, Light Drinker", quirks);
            Assert.Equal(quirks, English(I18n.OfString(quirks)).Trim());

            Waiting.NoSleep(bob.add_personalities(Dm.list(typeof(datum_personality_introvert), typeof(datum_personality_callous))));
            string known = Dm.str(bob.get_parsonality_string());
            datum_personality introvert = Dm.@new<datum_personality_introvert>();
            Assert.Contains(span_tooltip(Dm.str(introvert.desc), Dm.str(introvert.name)), known);
            Assert.Contains(I18n.Find(known).Args, arg => arg.Nested?.Args.Length == 2 && arg.Nested.Args[1].Nested != null);
        });
    }

    [Fact]
    public void ABanNotice_ReadsAsTgsAndItsLinesHaveKeys()
    {
        AudioRoom r = Room(9905);
        r.In(() =>
        {
            I18n.SetRecording(World.Current, true);
            const string Head = "<span class='boldannounce'>You have been banned by Boss from the server.\nReason: too loud</span><br><span class='danger'>";
            string by = I18n.T(Anomaly.Core.Tg.Texts.misc_server.you_have_been_banned_by_from, "Boss", "the server");
            Assert.Equal(Head + "This ban is permanent. The round ID is 7.</span></span>", datum_admins.ban_notice(by, "too loud", null, "7"));
            string notice = datum_admins.ban_notice(by, "too loud", I18n.T(Anomaly.Core.Tg.Texts.misc_server.ban_duration, 5, "minute", "s"), "7");
            Assert.Equal(Head + "This ban is temporary, it will be removed in 5 minutes. The round ID is 7.</span></span>", notice);
            string shown = datum_admins.ban_notice_with_appeal(notice);
            Assert.StartsWith("<span class='boldannounce'>" + notice + "<br><span class='danger'>To appeal this ban go to ", shown);
            var known = new List<string>();
            Anomaly.Core.Locale.LocaleHtml.Translate(shown, part => { if (I18n.Find(part) is { } record) known.Add(record.Key.Id["misc/server/".Length..]); return null; });
            Assert.Equal(["banned-and-why", "this-ban-is-temporary-the-round-id", "to-appeal-this-ban-go-to"], known);
        });
    }
}
