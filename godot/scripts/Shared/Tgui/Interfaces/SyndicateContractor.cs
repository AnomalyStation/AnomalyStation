using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_SyndicateContractor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/SyndicateContractor.tsx (syndicate X1a, D316: the
// contractor's Syndicate Contractor Uplink app). Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class SyndicateContractor
{
    // tg: SyndicateContractor.tsx:19  enum CONTRACT
    private const double ContractInactive = 1;
    private const double ContractComplete = 5;

    // tg: SyndicateContractor.tsx:51
    private static readonly string[] InfoEntries =
    [
        Tx.syndtract_v2_0.Text,
        "",
        Tx.weve_identified_potentional_high_value_t.Text,
        Tx.currently_assigned_to_your_mission_area.Text,
        Tx.to_hold_valuable_information_which_could.Text,
        Tx.importance_to_our_organisation.Text,
        "",
        Tx.listed_below_are_all_of_the_contracts.Text,
        Tx.are_to_bring_the_specified_target_to.Text,
        Tx.drop_off_and_contact_us_via_this.Text,
        Tx.a_specialised_extraction_unit_to_put_the.Text,
        "",
        Tx.we_want_targets_alive_but_we_will.Text,
        Tx.amounts_if_theyre_not_you_just_wont.Text,
        Tx.bonus_you_can_redeem_your_payment_throug.Text,
        Tx.the_form_of_raw_telecrystals_which_can.Text,
        Tx.regular_syndicate_uplink_to_purchase_wha.Text,
        Tx.we_provide_you_with_these_crystals_the.Text,
        Tx.target_up_to_us_which_can_be.Text,
        Tx.this_system.Text,
        "",
        Tx.targets_extracted_will_be_ransomed_back.Text,
        Tx.their_use_to_us_is_fulfilled_with.Text,
        Tx.percentage_cut_you_may_want_to_be.Text,
        Tx.identifying_you_when_they_come_back_we.Text,
        Tx.a_standard_contractor_loadout_which_will.Text,
        "identity.",
    ];

    // tg: SyndicateContractor.tsx:81
    public static UiNode Render(TguiContext c)
        => NtosWindow.Render(c, 500, 600, null,
            new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Grow = 1, Scrollable = true }.With(Content(c))));

    // tg: SyndicateContractor.tsx:91
    private static UiNode Content(TguiContext c)
    {
        UiValue data = c.Data;
        string error = data.Str("error");
        bool logged_in = data.Truthy("logged_in");
        bool first_load = data.Truthy("first_load");
        bool info_screen = data.Truthy("info_screen");

        // tg makes the account number with Math.random() at each render; it is drawn once here, for the window
        double account = c.UseState("account", double.NaN);
        if (double.IsNaN(account))
        {
            account = Math.Round(Random.Shared.NextDouble() * 20000);
            c.Local.SetQuiet("account", account);
        }
        string[] terminalMessages =
        [
            Tx.recording_biometric_data.Text,
            Tx.analyzing_embedded_syndicate_info.Text,
            Tx.status_confirmed.Text,
            Tx.contacting_syndicate_database.Text,
            Tx.awaiting_response.Text,
            Tx.awaiting_response.Text,
            Tx.awaiting_response.Text,
            Tx.awaiting_response.Text,
            Tx.awaiting_response.Text,
            Tx.awaiting_response.Text,
            Tx.response_received_ack_4851234.Text,
            "CONFIRM ACC " + account.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Tx.setting_up_private_accounts.Text,
            Tx.contractor_account_created.Text,
            Tx.searching_for_available_contracts.Text,
            Tx.searching_for_available_contracts.Text,
            Tx.searching_for_available_contracts.Text,
            Tx.searching_for_available_contracts.Text,
            Tx.contracts_found.Text,
            Tx.welcome_agent.Text,
        ];

        // tg: SyndicateContractor.tsx:116  errorPane
        UiNode errorPane = string.IsNullOrEmpty(error) ? null : new UiNode(UiKind.Modal) { Key = "error", Background = "red" }.With(
            new UiNode(UiKind.Stack) { Align = "center" }.With(
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Icon) { Icon = "exclamation-triangle", Size = 4 }),
                new UiNode(UiKind.StackItem) { Grow = 1, TextAlign = "center" }.With(
                    new UiNode(UiKind.Box) { Width = "260px", TextAlign = "left", Text = error, Wrap = true },
                    new UiNode(UiKind.Button) { Key = "dismiss", Text = Tx.dismiss.Text, OnClick = () => c.Act("PRG_clear_error") })));

        if (!logged_in)
        {
            var section = new UiNode(UiKind.Section) { Key = "register" }.With(
                new UiNode(UiKind.Box) { TextAlign = "center" }.With(
                    new UiNode(UiKind.Button) { Key = "login", Color = "transparent", Text = Tx.register_user.Text, OnClick = () => c.Act("PRG_login") }));
            if (!string.IsNullOrEmpty(error))
                section.With(new UiNode(UiKind.NoticeBox) { Text = error });
            return section;
        }

        if (first_load)
        {
            return new UiNode(UiKind.Box) { Key = "first-load", Background = "rgba(0, 0, 0, 0.8)" }.With(
                FakeTerminal.Render(c, "terminal:first", terminalMessages, finishedTimeout: 3000, onFinished: () => c.Act("PRG_set_first_load_finished")));
        }

        if (info_screen)
        {
            return new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Box) { Key = "info", Background = "rgba(0, 0, 0, 0.8)" }.With(
                    FakeTerminal.Render(c, "terminal:info", InfoEntries, linesPerSecond: 10)),
                new UiNode(UiKind.Button)
                {
                    Key = "continue",
                    Fluid = true,
                    Color = "transparent",
                    TextAlign = "center",
                    Text = Tx.@continue.Text,
                    OnClick = () => c.Act("PRG_toggle_info"),
                });
        }

        var content = new UiNode(UiKind.Fragment);
        if (errorPane != null)
            content.With(errorPane);
        return content.With(StatusPane(c), ContractsTab(c));
    }

    // tg: SyndicateContractor.tsx:173
    private static UiNode StatusPane(TguiContext c)
    {
        UiValue data = c.Data;
        double redeemable_tc = data.Num("redeemable_tc");
        return new UiNode(UiKind.Section)
        {
            Key = "status",
            Title = Tx.contractor_status.Text,
            Buttons = new UiNode(UiKind.Button) { Key = "info-again", Color = "transparent", Text = Tx.view_information_again.Text, OnClick = () => c.Act("PRG_toggle_info") },
        }.With(new UiNode(UiKind.Stack).With(
            new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem)
                {
                    Label = Tx.tc_available.Text,
                    Text = Fmt(redeemable_tc),
                    Buttons = new UiNode(UiKind.Button) { Key = "claim", Text = Tx.claim.Text, Disabled = redeemable_tc <= 0, OnClick = () => c.Act("PRG_redeem_TC") },
                },
                new UiNode(UiKind.LabeledItem) { Label = Tx.tc_earned.Text, Text = Fmt(data.Num("earned_tc")) })),
            new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem) { Label = Tx.contracts_completed.Text, Text = Fmt(data.Num("contracts_completed")) },
                new UiNode(UiKind.LabeledItem) { Label = Tx.current_status.Text, Text = Tx.active.Text }))));
    }

    // tg: SyndicateContractor.tsx:225
    private static UiNode ContractsTab(TguiContext c)
    {
        UiValue data = c.Data;
        bool ongoing_contract = data.Truthy("ongoing_contract");
        bool extraction_enroute = data.Truthy("extraction_enroute");
        var list = new UiNode(UiKind.Section)
        {
            Key = "contracts",
            Title = Tx.available_contracts.Text,
            Buttons = new UiNode(UiKind.Button)
            {
                Key = "extraction",
                Text = Tx.call_extraction.Text,
                Disabled = !ongoing_contract || extraction_enroute,
                OnClick = () => c.Act("PRG_call_extraction"),
            },
        };
        foreach (UiValue contract in data.Arr("contracts"))
        {
            double status = contract.Num("status");
            if (ongoing_contract && status != 2)
                continue;
            bool active = status > ContractInactive;
            if (status >= ContractComplete)
                continue;
            string target = contract.Str("target");
            double id = contract.Num("id");
            list.With(new UiNode(UiKind.Section)
            {
                Key = "contract:" + Fmt(id),
                Title = !string.IsNullOrEmpty(target) ? $"{target} ({contract.Str("target_rank")})" : Tx.invalid_target.Text,
                Buttons = new UiNode(UiKind.Fragment).With(
                    new UiNode(UiKind.Box) { Bold = true, Text = Loc.T(Tx.tc, Fmt(contract.Num("payout")), Fmt(contract.Num("payout_bonus"))) },
                    new UiNode(UiKind.Button)
                    {
                        Key = "contract-button:" + Fmt(id),
                        Disabled = contract.Truthy("extraction_enroute"),
                        Color = active ? "bad" : null,
                        Text = active ? Tx.abort.Text : Tx.accept.Text,
                        OnClick = () => c.Act(active ? "PRG_contract_abort" : "PRG_contract-accept", ("contract_id", id)),
                    }),
            }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.Box) { Text = contract.Str("message"), Wrap = true }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Stack) { Vertical = true }.With(
                    new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Box) { Bold = true, Text = Tx.dropoff_location.Text }),
                    new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Box) { Text = contract.Str("dropoff") }))))));
        }
        return new UiNode(UiKind.Fragment).With(
            list,
            new UiNode(UiKind.Section) { Key = "locator", Title = Tx.dropoff_locator.Text, TextAlign = "center", Opacity = ongoing_contract ? 1 : 0 }.With(
                new UiNode(UiKind.Box) { Bold = true, Text = data.Str("dropoff_direction") }));
    }

    private static string Fmt(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
