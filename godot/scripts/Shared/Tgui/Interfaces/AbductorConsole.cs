using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AbductorConsole;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AbductorConsole.tsx: the abductors' ship console. The
// "Abductsoft 3000" tab is tg's GenericUplink over the console's gear (priced in credits, with the collected samples), the "Mission
// Settings" tab holds the emergency teleporter and the agent vest's settings. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AbductorConsole
{
    // tg: AbductorConsole.tsx:37
    public static UiNode Render(TguiContext c)
    {
        int tab = c.UseState("tab", 1);
        c.WindowTheme = "abductor";
        return c.Window(600, 532, null,
            new UiNode(UiKind.Tabs) { Key = "tabs" }.With(
                new UiNode(UiKind.Tab) { Key = "tab1", Icon = "list", Selected = tab == 1, OnClick = () => c.SetState("tab", 1), Text = Tx.abductsoft_3000.Text },
                new UiNode(UiKind.Tab) { Key = "tab2", Icon = "list", Selected = tab == 2, OnClick = () => c.SetState("tab", 2), Text = Tx.mission_settings.Text }),
            tab == 1 ? Abductsoft(c) : null,
            tab == 2 ? new UiNode(UiKind.Fragment) { Key = "settings" }.With(EmergencyTeleporter(c), VestSettings(c)) : null);
    }

    // tg: AbductorConsole.tsx:73
    private static UiNode Abductsoft(TguiContext c)
    {
        UiValue data = c.Data;
        if (!data.Truthy("experiment"))
            return new UiNode(UiKind.NoticeBox) { Key = "noexperiment", Color = "bad", Text = Tx.no_experiment_machine_detected.Text };

        double credits = data.Num("credits");
        var categoriesList = new List<string>();
        var items = new List<Uplink.Item>();
        foreach (UiValue category in data.Arr("categories"))
        {
            categoriesList.Add(category.Str("name"));
            foreach (UiValue item in category.Arr("items"))
            {
                double cost = item.Num("cost");
                items.Add(new Uplink.Item(
                    Id: item.Str("name"),
                    Name: item.Str("name"),
                    Icon: item.Str("icon"),
                    IconState: item.Str("icon_state"),
                    Category: category.Str("name"),
                    Desc: item.Str("desc"),
                    LockOthers: false,
                    Cost: Loc.T(Tx.credits, TguiFormat.JsNumber(cost)),
                    PopulationTooltip: "",
                    InsufficientPopulation: false,
                    Disabled: credits < cost,
                    Ref: null));
            }
        }

        return new UiNode(UiKind.Fragment) { Key = "abductsoft" }.With(
            new UiNode(UiKind.Section) { Key = "samples" }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.collected_samples.Text, Text = TguiFormat.JsNumber(data.Num("points")) })),
            Uplink.GenericUplink(c, Loc.T(Tx.credits, TguiFormat.JsNumber(credits)), categoriesList, items, item => c.Act("buy", ("name", item.Name))));
    }

    // tg: AbductorConsole.tsx:121
    private static UiNode EmergencyTeleporter(TguiContext c)
    {
        UiValue data = c.Data;
        if (!data.Truthy("pad"))
            return new UiNode(UiKind.NoticeBox) { Key = "nopad", Color = "bad", Text = Tx.no_telepad_detected.Text };
        bool gizmo = data.Truthy("gizmo");
        return new UiNode(UiKind.Section)
        {
            Key = "teleport",
            Title = Tx.emergency_teleport.Text,
            Buttons = new UiNode(UiKind.Button) { Key = "send", Icon = "exclamation-circle", Text = Tx.activate.Text, Color = "bad", OnClick = () => c.Act("teleporter_send") },
        }.With(
            new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Label = Tx.mark_retrieval.Text }.With(
                    new UiNode(UiKind.Button)
                    {
                        Key = "retrieve",
                        Icon = gizmo ? "user-plus" : "user-slash",
                        Disabled = !gizmo,
                        OnClick = () => c.Act("teleporter_retrieve"),
                        Text = gizmo ? Tx.retrieve.Text : Tx.no_mark.Text,
                    })));
    }

    // tg: AbductorConsole.tsx:155
    private static UiNode VestSettings(TguiContext c)
    {
        UiValue data = c.Data;
        if (!data.Truthy("vest"))
            return new UiNode(UiKind.NoticeBox) { Key = "novest", Color = "bad", Text = Tx.no_agent_vest_detected.Text };
        bool vest_lock = data.Truthy("vest_lock");
        bool stealth = data.Num("vest_mode") == 1;
        return new UiNode(UiKind.Section)
        {
            Key = "vest",
            Title = Tx.agent_vest_settings.Text,
            Buttons = new UiNode(UiKind.Button) { Key = "lock", Icon = vest_lock ? "lock" : "unlock", OnClick = () => c.Act("toggle_vest"), Text = vest_lock ? Tx.locked.Text : Tx.unlocked.Text },
        }.With(
            new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Label = Tx.mode.Text }.With(
                    new UiNode(UiKind.Button) { Key = "mode", Icon = stealth ? "eye-slash" : "fist-raised", OnClick = () => c.Act("flip_vest"), Text = stealth ? Tx.stealth.Text : Tx.combat.Text }),
                new UiNode(UiKind.LabeledItem) { Label = Tx.disguise.Text }.With(
                    new UiNode(UiKind.Button) { Key = "disguise", Icon = "user-secret", OnClick = () => c.Act("select_disguise"), Text = Tx.select.Text })));
    }
}
