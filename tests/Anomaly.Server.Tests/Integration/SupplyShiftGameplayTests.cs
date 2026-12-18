using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Server.Tests.Integration.EngineeringShiftGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The supply department's shift on MetaStation through the real server with the lobby and the open jobs: the cargo
/// technician's, the quartermaster's, the shaft miner's and the bitrunner's tg work loops with their own outfits and access,
/// by clicks, drags, tg's radial and the machines' tgui windows (the helpers are the engineering shift's).
/// </summary>
public class SupplyShiftGameplayTests(ITestOutputHelper output)
{
    // The station's supply console (not the request or express subtypes) with a free tile beside it.
    private static obj_machinery_computer_cargo SupplyConsole() => Dm.each<obj_machinery_computer_cargo>(Dm.world)
        .Where(c => c.GetType() == typeof(obj_machinery_computer_cargo) && Dm.truthy(is_station_level(c.z)) && Beside(c) != null)
        .OrderBy(c => c.dm_id).First();

    // The other hand made the active one when the active one holds the job's handheld (a click with it would use it on the console).
    private static void EmptyHand(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me)
    {
        if (In(w, () => me.get_active_held_item()) != null)
        {
            p.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
        }
        Assert.Null(In(w, () => me.get_active_held_item()));
    }

    // The shuttle called home from CentCom (orderconsole.dm:386-427), waited for until it docks.
    private static void CallShuttle(RealHeadlessWorld w, RealHeadlessWorld.Player p, TguiWindows windows, TguiWindow ui)
    {
        Assert.Equal("cargo_away", In(w, () => Dm.str(SSshuttle.supply.getDockedId())));
        Act(w, p, windows, ui, "send");
        RunUntil(w, () => Dm.eq(SSshuttle.supply.getDockedId(), "cargo_home"), 150, "the supply shuttle docks at the station");
    }

    // The crate the order came in, on the shuttle: its manifest names the order (order.dm:125-130).
    private static obj_structure_closet_crate CrateOf(RealHeadlessWorld w, datum_supply_order order) => In(w, () =>
        Dm.each<obj_structure_closet_crate>(Dm.world).SingleOrDefault(c => get_area(c) is area_shuttle_supply
            && Dm.each_cast<atom>(c.contents).OfType<obj_item_paper_fluff_jobs_cargo_manifest>().Any(m => Dm.str(m.name).Contains("#" + Dm.str(order.id) + " ", StringComparison.Ordinal))));

