using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.Wave4.Integration;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tests.Tg.Wave4.Integration.Toy;

namespace Anomaly.Core.Tests.Tg.M2Locomotion.T2;

/// <summary>
/// The shove (living_defense.dm:802-887, _species.dm:987-1031, DV17, DV2013) on real bodies: a right click on a human in reach
/// with an empty hand reaches species.spec_attack_hand and disarm; the target's body is driven tg's full tile straight away from the
/// shover in half a second; against a dense object it is knocked down, otherwise staggered.
/// Includes /datum/unit_test/disarm of combat.dm (the wall shove) in the capsule world.
/// </summary>
public class ShoveTests
{
    private static readonly ushort East = T2Room.Yaw(EAST);
    private const int C = T2Room.C;
    private static readonly Type Knockdown = typeof(datum_status_effect_incapacitating_knockdown);
    private static readonly Type Staggered = typeof(datum_status_effect_staggered);

    private static void RightClick(T2Room r, mob_living_carbon_human who, atom target)
    {
        r.Command(() => ClientSeam.Click(who.client, target, ClientSeam.ClickParams(RIGHT_CLICK)));
        r.Step();
    }

    private static bool Has(T2Room r, mob_living who, Type effect) => Dm.truthy(r.In(() => who.has_status_effect(effect)));

    private static DmList Modifiers(bool right)
    {
        DmList l = Dm.list();
        l[RIGHT_CLICK] = right ? TRUE : FALSE;
        return l;
    }

