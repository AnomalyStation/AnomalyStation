using System.Linq;
using Anomaly.Core.Tg;
using Anomaly.Protocol;

namespace Anomaly.Server;

// Version 119: the keys the player has bound to tg's keybinding datums, queued as world input (the replay log keeps it) and kept on the
// client datum for the tutorials' key names (ClientSeam.KeyLayout).

public sealed partial class ServerHost
{
    private void ReceiveKeyLayout(Session s, ReadOnlySpan<byte> message)
    {
        if (s.State != SessionState.Joined) { Strike(s, "a command before Welcome"); return; }
        if (!Codec.TryDecode(message, out KeyLayoutMessage layout, out ProtocolError error)) { Strike(s, "a malformed KeyLayout (" + error + ")"); return; }
        if (!s.KeyLayoutBucket.Take(World.Tick)) { RateLimited(s); return; }
        // the names and keys hold no tab, newline or space (KeybindingNames), but a name may: tab splits the name from its keys, a space the keys
        string text = string.Join('\n', layout.Entries.Select(e => e.Name + '\t' + string.Join(' ', e.Keys)));
        _queue.Enqueue(new QueuedCommand(World.Tick + 1, s.Ordinal, QueuedCommand.LeaveSeq - 1, CommandKind.KeyLayout, text));
    }

    private void ApplyKeyLayout(Session s, in QueuedCommand command)
    {
        if (s?.Client == null || command.Text is not string text)
            return;
        var entries = new List<(string Name, string[] Keys)>();
        foreach (string line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Split('\t');
            if (parts.Length == 2)
                entries.Add((parts[0], parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)));
        }
        using (World.Enter())
            ClientSeam.KeyLayout(s.Client, entries);
    }
}
