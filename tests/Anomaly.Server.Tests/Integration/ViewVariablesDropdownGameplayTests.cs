using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The types' own options in the View Variables window's dropdown, through the real server: an admin starts Deadchat Plays on a
/// crowbar and stops it again (the deadchat control component takes the option over, deadchat_control.dm:176), and deletes a space
/// vine cluster from its controller's window (Delete Vines, vine_controller.dm:49).
/// </summary>
public sealed class ViewVariablesDropdownGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-vvdrop-" + Guid.NewGuid().ToString("N"));

    public ViewVariablesDropdownGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), """
            Name = Host
            Include = EVERYTHING
            Exclude =
            Edit = EVERYTHING
            """.Replace("\r\n", "\n"));
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Boss = Host\n");
    }

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private ServerConfig Config() => new()
    {
        Seed = 20010, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"),
    };

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface)
        => p.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == @interface);

    private static UiWindowState Vv(RealHeadlessWorld.Player p, string refText)
        => p.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "ViewVariables" && v.Merged.Get("ref").Text == refText);

    private static T In<T>(RealHeadlessWorld w, Func<T> read)
    {
        using (w.World.Enter())
            return read();
    }

    private static void Choose(RealHeadlessWorld w, RealHeadlessWorld.Player p, string title, string choice)
    {
        UiWindowState alert = Window(p, "AlertModal");
        Assert.NotNull(alert);
        Assert.Equal(title, alert.Merged.Get("title").Text);
        Assert.True(p.Session.UiAct(alert.Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of(choice)))));
        w.Run(Second / 2);
    }

    [Fact]
    public void An_admin_starts_and_stops_deadchat_plays_and_deletes_vines_from_the_dropdown()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        w.Run(Second);

        mob bossMob = In(w, () => ((client)GlobalProcs.GLOB.directory["boss"]).mob);
        obj_item crowbar = In(w, () => Dm.@new<obj_item_crowbar>(bossMob.loc));
        string crowbarRef = In(w, () => Dm.@ref(crowbar));
        boss.Session.DevCommand("admin-verb debug_variables #" + In(w, () => crowbar.dm_id));
        w.Run(Second / 2);
        UiWindowState vv = Vv(boss, crowbarRef);
        Assert.NotNull(vv);
        Assert.Contains(vv.Merged.Get("dropdown").Items, o => o.Items[1].Text == "Start/Stop Deadchat Plays");

        // start: the movable's own prompt
        Assert.True(boss.Session.UiAct(vv.Window, "option", UiValue.ObjectOf(("key", UiValue.Of(Defines.VV_HK_DEADCHAT_PLAYS)))));
        w.Run(Second / 2);
        Choose(w, boss, In(w, () => Dm.text("Deadchat Plays []", crowbar)), "Allow");
        Assert.NotNull(In(w, () => crowbar.GetComponent(typeof(datum_component_deadchat_control))));

        // stop: the component answers the same option with its removal
        Assert.True(boss.Session.UiAct(vv.Window, "option", UiValue.ObjectOf(("key", UiValue.Of(Defines.VV_HK_DEADCHAT_PLAYS)))));
        w.Run(Second / 2);
        Choose(w, boss, In(w, () => Dm.text("Deadchat Plays []", crowbar)), "Remove");
        Assert.Null(In(w, () => crowbar.GetComponent(typeof(datum_component_deadchat_control))));

        // Delete Vines from the controller's window, reached by its ref
        datum_spacevine_controller master = In(w, () =>
        {
            var c = Dm.@new<datum_spacevine_controller>(Builtins.locate(bossMob.x + 3, bossMob.y, bossMob.z), Dm.list(), null, null);
            GlobalProcs.STOP_PROCESSING(GlobalProcs.SSobj, c);
            return c;
        });
        obj_structure_spacevine vine = In(w, () => Dm.each<obj_structure_spacevine>(master.vines).Single());
        string masterRef = In(w, () => Dm.@ref(master));
        Assert.True(boss.Session.UiAct(vv.Window, "vars", UiValue.ObjectOf(("ref", UiValue.Of(masterRef)))));
        w.Run(Second / 2);
        UiWindowState masterVv = Vv(boss, masterRef);
        Assert.NotNull(masterVv);
        Assert.Contains(masterVv.Merged.Get("dropdown").Items, o => o.Items[1].Text == "Delete Vines");
        Assert.True(boss.Session.UiAct(masterVv.Window, "option", UiValue.ObjectOf(("key", UiValue.Of(Defines.VV_HK_SPACEVINE_PURGE)))));
        w.Run(Second / 2);
        Choose(w, boss, "Delete Vines", "Yes");
        Assert.True(In(w, () => GlobalProcs.QDELETED(vine)));
        Assert.True(In(w, () => GlobalProcs.QDELETED(master)));
    }
}
