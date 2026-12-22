using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

public class CameraFeedTests
{
    [Fact]
    public void RemoteChangesBeforeAndDuringViewingUseOnlyTheDisplayedChunks()
    {
        var demand = new FeedTurfDemand();
        var mining = (2, 3, 5);
        var other = (2, 4, 5);
        var deferred = new HashSet<(int, int, int)> { mining, other };
        var dirty = new HashSet<(int, int, int)>();
        var view = new HashSet<(int, int, int)> { mining };
        demand.Request(view, deferred, dirty);
        Assert.Equal(mining, Assert.Single(dirty));
        Assert.Equal(other, Assert.Single(deferred));
        dirty.Clear();
        demand.EndFrame();

        demand.Request(view, deferred, dirty);
        dirty.Add(mining);
        Assert.True(demand.Includes(Assert.Single(dirty)));
        Assert.False(demand.Includes(other));
        demand.EndFrame();
        Assert.False(demand.Includes(mining));
        dirty.Clear();
        deferred.Add(mining);
        demand.Request(view, deferred, dirty);
        Assert.Equal(mining, Assert.Single(dirty));
    }

    private readonly MapGrid _map = new() { Width = 255, Height = 255, Levels = 5 };

    private static string Pack(params (int, int, int)[] cells) => Anomaly.Core.Motion.FeedCells.Encode(cells);

    [Fact]
    public void HiddenPlacementsKeepIndependentAimAcrossPopOutAndClose()
    {
        var views = new MulticamViews();
        views.SetOwner(42);
        var first = new MulticamAim(.45f, -.3f);
        var second = new MulticamAim(-1.25f, .15f);
        MulticamAim Now() => new(2f, -.4f, 71, 8, 8, 1, 4);
        views.Place(first);
        views.Place(second);
        var area = new ViewArea(31, null, 7, 7, 9, 9, 1);
        Assert.Equal(first, views.Resolve(31, area, Now));
        Assert.Equal(second, views.Resolve(32, area with { ScreenId = 32 }, Now));
        Assert.Equal(first, views.Resolve(MulticamViews.PopupId("camera-[0x1f]"), area, Now));
        Assert.Equal(0L, MulticamViews.PopupId("spypopup"));
        Assert.Equal(0L, MulticamViews.PopupId("camera-[0x1f]_map"));
        views.Closed(31);
        Assert.Equal(0L, views.Resolve(31, area, Now).Mount);
        Assert.Equal(second, views.Resolve(32, area, Now));
        views.Place(first);
        views.SetOwner(43);
        Assert.Equal(2f, views.Resolve(32, area, Now).Yaw);
    }

    [Fact]
    public void UnconfirmedPressCannotAttachAcrossLevelsAndExpiresOnlyDuringVisibleMulticam()
    {
        var views = new MulticamViews();
        var refused = new MulticamAim(.2f, -.45f, 71, 8, 8, 1, 4);
        var accepted = new MulticamAim(.6f, -.3f, 0, 8, 8, 2);
        views.Place(refused);
        views.Place(accepted);
        var area = new ViewArea(33, null, 7, 7, 9, 9, 2);
        Assert.Equal(accepted, views.Resolve(33, area, () => default));
        views.AdvanceVisible(3.1);
        Assert.Equal(0L, views.Resolve(34, area with { ScreenId = 34, Z = 1 }, () => default).Mount);
    }

