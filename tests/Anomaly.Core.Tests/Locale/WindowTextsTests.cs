using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Locale;

/// <summary>
/// The texts that windows and papers show: the JSON of a window keeps the records of the made texts in it, and a text put together over
/// several statements (a report, a form, a sale's lines) reads as tg's and has its pieces as values.
/// </summary>
public class WindowTextsTests
{
    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(24, 9, seed: seed);
        r.In(() =>
        {
            TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root);
            I18n.SetRecording(World.Current, true);
        });
        return r;
    }

    // the text a record makes: what a client without the language would show
    private static string English(I18n.Record record) => Dm.text(record.Key.Template, record.Args.Select(arg => (object)(arg.Nested == null ? arg.Text : English(arg.Nested))).ToArray());

    // every record inside a record, itself first
    private static IEnumerable<I18n.Record> All(I18n.Record record) => record.Args.Where(arg => arg.Nested != null).SelectMany(arg => All(arg.Nested)).Prepend(record);

    [Fact]
    public void AWindowsJson_KeepsTheRecordsOfTheMadeTextsInIt()
    {
        AudioRoom r = Room(9921);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            string made = text_of_pieces(" and ", "one", "two"), key = text_of_pieces("", "a key"), typed = I18n.Verbatim("one and two!");
            bob.name = text_of_pieces("", "a made name");
            DmList data = Dm.list(Dm.kv("a", Dm.list(made, "typed by hand", typed)), Dm.kv(key, 3), Dm.kv("who", bob));
            string json = Dm.json_encode_shown(data);
            Assert.Equal(Dm.json_encode(data), json);
            Assert.Equal(["a key", "a made name", "one and two"], I18n.MadeIn(World.Current, json).Keys.Order());
            Assert.Null(I18n.MadeIn(World.Current, Dm.json_encode(data))); // another string, though it reads the same
            I18n.SetRecording(World.Current, false);
            Assert.Null(I18n.MadeIn(World.Current, Dm.json_encode_shown(data)));
        });
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(8), InlineData(16), InlineData(17), InlineData(300)]
    public void ATextOfPieces_IsThePiecesJoined(int count)
    {
        AudioRoom r = Room(9922);
        r.In(() =>
        {
            string[] pieces = [.. Enumerable.Range(1, count).Select(i => "piece " + i)];
            string text = text_of_pieces("<hr>", Dm.list([.. pieces]));
            Assert.Equal(string.Join("<hr>", pieces), text);
            if (count == 0) return;
            Assert.Equal(text, English(I18n.OfString(text)));
            Assert.All(All(I18n.OfString(text)), record => Assert.InRange(record.Args.Length, 1, 16));
        });
    }

    [Fact]
    public void AnExportsLine_ReadsAsTgs()
    {
        AudioRoom r = Room(9923);
        r.In(() =>
        {
            string Line(string unit, string message, float value, float amount)
            {
                var export = Dm.@new<datum_export>();
                (export.unit_name, export.message) = (unit, message);
                var report = Dm.@new<datum_export_report>();
                report.total_value[export] = value;
                report.total_amount[export] = amount;
                string line = Dm.str(export.total_printout(report));
                if (line.Length > 0) Assert.Equal(line, English(I18n.OfString(line)));
                return line;
            }
            Assert.Equal($"+200 {MONEY_NAME}: Received 2 crates.", Line("crate", "", 200, 2));
            Assert.Equal($"+200 {MONEY_NAME}: Received 1 crate of food.", Line("crate", "of food", 200, 1));
            Assert.Equal($"-5 {MONEY_NAME}: Received 3 of food.", Line("", "of food", -5, 3));
            Assert.Equal("", Line("crate", "", 0, 2));
        });
    }

    [Fact]
    public void AStationGoalAFormAndACardsRules_AreTextsOfTheGame()
    {
        AudioRoom r = Room(9924);
        r.In(() =>
        {
            string goal = Dm.str(Dm.@new<datum_station_goal_dna_vault>().get_report());
            Assert.Equal(9, goal.Split('\n').Length);
            Assert.Equal(goal, English(I18n.OfString(goal)));
            Assert.Equal(7, All(I18n.OfString(goal)).Count(record => record.Key.Id.Contains("dna_vault")));

            SStrading_card_game.reloadAllCardFiles();
            var cards = SStrading_card_game.cached_cards["coreset2020"] as DmList;
            var stickman = (cards["ALL"] as DmList)["stickman"] as datum_card;
            Assert.StartsWith("<span data-component=\"Tooltip\"", stickman.rules);
            I18n.Record rules = I18n.OfString(stickman.rules);
            Assert.Equal("[]: You can pay 1 plasma to summon an Angry Stickman from the discard pile.", rules.Key.Template);
            Assert.Equal(stickman.rules, English(rules));
        });
    }

    private static int Depth(I18n.Record record) => 1 + record.Args.Select(arg => arg.Nested == null ? 0 : Depth(arg.Nested)).DefaultIfEmpty(0).Max();

    [Fact]
    public void TheReportAtTheRoundsStart_IsOneTextWithItsGoalsInIt()
    {
        AudioRoom r = Room(9926);
        r.In(() =>
        {
            ((datum_config_entry)config.entries_by_type[typeof(datum_config_entry_flag_no_dynamic_report)]).config_entry_value = TRUE;
            ((datum_config_entry)config.entries_by_type[typeof(datum_config_entry_number_station_goal_budget)]).config_entry_value = 3;
            string report = Dm.str(Waiting.NoSleep(GLOB.communications_controller.send_roundstart_report(FALSE)));
            Assert.StartsWith("<center><img src='icons/ui/logos/nanotrasen-logo.png' width='50%'></center><hr><center><h2>" + command_name() + ", TCD ", report);
            Assert.Contains("<hr><h4>Special Orders for " + station_name() + ":</h4>", report);
            Assert.Contains("Nanotrasen Naval Command", report);
            I18n.Record record = I18n.OfString(report);
            Assert.Equal(report, English(record));
            Assert.Contains(All(record), text => text.Key.Id.Contains("dna_vault"));
            Assert.InRange(Depth(record), 2, 6); // on the paper it is a piece of one text more; the wire takes 8
        });
    }

    [Theory]
    [InlineData(0.5f, 0.5f, 60, "apple orange Wine", "A rich wine brewed from apple and orange.", "sweet apple and sour")]
    [InlineData(0.8f, 0.2f, 10, "apple Wine", "A sweet wine brewed from apple and orange.", "sweet apple, with a hint of sour")]
    [InlineData(0.3f, 0.3f, 10, "Mixed apple Wine", "A sweet wine brewed from apple and orange.", "sweet apple and sour")]
    public void AFruitWine_ReadsAsTgs(float apple, float orange, float power, string name, string description, string taste)
    {
        AudioRoom r = Room(9927);
        r.In(() =>
        {
            var wine = Dm.@new<datum_reagent_consumable_ethanol_fruit_wine>();
            wine.names = Dm.list(Dm.kv("apple", apple), Dm.kv("orange", orange));
            wine.tastes = Dm.list(Dm.kv("sweet apple", apple), Dm.kv("sour", orange));
            wine.boozepwr = power;
            wine.generate_data_info();
            Assert.Equal((name, description, taste), (wine.name, Dm.str(wine.description), wine.taste_description));
            Assert.Equal(name, English(I18n.OfString(wine.name)));
            Assert.Equal(description, English(I18n.OfString(Dm.str(wine.description))));
        });
    }

    /// <summary>What a phobia says when it is gone is made when it begins, and thousands of texts later it still has its key.</summary>
    [Fact]
    public void APhobiasLastLine_KeepsItsKeyUntilItIsShown()
    {
        AudioRoom r = Room(9925);
        r.In(() =>
        {
            var phobia = Dm.@new<datum_brain_trauma_mild_phobia>("spiders");
            for (int i = 0; i < 9000; i++) I18n.T(Anomaly.Core.Tg.Texts.datums_brain_damage_phobia.of, "thing " + i);
            var known = new List<string>();
            string shown = Dm.str(phobia.lose_text);
            Assert.Equal("<span class='notice'>You no longer feel afraid of spiders.</span>", shown);
            Assert.Equal(shown, English(I18n.OfString(shown)));
        });
    }
}
