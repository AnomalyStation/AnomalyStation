using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Battlecruiser;

/// <summary>
/// The Syndicate battlecruiser (antagonists/battlecruiser/): its team and the nuke objective, the crew's antagonist, the ghost
/// spawner's one chance per player, and the coordinates card at the communications console.
/// </summary>
public class BattlecruiserTests
{
    private static AudioRoom Room(ulong seed) => new(9, 7, seed: seed);

    [Fact]
    public void The_team_makes_the_nuke_objective_and_the_crew_gets_it_with_the_code()
    {
        var r = Room(19993);
        var bob = r.Join(4, 4, "Bob");
        var nuke = Place<obj_machinery_nuclearbomb_selfdestruct>(r, 6, 4);
        r.In(() =>
        {
            nuke.r_code = "12345";
            var team = Dm.@new<datum_team_battlecruiser>();
            team.nuke = nuke;
            team.update_objectives();
            Assert.Equal(1, Dm.length(team.objectives));
            Assert.Same(team, ((datum_objective)team.objectives[1]).team);

            Waiting.NoSleep(bob.mind.add_antag_datum(typeof(datum_antagonist_battlecruiser), team));
            var antag = (datum_antagonist_battlecruiser)bob.mind.has_antag_datum(typeof(datum_antagonist_battlecruiser));
            Assert.Same(team, antag.get_team());
            Assert.True(Dm.@in(team.objectives[1], antag.objectives));
            Assert.Contains("12345", Dm.str(antag.antag_memory));
        });
    }

    [Fact]
    public void A_player_who_already_rolled_cannot_take_another_spawner()
    {
        var r = Room(19994);
        var bob = r.Join(4, 4, "Bob");
        var spawner = Place<obj_effect_mob_spawn_ghost_role_human_syndicate_battlecruiser>(r, 6, 4);
        r.In(() =>
        {
            var team = Dm.@new<datum_team_battlecruiser>();
            spawner.antag_team = team;
            Assert.True(Dm.truthy(spawner.allow_spawn(bob, TRUE)));
            Dm.append(ref team.players_spawned, bob.ckey);
            Assert.False(Dm.truthy(spawner.allow_spawn(bob, TRUE)));
        });
    }

    [Fact]
    public void The_card_only_works_on_the_communications_console_and_only_once()
    {
        var r = Room(19995);
        var bob = r.Join(4, 4, "Bob");
        var console = Place<obj_machinery_computer_communications>(r, 6, 4);
        var other = Place<obj_machinery_computer_security>(r, 2, 4);
        var card = r.In(() => Dm.@new<obj_item_card_emag_battlecruiser>(locate(4, 4, 1)));
        r.In(() =>
        {
            Assert.False(Dm.truthy(card.can_emag(other, bob)));
            Assert.True(Dm.truthy(card.can_emag(console, bob)));
            // a crew member who is not a traitor is refused and the card stays whole
            Assert.False(Dm.truthy(Waiting.NoSleep(console.emag_act(bob, card))));
            Assert.Equal(0f, card.used);
            Waiting.NoSleep(bob.mind.add_antag_datum(typeof(datum_antagonist_traitor)));
            Assert.True(Dm.truthy(Waiting.NoSleep(console.emag_act(bob, card))));
            Assert.Equal(1f, card.used);
            Assert.False(Dm.truthy(card.can_emag(console, bob)));
            card.used = 0;
            // the call is already out
            Assert.False(Dm.truthy(Waiting.NoSleep(console.emag_act(bob, card))));
        });
    }
}
