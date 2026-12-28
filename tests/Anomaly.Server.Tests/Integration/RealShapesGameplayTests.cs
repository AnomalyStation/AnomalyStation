using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A player among real things (docs/ai/specs/real-3d.md, sections 5.2 and 5.3), from the client's click to the server's hit: she shoots under a chair's seat and into its
/// back, past a locker, takes a tool over a table and not through glass, and throws one past a locker and into it.
/// </summary>
public class RealShapesGameplayTests
{
    private const int LineY = 12, AliceX = 5;

    private static (RealHeadlessWorld W, RealHeadlessWorld.Player Alice, mob_living_carbon_human Body) Room()
    {
        var w = new RealHeadlessWorld(config: new ServerConfig { Seed = 31, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var body = (mob_living_carbon_human)w.MobOf(alice);
        using (w.World.Enter())
        {
            Waiting.NoSleep(body.forceMove(locate(AliceX, LineY, 1)));
            if (body.get_active_held_item() is obj_item held)
                Waiting.NoSleep(body.dropItemToGround(held));
        }
        w.Run(20);
        return (w, alice, body);
    }

    private static T Put<T>(RealHeadlessWorld w, int x, int y, int dir = 0) where T : atom_movable
    {
        using (w.World.Enter())
        {
            var thing = Dm.@new<T>(locate(x, y, 1));
            if (dir != 0)
                Waiting.NoSleep(thing.setDir(dir));
            return thing;
        }
    }

    // The crosshair on a point: tiles east and north, metres over the floor.
    private static ShotAim At(RealHeadlessWorld.Player who, double x, double y, double up)
    {
        const double eye = 1.3;
        (float px, float py, int z) = who.Session.Prediction.RenderPosition();
        return PlaySession.AimOf(new PickRay((px - 0.5) * 2, (py - 0.5) * 2, eye, z, (x - px) * 2, (y - py) * 2, up - eye, 64));
    }

    private static bool Click(RealHeadlessWorld w, RealHeadlessWorld.Player who, atom at, ShotAim aim)
    {
        bool sent = who.Session.Click(new ClickTarget(TargetKind.Entity, at.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None, aim);
        w.Run(20);
        return sent;
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> read)
    {
        using (w.World.Enter())
            return read();
    }

    [Fact]
    public void She_shoots_through_a_chair_into_its_back_and_past_a_locker()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, mob_living_carbon_human body) = Room();
        using RealHeadlessWorld world = w;
        var gun = Put<obj_item_gun_energy_laser>(w, AliceX, LineY);
        using (w.World.Enter())
            Waiting.NoSleep(body.put_in_hands(gun));
        var chair = Put<obj_structure_chair>(w, 8, LineY, (int)Dm.EAST);
        var far = Put<obj_structure_closet>(w, 12, LineY);
        w.Run(4);
        float Hurt(obj thing) => In(w, () => thing.max_integrity - Dm.num(thing.atom_integrity));

        // under the seat, 0.2 m over the floor, and on into the locker behind it
        Assert.True(Click(w, alice, far, At(alice, 8, LineY, 0.2)));
        Assert.Equal(0, Hurt(chair));
        // at its back
        Assert.True(Click(w, alice, chair, At(alice, 8, LineY, 0.85)));
        Assert.True(Hurt(chair) > 0, "the chair's back");
        using (w.World.Enter())
            qdel(chair);
        // past a locker, a metre beside its middle, at the one behind
        float before = Hurt(far);
        var near = Put<obj_structure_closet>(w, 8, LineY + 1);
        w.Run(4);
        Assert.True(Click(w, alice, far, At(alice, 12, LineY, 1)));
        Assert.Equal(0, Hurt(near));
        Assert.True(Hurt(far) > before, "the locker behind the gap");
        Assert.True(Click(w, alice, near, At(alice, 8, LineY + 1, 1)));
        Assert.True(Hurt(near) > 0, "the near locker");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void She_takes_a_tool_over_a_table_and_not_through_glass()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, mob_living_carbon_human body) = Room();
        using RealHeadlessWorld world = w;
        Put<obj_structure_table>(w, AliceX + 1, LineY);
        var pane = Put<obj_structure_window_reinforced>(w, AliceX, LineY, (int)Dm.NORTH);
        var over = Put<obj_item_wrench>(w, AliceX + 1, LineY);
        var behind = Put<obj_item_crowbar>(w, AliceX, LineY + 1);
        w.Run(4);
        Assert.True(Click(w, alice, behind, At(alice, AliceX, LineY + 1, 0)));
        Assert.Null(In(w, body.get_active_held_item));
        Assert.True(Click(w, alice, over, At(alice, AliceX + 1, LineY, 0.75)));
        Assert.Same(over, In(w, body.get_active_held_item));
        using (w.World.Enter())
        {
            Waiting.NoSleep(body.dropItemToGround(over));
            qdel(pane);
        }
        w.Run(4);
        Assert.True(Click(w, alice, behind, At(alice, AliceX, LineY + 1, 0)));
        Assert.Same(behind, In(w, body.get_active_held_item));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void She_throws_a_tool_past_a_locker_and_into_it()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, mob_living_carbon_human body) = Room();
        using RealHeadlessWorld world = w;
        var locker = Put<obj_structure_closet>(w, 8, LineY);
        obj_item_wrench Throw(double x, double y, double up)
        {
            var wrench = Put<obj_item_wrench>(w, AliceX, LineY);
            using (w.World.Enter())
                Waiting.NoSleep(body.put_in_hands(wrench));
            w.Run(2);
            Assert.True(alice.Session.Throw(new ClickTarget(TargetKind.Turf, 0, (int)Math.Round(x), (int)Math.Round(y), 1, 16, 16), At(alice, x, y, up)));
            w.Run(40);
            Assert.Null(In(w, () => wrench.throwing));
            return wrench;
        }
        float Hurt() => In(w, () => locker.max_integrity - Dm.num(locker.atom_integrity));
        obj_item past = Throw(11, LineY + 1, 0);
        Assert.Equal(0, Hurt());
        Assert.Same(In(w, () => locate(11, LineY + 1, 1)), In(w, () => past.loc));
        obj_item into = Throw(11, LineY, 0);
        Assert.True(Hurt() > 0, "the locker in its way");
        Assert.Same(In(w, () => locate(7, LineY, 1)), In(w, () => into.loc));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
