using System.Globalization;
using System.Linq;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server;

// Version 123 (DV1726): a drag in the Tab inventory began on an item; the world reads where it fits (CarriedStorages.FitsOf, tg's checks without
// side effects) and the answer goes to that client after the tick.

public sealed partial class ServerHost
{
    private void ReceiveInventoryFitsAsk(Session s, ReadOnlySpan<byte> message)
    {
        if (s.State != SessionState.Joined) { Strike(s, "a command before Welcome"); return; }
        if (!Codec.TryDecode(message, out InventoryFitsAskMessage ask, out ProtocolError error)) { Strike(s, "a malformed InventoryFitsAsk (" + error + ")"); return; }
        if (!s.InventoryFitsAskBucket.Take(World.Tick)) { RateLimited(s); return; }
        _queue.Enqueue(new QueuedCommand(World.Tick + 1, s.Ordinal, QueuedCommand.LeaveSeq - 1, CommandKind.InventoryFits, ask.Item.ToString(CultureInfo.InvariantCulture)));
    }

    private void ApplyInventoryFitsAsk(Session s, in QueuedCommand command)
    {
        if (s?.Client?.mob is not mob_living_carbon_human user || !long.TryParse(command.Text, NumberStyles.None, CultureInfo.InvariantCulture, out long item))
            return;
        ItemFits fits;
        using (World.Enter())
            fits = CarriedStorages.FitsOf(user, item);
        s.PendingFits = new InventoryFitsMessage
        {
            Item = item,
            Slots = fits.Slots & InventorySlots.Worn,
            Hands = fits.Hands,
            Storages = fits.Storages.Take(Limits.MaxStorageEntries).ToArray(),
            StripWindow = fits.StripWindow <= Limits.MaxUiWindows ? fits.StripWindow : 0,
            StripKeys = fits.StripWindow <= Limits.MaxUiWindows
                ? fits.StripKeys.Where(k => System.Text.Encoding.UTF8.GetByteCount(k) <= Limits.MaxFitsStripKeyBytes).Take(Limits.MaxFitsStripKeys).ToArray()
                : Array.Empty<string>(),
        };
    }

    private void SendInventoryFits(Session s)
    {
        if (s.PendingFits is not InventoryFitsMessage fits)
            return;
        s.PendingFits = null;
        Send(s, Channel.State, Codec.Encode(fits));
    }
}
