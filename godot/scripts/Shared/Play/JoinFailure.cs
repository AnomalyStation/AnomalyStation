using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary>
/// The failure panel's words for a connection that failed or ended: a short title, one plain sentence of what to do, the server's own words as the
/// detail line (for bug reports), and whether trying again can help.
/// </summary>
/// <param name="Title">"Couldn't connect" or "Connection lost".</param>
/// <param name="Text">What happened, in a player's words, and what to do.</param>
/// <param name="Detail">The connection's own reason, as the log has it.</param>
/// <param name="CanRetry">False when the same try fails the same way (another version, a ban, no login): the panel then offers only Exit (the launcher's start) or Back.</param>
public readonly record struct JoinFailure(string Title, string Text, string Detail, bool CanRetry)
{
    /// <param name="code">The server's reason code; <see cref="DisconnectReason.None"/> for a drop or a server that never answered.</param>
    /// <param name="reason">The connection's reason in words (<see cref="IWorldFeed.CloseReason"/>).</param>
    /// <param name="duringGame">True when the connection ended after the game had started.</param>
    public static JoinFailure Of(DisconnectReason code, string reason, bool duringGame)
    {
        string title = duringGame ? "Connection lost" : "Couldn't connect";
        (string text, bool retry) = code switch
        {
            DisconnectReason.ServerFull => ("The server is full. Try again in a few minutes.", true),
            DisconnectReason.WrongVersion => ("This server runs another version of the game. Join it from the launcher, which gets the right version.", false),
            DisconnectReason.NotReady => ("The server is still starting. Try again in a minute.", true),
            DisconnectReason.NameInUse => ("Someone is already playing under your name on this server.", true),
            DisconnectReason.BadToken => ("The server didn't recognise your character. Try again.", true),
            DisconnectReason.InvalidName => ("The server didn't accept this name.", false),
            DisconnectReason.BadHello => ("The server didn't accept this game's request to join.", false),
            DisconnectReason.Kicked => ("You were kicked from the server.", true),
            DisconnectReason.Flooding or DisconnectReason.ProtocolViolation => ("The server closed the connection: the game sent too much at once.", true),
            DisconnectReason.ServerShutdown => ("The server is shutting down. Try again when it is back.", true),
            DisconnectReason.Replaced => ("You joined this server from another window or computer.", true),
            DisconnectReason.Banned => ("You are banned from this server.", false),
            DisconnectReason.LoginRequired => ("This server needs a login from the launcher. Start the game from the launcher and pick this server there.", false),
            _ when duringGame => ("The connection to the server was lost.", true),
            _ => ("The server didn't answer. It may be offline or restarting.", true),
        };
        string detail = string.IsNullOrWhiteSpace(reason) ? string.Empty : char.ToUpperInvariant(reason.Trim()[0]) + reason.Trim().Substring(1);
        return new JoinFailure(title, text, detail, retry);
    }
}
