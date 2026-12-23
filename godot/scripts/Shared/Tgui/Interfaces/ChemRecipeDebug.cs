using System.Globalization;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ChemRecipeDebug;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ChemRecipeDebug.tsx, the admins' chemical reaction tester: the
// environment (temperature, pH and purity it forces, the volume multiplier), the reaction to play and how to step through them, the edit of a
// reaction's numbers with its export, the reactions running in the tester and the buffer's contents.
// DEVIATION(DV1051): the beaker panels (the reaction display and the buffer) are lists and numbers, not the shared chemistry gauges; the buffer has an
// Eject button (tg's window reaches the same act through its beaker display).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ChemRecipeDebug
{
    // tg: ChemRecipeDebug.tsx:19
    private static readonly string[] TempModes = { Tx.reaction_temp.Text, Tx.forced_temp.Text, Tx.minimum_temp.Text, Tx.optimal_temp.Text, Tx.overheat_temp.Text };
    private static readonly string[] ReactionModes = { Tx.next_reaction.Text, Tx.previous_reaction.Text, Tx.pick_reaction.Text };
    private static readonly string[] ReactionVars =
    {
        Tx.required_temp.Text, Tx.optimal_temp.Text, Tx.overheat_temp.Text, Tx.optimal_min_ph.Text, Tx.optimal_max_ph.Text, Tx.ph_range.Text, Tx.temp_exp_factor.Text, Tx.ph_exp_factor.Text,
        Tx.thermic_constant.Text, Tx.h_ion_release.Text, Tx.rate_up_limit.Text, Tx.purity_min.Text,
    };

    private static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    // tg: ChemRecipeDebug.tsx:70
    public static UiNode Render(TguiContext c)
    {
        UiValue d = c.Data;
        string tab = c.UseState("tab", Tx.environment.Text);
        UiValue beaker = d.Field("beaker");
        bool hasBeaker = beaker != null && !beaker.IsNull;
        UiValue edit = d.Field("editReaction");
        bool hasEdit = edit != null && !edit.IsNull;

        UiNode Number(string key, double value, double min, double max, double step, string act, bool floats = true) => new UiNode(UiKind.NumberInput)
        {
            Key = key, Value = value, MinValue = min, MaxValue = max, Step = step, AllowFloats = floats, CommitOnly = true, Width = "80px", OnChange = v => c.Act(act, ("target", v)),
        };
        UiNode Item(string label, params UiNode[] content) => new UiNode(UiKind.LabeledItem) { Key = "item:" + label, Label = label }.With(content);

        UiNode body;
        if (tab == Tx.environment.Text)
        {
            body = new UiNode(UiKind.LabeledList) { Key = "environment" }.With(
                Item(Tx.temperature.Text, Number("forced-temp", d.Num("forced_temp"), 0, 1000, 1, "forced_temp"),
                    new UiNode(UiKind.Dropdown) { Key = "temp-mode", Options = TempModes, TextValue = TempModes[(int)Math.Clamp(d.Num("temp_mode"), 0, TempModes.Length - 1)], OnSelected = v => c.Act("temp_mode", ("target", v)) }),
                Item("pH", Number("forced-ph", d.Num("forced_ph"), 0, 14, 0.1, "forced_ph"),
                    new UiNode(UiKind.Button) { Key = "toggle-ph", Checkbox = d.Truthy("use_forced_ph"), Text = Tx.force_ph.Text, OnClick = () => c.Act("toggle_forced_ph") }),
                Item(Tx.purity.Text, Number("forced-purity", d.Num("forced_purity"), 0, 1, 0.01, "forced_purity"),
                    new UiNode(UiKind.Button) { Key = "toggle-purity", Checkbox = d.Truthy("use_forced_purity"), Text = Tx.force_purity.Text, OnClick = () => c.Act("toggle_forced_purity") }),
                Item(Tx.volume_multiplier.Text, Number("volume-multiplier", d.Num("volume_multiplier"), 1, 100, 1, "volume_multiplier", floats: false)));
        }
        else if (tab == Tx.reactions.Text)
        {
            body = new UiNode(UiKind.LabeledList) { Key = "reactions" }.With(
                Item(Tx.reaction.Text, new UiNode(UiKind.Box) { Key = "current", Text = d.Str("current_reaction_name") },
                    new UiNode(UiKind.Button) { Key = "pick-reaction", Icon = "search", Text = Tx.pick.Text, OnClick = () => c.Act("pick_reaction") }),
                Item(Tx.mode.Text, new UiNode(UiKind.Dropdown) { Key = "reaction-mode", Options = ReactionModes, TextValue = ReactionModes[(int)Math.Clamp(d.Num("current_reaction_mode"), 0, ReactionModes.Length - 1)], OnSelected = v => c.Act("reaction_mode", ("target", v)) }),
                Item(Tx.play.Text, new UiNode(UiKind.Button) { Key = "start", Icon = "play", Color = "good", Text = Tx.start.Text, OnClick = () => c.Act("start_reaction") }));
        }
        else
        {
            body = new UiNode(UiKind.LabeledList) { Key = "editing" }.With(
                Item(Tx.reaction.Text, new UiNode(UiKind.Box) { Key = "edit-name", Text = hasEdit ? edit.Str("name") : Tx.none.Text },
                    new UiNode(UiKind.Button) { Key = "edit-reaction", Icon = "search", Text = Tx.select.Text, OnClick = () => c.Act("edit_reaction") }),
                Item(Tx.variable.Text, new UiNode(UiKind.Dropdown) { Key = "edit-var", Options = ReactionVars, TextValue = hasEdit ? edit.Str("editVar") : "", Disabled = !hasEdit, OnSelected = v => c.Act("edit_var", ("target", v)) }),
                Item(Tx.value.Text, hasEdit ? Number("edit-value", edit.Num("editValue"), -100000, 100000, 0.01, "edit_value") : new UiNode(UiKind.Box) { Key = "edit-value-none", Text = "-" },
                    new UiNode(UiKind.Button) { Key = "reset-value", Icon = "undo", Disabled = !hasEdit, Text = Tx.reset.Text, OnClick = () => c.Act("reset_value") }),
                Item(Tx.export.Text, new UiNode(UiKind.Button) { Key = "export", Color = "green", Icon = "save", Text = Tx.export.Text, Disabled = !hasEdit, OnClick = () => c.Act("export") }));
        }

        var tabs = new UiNode(UiKind.Tabs) { Key = "tabs" };
        foreach ((string name, string label) in new[] { (Tx.environment.Text, Tx.environment.Text), (Tx.reactions.Text, Tx.reactions.Text), (Tx.editing.Text, Tx.edit_reactions.Text) })
        {
            string at = name;
            tabs.With(new UiNode(UiKind.Tab) { Key = "tab:" + name, Selected = tab == name, Text = label, OnClick = () => c.SetState("tab", at) });
        }

        var running = new List<UiNode>();
        foreach (UiValue r in d.Arr("activeReactions"))
        {
            string text = r.Str("name") + ": " + F(r.Num("reactedVol")) + " / " + F(r.Num("targetVol")) + "u, quality " + F(r.Num("quality")) + " (purity needs " + F(r.Num("minPure")) + ")"
                + (r.Truthy("overheat") ? Tx.overheating.Text : "");
            running.Add(new UiNode(UiKind.Box) { Key = "run:" + r.Str("name"), Color = r.Truthy("danger") ? "bad" : "good", Text = text });
        }
        if (running.Count == 0)
            running.Add(new UiNode(UiKind.Box) { Key = "run-none", Color = "label", Text = d.Truthy("isReacting") ? Tx.reacting.Text : Tx.no_reaction_is_running.Text });

        var buffer = new List<UiNode>();
        if (hasBeaker)
        {
            buffer.Add(new UiNode(UiKind.Box) { Key = "variables", Text = Loc.T(Tx.temperature_k_ph_purity_u, F(beaker.Num("currentTemp")), F(beaker.Num("pH")), F(beaker.Num("purity")), F(beaker.Num("currentVolume")), F(beaker.Num("maxVolume"))) });
            foreach (UiValue item in beaker.Arr("contents"))
                buffer.Add(new UiNode(UiKind.Box) { Key = "content:" + item.Str("name"), Text = item.Str("name") + ": " + F(item.Num("volume")) });
        }
        else
            buffer.Add(new UiNode(UiKind.Box) { Key = "buffer-none", Color = "label", Text = Tx.the_buffer_is_empty.Text });

        c.WindowTheme = "admin";
        return c.Window(500, 600, Tx.chemical_reaction_tester.Text, new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "controls" }.With(new UiNode(UiKind.Section) { Title = Tx.controls.Text }.With(tabs, body)),
            new UiNode(UiKind.StackItem) { Key = "running", Grow = 1 }.With(new UiNode(UiKind.Section) { Title = Tx.reactions.Text, Fill = true, Scrollable = true }.With(running)),
            new UiNode(UiKind.StackItem) { Key = "buffer", Grow = 1 }.With(new UiNode(UiKind.Section)
            {
                Title = Tx.internal_buffer.Text, Fill = true, Scrollable = true,
                Buttons = new UiNode(UiKind.Button) { Key = "eject", Icon = "eject", Text = Tx.eject.Text, OnClick = () => c.Act("eject") },
            }.With(buffer))));
    }
}
