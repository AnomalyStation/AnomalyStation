using Anomaly.Client.Shared;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// tg's round-end song through the real server (the loopback network): world/Reboot runs SSticker's Shutdown, which sends every player
/// one of tg's config/reboot_themes/ songs (the host names them from the tgstation clone) at his MIDI volume, before the round ends.
/// </summary>
public class RoundEndSongGameplayTests
{
    [Fact]
    public void Every_player_hears_a_round_end_song_as_the_world_reboots()
    {
        var config = new ServerConfig { Seed = 19295, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, DevCommands = true, Lobby = true };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19295, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var aliceSounds = new List<SoundEvent>();
        var bobSounds = new List<SoundEvent>();
        alice.Session.Replica.SoundsReceived += e => aliceSounds.AddRange(e);
        bob.Session.Replica.SoundsReceived += e => bobSounds.AddRange(e);
        w.Run(20);
        Assert.DoesNotContain(aliceSounds, e => e.File != null && e.File.StartsWith(TgStrings.RebootThemes, StringComparison.Ordinal));

        alice.Session.DevCommand("reboot now");
        for (int i = 0; i < 200 && w.Host.Restarts == 0; i++)
            w.Run(1);
        Assert.Equal(1, w.Host.Restarts);
        for (int i = 0; i < 20 && !(alice.Client.Phase == FeedPhase.BetweenRounds && bob.Client.Phase == FeedPhase.BetweenRounds); i++)
            w.Run(1);

        foreach (List<SoundEvent> heard in new[] { aliceSounds, bobSounds })
        {
            SoundEvent song = Assert.Single(heard, e => e.Kind == SoundKind.Play && e.File != null && e.File.StartsWith(TgStrings.RebootThemes, StringComparison.Ordinal));
            Assert.EndsWith(".ogg", song.File, StringComparison.Ordinal);
            Assert.Equal(200, song.Volume); // tg's default MIDI volume, 100 (the wire carries twice it)
            Assert.False(song.Positional);
        }
        // both heard the same song: Shutdown picks one for the round
        Assert.Equal(aliceSounds.Single(e => e.File?.StartsWith(TgStrings.RebootThemes, StringComparison.Ordinal) == true).File,
            bobSounds.Single(e => e.File?.StartsWith(TgStrings.RebootThemes, StringComparison.Ordinal) == true).File);
    }
}
