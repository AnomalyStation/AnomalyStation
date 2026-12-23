using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AdminPDA;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AdminPDA.tsx, the admin's Send PDA Message window: who gets it (one
// messenger, with a check box for the invisible ones, or everyone), the sender's name and job, the message, a check box to force it past
// the telecomms, and Send Message.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AdminPDA
{
    // tg: AdminPDA.tsx:105  getErrorText
    private static string ErrorText(string name, string job, string message, bool target)
    {
        var reasons = new List<string>();
        if (!target)
            reasons.Add("target");
        if (name.Length == 0)
            reasons.Add("name");
        if (job.Length == 0)
            reasons.Add("job");
        if (message.Length == 0)
            reasons.Add(Tx.message_text.Text);
        return string.Join(", ", reasons);
    }

    // tg: AdminPDA.tsx:24
    public static UiNode Render(TguiContext c)
    {
        string job = c.UseState("job", "");
        string name = c.UseState("name", "");
        bool spam = c.UseState("spam", false);
        string user = c.UseState("user", "");
        bool showInvisible = c.UseState("invisible", false);
        string messageText = c.UseState("message", "");
        bool force = c.UseState("force", false);

        // tg: AdminPDA.tsx:56  ReceiverChoice: the dropdown speaks in texts, so a name two messengers share gets a number
        var receivers = c.Data.Obj("users").Select(kv => kv.Value).ToList();
        var options = new List<(string Text, string Ref)>();
        var seen = new HashSet<string>();
        foreach (UiValue receiver in receivers.Where(r => showInvisible || !r.Truthy("invisible")))
        {
            string text = receiver.Str("username");
            if (!seen.Add(text))
                text += " #" + (options.Count + 1);
            options.Add((text, receiver.Str("ref")));
        }
        string chosenText = receivers.FirstOrDefault(r => r.Str("ref") == user)?.Str("username") ?? "";
        string chosenOption = options.FirstOrDefault(o => o.Ref == user).Text ?? chosenText;

        UiNode receiverSection = new UiNode(UiKind.Section) { Key = "receiver", Title = Tx.to_who.Text, TextAlign = "center" }.With(
            new UiNode(UiKind.Dropdown)
            {
                Key = "user", Width = "275px", Disabled = spam, Tooltip = Tx.pick_a_user.Text, TextValue = chosenOption.Length > 0 ? chosenOption : Tx.pick_a_user.Text,
                Options = options.Select(o => o.Text).ToList(),
                OnSelected = text => c.SetState("user", options.FirstOrDefault(o => o.Text == text).Ref ?? ""),
            },
            new UiNode(UiKind.Box) { Key = "checks" }.With(
                new UiNode(UiKind.Button) { Key = "invisible", Fluid = true, Checkbox = showInvisible, Text = Tx.include_invisible.Text, OnClick = () => c.SetState("invisible", !showInvisible) },
                new UiNode(UiKind.Button) { Key = "spam", Fluid = true, Checkbox = spam, Text = Tx.should_it_be_sent_to_everyone.Text, OnClick = () => c.SetState("spam", !spam) }));

        UiNode senderSection = new UiNode(UiKind.Section) { Key = "sender", Title = Tx.from_who.Text, TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "name", FontSize = "14px" }.With(new UiNode(UiKind.Input)
            {
                Key = "name-input", Fluid = true, Tooltip = Tx.sender_name.Text, TextValue = name, OnInput = text => c.SetState("name", text),
            }),
            new UiNode(UiKind.Box) { Key = "job", FontSize = "14px" }.With(new UiNode(UiKind.Input)
            {
                Key = "job-input", Fluid = true, Tooltip = Tx.senders_job.Text, TextValue = job, OnInput = text => c.SetState("job", text),
            }));

        bool blocked = name.Length == 0 || job.Length == 0 || messageText.Length == 0;
        UiNode messageSection = new UiNode(UiKind.Section) { Key = "message", Title = Tx.message.Text, TextAlign = "center" }.With(
            new UiNode(UiKind.TextArea)
            {
                Key = "text", Fluid = true, Height = "200px", Wrap = true, Tooltip = Tx.type_the_message_you_want_to_send.Text, TextValue = messageText,
                OnInput = text => c.SetState("message", text),
            },
            new UiNode(UiKind.Box) { Key = "send" }.With(
                new UiNode(UiKind.Button)
                {
                    Key = "force", Fluid = true, Checkbox = force, Text = Tx.force_send_the_message.Text,
                    Tooltip = Tx.this_will_immediately_broadcast_the_mess.Text, OnClick = () => c.SetState("force", !force),
                },
                new UiNode(UiKind.Button)
                {
                    Key = "send-button", Fluid = true, Disabled = blocked, Icon = "envelope-open-text", Text = Tx.send_message.Text,
                    Tooltip = blocked ? Loc.T(Tx.fill_in_the_following_lines, ErrorText(name, job, messageText, spam || user.Length > 0)) : Tx.send_message_to_user_s.Text,
                    OnClick = () => c.Act("sendMessage", ("force", force), ("include_invisible", showInvisible), ("job", job), ("message", messageText), ("name", name), ("ref", user), ("spam", spam)),
                }));

        return c.Window(300, 575, Tx.send_pda_message.Text, receiverSection, senderSection, messageSection);
    }
}
