using System.Collections.Concurrent;
using System.Reflection;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.CargoEconomyTests;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>
/// The supply consoles' list of everything in every crate. Its names and pictures come from the table of constants
/// (docs/ai/specs/types-converter.md 9.2): the first console opened after a server start builds no object of the things in the crates,
/// and the list says what those objects would.
/// </summary>
[Collection(SupplyCatalogCollection.Name)]
public class SupplyCatalogTests
{
    private static readonly string[] Vars = { "name", "icon", "icon_state", "greyscale_config" };

    // The cache behind Dm.initial. What is taken out of it is built again when it is asked for.
    private static readonly ConcurrentDictionary<Type, Lazy<object>> Prototypes = (ConcurrentDictionary<Type, Lazy<object>>)typeof(DmPrototypes)
        .GetField("s_prototypes", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);

    // The table stops at a class whose vars are written by hand: that class's own object answers.
    private static bool WrittenByHand(Type thing)
        => Vars.Any(v => TypeOrder.Constant(DmTypes.PathOf(thing), v, out object stop) == 0 && (string)stop == DmTypes.PathOf(thing));

    private static List<datum_supply_pack> Packs() => Dm.each(SSshuttle.supply_packs).Select(id => (datum_supply_pack)SSshuttle.supply_packs[id]).ToList();

    [Fact]
    public void Opening_a_supply_console_builds_none_of_the_things_in_the_crates_but_the_hand_written_ones()
    {
        Cargo c = Room(9651);
        var console = Place<obj_machinery_computer_cargo>(c.R, 4, 5);
        VendingTests.Funds(c.R, c.Bob, 1000);
        var (_, app) = Pda<datum_computer_file_program_budgetorders>(c);
        List<Type> things = c.R.In(() => Packs().SelectMany(p => Dm.each(p.contains)).OfType<Type>().Distinct().ToList());
        Assert.True(things.Count > 800, $"only {things.Count} different things in the crates");
        foreach (Func<object> open in new Func<object>[] { () => Waiting.NoSleep(console.ui_static_data(c.Bob)), () => Waiting.NoSleep(app.ui_data(c.Bob)) })
        {
            foreach (Type thing in things)
                Prototypes.TryRemove(thing, out _);
            Assert.NotNull(c.R.In(open));
            List<Type> built = things.Where(Prototypes.ContainsKey).ToList();
            List<string> needless = built.Where(t => !WrittenByHand(t)).Select(DmTypes.PathOf).ToList();
            Assert.True(needless.Count == 0, $"{needless.Count} built that the table answers for: {string.Join(", ", needless.Take(20))}");
            Assert.True(built.Count <= 20, $"{built.Count} built: {string.Join(", ", built.Select(DmTypes.PathOf))}");
        }
        c.R.AssertNoRuntimes();
    }

    [Fact]
    public void The_lists_say_what_the_things_themselves_say()
    {
        Cargo c = Room(9652);
        var console = Place<obj_machinery_computer_cargo>(c.R, 4, 5);
        VendingTests.Funds(c.R, c.Bob, 1000);
        var (_, app) = Pda<datum_computer_file_program_budgetorders>(c);
        c.R.In(() =>
        {
            int things = 0, recolored = 0, byHand = 0;
            foreach (datum_supply_pack pack in Packs())
            {
                DmList list = pack.get_contents_ui_data();
                List<object> contents = Dm.each(pack.contains).ToList();
                Assert.Equal(contents.Count, list.Count);
                for (int i = 0; i < contents.Count; i++)
                {
                    // read by name: from an object of the thing
                    object thing = contents[i];
                    var line = (DmList)list[(float)(i + 1)];
                    bool greyscale = Dm.truthy(Dm.initial(thing, "greyscale_config"));
                    string where = $"{pack.id}: {thing}";
                    Same(where, Dm.initial(thing, "name"), line["name"]);
                    Same(where, greyscale ? null : Dm.text("[]", Dm.initial(thing, "icon")), line["icon"]);
                    Same(where, greyscale ? null : Dm.initial(thing, "icon_state"), line["icon_state"]);
                    Same(where, pack.contains[thing], line["amount"]);
                    things++;
                    recolored += greyscale ? 1 : 0;
                    byHand += thing is Type type && WrittenByHand(type) ? 1 : 0;
                }
            }
            Assert.True(things > 900 && recolored > 20 && byHand > 5, $"{things} things, {recolored} recolored, {byHand} written by hand");

            // the picture of each crate, in both windows
            console.contraband = TRUE;
            console.obj_flags = Dm.bitor(console.obj_flags, EMAGGED);
            app.computer.obj_flags = Dm.bitor(app.computer.obj_flags, EMAGGED);
            foreach (object data in new[] { Waiting.NoSleep(console.ui_static_data(c.Bob)), Waiting.NoSleep(app.ui_data(c.Bob)) })
            {
                var supplies = (DmList)((DmList)data)["supplies"];
                int crates = 0;
                foreach (object group in Dm.each(supplies))
                    foreach (DmList line in Dm.each<DmList>(((DmList)supplies[group])["packs"]))
                    {
                        var pack = (datum_supply_pack)SSshuttle.supply_packs[(object)Dm.text2path(Dm.str(line["id"])) ?? line["id"]];
                        object first = pack.contains?.Count > 0 ? pack.contains[1f] : null;
                        Same($"{pack.id}", first == null ? null : Dm.text("[]", Dm.initial(first, "icon")), line["first_item_icon"]);
                        Same($"{pack.id}", first == null ? null : Dm.initial(first, "icon_state"), line["first_item_icon_state"]);
                        crates++;
                    }
                Assert.True(crates > 200, $"only {crates} crates");
            }
        });
        c.R.AssertNoRuntimes();
    }

    private static void Same(string where, object expected, object actual)
        => Assert.True(Equals(expected, actual), $"{where}: the thing says {expected ?? "null"}, the list {actual ?? "null"}");
}

/// <summary>These tests take things out of the cache behind <c>Dm.initial</c> and look what comes back: nothing else runs beside them.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SupplyCatalogCollection
{
    public const string Name = "SupplyCatalog";
}
