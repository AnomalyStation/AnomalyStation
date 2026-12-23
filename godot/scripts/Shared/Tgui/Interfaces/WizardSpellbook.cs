// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Spellbook
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_WizardSpellbook;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

public static class WizardSpellbook
{
    // DEVIATION(DV1017): the illustrated spellbook uses invocation headings.
    private static readonly (string Category, string Heading)[] Pages =
    {
        (Tx.offensive.Text, Tx.deadly_invocations.Text), (Tx.defensive.Text, Tx.defensive_invocations.Text),
        (Tx.mobility.Text, Tx.magical_transportation.Text), (Tx.assistance.Text, Tx.assistance_and_summoning.Text),
        (Tx.challenges.Text, Tx.challenges.Text), (Tx.perks.Text, Tx.perks.Text), (Tx.rituals.Text, Tx.rituals.Text),
    };

    // tg: Spellbook/Loadouts.tsx:15-63  the four loadouts: id, name, icon, author and blurb
    private static readonly (string Id, string Name, string Icon, string Author, string Blurb)[] Loadouts =
    {
        ("loadout_classic", Tx.the_classic_wizard.Text, "fire", Tx.archchancellor_gray.Text,
            Tx.this_is_the_classic_wizard_crazy_popular.Text),
        ("loadout_hammer", Tx.mjolnirs_power.Text, "hammer", Tx.jegudiel_worldshaker.Text,
            Tx.the_power_of_the_mighty_mjolnir_best.Text),
        ("loadout_army", Tx.fantastical_army.Text, "pastafarianism", Tx.prospero_spellstone.Text,
            Tx.why_kill_when_others_will_gladly_do.Text),
        ("loadout_tap", Tx.soul_tapper.Text, "skull", Tx.tom_the_empty.Text,
            Tx.embrace_the_dark_and_tap_into_your.Text),
    };

    // tg: Spellbook/Locked.tsx:22 and Spellbook/Loadouts.tsx:12  the loadout and randomize pages need all ten points
    private const double FullPoints = 10;

    public static UiNode Render(TguiContext c)
    {
        var points = c.Data.Num("points");
        var entries = c.Data.Arr("entries");
        var selected = c.UseState("category", "");
        var contents = new UiNode(UiKind.Stack) { Wrap = true };
        var rows = new UiNode(UiKind.Section);
        foreach (var (category, heading) in Pages)
        {
            var page = new UiNode(UiKind.Section) { Title = heading };
            // tg: Spellbook/constants.ts:53 and CategoryDisplay.tsx:46  the Challenges page is locked
            var locked = category == Tx.challenges.Text;
            if (locked)
                page.With(new UiNode(UiKind.Box) { Text = Tx.the_wizard_federation_has_locked_this_pa.Text, Color = "bad" });
            foreach (var entry in entries)
                if (entry.Str("cat") == category)
                    page.With(Row(c, entry, points, locked));
            if (page.Children.Count == (locked ? 1 : 0))
                continue;
            contents.With(new UiNode(UiKind.Button) { Key = category, Text = heading, Selected = selected == category,
                OnClick = () => c.SetState("category", selected == category ? "" : category) });
            if (selected == "" || selected == category)
                rows.With(page);
        }
        var notEnough = points < FullPoints;
        var random = new UiNode(UiKind.Stack) { Vertical = true };
        // tg: Spellbook/Randomize.tsx:12-48
        foreach (var (action, title, icon, color, blurb) in new[]
        {
            ("semirandomize", Tx.semi_randomize.Text, "dice-three", (string)null,
                $"Semi-Randomize will ensure you at least get some mobility and lethality. Guaranteed to have {c.Data.Num("semi_random_bonus")} points worth of spells."),
            ("randomize", Tx.full_random.Text, "dice", "black",
                $"Full Random will give you anything. There's no going back, either! Guaranteed to have {c.Data.Num("full_random_bonus")} points worth of spells."),
        })
        {
            var button = c.ButtonConfirm(action, new UiNode(UiKind.Button) { Text = title, Icon = icon, Color = color, Disabled = notEnough,
                OnClick = () => c.Act(action) });
            if (c.UseState("confirm:" + action, false))
                button.Text = Tx.cowabunga_it_is.Text;
            random.With(new UiNode(UiKind.Box) { Text = blurb, Wrap = true }, button);
        }
        var loadouts = new UiNode(UiKind.Section) { Title = Tx.wizard_approved_loadouts.Text };
        if (notEnough)
            loadouts.With(new UiNode(UiKind.Box) { Text = Tx.you_do_not_have_enough_points_to.Text, Color = "purple" });
        foreach (var (id, name, icon, author, blurb) in Loadouts)
        {
            var buy = c.ButtonConfirm(id, new UiNode(UiKind.Button) { Text = Tx.purchase_loadout.Text, Icon = icon, Disabled = notEnough,
                OnClick = () => c.Act("purchase_loadout", ("id", id)) });
            if (c.UseState("confirm:" + id, false))
            {
                buy.Text = Tx.confirm_purchase.Text;
                buy.Color = "good";
            }
            loadouts.With(new UiNode(UiKind.Section) { Key = $"loadout:{id}", Title = name }.With(
                new UiNode(UiKind.Box) { Text = blurb, Wrap = true }, buy, new UiNode(UiKind.Box) { Text = Loc.T(Tx.added_by, author) }));
        }
        // The window scroller sizes its body from the spell rows.
        var book = new UiNode(UiKind.Stack) { Vertical = true }.With(
            new UiNode(UiKind.Section) { Title = Loc.T(Tx.spell_points, points) }.With(contents, random),
            rows, loadouts);
        return c.Window(680, 510, null, book);
    }