    [MetaServerFact]
    public void A_cargo_technician_orders_a_pack_calls_the_shuttle_and_prices_the_crate_with_his_universal_scanner()
    {
        var (w, alice, tech, texts, _, _) = Shift(19413, JOB_CARGO_TECHNICIAN);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's cargo tech (cargo_technician.dm:39-52): the universal scanner in his hand, the boxcutter in the backpack
            var scanner = Assert.IsType<obj_item_universal_scanner>(In(w, () => tech.get_item_for_held_index(1)));
            Assert.NotNull(Carried<obj_item_boxcutter>(w, tech));
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // the supply console: a pack into the cart, paid from the cargo budget (orderconsole.dm:224-353)
            var console = In(w, SupplyConsole);
            Do(w, () => Put(tech, console));
            w.Run(Second / 2);
            EmptyHand(w, alice, tech);
            TguiWindow ui = Open(w, alice, windows, console, "Cargo");
            ui = Act(w, alice, windows, ui, "add", ("id", In(w, () => Dm.text("[]", typeof(datum_supply_pack_emergency_internals)))));
            var order = In(w, () => Dm.each_cast<datum_supply_order>(SSshuttle.shopping_list).Single());
            Assert.Null(In(w, () => order.paying_account));
            Assert.Equal(In(w, () => Dm.str(tech.real_name)), In(w, () => Dm.str(order.orderer)));
            Assert.Contains(ui.Context.Data.Arr("cart"), c => c.Num("id") == In(w, () => (double)Dm.num(order.id)));
            float budget = In(w, () => SSeconomy.get_dep_account(ACCOUNT_CAR).account_balance);
            float price = In(w, () => order.get_final_cost());
            output.WriteLine($"the cargo budget at {budget}, the order at {price}");
            Assert.True(budget >= price, "the round's cargo budget pays the pack");

            // the shuttle called home brings the crate
            CallShuttle(w, alice, windows, ui);
            Assert.Equal(0f, In(w, () => (float)SSshuttle.shopping_list.len));
            obj_structure_closet_crate crate = CrateOf(w, order);
            Assert.NotNull(crate);
            alice.Session.UiClose(HeadsGameplayTests.Window(windows, alice.Session.Replica, "Cargo").Index);

            // the scanner from his hand on the crate: its export value (universal_scanner.dm:177-210)
            Do(w, () => Put(tech, crate));
            w.Run(Second / 2);
            if (!ReferenceEquals(In(w, () => tech.get_active_held_item()), scanner))
            {
                alice.Session.Keybinding(KeybindingCode.SwapHands);
                w.Run(3);
            }
            Assert.Same(scanner, In(w, () => tech.get_active_held_item()));
            Assert.True(alice.Session.Click(On(crate), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            string scan = texts.LastOrDefault(t => t.Contains("Scanned", StringComparison.Ordinal));
            output.WriteLine(scan);
            Assert.NotNull(scan);
            Assert.Contains("and its contents, total value: <b>", scan);
            Assert.False(In(w, () => Dm.truthy(crate.opened)), "the scan does not open the crate");
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_quartermaster_approves_an_assistants_request_from_the_request_console_and_the_crate_comes_on_the_shuttle()
    {
        var (w, alice, qm, texts, bob, assistant) = Shift(19414, JOB_QUARTERMASTER, JOB_ASSISTANT);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's QM (quartermaster.dm): the silver ID, the clipboard in his hand, the bronze baton in the backpack
            Assert.IsType<obj_item_card_id_advanced_silver>(In(w, () => qm.wear_id));
            Assert.IsType<obj_item_clipboard>(In(w, () => qm.get_item_for_held_index(1)));
            Assert.NotNull(Carried<obj_item_melee_baton_telescopic_bronze>(w, qm));

            // Bob at a request console: the pack, the reason and the budget asked by tgui's inputs (orderconsole.dm:276-296)
            TguiWindows bobs = HeadsGameplayTests.WindowsOf(bob);
            var request = In(w, () => Dm.each<obj_machinery_computer_cargo_request>(Dm.world)
                .Where(c => Dm.truthy(is_station_level(c.z)) && Beside(c) != null).OrderBy(c => c.dm_id).First());
            Do(w, () => Put(assistant, request));
            w.Run(Second / 2);
            TguiWindow ui = Open(w, bob, bobs, request, "Cargo");
            Assert.True(ui.Context.Data.Truthy("requestonly"));
            ui.Context.Act("add", ("id", In(w, () => Dm.text("[]", typeof(datum_supply_pack_emergency_internals)))));
            w.Run(Second / 2);
            TguiWindow reason = HeadsGameplayTests.Window(bobs, bob.Session.Replica, "TextInputModal");
            Assert.NotNull(reason);
            reason.Context.Act("submit", ("entry", "Air for the maintenance crawl"));
            w.Run(Second / 2);
            TguiWindow budget = HeadsGameplayTests.Window(bobs, bob.Session.Replica, "AlertModal");
            Assert.NotNull(budget);
            budget.Context.Act("choose", ("choice", "Cargo Budget"));
            w.Run(Second / 2);
            var order = In(w, () => Dm.each_cast<datum_supply_order>(SSshuttle.request_list).Single());
            Assert.Equal(0f, In(w, () => (float)SSshuttle.shopping_list.len));
            Assert.Equal(In(w, () => Dm.str(assistant.real_name)), In(w, () => Dm.str(order.orderer)));
            Assert.Equal("Air for the maintenance crawl", In(w, () => Dm.str(order.reason)));

            // the QM's supply console lists the request; he approves it into the cart (orderconsole.dm:489-496)
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            var console = In(w, SupplyConsole);
            Do(w, () => Put(qm, console));
            w.Run(Second / 2);
            EmptyHand(w, alice, qm);
            TguiWindow cargo = Open(w, alice, windows, console, "Cargo");
            UiValue entry = cargo.Context.Data.Arr("requests").Single();
            Assert.Equal(In(w, () => Dm.str(assistant.real_name)), entry.Str("orderer"));
            Assert.Equal("Air for the maintenance crawl", entry.Str("reason"));
            cargo = Act(w, alice, windows, cargo, "approve", ("id", entry.Num("id")));
            Assert.Equal(0f, In(w, () => (float)SSshuttle.request_list.len));
            Assert.Same(order, In(w, () => Dm.each_cast<datum_supply_order>(SSshuttle.shopping_list).Single()));

            // he calls the shuttle and the crate comes with it
            CallShuttle(w, alice, windows, cargo);
            Assert.NotNull(CrateOf(w, order));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    // The first station machine of the type with a free tile beside it.
    private static T Machine<T>(RealHeadlessWorld w) where T : atom => In(w, () => Dm.each<T>(Dm.world)
        .Where(m => Dm.truthy(is_station_level(m.z)) && Beside(m) != null).OrderBy(m => m.dm_id).First());

    [MetaServerFact]
    public void A_shaft_miner_redeems_his_voucher_sells_his_ore_claims_the_points_and_buys_from_the_mining_console()
    {
        var (w, alice, miner, texts, _, _) = Shift(19415, JOB_SHAFT_MINER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's miner (shaft_miner.dm): the ore bag in a pocket, the voucher in the backpack
            var bag = Assert.IsType<obj_item_storage_bag_ore>(In(w, () => miner.r_store));
            var voucher = Carried<obj_item_mining_voucher>(w, miner);
            var id = Assert.IsAssignableFrom<obj_item_card_id>(In(w, () => miner.wear_id));
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // the voucher on the mining console: tg's radial of kits, the resonator kit dropped by it (voucher_redeemer.dm:58-73)
            var console = Machine<obj_machinery_computer_order_console_mining>(w);
            Do(w, () => Put(miner, console));
            w.Run(Second / 2);
            Take(w, alice, miner, voucher);
            Assert.True(alice.Session.Click(On(console), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            RadialMenuMessage kits = alice.Session.Replica.TopRadial;
            Assert.NotNull(kits);
            int slice = kits.Elements.FindIndex(e => e.Name == "Resonator Kit");
            Assert.True(slice >= 0, "no Resonator Kit slice: " + string.Join(", ", kits.Elements.Select(e => e.Name)));
            Assert.True(alice.Session.RadialPick(kits.MenuId, slice + 1));
            w.Run(Second / 2);
            Assert.True(In(w, () => QDELETED(voucher)), "the voucher is spent");
            Assert.True(In(w, () => Dm.each<obj_item_resonator>(Dm.world).Any(r => get_dist(r, console) <= 1)), "the resonator lies by the console");

            // the trip's ore in his bag (the walk to the asteroid is the mining trip's own test), poured into the redemption
            // machine with a right click (remote_materials.dm:174-186); the machine's window pays the points to his ID (:312-331)
            In(w, () => Dm.@new<obj_item_stack_ore_diamond>(bag, 10));
            // Meta's machine stands in the wall between two windoors: his access opens the west one (MetaStation.dmm)
            var orm = In(w, () => Dm.each<obj_machinery_mineral_ore_redemption>(Dm.world).Single(m => Dm.truthy(is_station_level(m.z))));
            var windoor = In(w, () => Dm.each<obj_machinery_door_window>(orm.loc.contents).Single(d => Dm.eq(d.dir, WEST)));
            Do(w, () => Put(miner, get_step(orm, WEST)));
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(windoor), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.False(In(w, () => Dm.truthy(windoor.density)), "his access opens the windoor");
            Take(w, alice, miner, bag);
            Assert.True(alice.Session.Click(On(orm), ClickButton.Right, ClickModifiers.None));
            w.Run(Second);
            float points = In(w, () => orm.points);
            output.WriteLine($"the machine owes {points} points");
            Assert.True(points > 0, "the ore pays points");
            Assert.False(In(w, () => Dm.each_cast<atom>(bag.contents).Any()), "the bag is empty");
            Wear(w, alice, bag, ITEM_SLOT_RPOCKET);
            float before = In(w, () => id.registered_account.mining_points);
            TguiWindow ui = Open(w, alice, windows, orm, "OreRedemptionMachine");
            Assert.Equal(points, ui.Context.Data.Num("unclaimedPoints"));
            ui = Act(w, alice, windows, ui, "Claim");
            Assert.Equal(before + points, In(w, () => id.registered_account.mining_points));
            Assert.Equal(0f, In(w, () => orm.points));
            alice.Session.UiClose(ui.Index);

            // back at the mining console: the cheapest item the cargo shuttle will carry, bought with the points (order_computer.dm:163-181)
            Do(w, () => Put(miner, console));
            w.Run(Second / 2);
            ui = Open(w, alice, windows, console, "ProduceConsole");
            float mine = In(w, () => id.registered_account.mining_points);
            Assert.Equal(mine, ui.Context.Data.Num("points"));
            UiValue item = ui.Context.Data.Arr("order_datums").Where(o => o.Num("cost") >= ui.Context.Data.Num("cargo_value") && o.Num("cost") <= mine)
                .OrderBy(o => o.Num("cost")).First();
            ui = Act(w, alice, windows, ui, "add_one", ("target", item.Str("ref")));
            ui = Act(w, alice, windows, ui, "purchase");
            Assert.Equal(mine - (float)item.Num("cost"), In(w, () => id.registered_account.mining_points));
            Assert.True(In(w, () => Dm.each<datum_supply_order_disposable>(SSshuttle.shopping_list).Any(o => o.paying_account == id.registered_account)), "the order waits for the shuttle");
            output.WriteLine(item.Str("name"));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_bitrunner_loads_a_domain_at_the_quantum_console_and_enters_it_from_a_netpod_as_an_avatar()
    {
        var (w, alice, runner, texts, _, _) = Shift(19416, JOB_BITRUNNER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            // the den: its server, its console and a netpod on the server
            var server = In(w, () => Dm.each<obj_machinery_quantum_server>(Dm.world).Single());
            var console = In(w, () => Dm.each<obj_machinery_computer_quantum_console>(Dm.world).Single());
            var pod = In(w, () => Dm.each<obj_machinery_netpod>(Dm.world).Where(n => n.find_server() == server && Beside(n) != null).OrderBy(n => n.dm_id).First());

            // the console's window, his mining access: the gondola asteroid loaded (quantum_console.dm:76-90)
            Do(w, () => Put(runner, console));
            w.Run(Second / 2);
            TguiWindow ui = Open(w, alice, windows, console, "QuantumConsole");
            Act(w, alice, windows, ui, "set_domain", ("id", "gondola_asteroid"));
            RunUntil(w, () => server.generated_domain != null && Dm.truthy(server.is_ready), 20, "the server loads the domain");
            Assert.Equal("gondola_asteroid", In(w, () => Dm.str(server.generated_domain.key)));
            alice.Session.UiClose(HeadsGameplayTests.Window(windows, alice.Session.Replica, "QuantumConsole").Index);

            // himself dragged onto the netpod: the pod closes on him and he wakes as the domain's avatar (_netpod.dm:132, utils.dm:63-110)
            Do(w, () => Put(runner, pod));
            w.Run(Second / 2);
            Assert.True(alice.Session.Drop(new DragRelease(On(runner), On(pod), ClickButton.Left, ClickModifiers.None, 4)));
            RunUntil(w, () => HeadsGameplayTests.MobOf(w, alice) is mob m && m != runner, 20, "his mind moves into the avatar");
            mob avatar = HeadsGameplayTests.MobOf(w, alice);
            Assert.True(In(w, () => is_area_virtual(get_area(avatar))), "the avatar stands in the domain");
            Assert.Same(runner, In(w, () => pod.occupant));
            Assert.Equal("netpod_closed_active", In(w, () => pod.icon_state));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
}
