using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Secrets;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Secrets.jsx: the Secrets Panel, from /datum/secrets_menu's
// ui_data (secrets.dm:36): the four tabs with every button of tg's. The layout is one column of buttons for a tab (tg's rows of
// fixed-width buttons); a button whose system the server has not translated answers with a message to the admin. Original copyright
// and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class Secrets
{
    private const int Debugging = 1, Helpful = 2, Fun = 3, FunForYou = 4;

    // tg: Secrets.jsx:16 TAB2NAME
    private static (string Title, string Blurb, double Gauge) TabInfo(int tab) => tab switch
    {
        Debugging => (Tx.debugging.Text, Tx.where_useless_shit_goes_to_die.Text, 5),
        Fun => (Tx.fun.Text, Tx.how_i_ran_an_event.Text, 75),
        FunForYou => (Tx.only_fun_for_you.Text, Tx.how_i_spent_my_last_day_adminning.Text, 95),
        _ => (Tx.helpful.Text, Tx.where_fuckwits_put_logging.Text, 25),
    };

    // the buttons of each tab as (action, text, icon), in tg's order
    private static (string Action, string Text, string Icon)[] Buttons(int tab) => tab switch
    {
        // tg: Secrets.jsx:41
        Debugging => new[]
        {
            ("maint_access_engiebrig", Tx.change_all_maintenance_doors_to_engie_br.Text, "question"),
            ("maint_access_brig", Tx.change_all_maintenance_doors_to_brig_acc.Text, "question"),
            ("infinite_sec", Tx.remove_cap_on_security_officers.Text, "question"),
        },
        // tg: Secrets.jsx:92
        Fun => new[]
        {
            ("makeNerd", Tx.make_n_e_r_d.Text, "robot"), ("ctf_instagib", Tx.ctf_instagib_mode.Text, "flag"), ("mass_heal", Tx.mass_heal_everyone.Text, "plus"),
            ("power", Tx.all_areas_powered.Text, "bolt"), ("unpower", Tx.all_areas_unpowered.Text, "moon"), ("quickpower", Tx.recharge_smess.Text, "plug"),
            ("anon_name", Tx.anonymous_names.Text, "user-ninja"), ("tripleAI", Tx.triple_ai_mode.Text, "robot"), ("onlyone", Tx.there_can_only_be.Text, "bullhorn"),
            ("guns", Tx.summon_guns.Text, "grin-beam-sweat"), ("magic", Tx.summon_magic.Text, "magic"), ("events", Tx.summon_events.Text, "meteor"),
            ("eagles", Tx.egalitarian_station.Text, "hammer"), ("send_shuttle_back", Tx.send_shuttle_back.Text, "house"), ("ore_vents", Tx.tap_ore_vents.Text, "oil-well"),
            ("customportal", Tx.custom_portal_storm.Text, "bullseye"), ("changebombcap", Tx.change_bomb_cap.Text, "bomb"), ("department_cooldown_override", Tx.dpt_order_cooldown.Text, "dollar-sign"),
        },
        // tg: Secrets.jsx:342
        FunForYou => new[]
        {
            ("antag_all", Tx.everyone_is_the_antag.Text, "user-secret"), ("massbraindamage", Tx.everyone_gets_brain_damage.Text, "brain"),
            ("allspecies", Tx.change_everyones_species.Text, "hand-lizard"), ("monkey", Tx.change_everyone_to_monkeys.Text, "paw"),
            ("floorlava", Tx.the_floor_is_lava_dangerous_extremely_la.Text, "fire"), ("anime", Tx.chinese_cartoons_dangerous_no_going_back.Text, "fire"),
            ("masspurrbation", Tx.mass_purrbation.Text, "cat"), ("massremovepurrbation", Tx.cure_purrbation.Text, "user"),
            ("cascade", Tx.cascaaade.Text, "explosion"), ("meteormode", Tx.toggle_meteor_mode.Text, "burst"),
            ("massimmerse", Tx.fully_immerse_everyone.Text, "flushed"), ("unmassimmerse", Tx.shatter_the_immersion.Text, "sync-alt"),
            ("towerOfBabel", Tx.tower_of_babel.Text, "comment-slash"), ("cureTowerOfBabel", Tx.undo_tower_of_babel.Text, "comment"),
        },
        // tg: Secrets.jsx:107
        _ => new[]
        {
            ("clear_virus", Tx.cure_all_diseases.Text, "plus"), ("virus", Tx.trigger_outbreak.Text, "biohazard"), ("fix_gravity", Tx.fix_station_gravity.Text, "plane-slash"),
            ("blackout", Tx.break_all_lights.Text, "grin-beam-sweat"), ("whiteout", Tx.fix_all_lights.Text, "magic"),
            ("list_bombers", Tx.list_bombers.Text, "bomb"), ("list_signalers", Tx.list_signalers.Text, "signal"), ("list_lawchanges", Tx.list_laws.Text, "robot"),
            ("manifest", Tx.show_manifest.Text, "address-book"), ("dna", Tx.show_dna.Text, "dna"), ("fingerprints", Tx.show_fingerprints.Text, "fingerprint"),
            ("ctfbutton", Tx.toggle_ctf.Text, "flag"), ("tdomereset", Tx.reset_thunderdome.Text, "sync-alt"),
            ("set_name", Tx.rename_station.Text, "pencil-alt"), ("reset_name", Tx.default_station_name.Text, "eraser"),
            ("moveferry", Tx.move_the_centcom_ferry.Text, "ship"), ("togglearrivals", Tx.toggle_the_arrivals_shuttle.Text, "plane-arrival"), ("movelaborshuttle", Tx.move_the_labor_shuttle.Text, "truck"),
        },
    };

    // tg: Secrets.jsx:531
    public static UiNode Render(TguiContext c)
    {
        bool isFunmin = c.Data.Truthy("is_funmin");
        bool isDebugger = c.Data.Truthy("is_debugger");
        int tabIndex = c.UseState("tabIndex", Helpful);
        (string title, string blurb, double gauge) = TabInfo(tabIndex);

        UiNode TabButton(int index, string text, string icon, bool disabled) => new UiNode(UiKind.Button)
        {
            Key = text,
            Text = text,
            Icon = icon,
            Disabled = disabled,
            Selected = tabIndex == index,
            OnClick = () => c.SetState("tabIndex", index),
        };

        UiNode Act(string action, string text, string icon) => new UiNode(UiKind.StackItem) { Key = action }.With(
            new UiNode(UiKind.Button) { Key = action, Text = text, Icon = icon, Fluid = true, Color = tabIndex == Debugging ? "average" : null, OnClick = () => c.Act(action) });

        var rows = new List<UiNode>();
        foreach ((string action, string text, string icon) in Buttons(tabIndex))
            rows.Add(Act(action, text, icon));

        // tg's theme="admin": the kit's default theme
        return c.Window(500, 520, Tx.secrets_panel.Text,
            new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "head" }.With(
                    new UiNode(UiKind.Section)
                    {
                        Title = Tx.secrets.Text,
                        Buttons = new UiNode(UiKind.Fragment).With(
                            new UiNode(UiKind.Button) { Key = "admin_log", Text = Tx.admin_log.Text, Icon = "address-card", OnClick = () => c.Act("admin_log") },
                            new UiNode(UiKind.Button) { Key = "show_admins", Text = Tx.show_admins.Text, Icon = "eye", OnClick = () => c.Act("show_admins") }),
                    }.With(
                        new UiNode(UiKind.NoticeBox) { Color = "black", Text = Tx.the_first_rule_of_adminbuse_is_you.Text },
                        new UiNode(UiKind.Stack) { Key = "tabs" }.With(
                            new UiNode(UiKind.StackItem) { Key = "debugging" }.With(TabButton(Debugging, Tx.debugging.Text, "glasses", !isDebugger)),
                            new UiNode(UiKind.StackItem) { Key = "helpful" }.With(TabButton(Helpful, Tx.helpful.Text, "check-circle", false)),
                            new UiNode(UiKind.StackItem) { Key = "fun" }.With(TabButton(Fun, Tx.fun.Text, "smile", !isFunmin)),
                            new UiNode(UiKind.StackItem) { Key = "funforyou" }.With(TabButton(FunForYou, Tx.only_fun_for_you.Text, "smile-wink", !isFunmin)),
                            new UiNode(UiKind.StackItem) { Key = "gauge" }.With(
                                new UiNode(UiKind.LabeledControls).With(
                                    new UiNode(UiKind.LabeledControl) { Label = Tx.chances_of_admin_complaint.Text, MinWidth = "66px" }.With(
                                        new UiNode(UiKind.RoundGauge)
                                        {
                                            Key = "complaint",
                                            Size = 2,
                                            Value = gauge,
                                            MinValue = 0,
                                            MaxValue = 100,
                                            AlertAfter = 70,
                                            Ranges = new[] { ("good", -2.0, 25.0), ("average", 25.0, 75.0), ("bad", 75.0, 100.0) },
                                            Format = value => value.ToString("0") + "%",
                                        })))))),
                new UiNode(UiKind.StackItem) { Key = "tab", Grow = 1 }.With(
                    new UiNode(UiKind.Section) { Title = Loc.T(Tx.or, title, blurb), Fill = true, Scrollable = true }.With(
                        new UiNode(UiKind.Stack) { Vertical = true }.With(rows)))));
    }
}
