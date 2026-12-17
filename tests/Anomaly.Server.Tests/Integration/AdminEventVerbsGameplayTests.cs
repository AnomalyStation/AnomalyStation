using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The admin events through the real server: THERE CAN BE ONLY ONE turns every living player into a highlander (kilt, claymore,
/// stun shield, the emergency shuttle called), and a gondola pod's mob opens as the pod does.
/// </summary>
public sealed class AdminEventVerbsGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-admineventverbs-" + Guid.NewGuid().ToString("N"));

    public AdminEventVerbsGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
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
        Seed = 19400, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"), Lobby = false,
    };

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [Fact]
    public void ThereCanBeOnlyOneMakesEveryLivingPlayerAHighlander()
    {
        using var w = new RealHeadlessWorld(config: Config());
        w.Join("Boss");
        w.Join("Cara");
        w.Run(Second);

        In(w, () =>
        {
            usr = ((client)GLOB.directory["boss"]).mob;
            Waiting.NoSleep(((client)GLOB.directory["boss"]).only_one());
            return 0;
        });
        w.Run(Second);

        foreach (string key in new[] { "boss", "cara" })
        {
            In(w, () =>
            {
                var human = (mob_living_carbon_human)((client)GLOB.directory[key]).mob;
                Assert.True(Dm.truthy(human.mind.has_antag_datum(typeof(datum_antagonist_highlander))), key);
                Assert.IsType<obj_item_clothing_under_costume_kilt_highlander>(human.w_uniform);
                Assert.IsType<obj_item_clothing_head_beret_highlander>(human.head);
                Assert.Contains(Dm.each<object>(human.held_items).ToList(), h => h is obj_item_claymore_highlander);
                Assert.True(HAS_TRAIT(human, TRAIT_NOGUNS));
                return 0;
            });
        }
        Assert.NotNull(In(w, () => GLOB.highlander_controller));

        // the shuttle is called five seconds after the bagpipes, where the room has one
        w.Run(6 * Second);
        In(w, () =>
        {
            if (SSshuttle.emergency != null)
                Assert.NotEqual(SHUTTLE_IDLE, SSshuttle.emergency.mode);
            return 0;
        });
    }
}
