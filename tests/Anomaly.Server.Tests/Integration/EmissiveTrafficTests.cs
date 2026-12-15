using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What tg's emissive overlays cost on the wire: a client's join on MetaStation, its public appearance table (how many entries are on the emissive
/// plane) and the bytes of its Snapshot and of its first four seconds. Each emissive twin is one more appearance entry; the movable's own blocker
/// is left out for this reason (DEVIATIONS.md DV1600).
/// </summary>
public class EmissiveTrafficTests(ITestOutputHelper output)
{
    private const int Second = 20;

    [MetaServerFact]
    public void A_join_on_MetaStation_carries_the_emissive_twins_in_its_appearance_table()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 21003, TimeoutSteps = 40000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        var transport = w.Network.CreateClient();
        long bytes = 0;
        int snapshot = 0;
        transport.Received += (_, message) =>
        {
            bytes += message.Length;
            if (Codec.TryPeekId(message, out MessageId id) && id == MessageId.Snapshot)
                snapshot = message.Length;
        };
        var client = new GameClient(transport, "127.0.0.1", w.Server.Port, "Alice");
        Assert.Equal(FeedPhase.Playing, w.Connect(client));
        w.Adopt("Alice", client);
        w.Run(4 * Second);

        IReadOnlyList<AppearanceEntry> table = client.Replica.Appearances;
        int emissive = table.Count(e => e.Plane != FloorLayers.FloatPlane && FloorLayers.TruePlane(e.Plane) == FloorLayers.EmissivePlane);
        int holding = table.Count(e => e.Overlays.Any(o => client.Replica.TryGetAppearance(o, out AppearanceEntry over)
            && over.Plane != FloorLayers.FloatPlane && FloorLayers.TruePlane(over.Plane) == FloorLayers.EmissivePlane));
        output.WriteLine($"appearance table: {table.Count} entries, {emissive} on the emissive plane, {holding} holding one; Snapshot {snapshot} bytes; first 4 s {bytes} bytes");
        Assert.True(emissive > 0, "the APCs' and the lamps' emissive twins reach the client");
    }
}
