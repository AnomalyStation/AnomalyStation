using System.Text.Json;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>The admin's sound emitter (admin/sound_emitter.dm): a ghost admin's click opens the edit window, its links change the
/// emitter, and activating it plays the sound to the hearers its mode and range pick.</summary>
public class SoundEmitterTests
{
    private static AudioRoom Room(ulong seed) => new(15, 11, seed: seed, configure: w =>
    {
        IDmFileSystem files = DmWorldState.Of(w).Files;
        files.WriteText("config/admin_ranks.txt", "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
        files.WriteText("config/admins.txt", "Bob = Host\n");
    });

    private static (string Window, string Html) LastPage(AudioRoom r, mob who) => r.In(() =>
    {
        TguiOutput page = who.client.dm_tgui_output.LastOrDefault(o => o.Kind == TguiOutputKind.Browse);
        Assert.True(page != null, "no browse() page");
        using JsonDocument doc = JsonDocument.Parse(page.Json);
        return (page.WindowId, doc.RootElement.GetProperty("html").GetString());
    });

    private static mob_dead_observer Ghost(AudioRoom r, mob_living_carbon_human body)
    {
        client player = body.client;
        r.In(() => body.ghostize(TRUE));
        r.Step(2);
        return Assert.IsType<mob_dead_observer>(r.In(() => player.mob));
    }

    [Fact]
    public void An_admin_ghost_edits_the_emitter_and_plays_it_to_the_players_on_its_level()
    {
        AudioRoom r = Room(20940);
        mob_living_carbon_human bob = r.Join(3, 3, "Bob");
        mob_living_carbon_human cara = r.Join(9, 7, "Cara");
        var emitter = r.In(() => Dm.@new<obj_effect_sound_emitter>(locate(6, 5, 1)));
        mob_dead_observer ghost = Ghost(r, bob);

        // the ghost's click opens the edit window
        r.In(() => Waiting.Detach(emitter.attack_ghost(ghost)));
        r.Step(2);
        (string window, string html) = LastPage(r, ghost);
        Assert.Equal("emitter", window);
        Assert.Contains("No file chosen!", html);

        // its mode link: the list prompt's answer sets the mode (the prompt is driven through the topic's own state, so set the mode as the link does)
        r.In(() => { emitter.motus_operandi = "direct"; emitter.emitter_range = "zlevel"; emitter.sound_file = "sound/effects/adminhelp.ogg"; emitter.sound_volume = 80; });
        r.Sounds.Heard.Clear();
        r.In(() => emitter.activate(ghost));
        Assert.Contains(r.Sounds.Heard, h => ReferenceEquals(h.Target, cara) && (h.File ?? "").Contains("adminhelp", StringComparison.Ordinal) && h.Channel == CHANNEL_ADMIN);

        // radius mode: Cara, far from the emitter, hears nothing; Bob's ghost beside it does
        r.In(() => { emitter.emitter_range = "radius"; emitter.play_radius = 2; });
        r.In(() => Waiting.NoSleep(ghost.forceMove(locate(6, 6, 1))));
        r.Sounds.Heard.Clear();
        r.In(() => emitter.activate(ghost));
        Assert.DoesNotContain(r.Sounds.Heard, h => ReferenceEquals(h.Target, cara));
        Assert.Contains(r.Sounds.Heard, h => ReferenceEquals(h.Target, ghost));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_player_without_the_sound_right_only_examines_it_and_the_emitter_does_not_die_unforced()
    {
        AudioRoom r = Room(20941);
        mob_living_carbon_human cara = r.Join(9, 7, "Cara");
        var emitter = r.In(() => Dm.@new<obj_effect_sound_emitter>(locate(6, 5, 1)));
        mob_dead_observer ghost = Ghost(r, cara);

        r.Command(() => ClientSeam.Click(ghost.client, emitter, ""));
        r.Step(2);
        Assert.DoesNotContain(r.In(() => ghost.client.dm_tgui_output), o => o.Kind == TguiOutputKind.Browse && o.WindowId == "emitter");
        Assert.Equal(CLICK_ACTION_BLOCKING, r.In(() => Waiting.NoSleep(emitter.click_alt(ghost))));

        r.In(() => qdel(emitter));
        Assert.False(r.In(() => QDELETED(emitter)));
        r.In(() => qdel(emitter, force: TRUE));
        Assert.True(r.In(() => QDELETED(emitter)));
        r.AssertNoRuntimes();
    }
}
