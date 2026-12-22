using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A monkey's pull through the real server in a small room (no map), issue 117: an admin's possess (the dev console's
/// <c>possess</c>) puts the player into Pun Pun, the monkey; the player ctrl-clicks a crate and pulls it; the dev console cuts off
/// both arms, which ends the pull (tg's TRAIT_HANDS_BLOCKED clears MOBILITY_PULL), and a new ctrl-click does not pull again; the
/// dev console's fullheal regrows the arms and the next ctrl-click pulls.
/// </summary>
public class PullHandsGameplayTests
{
    private const int Second = 20; // ticks per second

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [Fact]
    public void A_monkey_with_both_arms_cut_off_lets_go_of_what_it_pulls_and_cannot_pull_again_until_fullheal()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 81, TimeoutSteps = 4000 });
        RealHeadlessWorld.Player p = w.Join("Alice");
        var human = (mob_living_carbon_human)w.MobOf(p);
        w.Run(Second);

        // Pun Pun two tiles east of the player's spawn; the player takes his body with the dev console's possess
        mob_living_carbon_human_species_monkey_punpun pun = In(w, () => Dm.@new<mob_living_carbon_human_species_monkey_punpun>(locate(get_turf(human).x + 2, get_turf(human).y, get_turf(human).z)));
        w.Run(Second);
        p.Session.DevCommand($"possess #{pun.dm_id}");
        w.Run(2 * Second);
        Assert.Same(pun, w.MobOf(p));
        Assert.Equal(2f, In(w, () => pun.usable_hands));

        // a crate beside him, ctrl-clicked: pulled
        obj_structure_closet_crate crate = In(w, () => Dm.@new<obj_structure_closet_crate>(get_step(pun, EAST)));
        w.Run(Second);
        Assert.True(p.Session.Click(crate.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
        w.Run(5);
        Assert.Same(crate, In(w, () => pun.pulling));

        // the dev console's dismember of both arms
        p.Session.DevCommand($"dismember #{pun.dm_id} l_arm");
        p.Session.DevCommand($"dismember #{pun.dm_id} r_arm");
        w.Run(2 * Second);
        In(w, () =>
        {
            Assert.Equal(0f, pun.usable_hands);
            Assert.True(HAS_TRAIT(pun, TRAIT_HANDS_BLOCKED));
            Assert.Null(pun.pulling);
            Assert.Null(crate.pulledby);
            Assert.False(Dm.truthy(Dm.bitand(pun.mobility_flags, MOBILITY_PULL)));
            return 0;
        });

        // a new ctrl-click is refused while he has no hand
        Assert.True(p.Session.Click(crate.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
        w.Run(5);
        Assert.Null(In(w, () => pun.pulling));
        Assert.Null(In(w, () => crate.pulledby));

        // fullheal regrows the arms: the hands are free and the pull works again
        p.Session.DevCommand($"fullheal #{pun.dm_id}");
        w.Run(2 * Second);
        In(w, () =>
        {
            Assert.Equal(2f, pun.usable_hands);
            Assert.False(HAS_TRAIT(pun, TRAIT_HANDS_BLOCKED));
            return 0;
        });
        Assert.True(p.Session.Click(crate.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
        w.Run(5);
        Assert.Same(crate, In(w, () => pun.pulling));
    }
}
