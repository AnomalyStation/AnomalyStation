using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Render;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The left and the right click reach tg as the button the player pressed, through a real server and the client's own click (PlaySession.Click),
/// on things where tg gives the two different jobs: a secure locker (attack_hand_secondary, closets.dm:1146: the right click toggles its lock; the
/// left click opens it), a table (tg's right click flips it, tables_racks.dm:277; here neither click does, only the radial's Flip, DV503), and
/// a vending machine (the left click opens its tgui window).
/// </summary>
public class RadialClickButtonsGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static ClickTarget On(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    private static void Click(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom a, ClickButton button, int ticks = Second)
    {
        Assert.True(p.Session.Click(On(a), button, ClickModifiers.None));
        w.Run(ticks);
    }

    private static T Beside<T>(RealHeadlessWorld w, mob me, float dir) where T : atom
        => In(w, () => Dm.@new<T>(get_step(me, dir)));

    [Fact]
    public void A_secure_locker_takes_the_right_click_as_its_lock_and_the_left_click_as_opening()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5311, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        mob me = w.MobOf(p);
        var locker = Beside<obj_structure_closet_secure_closet>(w, me, Dm.EAST);
        In(w, () => { locker.req_access = null; return 0; }); // anyone may work its lock
        w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(locker.locked)));

        Click(w, p, locker, ClickButton.Right);
        Assert.False(In(w, () => Dm.truthy(locker.locked)), "the right click unlocks it");
        Assert.False(In(w, () => Dm.truthy(locker.opened)), "and does not open it");

        Click(w, p, locker, ClickButton.Left);
        Assert.True(In(w, () => Dm.truthy(locker.opened)), "the left click opens it");
        Assert.False(In(w, () => Dm.truthy(locker.locked)));
    }

    private static List<RadialEntry> TableEntries(RealHeadlessWorld w, RealHeadlessWorld.Player player, obj_structure_table table)
    {
        ClickTarget target = On(table);
        var answers = new List<ContextHintsMessage>();
        player.Client.ContextHintsReceived += answers.Add;
        try
        {
            player.Session.Rehover();
            Assert.True(player.Session.Hover(target, w.Now));
            w.Run(Second);
        }
        finally
        {
            player.Client.ContextHintsReceived -= answers.Add;
        }
        ContextHintsMessage answer = answers.LastOrDefault(h => KeyChips.AnswerFor(h, target) != null);
        Assert.NotNull(answer);
        return RadialModel.Build(answer, 0, targetIsEntity: true);
    }

    private static void PickTableAction(RealHeadlessWorld.Player player, obj_structure_table table, List<RadialEntry> entries, string label, bool asList)
    {
        RadialEntry offered = Assert.Single(entries, e => e.Label is "Flip" or "Flip upright");
        Assert.Equal(label, offered.Label);
        Assert.Equal(RadialKind.Extra, offered.Kind);

        var menu = new RadialModel();
        RadialEntry choice;
        if (asList)
        {
            menu.OpenSticky(entries, asList: true);
            int index = entries.IndexOf(offered);
            var layout = ItemListLayout.Place(menu.Entries, 320, 160, 1280, 720, 1, first: index);
            int row = index - layout.First;
            float rowCenter = layout.Bounds.Top + (row + 1.5f) * layout.RowHeight; // the list reserves its first row for the title
            menu.AimList(layout, layout.Bounds.Left + 10, rowCenter);
            Assert.Equal(RadialOutcome.Choice, menu.PickSticky(PlayAction.PrimaryClick, out choice));
        }
        else
        {
            menu.Press(0);
            Assert.True(menu.Update(RadialModel.HoldSeconds));
            menu.SetEntries(entries);
            Assert.True(menu.AimAtLabel(label));
            Assert.Equal(RadialOutcome.Choice, menu.Release(RadialModel.HoldSeconds, out choice));
        }
        Assert.Equal(offered, choice);
        Assert.True(player.Session.ContextPick(On(table), choice.Label));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_tables_offered_flip_and_reverse_run_after_the_delay(bool withWrench)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5312, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        mob me = w.MobOf(p);
        In(w, () =>
        {
            foreach (obj_item held in new[] { me.get_item_for_held_index(1) as obj_item, me.get_item_for_held_index(2) as obj_item })
                if (held != null)
                    qdel(held);
            if (withWrench)
                Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_active_hand(Dm.@new<obj_item_wrench>(me.loc)))));
            ((mob_living)me).set_combat_mode(Dm.FALSE);
            return 0;
        });
        var table = Beside<obj_structure_table>(w, me, Dm.EAST);
        w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(table.can_flip)));

        if (!withWrench)
        {
            Click(w, p, table, ClickButton.Left, 4 * Second);
            Assert.False(In(w, () => Dm.truthy(table.is_flipped)), "a bare left click does not flip it");
            Click(w, p, table, ClickButton.Right, 8 * Second);
            Assert.False(In(w, () => Dm.truthy(table.is_flipped)), "DV503 leaves the table upright after a bare right click");
        }

        List<RadialEntry> upright = TableEntries(w, p, table);
        Assert.Contains(upright, e => e.Label == "Climb" && e.Kind == RadialKind.DropSelf);
        PickTableAction(p, table, upright, "Flip", asList: withWrench);
        w.Run(Second);
        Assert.False(In(w, () => Dm.truthy(table.is_flipped)), "the flip still takes time");
        w.Run(7 * Second);
        Assert.True(In(w, () => Dm.truthy(table.is_flipped)));

        if (!withWrench)
        {
            Click(w, p, table, ClickButton.Right, 8 * Second);
            Assert.True(In(w, () => Dm.truthy(table.is_flipped)), "a bare right click leaves a flipped table on its side");
        }
        List<RadialEntry> flipped = TableEntries(w, p, table);
        PickTableAction(p, table, flipped, "Flip upright", asList: withWrench);
        w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(table.is_flipped)), "the reverse flip still takes time");
        w.Run(7 * Second);
        Assert.False(In(w, () => Dm.truthy(table.is_flipped)));

        if (withWrench)
        {
            RadialEntry deconstruct = Assert.Single(TableEntries(w, p, table), e => e.Label == "Deconstruct");
            Assert.Equal(RadialKind.Hint, deconstruct.Kind);
            Assert.Equal(ClickButton.Right, deconstruct.Button);
            Assert.Equal(ClickModifiers.None, deconstruct.Modifiers);
            Assert.True(p.Session.Click(On(table), deconstruct.Button, deconstruct.Modifiers));
            w.Run(8 * Second);
            Assert.True(In(w, () => QDELETED(table)));
        }
        else
        {
            RadialEntry stale = Assert.Single(flipped, e => e.Label == "Flip upright");
            Assert.True(p.Session.ContextPick(On(table), stale.Label));
            w.Run(8 * Second);
            Assert.False(In(w, () => Dm.truthy(table.is_flipped)), "the server rechecks a stale choice against the current state");
        }
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    // The client's ReplicaTables (godot/scripts/Render, not in this test project): the replica's tables for the compositor.
    private sealed class Tables(ReplicaWorld replica) : IAppearanceSource
    {
        public bool TryGetAppearance(TableRef reference, out AppearanceEntry entry) => replica.TryGetAppearance(reference, out entry);
        public string ResolveString(TableRef reference) => replica.ResolveString(reference);
        public string ResolveResource(TableRef reference) => replica.ResolveResource(reference);
    }

    // Small sheets of one state each. The held sheet's picture is read when the test opens the gate.
    private sealed class GatedSheets(string held) : IIconFiles
    {
        public readonly ManualResetEventSlim Gate = new(false);
        private readonly MemoryIconFiles _files = new();

        public void Add(string sheet, string state)
        {
            _files.Text(System.IO.Path.ChangeExtension(sheet, ".json"), "{\"version\":\"4.0\",\"width\":4,\"height\":4,\"sheetWidth\":4,\"sheetHeight\":4,\"states\":[{\"name\":\""
                + state + "\",\"dirs\":1,\"frames\":1,\"delays\":null,\"loop\":0,\"rewind\":false,\"movement\":false,\"hotspot\":null,\"first\":0,\"rects\":[[0,0,4,4]]}]}");
            _files.Files[System.IO.Path.ChangeExtension(sheet, ".png")] = PngEncoder.Encode(Raster.Solid(4, 4, 0xFF0000FF), 6, 8, 0, false);
        }

        public bool TryRead(string relativePath, out byte[] bytes)
        {
            if (relativePath == System.IO.Path.ChangeExtension(held, ".png"))
                Gate.Wait(TimeSpan.FromSeconds(10));
            return _files.TryRead(relativePath, out bytes);
        }
    }

    /// <summary>
    /// A table flipped for the first time changes to a sheet the client has not read yet. MapRenderer keeps the upright table drawn until it is in;
    /// it drew nothing from then on, while the table could still be aimed at. Another sheet that lands first does not end the wait.
    /// </summary>
    [Fact]
    public void A_table_flipped_for_the_first_time_stays_drawn_on_the_client_while_its_sheet_loads()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5317, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        var table = Beside<obj_structure_table>(w, w.MobOf(p), Dm.EAST);
        w.Run(Second);
        ReplicaWorld replica = p.Session.Replica;
        var tables = new Tables(replica);
        (TableRef Look, string Sheet, string State) Shown()
        {
            Assert.True(replica.TryGet(table.dm_id, out ReplicaEntity seen));
            Assert.True(replica.TryGetAppearance(seen.State.Appearance, out AppearanceEntry entry));
            return (seen.State.Appearance, replica.ResolveResource(entry.Icon), replica.ResolveString(entry.IconState));
        }
        var upright = Shown();

        PickTableAction(p, table, TableEntries(w, p, table), "Flip", asList: false);
        w.Run(8 * Second);
        Assert.True(In(w, () => Dm.truthy(table.is_flipped)));
        var flipped = Shown();
        Assert.Equal("icons/obj/flipped_tables.dmi", flipped.Sheet);
        Assert.NotEqual(upright.Sheet, flipped.Sheet);
        ModelCatalog catalog = ModelCatalog.Parse(System.IO.File.ReadAllText(ModelCatalog.Locate()));
        Assert.NotNull(catalog.Find(upright.Sheet, upright.State));
        Assert.EndsWith("_flipped", catalog.Find(flipped.Sheet, flipped.State)?.Id);
        Assert.True(replica.TryGet(table.dm_id, out ReplicaEntity entity));
        Assert.Equal(RenderKind.Table, PropKinds.Classify(entity.TypePath, flipped.State));

        var sheets = new GatedSheets(flipped.Sheet);
        sheets.Add(flipped.Sheet, flipped.State);
        sheets.Add("icons/obj/another.dmi", "another");
        var compositor = new AppearanceCompositor(new IconLibrary(sheets) { Background = true });
        Assert.True(StaticPropRule.KeepsOldLook(drawn: true, byModel: true, piece: true));
        Assert.True(compositor.IsLoading(tables, flipped.Look), "the upright table stays on screen");

        compositor.Library.Prefetch("icons/obj/another.dmi");
        PumpUntil(compositor.Library, loads: 1);
        Assert.True(compositor.IsLoading(tables, flipped.Look), "still upright: the sheet that landed is another one");

        sheets.Gate.Set();
        PumpUntil(compositor.Library, loads: 2);
        Assert.False(compositor.IsLoading(tables, flipped.Look));
        Assert.True(compositor.TryCompose(tables, flipped.Look, ByondDir.South, 0, out _), "the flipped table is drawn");

        static void PumpUntil(IconLibrary library, int loads)
        {
            for (int i = 0; i < 1000 && library.CompletedLoads < loads; i++)
            {
                library.Pump();
                Thread.Sleep(5);
            }
            Assert.Equal(loads, library.CompletedLoads);
        }
    }

    [Fact]
    public void A_rolling_table_and_an_unreachable_table_have_no_flip_action()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5316, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player player = w.Join("Alice");
        mob me = w.MobOf(player);
        var rolling = Beside<obj_structure_table_rolling>(w, me, Dm.EAST);
        var distant = In(w, () => Dm.@new<obj_structure_table>(get_step(get_step(me, Dm.WEST), Dm.WEST)));
        w.Run(Second);

        foreach (obj_structure_table table in new obj_structure_table[] { rolling, distant })
        {
            Assert.DoesNotContain(TableEntries(w, player, table), e => e.Label is "Flip" or "Flip upright");
            Assert.True(player.Session.ContextPick(On(table), "Flip"));
            w.Run(8 * Second);
            Assert.False(In(w, () => Dm.truthy(table.is_flipped)));
        }
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    // microwave.dm:510 ui_interact: with ingredients in it tg shows its radial (eject, cook, charge) and acts only on the pick
    [Fact]
    public void A_loaded_microwave_shows_its_radial_on_the_left_click_and_on_E_and_waits_for_the_pick()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5314, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        mob me = w.MobOf(p);
        var oven = Beside<obj_machinery_microwave>(w, me, Dm.EAST);
        obj_item food = In(w, () =>
        {
            oven.machine_stat = 0; // powered whatever the rig's area
            var item = Dm.@new<obj_item_stack_sheet_mineral_plasma>(oven);
            Dm.append(ref oven.ingredients, item);
            return (obj_item)item;
        });
        w.Run(Second);

        foreach (bool key in new[] { false, true })
        {
            if (key)
                Assert.True(p.Session.Interact(On(oven)));
            else
                Assert.True(p.Session.Click(On(oven), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            RadialMenuMessage menu = p.Session.Replica.TopRadial;
            Assert.NotNull(menu);
            string[] names = menu.Elements.Select(e => e.Name).ToArray();
            Assert.Contains("eject", names);
            Assert.Contains("cook", names);
            w.Run(3 * Second); // nothing is picked for the player
            Assert.Same(menu, p.Session.Replica.TopRadial);
            Assert.Same(oven, In(w, () => food.loc));
            Assert.False(In(w, () => Dm.truthy(oven.operating)));
            if (!key)
            {
                Assert.True(p.Session.RadialPick(menu.MenuId, 0)); // the centre: tg's close button, nothing done
                w.Run(Second);
                Assert.Null(p.Session.Replica.TopRadial);
                Assert.Same(oven, In(w, () => food.loc));
                continue;
            }
            Assert.True(p.Session.RadialPick(menu.MenuId, Array.IndexOf(names, "eject") + 1));
            w.Run(Second);
            Assert.NotSame(oven, In(w, () => food.loc));
        }
    }

    // buckling.dm attack_hand: an empty hand on a chair with someone buckled unbuckles them (user_unbuckle_mob)
    [Fact]
    public void A_left_click_on_a_chair_unbuckles_who_sits_in_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5315, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        RealHeadlessWorld.Player q = w.Join("Bob");
        mob me = w.MobOf(p);
        var him = (mob_living)w.MobOf(q);
        var chair = Beside<obj_structure_chair>(w, me, Dm.EAST);
        In(w, () =>
        {
            foreach (obj_item held in new[] { me.get_item_for_held_index(1) as obj_item, me.get_item_for_held_index(2) as obj_item })
                if (held != null)
                    qdel(held);
            Waiting.NoSleep(him.forceMove(chair.loc));
            Assert.True(Dm.truthy(Waiting.NoSleep(chair.buckle_mob(him, force: Dm.TRUE))));
            return 0;
        });
        w.Run(Second);
        Assert.Same(chair, In(w, () => him.buckled));

        Click(w, p, chair, ClickButton.Left);
        Assert.Null(In(w, () => him.buckled));
    }

    [Fact]
    public void A_vending_machine_opens_its_tgui_window_on_the_left_click()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5313, TimeoutSteps = 8000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        mob me = w.MobOf(p);
        var vendor = Beside<obj_machinery_vending_snack>(w, me, Dm.EAST);
        In(w, () => { vendor.machine_stat = 0; return 0; }); // powered whatever the rig's area
        w.Run(Second);
        Assert.Empty(p.Session.Replica.UiWindows.Tgui());

        Click(w, p, vendor, ClickButton.Left);
        UiWindowState window = Assert.Single(p.Session.Replica.UiWindows.Tgui());
        Assert.Equal("Vending", window.Interface);
        Assert.Equal(2, window.Status); // interactive: the window takes the player's clicks
    }
}
