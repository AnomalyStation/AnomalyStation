using System.Net;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoBlob;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoBlob.tsx (the blob B3): the blob's info window,
// from /datum/antagonist/blob's ui_data (blob_antag.dm:55): the overview with the strain's name in its colour, the basics, the structures,
// the minions and the objectives. The lines that mix a coloured word into the text are the chat's HTML text (UiKind.Html, which reads
// inline color). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoBlob
{
    // tg: AntagInfoBlob.tsx:22
    private const string BlobColor = "#556b2f";

    private static string Span(string color, string text) => "<span style='color:" + WebUtility.HtmlEncode(color) + "'>" + WebUtility.HtmlEncode(text) + "</span>";

    // The chat's HTML text does not size itself to its lines in a scrolling section (as AntagInfoGlitch's): each line takes the height its
    // words wrap to in the 400 px window (about 52 characters a line of 13 px text, 21 px each).
    private static UiNode Line(string key, string html)
    {
        int characters = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", "")).Length;
        int lines = Math.Max(1, (characters + 51) / 52);
        return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Html) { Key = key, TextValue = html, Height = (lines * 21 + 4) + "px" });
    }

    // tg: AntagInfoBlob.tsx:24
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        return c.Window(400, 550, null,
            new UiNode(UiKind.Section) { Key = "blob", Fill = true, Scrollable = true }.With(
                Overview(data),
                new UiNode(UiKind.Divider) { Key = "divider" },
                Basics(),
                Structures(),
                Minions(),
                ObjectiveDisplay(data)));
    }

    // tg: AntagInfoBlob.tsx:41  Overview
    private static UiNode Overview(UiValue data)
    {
        string color = data.Str("color"), description = data.Str("description"), effects = data.Str("effects"), name = data.Str("name");
        var stack = new UiNode(UiKind.Stack) { Key = "overview", Vertical = true };
        if (string.IsNullOrEmpty(name))
        {
            return stack.With(
                new UiNode(UiKind.StackItem) { Key = "title" }.With(new UiNode(UiKind.Box) { Key = "title", Bold = true, FontSize = "14px", Color = BlobColor, Text = Tx.you_havent_revealed_your_true_form_yet.Text }),
                new UiNode(UiKind.StackItem) { Key = "pop" }.With(new UiNode(UiKind.Box) { Key = "pop", Wrap = true, Text = Tx.you_must_succumb_to_the_infection_find.Text }));
        }
        stack.With(
            new UiNode(UiKind.StackItem) { Key = "title" }.With(new UiNode(UiKind.Box) { Key = "title", Bold = true, FontSize = "24px", Color = BlobColor, Text = Tx.you_are_the_blob.Text }),
            new UiNode(UiKind.StackItem) { Key = "control" }.With(new UiNode(UiKind.Box) { Key = "control", Text = Tx.as_the_overmind_you_can_control_the.Text }),
            Line("reagent", Loc.T(Tx.your_blob_reagent_is, Span(color, name))),
            Line("description", Loc.T(Tx.the_reagent, Span(color, name), WebUtility.HtmlEncode(description))));
        if (!string.IsNullOrEmpty(effects))
            stack.With(Line("effects", Loc.T(Tx.the_reagent, Span(color, name), WebUtility.HtmlEncode(effects))));
        return stack;
    }

    private static UiNode Item(string key, string label, string text)
        => new UiNode(UiKind.LabeledItem) { Key = key, Label = label }.With(new UiNode(UiKind.Box) { Key = key, Wrap = true, Text = text });

    // tg: AntagInfoBlob.tsx:102  Basics
    private static UiNode Basics()
    {
        return new UiNode(UiKind.Collapsible) { Key = "basics", Title = Tx.the_basics.Text }.With(new UiNode(UiKind.LabeledList) { Key = "basics" }.With(
            Item("attacking", Tx.attacking.Text, Tx.you_can_expand_which_will_attack_people.Text),
            Item("placement", Tx.placement.Text, Tx.you_will_be_able_to_manually_place.Text),
            Item("hud", Tx.hud.Text, Tx.in_addition_to_the_buttons_on_your.Text),
            Item("shortcuts", Tx.shortcuts.Text, Tx.click_expand_blob_middle_mouse_click_ral.Text),
            Item("comms", Tx.comms.Text, Tx.attempting_to_talk_will_send_a_message.Text)));
    }

    // tg: AntagInfoBlob.tsx:138  Minions
    private static UiNode Minions()
    {
        return new UiNode(UiKind.Collapsible) { Key = "minions", Title = Tx.minions.Text }.With(new UiNode(UiKind.LabeledList) { Key = "minions" }.With(
            Item("blobbernauts", Tx.blobbernauts.Text, Tx.this_unit_can_be_produced_from_factories.Text),
            Item("spores", Tx.spores.Text, Tx.produced_automatically_from_factories_th.Text)));
    }

    // tg: AntagInfoBlob.tsx:157  Structures
    private static UiNode Structures()
    {
        return new UiNode(UiKind.Collapsible) { Key = "structures", Title = Tx.structures.Text }.With(
            new UiNode(UiKind.Box) { Key = "normal", Wrap = true, Text = Tx.normal_blobs_will_expand_your_reach_and.Text },
            new UiNode(UiKind.Box) { Key = "upgrade", Wrap = true, Text = Tx.you_can_upgrade_normal_blobs_into_the.Text },
            new UiNode(UiKind.Divider) { Key = "divider" },
            new UiNode(UiKind.LabeledList) { Key = "structures" }.With(
                Item("strong", Tx.strong_blobs.Text, Tx.strong_blobs_are_expensive_but_take_more.Text),
                Item("reflective", Tx.reflective_blobs.Text, Tx.upgrading_strong_blobs_creates_reflectiv.Text),
                Item("resource", Tx.resource_blobs.Text, Tx.blobs_which_produce_more_resources_for_y.Text),
                Item("factory", Tx.factory_blobs.Text, Tx.blobs_that_spawn_blob_spores_which_will.Text),
                Item("node", Tx.node_blobs.Text, Tx.blobs_which_grow_like_the_core_like.Text)));
    }

    // tg: AntagInfoBlob.tsx:196  ObjectiveDisplay
    private static UiNode ObjectiveDisplay(UiValue data)
    {
        string color = data.Str("color");
        var list = new UiNode(UiKind.LabeledList) { Key = "objectives" };
        IReadOnlyList<UiValue> objectives = data.Arr("objectives");
        for (int index = 0; index < objectives.Count; index++)
        {
            list.With(new UiNode(UiKind.LabeledItem) { Key = "objective" + index, Label = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Color = string.IsNullOrEmpty(color) ? "white" : color }
                .With(new UiNode(UiKind.Box) { Key = "explanation", Wrap = true, Text = objectives[index].Str("explanation") }));
        }
        return new UiNode(UiKind.Collapsible) { Key = "objectives", Title = Tx.objectives.Text }.With(list);
    }
}