    // tg: code/modules/unit_tests/combat.dm:/datum/unit_test/disarm/Run (without the toolbox asserts)
    // Attacker --> Victim --> Empty space --> Wall
    [Fact]
    public void UnitTestDisarmTheVictimIsShovedBackOneTileAndKnockedDownAgainstTheWall()
    {
        var r = new T2Room(1301);
        mob_living_carbon_human attacker = r.Dummy<mob_living_carbon_human_consistent>(5, 5, name: "attacker");
        mob_living_carbon_human victim = r.Dummy<mob_living_carbon_human_consistent>(6, 5, name: "victim");
        r.Crate(8, 5); // the barricade: dense and anchored

        // First disarm, world should now look like: Attacker --> Empty space --> Victim --> Wall
        r.Command(() => Waiting.NoSleep(victim.attack_hand(attacker, Modifiers(right: true))));
        r.Step();
        Assert.True(r.State(victim).Lurch.Shoves);
        r.Step(Lurch.Ticks);
        Assert.Equal(7, r.LocOf(victim).X); // "Victim wasn't moved back after being pushed" (loc.x == bottom_left.x + 2 there; +2 from the attacker here)
        Assert.False(Has(r, victim, Knockdown), "Victim was knocked down despite not being against a wall");
        Assert.Equal((7 * C, 5 * C), (r.State(victim).X, r.State(victim).Y));
        r.AssertOnLoc(victim);

        r.Command(() => Waiting.NoSleep(attacker.forceMove(get_step(attacker, EAST))));
        r.Step();

        // Second disarm, victim was against wall and should be down
        r.Command(() => Waiting.NoSleep(victim.attack_hand(attacker, Modifiers(right: true))));
        r.Step();
        Assert.True(Has(r, victim, Knockdown), "Victim was not knocked down after being pushed against a wall");
        r.Step(Lurch.Ticks);
        Assert.Equal(7, r.LocOf(victim).X); // "Victim was moved after being pushed against a wall"
        Assert.Equal((7 * C + 83, 5 * C), (r.State(victim).X, r.State(victim).Y)); // DV2013: its body went as far as the barricade
        Assert.Equal(Posture.Lying, r.State(victim).Posture); // knocked down: the capsule lies and is no obstacle
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARightClickShoveDrivesTheTargetForHalfASecondAndStaggersItInTheOpen()
    {
        var r = new T2Room(1302);
        mob_living_carbon_human b = r.Dummy(9, 8, name: "target");
        mob_living_carbon_human a = r.Join(8, 8, "Alice", name: "shover");
        r.Go(a, 0, 0, East, 2);
        RightClick(r, a, b);
        var xs = new List<int> { r.State(b).X - 9 * C }; // the first share was played in the tick of the shove
        while (r.State(b).Lurch.Active)
        {
            r.Step();
            xs.Add(r.State(b).X - 9 * C);
            r.AssertOnLoc(b);
        }
        Assert.Equal(new[] { 46, 88, 125, 158, 186, 209, 228, 242, 251, 256 }, xs);
        Assert.Equal((10, 8, 1), r.LocOf(b));
        Assert.True(Has(r, b, Staggered), "an open floor shove staggers (living_defense.dm:883)");
        Assert.False(Has(r, b, Knockdown));
        // the melee cooldown of the shover: the next shove waits 16 ticks (CLICK_CD_MELEE)
        Assert.Equal(1, r.LocOf(b).X - 9);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShoveAgainstTheWallKnocksDownAndAKnockedDownTargetLiesAndIsNoObstacle()
    {
        var r = new T2Room(1303);
        mob_living_carbon_human b = r.Dummy(14, 8, name: "target");
        mob_living_carbon_human a = r.Join(13, 8, "Alice", name: "shover");
        r.Go(a, 0, 0, East, 2);
        RightClick(r, a, b); // b to (15, 8): the last floor tile
        r.Step(30); // past the melee cooldown (16 ticks) and the push
        Assert.Equal((15, 8, 1), r.LocOf(b));
        // the shover follows (walks east, adjacent), shoves again: the wall at x = 16
        r.Go(a, 127, 0, East, 6);
        Assert.True(Math.Abs(r.State(b).X - r.State(a).X) >= 80);
        RightClick(r, a, b);
        Assert.True(Has(r, b, Knockdown), "shoved into the rim wall");
        r.Step();
        Assert.Equal(Posture.Lying, r.State(b).Posture);
        Assert.Equal(15, r.LocOf(b).X);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShoveOnASharedTileGoesInTheDirectionOfTheCapsuleCentres()
    {
        // DV17 (D105, Q2): two players a metre apart share a 2 m tile; tg's same-turf refusal (can_disarm, and the species'
        // own copy of it) does not apply to capsule mobs, and the target goes tg's full tile straight away from the shover (DV2013)
        var r = new T2Room(1304);
        mob_living_carbon_human a = r.Join(8, 8, "Alice", name: "shover");
        mob_living_carbon_human b = r.Dummy(8, 8, name: "target"); // same tile, the centres are pushed 90 apart
        r.Go(a, 0, 0, East, 6);
        MotionState sa = r.State(a), sb = r.State(b);
        Assert.Equal(r.LocOf(a), r.LocOf(b));
        long dx = sb.X - sa.X, dy = sb.Y - sa.Y;
        Assert.True(dx * dx + dy * dy >= 90L * 90L - 180, $"the bodies did not separate: ({dx},{dy})");
        RightClick(r, a, b);
        r.Step(Lurch.Ticks);
        MotionState to = r.State(b);
        double length = Math.Sqrt(dx * dx + dy * dy);
        Assert.InRange(to.X - sb.X - C * dx / length, -3, 3);
        Assert.InRange(to.Y - sb.Y - C * dy / length, -3, 3);
        r.AssertOnLoc(b);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShoverWhoIsLyingOrShovingItselfDoesNothingAndAMobsOwnTileStillGuardsNonCapsules()
    {
        var r = new T2Room(1305);
        mob_living_carbon_human a = r.Join(8, 8, "Alice", name: "shover");
        mob_living_carbon_human b = r.Dummy(9, 8, name: "target");
        r.Go(a, 0, 0, East, 2);
        r.In(() => a.body_position = LYING_DOWN); // can_disarm: body_position != STANDING_UP
        r.Step();
        RightClick(r, a, b);
        Assert.Equal((9, 8, 1), r.LocOf(b));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShoveIntoAnotherHumanKnocksTheTargetAndTheOneInTheWayDownAndMovesNobody()
    {
        // the destination tile holds a human: its connect_loc handler (disarm_precollide) answers COMSIG_LIVING_ACT_SOLID, so
        // the target does not move, and disarm_collision knocks the target (SHOVE_KNOCKDOWN_HUMAN) and the human (collateral) down
        var r = new T2Room(1306);
        mob_living_carbon_human a = r.Join(7, 8, "Alice", name: "shover");
        mob_living_carbon_human b = r.Dummy(8, 8, name: "target");
        mob_living_carbon_human c = r.Dummy(9, 8, name: "in the way");
        r.Go(a, 0, 0, East, 2);
        RightClick(r, a, b);
        Assert.Equal((8, 8, 1), r.LocOf(b));
        Assert.Equal((9, 8, 1), r.LocOf(c));
        Assert.True(Has(r, b, Knockdown), "the target was not knocked down");
        Assert.True(Has(r, c, Knockdown), "the human in the way was not knocked down");
        Assert.False(Has(r, a, Knockdown));
        r.Step();
        Assert.Equal(Posture.Lying, r.State(b).Posture);
        Assert.Equal(Posture.Lying, r.State(c).Posture);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AKnockedDownDazedTargetShovedAgainIsKickedOntoItsSideAndTheKickCannotBeChained()
    {
        // _carbon get_shove_flags: SHOVE_CAN_KICK_SIDE when knocked down, dazed and not paralyzed; the kick paralyzes
        // (SHOVE_CHAIN_PARALYZE) and marks the target no-side-kick (living_defense.dm:861-869)
        var r = new T2Room(1307);
        r.In(() => Reach.SetHand(r.World, 3f)); // (the first shove takes the target out of a hand's 2 metres)
        mob_living_carbon_human b = r.Dummy(15, 8, name: "target");
        mob_living_carbon_human a = r.Join(14, 8, "Alice", name: "shover");
        r.Go(a, 0, 0, East, 2);
        RightClick(r, a, b);                       // b is on the last floor tile: this shove hits the rim wall at once
        Assert.True(Has(r, b, Knockdown));
        r.Step(16);                                // the melee cooldown
        Assert.Equal(Posture.Lying, r.State(b).Posture);
        RightClick(r, a, b);
        Assert.True(Has(r, b, typeof(datum_status_effect_incapacitating_paralyzed)), "kicked onto its side: paralyzed");
        Assert.True(Has(r, b, typeof(datum_status_effect_no_side_kick)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ThePlayersCapsuleLiesAfterAKnockdownAndGetsUpWhenTheStatusAndTheGetUpAreOver()
    {
        // Knockdown(SHOVE_KNOCKDOWN_SOLID) then tg's get_up (a 1 s do_after): about three seconds down in all
        var r = new T2Room(1308);
        mob_living_carbon_human b = r.Dummy(15, 8, name: "target");
        mob_living_carbon_human a = r.Join(14, 8, "Alice", name: "shover");
        r.Go(a, 0, 0, East, 2);
        RightClick(r, a, b);
        int down = 0;
        while (r.State(b).Posture != Posture.Lying && down++ < 5)
            r.Step();
        int ticksDown = 0;
        while (r.State(b).Posture == Posture.Lying && ticksDown < 200)
        {
            r.Step();
            ticksDown++;
        }
        Assert.InRange(ticksDown, 40, 100); // SHOVE_KNOCKDOWN_SOLID 2 s plus the 1 s get_up
        Assert.Equal(Posture.Standing, r.State(b).Posture);
        Assert.Equal(MotionDriver.Grounded, r.State(b).Driver);
        r.AssertNoRuntimes();
    }
}
