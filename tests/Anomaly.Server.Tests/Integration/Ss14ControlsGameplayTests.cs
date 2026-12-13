using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV1083 to DV1085 and DV697, DV723 through a real server and headless clients: a left click with a tool falls back to the target's right-click act
/// for the player on the SS14 faithful preset only; the world interact key opens a storage where it lies (a matchbox, a donut box, a pill bottle, a
/// toolbox), also with a full hand; the use-in-hand key opens a held donut box that has something in it and still folds an empty one; the donut box's lid
/// follows its panel; a right click or an Alt+click with an empty hand takes the first donut or the first match.
/// </summary>
public class Ss14ControlsGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // Alice at (12, 10) with empty hands and no clothing worth naming, on the given control preset (the SS14 faithful one unless said); her tile is where things lie
    private static (RealHeadlessWorld W, RealHeadlessWorld.Player Alice, mob_living_carbon_human Me) Room(ulong seed, ControlPreset preset = ControlPreset.Ss14)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        In(w, () =>
        {
            foreach (obj_item item in new[] { me.get_item_for_held_index(1) as obj_item, me.get_item_for_held_index(2) as obj_item })
                if (item != null)
                    qdel(item);
            Waiting.NoSleep(me.forceMove(locate(12, 10, 1)));
            return 0;
        });
        w.Run(2 * Second);
        alice.Session.Options.LoadControlPreset(preset);
        return (w, alice, me);
    }

    private static T Make<T>(RealHeadlessWorld w, atom where) where T : obj_item
    {
        T made = In(w, () => Dm.@new<T>(where));
        w.Run(2);
        return made;
    }

    private static T Hold<T>(RealHeadlessWorld w, mob_living_carbon_human who) where T : obj_item
    {
        T item = In(w, () =>
        {
            T made = Dm.@new<T>(who.loc);
            Waiting.NoSleep(who.put_in_hands(made));
            return made;
        });
        w.Run(Second / 2);
        Assert.True(In(w, () => who.get_active_held_item() == item), "the item is in the active hand");
        return item;
    }

    private static ClickTarget Entity(atom thing) => new(TargetKind.Entity, thing.dm_id, 0, 0, 0, 16, 16);

    private static bool Shows(RealHeadlessWorld w, obj_item box, mob who) => In(w, () => who.active_storage == box.atom_storage);

    private static bool Lid(RealHeadlessWorld w, obj_item_storage_fancy_donut_box box) => In(w, () => box.open_status == FANCY_CONTAINER_OPEN);

    private static int Count(RealHeadlessWorld w, obj_item box) => In(w, () => (int)box.contents.len);

    // Read the actual screen button and items as ContainerWindow does, including sending GameScene's close feedback.
    private static StorageWindowChange Present(RealHeadlessWorld w, PlaySession session, HeldStorageView view, long held,
        bool inventory = false, long compact = 0)
    {
        var window = new ContainerLayout(HudGroup.Storage);
        window.Rebuild(session.Replica.ScreenGroup(HudGroup.Storage), session.Replica);
        long close = window.Cells.FirstOrDefault(c => c.Role == ContainerCellRole.Close).EntryId;
        long listed = InventoryRules.ListedStorage(window.Cells.Where(c => c.Role == ContainerCellRole.Item).Select(c => c.EntryId),
            session.Storages.Storages, view.EmptyTarget(session.Storages, held));
        var change = view.Update(session.Storages, held, HeldStorageView.Enabled(session.Options, true), inventory, compact, listed, close, w.Now);
        change.SendClose(session);
        return change;
    }

    [Theory]
    [InlineData(ContainerView.Compact, true, true)]
    [InlineData(ContainerView.Inventory, true, false)]
    [InlineData(ContainerView.Compact, false, false)]
    public void HeldMedkitZOpensClosesAndReopensItsOwnView(ContainerView mode, bool room, bool expectCompact)
    {
        var (w, alice, me) = Room(7515);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            var kit = Hold<obj_item_storage_medkit_surgery>(w, me);
            var view = new HeldStorageView();
            var session = alice.Session;
            long id = kit.dm_id;
            Assert.True(Count(w, kit) > 0);
            Assert.Equal(default, view.Use(session, id, false, true, false, 0, w.Now));
            w.Run(Second);
            Assert.Equal(new StorageWindowChange(Open: id), Present(w, session, view, id));
            bool compact = CompactContainer.Opens(mode, id, false, true, room, session.Storages.Storages, session.Hotbar);
            Assert.Equal(expectCompact, compact);
            bool inventory = !compact && TabInventory.InventoryEvent(false, false, true).Inventory;
            long panel = compact ? id : 0;
            w.Run(Second);
            Assert.True(Shows(w, kit, me));
            Assert.Equal(default, Present(w, session, view, id, inventory, panel));

            var close = view.Use(session, id, false, true, inventory, panel, w.Now);
            Assert.Equal(id, close.Dismiss);
            Assert.NotEqual(0, close.Close);
            Assert.Equal(0, close.Open);
            close.SendClose(session);
            Assert.Equal(default, Present(w, session, view, id)); // old window still in the replica
            w.Run(Second);
            Assert.False(Shows(w, kit, me));
            Assert.Equal(default, Present(w, session, view, id));

            Assert.Equal(default, view.Use(session, id, false, true, false, 0, w.Now));
            w.Run(Second);
            Assert.Equal(new StorageWindowChange(Open: id), Present(w, session, view, id));
            w.Run(Second);
            Assert.True(Shows(w, kit, me));
            if (compact)
            {
                // The player opens inventory over Compact before resizing or switching to full containers.
                Assert.Equal(default, Present(w, session, view, id, inventory: true, compact: id));
                Assert.False(view.TransferCompact(id, inventoryShown: true));
                Assert.Equal(default, view.Use(session, id, false, true, true, 0, w.Now));
                w.Run(Second);
                Assert.Equal(default, Present(w, session, view, id, inventory: true));
                Assert.True(Shows(w, kit, me));

                var dismissed = Present(w, session, view, id);
                Assert.NotEqual(0, dismissed.Close);
                Assert.Equal(0, dismissed.Dismiss);
                Assert.Equal(default, Present(w, session, view, id));
                w.Run(Second);
                Assert.False(Shows(w, kit, me));
            }
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HeldDonutBoxLidAndContentsStayOpenUntilTheViewCloses(bool alternate)
    {
        var (w, alice, me) = Room(7516);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            var box = Hold<obj_item_storage_fancy_donut_box>(w, me);
            In(w, () => { box.set_lid(false); return 0; });
            var session = alice.Session;
            var view = new HeldStorageView();
            long id = box.dm_id;
            Assert.Equal(default, view.Use(session, id, alternate, true, false, 0, w.Now));
            w.Run(Second);
            Assert.Equal(new StorageWindowChange(Open: id), Present(w, session, view, id));
            w.Run(Second);
            Assert.True(Shows(w, box, me) && Lid(w, box));
            var panel = StorageColumn.Panels(session.Storages.Storages).Single(p => p.Storage == id);
            long donut = panel.Cells.First(c => c.Entity != 0).Entity;
            int free = In(w, () => Dm.num(me.active_hand_index) == 1 ? 2 : 1);
            Assert.True(session.InventoryMove(donut, InventoryTarget.Hand, index: free));
            w.Run(Second);
            Assert.True(In(w, () => me.get_item_for_held_index(free) is obj_item_food_donut taken && taken.dm_id == donut));
            Assert.Equal(default, Present(w, session, view, id, compact: id)); // contents refresh replaces tg's close button
            w.Run(Second);
            Assert.True(Shows(w, box, me) && Lid(w, box));

            // Esc dismissed the compact panel. The actual screen click goes out once and cannot re-open the inventory.
            var dismissed = Present(w, session, view, id);
            Assert.NotEqual(0, dismissed.Close);
            Assert.Equal(0, dismissed.Open);
            Assert.Equal(default, Present(w, session, view, id));
            w.Run(Second);
            Assert.False(Shows(w, box, me) || Lid(w, box));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void ClosingAHeldBoxViewLeavesTheLidOpenForTheOtherViewer()
    {
        var (w, alice, me) = Room(7517);
        using (w)
        {
            var bob = w.Join("Bob");
            var other = (mob_living_carbon_human)w.MobOf(bob);
            var box = Hold<obj_item_storage_fancy_donut_box>(w, me);
            var view = new HeldStorageView();
            long id = box.dm_id;
            Assert.Equal(default, view.Use(alice.Session, id, false, true, false, 0, w.Now));
            w.Run(Second);
            Assert.Equal(new StorageWindowChange(Open: id), Present(w, alice.Session, view, id));
            // Set up a concurrent viewer directly to isolate last-viewer handling from reaching another player's hand.
            In(w, () => Waiting.NoSleep(box.atom_storage.show_contents(other)));
            Assert.True(Shows(w, box, other));
            var dismissed = Present(w, alice.Session, view, id);
            Assert.NotEqual(0, dismissed.Close);
            w.Run(Second);
            Assert.False(Shows(w, box, me));
            Assert.True(Shows(w, box, other) && Lid(w, box));
            In(w, () => box.atom_storage.hide_contents(other));
            Assert.False(Lid(w, box));
        }
    }

    // empty the active hand without a drop animation or a do-after
    private static void EmptyHands(RealHeadlessWorld w, mob_living_carbon_human who)
    {
        In(w, () =>
        {
            if (who.get_active_held_item() is obj_item held)
                qdel(held);
            return 0;
        });
        w.Run(2);
    }

    [Fact]
    public void SpaceCannotArmThrowInSs14AndReleasingItStillClearsAHoldFromAnotherPreset()
    {
        var (w, alice, me) = Room(7514);
        using (w)
        {
            var pen = Hold<obj_item_pen>(w, me);
            void Key(KeybindingCode code, bool up, float expected)
            {
                alice.Session.Keybinding(code, up);
                w.Run(4);
                Assert.Equal(expected, In(w, () => Dm.num(me.throw_mode)));
                Assert.Same(pen, In(w, () => me.get_active_held_item()));
            }

            // The first action after loading the preset must already see it. A level key release cannot cancel an explicit hold.
            Key(KeybindingCode.ZLevelUp, false, THROW_MODE_DISABLED);
            Key(KeybindingCode.HoldThrowMode, false, THROW_MODE_HOLD);
            Key(KeybindingCode.ZLevelUp, true, THROW_MODE_HOLD);
            Key(KeybindingCode.HoldThrowMode, true, THROW_MODE_DISABLED);
            foreach (ControlPreset preset in new[] { ControlPreset.Default, ControlPreset.ClassicTg })
            {
                alice.Session.Options.LoadControlPreset(preset);
                Key(KeybindingCode.ZLevelUp, false, THROW_MODE_HOLD);
                alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);
                Key(KeybindingCode.ZLevelUp, true, THROW_MODE_DISABLED);
            }

            Assert.True(alice.Session.Throw(new ClickTarget(TargetKind.Turf, 0, 14, 10, 1, 16, 16), null));
            w.Run(Second);
            Assert.NotSame(pen, In(w, () => me.get_active_held_item()));
        }
    }

    [Theory]
    [InlineData(ControlPreset.Default)]
    [InlineData(ControlPreset.Ss14)]
    public void The_interact_key_opens_a_storage_where_it_lies_also_with_a_full_hand(ControlPreset preset)
    {
        var (w, alice, me) = Room(7501, preset);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            var matches = Make<obj_item_storage_box_matches>(w, me.loc);
            var donuts = Make<obj_item_storage_fancy_donut_box>(w, me.loc);
            var pills = Make<obj_item_storage_pill_bottle>(w, me.loc);
            var toolbox = Make<obj_item_storage_toolbox_mechanical>(w, me.loc);
            In(w, () => { Dm.@new<obj_item_pen>(pills); return 0; });
            w.Run(2);

            foreach (obj_item storage in new obj_item[] { matches, donuts, pills, toolbox })
            {
                In(w, () => { me.active_storage?.hide_contents(me); return 0; });
                w.Run(2);
                Assert.True(alice.Session.Interact(Entity(storage)));
                w.Run(Second);
                Assert.True(Shows(w, storage, me), storage.GetType().Name + " opened where it lies");
                Assert.True(In(w, () => storage.loc is turf), storage.GetType().Name + " stayed on the floor");
            }

            // a full hand does not stop it: tg's pick-up would drop the item held
            In(w, () => { me.active_storage?.hide_contents(me); return 0; });
            var pen = Hold<obj_item_pen>(w, me);
            Assert.True(alice.Session.Interact(Entity(donuts)));
            w.Run(Second);
            Assert.True(Shows(w, donuts, me));
            Assert.True(In(w, () => me.get_active_held_item() == pen && donuts.loc is turf));

            // an item with no storage still waits for an empty hand, as before
            var loose = Make<obj_item_screwdriver>(w, me.loc);
            Assert.True(alice.Session.Interact(Entity(loose)));
            w.Run(Second);
            Assert.True(In(w, () => loose.loc is turf));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void The_use_in_hand_key_opens_a_held_donut_box_with_a_donut_and_folds_an_empty_one_and_the_lid_follows_the_panel()
    {
        var (w, alice, me) = Room(7502);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            var box = Hold<obj_item_storage_fancy_donut_box>(w, me);
            Assert.True(Count(w, box) > 0);
            Assert.True(Lid(w, box)); // tg's box starts with its lid open

            alice.Session.RunVerb(PlayOptions.UseHeldVerb);
            w.Run(Second);
            Assert.True(Shows(w, box, me), "Z opened its panel");
            Assert.True(Lid(w, box), "the panel is open, the lid is open");

            In(w, () => { box.atom_storage.hide_contents(me); return 0; });
            w.Run(2);
            Assert.False(Lid(w, box), "the panel is shut, the lid is shut");
            In(w, () => Waiting.NoSleep(box.atom_storage.open_storage(me)));
            w.Run(2);
            Assert.True(Lid(w, box), "the panel opened again, the lid with it");

            // a donut taken out of a shut-lid box shows the lid open again (tg's Exited); the lid and the panel never disagree
            In(w, () => { box.atom_storage.hide_contents(me); return 0; });
            Assert.False(Lid(w, box));
            In(w, () => { qdel(Dm.each<obj_item>(box.contents).First()); return 0; });
            w.Run(2);
            Assert.True(Lid(w, box));

            // tg's use in hand with the option off (the lid flip) keeps the two together as well: the lid is open with no panel (a donut left), so
            // the first press shuts the lid, the second opens lid and panel, the third shuts both
            In(w, () => { me.active_storage?.hide_contents(me); return 0; });
            w.Run(2);
            Assert.True(Lid(w, box) || !Shows(w, box, me));
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(Second);
            Assert.False(Lid(w, box) || Shows(w, box, me), "tg's Z: the lid shuts");
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(Second);
            Assert.True(Shows(w, box, me) && Lid(w, box), "tg's Z again: lid and panel open");
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(Second);
            Assert.False(Shows(w, box, me) || Lid(w, box), "tg's Z once more: lid and panel shut");

            // an empty box still folds
            In(w, () => { foreach (obj_item donut in Dm.each<obj_item>(box.contents).ToList()) qdel(donut); return 0; });
            w.Run(2);
            alice.Session.RunVerb(PlayOptions.UseHeldVerb);
            w.Run(Second);
            Assert.True(In(w, () => QDELETED(box) && me.get_active_held_item() is obj_item_stack_sheet_cardboard));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(ControlPreset.Default)]
    [InlineData(ControlPreset.ClassicTg)]
    public void AFullDonutBoxKeepsItsLidFlipWhenLeavingSs14EvenWithUseInHandEnabled(ControlPreset preset)
    {
        var (w, alice, me) = Room(7515);
        using (w)
        {
            var box = Hold<obj_item_storage_fancy_donut_box>(w, me);
            alice.Session.RunVerb(PlayOptions.UseHeldVerb);
            w.Run(Second);
            Assert.True(Shows(w, box, me));
            In(w, () => box.atom_storage.hide_contents(me));
            Assert.False(Lid(w, box));

            alice.Session.Options.LoadControlPreset(preset);
            alice.Session.Options.UseInHandOnSelf = true;
            alice.Session.RunVerb(PlayOptions.UseHeldVerb);
            w.Run(Second);
            Assert.True(Lid(w, box));
            Assert.False(Shows(w, box, me));
        }
    }

    [Fact]
    public void A_right_click_or_an_alt_click_with_an_empty_hand_takes_the_first_donut_or_match()
    {
        var (w, alice, me) = Room(7503);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            var donuts = Make<obj_item_storage_fancy_donut_box>(w, me.loc);
            var matches = Make<obj_item_storage_box_matches>(w, me.loc);
            int matchesBefore = Count(w, matches);
            Assert.True(matchesBefore > 2);
            int donutsBefore = Count(w, donuts);
            Assert.True(donutsBefore > 1);

            Assert.True(alice.Session.Click(Entity(donuts), ClickButton.Right, ClickModifiers.None));
            w.Run(Second);
            Assert.True(In(w, () => me.get_active_held_item() is obj_item_food_donut), "the right click put a donut in her hand");
            Assert.Equal(donutsBefore - 1, Count(w, donuts));
            Assert.False(Shows(w, donuts, me), "it took one and opened nothing");

            EmptyHands(w, me);
            Assert.True(alice.Session.Click(Entity(donuts), ClickButton.Left, ClickModifiers.Alt));
            w.Run(Second);
            Assert.True(In(w, () => me.get_active_held_item() is obj_item_food_donut), "the Alt+click too");
            Assert.Equal(donutsBefore - 2, Count(w, donuts));

            EmptyHands(w, me);
            Assert.True(alice.Session.Click(Entity(matches), ClickButton.Right, ClickModifiers.None));
            w.Run(Second);
            Assert.True(In(w, () => me.get_active_held_item() is obj_item_match), "a match from the matchbox");
            Assert.Equal(matchesBefore - 1, Count(w, matches));
            EmptyHands(w, me);
            Assert.True(alice.Session.Click(Entity(matches), ClickButton.Left, ClickModifiers.Alt));
            w.Run(Second);
            Assert.True(In(w, () => me.get_active_held_item() is obj_item_match));
            Assert.Equal(matchesBefore - 2, Count(w, matches));

            EmptyHands(w, me);
            // with something in the hand a right click opens the panel, as before; and the world interact key and a click on a held box open, not draw
            var pen = Hold<obj_item_pen>(w, me);
            Assert.True(alice.Session.Click(Entity(donuts), ClickButton.Right, ClickModifiers.None));
            w.Run(Second);
            Assert.True(Shows(w, donuts, me), "a full hand opens it");
            Assert.Equal(donutsBefore - 2, Count(w, donuts));
            In(w, () => { donuts.atom_storage.hide_contents(me); qdel(pen); return 0; });
            w.Run(2);
            Assert.True(alice.Session.Interact(Entity(donuts)));
            w.Run(Second);
            Assert.True(Shows(w, donuts, me), "E opens it");
            Assert.Equal(donutsBefore - 2, Count(w, donuts));

            // an empty box opens when asked to draw
            In(w, () => { donuts.atom_storage.hide_contents(me); foreach (obj_item d in Dm.each<obj_item>(donuts.contents).ToList()) qdel(d); return 0; });
            w.Run(2);
            EmptyHands(w, me);
            Assert.True(alice.Session.Click(Entity(donuts), ClickButton.Right, ClickModifiers.None));
            w.Run(Second);
            Assert.True(Shows(w, donuts, me));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    // DV1084 and DV1085 are the SS14 faithful preset's: on the others a right click or an Alt+click opens the panel, and the lid is tg's own
    [Theory]
    [InlineData(ControlPreset.Default)]
    [InlineData(ControlPreset.ClassicTg)]
    public void The_lid_and_the_quick_draw_are_off_outside_the_ss14_faithful_preset(ControlPreset preset)
    {
        var (w, alice, me) = Room(7510 + (ulong)preset, preset);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            var donuts = Make<obj_item_storage_fancy_donut_box>(w, me.loc);
            var matches = Make<obj_item_storage_box_matches>(w, me.loc);
            int donutsBefore = Count(w, donuts), matchesBefore = Count(w, matches);

            foreach ((obj_item box, ClickButton button, ClickModifiers modifiers) in new (obj_item, ClickButton, ClickModifiers)[]
            {
                (donuts, ClickButton.Right, ClickModifiers.None), (donuts, ClickButton.Left, ClickModifiers.Alt),
                (matches, ClickButton.Right, ClickModifiers.None), (matches, ClickButton.Left, ClickModifiers.Alt),
            })
            {
                In(w, () => { me.active_storage?.hide_contents(me); return 0; });
                w.Run(2);
                Assert.True(alice.Session.Click(Entity(box), button, modifiers));
                w.Run(Second);
                Assert.True(Shows(w, box, me), $"{box.GetType().Name} {button} {modifiers}: tg's click opens the panel");
                Assert.True(In(w, () => me.get_active_held_item() == null), "and takes nothing out");
            }
            Assert.Equal(donutsBefore, Count(w, donuts));
            Assert.Equal(matchesBefore, Count(w, matches));

            // the lid is tg's own: a shut lid stays shut when the panel opens, an open one stays open when it shuts
            In(w, () => { me.active_storage?.hide_contents(me); donuts.open_status = FANCY_CONTAINER_CLOSED; donuts.update_appearance(); return 0; });
            w.Run(2);
            In(w, () => Waiting.NoSleep(donuts.atom_storage.open_storage(me)));
            w.Run(2);
            Assert.True(Shows(w, donuts, me));
            Assert.False(Lid(w, donuts), "the panel opened, the lid stayed shut");
            In(w, () => { donuts.open_status = FANCY_CONTAINER_OPEN; donuts.update_appearance(); donuts.atom_storage.hide_contents(me); return 0; });
            w.Run(2);
            Assert.True(Lid(w, donuts), "the panel shut, the lid stayed open");
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void A_left_click_with_a_tool_falls_back_to_the_right_click_act_for_the_ss14_faithful_player_only()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7504, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        var other = (mob_living_carbon_human)w.MobOf(bob);
        obj_structure_grille hers = null, his = null;
        In(w, () =>
        {
            foreach (mob_living_carbon_human who in new[] { me, other })
                foreach (obj_item item in new[] { who.get_item_for_held_index(1) as obj_item, who.get_item_for_held_index(2) as obj_item })
                    if (item != null)
                        qdel(item);
            Waiting.NoSleep(me.forceMove(locate(12, 10, 1)));
            Waiting.NoSleep(other.forceMove(locate(16, 10, 1)));
            hers = Dm.@new<obj_structure_grille>(locate(11, 10, 1));
            his = Dm.@new<obj_structure_grille>(locate(17, 10, 1));
            return 0;
        });
        w.Run(2 * Second);
        int runtimes = w.World.RuntimeErrorCount;
        Hold<obj_item_wirecutters>(w, me);
        Hold<obj_item_wirecutters>(w, other);
        alice.Session.Options.LoadControlPreset(ControlPreset.Ss14);

        // Bob, on the default preset, left clicks his grille: tg's click does nothing to it; Alice's left click cuts hers, as a right click would
        Assert.True(bob.Session.Click(Entity(his), ClickButton.Left, ClickModifiers.None));
        Assert.True(alice.Session.Click(Entity(hers), ClickButton.Left, ClickModifiers.None));
        w.Run(2 * Second);
        Assert.False(In(w, () => QDELETED(his)), "the default preset keeps tg's left click");
        Assert.True(In(w, () => QDELETED(hers)), "SS14 faithful: the left click cut the grille");

        // the switch is the player's preset, and goes back with it
        In(w, () => { hers = Dm.@new<obj_structure_grille>(locate(11, 10, 1)); return 0; });
        w.Run(2);
        alice.Session.Options.LoadControlPreset(ControlPreset.Default);
        Assert.True(alice.Session.Click(Entity(hers), ClickButton.Left, ClickModifiers.None));
        w.Run(2 * Second);
        Assert.False(In(w, () => QDELETED(hers)));

        // a right click still cuts, on any preset (tg's own)
        Assert.True(bob.Session.Click(Entity(his), ClickButton.Right, ClickModifiers.None));
        w.Run(2 * Second);
        Assert.True(In(w, () => QDELETED(his)));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
