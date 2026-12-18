using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>tg's Map Export verb (code/modules/admin/verbs/map_export.dm) as a Debug admin uses it on a real server: the prompts, then the file, offered to the admin's client to save.</summary>
public sealed class AdminMapExportGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-mapexport-" + Guid.NewGuid().ToString("N"));

    public AdminMapExportGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), "Name = Debugger\nInclude = DEBUG\nExclude =\nEdit =\n\nName = Moderator\nInclude = ADMIN\nExclude =\nEdit =\n");
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Dbg = Debugger\nMod = Moderator\n");
    }

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface) => p.Session.Replica.UiWindows.Values.FirstOrDefault(v => v.Interface == @interface);

    private static void Submit(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, UiValue entry)
    {
        UiWindowState window = Window(p, @interface);
        Assert.True(window != null, "no " + @interface + " window");
        Assert.True(p.Session.UiAct(window.Window, "submit", UiValue.ObjectOf(("entry", entry))));
        w.Run(Second / 2);
    }

    private static void Choose(RealHeadlessWorld w, RealHeadlessWorld.Player p, string choice)
    {
        UiWindowState window = Window(p, "AlertModal");
        Assert.True(window != null, "no AlertModal window");
        Assert.True(p.Session.UiAct(window.Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of(choice)))));
        w.Run(Second / 2);
    }

    [Fact]
    public void A_debug_admin_exports_a_room_and_the_file_holds_its_objects()
    {
        var config = new ServerConfig
        {
            Seed = 19343, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
            DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"), Lobby = false,
        };
        using var w = new RealHeadlessWorld(config: config);
        RealHeadlessWorld.Player dbg = w.Join("Dbg");
        RealHeadlessWorld.Player mod = w.Join("Mod");
        w.Run(4 * Second);

        // the horn stands where the admin is, so the area around them holds it
        (int x, int y, int z) = ((int, int, int))(0, 0, 0);
        using (w.World.Enter())
        {
            mob me = w.MobOf(dbg);
            (x, y, z) = ((int)me.x, (int)me.y, (int)me.z);
            Dm.@new<obj_item_bikehorn>(get_turf(me));
        }

        // a moderator has no Debug right: the verb is refused before it asks anything
        mod.Session.DevCommand("admin-verb map_export");
        w.Run(Second);
        Assert.Null(Window(mod, "NumberInputModal"));

        dbg.Session.DevCommand("admin-verb map_export");
        w.Run(Second);
        foreach (int number in new[] { z, x - 1, y - 1, x + 1, y + 1 })
            Submit(w, dbg, "NumberInputModal", UiValue.Of(number));
        Submit(w, dbg, "TextInputModal", UiValue.Of("my_room"));
        Choose(w, dbg, "Yes");
        w.Run(Second);

        string text;
        using (w.World.Enter())
            text = DmWorldState.Current.Files.ReadText("data/my_room.as3dmap");
        Assert.NotNull(text);
        Assert.StartsWith("anomaly-map 1", text);
        Assert.Contains("size 3 3 1", text);
        Assert.Contains("/obj/item/bikehorn", text);

        // tg's ftp: the file goes to the admin's client, which offers it through the player's own save dialog
        Assert.True(dbg.Client.TryTakeServerFile(out ServerFileMessage file));
        Assert.Equal((ServerFileKind.Save, "my_room.as3dmap"), (file.Kind, file.Name));
        Assert.Equal(text, System.Text.Encoding.UTF8.GetString(file.Bytes));
        Assert.False(mod.Client.TryTakeServerFile(out _));
    }
}
