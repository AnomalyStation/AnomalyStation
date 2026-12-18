using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Server.Tests.Integration.MedicalShiftGameplayTests;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The science department's shift on MetaStation through the real server with the lobby and the open jobs, as
/// <see cref="MedicalShiftGameplayTests"/> plays the medical one (its helpers are shared): each test late-joins a player as the job
/// and plays the job's tg work loop with the station's machines, with Bob, an assistant, as the subject.
/// </summary>
public class ScienceShiftGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    [MetaServerFact]
    public void A_geneticist_puts_a_crewman_in_the_dna_scanner_solves_one_of_his_genes_and_prints_its_activator()
    {
        var (w, alice, _, geneticist, bob, texts) = Shift(19395, JOB_GENETICIST);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            ReplicaWorld replica = alice.Session.Replica;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            var console = In(w, () => Dm.each<obj_machinery_computer_dna_console>().Where(c => get_area(c) is area_station_science_genetics && c.connected_scanner != null).OrderBy(c => c.dm_id).First());
            obj_machinery_dna_scannernew scanner = In(w, () => console.connected_scanner);

            // Bob at the scanner; the geneticist opens it and drags him in
            Do(w, () =>
            {
                Put(bob, Beside(scanner));
                Put(geneticist, Between(scanner, bob));
            });
            w.Run(Second / 2);
            if (!In(w, () => Dm.truthy(scanner.state_open)))
            {
                Assert.True(alice.Session.Click(On(scanner), ClickButton.Left, ClickModifiers.None));
                w.Run(Second / 2);
            }
            Assert.True(In(w, () => Dm.truthy(scanner.state_open)), "the scanner opens");
            Assert.True(alice.Session.Drop(new DragRelease(On(bob), On(scanner), ClickButton.Left, ClickModifiers.None, 4)));
            w.Run(Second);
            Assert.Same(scanner, In(w, () => bob.loc));

            // the console's sequencer
            Do(w, () => Put(geneticist, Beside(console)));
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(console), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            UiNode Content() => HeadsGameplayTests.Window(windows, replica, "DnaConsole").Content;
            Assert.NotNull(HeadsGameplayTests.Window(windows, replica, "DnaConsole"));
            Content().Walk().First(n => n.Key == "mode:sequencer").OnClick();
            w.Run(Second / 2);

            // a gene of his the geneticist can read: every hidden letter (X) faces a known one, the pairs being A-T and G-C
            static char Complement(char c) => c switch { 'A' => 'T', 'T' => 'A', 'G' => 'C', _ => 'G' };
            List<string> aliases = Content().Walk().Where(n => n.Key != null && n.Key.StartsWith("genome:", StringComparison.Ordinal)).Select(n => n.Key["genome:".Length..]).ToList();
            (string alias, Type path, string seq) = In(w, () => aliases
                .Select(a => (a, (Type)GET_MUTATION_TYPE_FROM_ALIAS(a)))
                .Where(x => x.Item2 != null && x.Item2 != typeof(datum_mutation_race))
                .Select(x => (x.a, x.Item2, Dm.str(bob.dna.mutation_index[x.Item2])))
                .Where(x => x.Item3.Contains('X') && Enumerable.Range(0, x.Item3.Length / 2).All(p => x.Item3[2 * p] != 'X' || x.Item3[2 * p + 1] != 'X'))
                .OrderBy(x => x.Item3.Count(ch => ch == 'X')).First());
            output.WriteLine($"{alias} ({path.Name}): {seq}");
            Content().Walk().First(n => n.Key == "genome:" + alias).OnClick();
            w.Run(Second / 2);

            // each X cycled (X, A, T, C, G) until it is its partner's complement
            Dictionary<int, char> want = Enumerable.Range(0, seq.Length).Where(i => seq[i] == 'X').ToDictionary(i => i, i => Complement(seq[i ^ 1]));
            int pulses = 0;
            for (; pulses < 6 * want.Count; pulses++)
            {
                List<UiNode> genes = Content().Walk().Where(n => n.Key != null && n.Key.StartsWith("gene:", StringComparison.Ordinal) && n.Kind == UiKind.Button).ToList();
                UiNode wrong = genes.FirstOrDefault(n => want.TryGetValue(int.Parse(n.Key["gene:".Length..]), out char c) && n.Text != c.ToString());
                if (wrong == null)
                    break;
                wrong.OnClickWith(new UiClick(false, false, false, false));
                w.Run(3);
            }
            w.Run(Second);
            output.WriteLine($"{pulses} pulses: {In(w, () => Dm.str(bob.dna.mutation_index[path]))}");
            Assert.NotNull(In(w, () => bob.dna.get_mutation(path)));
            Assert.Contains(texts, t => t.Contains("Successfully discovered", StringComparison.Ordinal));

            // the activator printed once the injector is ready
            for (int i = 0; i < 120 && In(w, () => Dm.num(world.time) < Dm.num(console.injector_ready)); i++)
                w.Run(Second);
            UiNode print = Content().Walk().First(n => n.Key == "activator" && n.Kind == UiKind.Button);
            Assert.False(print.Disabled, "Print Activator is open");
            print.OnClick();
            w.Run(Second);
            var activator = In(w, () => Dm.each<obj_item_dnainjector_activator>().FirstOrDefault(a => get_dist(a, console) <= 1));
            Assert.NotNull(activator);
            output.WriteLine(In(w, () => Dm.str(activator.name)));
            Assert.EndsWith(" activator", In(w, () => Dm.str(activator.name)));
            Assert.True(replica.TryGet(activator.dm_id, out _), "the client sees the printed activator");
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_research_director_waits_for_the_servers_points_and_researches_a_node_at_his_rnd_console()
    {
        var (w, alice, _, rd, _, texts) = Shift(19396, JOB_RESEARCH_DIRECTOR);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            ReplicaWorld replica = alice.Session.Replica;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            var console = In(w, () => Dm.each<obj_machinery_computer_rdconsole>().Where(c => c.stored_research is datum_techweb_science && get_area(c) is area_station_command_heads_quarters_rd).OrderBy(c => c.dm_id).First());
            datum_techweb web = In(w, () => console.stored_research);

            // the clipboard of his outfit stays in one hand: the console is clicked with the other
            Do(w, () => Put(rd, Beside(console)));
            w.Run(Second / 2);
            if (In(w, () => rd.get_active_held_item()) != null)
            {
                alice.Session.Keybinding(KeybindingCode.SwapHands);
                w.Run(3);
            }
            Assert.True(alice.Session.Click(On(console), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            UiNode Content() => HeadsGameplayTests.Window(windows, replica, "Techweb").Content;
            Assert.NotNull(HeadsGameplayTests.Window(windows, replica, "Techweb"));

            // tg's single server makes a point a second (TECHWEB_SINGLE_SERVER_INCOME); a tier one node costs 40
            UiNode Research() => Content().Walk().FirstOrDefault(n => n.Key == "research" && n.Kind == UiKind.Button && !n.Disabled);
            for (int i = 0; i < 60 && Research() == null; i++)
                w.Run(2 * Second);
            UiNode node = Content().Walk().First(n => n.Key != null && n.Key.StartsWith("node:", StringComparison.Ordinal) && n.Buttons?.Walk().Contains(Research()) == true);
            string path = node.Key["node:".Length..];
            float before = In(w, () => Dm.num(web.research_points[TECHWEB_POINT_TYPE_GENERIC]));
            output.WriteLine($"{node.Title} ({path}) at {before} points");
            Research().OnClick();
            w.Run(Second);

            Assert.True(In(w, () => Dm.each(web.researched_nodes).Any(p => p is Type t && Dm.str(t) == path)), $"{path} is researched");
            float after = In(w, () => Dm.num(web.research_points[TECHWEB_POINT_TYPE_GENERIC]));
            output.WriteLine($"points {before} -> {after}");
            Assert.True(after < before, "the node's price is paid");
            Assert.Contains(texts, t => t.Contains("Successfully researched", StringComparison.Ordinal));
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_scientist_feeds_an_anomaly_core_to_the_destructive_analyzer_for_research_points()
    {
        var (w, alice, _, scientist, _, _) = Shift(19397, JOB_SCIENTIST);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            ReplicaWorld replica = alice.Session.Replica;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            var analyzer = In(w, () => Dm.each<obj_machinery_rnd_destructive_analyzer>().Where(a => a.stored_research is datum_techweb_science).OrderBy(a => a.dm_id).First());
            datum_techweb web = In(w, () => analyzer.stored_research);

            // a core brought back from a neutralized anomaly: tg's one item worth points (techweb_point_items)
            obj_item_assembly_signaler_anomaly core = null;
            Do(w, () =>
            {
                Put(scientist, Beside(analyzer));
                core = Dm.@new<obj_item_assembly_signaler_anomaly>(scientist.loc);
                Waiting.NoSleep(scientist.put_in_hands(core));
            });
            w.Run(Second / 2);
            Assert.Same(core, In(w, () => scientist.get_active_held_item()));
            Assert.True(alice.Session.Click(On(analyzer), ClickButton.Left, ClickModifiers.None));
            w.Run(2 * Second);
            Assert.Same(core, In(w, () => analyzer.loaded_item));
            Assert.Equal("d_analyzer_l", In(w, () => Dm.str(analyzer.icon_state)));

            // the analyzer's window: deconstruct for points, confirmed
            Assert.True(alice.Session.Click(On(analyzer), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            UiNode Content() => HeadsGameplayTests.Window(windows, replica, "DestructiveAnalyzer").Content;
            Assert.NotNull(HeadsGameplayTests.Window(windows, replica, "DestructiveAnalyzer"));
            float before = In(w, () => Dm.num(web.research_points[TECHWEB_POINT_TYPE_GENERIC]));
            for (int i = 0; i < 2 && In(w, () => analyzer.loaded_item) != null; i++)
            {
                Content().Walk().First(n => n.Kind == UiKind.Button && n.Key == "deconstruct").OnClick();
                w.Run(Second / 2);
            }
            w.Run(Second);
            float after = In(w, () => Dm.num(web.research_points[TECHWEB_POINT_TYPE_GENERIC]));
            output.WriteLine($"points {before} -> {after}");
            Assert.True(In(w, () => QDELETED(core)), "the core is destroyed");
            Assert.True(after >= before + TECHWEB_TIER_5_POINTS, "the core's 200 points");
            Assert.True(In(w, () => Dm.truthy(web.deconstructed_items[typeof(obj_item_assembly_signaler_anomaly)])));
            Assert.Equal("d_analyzer", In(w, () => Dm.str(analyzer.icon_state)));
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_roboticist_loads_iron_into_the_exosuit_fabricator_prints_an_endoskeleton_and_an_arm_and_fits_the_arm()
    {
        var (w, alice, _, roboticist, _, texts) = Shift(19398, JOB_ROBOTICIST);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            ReplicaWorld replica = alice.Session.Replica;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            var fab = In(w, () => Dm.each<obj_machinery_mecha_part_fabricator>().Where(f => get_area(f) is area_station_science_robotics_lab).OrderBy(f => f.dm_id).First());
            float Stored() => In(w, () => Dm.num(Waiting.NoSleep(fab.rmat.mat_container.total_amount())));

            // iron from the lab's tables into the fabricator, when the silo and the fab have too little for both parts
            Do(w, () => Put(roboticist, Beside(fab)));
            w.Run(Second / 2);
            output.WriteLine($"stored {Stored()}, silo {In(w, () => fab.rmat.silo != null)}");
            if (Stored() < SHEET_MATERIAL_AMOUNT * 12.5f)
            {
                var iron = In(w, () => Dm.each<obj_item_stack_sheet_iron>().Where(s => get_area(s) is area_station_science_robotics_lab && s.loc is turf).OrderByDescending(s => Dm.num(s.amount)).First());
                Do(w, () => Put(roboticist, Beside(iron)));
                w.Run(Second / 2);
                Assert.True(alice.Session.Click(On(iron), ClickButton.Left, ClickModifiers.None));
                w.Run(Second / 2);
                Assert.Same(iron, In(w, () => roboticist.get_active_held_item()));
                Do(w, () => Put(roboticist, Beside(fab)));
                w.Run(Second / 2);
                Assert.True(alice.Session.Click(On(fab), ClickButton.Left, ClickModifiers.None));
                w.Run(2 * Second);
                output.WriteLine($"stored {Stored()} after the iron");
            }
            Assert.True(Stored() >= SHEET_MATERIAL_AMOUNT * 12.5f, "iron for an endoskeleton and an arm");

            // the endoskeleton and the left arm, built now
            Assert.True(alice.Session.Click(On(fab), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            TguiWindow window = HeadsGameplayTests.Window(windows, replica, "ExosuitFabricator");
            Assert.NotNull(window);
            window.Context.Act("build", ("designs", UiValue.ListOf(new[] { UiValue.Of("/datum/design/borg_suit"), UiValue.Of("/datum/design/borg_l_arm") })), ("now", true));
            obj_item_robot_suit suit = null;
            obj_item_bodypart_arm_left_robot arm = null;
            for (int i = 0; i < 100 && arm == null; i++)
            {
                w.Run(Second);
                suit ??= In(w, () => Dm.each<obj_item_robot_suit>().FirstOrDefault(s => get_dist(s, fab) <= 2));
                arm = In(w, () => Dm.each<obj_item_bodypart_arm_left_robot>().FirstOrDefault(a => get_dist(a, fab) <= 2 && a.loc is turf));
            }
            Assert.NotNull(suit);
            Assert.NotNull(arm);
            Assert.True(replica.TryGet(suit.dm_id, out _), "the client sees the endoskeleton");

            // the arm fitted to the endoskeleton
            Do(w, () => Put(roboticist, Beside(arm)));
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(arm), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.Same(arm, In(w, () => roboticist.get_active_held_item()));
            Do(w, () => Put(roboticist, Beside(suit)));
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(suit), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.Same(arm, In(w, () => suit.l_arm));
            Assert.Same(suit, In(w, () => arm.loc));
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
}
