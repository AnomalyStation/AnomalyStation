using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ShuttleBlueprints;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ShuttleBlueprints.tsx: the shuttle blueprints' window
// (modules/shuttle/mobile_port/variants/custom/blueprints.dm ui_data and ui_static_data): with no shuttle linked, the direction of
// the shuttle to build from the frame the holder stands on and the link to the custom shuttle the holder stands in; with one linked, its
// areas (designate, rename, expand, release), the expansion with a frame and the clean-up of its empty space. A cyborg's database adds a
// dropdown of the shuttles it holds. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ShuttleBlueprints
{
    // tg: ShuttleBlueprints.tsx constants.ts Direction
    private const int North = 1, South = 2, East = 4, West = 8, AllDirections = 15;

    private static readonly string[] BuildProblems =
    {
        Tx.you_are_not_on_a_shuttle_frame.Text,
        Tx.there_are_too_many_custom_shuttles_curre.Text,
        Tx.this_frame_is_too_large.Text,
        Tx.this_frame_includes_the_apc_of_a.Text,
        Tx.this_frame_encroaches_on_an_area_custom.Text,
        Tx.this_frame_includes_an_apc_belonging_to.Text,
    };

    private static readonly string[] ExpandProblems =
    {
        Tx.you_must_be_standing_on_the_shuttle.Text,
        Tx.this_frame_is_not_adjacent_to_the.Text,
        Tx.this_frame_is_too_large.Text,
        Tx.this_frame_includes_the_apc_of_a.Text,
        Tx.this_frame_encroaches_on_an_area_custom.Text,
        Tx.this_frame_includes_an_apc_belonging_to.Text,
    };

    // tg: ShuttleBlueprints.tsx:216
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string linkedShuttle = data.Truthy("linkedShuttle") ? data.Str("linkedShuttle") : null;
        bool masterExists = data.Truthy("masterExists");
        bool isMaster = data.Truthy("isMaster");

        UiNode buttons = new UiNode(UiKind.Fragment);
        if (data.Field("shuttles") != null)
        {
            // tg: <Dropdown options={[{ displayText: 'None', value: 0 }, ...Object.entries(shuttles)]} selected={linkedShuttle ? shuttles[linkedShuttle] : 'None'}>
            List<(string Label, string Ref)> shuttles = UniqueLabels(data.Obj("shuttles"), Tx.none.Text);
            string selected = shuttles.Where(s => s.Ref == linkedShuttle).Select(s => s.Label).FirstOrDefault() ?? Tx.none.Text;
            buttons.With(new UiNode(UiKind.Dropdown)
            {
                Key = "shuttles",
                Options = new[] { "None" }.Concat(shuttles.Select(s => s.Label)).ToList(),
                TextValue = selected,
                OnSelected = value =>
                {
                    string picked = shuttles.Where(s => s.Label == value).Select(s => s.Ref).FirstOrDefault();
                    if (picked == null)
                        c.Act("unsetShuttle");
                    else
                        c.Act("switchShuttle", ("ref", picked));
                },
            });
        }
        if (linkedShuttle != null && !masterExists && !isMaster)
            buttons.With(c.ButtonConfirm("promote", new UiNode(UiKind.Button)
            {
                Key = "promote", Text = Tx.promote_to_master_blueprint.Text, OnClick = () => c.Act("promoteToMaster"),
            }));

        UiNode section = new UiNode(UiKind.Section) { Key = "shuttle", Fill = true, Buttons = buttons }
            .With(linkedShuttle != null ? Configuration(c) : Construction(c));

        // tg: ShuttleBlueprints.tsx:218  <Window width={450} height={340}>
        return c.Window(450, 340, null, section);
    }

    // tg: ShuttleBlueprints.tsx:91  DirectionPad
    // tg's Dropdowns pick by ref (option value); this one picks by text, so names that repeat (two "Unnamed Shuttle"s, a shuttle
    // named "None") get a number to stay apart.
    private static List<(string Label, string Ref)> UniqueLabels(IReadOnlyList<KeyValuePair<string, UiValue>> refsToNames, params string[] taken)
    {
        var used = new HashSet<string>(taken);
        var labels = new List<(string, string)>();
        foreach (var (reference, name) in refsToNames)
        {
            string label = name.AsStr();
            for (int n = 2; !used.Add(label); n++)
                label = name.AsStr() + " #" + n;
            labels.Add((label, reference));
        }
        return labels;
    }

    private static UiNode DirectionPad(string title, string tooltip, int enabledDirections, int selectedDirection, System.Action<int> onSelect)
    {
        UiNode Arrow(string key, int direction, string icon) => new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Button)
        {
            Key = key + "-button", Fluid = true, Icon = "arrow-" + icon,
            Selected = (selectedDirection & direction) != 0,
            Disabled = (enabledDirections & direction) == 0,
            OnClick = () => onSelect(direction),
        });
        return new UiNode(UiKind.Section) { Key = "direction-pad", Fill = true, Title = title, Tooltip = tooltip }.With(
            new UiNode(UiKind.Stack) { Key = "pad", Fill = true, Vertical = true, Align = "center", Justify = "center" }.With(
                Arrow("north", North, "up"),
                new UiNode(UiKind.StackItem) { Key = "middle" }.With(new UiNode(UiKind.Stack) { Key = "middle-row" }.With(
                    Arrow("west", West, "left"),
                    new UiNode(UiKind.StackItem) { Key = "gap", Width = "1rem" },
                    Arrow("east", East, "right"))),
                Arrow("south", South, "down")));
    }

    // tg: ShuttleBlueprints.tsx:132  VisualizationToggle
    private static UiNode VisualizationToggle(TguiContext c, bool visualizing, string key) => new UiNode(UiKind.Box)
    {
        Key = key, Text = Tx.visualization.Text,
        Tooltip = Tx.toggle_a_visualization_of_shuttle_frames.Text,
    }.With(new UiNode(UiKind.Button)
    {
        Key = key + "-button", Color = "transparent", Icon = visualizing ? "toggle-on" : "toggle-off",
        OnClick = () => c.Act("toggleVisualization"),
    });

    // tg: ShuttleBlueprints.tsx:153  ProblemsTooltip: the description, then the problems whose bit is set
    private static string ProblemsTooltip(string description, string problemHeader, int problems, string[] problemStrings)
    {
        if (problems == 0)
            return description;
        string text = description + "\n" + problemHeader;
        for (int i = 0; i < problemStrings.Length; i++)
            if ((problems & (1 << i)) != 0)
                text += "\n● " + problemStrings[i];
        return text;
    }

    // tg: ShuttleBlueprints.tsx:172  the size bar of the frame under the holder
    private static UiNode SizeBar(string key, double size, double maxShuttleSize) => new UiNode(UiKind.ProgressBar)
    {
        Key = key, Value = size, MinValue = 0, MaxValue = maxShuttleSize,
        Ranges = new[]
        {
            ("green", 0d, maxShuttleSize * 0.5),
            ("yellow", maxShuttleSize * 0.5, maxShuttleSize * 0.75),
            ("orange", maxShuttleSize * 0.75, maxShuttleSize),
            ("red", maxShuttleSize, double.PositiveInfinity),
        },
        Text = TguiFormat.JsNumber(size) + "/" + TguiFormat.JsNumber(maxShuttleSize),
    };

    // tg: ShuttleBlueprints.tsx:169  ShuttleConstruction
    private static UiNode Construction(TguiContext c)
    {
        UiValue data = c.Data;
        int shuttleDirection = c.UseState("shuttleDirection", North);
        bool onShuttleFrame = data.Truthy("onShuttleFrame");
        bool visualizing = data.Truthy("visualizing");
        bool tooManyShuttles = data.Truthy("tooManyShuttles");
        bool onCustomShuttle = data.Truthy("onCustomShuttle");
        bool masterExists = data.Truthy("masterExists");
        double size = data.Num("size");
        double maxShuttleSize = data.Num("maxShuttleSize");
        int problems = (int)data.Num("problems");

        UiNode build = c.ButtonConfirm("build", new UiNode(UiKind.Button)
        {
            Key = "build", Text = Tx.build_new_shuttle.Text,
            Disabled = !onShuttleFrame || tooManyShuttles || problems != 0,
            Tooltip = ProblemsTooltip(Tx.create_a_new_shuttle_using_a_shuttle.Text,
                Tx.the_following_problems_prevent_you_from.Text, problems, BuildProblems),
            OnClick = () => c.Act("tryBuildShuttle", ("dir", shuttleDirection)),
        });

        UiNode link = c.ButtonConfirm("link", new UiNode(UiKind.Button)
        {
            Key = "link", Text = Tx.connect_to_existing_shuttle.Text,
            Disabled = !onCustomShuttle || masterExists,
            Tooltip = onCustomShuttle
                ? masterExists
                    ? Tx.the_master_blueprint_for_this_shuttle_st.Text
                    : null
                : Tx.you_must_be_on_a_custom_shuttle.Text,
            OnClick = () => c.Act("tryLinkShuttle"),
        });

        UiNode actions = new UiNode(UiKind.Stack) { Key = "actions", Fill = true, Vertical = true, Align = "end", Justify = "space-between" }.With(
            new UiNode(UiKind.StackItem) { Key = "visualization" }.With(VisualizationToggle(c, visualizing, "visualization-toggle")),
            new UiNode(UiKind.StackItem) { Key = "build-item" }.With(new UiNode(UiKind.Stack) { Key = "build-stack", Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "build-button" }.With(build),
                onShuttleFrame ? new UiNode(UiKind.StackItem) { Key = "size" }.With(SizeBar("size-bar", size, maxShuttleSize)) : null)),
            new UiNode(UiKind.StackItem) { Key = "link-item" }.With(link));

        return new UiNode(UiKind.Stack) { Key = "construction", Justify = "space-around" }.With(
            new UiNode(UiKind.StackItem) { Key = "direction", Grow = 1 }.With(DirectionPad(Tx.shuttle_direction.Text,
                Tx.this_specifies_the_direction_that_the_sh.Text, AllDirections, shuttleDirection,
                dir => c.SetState("shuttleDirection", dir))),
            new UiNode(UiKind.StackItem) { Key = "actions-item" }.With(actions));
    }

    // tg: ShuttleBlueprints.tsx:268  ShuttleConfiguration
    private static UiNode Configuration(TguiContext c)
    {
        UiValue data = c.Data;
        string name = c.UseState("name", "");
        string mergeAreaName = c.UseState("mergeAreaName", "");
        string mergeAreaRef = c.UseState("mergeAreaRef", "");
        bool visualizing = data.Truthy("visualizing");
        bool onShuttleFrame = data.Truthy("onShuttleFrame");
        bool onShuttle = data.Truthy("onShuttle");
        bool inDefaultArea = data.Truthy("inDefaultArea");
        UiValue currentArea = data.Field("currentArea");
        string currentAreaName = currentArea.Str("name");
        string currentAreaRef = currentArea.Str("ref");
        List<(string Label, string Ref)> neighboringAreas = UniqueLabels(data.Obj("neighboringAreas"));
        var apcs = data.Obj("apcs");
        bool defaultApc = data.Truthy("defaultApc");
        bool apcInMergeRegion = data.Truthy("apcInMergeRegion");
        bool idle = data.Truthy("idle");
        bool isMaster = data.Truthy("isMaster");
        double size = data.Num("size");
        double maxShuttleSize = data.Num("maxShuttleSize");
        int problems = (int)data.Num("problems");
        bool ApcOf(string areaRef) => apcs.Any(a => a.Key == areaRef && a.Value.Truthy);
        bool removalApcConflict = defaultApc && ApcOf(currentAreaRef);
        bool mergeApcConflict = apcInMergeRegion && ApcOf(mergeAreaRef);
        bool tooLarge = size > maxShuttleSize;

        UiNode designate = c.ButtonConfirm("designate", new UiNode(UiKind.Button)
        {
            Key = "designate", Text = Tx.designate_new_area.Text, Disabled = !(onShuttle && inDefaultArea),
            Tooltip = onShuttle
                ? inDefaultArea
                    ? Tx.designate_a_room_within_the_shuttle_as.Text
                    : Tx.you_can_only_designate_a_new_area.Text
                : Tx.you_must_be_on_the_linked_shuttle.Text,
            OnClick = () => c.Act("createNewArea", ("name", name)),
        });
        UiNode rename = c.ButtonConfirm("rename", new UiNode(UiKind.Button)
        {
            Key = "rename", Text = Tx.rename_current_area.Text, Disabled = !onShuttle || inDefaultArea,
            Tooltip = onShuttle
                ? inDefaultArea ? Tx.you_cannot_rename_the_default_area.Text : null
                : Tx.you_must_be_on_the_linked_shuttle.Text,
            OnClick = () => c.Act("renameArea", ("name", name)),
        });
        UiNode merge = c.ButtonConfirm("merge", new UiNode(UiKind.Button)
        {
            Key = "merge", Text = Tx.expand_area.Text, Disabled = !(onShuttle && inDefaultArea) || mergeApcConflict,
            Tooltip = Loc.T(Tx.expand_the_selected_area_with_the_connec, onShuttle
                    ? inDefaultArea
                        ? mergeApcConflict
                            ? Tx.both_the_selected_area_and_the_region.Text
                            : ""
                        : Tx.you_can_only_expand_the_selected_area.Text
                    : Tx.you_must_be_on_the_linked_shuttle_2.Text),
            OnClick = () => c.Act("mergeIntoArea", ("area", mergeAreaRef)),
        });
        UiNode expand = c.ButtonConfirm("expand", new UiNode(UiKind.Button)
        {
            Key = "expand", Text = Tx.expand_shuttle_with_connected_frame.Text, Disabled = !(idle && onShuttleFrame) || problems != 0 || tooLarge,
            Tooltip = ProblemsTooltip(Tx.expand_the_linked_shuttle_with_an_adjace.Text,
                Tx.the_following_problems_prevent_you_from_2.Text, problems, ExpandProblems),
            OnClick = () => c.Act("expandWithFrame"),
        });
        UiNode release = c.ButtonConfirm("release", new UiNode(UiKind.Button)
        {
            Key = "release", Text = Tx.undesignate_area.Text, Disabled = !onShuttle || inDefaultArea || removalApcConflict,
            Tooltip = Loc.T(Tx.merge_the_current_area_into_the_default, onShuttle
                    ? inDefaultArea
                        ? Tx.you_are_already_in_the_default_area.Text
                        : removalApcConflict
                            ? Tx.both_the_current_and_default_areas_have.Text
                            : ""
                    : Tx.you_must_be_on_the_linked_shuttle_2.Text),
            OnClick = () => c.Act("releaseArea"),
        });
        UiNode cleanup = c.ButtonConfirm("cleanup", new UiNode(UiKind.Button)
        {
            Key = "cleanup", Text = Tx.clean_up_empty_space.Text, Disabled = !idle || !isMaster,
            Tooltip = Loc.T(Tx.remove_all_empty_space_from_the_shuttle, isMaster
                    ? idle
                        ? Tx.this_will_delete_any_areas_left_without.Text
                        : Tx.the_shuttle_must_be_idle_to_do.Text
                    : Tx.only_the_master_blueprint_can_do_this.Text),
            OnClick = () => c.Act("cleanupEmptyTurfs"),
        });

        UiNode areaDropdown = new UiNode(UiKind.Dropdown)
        {
            Key = "merge-area", Tooltip = Tx.select_area.Text,
            Options = neighboringAreas.Select(a => a.Label).ToList(),
            TextValue = mergeAreaName,
            OnSelected = value =>
            {
                c.SetState("mergeAreaName", value);
                c.SetState("mergeAreaRef", neighboringAreas.Where(a => a.Label == value).Select(a => a.Ref).FirstOrDefault() ?? "");
            },
        };

        return new UiNode(UiKind.Stack) { Key = "configuration", Fill = true, Vertical = true, Align = "center", Justify = "space-around" }.With(
            new UiNode(UiKind.StackItem) { Key = "current", TextAlign = "center" }.With(
                new UiNode(UiKind.Box) { Key = "current-label", Bold = true, FontSize = "150%", Text = Tx.current_area.Text },
                new UiNode(UiKind.Box) { Key = "current-name", Bold = true, FontSize = "117%", Text = onShuttle ? (inDefaultArea ? Tx.default_area.Text : currentAreaName) : Tx.not_on_shuttle.Text }),
            new UiNode(UiKind.StackItem) { Key = "naming" }.With(
                new UiNode(UiKind.Input) { Key = "area-name", Fluid = true, Tooltip = Tx.new_area_name.Text, TextValue = name, OnInput = value => c.SetState("name", value) },
                new UiNode(UiKind.Stack) { Key = "naming-buttons" }.With(
                    new UiNode(UiKind.StackItem) { Key = "designate-item" }.With(designate),
                    new UiNode(UiKind.StackItem) { Key = "rename-item" }.With(rename))),
            new UiNode(UiKind.StackItem) { Key = "merging", Width = "100%" }.With(
                new UiNode(UiKind.Stack) { Key = "merging-row", Fill = true, Justify = "center" }.With(
                    new UiNode(UiKind.StackItem) { Key = "area-item" }.With(areaDropdown),
                    new UiNode(UiKind.StackItem) { Key = "merge-item" }.With(merge))),
            new UiNode(UiKind.StackItem) { Key = "expansion" }.With(new UiNode(UiKind.Stack) { Key = "expansion-column", Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "expansion-row" }.With(new UiNode(UiKind.Stack) { Key = "expansion-buttons" }.With(
                    new UiNode(UiKind.StackItem) { Key = "expand-item" }.With(expand),
                    new UiNode(UiKind.StackItem) { Key = "visualization-item" }.With(VisualizationToggle(c, visualizing, "visualization-toggle")))),
                new UiNode(UiKind.StackItem) { Key = "expansion-size" }.With(onShuttleFrame ? SizeBar("size-bar", size, maxShuttleSize) : null))),
            new UiNode(UiKind.StackItem) { Key = "release-item" }.With(release),
            new UiNode(UiKind.StackItem) { Key = "cleanup-item" }.With(cleanup));
    }
}
