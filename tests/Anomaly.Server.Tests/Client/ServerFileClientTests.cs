using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Integration;

namespace Anomaly.Server.Tests.Client;

/// <summary>
/// Protocol 119's ServerFile on a real server: a sound of the server's files that a player hears (a jukebox's uploaded track, tg's sound(file)) is sent
/// to that player once, on the Media channel, beside the sound event that names it; one that is not a sound is never sent; BYOND's ftp() (the jukebox
/// moderation's Download) sends the file to save, and only a kind the client takes.
/// </summary>
public sealed class ServerFileClientTests : IDisposable
{
    private const int Second = 20;
    private const string Track = "config/jukebox_music/sounds/real.ogg";
    private const string NotASound = "config/jukebox_music/sounds/text.ogg";
    private readonly string _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anomaly-serverfile-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { System.IO.Directory.Delete(_folder, recursive: true); }
        catch (System.IO.IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private ServerConfig Config() => new()
    {
        Seed = 20920, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        ConfigFile = System.IO.Path.Combine(_folder, "server.txt"), // the jukebox's folder is the config folder's
    };

    private static client ClientOf(string ckey) => (client)GlobalProcs.GLOB.directory[ckey];

    private static (RealHeadlessWorld.Player Pleb, byte[] Ogg) Setup(RealHeadlessWorld w)
    {
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        w.Run(4 * Second);
        byte[] ogg = OggFixture.Make();
        using (w.World.Enter())
        {
            DmWorldState.Current.Files.WriteBytes(Track, ogg);
            DmWorldState.Current.Files.WriteBytes(NotASound, "this is no sound"u8.ToArray());
        }
        return (pleb, ogg);
    }

    [Fact]
    public void An_uploaded_track_a_player_hears_is_sent_to_them_once_and_a_file_that_is_no_sound_never()
    {
        using var w = new RealHeadlessWorld(config: Config(), strict: false);
        var (pleb, ogg) = Setup(w);
        var heard = new List<string>();
        pleb.Session.Replica.SoundsReceived += events => heard.AddRange(events.Select(e => e.File));

        // the jukebox's play: sound(file(path)) on the player's mob, twice
        for (int i = 0; i < 2; i++)
        {
            using (w.World.Enter())
                ((mob)ClientOf("pleb").mob).playsound_local(null, Dm.file(Track), 50, 0f);
            w.Run(Second);
        }

        Assert.Equal(2, heard.Count(f => f == Track));
        Assert.True(pleb.Client.TryTakeServerFile(out ServerFileMessage file));
        Assert.Equal((ServerFileKind.Sound, Track), (file.Kind, file.Name));
        Assert.Equal(ogg, file.Bytes);
        Assert.False(pleb.Client.TryTakeServerFile(out _));
        Assert.Equal(1, w.Host.LiveSession("Pleb").ServerFilesSent);
        var counters = (Anomaly.Net.IChannelCounters)w.Host.LiveSession("Pleb").Connection;
        Assert.Equal(1, counters.MessagesSentOn(Anomaly.Net.Channel.Media));

        // a file of the folder that is not a sound: the event goes out (the client's wait for it runs out), the file never does
        using (w.World.Enter())
            ((mob)ClientOf("pleb").mob).playsound_local(null, Dm.file(NotASound), 50, 0f);
        w.Run(Second);
        Assert.Contains(NotASound, heard);
        Assert.False(pleb.Client.TryTakeServerFile(out _));
        Assert.Equal(1, pleb.Client.ServerFilesReceived);
    }

    [Fact]
    public void A_download_offers_the_track_to_save_and_nothing_the_client_does_not_take()
    {
        using var w = new RealHeadlessWorld(config: Config(), strict: false);
        var (pleb, ogg) = Setup(w);
        using (w.World.Enter())
        {
            DmWorldState.Current.Files.WriteText("config/jukebox_music/notes.txt", "a text file");
            client c = ClientOf("pleb");
            c.ftp(NotASound); // an .ogg that is no sound
            c.ftp("config/jukebox_music/notes.txt"); // a kind the client does not save
            c.ftp("config/jukebox_music/sounds/none.ogg"); // no such file
            c.ftp(Track);
        }
        w.Run(Second);

        Assert.True(pleb.Client.TryTakeServerFile(out ServerFileMessage file));
        Assert.Equal((ServerFileKind.Save, "real.ogg"), (file.Kind, file.Name));
        Assert.Equal(ogg, file.Bytes);
        Assert.False(pleb.Client.TryTakeServerFile(out _));
        Assert.Equal(1, w.Host.LiveSession("Pleb").ServerFilesSent);
    }
}
