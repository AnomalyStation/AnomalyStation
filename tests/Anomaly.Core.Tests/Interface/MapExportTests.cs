using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Interface;

/// <summary>
/// tg's map export (map_export.dm): an area written as an .as3dmap carries its objects and the vars their get_save_vars name; the text parses
/// back, and the saved vars set on fresh objects give the same values.
/// </summary>
public class MapExportTests
{
    private static AudioRoom Room(ulong seed) => new(12, 9, seed: seed);

    private static MapDocument Export(AudioRoom r, int x1, int y1, int x2, int y2, float flags = 16777215)
        => r.In(() => MapDocument.Parse(write_map(x1, y1, 1, x2, y2, 1, flags).ToText(), "export"));

    private static MapMember? Member(MapDocument doc, int x, int y, string path)
        => doc[x, y, 1].Members.Where(m => m.Path == path).Select(m => (MapMember?)m).FirstOrDefault();

    private static string Var(MapMember? member, string name)
        => member.Value.Overrides.Where(o => o.Var == name).Select(o => o.Value.Literal).FirstOrDefault();

    [Fact]
    public void AnExportedAreaReloadsWithTheSameObjectsAndSavedVars()
    {
        var r = Room(19340);
        obj_machinery_door_airlock door = null;
        obj_machinery_button button = null;
        obj_item_stack_sheet_iron sheets = null;
        obj_structure_noticeboard board = null;
        r.In(() =>
        {
            door = Dm.@new<obj_machinery_door_airlock>(locate(3, 3, 1));
            door.name = "Test Door";
            door.welded = 1;
            button = Dm.@new<obj_machinery_button>(locate(4, 3, 1));
            button.id = "btn7";
            sheets = Dm.@new<obj_item_stack_sheet_iron>(locate(5, 3, 1));
            sheets.amount = 7;
            board = Dm.@new<obj_structure_noticeboard>(locate(6, 3, 1));
            Dm.@new<obj_item_paper>(board);
        });

        MapDocument doc = Export(r, 3, 3, 6, 3);

        Assert.Equal(4, doc.Width);
        MapMember? airlock = Member(doc, 1, 1, "/obj/machinery/door/airlock");
        Assert.NotNull(airlock);
        Assert.Equal("\"Test Door\"", Var(airlock, "name"));
        Assert.Null(Var(airlock, "icon_state")); // airlocks ignore icon_state
        Assert.NotNull(Member(doc, 1, 1, "/obj/effect/mapping_helpers/airlock/welded")); // the welded door's helper
        Assert.Equal("\"btn7\"", Var(Member(doc, 2, 1, "/obj/machinery/button"), "id"));
        Assert.Equal("7", Var(Member(doc, 3, 1, "/obj/item/stack/sheet/iron"), "amount"));
        Assert.NotNull(Member(doc, 4, 1, "/obj/item/paper")); // the pinned paper is written beside its board

        // reload: the saved vars set on new objects read back the same
        r.In(() =>
        {
            var fresh = Dm.@new<obj_item_stack_sheet_iron>(locate(8, 5, 1));
            MapMember saved = Member(doc, 3, 1, "/obj/item/stack/sheet/iron").Value;
            foreach (MapOverride o in saved.Overrides)
                Assert.True(MapVars.TrySet(fresh, o.Var, o.Value.ToDm(), out string error), error);
            Assert.Equal(7, Dm.num(fresh.amount));
            var freshDoor = Dm.@new<obj_machinery_door_airlock>(locate(8, 6, 1));
            foreach (MapOverride o in airlock.Value.Overrides)
                Assert.True(MapVars.TrySet(freshDoor, o.Var, o.Value.ToDm(), out string error), error);
            Assert.Equal("Test Door", freshDoor.name);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheSaveFlagsLeaveOutWhatTheyDoNotSave()
    {
        var r = Room(19341);
        r.In(() => Dm.@new<obj_machinery_button>(locate(4, 3, 1)).id = "x");
        MapDocument all = Export(r, 4, 3, 4, 3);
        MapDocument noObjects = Export(r, 4, 3, 4, 3, 16777215 - SAVE_OBJECTS);
        MapDocument noAreas = Export(r, 4, 3, 4, 3, 16777215 - SAVE_AREAS);
        Assert.NotNull(Member(all, 1, 1, "/obj/machinery/button"));
        Assert.Null(Member(noObjects, 1, 1, "/obj/machinery/button"));
        Assert.NotNull(Member(noAreas, 1, 1, "/area/template_noop"));
        Assert.Null(Member(all, 1, 1, "/area/template_noop"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ATextCannotCloseItsOwnValueOrBreakTheLine()
    {
        var r = Room(19342);
        r.In(() =>
        {
            Assert.Equal("\"abc\"", tgm_encode("a{b}\"c,\n"));
            Assert.Equal("12.5", tgm_encode(12.5f));
            Assert.Equal("null", tgm_encode(null));
            Assert.Equal("list(1, \"a\" = 2)", tgm_encode(Dm.list(1f, "a").Also(l => l["a"] = 2f)));
            Assert.Equal("evil.as3dmap", sanitize_filename("e/vi\\l?.as3dmap"));
        });
    }
}

internal static class ListExt
{
    internal static DmList Also(this DmList list, Action<DmList> set)
    {
        set(list);
        return list;
    }
}
