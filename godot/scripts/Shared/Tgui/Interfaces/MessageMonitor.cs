using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_MessageMonitor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/MessageMonitor.tsx (M9 slice E: the message monitor
// console). Engine-free (compiled into the tests too). The Input's placeholder is its tooltip (as in AtmosHandbook).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class MessageMonitor
{
    // tg: MessageMonitor.tsx:16  enum Screen
    private const int ScreenMain = 0;
    private const int ScreenMessageLogs = 1;
    private const int ScreenRequestLogs = 2;
    private const int ScreenHacked = 3;

    private static UiNode Home(TguiContext c) => new UiNode(UiKind.Button) { Key = "home", Text = Tx.main_menu.Text, Icon = "home", OnClick = () => c.Act("return_home") };

    private static UiNode Cell(string text) => new UiNode(UiKind.TableCell) { Text = text };

    private static UiNode Header(params string[] cells) => new UiNode(UiKind.TableRow) { Key = "head" }.With(cells.Select(t => new UiNode(UiKind.TableCell) { Bold = true, Text = t }));

    // tg: MessageMonitor.tsx:55
    private static UiNode RequestLogs(TguiContext c)
    {
        IReadOnlyList<UiValue> requests = c.Data.Get("requests")?.Items ?? Array.Empty<UiValue>();
        return new UiNode(UiKind.Section) { Fill = true, Scrollable = true, Title = Tx.requests.Text, Buttons = Home(c) }.With(new UiNode(UiKind.Table).With(
            new[] { Header(Tx.delete.Text, Tx.message.Text, Tx.stamp.Text, Tx.department.Text, Tx.authentication.Text) }.Concat(requests.Select(request => new UiNode(UiKind.TableRow) { Key = "request:" + request.Str("ref"), Candystripe = true }.With(
                new UiNode(UiKind.TableCell).With(new UiNode(UiKind.Button) { Key = "delete", Icon = "trash", Color = "red", OnClick = () => c.Act("delete_request", ("ref", request.Str("ref"))) }),
                Cell(request.Str("message")), Cell(request.Str("stamp")), Cell(request.Str("sender_department")), Cell(request.Str("id_auth")))))));
    }

    // tg: MessageMonitor.tsx:101
    private static UiNode MessageLogs(TguiContext c)
    {
        IReadOnlyList<UiValue> messages = c.Data.Get("messages")?.Items ?? Array.Empty<UiValue>();
        return new UiNode(UiKind.Section) { Fill = true, Scrollable = true, Title = Tx.stored_messages.Text, Buttons = Home(c) }.With(new UiNode(UiKind.Table).With(
            new[] { Header(Tx.delete.Text, Tx.sender.Text, Tx.recipient.Text, Tx.message.Text) }.Concat(messages.Select(message => new UiNode(UiKind.TableRow) { Key = "message:" + message.Str("ref"), Candystripe = true }.With(
                new UiNode(UiKind.TableCell).With(new UiNode(UiKind.Button) { Key = "delete", Icon = "trash", Color = "red", OnClick = () => c.Act("delete_message", ("ref", message.Str("ref"))) }),
                Cell(message.Str("sender")), Cell(message.Str("recipient")), Cell(HtmlText.ToPlain(message.Str("message"))))))));
    }

    // tg: MessageMonitor.tsx:147
    private static UiNode Hacked() => new UiNode(UiKind.Stack) { Vertical = true, Fill = true, Align = "center" }.With(
        new UiNode(UiKind.StackItem) { Grow = 1 },
        new UiNode(UiKind.Box) { Color = "red", FontSize = "18px", Bold = true, Text = Tx.e_or_crit_cal_ss_stem_fai.Text },
        new UiNode(UiKind.Box) { Color = "red", FontSize = "18px", Bold = true, Text = Tx.en_bling_u_e_reb_00t_prot.Text });

    private static UiNode Option(TguiContext c, UiNode button, string description) => new UiNode(UiKind.TableRow) { Key = "option:" + button.Key }.With(
        new UiNode(UiKind.TableCell).With(button), Cell(description));

    // tg: MessageMonitor.tsx:166  MainScreenAuth and :270 MainScreenNotAuth
    private static UiNode MainScreen(TguiContext c)
    {
        UiValue data = c.Data;
        bool auth = data.Truthy("auth");
        bool status = data.Truthy("status");
        bool isMalf = data.Truthy("is_malf");
        string password = c.UseState("authPassword", data.Str("password") ?? "");
        var bar = new List<UiNode>
        {
            new UiNode(UiKind.Input) { Key = "authPassword", TextValue = password, Tooltip = Tx.password.Text, OnInput = v => c.Local.SetQuiet("authPassword", v) },
            new UiNode(UiKind.Button) { Key = "auth", Text = auth ? Tx.logout.Text : Tx.auth.Text, OnClick = () => c.Act("auth", ("auth_password", c.UseState("authPassword", ""))) },
            new UiNode(UiKind.Button) { Key = "status", Icon = status ? "power-off" : "times", Text = status ? Tx.on.Text : Tx.off.Text, Color = status ? "green" : "red", Disabled = !auth, OnClick = () => c.Act("turn_server") },
        };
        if (isMalf)
            bar.Add(new UiNode(UiKind.Button) { Key = "hack", Icon = auth ? "terminal" : null, Text = Tx.hack.Text, Color = "red", Disabled = auth, OnClick = () => c.Act("hack") });

        UiNode options;
        if (auth)
        {
            var rows = new List<UiNode>
            {
                Header(Tx.option.Text, Tx.description.Text),
                Option(c, new UiNode(UiKind.Button) { Key = "viewmessages", Text = Tx.view_message_logs.Text, OnClick = () => c.Act("view_message_logs") }, Tx.shows_all_messages_that_have_been_sent.Text),
                Option(c, new UiNode(UiKind.Button) { Key = "viewrequests", Text = Tx.view_request_console_logs.Text, OnClick = () => c.Act("view_request_logs") }, Tx.shows_all_orders_that_were_made_in.Text),
                Option(c, c.ButtonConfirm("clearmessages", new UiNode(UiKind.Button) { Text = Tx.clear_message_logs.Text, OnClick = () => c.Act("clear_message_logs") }), Tx.clears_message_logs.Text),
                Option(c, c.ButtonConfirm("clearrequests", new UiNode(UiKind.Button) { Text = Tx.clear_request_console_logs.Text, OnClick = () => c.Act("clear_request_logs") }), Tx.clears_request_console_logs.Text),
            };
            if (data.Truthy("is_on_station"))
                rows.Add(Option(c, new UiNode(UiKind.Button) { Key = "setkey", Text = Tx.set_custom_key.Text, OnClick = () => c.Act("set_key") }, Tx.changes_decryption_key.Text));
            rows.Add(Option(c, new UiNode(UiKind.Button) { Key = "fakemessage", Text = Tx.send_admin_message.Text, OnClick = () => c.Act("send_fake_message") }, Tx.sends_a_custom_message_to_the_users.Text));
            options = new UiNode(UiKind.Table).With(rows);
        }
        else
        {
            options = new UiNode(UiKind.Section) { Fill = true, Scrollable = true, Title = Tx.choose_option.Text }.With(new UiNode(UiKind.Table).With(
                Header(Tx.option.Text, Tx.description.Text),
                Option(c, new UiNode(UiKind.Button) { Key = "link", Text = Tx.link_server.Text, OnClick = () => c.Act("link_server") }, Tx.connects_to_the_server.Text)));
        }
        return new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Section).With(new UiNode(UiKind.Stack).With(bar.Select(b => new UiNode(UiKind.StackItem).With(b))))),
            new UiNode(UiKind.StackItem) { Grow = 1 }.With(options));
    }

    // tg: MessageMonitor.tsx:342
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        int screen = (int)data.Num("screen");
        string error = data.Str("error_message");
        string success = data.Str("success_message");
        string notice = data.Str("notice_message");

        var items = new List<UiNode>();
        if (data.Truthy("server_status"))
        {
            if (!string.IsNullOrEmpty(error))
                items.Add(new UiNode(UiKind.NoticeBox) { Key = "error", Color = "red", Text = error });
            if (!string.IsNullOrEmpty(success))
                items.Add(new UiNode(UiKind.NoticeBox) { Key = "success", Color = "green", Text = success });
            items.Add(new UiNode(UiKind.StackItem) { Key = "screen", Grow = 1 }.With(screen switch
            {
                ScreenMain => MainScreen(c),
                ScreenMessageLogs => MessageLogs(c),
                ScreenRequestLogs => RequestLogs(c),
                ScreenHacked => Hacked(),
                _ => null,
            }));
            if (!string.IsNullOrEmpty(notice))
                items.Add(new UiNode(UiKind.NoticeBox) { Key = "notice", Color = "yellow", Text = notice });
            items.Add(new UiNode(UiKind.Box) { Key = "reg514", Text = Tx.reg_514_forbids_sending_messages_to_a.Text });
        }
        else
        {
            items.Add(new UiNode(UiKind.NoticeBox) { Key = "noserver", Color = "red", Text = Tx.server_not_found_click_button_to_scan.Text });
            items.Add(new UiNode(UiKind.Button) { Key = "connect", Text = Tx.connect_to_server.Text, OnClick = () => c.Act("connect_server") });
        }
        return c.Window(700, 400, null, new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(items));
    }
}
