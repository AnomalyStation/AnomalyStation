using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_SparringContract;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/SparringContract.tsx: the sparring contract's window
// (/obj/item/sparring_contract's ui_data and ui_static_data, sparring_contract.dm): the terms (weapons, arena, stakes), the two
// signatures and the fight button. The terms picked but not signed yet are the window's own state (tg's useState). Engine-free
// (compiled into the tests too). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class SparringContract
{
    // tg: SparringContract.tsx:13
    private static readonly string[] weaponlist =
    {
        Tx.fist_fight.Text,
        Tx.ceremonial_weapons.Text,
        Tx.melee_only.Text,
        Tx.any_weapons.Text,
    };

    // tg: SparringContract.tsx:20
    private static readonly string[] stakelist = { Tx.no_stakes.Text, Tx.holy_match.Text, Tx.money_match.Text, Tx.your_soul.Text };

    // tg: SparringContract.tsx:22
    private static readonly string[] weaponblurb =
    {
        Tx.you_will_fight_with_your_fists_only.Text,
        Tx.you_can_only_fight_with_ceremonial_weapo.Text,
        Tx.you_can_fight_with_weapons_or_fists.Text,
        Tx.you_can_fight_with_any_and_all.Text,
    };

    // tg: SparringContract.tsx:29
    private static readonly string[] stakesblurb =
    {
        Tx.no_stakes_just_for_fun_who_doesnt.Text,
        Tx.a_match_for_the_chaplains_deity_the.Text,
        Tx.a_match_with_money_on_the_line.Text,
        Tx.a_lethal_match_with_the_losers_soul.Text,
    };

    private static string At(string[] list, int oneBased) => oneBased >= 1 && oneBased <= list.Length ? list[oneBased - 1] : null;

    // tg: SparringContract.tsx:48
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        int set_weapon = (int)data.Num("set_weapon", 1);
        string set_area = data.Str("set_area");
        int set_stakes = (int)data.Num("set_stakes", 1);
        List<string> possible_areas = data.Arr("possible_areas").Select(a => a.AsStr()).ToList();
        string left_sign = data.Str("left_sign");
        string right_sign = data.Str("right_sign");
        bool in_area = data.Truthy("in_area");
        bool no_chaplains = data.Truthy("no_chaplains");
        int stakes_holy_match = (int)data.Num("stakes_holy_match");
        // tg: SparringContract.tsx:61  const [weapon, setWeapon] = useState(set_weapon); [area, setArea]; [stakes, setStakes]
        int weapon = c.UseState("weapon", set_weapon);
        string area = c.UseState("area", set_area);
        int stakes = c.UseState("stakes", set_stakes);
        bool bothSigned = left_sign != "none" && right_sign != "none";

        UiNode SignSlot(string key, string sign, bool left) =>
            new UiNode(UiKind.StackItem) { Key = key, Grow = 1, FontSize = sign != "none" ? "14px" : null }.With(sign == "none"
                ? new UiNode(UiKind.Button)
                {
                    Key = "sign",
                    Icon = "pen",
                    Text = Tx.sign_here.Text,
                    OnClick = () =>
                    {
                        if (left)
                            c.Act("sign", ("weapon", weapon), ("area", area), ("stakes", stakes), ("sign_position", "left"));
                        else
                            c.Act("sign", ("weapon", weapon), ("area", area), ("stakes", stakes));
                    },
                }
                : new UiNode(UiKind.Box) { Key = "signature", Text = sign });

        // tg: SparringContract.tsx:67  <Window width={420} height={380}><Window.Content><Section fill><Stack vertical fill>
        return c.Window(420, 380, null,
            new UiNode(UiKind.Section) { Key = "contract", Fill = true }.With(
                new UiNode(UiKind.Stack) { Key = "root", Vertical = true, Fill = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "weapons" }.With(new UiNode(UiKind.Stack) { Key = "stack", Vertical = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "head" }.With(new UiNode(UiKind.Stack) { Key = "row", Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "label", Grow = 1, FontSize = "16px", Text = Tx.weapons.Text },
                            new UiNode(UiKind.StackItem) { Key = "info" }.With(new UiNode(UiKind.Button)
                            {
                                Key = "contract",
                                Icon = "info",
                                Text = Tx.contract.Text,
                                Tooltip = Tx.the_chaplains_deity_wishes_for_honorable.Text,
                            }))),
                        new UiNode(UiKind.StackItem) { Key = "dropdown" }.With(new UiNode(UiKind.Dropdown)
                        {
                            Key = "pick:weapon",
                            Width = "100%",
                            Options = weaponlist,
                            TextValue = At(weaponlist, weapon),
                            OnSelected = value => c.SetState("weapon", System.Array.IndexOf(weaponlist, value) + 1),
                        }),
                        new UiNode(UiKind.StackItem) { Key = "blurb" }.With(BlockQuote("text", At(weaponblurb, weapon))))),
                    new UiNode(UiKind.StackItem) { Key = "arena" }.With(new UiNode(UiKind.Stack) { Key = "stack", Vertical = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "label", FontSize = "16px", Text = Tx.arena.Text },
                        new UiNode(UiKind.StackItem) { Key = "dropdown" }.With(new UiNode(UiKind.Dropdown)
                        {
                            Key = "pick:area",
                            Width = "100%",
                            Options = possible_areas,
                            TextValue = area,
                            OnSelected = value => c.SetState("area", value),
                        }),
                        new UiNode(UiKind.StackItem) { Key = "blurb" }.With(BlockQuote("text", "This fight will take place in the " + area + ". Leaving the arena mid-fight is a violation.")))),
                    new UiNode(UiKind.StackItem) { Key = "stakes" }.With(new UiNode(UiKind.Stack) { Key = "stack", Vertical = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "label", FontSize = "16px", Text = Tx.stakes.Text },
                        new UiNode(UiKind.StackItem) { Key = "dropdown" }.With(new UiNode(UiKind.Dropdown)
                        {
                            Key = "pick:stakes",
                            Width = "100%",
                            Options = stakelist,
                            TextValue = At(stakelist, stakes),
                            OnSelected = value => c.SetState("stakes", System.Array.IndexOf(stakelist, value) + 1),
                        }),
                        new UiNode(UiKind.StackItem) { Key = "blurb" }.With(BlockQuote("text", At(stakesblurb, stakes))))),
                    new UiNode(UiKind.StackItem) { Key = "signatures", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "row", TextAlign = "center" }.With(
                        SignSlot("left", left_sign, true),
                        new UiNode(UiKind.StackItem) { Key = "vs", FontSize = "16px", Text = Tx.vs.Text },
                        SignSlot("right", right_sign, false))),
                    new UiNode(UiKind.StackItem) { Key = "footer" }.With(new UiNode(UiKind.Stack) { Key = "row", Fill = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "actions", Grow = 1 }.With(
                            new UiNode(UiKind.Button)
                            {
                                Key = "fight",
                                Icon = "fist-raised",
                                Text = Tx.fight.Text,
                                Disabled = !in_area || (no_chaplains && set_stakes == stakes_holy_match),
                                OnClick = () => c.Act("fight"),
                            },
                            new UiNode(UiKind.Button)
                            {
                                Key = "clear",
                                Icon = "door-open",
                                Text = Tx.clear.Text,
                                Tooltip = Tx.if_youve_already_signed_but_you_want.Text,
                                OnClick = () => c.Act("clear"),
                            }),
                        new UiNode(UiKind.StackItem) { Key = "status" }.With(
                            new UiNode(UiKind.Button)
                            {
                                Key = "arena",
                                Icon = "ring",
                                Text = Tx.arena_2.Text,
                                Color = in_area ? "green" : "red",
                                Tooltip = in_area ? Loc.T(Tx.both_participants_are_present_in_the, area) : Tx.both_participants_need_to_be_in_the.Text,
                            },
                            new UiNode(UiKind.Button)
                            {
                                Key = "signed",
                                Icon = "file-signature",
                                Text = Tx.signatures.Text,
                                Color = bothSigned ? "green" : "red",
                                Tooltip = bothSigned ? Tx.both_signatures_present_terms_agreed_upo.Text : Tx.you_need_signatures_from_both_fighters_o.Text,
                            },
                            new UiNode(UiKind.Button)
                            {
                                Key = "chaplain",
                                Icon = "cross",
                                Text = Tx.chaplain.Text,
                                Color = !no_chaplains ? "green" : "yellow",
                                Tooltip = !no_chaplains ? Tx.at_least_one_chaplain_is_present_holy.Text : Tx.no_chaplain_present_for_this_fight_no.Text,
                            }))))));
    }

    // tgui-core's BlockQuote: a grey, indented block of text.
    private static UiNode BlockQuote(string key, string text) => new UiNode(UiKind.Box) { Key = key, Color = "label", Text = text };
}
