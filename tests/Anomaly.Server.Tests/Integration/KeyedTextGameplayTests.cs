using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.GlobalProcs;
using Atom = Anomaly.Core.Tg.Texts.game_atom_atom_examine;
using Items = Anomaly.Core.Tg.Texts.game_objects_items;
using Job = Anomaly.Core.Tg.Texts.modules_jobs_job_types__job;
using Lists = Anomaly.Core.Tg.Texts.__HELPERS__lists;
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
        obj_machinery_chem_master machine = Make(at => Dm.@new<obj_machinery_chem_master>(at));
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

    // the Russian files of the checkout
    private static string Russian()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AnomalyStation.sln"))) return Path.Combine(dir.FullName, "locale", "ru");
        throw new InvalidOperationException("AnomalyStation.sln not found above the tests");
    }
}
