using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Play_JoinFailure;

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
        string title = duringGame ? Tx.connection_lost.Text : Tx.couldnt_connect.Text;
        (string text, bool retry) = code switch
        {
            DisconnectReason.ServerFull => (Tx.the_server_is_full_try_again_in.Text, true),
            DisconnectReason.WrongVersion => (Tx.this_server_runs_another_version_of_the.Text, false),
            DisconnectReason.NotReady => (Tx.the_server_is_still_starting_try_again.Text, true),
            DisconnectReason.NameInUse => (Tx.someone_is_already_playing_under_your_na.Text, true),
            DisconnectReason.BadToken => (Tx.the_server_didnt_recognise_your_characte.Text, true),
            DisconnectReason.InvalidName => (Tx.the_server_didnt_accept_this_name.Text, false),
            DisconnectReason.BadHello => (Tx.the_server_didnt_accept_this_games_reque.Text, false),
            DisconnectReason.Kicked => (Tx.you_were_kicked_from_the_server.Text, true),
            DisconnectReason.Flooding or DisconnectReason.ProtocolViolation => (Tx.the_server_closed_the_connection_the_gam.Text, true),
            DisconnectReason.ServerShutdown => (Tx.the_server_is_shutting_down_try_again.Text, true),
            DisconnectReason.Replaced => (Tx.you_joined_this_server_from_another_wind.Text, true),
            DisconnectReason.Banned => (Tx.you_are_banned_from_this_server.Text, false),
            DisconnectReason.LoginRequired => (Tx.this_server_needs_a_login_from_the.Text, false),
            _ when duringGame => (Tx.the_connection_to_the_server_was_lost.Text, true),
            _ => (Tx.the_server_didnt_answer_it_may_be.Text, true),
        };
        string detail = string.IsNullOrWhiteSpace(reason) ? string.Empty : char.ToUpperInvariant(reason.Trim()[0]) + reason.Trim().Substring(1);
        return new JoinFailure(title, text, detail, retry);
    }
}
