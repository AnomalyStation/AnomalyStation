using System.Linq;
using System.Numerics;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Anomaly.Shapes;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.M7x;

/// <summary>
/// A shot hits the first shape its 3D line meets (ShotLine, docs/ai/specs/real-3d.md, section 5.3): furniture by its form, loose items only when aimed at, glass
/// and grilles by tg's rules, fixtures where they hang, bodies where they stand; a turret's and a creature's shots by the same rules.
/// </summary>
public class ShotLineTests
{
    private const int Width = 16, Height = 9, LineY = 5, From = 3, Mid = 8;

    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(Width, Height, seed: seed);
        r.Step(20);
        return r;
    }

    private static T Make<T>(AudioRoom r, int x, int y, float dir = 0) where T : atom_movable => r.In(() =>
    {
        T thing = Dm.@new<T>(locate(x, y, 1));
        if (dir != 0)
            Waiting.NoSleep(thing.setDir(dir));
        return thing;
    });

    /// <summary>
    /// A player's shot from <paramref name="aside"/> metres north of the middle of (From, LineY), <paramref name="up"/> metres high: a beam that lands at once, or a
    /// bullet given time to land.
    /// </summary>
    private static T Shoot<T>(AudioRoom r, double up, double aside = 0, double yaw = 90, double pitch = 0, atom at = null) where T : obj_projectile
    {
        T shot = r.In(() =>
        {
            turf from = locate(From, LineY, 1);
            T p = Dm.@new<T>(from);
            (double x, double y) = ShotGeometry.Heading(yaw);
            Waiting.NoSleep(p.aim_projectile(at ?? locate(Width, LineY, 1), from,
                params2list("icon-x=16;icon-y=16;left=1;button=left;" + ClientSeam.AimParam(From * 32, LineY * 32 + aside * 16, up * 16, yaw, pitch))));
            Waiting.NoSleep(p.fire());
            return p;
        });
        r.Step(typeof(T).IsAssignableTo(typeof(obj_projectile_beam_emitter_hitscan)) ? 1 : 30);
        return shot;
    }

    private static void Beam(AudioRoom r, double up, double aside = 0, double yaw = 90, double pitch = 0, atom at = null) => Shoot<obj_projectile_beam_emitter_hitscan>(r, up, aside, yaw, pitch, at);

    // Whether a shot has hurt a thing since the last question.
    private static bool Hurt(AudioRoom r, obj thing) => r.In(() =>
    {
        bool hurt = QDELETED(thing) || Dm.num(thing.atom_integrity) < thing.max_integrity;
        thing.atom_integrity = thing.max_integrity;
        return hurt;
    });

    private static bool Hurt(AudioRoom r, mob_living body) => r.In(() => Dm.num(body.get_brute_loss()) + Dm.num(body.get_fire_loss()) > 0);

    // Its line goes through the corner of the tiles between, give or take a hair.
    [Theory]
    [InlineData(3, -1, 0)]
    [InlineData(3, -1, 0.0002)]
    [InlineData(1, 1, -0.0002)]
    [InlineData(-1, -3, 0.02)]
    public void AShotThroughACornerOfFourTilesHitsWhatItWasAimedAt(int dx, int dy, double off)
    {
        const int fromX = 6;
        AudioRoom r = Room(9112);
        var locker = Make<obj_structure_closet>(r, fromX + dx, LineY + dy);
        r.In(() =>
        {
            turf from = locate(fromX, LineY, 1);
            var shot = Dm.@new<obj_projectile_beam_laser>(from);
            Waiting.NoSleep(shot.aim_projectile(locker, from, params2list("icon-x=16;icon-y=16;left=1;button=left;"
                + ClientSeam.AimParam(fromX * 32, LineY * 32, 16, Math.Atan2(dx, dy) * 180 / Math.PI + off, 0))));
            Waiting.NoSleep(shot.fire());
        });
        r.Step(8);
        Assert.True(Hurt(r, locker));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShotFliesUnderTheSeatOfAChairAndHitsItsBack()
    {
        AudioRoom r = Room(9101);
        var chair = Make<obj_structure_chair>(r, Mid, LineY, EAST);
        Beam(r, 0.2);
        Assert.False(Hurt(r, chair), "between the legs");
        Beam(r, 0.9);
        Assert.True(Hurt(r, chair), "the back");
        Beam(r, 0.9, aside: 0.8);
        Assert.False(Hurt(r, chair), "beside it");
        Beam(r, 1.3);
        Assert.False(Hurt(r, chair), "over it");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShotFliesOverATableAndBetweenTwoLockers()
    {
        AudioRoom r = Room(9102);
        var table = Make<obj_structure_table>(r, Mid, LineY);
        Beam(r, 0.8);
        Assert.False(Hurt(r, table), "over the top");
        Beam(r, 0.7);
        Assert.True(Hurt(r, table), "the top's edge");
        r.In(() => qdel(table));
        var south = Make<obj_structure_closet>(r, Mid, LineY);
        var north = Make<obj_structure_closet>(r, Mid, LineY + 1);
        Beam(r, 0.8, aside: 1);
        Assert.False(Hurt(r, south) || Hurt(r, north), "the gap between them");
        Beam(r, 0.8);
        Assert.True(Hurt(r, south));
        Assert.False(Hurt(r, north));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShotFliesBetweenTheLegsOfATable()
    {
        AudioRoom r = Room(9121);
        var table = Make<obj_structure_table>(r, Mid, LineY);
        var locker = Make<obj_structure_closet>(r, Mid + 2, LineY);
        var mouse = Make<mob_living_basic_mouse>(r, From, LineY);
        r.Step(2); // (its first picture)
        Beam(r, 0.4);
        Assert.False(Hurt(r, table), "between the legs");
        Assert.True(Hurt(r, locker), "what is behind it");
        Beam(r, 0.4, aside: 0.6875);
        Assert.True(Hurt(r, table), "a leg");
        r.In(() => Waiting.Detach(mouse.fire_projectile(typeof(obj_projectile_bullet), table))); // aimed by nobody's eye: there is nothing in the middle of it
        r.Step(30);
        Assert.True(Hurt(r, table), "what is fired at it");
        r.AssertNoRuntimes();
    }

    // A table flipped over stands on its edge, as high as it was wide: it stops what comes at its top, and covers only from that side.
    [Fact]
    public void AFlippedTableStopsWhatFliesAtItsTopAndLetsThroughWhatIsFiredFromBehindIt()
    {
        AudioRoom r = Room(9115);
        var table = Make<obj_structure_table>(r, Mid, LineY);
        var locker = Make<obj_structure_closet>(r, Mid + 2, LineY);
        r.Step(2); // (its first picture)
        r.In(() => Waiting.NoSleep(table.flip_table(WEST)));
        Beam(r, 1.3);
        Assert.True(Hurt(r, table), "its top looks at the shooter");
        Assert.False(Hurt(r, locker), "what stands behind it");
        r.In(() => Waiting.NoSleep(table.unflip_table()));
        r.Step(2);
        r.In(() => Waiting.NoSleep(table.flip_table(EAST)));
        Beam(r, 1.3);
        Assert.False(Hurt(r, table), "fired from behind it");
        Assert.True(Hurt(r, locker), "it flies on to what stands there");
        r.In(() => Waiting.NoSleep(table.unflip_table()));
        Beam(r, 1.3);
        Assert.False(Hurt(r, table), "over it, on its feet again");
        r.AssertNoRuntimes();
    }

    // A mob that a model draws is hit where the model is, not where its flat picture would be.
    [Fact]
    public void ACrateMimicIsHitWhereTheCrateItPlaysIsDrawn()
    {
        AudioRoom r = Room(9114);
        var crate = Make<obj_structure_closet_crate>(r, Mid, LineY - 2);
        var mimic = Make<mob_living_basic_mimic_crate>(r, Mid, LineY);
        float top = r.In(() => ShapePart.BoundsOf(ShapeIndex.Of(r.World).Find(crate).Hit).Max.Y);
        Beam(r, top + 0.1);
        Assert.False(Hurt(r, mimic), "over its lid");
        Beam(r, top - 0.1, at: mimic);
        Assert.True(Hurt(r, mimic), "its lid");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AStrayShotPassesALooseItemAndOneAimedAtItHits()
    {
        AudioRoom r = Room(9103);
        var box = Make<obj_item_storage_toolbox>(r, Mid, LineY);
        Beam(r, 0.1);
        Assert.False(Hurt(r, box));
        // from the eye down at it: the line reaches the floor in its tile
        double down = -Math.Atan2(1.3, (Mid - From) * 2.0) * 180 / Math.PI;
        Beam(r, 1.3, pitch: down);
        Assert.False(Hurt(r, box));
        Beam(r, 1.3, pitch: down, at: box);
        Assert.True(Hurt(r, box));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnAlarmIsHitWhereItHangsNotTheWallBesideIt()
    {
        AudioRoom r = Room(9104);
        var alarm = Make<obj_machinery_firealarm_directional_north>(r, From, Height - 1);
        (Vector3 low, Vector3 high) = r.In(() => ShapeIndex.Of(r.World).Find(alarm).Hit[0].Bounds());
        double up = (low.Y + high.Y) / 2;
        Shoot<obj_projectile_beam_laser>(r, up, yaw: 8);
        Assert.False(Hurt(r, alarm), "the wall beside it");
        Shoot<obj_projectile_beam_laser>(r, 0.3, yaw: 0);
        Assert.False(Hurt(r, alarm), "the wall under it");
        Shoot<obj_projectile_beam_laser>(r, up, yaw: 0);
        Assert.True(Hurt(r, alarm), "a stray shot at it");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APaneAtTheEdgeOfItsTileStopsABulletFromBothSidesAndLetsALaserThrough()
    {
        AudioRoom r = Room(9105);
        foreach (float dir in new[] { WEST, EAST })
        {
            var pane = Make<obj_structure_window_reinforced_spawner_directional_west>(r, Mid, LineY, dir);
            var target = Make<obj_structure_closet>(r, Mid + 2, LineY);
            Shoot<obj_projectile_beam_laser>(r, 1);
            Assert.False(Hurt(r, pane), "glass lets a laser through");
            Assert.True(Hurt(r, target));
            Shoot<obj_projectile_bullet>(r, 1);
            Assert.True(Hurt(r, pane), "and stops a bullet");
            Assert.False(Hurt(r, target));
            r.In(() => { qdel(pane); qdel(target); });
        }
        // one at the shooter's own tile's edge
        var own = Make<obj_structure_window_reinforced_spawner_directional_east>(r, From, LineY);
        Shoot<obj_projectile_bullet>(r, 1);
        Assert.True(Hurt(r, own));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AGrilleStopsSomeShotsAndLetsOthersThrough()
    {
        AudioRoom r = Room(9106);
        var grille = Make<obj_structure_grille>(r, Mid, LineY);
        var target = Make<obj_structure_closet>(r, Mid + 2, LineY);
        (int stopped, int through) = (0, 0);
        for (int shot = 0; shot < 30; shot++)
        {
            Shoot<obj_projectile_bullet>(r, 1);
            stopped += Hurt(r, grille) ? 1 : 0;
            through += Hurt(r, target) ? 1 : 0;
        }
        Assert.Equal(30, stopped + through);
        Assert.InRange(through, 3, 17); // tg: three in ten
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AShotAt45DegreesKeepsToItsLineThroughTheTilesCorners()
    {
        AudioRoom r = Room(9107);
        mob_living_carbon_human bob = r.Dummy(From + 3, LineY + 3);
        Beam(r, 0.8, yaw: 45);
        Assert.True(Hurt(r, bob));
        // between two walls that touch at the corner there is no way through
        AudioRoom walled = Room(9108);
        mob_living_carbon_human ann = walled.Dummy(From + 3, LineY + 3);
        foreach ((int x, int y) in new[] { (From + 2, LineY + 1), (From + 1, LineY + 2) })
            walled.In(() => Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_closed_wall))));
        Beam(walled, 0.8, yaw: 45);
        Assert.False(Hurt(walled, ann));
        r.AssertNoRuntimes();
        walled.AssertNoRuntimes();
    }

    [Fact]
    public void AManBehindALockerIsCoveredFromACreatureOneBehindATableIsNot()
    {
        AudioRoom r = Room(9109);
        mob_living_carbon_human bob = r.Dummy(Mid + 2, LineY);
        var shooter = Make<mob_living_basic_mouse>(r, From, LineY);
        var locker = Make<obj_structure_closet>(r, Mid, LineY);
        void Fire() => r.In(() => Waiting.Detach(shooter.fire_projectile(typeof(obj_projectile_bullet), bob)));
        Fire();
        r.Step(30);
        Assert.True(Hurt(r, locker));
        Assert.False(Hurt(r, bob));
        r.In(() => qdel(locker));
        var table = Make<obj_structure_table>(r, Mid, LineY);
        Fire();
        r.Step(30);
        Assert.False(Hurt(r, table));
        Assert.True(Hurt(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARaisedTurretShootsPastItsOwnCoverAndWhatStandsInTheWayStopsItsShot()
    {
        AudioRoom r = Room(9113);
        mob_living_carbon_human bob = r.Dummy(Mid, LineY);
        var turret = Make<obj_machinery_porta_turret>(r, From, LineY);
        void Fire()
        {
            r.In(() =>
            {
                (turret.raised, turret.last_fired, turret.mode) = (TRUE, -100, 1);
                turret.set_density(TRUE);
                Waiting.Detach(turret.shootAt(bob));
            });
            r.Step(30);
        }
        var locker = Make<obj_structure_closet>(r, From + 2, LineY);
        Fire();
        Assert.True(Hurt(r, locker));
        r.In(() => qdel(locker));
        Fire();
        Assert.True(Hurt(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ADeadBodyIsPassedUnlessAimedAtAndACorpseOnTheFloorIsHitWhereItLies()
    {
        AudioRoom r = Room(9110);
        mob_living_carbon_human bob = r.Dummy(Mid, LineY);
        r.In(() => Waiting.NoSleep(bob.death()));
        r.Step(5);
        double down = -Math.Atan2(1.3 - 0.2, (Mid - From) * 2.0) * 180 / Math.PI;
        Beam(r, 1.3, pitch: down);
        Assert.False(Hurt(r, bob));
        Beam(r, 1.3, at: bob);
        Assert.False(Hurt(r, bob), "over it");
        Beam(r, 1.3, pitch: down, at: bob);
        Assert.True(Hurt(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AManWhoRunsThroughAShotBetweenTwoTicksIsHit()
    {
        AudioRoom r = Room(9111);
        mob_living_carbon_human bob = r.Dummy(Mid, LineY);
        obj_projectile_bullet p = r.In(() =>
        {
            turf from = locate(From, LineY, 1);
            var shot = Dm.@new<obj_projectile_bullet>(from);
            Waiting.NoSleep(shot.aim_projectile(locate(Width, LineY, 1), from, params2list("icon-x=16;icon-y=16;left=1;button=left;" + ClientSeam.AimParam(From * 32, LineY * 32, 12.8, 90, 0))));
            Waiting.NoSleep(shot.fire());
            return shot;
        });
        while (r.In(() => ShotGeometry.PointOf(p).X) < (Mid - 1.4) * 32)
            r.Step();
        Assert.False(Hurt(r, bob));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(Mid - 2, LineY, 1)))); // from before it to behind it
        r.Step(2);
        Assert.True(Hurt(r, bob));
        r.AssertNoRuntimes();
    }

    /// <summary>What tg's engines and emitters shoot at stands in the line of a level shot from tile to tile, from every side.</summary>
    [Fact]
    public void WhatAnEmitterFeedsIsMetByALevelShotFromEverySide()
    {
        AudioRoom r = Room(9112);
        foreach (Type type in new[]
                 {
                     typeof(obj_structure_reflector_single), typeof(obj_structure_reflector_double), typeof(obj_structure_reflector_box), typeof(obj_machinery_field_generator),
                     typeof(obj_machinery_power_supermatter_crystal), typeof(obj_machinery_power_energy_accumulator_tesla_coil),
                     typeof(obj_machinery_power_energy_accumulator_grounding_rod), typeof(obj_machinery_power_emitter),
                 })
        {
            string missed = r.In(() =>
            {
                var thing = Dm.@new(type, locate(Mid, LineY, 1)) as atom_movable;
                var sides = new List<string>();
                IReadOnlyList<ShapePart> parts = ShapeIndex.Of(r.World).Find(thing)?.Hit;
                var middle = new Vector3(2 * Mid - 1, ShotGeometry.UnaimedHeightPixels / 16f, 1 - 2 * LineY);
                foreach (Vector3 way in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitZ, -Vector3.UnitZ })
                    if (parts == null || !parts.Any(p => p.Hit(middle - way * 3, way, 6, out _, out _)))
                        sides.Add(way.ToString());
                qdel(thing, TRUE);
                return string.Join(" ", sides);
            });
            Assert.True(missed == "", $"{type.Name}: {missed}");
        }
    }
}
