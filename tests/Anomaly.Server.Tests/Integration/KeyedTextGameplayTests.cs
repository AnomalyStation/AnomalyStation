using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Locale;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Atom = Anomaly.Core.Tg.Texts.game_atom_atom_examine;
using IonStorm = Anomaly.Core.Tg.Texts.modules_events_ion_storm;
using Items = Anomaly.Core.Tg.Texts.game_objects_items;
using Job = Anomaly.Core.Tg.Texts.modules_jobs_job_types__job;
using Lists = Anomaly.Core.Tg.Texts.__HELPERS__lists;
using Said = Anomaly.Core.Tg.Texts.misc_server;
using Objs = Anomaly.Core.Tg.Texts.game_objects_objs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Game text in the client's language, through the real server (docs/ai/specs/localization.md 3.4): a client that
/// shows another language is sent the key and arguments behind its chat lines and balloon alerts, and renders
/// its language's text of that key with them, names in their grammatical forms; an English client in the same round gets
/// the same lines as before.
/// </summary>
[Collection("client language")]
public class KeyedTextGameplayTests
{
    private const int Second = 20;

    // Texts of the game whose shapes the test needs: two names; a number and a text of the game; a balloon with a name.
    private static readonly TextKey Kicks = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_alien_larva_larva_defense.kicks;
    private static readonly TextKey HandTo = Anomaly.Core.Tg.Texts.datums_ai_robot_customer_robot_customer_controller.you_hand_to;
    private static readonly TextKey NoPower = Anomaly.Core.Tg.Texts.game_machinery_slotmachine.no_power;
    private static readonly TextKey CantReach = Anomaly.Core.Tg.Texts.datums_status_effects_cuffed_item.cant_reach;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [Fact]
    public void A_client_of_another_language_gets_the_records_and_renders_its_own_text()
    {
        var config = new ServerConfig { Seed = 19113, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19113, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        alice.Session.ShowsAnotherLanguage = () => true;
        bob.Session.ShowsAnotherLanguage = () => false;
        var aliceGot = new List<ServerText>();
        var bobGot = new List<ServerText>();
        alice.Client.ServerTextReceived += aliceGot.Add;
        bob.Client.ServerTextReceived += bobGot.Add;
        try
        {
            w.Run(Second); // the join, and Alice's language choice reaches the server

            In(w, () =>
            {
                mob a = (GLOB.directory["alice"] as client).mob, b = (GLOB.directory["bob"] as client).mob;
                a.name = "Zq Ann";
                a.gender = "female";
                b.name = "Zq Bob";
                b.gender = "male";
                to_chat(a, span_notice(I18n.T(Kicks, b, new obj_item_screwdriver_red()))); // its name is its parent type's
                foreach (mob viewer in new[] { a, b })
                {
                    to_chat(viewer, span_danger(I18n.T(Kicks, a, b)));
                    to_chat(viewer, span_notice(I18n.T(HandTo, 3, I18n.T(NoPower))));
                    viewer.balloon_alert(viewer, I18n.T(CantReach, b));
                }
                return 0;
            });
            w.Run(Second);

            ServerText Line(List<ServerText> got, string word) => Assert.Single(got, t => (t.Html ?? "").Contains(word));
            const string kicks = "Zq Ann kicks Zq Bob!", hand = "You hand 3 to no power!.";

            // the English client: the same English lines, nothing added
            Assert.Contains(kicks, Line(bobGot, kicks).Html);
            Assert.All(bobGot, t => Assert.Null(t.Runs));

            // the other client: the same English, with the key and the arguments of each part
            ServerText kick = Line(aliceGot, kicks);
            Assert.Equal(Line(bobGot, kicks).Html, kick.Html);
            TextRun run = Assert.Single(kick.Runs);
            Assert.Equal(1, run.Part); // the walk asks about the whole line first, then about the text inside the span
            Assert.Equal(TextKey.HashOf("modules/mob/living/carbon/alien/larva/larva_defense/kicks"), run.Record.Key);
            Assert.Equal(new[] { (TextArgKind.Name, "Zq Ann", "female"), (TextArgKind.Name, "Zq Bob", "male") }, run.Record.Args.Select(x => (x.Kind, x.Text, x.Gender)));
            TextRecord named = Assert.Single(Line(aliceGot, "kicks the screwdriver").Runs).Record;
            Assert.Equal(new[] { 0UL, Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver.Hash }, named.Args.Select(x => x.Key));
            TextRecord count = Assert.Single(Line(aliceGot, hand).Runs).Record;
            Assert.Equal(new[] { (TextArgKind.Number, "3"), (TextArgKind.Nested, "no power!") }, count.Args.Select(x => (x.Kind, x.Text)));
            Assert.Equal(3f, count.Args[0].Number);
            Assert.Equal(NoPower.Hash, count.Args[1].Nested.Key);

            // and what that client shows: its language's texts, the name in its form, the verb by the gender
            string folder = Path.Combine(Path.GetTempPath(), "anomaly-keyed-text-" + Guid.NewGuid().ToString("N"));
            void Message(TextKey key, string fluent)
            {
                string file = Path.Combine(folder, key.Id.Substring(0, key.Id.LastIndexOf('/')) + ".ftl");
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, key.Id.Substring(key.Id.LastIndexOf('/') + 1) + " = " + fluent + "\n");
            }
            Message(Kicks, "{ CAPITALIZE(CASE($a1, \"nom\")) } пнул{ GENDER($a1) ->\n   *[male] {\"\"}\n    [female] а\n    [neuter] о\n    [plural] и\n } { CASE($a2, \"acc\") }!");
            Message(HandTo, "Вы отдаёте { $a1 } { $a1 ->\n    [one] монету\n   *[few] монеты\n    [many] монет\n }, и вам { $a2 }.");
            Message(NoPower, "богато");
            Message(CantReach, "не достать до { CASE($a1, \"gen\") }!");
            // Bob's name is no text of the game, so its entry is given here
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "test-names.ftl"), "bob = Зк Боб\n    .gen = Зк Боба\n    .acc = Зк Боба\n    .gender = male\n");
            Loc.Set(new LocaleData { Code = "zz" }, new FluentMessages(folder, "ru", // Russian plural rules
                english => english == "Zq Bob" ? ("test-names", "bob") : Loc.EntryOf(english)));
            Assert.Contains(">Zq Ann пнула Зк Боба!<", Loc.Html(kick.Html, kick.Runs));
            Assert.Contains(">Вы отдаёте 3 монеты, и вам богато.<", Loc.Html(Line(aliceGot, hand).Html, Line(aliceGot, hand).Runs));
            ServerText balloon = Line(aliceGot, "reach");
            Assert.Equal("balloon", balloon.Type);
            Assert.Equal("не достать до Зк Боба!", Loc.Html(balloon.Html, balloon.Runs));
            // a text that arrives with no record is still found by its English, when its message takes no argument
            Assert.Equal("богато", Loc.T("no power!"));
            Assert.Equal("<b>богато</b>", Loc.Html("<b>no power!</b>"));
            Assert.Empty(Loc.Messages.Problems);
            Directory.Delete(folder, true);
        }
        finally { Loc.Set(null); }
    }

    // The records of a line's runs, and the records inside them.
    private static IEnumerable<TextRecord> Records(ServerText line)
    {
        IEnumerable<TextRecord> Of(TextRecord r) => r.Args.Where(a => a.Nested != null).SelectMany(a => Of(a.Nested)).Prepend(r);
        return (line.Runs ?? []).SelectMany(run => Of(run.Record));
    }

    // Runs <paramref name="check"/> with a language "zz" whose only messages are the given ones.
    private static void InLanguage((TextKey Key, string Fluent)[] messages, Action check)
    {
        string folder = Path.Combine(Path.GetTempPath(), "anomaly-keyed-text-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var group in messages.GroupBy(m => m.Key.Id.Substring(0, m.Key.Id.LastIndexOf('/'))))
            {
                string file = Path.Combine(folder, group.Key + ".ftl");
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllLines(file, group.Select(m => m.Key.Id.Substring(group.Key.Length + 1) + " = " + m.Fluent));
            }
            Loc.Set(new LocaleData { Code = "zz" }, new FluentMessages(folder, "ru", Loc.EntryOf));
            check();
            Assert.Empty(Loc.Messages.Problems);
        }
        finally
        {
            Loc.Set(null);
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void A_window_and_a_paper_bring_the_records_of_their_made_texts()
    {
        var config = new ServerConfig { Seed = 19115, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19115, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        alice.Session.ShowsAnotherLanguage = () => true;
        bob.Session.ShowsAnotherLanguage = () => false;
        var aliceGot = new List<IReadOnlyDictionary<string, TextRecord>>();
        var bobGot = new List<IReadOnlyDictionary<string, TextRecord>>();
        var lines = new List<ServerText>();
        alice.Client.ServerTextReceived += lines.Add;
        alice.Client.Replica.WindowTextsReceived += aliceGot.Add;
        bob.Client.Replica.WindowTextsReceived += bobGot.Add;
        w.Run(Second);

        In(w, () =>
        {
            mob a = (GLOB.directory["alice"] as client).mob, b = (GLOB.directory["bob"] as client).mob;
            foreach (mob reader in new[] { a, b })
            {
                var made = Dm.@new<obj_item_paper>(reader.loc);
                made.add_raw_text(text_of_pieces("", "<hr>A report: ", I18n.Kept(HandTo, 3, I18n.T(NoPower)), "<br>", I18n.Verbatim("typed")));
                made.add_raw_text("written by hand");
                Waiting.NoSleep(made.ui_interact(reader));
            }
            // a line that was made long before it is said (what a phobia says when it is gone) has its key still
            var phobia = Dm.@new<datum_brain_trauma_mild_phobia>("spiders");
            for (int i = 0; i < 9000; i++) I18n.T(HandTo, i, "no one");
            to_chat(a, phobia.lose_text);
            // the laws on a silicon's status tab: a window too
            var laws = (datum_ai_laws)Dm.@new<datum_ai_laws>();
            laws.add_hacked_law(I18n.Kept(IonStorm.is_human, "LAMARR"));
            a.client.stat_panel.send_message("update_stat", Dm.list(Dm.kv("global_data", Dm.list()), Dm.kv("other_str", laws.get_law_list(render_html: 0f))), force: 1f);
            return 0;
        });
        w.Run(2 * Second);

        const string english = "<hr>A report: You hand 3 to no power!.<br>typed";
        foreach (RealHeadlessWorld.Player reader in new[] { alice, bob }) // both windows have the same English
        {
            UiWindowState window = Assert.Single(reader.Client.Replica.UiWindows.Values, open => open.Interface == "PaperSheet");
            Assert.Equal([english, "written by hand"], window.Merged.Get("raw_text_input").Items.Select(input => input.Get("raw_text").Text));
        }
        Assert.Empty(bobGot);
        TextRecord fear = Assert.Single(Records(Assert.Single(lines, line => line.Html?.Contains("no longer feel afraid") == true)), record => record.Args[0].Text == "spiders");
        Assert.Equal(Anomaly.Core.Tg.Texts.datums_brain_damage_phobia.you_no_longer_feel_afraid_of.Hash, fear.Key);
        TextRecord told = Assert.Single(aliceGot.SelectMany(texts => texts), text => text.Key == english).Value; // told once, though the window is refreshed
        Assert.Equal(TextArgKind.Verbatim, told.Args[3].Kind);
        string law = Assert.Single(aliceGot.SelectMany(texts => texts.Keys), text => text.EndsWith(" LAMARR IS HUMAN"));
        InLanguage([(HandTo, "Вы отдаёте { $a1 }: { $a2 }"), (NoPower, "зк"), (IonStorm.is_human, "{ $a1 } — ЧЕЛОВЕК"), (Anomaly.Core.Tg.Texts.datums_ai_laws_ai_laws.law, "{ $a1 } { $a2 }")], () =>
        {
            Assert.EndsWith(": LAMARR — ЧЕЛОВЕК", Loc.T(law));
            Assert.Equal("<hr>A report: Вы отдаёте 3: зк<br>typed", Loc.TextOf(english));
            Assert.Equal("written by hand", Loc.TextOf("written by hand"));
        });
    }

    [Fact]
    public void The_first_clients_own_join_comes_with_its_keys()
    {
        var config = new ServerConfig { Seed = 19114, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19114, TimeoutSteps = 4000 }, config, strict: false);
        List<ServerText> Joined(string name, bool localized)
        {
            var client = new GameClient(w.Network.CreateClient(), "127.0.0.1", w.Server.Port, name) { Localized = localized };
            var got = new List<ServerText>();
            client.ServerTextReceived += got.Add;
            Assert.Equal(FeedPhase.Playing, w.Connect(client));
            w.Adopt(name, client);
            w.Run(Second);
            return got;
        }

        List<ServerText> alice = Joined("Alice", true);
        ServerText role = Assert.Single(alice, t => (t.Html ?? "").Contains("You are the Assistant."));
        Assert.All(Joined("Bob", false), t => Assert.Null(t.Runs));
        InLanguage([(Job.you_are_the, "Вы { $a1 }."), (Job.prefix_your_message_with_h_to_speak, "<b>Пишите :h.</b>")], () =>
        {
            string shown = Loc.Html(role.Html, role.Runs);
            Assert.Contains("<b>Вы Assistant.</b>\n", shown);
            Assert.Contains("\n&bull; As the Assistant you answer directly to", shown); // no text in this language
            Assert.Contains("\n&bull; <b>Пишите :h.</b>", shown);
        });

        // a replay joins them the same way
        CommandLog log = CommandLog.Parse(w.Host.Log.ToText(), out string error);
        Assert.Null(error);
        Assert.Equal(new[] { ("Alice", true), ("Bob", false) }, log.Commands.Where(c => c.Kind == CommandKind.Join).Select(c => (c.Text, c.Localized)));

        // the arrival, as the announcement system says it
        var heard = new List<ServerText>();
        w.Players[0].Client.ServerTextReceived += heard.Add;
        In(w, () =>
        {
            mob a = (GLOB.directory["alice"] as client).mob;
            object line = Dm.@new<datum_aas_config_entry_arrival>().compile_announce(Dm.list(Dm.kv("PERSON", "Carol"), Dm.kv("RANK", "Botanist")));
            Assert.Equal("Carol has signed up as Botanist", line);
            Anomaly.Core.Kernel.Waiting.Detach(Dm.@new<obj_item_crowbar>(a.loc).say(line));
            return 0;
        });
        w.Run(Second);
        ServerText arrival = Assert.Single(heard, t => (t.Html ?? "").Contains("Carol has signed up"));
        InLanguage([(Anomaly.Core.Tg.Texts.game_machinery_announcement_system.has_signed_up_as, "{ $a1 } на борту: { $a2 }")],
            () => Assert.Contains("Carol на борту: Botanist", Loc.Html(arrival.Html, arrival.Runs)));
    }

    [Fact]
    public void An_examine_box_comes_with_the_keys_of_its_sentences()
    {
        var config = new ServerConfig { Seed = 19115, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19115, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        alice.Session.ShowsAnotherLanguage = () => true;
        bob.Session.ShowsAnotherLanguage = () => false;
        var aliceGot = new List<ServerText>();
        var bobGot = new List<ServerText>();
        alice.Client.ServerTextReceived += aliceGot.Add;
        bob.Client.ServerTextReceived += bobGot.Add;
        w.Run(Second);

        ServerText Examined(List<ServerText> got, string player, atom what)
        {
            got.Clear();
            In(w, () =>
            {
                Anomaly.Core.Kernel.Waiting.Detach((GLOB.directory[player] as client).mob.run_examinate(what));
                return 0;
            });
            w.Run(Second);
            return Assert.Single(got, t => (t.Html ?? "").Contains("fieldset_legend"));
        }
        T Near<T>(Func<object, T> make) where T : atom => In(w, () => make((GLOB.directory["alice"] as client).mob.loc));

        obj_item_crowbar bar = Near(at => Dm.@new<obj_item_crowbar>(at));
        ServerText box = Examined(aliceGot, "alice", bar);
        const string english = "That's a pocket crowbar.\nA small crowbar. This handy tool is useful for lots of things, such as prying floor tiles or opening unpowered doors.\n"
            + "It is a small and conductive item made of iron.\nSee combat information.";
        Assert.Equal(english, HtmlText.ToPlain(box.Html));
        ServerText plain = Examined(bobGot, "bob", bar);
        Assert.Null(plain.Runs);
        Assert.Equal(english, HtmlText.ToPlain(plain.Html));

        // what is only marks around values ("[].", "[][]<em>[]</em>") needs no text in the language
        InLanguage([(Atom.text_5, "{ $a1 }"), (Atom.thats, "Это"), (Atom.a, "Это { $a3 } { $a4 }{ $a5 }."), (Atom.made_of, "из { $a1 }"),
            (Items.item, "предмет"), (Objs.conductive, "проводящий"), (Lists.and, "и"), (Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar, "ломик"), (Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar__desc, "Описание.")], () =>
        {
            // a tag with no text in the language keeps its English inside the translated sentence
            Assert.Equal("Это ломик.\nОписание.\nЭто small и проводящий предмет из iron.\nSee combat information.", HtmlText.ToPlain(Loc.Html(box.Html, box.Runs)));
        });

        // a sentence that holds a line break itself, and a mob, whose title takes the bare name
        ServerText beaker = Examined(aliceGot, "alice", Near(at => Dm.@new<obj_item_reagent_containers_cup_beaker>(at)));
        Assert.Contains(Records(beaker), r => r.Key == Atom.it_contains_nothing.Hash);
        ServerText mouse = Examined(aliceGot, "alice", Near(at => Dm.@new<mob_living_basic_mouse>(at)));
        InLanguage([(Anomaly.Core.Tg.Texts.types_mob_living_basic.mob_living_basic_mouse, "мышь")],
            () => Assert.Contains("<em>мышь</em>.", Loc.Html(mouse.Html, mouse.Runs)));
    }

    /// <summary>
    /// Names and descriptions that code gives a thing, seen by a client that came long after: in the examine box, inside a
    /// message, and at the crosshair. The article is the English text's own; what a player wrote stays.
    /// </summary>
    [Fact]
    public void Names_made_at_run_time_come_with_their_keys()
    {
        var config = new ServerConfig { Seed = 19116, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19116, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player bob = w.Join("Bob"); // an English client: nothing is recorded
        mob b = In(w, () => (GLOB.directory["bob"] as client).mob);
        T Make<T>(Func<object, T> make) where T : atom => In(w, () => make(b.loc));
        obj_item_card_id card = Make(at => Dm.@new<obj_item_card_id_advanced>(at));
        In(w, () =>
        {
            card.registered_name = "Zq Ann";
            card.assignment = "Assistant";
            card.update_label();
            return 0;
        });
        obj_item_clothing_shoes shoes = Make(at => Dm.@new<obj_item_clothing_shoes_sneakers_black>(at));
        obj_item_clothing_under brown = Make(at => Dm.@new<obj_item_clothing_under_color_brown>(at));
        obj_machinery_chem_master machine = Make(_ => Dm.@new<obj_machinery_chem_master>(Builtins.get_step(b, 4))); // (beside them, since it is solid)
        obj_item_screwdriver renamed = Make(at => Dm.@new<obj_item_screwdriver>(at));
        renamed.name = new string("brown jumpsuit"); // what a player typed

        RealHeadlessWorld.Player alice = w.Join("Alice");
        alice.Session.ShowsAnotherLanguage = () => true;
        bob.Session.ShowsAnotherLanguage = () => false;
        var got = new List<ServerText>();
        alice.Client.ServerTextReceived += got.Add;
        ContextHintsMessage hover = null, bobs = null;
        alice.Client.ContextHintsReceived += h => hover = h;
        bob.Client.ContextHintsReceived += h => bobs = h;
        w.Run(Second);
        In(w, () => { Anomaly.Core.Kernel.Waiting.NoSleep((GLOB.directory["alice"] as client).mob.forceMove(b.loc)); return 0; }); // in reach of the things
        w.Run(Second);

        ServerText Told(string start, Func<string> line)
        {
            got.Clear();
            In(w, () => { to_chat((GLOB.directory["alice"] as client).mob, line()); return 0; });
            w.Run(Second);
            return Assert.Single(got, t => (t.Html ?? "").Contains(start));
        }
        ContextHintsMessage Hovered(RealHeadlessWorld.Player player, atom what)
        {
            hover = bobs = null;
            Assert.True(player.Session.Hover(new ClickTarget(TargetKind.Entity, In(w, () => what.dm_id), 0, 0, 0, 16, 16), w.Now));
            w.Run(Second);
            return player == alice ? hover : bobs;
        }

        var wearing = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_examine.wearing_around_neck;
        ServerText Wears(atom what) => Told("around", () => I18n.T(wearing, "She", "is", what.examine_title(null), "her"));
        ServerText wornCard = Wears(card), wornShoes = Wears(shoes), wornBrown = Wears(brown), wornRenamed = Wears(renamed);
        Assert.Contains("a pair of <em>", wornShoes.Html);
        ServerText box = Told("ChemMaster", () => "<i>" + machine.desc + "</i> ChemMaster");
        ContextHintsMessage cardName = Hovered(alice, card), machineName = Hovered(alice, machine), renamedName = Hovered(alice, renamed), english = Hovered(bob, card);

        Assert.Equal("Zq Ann's ID Card (Assistant)", cardName.Name);
        Assert.Equal((cardName.Name, null), (english.Name, english.NameRecord)); // the English client is sent the name alone
        Assert.Equal("ChemMaster 3000", machineName.Name); // without \improper's mark
        Assert.Equal(("brown jumpsuit", null), (renamedName.Name, renamedName.NameRecord));

        Loc.Set(new LocaleData { Code = "ru" }, new FluentMessages(Russian(), "ru", Loc.EntryOf, Loc.WordOf));
        try
        {
            string Shown(ServerText line) => HtmlText.ToPlain(Loc.Html(line.Html, line.Runs));
            Assert.Contains("ID-карта «Zq Ann» (Ассистент)", Shown(wornCard));
            Assert.DoesNotContain("a pair of", Shown(wornShoes));
            Assert.Contains("коричневый комбинезон", Shown(wornBrown));
            Assert.Contains("brown jumpsuit", Shown(wornRenamed));
            Assert.DoesNotContain("Used to separate", Shown(box));
            Assert.Equal("ID-карта «Zq Ann» (Ассистент)", Loc.Name(cardName.Name, cardName.NameRecord));
            Assert.Equal("ID-карта «Zq Ann» (Ассистент)", Loc.T(Loc.Name(cardName.Name, cardName.NameRecord))); // looked up again as it is drawn
            Assert.Equal("ХимМастер 3000", Loc.Name(machineName.Name, machineName.NameRecord));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally { Loc.Set(null); }
    }

    /// <summary>
    /// Values that sat in Russian sentences as English words: the dead of a mood by their job, the blood on a worn thing, a newcomer's job, an area, a dock that the
    /// map named; and a person examined several times, whose icons keep one space after them.
    /// </summary>
    [Fact]
    public void Jobs_stains_areas_and_docks_inside_sentences_are_in_the_language()
    {
        var config = new ServerConfig { Seed = 19117, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19117, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        alice.Session.ShowsAnotherLanguage = () => true;
        var got = new List<ServerText>();
        alice.Client.ServerTextReceived += got.Add;
        ContextHintsMessage hover = null;
        alice.Client.ContextHintsReceived += h => hover = h;
        w.Run(Second);
        var a = (mob_living_carbon_human)In(w, () => (GLOB.directory["alice"] as client).mob);
        var b = (mob_living_carbon_human)In(w, () => (GLOB.directory["bob"] as client).mob);

        ServerText Told(string part, Action act)
        {
            got.Clear();
            In(w, () => { act(); return 0; });
            w.Run(Second);
            return Assert.Single(got, t => (t.Html ?? "").Contains(part));
        }
        DmList Blood() => Dm.list(Dm.kv("Test DNA", get_blood_type(typeof(datum_blood_type_human_o_minus))));

        ServerText mood = Told("I just saw", () =>
        {
            b.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job);
            var seen = (datum_mood_event)Dm.@new<datum_mood_event_conditional_see_death>("test");
            seen.owner = a;
            Anomaly.Core.Kernel.Waiting.NoSleep(seen.add_effects(b, 0f, 0f));
            to_chat(a, span_warning(Dm.str(seen.description)));
        });
        ServerText died = Told("has died at", () =>
            to_chat(a, span_deadsay(I18n.T(Anomaly.Core.Tg.Texts.modules_hallucination_fake_death.has_died_at, "Zq Bob", get_area_name(Dm.@new<area_station_hallway_primary_central>())))));
        ServerText bound = Told("Jumped to", () => to_chat(a, I18n.T(Anomaly.Core.Tg.Texts.modules_shuttle_shuttle_consoles_navigation_computer.jumped_to, text_of_pieces("", new string("mining shuttle")))));

        In(w, () =>
        {
            Anomaly.Core.Kernel.Waiting.NoSleep(b.w_uniform.add_blood_DNA(Blood()));
            return 0;
        });
        var boxes = Enumerable.Range(0, 3).Select(_ => Told("fieldset_legend", () => Anomaly.Core.Kernel.Waiting.Detach(a.run_examinate(b)))).ToList();
        Assert.All(boxes, box => Assert.Contains("a blood-stained <em>black jumpsuit</em>", box.Html));

        obj_effect_decal_cleanable_blood pool = In(w, () =>
        {
            var made = Dm.@new<obj_effect_decal_cleanable_blood>(a.loc);
            made.update_name();
            return made;
        });
        w.Run(2); // (until she sees it)
        Assert.True(alice.Session.Hover(new ClickTarget(TargetKind.Entity, In(w, () => pool.dm_id), 0, 0, 0, 16, 16), w.Now));
        w.Run(Second);
        Assert.Equal("pool of blood", hover.Name);

        // the line about bleeding leaves tags open (as tg's does), inside the box's own: the other lines are read all the same
        In(w, () =>
        {
            Anomaly.Core.Kernel.Waiting.NoSleep(b.forceMove(a.loc));
            var sword = Dm.@new<obj_item_claymore>(a.loc);
            Anomaly.Core.Kernel.Waiting.NoSleep(a.put_in_hands(sword));
            for (int i = 0; i < 3; i++)
            {
                a.next_move = 0;
                Anomaly.Core.Kernel.Waiting.Detach(sword.melee_attack_chain(a, b, Dm.list()));
            }
            return 0;
        });
        w.Run(Second);
        ServerText bleeding = Told("fieldset_legend", () => Anomaly.Core.Kernel.Waiting.Detach(a.run_examinate(b)));
        Assert.Contains("<b><span class='warning'>He is bleeding from his chest!<span class='warning'></b>", bleeding.Html);
        boxes.Add(bleeding);

        Loc.Set(new LocaleData { Code = "ru" }, new FluentMessages(Russian(), "ru", Loc.EntryOf, Loc.WordOf));
        try
        {
            Assert.Equal("Я видел, как ассистент умер. Как ужасно...", HtmlText.ToPlain(Loc.Html(mood.Html, mood.Runs)));
            Assert.DoesNotMatch("[A-Za-z]", HtmlText.ToPlain(Loc.Html(died.Html, died.Runs)).Replace("Zq Bob", ""));
            Assert.DoesNotContain("mining", Loc.Html(bound.Html, bound.Runs));
            foreach (ServerText box in boxes)
            {
                string shown = Loc.Html(box.Html, box.Runs);
                Assert.Contains("в пятнах крови", shown);
                Assert.DoesNotContain("blood-stained", shown);
                Assert.DoesNotContain("wearing", shown);
                Assert.Matches("<img[^>]*> <em>", shown);
                Assert.DoesNotMatch("<img[^>]*>  ", shown);
            }
            Assert.Contains("Он истекает кровью из груди!", Loc.Html(bleeding.Html, bleeding.Runs));
            Assert.EndsWith(" крови", Loc.Name(hover.Name, hover.NameRecord));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally { Loc.Set(null); }
    }

    /// <summary>
    /// The made names the client draws with no hover: a mob's tag, an item lying near, in a hand and in a storage. Alice's client joins in
    /// another language, Carol's changes to it while she plays, Bob's stays English.
    /// </summary>
    [Fact]
    public void Made_names_of_things_in_sight_and_carried_come_with_their_records()
    {
        var config = new ServerConfig { Seed = 19120, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19120, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player bob = w.Join("Bob");
        mob b = In(w, () => (GLOB.directory["bob"] as client).mob);
        obj_item_card_id Card(object at, string owner)
        {
            var card = Dm.@new<obj_item_card_id_advanced>(at);
            card.registered_name = owner;
            card.assignment = "Assistant";
            card.update_label();
            return card;
        }
        (obj_item_card_id lying, mob mule, obj_item typed) = In(w, () =>
        {
            mob mouse = Dm.@new<mob_living_basic_mouse>(b.loc);
            mouse.name = I18n.Kept(Anomaly.Core.Tg.Texts.modules_mob_living_basic_bots_mulebot_mulebot.mulebot_2, "Zq7");
            obj_item driver = Dm.@new<obj_item_screwdriver>(b.loc);
            driver.name = new string("Zq Ann's ID Card (Assistant)"); // what a player typed
            return (Card(b.loc, "Zq Ann"), mouse, driver);
        });

        var client = new GameClient(w.Network.CreateClient(), "127.0.0.1", w.Server.Port, "Alice") { Localized = true };
        Assert.Equal(FeedPhase.Playing, w.Connect(client));
        RealHeadlessWorld.Player alice = w.Adopt("Alice", client), carol = w.Join("Carol");
        bool other = false;
        carol.Session.ShowsAnotherLanguage = () => other;
        bob.Session.ShowsAnotherLanguage = () => false;
        ReplicaWorld seen = alice.Session.Replica;
        w.Run(Second);
        // Alice gets a card in a hand, a labelled tool in the other and a card in a backpack
        (obj_item held, obj_item labelled, obj_item stored) = In(w, () =>
        {
            var body = (mob_living_carbon_human)(GLOB.directory["alice"] as client).mob;
            foreach (object item in new object[] { body.back, body.get_item_for_held_index(1), body.get_item_for_held_index(2) })
                if (item != null) GlobalProcs.qdel(item);
            var backpack = Dm.@new<obj_item_storage_backpack>(body.loc);
            Assert.True(Dm.truthy(Anomaly.Core.Kernel.Waiting.NoSleep(body.equip_to_slot_if_possible(backpack, ITEM_SLOT_BACK))));
            obj_item inside = Card(backpack, "Zq Dan"), card = Card(body.loc, "Zq Eve"), tool = Dm.@new<obj_item_crowbar>(body.loc);
            var label = Dm.@new<obj_item_screwdriver>(body.loc); // a label's text that reads as a name of the game
            tool.name = I18n.Kept(Anomaly.Core.Tg.Texts.modules_paperwork_handlabeler.name_label, tool.name, I18n.Verbatim(label.name));
            Anomaly.Core.Kernel.Waiting.NoSleep(body.put_in_hand(card, 1));
            Anomaly.Core.Kernel.Waiting.NoSleep(body.put_in_hand(tool, 2));
            return (card, tool, inside);
        });
        // and an action whose name is made with the tool's
        In(w, () =>
        {
            mob body = (GLOB.directory["alice"] as client).mob;
            var toggle = Dm.@new<datum_action_item_action_toggle>(Dm.@new<obj_item_flashlight>(body.loc));
            return Dm.truthy(Anomaly.Core.Kernel.Waiting.NoSleep(toggle.Grant(body)));
        });
        w.Run(Second);
        StorageItem cell = seen.Storages.Storages.SelectMany(s => s.Items).Single(i => i.Entity == stored.dm_id);
        Assert.Equal("Zq Dan's ID Card (Assistant)", cell.Name); // the English travels as it did
        Assert.Equal(("Zq Eve's ID Card (Assistant)", "pocket crowbar (screwdriver)"), (seen.Hotbar.LeftHand, seen.Hotbar.RightHand));
        Assert.Null(seen.NameRecordOf(typed.dm_id));

        Loc.Set(new LocaleData { Code = "ru" }, new FluentMessages(Russian(), "ru", Loc.EntryOf, Loc.WordOf));
        try
        {
            string Tag(ReplicaWorld replica, atom thing)
            {
                Assert.True(replica.TryGet(thing.dm_id, out ReplicaEntity e));
                return Loc.T(Loc.NameOf(replica, e.Id, e.State.Name));
            }
            Assert.Equal("МУЛбот Zq7", Tag(seen, mule));
            Assert.Equal("ID-карта «Zq Ann» (Ассистент)", Tag(seen, lying));
            ActionButtonState action = seen.Actions.Buttons.Single(button => button.Name == "Toggle flashlight");
            Assert.NotNull(seen.NameRecordOf(action.Button));
            Assert.NotEqual(action.Name, Loc.NameOf(seen, action.Button, action.Name));
            Assert.Equal("ID-карта «Zq Dan» (Ассистент)", Loc.NameOf(seen, cell.Entity, cell.Name));
            Assert.Equal("ID-карта «Zq Eve» (Ассистент)", LiveHud.HintName(Loc.NameOf(seen, held.dm_id, seen.Hotbar.LeftHand), 1000, t => t.Length));
            Assert.Equal("Карманный лом (screwdriver)", LiveHud.HintName(Loc.NameOf(seen, labelled.dm_id, seen.Hotbar.RightHand), 1000, t => t.Length));
            Assert.Equal("Zq Ann's ID Card (Assistant)", Tag(seen, typed));

            // the language chosen in play: what is in sight already is told then
            ReplicaWorld carols = carol.Session.Replica;
            Assert.Null(carols.NameRecordOf(mule.dm_id));
            other = true;
            w.Run(Second);
            Assert.Equal("МУЛбот Zq7", Tag(carols, mule));

            // a new name replaces the record, one a player gives takes it away
            In(w, () =>
            {
                lying.registered_name = "Zq Fay";
                lying.update_label();
                mule.name = new string("Zq pet");
                return 0;
            });
            w.Run(Second);
            Assert.Equal("ID-карта «Zq Fay» (Ассистент)", Tag(seen, lying));
            Assert.Equal("Zq pet", Tag(seen, mule));
            Assert.Null(seen.NameRecordOf(mule.dm_id));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally { Loc.Set(null); }
        Assert.All(new atom[] { lying, mule, held, labelled, stored }, thing => Assert.Null(bob.Session.Replica.NameRecordOf(thing.dm_id)));
    }

    /// <summary>
    /// The labels of what a click would do, the announcements and a status display's line, shown in Russian with the language's own files; what a
    /// player wrote in an announcement stays as typed.
    /// </summary>
    [Fact]
    public void Hints_and_announcements_come_with_their_keys()
    {
        var config = new ServerConfig { Seed = 19118, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19118, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        alice.Session.ShowsAnotherLanguage = () => true;
        bob.Session.ShowsAnotherLanguage = () => false;
        var got = new List<ServerText>();
        alice.Client.ServerTextReceived += got.Add;
        ContextHintsMessage hover = null, bobs = null;
        alice.Client.ContextHintsReceived += h => hover = h;
        bob.Client.ContextHintsReceived += h => bobs = h;
        w.Run(Second);
        mob a = In(w, () => (GLOB.directory["alice"] as client).mob), b = In(w, () => (GLOB.directory["bob"] as client).mob);
        obj_machinery_space_heater heater = In(w, () =>
        {
            Anomaly.Core.Kernel.Waiting.NoSleep(a.forceMove(b.loc)); // in reach of the heater
            return Dm.@new<obj_machinery_space_heater>(b.loc);
        });
        w.Run(Second);

        ContextHintsMessage Hovered(RealHeadlessWorld.Player player)
        {
            hover = bobs = null;
            Assert.True(player.Session.Hover(new ClickTarget(TargetKind.Entity, In(w, () => heater.dm_id), 0, 0, 0, 16, 16), w.Now));
            w.Run(Second);
            return player == alice ? hover : bobs;
        }
        ContextHintsMessage hints = Hovered(alice), english = Hovered(bob);
        Assert.Contains(english.Hints, h => h.Label == "Toggle power");
        Assert.Null(english.LabelRecords);
        Assert.Equal(english.Hints, hints.Hints);
        Assert.NotNull(hints.RecordOf("Toggle power"));

        ServerText Told(string part, Action tell)
        {
            got.Clear();
            In(w, () => { tell(); return 0; });
            w.Run(Second);
            return Assert.Single(got, t => (t.Html ?? "").Contains(part));
        }
        ServerText level = Told("reliable information", () => SSsecurity_level.set_level(SEC_LEVEL_BLUE));
        ServerText start = Told("A summary", () => priority_announce(I18n.T(Anomaly.Core.Tg.Texts.datums_communications.a_summary_has_been_copied_and_printed,
            SSsecurity_level.current_security_level.elevating_to_announcement), I18n.T(Anomaly.Core.Tg.Texts.datums_communications.security_level_elevated)));
        ServerText captain = Told("major_announcement_text", () => priority_announce(I18n.Verbatim("Assistant"), type: ANNOUNCEMENT_TYPE_CAPTAIN));
        ServerText ai = Told("minor_announcement_text", () => minor_announce(I18n.Verbatim("Use & <Read>"), I18n.T(Anomaly.Core.Tg.Texts.datums_communications.announces, I18n.Verbatim("Captain"))));
        ServerText ate = Told("You bite", () => to_chat(a, span_notice(I18n.T(Anomaly.Core.Tg.Texts.datums_components_food_edible.you, "bite", Dm.@new<obj_item_holochip>(a.loc, 5)))));
        ServerText heating = Told("Heating power", () => to_chat(a, "<div>" + heater.heating_examine() + "</div>"));

        Loc.Set(new LocaleData { Code = "ru" }, new FluentMessages(Russian(), "ru", Loc.EntryOf, Loc.WordOf));
        try
        {
            string Shown(ServerText line) => HtmlText.ToPlain(Loc.Html(line.Html, line.Runs));
            Assert.Contains(KeyChips.Prompts(hints, KeyBindings.Defaults(), HintMode.All), line => line.Text == "Включить или выключить");
            Assert.Contains("Внимание! Код повышен до синего:", Shown(level));
            Assert.Contains("Станция получила достоверную информацию", Shown(level));
            Assert.Contains("Центральное командование: Сообщение", Shown(start));
            Assert.Contains("Уровень угрозы повышен.", Shown(start));
            Assert.Contains("Станция получила достоверную информацию", Shown(start));
            Assert.Contains("Сводка скопирована и распечатана", Shown(start));
            Assert.Contains("Оповещение от капитана", Shown(captain));
            Assert.Contains("Assistant", Shown(captain));
            Assert.Contains("Captain объявляет:", Shown(ai));
            Assert.Contains("Use & <Read>", Shown(ai));
            Assert.Contains("You bite the 5 credit holochip.", ate.Html);
            Assert.Equal("Вы кусаете голочип на 5 кредитов.", Shown(ate));
            Assert.Contains("Дисплей состояния показывает:", Shown(heating));
            Assert.Contains("Мощность нагрева:", Shown(heating));
            Assert.DoesNotContain("Target", Shown(heating));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally { Loc.Set(null); }
    }

    /// <summary>
    /// What is said, whispered, sent by radio and done as an emote: the frame around the words is the game's and is shown in the client's
    /// language, the words are the player's and stay as typed, also when the game has a text that reads the same.
    /// </summary>
    [Fact]
    public void Speech_and_emotes_come_with_the_keys_of_their_frame()
    {
        var config = new ServerConfig { Seed = 19117, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19117, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        alice.Session.ShowsAnotherLanguage = () => true;
        bob.Session.ShowsAnotherLanguage = () => false;
        var got = new List<ServerText>();
        var bobGot = new List<ServerText>();
        var over = new List<RunechatMessage>();
        var bobOver = new List<RunechatMessage>();
        alice.Client.ServerTextReceived += got.Add;
        bob.Client.ServerTextReceived += bobGot.Add;
        alice.Client.RunechatReceived += over.Add;
        bob.Client.RunechatReceived += bobOver.Add;
        w.Run(Second);
        mob_living_carbon_human b = null;
        mob a = null;
        In(w, () =>
        {
            a = (GLOB.directory["alice"] as client).mob;
            b = (GLOB.directory["bob"] as client).mob as mob_living_carbon_human;
            b.real_name = b.name = "Will"; // a word the language files may have
            b.gender = "male";
            Anomaly.Core.Kernel.Waiting.NoSleep(a.forceMove(b.loc));
            I18n.T(NoPower);
            I18n.T(TextKeyOf("misc/jobs/assistant"));
            return 0;
        });

        Loc.Set(new LocaleData { Code = "ru" }, new FluentMessages(Russian(), "ru", Loc.EntryOf, Loc.WordOf));
        try
        {
            // the line Alice hears: in English as Bob does, and as her client shows it
            (string English, string Russian, string Head) Heard(Func<Anomaly.Core.Kernel.DmTask<object>> what)
            {
                got.Clear(); bobGot.Clear(); over.Clear(); bobOver.Clear();
                In(w, () => { Anomaly.Core.Kernel.Waiting.Detach(what()); return 0; });
                w.Run(Second);
                ServerText line = Assert.Single(got), plain = Assert.Single(bobGot);
                Assert.Equal(plain.Html, line.Html);
                Assert.Null(plain.Runs);
                Assert.All(bobOver, m => Assert.Null(m.Record));
                RunechatMessage head = over.FirstOrDefault();
                return (HtmlText.ToPlain(line.Html), HtmlText.ToPlain(Loc.Html(line.Html, line.Runs)),
                    head.Maptext == null ? null : HtmlText.ToPlain(head.Record == null ? head.Maptext : Loc.Name(head.Maptext, head.Record)));
            }
            async Anomaly.Core.Kernel.DmTask<object> Radio(atom_movable speaker, string words)
            {
                var radio = Dm.@new<obj_item_radio>(b.loc);
                var voice = Dm.@new<atom_movable_virtualspeaker>(null, speaker, radio);
                object line = await a.compose_message(voice, typeof(datum_language_common), words, FREQ_COMMON, RADIO_CHANNEL_COMMON, null, Dm.list("robot"), Dm.list());
                to_chat(Dm.list(a, b), line);
                return null;
            }

            Assert.Equal(("Will says, \"Assistant\"", "Will говорит: \"Assistant\"", "Assistant"), Heard(() => b.say("Assistant")));
            Assert.Equal(("Will exclaims, \"No power!\"", "Will восклицает: \"No power!\"", "No power!"), Heard(() => b.say("no power!")));
            Assert.Equal(("Will whispers, \"No\"", "Will шепчет: \"No\"", "No"), Heard(() => b.whisper("no")));
            Assert.Equal(("Will asks, \"Alice?\"", "Will спрашивает: \"Alice?\"", "Alice?"), Heard(() => { a.name = "Alice"; return b.say("@Alice?"); }));
            Assert.Contains("mention", Loc.Html(got[0].Html, got[0].Runs));
            Assert.Equal(("Will says, \"Hello\"", "Will says: \"Hello\"", "Hello"), Heard(() => b.say("says*hello"))); // a verb the player typed
            Assert.Equal(("[Common] Will says, \"Assistant\"", "[Общий] Will говорит: \"Assistant\"", null), Heard(() => Radio(b, "Assistant")));
            // a click on the name answers on the line's channel, whatever language its tag is in
            var input = new ChatInputModel(_ => { });
            input.SetRadioPrefixes(new[] { ":m " });
            input.Mention(new MentionTarget(ChatLog.TypeRadio, "Медицинский", "Will"), 0, 0);
            Assert.Equal(":m ", input.Prefix);
            Assert.Equal(("[Common] The Automated Announcement System coldly states, \"Ann has signed up as Assistant\"",
                "[Общий] Автоматическая система оповещения докладывает: \"Ann регистрируется на должность: Ассистент\"", null), Heard(() =>
                {
                    var system = Dm.@new<obj_machinery_announcement_system>(b.loc);
                    return Radio(system, I18n.T(Anomaly.Core.Tg.Texts.game_machinery_announcement_system.has_signed_up_as, "Ann", "Assistant"));
                }));

            Assert.Equal(("Will laughs.", "Will смеется.", "смеется."), Heard(() => b.emote("laugh")));
            Assert.Equal(("Will stretches his arms.", "Will протягивает свои руки.", "протягивает свои руки."), Heard(() => b.emote("stretch")));
            Assert.Equal(("Will laughs.", "Will laughs.", "laughs."), Heard(() => b.emote("me", EMOTE_VISIBLE, "laughs.", 1))); // typed by the player
            Assert.Empty(Loc.Messages.Problems);
        }
        finally { Loc.Set(null); }
    }

    [Fact]
    public void Why_a_connection_was_closed_or_refused_comes_with_its_key()
    {
        string folder = Path.Combine(Path.GetTempPath(), "anomaly-refusals-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var config = new ServerConfig { Seed = 19120, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, DatabasePath = Path.Combine(folder, "bans.db") };
            using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19120, TimeoutSteps = 4000 }, config, strict: false);
            GameClient Client(string name, bool localized, SessionToken token = default) => new(w.Network.CreateClient(), "127.0.0.1", w.Server.Port, name, token) { Localized = localized };
            var players = new Dictionary<string, RealHeadlessWorld.Player>();
            GameClient Joined(string name, bool localized)
            {
                GameClient client = Client(name, localized);
                Assert.Equal(FeedPhase.Playing, w.Connect(client));
                players[name] = w.Adopt(name, client);
                players[name].Session.ShowsAnotherLanguage = () => localized;
                return client;
            }
            void Close(string name, string line)
            {
                w.Host.EnqueueConsoleLine(line);
                w.Run(3);
                players[name].Gone = true;
            }

            GameClient alice = Joined("Alice", true), bob = Joined("Bob", false);
            InLanguage([(Said.kicked_by_reason, "Выгнан: { $a1 }. { WORD($a2) }"), (Said.the_server_console, "консоль"),
                (Said.you_have_been_banned_by_from_the_server, "Забанен: { $a1 }."), (Said.this_is_a_permanent_ban, "Навсегда."),
                (Said.you_or_another_user_of_this_computer, "Бан { $a1 } за { $a2 }, кто: { $a4 }. { $a7 }"),
                (Said.the_ban_is_for_and_expires_on, "Срок: { $a1 }."), (Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar, "ломик"),
                (Said.the_server_is_shutting_down, "Сервер встал."), (Anomaly.Client.Texts.client_Shared_GameClient.the_server_is_shutting_down, "сервер встал")], () =>
            {
                Close("Alice", "kick Alice chest");
                Close("Bob", "kick Bob chest");
                Assert.EndsWith("(Выгнан: консоль. chest)", alice.CloseReason); // the reason is what somebody typed, also where a text asks for a word
                Assert.EndsWith("(Kicked by the server console: chest)", bob.CloseReason); // a client that did not ask gets the English alone

                GameClient carol = Joined("Carol", true);
                Close("Carol", "ban Carol perm no power!");
                Assert.EndsWith("(Забанен: консоль.)", carol.CloseReason);
                GameClient again = Client("Carol", true, carol.Token);
                Assert.Equal(FeedPhase.Closed, w.Connect(again));
                Assert.EndsWith("(Бан Carol за no power!, кто: консоль. Навсегда.)", again.CloseReason);

                GameClient dave = Joined("Dave", true);
                Close("Dave", "ban Dave 2h " + new string('x', 700)); // the text and its record do not fit in one packet together
                again = Client("Dave", true, dave.Token);
                Assert.Equal(FeedPhase.Closed, w.Connect(again));
                Assert.Contains("The ban is for 2 hours", again.CloseReason);

                GameClient fay = Joined("Fay", true);
                Close("Fay", "kick Fay pocket crowbar");
                Assert.EndsWith("(Выгнан: консоль. pocket crowbar)", fay.CloseReason); // typed, though it is a name of the game too

                GameClient eve = Joined("Eve", true);
                players["Eve"].Gone = true;
                w.Host.EnqueueConsoleLine("quit");
                for (int i = 0; i < 3 && eve.Phase != FeedPhase.Closed; i++)
                    w.Run(1, _ => eve.Poll(w.Now)); // the tick that applies it is the run's last
                Assert.EndsWith(": сервер встал", eve.CloseReason); // the server's words say the same as the reason: once
            });
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static TextKey TextKeyOf(string id) => TextKey.All([typeof(Anomaly.Core.Tg.Texts.misc_jobs)])[TextKey.HashOf(id)];

    // the Russian files of the checkout
    private static string Russian()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AnomalyStation.sln"))) return Path.Combine(dir.FullName, "locale", "ru");
        throw new InvalidOperationException("AnomalyStation.sln not found above the tests");
    }
}
