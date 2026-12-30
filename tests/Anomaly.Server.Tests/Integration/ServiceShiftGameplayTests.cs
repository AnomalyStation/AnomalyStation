using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using System.Runtime.CompilerServices;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The service department's shift on MetaStation through the real server with the lobby and the open jobs: each test late-joins a
/// player as the job and plays the job's tg work loop with the job's own gear and the station's machines, with Bob, an assistant,
/// as the customer. The walks between rooms are teleports (the walk there would only add ticks).
/// </summary>
public class ServiceShiftGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    internal static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    internal static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    internal static ClickTarget On(atom a, AimZone zone = AimZone.None) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16, zone);

    internal static ClickTarget Worn(obj_item item) => new(TargetKind.Screen, item.dm_id, 0, 0, 0, 16, 16);

    internal static ClickTarget Floor(turf t) => new(TargetKind.Turf, 0, (int)t.x, (int)t.y, (int)t.z, 16, 16);

    internal static bool Clear(turf t) => t is turf_open && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    // A free floor tile the thing can be reached from.
    internal static turf Beside(atom thing)
    {
        if (thing.loc is turf own && Clear(own))
            return own;
        foreach (float dir in new float[] { SOUTH, NORTH, EAST, WEST, SOUTHEAST, SOUTHWEST, NORTHEAST, NORTHWEST })
            if (get_step(thing, dir) is turf t && Clear(t) && Dm.truthy(Waiting.NoSleep(thing.Adjacent(t))))
                return t;
        return null;
    }

    // A free tile next to the mob, for the second player.
    internal static turf Next(mob m) => Dm.each<turf>(orange(1, m)).First(t => Clear(t) && t != m.loc && Dm.truthy(Waiting.NoSleep(m.Adjacent(t))));

    internal static void Put(mob m, atom place) => Waiting.NoSleep(m.forceMove(place as turf ?? Beside(place)));

    // The first of the station's things of exactly this type in the area, with a tile beside it.
    internal static T Station<T, TArea>(RealHeadlessWorld w) where T : atom where TArea : area
        => In(w, () => Dm.each<T>().Where(m => m.GetType() == typeof(T) && get_area(m) is TArea && Beside(m) != null).OrderBy(m => m.dm_id).First());

    internal static void Click(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom a, int ticks = Second / 2, AimZone zone = AimZone.None)
    {
        Assert.True(p.Session.Click(On(a, zone), ClickButton.Left, ClickModifiers.None));
        w.Run(ticks);
    }

    // An empty active hand: the other hand made active if this one is full.
    internal static void FreeHand(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me)
    {
        if (In(w, () => me.get_active_held_item()) != null)
        {
            p.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
        }
        Assert.Null(In(w, () => me.get_active_held_item()));
    }

    // A thing on the floor or a table picked up by a click with an empty hand.
    internal static void PickUp(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me, obj_item item)
    {
        FreeHand(w, p, me);
        Click(w, p, item);
        Assert.True(item == In(w, () => me.get_active_held_item()), In(w, () => $"{item.name} not picked up: it is in {(item.loc as atom)?.name}"));
    }

    // One client-side window set per player, so a window's local state (a vendor's tab) lasts between clicks.
    private static readonly ConditionalWeakTable<RealHeadlessWorld.Player, TguiWindows> Uis = new();

    internal static TguiWindow Window(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface)
        => HeadsGameplayTests.Window(Uis.GetValue(p, HeadsGameplayTests.WindowsOf), p.Session.Replica, @interface);

    internal static void Press(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, string key, int ticks = Second / 2)
    {
        TguiWindow window = Window(w, p, @interface);
        Assert.NotNull(window);
        UiNode button = window.Content.Walk().FirstOrDefault(n => n.Key == key || (key.EndsWith('*') && n.Key != null && n.Key.StartsWith(key[..^1], StringComparison.Ordinal)));
        Assert.True(button != null, $"{@interface} has no {key}");
        button.OnClick();
        w.Run(ticks);
    }

    // A tgui act with parameters, as a window's input field and button send it.
    internal static void Act(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, string action, params (string Key, UiValue Value)[] parameters)
    {
        TguiWindow window = Window(w, p, @interface);
        Assert.NotNull(window);
        Assert.True(p.Session.UiAct(window.Index, action, UiValue.ObjectOf(parameters)), action);
        w.Run(Second / 2);
    }

    // A thing from the mob's own bag or pocket into the free hand.
    internal static void Take(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me, obj_item item)
    {
        FreeHand(w, p, me);
        Assert.True(p.Session.InventoryMove(item.dm_id, InventoryTarget.Hand, index: In(w, () => (int)Dm.num(me.active_hand_index))));
        w.Run(Second / 2);
        Assert.True(item == In(w, () => me.get_active_held_item()), In(w, () => $"{item.name} not taken: it is in {(item.loc as atom)?.name}"));
    }

    // The mob steps onto the tile from a free tile beside it: the last step of a walk there.
    internal static void StepOnto(RealHeadlessWorld w, mob m, turf target)
    {
        turf from = In(w, () => new float[] { NORTH, SOUTH, EAST, WEST }.Select(d => get_step(target, d)).First(t => Clear(t)));
        Do(w, () => Put(m, from));
        w.Run(Second / 2);
        Do(w, () => Waiting.NoSleep(m.Move(target, get_dir(from, target))));
        w.Run(Second / 2);
    }

    internal static T Carried<T>(RealHeadlessWorld w, mob me) where T : atom => In(w, () => Dm.each_cast<atom>(me.get_all_contents()).OfType<T>().First());

    internal sealed record Crew(RealHeadlessWorld W, RealHeadlessWorld.Player Alice, RealHeadlessWorld.Player Bob, mob_living_carbon_human Worker,
        mob_living_carbon_human Customer, List<string> Texts, List<string> BobTexts) : IDisposable
    {
        public void Dispose() => W.Dispose();
    }

    // A round started with two late-joiners: the job under test and an assistant.
    internal static Crew Shift(ulong seed, string job)
    {
        RealHeadlessWorld w = HeadsGameplayTests.Round(seed);
        RealHeadlessWorld.Player me = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var texts = new List<string>();
        var bobTexts = new List<string>();
        me.Client.ServerTextReceived += t => texts.Add(t.Html ?? "");
        bob.Client.ServerTextReceived += t => bobTexts.Add(t.Html ?? "");
        me.Session.DevCommand("startnow");
        w.Run(5 * Second);
        mob_living_carbon_human worker = HeadsGameplayTests.LateJoin(w, me, job);
        mob_living_carbon_human customer = HeadsGameplayTests.LateJoin(w, bob, JOB_ASSISTANT);
        Reach.SetHand(w.World, 3f); // (they work tile by tile: what lies on the next tile's floor or hangs on its far wall is just past a hand's 2 m)
        return new Crew(w, me, bob, worker, customer, texts, bobTexts);
    }

    private static void Settle(RealHeadlessWorld w, datum_reagents reagents)
    {
        for (int i = 0; i < 30 && In(w, () => Dm.truthy(reagents.is_reacting)); i++)
            w.Run(Second);
    }

    [MetaServerFact]
    public void A_bartender_mixes_a_screwdriver_from_both_bar_dispensers_and_serves_it_to_a_customer_who_drinks_it()
    {
        using Crew c = Shift(19430, JOB_BARTENDER);
        var (w, alice, bob, bartender, customer) = (c.W, c.Alice, c.Bob, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's bartender (bartender.dm): the reagent sunglasses, the armour vest, the beanbag box in the backpack
        Assert.IsType<obj_item_clothing_glasses_sunglasses_reagent>(In(w, () => bartender.glasses));
        Assert.IsType<obj_item_clothing_suit_armor_vest>(In(w, () => bartender.wear_suit));
        Assert.Contains(In(w, () => Dm.each_cast<atom>(bartender.get_all_contents()).ToList()), a => a is obj_item_storage_box_beanbag);

        var booze = Station<obj_machinery_chem_dispenser_drinks_beer, area_station_service_bar>(w);
        var soda = Station<obj_machinery_chem_dispenser_drinks, area_station_service_bar>(w);
        // a glass from the booze-o-mat's Glassware tab (free for the service staff: vending.dm's payment_department)
        var boozeomat = Station<obj_machinery_vending_boozeomat, area_station_service_bar>(w);
        Do(w, () => Put(bartender, boozeomat));
        w.Run(Second / 2);
        FreeHand(w, alice, bartender);
        Click(w, alice, boozeomat, Second);
        Press(w, alice, "Vending", "category:Glassware");
        Press(w, alice, "Vending", "product:" + In(w, () => obj_machinery_vending.SANITIZED_PATH(typeof(obj_item_reagent_containers_cup_glass_drinkingglass))), Second);
        var glass = Assert.IsType<obj_item_reagent_containers_cup_glass_drinkingglass>(In(w, () => bartender.get_active_held_item()));
        alice.Session.UiClose(Window(w, alice, "Vending").Index);
        Do(w, () => Put(bartender, booze));
        w.Run(Second / 2);
        var drink = In(w, () => (datum_reagents)glass.reagents);

        // the booze-o-mat: ten units of vodka
        Click(w, alice, booze, Second);
        Assert.Same(booze, In(w, () => glass.loc));
        Press(w, alice, "ChemDispenser", "amount:10");
        Press(w, alice, "ChemDispenser", "dispense:Vodka:*");
        Assert.Equal(10f, In(w, () => Dm.num(drink.get_reagent_amount(typeof(datum_reagent_consumable_ethanol_vodka)))));
        Press(w, alice, "ChemDispenser", "eject");
        Assert.Same(bartender, In(w, () => glass.loc));
        alice.Session.UiClose(Window(w, alice, "ChemDispenser").Index);

        // the soda dispenser: twenty of orange juice, and the glass holds a screwdriver (drinks_alcoholic.dm:79, vodka 1 : orange juice 2)
        Do(w, () => Put(bartender, soda));
        w.Run(Second / 2);
        Click(w, alice, soda, Second);
        Assert.Same(soda, In(w, () => glass.loc));
        Press(w, alice, "ChemDispenser", "amount:10");
        Press(w, alice, "ChemDispenser", "dispense:Orange Juice:*");
        Press(w, alice, "ChemDispenser", "dispense:Orange Juice:*");
        Settle(w, drink);
        float mixed = In(w, () => Dm.num(drink.get_reagent_amount(typeof(datum_reagent_consumable_ethanol_screwdrivercocktail))));
        output.WriteLine(In(w, () => $"the glass: {Dm.str(glass.name)}, screwdriver {mixed} of {Dm.num(drink.total_volume)}"));
        Assert.Equal(30f, mixed);
        Press(w, alice, "ChemDispenser", "eject");
        Assert.Same(bartender, In(w, () => glass.loc));
        alice.Session.UiClose(Window(w, alice, "ChemDispenser").Index);
        // the glass takes the cocktail's look (drinks.dm's glass_style)
        Assert.Contains("Screwdriver", In(w, () => Dm.str(glass.name)));

        // served: set down, picked up by Bob, who drinks a gulp
        Do(w, () => Put(customer, Next(bartender)));
        w.Run(Second / 2);
        alice.Session.Keybinding(KeybindingCode.DropItem);
        w.Run(3);
        PickUp(w, bob, customer, glass);
        Click(w, bob, customer, Second, AimZone.Mouth);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("swallow a gulp", StringComparison.Ordinal));
        Assert.True(In(w, () => Dm.num(drink.total_volume)) < 30f, "the glass is lighter");
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_cook_takes_meat_from_the_kitchens_meat_fridge_grills_a_steak_on_the_griddle_and_a_customer_eats_it()
    {
        using Crew c = Shift(19431, JOB_COOK);
        var (w, alice, bob, cook, customer) = (c.W, c.Alice, c.Bob, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's cook (cook.dm): the chef's hat and coat, the cooking voucher in a pocket
        Assert.IsType<obj_item_clothing_head_utility_chefhat>(In(w, () => cook.head));
        Assert.IsType<obj_item_cooking_voucher>(In(w, () => cook.r_store));

        // the meat fridge: unlocked by the cook's ID (kitchen access) with an empty hand, opened, a slab of monkey meat taken
        var fridge = In(w, () => Dm.each<obj_structure_closet_secure_closet_freezer_meat>().Where(f => f.GetType() == typeof(obj_structure_closet_secure_closet_freezer_meat) && Beside(f) != null).OrderBy(f => f.dm_id).First());
        Do(w, () => Put(cook, fridge));
        w.Run(Second / 2);
        FreeHand(w, alice, cook);
        Assert.True(In(w, () => Dm.truthy(fridge.locked)));
        Click(w, alice, fridge);
        Assert.False(In(w, () => Dm.truthy(fridge.locked)), "the cook's ID unlocks the fridge");
        Click(w, alice, fridge);
        Assert.True(In(w, () => Dm.truthy(fridge.opened)));
        var meat = In(w, () => Dm.each_cast<atom>(((turf)fridge.loc).contents).OfType<obj_item_food_meat_slab_monkey>().First());
        PickUp(w, alice, cook, meat);

        // the griddle: the slab placed on it, then the griddle switched on by hand (griddle.dm:126); 30 to 90 seconds to a steak
        var griddle = Station<obj_machinery_griddle, area_station_service_kitchen>(w);
        Do(w, () => Put(cook, griddle));
        w.Run(Second / 2);
        Click(w, alice, griddle);
        Assert.Contains(meat, In(w, () => Dm.each<object>(griddle.griddled_objects).ToList()));
        Click(w, alice, griddle);
        Assert.True(In(w, () => Dm.truthy(griddle.on)));
        Assert.Equal($"griddle{In(w, () => Dm.str(griddle.variant))}_on", In(w, () => Dm.str(griddle.icon_state)));
        obj_item_food_meat_steak_plain steak = null;
        for (int i = 0; i < 100 && steak == null; i++)
        {
            w.Run(Second);
            steak = In(w, () => Dm.each<object>(griddle.griddled_objects).OfType<obj_item_food_meat_steak_plain>().FirstOrDefault());
        }
        Assert.NotNull(steak);
        Assert.True(In(w, () => QDELETED(meat)), "the slab became the steak");
        Click(w, alice, griddle);
        Assert.False(In(w, () => Dm.truthy(griddle.on)));

        // off the griddle onto a serving tray by the tray's right click (griddle.dm:118); a plain click on the steak takes it too
        // (WorldVisChildClickTests)
        var tray = In(w, () => Dm.each<obj_item_storage_bag_tray>().Where(t => t.GetType() == typeof(obj_item_storage_bag_tray) && t.loc is turf && t.z == griddle.z)
            .OrderBy(t => get_dist(t, griddle)).First());
        output.WriteLine(In(w, () => $"the tray {get_dist(tray, griddle)} tiles from the griddle, in {get_area(tray)?.GetType().Name}"));
        Do(w, () => Waiting.NoSleep(tray.forceMove(cook.loc)));
        w.Run(3);
        PickUp(w, alice, cook, tray);
        Assert.True(alice.Session.Click(On(griddle), ClickButton.Right, ClickModifiers.None));
        w.Run(Second / 2);
        Assert.Same(tray, In(w, () => steak.loc));
        alice.Session.Keybinding(KeybindingCode.SwapHands);
        w.Run(3);
        int free = In(w, () => (int)Dm.num(cook.active_hand_index));
        Assert.True(alice.Session.InventoryMove(steak.dm_id, InventoryTarget.Hand, index: free));
        w.Run(Second / 2);
        Assert.Same(steak, In(w, () => cook.get_active_held_item()));

        // served: set down, picked up by Bob, who takes a bite
        Do(w, () => Put(customer, Next(cook)));
        w.Run(Second / 2);
        alice.Session.Keybinding(KeybindingCode.DropItem);
        w.Run(3);
        PickUp(w, bob, customer, steak);
        float before = In(w, () => Dm.num(((datum_reagents)steak.reagents).total_volume));
        Click(w, bob, customer, 4 * Second, AimZone.Mouth);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.True(In(w, () => QDELETED(steak) || Dm.num(((datum_reagents)steak.reagents).total_volume) < before), "Bob takes a bite");
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_botanist_plants_wheat_scans_the_tray_with_his_plant_analyzer_harvests_it_and_extracts_its_seeds()
    {
        using Crew c = Shift(19432, JOB_BOTANIST);
        var (w, alice, botanist) = (c.W, c.Alice, c.Worker);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's botanist (botanist.dm): the plant analyzer in the apron's suit storage, the botanic gloves
        var analyzer = Assert.IsType<obj_item_plant_analyzer>(In(w, () => botanist.s_store));
        Assert.IsType<obj_item_clothing_gloves_botanic_leather>(In(w, () => botanist.gloves));

        // the seed vendor: a wheat seed pack from its Miscellaneous tab
        var vendor = Station<obj_machinery_vending_hydroseeds, area_station_service_hydroponics>(w);
        Do(w, () => Put(botanist, vendor));
        w.Run(Second / 2);
        FreeHand(w, alice, botanist);
        Click(w, alice, vendor, Second);
        Press(w, alice, "Vending", "category:Miscellaneous");
        Press(w, alice, "Vending", "product:" + In(w, () => obj_machinery_vending.SANITIZED_PATH(typeof(obj_item_seeds_wheat))), Second);
        var seed = Assert.IsType<obj_item_seeds_wheat>(In(w, () => botanist.get_active_held_item()));
        alice.Session.UiClose(Window(w, alice, "Vending").Index);

        // planted in an empty tray
        var tray = In(w, () => Dm.each<obj_machinery_hydroponics_constructable>().Where(t => get_area(t) is area_station_service_hydroponics && t.myseed == null && Beside(t) != null)
            .OrderBy(t => t.dm_id).First());
        Do(w, () => Put(botanist, tray));
        w.Run(Second / 2);
        Click(w, alice, tray, Second);
        Assert.Same(seed, In(w, () => tray.myseed));

        // the tray's cycles (sped up: each is two seconds of the machines' subsystem) to the harvest
        for (int cycle = 0; cycle < 20 && In(w, () => Dm.str(tray.plant_status)) != HYDROTRAY_PLANT_HARVESTABLE; cycle++)
        {
            Do(w, () => tray.lastcycle = Dm.num(world.time) - Dm.num(tray.cycledelay) - 1);
            w.Run(Second * 3);
        }
        output.WriteLine(In(w, () => $"tray: age {Dm.num(tray.age)}, health {Dm.num(tray.plant_health)}, water {Dm.num(tray.waterlevel)}, status {Dm.str(tray.plant_status)}"));
        Assert.Equal(HYDROTRAY_PLANT_HARVESTABLE, In(w, () => Dm.str(tray.plant_status)));

        // the plant analyzer from the apron: its window reads the tray's wheat
        Assert.True(alice.Session.Click(Worn(analyzer), ClickButton.Left, ClickModifiers.None));
        w.Run(3);
        Assert.Same(analyzer, In(w, () => botanist.get_active_held_item()));
        Click(w, alice, tray, Second);
        TguiWindow scan = Window(w, alice, "PlantAnalyzer");
        Assert.NotNull(scan);
        Assert.Equal("Wheat Stalks", scan.Context.Data.Get("seed_data").Str("name"));
        alice.Session.UiClose(scan.Index);

        // the harvest by the other, empty hand
        FreeHand(w, alice, botanist);
        Click(w, alice, tray, Second);
        var wheat = In(w, () => Dm.each<obj_item_food_grown_wheat>().Where(g => get_dist(g, tray) <= 1).OrderBy(g => g.dm_id).ToList());
        output.WriteLine($"harvested {wheat.Count} wheat");
        Assert.NotEmpty(wheat);

        // the seed extractor: a sheaf in by the right button, which keeps its seeds (the left drops them, seed_extractor.dm:126), one taken from its window
        var extractor = Station<obj_machinery_seed_extractor, area_station_service_hydroponics>(w);
        Do(w, () =>
        {
            Put(botanist, extractor);
            Waiting.NoSleep(wheat[0].forceMove(botanist.loc));
        });
        w.Run(Second / 2);
        PickUp(w, alice, botanist, wheat[0]);
        Assert.True(alice.Session.Click(On(extractor), ClickButton.Right, ClickModifiers.None));
        w.Run(Second);
        Assert.True(In(w, () => QDELETED(wheat[0])), "the wheat is pulped for its seeds");
        Assert.Contains(c.Texts, t => t.Contains("You extract some seeds", StringComparison.Ordinal));
        Click(w, alice, extractor, Second);
        output.WriteLine(In(w, () => $"piles {Dm.num(length(extractor.piles))}; the window lists {Window(w, alice, "SeedExtractor")?.Context.Data.Arr("seeds").Count}"));
        Press(w, alice, "SeedExtractor", "take:*", Second);
        Assert.IsType<obj_item_seeds_wheat>(In(w, () => botanist.get_active_held_item()));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_janitor_fills_his_cart_at_the_closets_sink_wets_the_mop_mops_up_blood_and_a_customer_slips_on_the_wet_floor()
    {
        using Crew c = Shift(19433, JOB_JANITOR);
        var (w, alice, janitor, customer) = (c.W, c.Alice, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's janitor (janitor.dm): the janitor's jumpsuit, the janicart's key in the backpack
        Assert.IsType<obj_item_clothing_under_rank_civilian_janitor>(In(w, () => janitor.w_uniform));
        Carried<obj_item_access_key>(w, janitor);

        // the closet's bucket filled at its sink (sink.dm:151: the bucket's twenty units a fill)
        var bucket = Station<obj_item_reagent_containers_cup_bucket, area_station_service_janitor>(w);
        Do(w, () => Put(janitor, bucket));
        w.Run(Second / 2);
        PickUp(w, alice, janitor, bucket);
        var sink = Station<obj_structure_sink_directional_west, area_station_service_janitor>(w);
        Do(w, () => Put(janitor, sink));
        w.Run(Second / 2);
        Click(w, alice, sink);
        Assert.Equal(20f, In(w, () => Dm.num(((datum_reagents)bucket.reagents).get_reagent_amount(typeof(datum_reagent_water)))));

        // poured into the janitorial cart, which shows its water (janitor.dm:48, cart_water)
        var cart = Station<obj_structure_mop_bucket_janitorialcart, area_station_service_janitor>(w);
        Do(w, () => Put(janitor, cart));
        w.Run(Second / 2);
        Click(w, alice, cart);
        Assert.Equal(20f, In(w, () => Dm.num(((datum_reagents)cart.reagents).total_volume)));

        // the closet's mop, wetted in the cart by the right button (janitor.dm:31): the mop holds fifteen
        var mop = Station<obj_item_mop, area_station_service_janitor>(w);
        Do(w, () => Put(janitor, mop));
        w.Run(Second / 2);
        PickUp(w, alice, janitor, mop);
        Do(w, () => Put(janitor, cart));
        w.Run(Second / 2);
        Assert.True(alice.Session.Click(On(cart), ClickButton.Right, ClickModifiers.None));
        w.Run(Second / 2);
        var soak = In(w, () => (datum_reagents)mop.reagents);
        Assert.Equal(15f, In(w, () => Dm.num(soak.total_volume)));
        Assert.Equal(5f, In(w, () => Dm.num(((datum_reagents)cart.reagents).total_volume)));

        // a blood stain beside him, mopped up by a click on its floor (the cleaner component: 1.5 seconds, mop.dm:22)
        var floor = In(w, () => Next(janitor));
        var blood = In(w, () => Dm.@new<obj_effect_decal_cleanable_blood>(floor));
        Assert.True(alice.Session.Click(Floor(floor), ClickButton.Left, ClickModifiers.None));
        w.Run(3 * Second);
        Assert.True(In(w, () => QDELETED(blood)), "the blood is mopped up");
        Assert.True(In(w, () => Dm.num(soak.total_volume)) < 15f, "the mop leaves water on the floor");
        Assert.NotNull(In(w, () => floor.GetComponent(typeof(datum_component_wet_floor))));

        // Bob runs onto the wet tile and slips (_open.dm:574)
        StepOnto(w, customer, floor);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("You slipped", StringComparison.Ordinal));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_chaplain_heals_a_bruised_crewman_with_his_bible_and_cremates_a_body_in_the_chapels_crematorium()
    {
        using Crew c = Shift(19434, JOB_CHAPLAIN);
        var (w, alice, chaplain, customer) = (c.W, c.Alice, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's chaplain (chaplain.dm): the cult backpack with the spooky camera, the high priest's role and his bible in the backpack
        Assert.IsType<obj_item_storage_backpack_cultpack>(In(w, () => chaplain.back));
        Carried<obj_item_camera_spooky>(w, chaplain);
        Assert.Equal(HOLY_ROLE_HIGHPRIEST, In(w, () => (int)(chaplain.mind.holy_role ?? 0)));
        var bible = Carried<obj_item_book_bible_booze>(w, chaplain);

        // the chapel: Bob comes in bruised and the chaplain heals him with the bible (bibles.dm:210, ten a hurt limb; one in five a smack)
        var crematorium = Station<obj_structure_bodycontainer_crematorium, area_station_service_chapel>(w);
        Do(w, () => Put(chaplain, crematorium));
        w.Run(Second / 2);
        Take(w, alice, chaplain, bible);
        Do(w, () =>
        {
            Put(customer, Next(chaplain));
            Waiting.NoSleep(customer.take_bodypart_damage(20));
        });
        w.Run(Second / 2);
        float hurt = In(w, () => Dm.num(customer.get_brute_loss()));
        for (int i = 0; i < 5 && !c.BobTexts.Any(t => t.Contains("May the power of", StringComparison.Ordinal)); i++)
            Click(w, alice, customer);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("May the power of", StringComparison.Ordinal));
        Assert.Equal(hurt - 10f, In(w, () => Dm.num(customer.get_brute_loss())));

        // the funeral: a body laid on the opened crematorium's tray, the tray closed, the crematorium's button pressed (morgue.dm:461)
        w.Run(Second); // the bible's melee cooldown
        FreeHand(w, alice, chaplain);
        Click(w, alice, crematorium);
        var tray = In(w, () => crematorium.connected_value);
        Assert.IsAssignableFrom<turf>(In(w, () => tray.loc));
        var body = In(w, () => Dm.@new<mob_living_carbon_human_species_monkey>(tray.loc));
        Do(w, () => Waiting.NoSleep(body.death()));
        w.Run(Second / 2);
        Click(w, alice, crematorium);
        Assert.Same(crematorium, In(w, () => body.loc));
        Assert.Equal("crema2", In(w, () => Dm.str(crematorium.icon_state)));
        var button = Station<obj_machinery_button_crematorium, area_station_service_chapel>(w);
        Do(w, () => Put(chaplain, button));
        w.Run(Second / 2);
        Click(w, alice, button);
        Assert.True(In(w, () => QDELETED(body)), "the body is cremated");
        Assert.Equal("crema_active", In(w, () => Dm.str(crematorium.icon_state)));
        w.Run(4 * Second);
        Assert.False(In(w, () => Dm.truthy(crematorium.locked)));
        Assert.Contains(In(w, () => Dm.each_cast<atom>(crematorium.contents).ToList()), a => a is obj_effect_decal_cleanable_ash);
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_curator_prints_a_bible_at_the_librarys_console_scans_it_into_the_inventory_and_lends_it_to_a_customer()
    {
        using Crew c = Shift(19435, JOB_CURATOR);
        var (w, alice, bob, curator, customer) = (c.W, c.Alice, c.Bob, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's curator (curator.dm): the barcode scanner in the backpack, the green laser pointer and the display case key in the pockets,
        // the book bag in a hand
        var scanner = Carried<obj_item_barcodescanner>(w, curator);
        Assert.IsType<obj_item_laser_pointer_green>(In(w, () => curator.l_store));
        Assert.IsType<obj_item_key_displaycase>(In(w, () => curator.r_store));
        var bag = Carried<obj_item_storage_bag_books>(w, curator);
        Assert.Same(curator, In(w, () => bag.loc));

        // the book management console prints a bible (lib_machines.dm:532, after 4.1 seconds)
        var console = Station<obj_machinery_computer_libraryconsole_bookmanagement, area_station_service_library>(w);
        Do(w, () => Put(curator, console));
        w.Run(Second / 2);
        FreeHand(w, alice, curator);
        Click(w, alice, console, Second);
        Act(w, alice, "LibraryConsole", "print_bible");
        w.Run(5 * Second);
        var bible = In(w, () => Dm.each<obj_item_book_bible>().Where(b => b.loc is turf && get_dist(b, console) <= 1).OrderBy(b => b.dm_id).Last());

        // the scanner linked to the console by a click (lib_machines.dm:551), switched twice to its inventory mode, the bible scanned in
        Take(w, alice, curator, scanner);
        Click(w, alice, console);
        Assert.Same(console, In(w, () => scanner.computer_ref?.resolve()));
        Do(w, () => Put(curator, bible));
        w.Run(Second / 2);
        for (int i = 0; i < 2; i++)
        {
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(3);
        }
        Assert.Equal("inventory", In(w, () => scanner.scan_mode));
        // the console's first opening listed the library's own books (lib_machines.dm:414): the bible is one more
        float shelved = In(w, () => Dm.num(length(console.inventory)));
        Click(w, alice, bible, Second);
        Assert.Equal(shelved + 1, In(w, () => Dm.num(length(console.inventory))));

        // round to the check-out mode, the bible scanned again, then lent to Bob from the console's window for five minutes
        for (int i = 0; i < 2; i++)
        {
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(3);
        }
        Assert.Equal("check_out", In(w, () => scanner.scan_mode));
        Click(w, alice, bible, Second);
        Assert.NotNull(In(w, () => console.checking_out_book));
        Act(w, alice, "LibraryConsole", "checkout", ("loaned_to", UiValue.Of("Bob")), ("checkout_time", UiValue.Of(5)));
        var loan = In(w, () => Dm.each<object>(console.checkouts).Select(k => console.checkouts[k]).OfType<datum_borrowbook>().Single());
        Assert.Equal("Bob", In(w, () => Dm.str(loan.loanedto)));
        Assert.Equal(In(w, () => Dm.str(bible.book_data.title)), In(w, () => Dm.str(loan.book_data.title)));

        // Bob takes his book
        Do(w, () => Put(customer, Next(curator)));
        w.Run(Second / 2);
        PickUp(w, bob, customer, bible);
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_lawyer_pins_his_attorneys_badge_on_his_suit_and_slams_the_courtroom_table_with_an_objection()
    {
        using Crew c = Shift(19436, JOB_LAWYER);
        var (w, alice, lawyer, customer) = (c.W, c.Alice, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's lawyer (lawyer.dm): the blue suit, the briefcase in a hand, the red laser pointer and the attorney's badge in the pockets
        var suit = Assert.IsType<obj_item_clothing_under_rank_civilian_lawyer_bluesuit>(In(w, () => lawyer.w_uniform));
        Assert.IsType<obj_item_laser_pointer_red>(In(w, () => lawyer.l_store));
        var badge = Assert.IsType<obj_item_clothing_accessory_lawyers_badge>(In(w, () => lawyer.r_store));
        var briefcase = Carried<obj_item_storage_briefcase_lawyer>(w, lawyer);
        Assert.Same(lawyer, In(w, () => briefcase.loc));

        // the badge out of the pocket and onto the worn suit (_under.dm:126)
        var table = Station<obj_structure_table_wood, area_station_security_courtroom>(w);
        Do(w, () => Put(lawyer, table));
        w.Run(Second / 2);
        FreeHand(w, alice, lawyer);
        Assert.True(alice.Session.Click(Worn(badge), ClickButton.Left, ClickModifiers.None));
        w.Run(3);
        Assert.Same(badge, In(w, () => lawyer.get_active_held_item()));
        // the jumpsuit's slot is in tg's toggled part of the inventory: expanded first by its toggle
        if (!In(w, () => Dm.truthy(lawyer.hud_used.inventory_shown)))
        {
            long toggle = In(w, () => ((atom)lawyer.hud_used.screen_objects[HUD_HUMAN_TOGGLE_INVENTORY]).dm_id);
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, toggle, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
        }
        Assert.True(alice.Session.Click(Worn(suit), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        Assert.Contains(badge, In(w, () => Dm.each<object>(suit.attached_accessories).ToList()));

        // in the courtroom with Bob: a slap readied (the slap emote) and the table slammed by the right button, and the badge
        // objects for him (badges.dm: the table slam, hand_items.dm:313)
        Do(w, () => Put(customer, Next(lawyer)));
        w.Run(Second / 2);
        Assert.True(alice.Session.Emote("slap"));
        w.Run(Second / 2);
        Assert.IsType<obj_item_hand_item_slapper>(In(w, () => lawyer.get_active_held_item()));
        Assert.True(alice.Session.Click(On(table), ClickButton.Right, ClickModifiers.None));
        w.Run(Second);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("slams", StringComparison.Ordinal));
        Assert.Contains(c.BobTexts, t => t.Contains("Objection!!", StringComparison.Ordinal));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_clown_eats_his_banana_drops_the_peel_and_a_customer_slips_on_it()
    {
        using Crew c = Shift(19437, JOB_CLOWN);
        var (w, alice, clown, customer) = (c.W, c.Alice, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's clown (clown.dm): the mask and the shoes, the bike horn in a pocket, the banana and another horn in the backpack
        Assert.IsType<obj_item_clothing_mask_gas_clown_hat>(In(w, () => clown.wear_mask));
        Assert.IsType<obj_item_clothing_shoes_clown_shoes>(In(w, () => clown.shoes));
        Assert.IsType<obj_item_bikehorn>(In(w, () => clown.l_store));
        var banana = Carried<obj_item_food_grown_banana>(w, clown);

        // the banana eaten bite by bite; its peel is left in his hand (the food's trash)
        Take(w, alice, clown, banana);
        for (int i = 0; i < 10 && !In(w, () => QDELETED(banana)); i++)
            Click(w, alice, clown, 4 * Second, AimZone.Mouth);
        Assert.True(In(w, () => QDELETED(banana)), "the banana is eaten");
        var peel = Assert.IsType<obj_item_grown_bananapeel>(In(w, () => clown.get_active_held_item()));

        // dropped where he stands; he steps aside and Bob runs onto it
        alice.Session.Keybinding(KeybindingCode.DropItem);
        w.Run(3);
        turf spot = In(w, () => (turf)peel.loc);
        Do(w, () => Put(clown, Next(clown)));
        w.Run(Second / 2);
        StepOnto(w, customer, spot);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("You slipped on", StringComparison.Ordinal));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_mime_learns_the_invisible_wall_from_his_guide_to_mimery_and_conjures_one_that_stops_a_customer()
    {
        using Crew c = Shift(19438, JOB_MIME);
        var (w, alice, mime, customer) = (c.W, c.Alice, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's mime (mime.dm): the beret, the mask and the white gloves, the vow of silence, the guide to mimery in the backpack
        Assert.IsType<obj_item_clothing_head_beret_frenchberet>(In(w, () => mime.head));
        Assert.IsType<obj_item_clothing_mask_gas_mime>(In(w, () => mime.wear_mask));
        Assert.Contains(In(w, () => Dm.each<object>(mime.actions).ToList()), a => a is datum_action_cooldown_spell_vow_of_silence);
        var guide = Carried<obj_item_book_granter_action_spell_mime_mimery>(w, mime);

        // read: the guide's radial of the three routines, the invisible wall picked; the guide is gone
        Take(w, alice, mime, guide);
        alice.Session.Keybinding(KeybindingCode.ActivateInhand);
        w.Run(Second / 2);
        RadialMenuMessage menu = alice.Session.Replica.TopRadial;
        Assert.NotNull(menu);
        int slice = menu.Elements.FindIndex(e => e.Name == "Invisible Wall");
        Assert.True(slice >= 0, "no wall: " + string.Join(", ", menu.Elements.Select(e => e.Name)));
        Assert.True(alice.Session.RadialPick(menu.MenuId, slice + 1));
        w.Run(Second);
        Assert.True(In(w, () => QDELETED(guide)), "the guide disappears");
        var wall = In(w, () => Dm.each<object>(mime.actions).OfType<datum_action_cooldown_spell_conjure_invisible_wall>().Single());

        // the wall conjured by its button on the HUD where he stands (invisible_wall.dm: summon_radius 0), Bob watching
        Do(w, () => Put(customer, Next(mime)));
        w.Run(Second / 2);
        long button = In(w, () => ((atom)wall.viewers[mime.hud_used]).dm_id);
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, button, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        turf spot = In(w, () => (turf)mime.loc);
        Assert.Contains(In(w, () => Dm.each_cast<atom>(spot.contents).ToList()), a => a is obj_effect_forcefield_mime);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("as if a wall is in front of", StringComparison.Ordinal));

        // the mime steps out of it, and Bob cannot walk through
        Do(w, () => Put(mime, Next(mime)));
        w.Run(Second / 2);
        StepOnto(w, customer, spot);
        Assert.NotSame(spot, In(w, () => customer.loc));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_psychologist_gives_a_patient_a_happiness_pill_from_his_bottle_and_it_dissolves_in_the_patient()
    {
        using Crew c = Shift(19439, JOB_PSYCHOLOGIST);
        var (w, alice, psychologist, customer) = (c.W, c.Alice, c.Worker, c.Customer);
        int bootRuntimes = w.World.RuntimeErrorCount;
        // tg's psychologist (psychologist.dm): the clipboard in a hand, five pill bottles in the medical backpack
        var clipboard = Carried<obj_item_clipboard>(w, psychologist);
        Assert.Same(psychologist, In(w, () => clipboard.loc));
        var bottle = Carried<obj_item_storage_pill_bottle_happinesspsych>(w, psychologist);
        Assert.Equal(5, In(w, () => Dm.each_cast<atom>(psychologist.get_all_contents()).Count(a => a is obj_item_storage_pill_bottle)));

        // the clipboard set down, the bottle out of the backpack and a pill out of the bottle into the other hand
        if (In(w, () => psychologist.get_active_held_item()) != clipboard)
        {
            alice.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
        }
        alice.Session.Keybinding(KeybindingCode.DropItem);
        w.Run(3);
        Take(w, alice, psychologist, bottle);
        var pill = In(w, () => Dm.each_cast<atom>(bottle.contents).OfType<obj_item_reagent_containers_applicator_pill_happinesspsych>().First());
        alice.Session.Keybinding(KeybindingCode.SwapHands);
        w.Run(3);
        Assert.True(alice.Session.InventoryMove(pill.dm_id, InventoryTarget.Hand, index: In(w, () => (int)Dm.num(psychologist.active_hand_index))));
        w.Run(Second / 2);
        Assert.Same(pill, In(w, () => psychologist.get_active_held_item()));

        // fed to Bob (applicator.dm:43, the forced swallow after a delay), and dissolved in his stomach
        Do(w, () => Put(customer, Next(psychologist)));
        w.Run(Second / 2);
        Click(w, alice, customer, 4 * Second, AimZone.Mouth);
        output.WriteLine("Bob: " + string.Join(" | ", c.BobTexts.TakeLast(3)));
        Assert.Contains(c.BobTexts, t => t.Contains("forces you to swallow", StringComparison.Ordinal));
        var blood = In(w, () => (datum_reagents)customer.reagents);
        for (int i = 0; i < 30 && !In(w, () => Dm.truthy(blood.has_reagent(typeof(datum_reagent_drug_happiness)))); i++)
            w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(blood.has_reagent(typeof(datum_reagent_drug_happiness)))), "the happiness is in Bob");
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
