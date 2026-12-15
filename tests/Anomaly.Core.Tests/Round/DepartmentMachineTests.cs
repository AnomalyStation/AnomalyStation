using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Gaps;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Round;

/// <summary>
/// The department machines in a booted toy room with a player: the kitchen's dish drive (dish_drive.dm) and its board's switches,
/// the Sheet-meister 2000 (sheetifier.dm), the bluespace scrubber and its gas receiver (bluespace_scrubber.dm), and the DNA vault's
/// board, which needs a free 3x3 block (machine_circuitboards.dm:39).
/// </summary>
public class DepartmentMachineTests
{
    private static string Diag(Feed feed, AudioRoom r) => "chat: " + string.Join(" | ", feed.Chat.Select(c => c.Html)) + " runtimes: " + string.Join("\n", r.Room.RuntimeText);

    private static List<string> OverlayStates(AudioRoom r, atom a) => r.In(() => Dm.each(a.overlays).Select(o => o is IDmAppearance x ? x.icon_state : Dm.str(o)).ToList());

    private static bool Heard(AudioRoom r, string file) => r.Sounds.Heard.Any(s => (s.File ?? "").EndsWith(file, StringComparison.Ordinal));

    [Fact]
    public void The_dish_drive_pulls_dishes_in_and_beams_its_trash_into_the_disposal_bin()
    {
        var r = new AudioRoom(13, 9, seed: 19320);
        Feed feed = Listen(r);
        var bob = r.Join(4, 6, "Bob");
        var drive = Place<obj_machinery_dish_drive>(r, 6, 4);
        var bin = Place<obj_machinery_disposal_bin>(r, 10, 4);
        r.In(() =>
        {
            Assert.False(InertSeam.IsInert(drive));
            Assert.Equal(1f, drive.suck_distance); // the board's tier 1 servo: dishes within 3 tiles (dish_drive.dm:105)
        });
        var plate = Place<obj_item_plate>(r, 7, 4);  // adjacent: beamed up at once
        var shard = Place<obj_item_shard>(r, 6, 7);  // three tiles away: pulled a step closer each tick, then beamed up

        r.Step(12 * Second);
        r.In(() =>
        {
            Assert.Same(drive, plate.loc);
            Assert.Same(bin, shard.loc); // the shard is trash: beamed on into the bin, the plate stays
            Assert.Equal(1f, LAZYLEN(drive.dish_drive_contents));
            Assert.True(drive.time_since_dishes > world.time); // the minute's cooldown started
        });
        Assert.True(feed.Any("beams up"), Diag(feed, r));
        Assert.True(feed.Any("stored item into the nearby"), Diag(feed, r));
        Assert.True(Heard(r, "pshoom.ogg"));

        var examined = r.In(() => string.Join("\n", Dm.each(Waiting.NoSleep(drive.examine(bob)) as DmList).Select(Dm.str)));
        Assert.Contains("It contains 1 plate.", examined);

        // a hand takes the last dish out; empty, an alt-click only says so
        r.In(() => Waiting.NoSleep(drive.attack_hand(bob)));
        r.In(() => Assert.Contains(Dm.each(bob.held_items).Cast<object>(), o => ReferenceEquals(o, plate)));
        Assert.True(feed.Any("balloon: plate taken") || feed.Any("taken"), Diag(feed, r));
        r.In(() => Assert.Equal(CLICK_ACTION_SUCCESS, Waiting.NoSleep(drive.click_alt(bob))));
        Assert.True(feed.Any("is empty!"), Diag(feed, r));

        // open for maintenance: the open-panel sprite
        r.In(() =>
        {
            drive.panel_open = TRUE;
            Waiting.NoSleep(drive.update_icon_state());
            Assert.Equal("synthesizer-o", Dm.str(drive.icon_state));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_dish_drive_board_switches_off_the_suction_and_the_transmission()
    {
        var r = new AudioRoom(13, 9, seed: 19321);
        Feed feed = Listen(r);
        var bob = r.Join(4, 6, "Bob");
        var drive = Place<obj_machinery_dish_drive>(r, 6, 4);
        var board = r.In(() => Dm.locate<obj_item_circuitboard_machine_dish_drive>(drive.component_parts));
        Assert.NotNull(board);

        r.In(() =>
        {
            Waiting.NoSleep(board.attack_self(bob));
            Assert.Equal(CLICK_ACTION_SUCCESS, Waiting.NoSleep(board.click_alt(bob)));
            Assert.Equal(0f, board.suction);
            Assert.Equal(0f, board.transmit);
            var examined = string.Join("\n", Dm.each(Waiting.NoSleep(board.examine(bob)) as DmList).Select(Dm.str));
            Assert.Contains("Its suction function is disabled.", examined);
            Assert.Contains("Its disposal auto-transmit function is disabled.", examined);
            Waiting.NoSleep(drive.RefreshParts());
            Assert.Equal(0f, drive.suction_enabled);
            Assert.Equal(0f, drive.transmit_enabled);
        });
        Assert.True(feed.Any("You disable the board's suction function."), Diag(feed, r));
        Assert.True(feed.Any("You disable the board's automatic disposal transmission."), Diag(feed, r));

        var plate = Place<obj_item_plate>(r, 7, 4);
        r.Step(6 * Second);
        r.In(() => Assert.NotSame(drive, plate.loc)); // no suction: the plate stays on the floor
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_sheetifier_turns_meat_into_meat_sheets()
    {
        var r = new AudioRoom(13, 9, seed: 19322);
        Feed feed = Listen(r);
        var bob = r.Join(4, 4, "Bob");
        var sheetifier = Place<obj_machinery_sheetifier>(r, 5, 4);
        r.In(() =>
        {
            Assert.False(InertSeam.IsInert(sheetifier));
            Assert.Equal("base_machine", Dm.str(sheetifier.icon_state));
        });
        Assert.Contains("buttons_on", OverlayStates(r, sheetifier));

        var meat = Place<obj_item_food_meat_slab>(r, 4, 4);
        r.In(() => Waiting.NoSleep(bob.put_in_hands(meat)));
        // a right click inserts a material item that is not a stack (material_container.dm:496)
        r.Command(() => ClientSeam.Click(bob.client, sheetifier, "icon-x=16;icon-y=16;right=1;button=right"));
        r.Step(2);
        r.In(() =>
        {
            Assert.True(QDELETED(meat) || meat.loc != bob, "the meat went in");
            Assert.Equal(1f, sheetifier.busy_processing);
            Assert.Equal("base_machine_processing", Dm.str(sheetifier.icon_state));
        });
        Assert.Contains("processing", OverlayStates(r, sheetifier));

        r.Step(7 * Second);
        r.In(() =>
        {
            Assert.Equal(0f, sheetifier.busy_processing);
            Assert.Equal("base_machine", Dm.str(sheetifier.icon_state));
        });
        Assert.DoesNotContain("processing", OverlayStates(r, sheetifier));
        Assert.NotEmpty(r.In(() => Around<obj_item_stack_sheet_meat>(sheetifier)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_linked_receiver_pulls_the_scrubbed_gas_out_of_the_bluespace_scrubber()
    {
        var r = new AudioRoom(13, 9, seed: 19323);
        Feed feed = Listen(r);
        var bob = r.Join(4, 4, "Bob");
        var scrubber = Place<obj_machinery_portable_atmospherics_scrubber_bluespace>(r, 6, 4);
        var receiver = Place<obj_machinery_portable_atmospherics_gas_receiver>(r, 10, 6);
        var tool = Place<obj_item_multitool>(r, 4, 4);
        r.In(() =>
        {
            Assert.False(InertSeam.IsInert(scrubber));
            Assert.False(InertSeam.IsInert(receiver));
            scrubber.air_contents.adjust_gas(typeof(datum_gas_plasma), 20);
            scrubber.air_contents.adjust_gas(typeof(datum_gas_oxygen), 5);
            scrubber.air_contents.temperature = T20C;

            // the scrubber needs a receiver in the buffer first
            Assert.Equal(ITEM_INTERACT_BLOCKING, Waiting.NoSleep(scrubber.multitool_act(bob, tool)));
            Assert.Equal(ITEM_INTERACT_SUCCESS, Waiting.NoSleep(receiver.multitool_act(bob, tool)));
            Assert.Equal(ITEM_INTERACT_SUCCESS, Waiting.NoSleep(scrubber.multitool_act(bob, tool)));
            Assert.Same(receiver, scrubber.target);
            Assert.True(Dm.@in(scrubber, receiver.senders));
            Assert.Equal(CLICK_ACTION_SUCCESS, Waiting.NoSleep(receiver.click_alt(bob)));
            Assert.Equal(1f, receiver.on);
            Assert.Equal("bluespace_gas_receiver_1", Dm.str(receiver.icon_state));
        });
        Assert.True(feed.Any("Invalid buffer."), Diag(feed, r));
        Assert.True(feed.Any("balloon: saved to multitool buffer"), Diag(feed, r));
        Assert.True(feed.Any("You successfully link"), Diag(feed, r));

        r.Step(4 * Second);
        r.In(() =>
        {
            Assert.True(Dm.num(receiver.air_contents.moles[typeof(datum_gas_plasma)]) > 19, "the plasma reached the receiver");
            Assert.True(Dm.num(scrubber.air_contents.moles[typeof(datum_gas_plasma)]) < 1, "and left the scrubber");
            Assert.Equal(5f, Dm.num(scrubber.air_contents.moles[typeof(datum_gas_oxygen)]), 2); // oxygen is not scrubbed: it stays
        });

        // wirecutters drop every link; a deleted receiver drops its scrubbers' links too
        var cutters = Place<obj_item_wirecutters>(r, 4, 4);
        r.In(() =>
        {
            Assert.Equal(ITEM_INTERACT_SUCCESS, Waiting.NoSleep(receiver.wirecutter_act(bob, cutters)));
            Assert.Null(scrubber.target);
            Assert.Equal(0, receiver.senders.len);
            Waiting.NoSleep(scrubber.multitool_act(bob, tool));
            Assert.Same(receiver, scrubber.target);
            qdel(receiver);
            Assert.Null(scrubber.target);
        });
        Assert.True(feed.Any("All scrubbers has been disconnected from receiver."), Diag(feed, r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_dna_vault_board_needs_a_free_three_by_three_block()
    {
        var r = new AudioRoom(13, 9, seed: 19324);
        Feed feed = Listen(r);
        var bob = r.Join(4, 6, "Bob");
        var board = Place<obj_item_circuitboard_machine_dna_vault>(r, 4, 6);
        var open = Place<obj_structure_frame_machine>(r, 8, 6);   // x 7-9, y 4-6: all floor
        var cramped = Place<obj_structure_frame_machine>(r, 8, 3); // y 1-3: the room's wall row
        r.In(() =>
        {
            Assert.False(InertSeam.IsInert(board));
            Assert.Equal(TRUE, board.completion_requirements(open, bob));
            Assert.Equal(FALSE, board.completion_requirements(cramped, bob));
            Assert.Equal(3, Dm.each<obj_effect_temp_visual_point>(world).Count()); // a pointer on each blocked turf
        });
        r.AssertNoRuntimes();
    }
}
