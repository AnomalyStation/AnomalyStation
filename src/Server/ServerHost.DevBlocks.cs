using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;

namespace Anomaly.Server;

// The dev menu's drawing of the blocks of tiles the world keeps (protocol version 147): a client asks for those round a tile with ActionKind.DevBlockProbe
// while it draws them. As the gas probe, it works only with DEV_COMMANDS on or for an admin with tg's debug right, reads the world and changes nothing, so a replay skips it.
public sealed partial class ServerHost
{
    private void ApplyDevBlockProbe(Session s, in QueuedCommand command)
    {
        if (_replay || s.Connection == null || s.State != SessionState.Joined) return;
        if (command.TurfZ < 1 || command.TurfZ > MapView.Levels(World)) return;
        var report = new DevBlockReport { Middle = BlockAt.Of(command.TurfX, command.TurfY, command.TurfZ) };
        foreach (MapView.KeptBlock block in MapView.BlocksRound(World, report.Middle, Limits.DevBlockRadius, Limits.DevBlockLevels))
        {
            DevBlockKind kind = block.IsWhole ? DevBlockKind.Whole : !block.IsKept ? DevBlockKind.Passing : block.Built > 0 ? DevBlockKind.Built : DevBlockKind.Rim;
            report.Blocks.Add(new DevBlock(block.At, kind, block.Tiles, block.Built));
        }
        while (s.ControlOutbox.Count >= Session.ControlOutboxCap) s.ControlOutbox.Dequeue();
        s.ControlOutbox.Enqueue(Codec.Encode(report));
    }
}