    [Fact]
    public void PhysicalPlacementRetainsPanTiltAndHidesOnlyItsOwnMountAtItsOriginalCentre()
    {
        var lens = CameraViewPose.AiLens(80, 40, 5, 4);
        var aim = new MulticamAim(lens.Yaw + .23f, lens.Pitch - .1f, 71, 80, 40, 5, 4);
        var views = new MulticamViews();
        views.Place(aim);
        var area = new ViewArea(31, null, 79, 39, 81, 41, 5);
        Assert.Equal(aim, views.Resolve(area.ScreenId, area, () => default));
        var bigger = area with { X1 = 78, Y1 = 38 };
        Assert.Equal((lens.X, lens.Y, lens.Z, 71L), aim.Origin(area));
        Assert.Equal(aim.Origin(area), aim.Origin(bigger));
        var moved = aim.Origin(bigger with { X1 = 79, X2 = 82 });
        Assert.Equal(0L, moved.Hidden);
        Assert.Equal(TileSpace.WorldX(81), moved.X);
        Assert.Equal(TileSpace.WorldZ(40), moved.Z);
        var otherLevel = aim.Origin(area with { Z = 2 });
        Assert.Equal(0L, otherLevel.Hidden);
        Assert.InRange(otherLevel.Y, TileSpace.WorldY(2) + .05f, TileSpace.WorldY(3) - .05f);
        Assert.Equal(0L, new MulticamAim(0f, 0f).Origin(area).Hidden);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void OnlyScreenTurfsOnTheSelectedLevelSurvive(int z)
    {
        var cells = CameraViewPose.FeedCells(Pack((80, 40, z), (82, 40, z), (80, 40, 3)), 80, 40, z, _map);
        Assert.Equal(2, cells.Count);
        Assert.Contains((80, 40, z), cells);
        Assert.Contains((82, 40, z), cells);
        Assert.DoesNotContain((81, 40, z), cells);
        Assert.DoesNotContain((80, 40, 3), cells);
        var lens = CameraViewPose.Of(80, 40, z, 4);
        Assert.InRange(lens.Y, TileSpace.WorldY(z) + .05f, TileSpace.WorldY(z + 1) - .05f);
        Assert.Equal(TileSpace.DirYaw(8), lens.Yaw);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1,2,3,1,1:AQ==;bad;")]
    [InlineData("1,2,3,1,1:AQ==;1,256,3,1,1:AQ==;")]
    [InlineData("1,2,3,1,1:AQ==;6,2,3,1,1:AQ==;")]
    [InlineData("1,2,3,9,9:AQ==;")]
    [InlineData("1,2,3,1,1:AQ==")]
    [InlineData("1,2,3,2147483647,2147483647:AQ==;")]
    [InlineData("2,2,3,1,1:AQ==;")]
    [InlineData("1,42,43,1,1:AQ==;")]
    public void MissingMalformedOrStaleSignalIsStatic(string cells)
        => Assert.Empty(CameraViewPose.FeedCells(cells, 2, 3, 1, _map));

    [Fact]
    public void JoinedLevelsSurviveAndTheWidestSightFitsAWindowsString()
    {
        _map.LinkedBelowLevels.Add(3);
        _map.LinkedBelowLevels.Add(4);
        var seen = new HashSet<(int X, int Y, int Z)>();
        for (int z = 1; z <= 5; z++)
            for (int y = 85; y <= 115; y++)
                for (int x = 85; x <= 115; x++)
                    if ((x + y * z) % 3 != 0 || (x, y) == (100, 100))
                        seen.Add((x, y, z));
        string packed = Pack(seen.ToArray());
        Assert.True(packed.Length < Limits.MaxUiStringBytes, packed.Length.ToString());
        var cells = CameraViewPose.FeedCells(packed, 100, 100, 3, _map);
        Assert.True(cells.SetEquals(seen.Where(c => c.Z is >= 2 and <= 4)));
        Assert.Equal((1, 1), CameraViewPose.StackOf(1, _map));
    }

    [Fact]
    public void AnAiEyeSeesOnlyCoveredTilesOnEveryJoinedLevel()
    {
        _map.LinkedBelowLevels.Add(2);
        var chunks = new Dictionary<(int, int, int), ulong>();
        foreach (int y in new[] { 1, 8, 16, 24, 32 })
            foreach (int x in new[] { 1, 8, 16, 24, 32 })
                (chunks[(x, y, 1)], chunks[(x, y, 2)], chunks[(x, y, 3)]) = (0, 0, 0);
        var cells = CameraViewPose.EyeCells((20, 20, 1), _map, chunks, (x, _, _) => x == 21);
        Assert.Contains((20 - CameraViewPose.EyeReach, 20, 1), cells);
        Assert.Contains((20, 20, 2), cells);
        Assert.DoesNotContain((21, 20, 1), cells);
        Assert.DoesNotContain((20, 20, 3), cells);
        Assert.Empty(CameraViewPose.EyeCells((20, 20, 1), _map, new Dictionary<(int, int, int), ulong>(), (_, _, _) => false));
    }

    [Fact]
    public void ChangingOrClosingASelectionNeverRetainsTheOldTurfs()
    {
        UiNode Render(UiValue camera)
        {
            var data = UiValue.ObjectOf(("activeCamera", camera), ("mapRef", UiValue.Of("monitor")));
            var context = new TguiContext(1, "CameraConsole", "", 2, data, null, null);
            return CameraConsole.Content(context).Walk().Single(n => n.Kind == UiKind.ByondUi);
        }
        UiValue Signal(string id, string cells, bool live) => UiValue.ObjectOf(("ref", UiValue.Of(id)),
            ("status", UiValue.Of(live)), ("feedCells", UiValue.Of(cells)));
        UiNode first = Render(Signal("[0xa]", Pack((12, 4, 1)), true));
        UiNode next = Render(Signal("[0xb]", Pack((50, 7, 5)), true));
        Assert.Equal(first.MapRef, next.MapRef);
        Assert.Equal("[0xb]", next.MapFrom);
        Assert.Equal(Pack((50, 7, 5)), next.FeedCells);
        Assert.Empty(CameraViewPose.FeedCells(first.FeedCells, 50, 7, 5, _map));
        foreach (UiNode closed in new[] { Render(UiValue.Null), Render(Signal("[0xb]", Pack((50, 7, 5)), false)) })
        {
            Assert.Null(closed.MapFrom);
            Assert.Empty(closed.FeedCells);
        }
    }

    [Fact]
    public void ThePlayersOtherInterestAndMovingPicturesCannotFillAFeedHole()
    {
        var cells = CameraViewPose.FeedCells(Pack((20, 30, 3), (22, 30, 3)), 20, 30, 3, _map);
        var state = new EntityState(12, 1, 20, 30, 3, 1, "", 0, 0);
        var pose = new EntityPose(20.4f, 30, 3, 1);
        Assert.True(CameraViewPose.ContainsActor(cells, pose, state));
        Assert.False(CameraViewPose.ContainsActor(cells, pose with { X = 20.6f }, state));
        Assert.False(CameraViewPose.ContainsActor(cells, pose, state with { X = 21 }));
        Assert.False(CameraViewPose.ContainsActor(cells, pose, state with { Z = 1 }));
        Assert.False(CameraViewPose.ContainsActor(cells, pose with { Z = 1 }, state));
    }

    [Fact]
    public void AiAreaKeepsCameraStaticAndExcludesNeighbours()
    {
        var area = new ViewArea(18, null, 5, 3, 8, 3, 5);
        var chunks = new Dictionary<(int, int, int), ulong> { [(1, 1, 5)] = 0, [(8, 1, 4)] = 0 };
        var cells = CameraViewPose.AreaCells(area, _map, chunks, (x, y, z) => x == 6);
        Assert.Equal(2, cells.Count);
        Assert.Contains((5, 3, 5), cells);
        Assert.Contains((7, 3, 5), cells);
        Assert.DoesNotContain((6, 3, 5), cells);
        Assert.DoesNotContain((8, 3, 5), cells);
        chunks.Clear();
        Assert.Empty(CameraViewPose.AreaCells(area, _map, chunks, (_, _, _) => false));
        var popup = area with { ScreenId = 0, Map = "camera-[0x12]_map" };
        Assert.Empty(CameraViewPose.AreaCells(popup, _map, chunks, (_, _, _) => false));
        Assert.Equal(4, CameraViewPose.AreaCells(popup with { Map = "spypopup_map" }, _map, chunks, (_, _, _) => false).Count);
        Assert.Empty(CameraViewPose.AreaCells(area with { Z = 0 }, _map, chunks, (_, _, _) => false));
    }
}
