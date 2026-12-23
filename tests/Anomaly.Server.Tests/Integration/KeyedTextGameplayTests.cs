using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.GlobalProcs;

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
}
