using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;

namespace Anomaly.Core.Tests.Interface;

/// <summary>A player's "View Admin Remarks" and "View tracked playtime" verbs (client/verbs/ooc.dm): the connect assigns them from the
/// config's flags, and the stat panel's verb list (init_verbs) carries them in tg's OOC tab.</summary>
public class OwnNotesAndPlaytimeVerbsTests
{
    [Fact]
    public void The_stat_panels_verb_list_has_the_own_notes_and_playtime_verbs_in_the_OOC_tab_when_the_config_allows_them()
    {
        var r = new AudioRoom(9, 9, seed: 20942, configure: w =>
            DmWorldState.Of(w).Files.WriteText("config/config.txt", "SEE_OWN_NOTES\nUSE_EXP_TRACKING\n"));
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");

        List<string> paths = r.In(() => VerbPaths.OfClient(bob.client).Select(v => v.Path).ToList());
        Assert.Contains("/client/proc/self_notes", paths);
        Assert.Contains("/client/proc/self_playtime", paths);
        VerbPaths.Info notes = VerbPaths.Of("/client/proc/self_notes");
        VerbPaths.Info playtime = VerbPaths.Of("/client/proc/self_playtime");
        Assert.Equal(("OOC", "View Admin Remarks"), (notes.Category, notes.Name));
        Assert.Equal(("OOC", "View tracked playtime"), (playtime.Category, playtime.Name));
        // init_verbs lists them in the OOC tab of the panel
        r.In(() => bob.client.init_verbs());
        Assert.Contains("OOC", r.In(() => Dm.each_cast<string>(bob.client.panel_tabs).ToList()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Without_the_config_flags_a_player_gets_neither_verb()
    {
        var r = new AudioRoom(9, 9, seed: 20943);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        List<string> paths = r.In(() => VerbPaths.OfClient(bob.client).Select(v => v.Path).ToList());
        Assert.DoesNotContain("/client/proc/self_notes", paths);
        Assert.DoesNotContain("/client/proc/self_playtime", paths);
        r.AssertNoRuntimes();
    }
}
