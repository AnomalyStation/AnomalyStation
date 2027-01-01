using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Server.Tests.Integration.SecurityShiftGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The security records console through its window, as a player uses it: every text is typed into the window's fields and every step is a
/// button it shows, on MetaStation's real server.
/// </summary>
public class SecurityRecordsTypingTests
{
    private const int Second = 20;

    // The player's records window. It is drawn again only when its state or the server's data changed, as in the client.
    private sealed class Desk(RealHeadlessWorld w, RealHeadlessWorld.Player player, atom console)
    {
        private readonly TguiWindows _windows = HeadsGameplayTests.WindowsOf(player);

        private TguiWindow Window => HeadsGameplayTests.Window(_windows, player.Session.Replica, "SecurityRecords");

        public void Open() => SecurityShiftGameplayTests.Open(w, player, _windows, console, "SecurityRecords");

        private UiNode Node(string key)
        {
            UiNode node = Window.Content.Walk().FirstOrDefault(n => n.Key == key);
            Assert.True(node != null, $"the window shows no {key}");
            return node;
        }

        public void Click(string key)
        {
            UiNode button = Node(key);
            Assert.False(button.Disabled, $"{key} is off: {button.Tooltip}");
            button.OnClick();
            w.Run(Second / 2);
        }

        public void ChooseRecord(string crewman) => Click(Window.Content.Walk().First(n => n.Kind == UiKind.Tab && n.Text == crewman && n.Key.StartsWith("record:", StringComparison.Ordinal)).Key);

        // A letter at a time, as the kit's fields take it (TguiRender.Input): the text is kept without a redraw, then the node hears of it.
        public void Type(string key, string text)
        {
            for (int i = 1; i <= text.Length; i++)
            {
                UiNode field = Node(key);
                Window.Local.SetQuiet("input:" + key, text[..i]);
                field.OnInput?.Invoke(text[..i]);
            }
        }
    }

    [MetaServerFact]
    public void A_warden_types_a_crimes_details_late_and_prints_a_poster_and_a_rapsheet_with_texts_of_their_own()
    {
        var (w, alice, _, warden, crewman, _) = Shift(19377, JOB_WARDEN);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            string name = In(w, () => Dm.str(crewman.real_name));
            datum_record_crew target = In(w, () => Dm.each<datum_record_crew>(GLOB.manifest.general).First(r => Dm.eq(r.name, name)));
            obj_machinery_computer_records_security console = In(w, () => Dm.each<obj_machinery_computer_records_security>(Dm.world)
                .First(c => get_area(c) is area_station_security && Beside(c) != null));
            Do(w, () =>
            {
                Put(crewman, console);
                Put(warden, crewman.loc);
            });
            w.Run(Second / 2);
            var desk = new Desk(w, alice, console);

            // the console takes two seconds for a sheet, and refuses another one until it is out
            void Print()
            {
                desk.Click("doPrint");
                Assert.True(In(w, () => Dm.truthy(console.printing)), "the console prints");
                for (int i = 0; i < 10 && In(w, () => Dm.truthy(console.printing)); i++)
                    w.Run(Second);
                Assert.False(In(w, () => Dm.truthy(console.printing)), "the sheet came out");
            }

            static string Text(obj_item_paper paper) => string.Concat(Dm.each<datum_paper_input>(paper.raw_text_inputs).Select(i => Dm.str(i.raw_text)));

            desk.Open();
            desk.Click("login");
            desk.ChooseRecord(name);

            // Create asks first; what is written before the second click belongs to the crime
            desk.Click("add");
            desk.Type("crimeName", "Grand theft");
            desk.Click("createCrime");
            Assert.Empty(In(w, () => Dm.each<datum_crime>(target.crimes).ToArray()));
            desk.Type("crimeDetails", "Took the spare");
            desk.Click("createCrime");
            datum_crime crime = In(w, () => Dm.each<datum_crime>(target.crimes).Single());
            Assert.Equal(("Grand theft", "Took the spare"), In(w, () => (Dm.str(crime.name), Dm.str(crime.details))));

            // a poster, printed right after typing
            desk.Click("print");
            desk.Type("printHeader", "ESCAPED");
            desk.Type("printAlias", "Carrie");
            desk.Type("printDescription", "Last seen in the bar.");
            Print();
            obj_item_poster_wanted_missing poster = In(w, () => Dm.each<obj_item_poster_wanted_missing>(Dm.world).Single(p => Dm.str(p.name) == "missing poster (Carrie)"));
            Assert.Equal(("ESCAPED", "Last seen in the bar."), In(w, () =>
            {
                var hung = (obj_structure_sign_poster_wanted)poster.poster_structure;
                return (Dm.str(hung.posterHeaderText), Dm.str(hung.desc));
            }));

            // a rapsheet
            desk.Click("print");
            desk.Click("rapsheet");
            desk.Type("printHeader", "REPEAT");
            desk.Type("printAlias", "Caz");
            desk.Type("printDescription", "Do not lend a card.");
            Print();
            obj_item_paper[] printed = In(w, () => Dm.each<obj_item_paper>(Dm.world).Where(p => Text(p).Contains("Security Data", StringComparison.Ordinal)).ToArray());
            Assert.True(printed.Length == 1, $"{printed.Length} rapsheets came out");
            Assert.True(In(w, () => printed[0].loc is turf && get_dist(printed[0], console) <= 1), "the rapsheet lies by the console"); // not on its own tile: things leave a machine's tile
            string sheet = In(w, () => Text(printed[0]));
            Assert.Contains(": REPEAT</b>", sheet);
            Assert.Contains("Alias: Caz<br>", sheet);
            Assert.Contains("- Do not lend a card.<br>", sheet);
            Assert.Contains("<td>Took the spare</td>", sheet);
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
}
