using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>
/// The round end's leftovers of tg's ticker (ticker.dm:355-442, :849-866) in a booted toy room: Shutdown's round-end song picked from
/// config/reboot_themes/ and sent to each player at his MIDI volume, the roundstart logout report to the admins, and the reopened job
/// slots of the crew who killed themselves early.
/// </summary>
public class RoundEndSongAndReportTests
{
    private static void Theme(AudioRoom r, string name)
        => r.In(() => DmWorldState.Of(r.World).Files.WriteText(TgStrings.RebootThemes + name, ""));

    private static void SetConfig(AudioRoom r, Type entry, object value)
        => r.In(() => ((datum_config_entry)config.entries_by_type[entry]).config_entry_value = value);

    [Fact]
    public void TheRoundEndSongIsOneOfTheThemesFolder()
    {
        var r = new AudioRoom(9, 9, seed: 19290);
        Assert.Null(r.In(() => SSticker.choose_round_end_song()));
        Theme(r, "first.ogg");
        Theme(r, "second.ogg");
        var picked = new HashSet<string>();
        for (int i = 0; i < 20; i++)
            picked.Add(r.In(() => Dm.str(SSticker.choose_round_end_song())));
        Assert.Equal(new HashSet<string> { "config/reboot_themes/first.ogg", "config/reboot_themes/second.ogg" }, picked);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ShutdownSendsTheSongToEachPlayerAtHisMidiVolume()
    {
        var r = new AudioRoom(9, 9, seed: 19291);
        Theme(r, "yeehaw.ogg");
        mob_living_carbon_human alice = r.Join(3, 3, "Alice");
        mob_living_carbon_human bob = r.Join(5, 3, "Bob");
        r.In(() =>
        {
            var midi = (datum_preference)GLOB.preference_entries[typeof(datum_preference_numeric_volume_sound_midi)];
            alice.client.prefs.write_preference(midi, 40);
            bob.client.prefs.write_preference(midi, 0);
            Waiting.NoSleep(SSticker.Shutdown());
        });

        List<HeardSound> songs = r.Sounds.Heard.Where(h => h.File == "config/reboot_themes/yeehaw.ogg").ToList();
        HeardSound song = Assert.Single(songs);
        Assert.Same(r.In(() => alice.client), song.Target);
        Assert.Equal(40f, song.Volume);
        Assert.Equal("config/reboot_themes/yeehaw.ogg", r.In(() => Dm.str(SSticker.round_end_sound)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WithoutThemesShutdownSendsNoSong()
    {
        var r = new AudioRoom(9, 9, seed: 19292);
        r.Join(3, 3, "Alice");
        r.In(() => Waiting.NoSleep(SSticker.Shutdown()));
        Assert.DoesNotContain(r.Sounds.Heard, h => h.File != null && h.File.StartsWith(TgStrings.RebootThemes, StringComparison.Ordinal));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheLogoutReportNamesTheDisconnectedAndTheGhostedCrew()
    {
        var r = new AudioRoom(11, 9, seed: 19293);
        Feed feed = Listen(r);
        mob_living_carbon_human alice = r.Join(3, 3, "Alice");
        mob_living_carbon_human carl = r.Join(5, 3, "Carl");
        mob_living_carbon_human dana = r.Join(7, 3, "Dana");
        r.In(() =>
        {
            carl.job = "Botanist";
            dana.job = "Cook";
            Dm.append(ref GLOB.admins, alice.client); // the report goes to the admins
        });
        r.Command(() => ClientSeam.Disconnect(carl.client));
        r.Step();
        r.In(() =>
        {
            // ghosted while alive and gave up the body (the ghost keeps its mind, as after tg's Do Not Resuscitate)
            ((mob_dead_observer)dana.ghostize(1)).can_reenter_corpse = 0f;
            GLOB.logout_timer_set = 6000f;
            SSticker.display_roundstart_logout_report();
        });

        string report = Assert.Single(feed.Chat, c => c.Html != null && c.Html.Contains("Roundstart logout report", StringComparison.Ordinal)).Html;
        Assert.Contains("the Botanist (<font color='#ffcc00'><b>Disconnected</b></font>)", report);
        Assert.Contains("(dana), the Cook (", report);
        Assert.Contains("Ghosted", report);
        Assert.Contains("Roundstart logout reported at: 10 minutes", report);
        Assert.DoesNotContain("(Alice)", report); // a happy connected client
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARoundstartSuicideReopensItsSlot()
    {
        var r = new AudioRoom(9, 9, seed: 19294);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(3, 3, "Bob");
        mob_living_carbon_human cap = r.Join(5, 3, "Cap");
        SetConfig(r, typeof(datum_config_entry_flag_reopen_roundstart_suicide_roles), 1);
        SetConfig(r, typeof(datum_config_entry_flag_reopen_roundstart_suicide_roles_command_report), 1);
        r.In(() =>
        {
            bob.job = JOB_BOTANIST;
            cap.job = JOB_CAPTAIN;
            ((datum_job)SSjob.get_job(JOB_BOTANIST)).current_positions = 2;
            ((datum_job)SSjob.get_job(JOB_CAPTAIN)).current_positions = 1;
            bob.add_to_mob_suicide_list();
            cap.add_to_mob_suicide_list();
            SSticker.reopen_roundstart_suicide_roles();
        });

        // the botanist's slot is free again; the captain's is not without the command positions entry
        Assert.Equal(1f, r.In(() => ((datum_job)SSjob.get_job(JOB_BOTANIST)).current_positions));
        Assert.Equal(1f, r.In(() => ((datum_job)SSjob.get_job(JOB_CAPTAIN)).current_positions));
        r.Step(2);
        Assert.True(feed.Any("A report has been downloaded and printed out at all communications consoles."), "no command report");

        SetConfig(r, typeof(datum_config_entry_flag_reopen_roundstart_suicide_roles_command_positions), 1);
        r.In(() => SSticker.reopen_roundstart_suicide_roles());
        Assert.Equal(0f, r.In(() => ((datum_job)SSjob.get_job(JOB_CAPTAIN)).current_positions));
        r.AssertNoRuntimes();
    }
}
