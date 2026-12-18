using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The View Variables dropdown's pickers through the real server: an admin adds a mood event to their own mob (Add Mood Event,
/// living.dm:2248) and a fantasy affix to a crowbar (Add Fantasy Affix, items.dm:493), each picked from the list prompt.
/// </summary>
public sealed class ViewVariablesPickerGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-vvpick-" + Guid.NewGuid().ToString("N"));

    public ViewVariablesPickerGameplayTests()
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
        Seed = 20050, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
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

    private static UiWindowState OpenVv(RealHeadlessWorld w, RealHeadlessWorld.Player p, datum thing)
    {
        p.Session.DevCommand("admin-verb debug_variables #" + In(w, () => thing.dm_id));
        w.Run(Second / 2);
        UiWindowState vv = Vv(p, In(w, () => Dm.@ref(thing)));
        Assert.NotNull(vv);
        return vv;
    }

    // picks the list prompt's entry whose text ends with the given suffix
    private static void PickFromList(RealHeadlessWorld w, RealHeadlessWorld.Player p, string endsWith)
    {
        UiWindowState list = Window(p, "ListInputWindow");
        Assert.True(list != null, "no ListInputWindow (" + string.Join(", ", p.Session.Replica.UiWindows.Values.Select(v => v.Interface)) + ")");
        string entry = list.Merged.Get("items").Items.Select(i => i.Text).Single(t => t.EndsWith(endsWith, StringComparison.Ordinal));
        Assert.True(p.Session.UiAct(list.Window, "submit", UiValue.ObjectOf(("entry", UiValue.Of(entry)))));
        w.Run(Second / 2);
    }

    [Fact]
    public void An_admin_adds_a_mood_event_and_a_fantasy_affix_from_view_variables()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        w.Run(Second);

        // Add Mood Event on the admin's own mob: the mood event types in the list prompt
        mob_living bossMob = In(w, () => ((client)GlobalProcs.GLOB.directory["boss"]).mob as mob_living);
        Assert.NotNull(bossMob);
        UiWindowState vv = OpenVv(w, boss, bossMob);
        Assert.Contains(vv.Merged.Get("dropdown").Items, o => o.Items[1].Text == "Add Mood Event");
        Assert.True(boss.Session.UiAct(vv.Window, "option", UiValue.ObjectOf(("key", UiValue.Of(Defines.VV_HK_ADD_MOOD)))));
        w.Run(Second / 2);
        PickFromList(w, boss, "/datum/mood_event/hug");
        Assert.True(In(w, () => Dm.each(bossMob.mob_mood.mood_events).Any(k => bossMob.mob_mood.mood_events[k] is datum_mood_event_hug)));

        // Add Fantasy Affix on a crowbar: the affixes valid for it, the prefixes and suffixes under their headers
        obj_item crowbar = In(w, () => Dm.@new<obj_item_crowbar>(bossMob.loc));
        UiWindowState crowbarVv = OpenVv(w, boss, crowbar);
        Assert.Contains(crowbarVv.Merged.Get("dropdown").Items, o => o.Items[1].Text == "Add Fantasy Affix");
        Assert.True(boss.Session.UiAct(crowbarVv.Window, "option", UiValue.ObjectOf(("key", UiValue.Of(Defines.VV_HK_ADD_FANTASY_AFFIX)))));
        w.Run(Second / 2);
        Assert.Contains(Window(boss, "ListInputWindow").Merged.Get("items").Items, i => i.Text == "---SUFFIXES---");
        PickFromList(w, boss, "pyromantic");
        Assert.NotNull(In(w, () => crowbar.GetComponent(typeof(datum_component_fantasy))));
        Assert.Contains("pyromantic", In(w, () => Dm.str(crowbar.name)), StringComparison.Ordinal);
    }
}
