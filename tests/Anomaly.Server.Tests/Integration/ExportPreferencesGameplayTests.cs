using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Integration;

/// <summary>tg's Export Preferences verb (code/modules/client/verbs/ooc.dm, json_savefile.dm:90) on a real server: the confirmation, the cooldown, then the file offered to the player's client to save.</summary>
public sealed class ExportPreferencesGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-exportprefs-" + Guid.NewGuid().ToString("N"));

    public ExportPreferencesGameplayTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void Choose(RealHeadlessWorld w, RealHeadlessWorld.Player p, string choice)
    {
        UiWindowState window = p.Session.Replica.UiWindows.Values.FirstOrDefault(v => v.Interface == "AlertModal");
        Assert.True(window != null, "no AlertModal window");
        Assert.True(p.Session.UiAct(window.Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of(choice)))));
        w.Run(Second / 2);
    }

    [Fact]
    public void The_verb_offers_the_preferences_file_after_a_yes_and_waits_out_its_cooldown()
    {
        var config = new ServerConfig
        {
            Seed = 20950, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
            DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"), Lobby = false,
        };
        using var w = new RealHeadlessWorld(config: config);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(4 * Second);

        // Cancel: nothing is sent
        alice.Session.RunVerb("export-preferences");
        w.Run(Second);
        Choose(w, alice, "Cancel");
        Assert.False(alice.Client.TryTakeServerFile(out _));

        alice.Session.RunVerb("export-preferences");
        w.Run(Second);
        Choose(w, alice, "Yes");
        w.Run(Second);

        Assert.True(alice.Client.TryTakeServerFile(out ServerFileMessage file));
        Assert.Equal(ServerFileKind.Save, file.Kind);
        Assert.Matches(@"^alice_preferences_[A-Za-z]{3}_\d\d_\d{4}_\d\d-\d\d-\d\d\.json$", file.Name.ToLowerInvariant());
        string text = System.Text.Encoding.UTF8.GetString(file.Bytes);
        Assert.StartsWith("{", text.TrimStart());

        // the cooldown (10 seconds by default) answers with an alert and no second file
        alice.Session.RunVerb("export-preferences");
        w.Run(Second);
        Assert.Contains(alice.Session.Replica.UiWindows.Values, v => v.Interface == "AlertModal");
        Assert.False(alice.Client.TryTakeServerFile(out _));
    }
}