    private static UiNode Row(TguiContext c, UiValue entry, double points, bool locked)
    {
        var reference = entry.Str("ref");
        var name = entry.Str("name");
        var buyword = entry.Str("buyword");
        var cost = entry.Num("cost");
        // tg: SpellTabDisplay.tsx:23-37 getTimeOrCat, :55-77 the points and the garb tooltip
        var times = entry.Num("times");
        var cooldown = entry.Num("cooldown");
        var detail = new List<string>
        {
            entry.Str("cat") == "Rituals" ? times > 0 ? $"Cast {times} times." : Tx.not_cast_yet.Text : cooldown > 0 ? $"{cooldown}s Cooldown" : "",
            $"{cost} points",
        };
        if (buyword == "Learn")
            detail.Add(entry.Truthy("requires_wizard_garb") ? Tx.requires_wizard_garb.Text : Tx.can_be_cast_without_wizard_garb.Text);
        var actions = new UiNode(UiKind.Stack) { Wrap = true }.With(new UiNode(UiKind.Button) { Key = reference,
            Text = $"{buyword} {name} ({cost})",
            Icon = buyword switch { "Learn" => "plus", "Summon" => "hat-wizard", "Cast" => "meteor", _ => null },
            Disabled = locked || points < cost, OnClick = () => c.Act("purchase", ("spellref", reference)) });
        // tg: SpellTabDisplay.tsx:107-124
        if (entry.Truthy("refundable"))
            actions.With(new UiNode(UiKind.Button) { Key = $"refund:{reference}", Text = Loc.T(Tx.refund, name), Icon = "arrow-left",
                Disabled = locked, OnClick = () => c.Act("refund", ("spellref", reference)) });
        else
            actions.With(new UiNode(UiKind.Box) { Key = $"norefund:{reference}", Text = Tx.no_refunds.Text });

        var content = new UiNode(UiKind.Stack) { Vertical = true }.With(actions,
            new UiNode(UiKind.Box) { Text = string.Join(" · ", detail.Where(part => part.Length > 0)), Wrap = true },
            new UiNode(UiKind.Box) { Text = entry.Str("desc"), Wrap = true });
        var row = new UiNode(UiKind.Stack);
        // DEVIATION(DV1017): show the existing action, item or perk picture alongside the description.
        if (entry.Str("icon") is { Length: > 0 } icon && entry.Str("icon_state", null) is { } state)
            row.With(new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Box) { DmIcon = icon, DmIconState = state }));
        return new UiNode(UiKind.Section).With(row.With(new UiNode(UiKind.StackItem) { Grow = 1 }.With(content)));
    }
}
