using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Interview;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Interview.tsx, the panic bunker's interview: the welcome
// message (or the interview's status once submitted), the questions with an answer field and a Save button each, Submit, and for an
// admin the Admin PM, Approve, Deny and Check Centcom buttons. The interviewee cannot close the window until the interview is approved.
// DEVIATION(DV1367): a markdown-style link of the welcome message or a question shows its text and its address; the client opens no web
// page from a server's text. tgui-core's BlockQuote is a box.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class Interview
{
    private const string Approved = "interview_approved";
    private const string Denied = "interview_denied";
    private const string Pending = "interview_pending";

    // tg: Interview.tsx:36  a complete markdown-style link, and its display text and address
    private static readonly Regex LinkDecompose = new(@"\[([^[]+)\]\(([^)]+)\)", RegexOptions.CultureInvariant);

    // tg: Interview.tsx:41  linkifyText
    public static string LinkifyText(string text) => LinkDecompose.Replace(text ?? "", m => m.Groups[1].Value + " (" + m.Groups[2].Value + ")");

    // tg: Interview.tsx:58
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool connected = data.Truthy("connected");
        bool isAdmin = data.Truthy("is_admin");
        IReadOnlyList<UiValue> questions = data.Arr("questions");
        bool readOnly = data.Truthy("read_only");
        string status = data.Str("status");
        bool allAnswered = questions.All(q => q.Truthy("response"));
        int numAnswered = questions.Count(q => q.Truthy("response"));

        c.CanClose = isAdmin || status == Approved;

        UiNode top = !readOnly
            ? new UiNode(UiKind.Section) { Key = "welcome", Title = Tx.welcome.Text }.With(
                new UiNode(UiKind.Box) { Key = "welcome-text", Wrap = true, Text = LinkifyText(data.Str("welcome_message")) })
            : RenderedStatus(status, data.Str("queue_pos"));

        UiNode buttons = new UiNode(UiKind.Stack) { Key = "buttons" }.With(
            new UiNode(UiKind.Button)
            {
                Key = "submit", Icon = "envelope", Text = readOnly ? Tx.submitted.Text : Tx.submit.Text,
                Disabled = readOnly || !allAnswered || questions.Count == 0,
                Tooltip = !allAnswered ? Loc.T(Tx.please_answer_all_questions, numAnswered, questions.Count) : null,
                OnClick = () => c.Act("submit"),
            });
        if (isAdmin && status == Pending)
        {
            buttons.With(
                new UiNode(UiKind.Button) { Key = "adminpm", Text = Tx.admin_pm.Text, Disabled = !connected, OnClick = () => c.Act("adminpm") },
                new UiNode(UiKind.Button) { Key = "approve", Text = Tx.approve.Text, Color = "good", OnClick = () => c.Act("approve") },
                new UiNode(UiKind.Button) { Key = "deny", Text = Tx.deny.Text, Color = "bad", OnClick = () => c.Act("deny") });
            if (data.Truthy("centcom_connected"))
            {
                bool permabans = data.Truthy("has_permabans");
                buttons.With(new UiNode(UiKind.Button)
                {
                    Key = "centcom", Text = Tx.check_centcom.Text, Color = permabans ? "bad" : "average",
                    Tooltip = permabans ? Tx.this_user_has_permabans_in_their_history.Text : null,
                    OnClick = () => c.Act("check_centcom"),
                });
            }
        }

        var questionnaire = new UiNode(UiKind.Section) { Key = "questionnaire", Title = Tx.questionnaire.Text, Buttons = buttons };
        if (!readOnly)
        {
            questionnaire.With(
                new UiNode(UiKind.Box) { Key = "instructions", Color = "label", Wrap = true }.With(
                    new UiNode(UiKind.Box) { Key = "please", Text = Tx.please_answer_the_following_questions.Text },
                    new UiNode(UiKind.Box) { Key = "li-1", Text = Tx.you_can_press_enter_key_or_the.Text },
                    new UiNode(UiKind.Box) { Key = "li-2", Text = Tx.you_can_edit_your_answers_until_you.Text },
                    new UiNode(UiKind.Box) { Key = "li-3", Text = Tx.press_submit_when_you_are_done.Text }),
                new UiNode(UiKind.NoticeBox) { Key = "notice", Color = "info", TextAlign = "center", Text = Tx.you_will_not_be_able_to_edit.Text });
        }
        foreach (UiValue question in questions)
            questionnaire.With(QuestionArea(c, question, isAdmin, readOnly));

        return c.Window(550, 600, null, top, questionnaire);
    }

    // tg: Interview.tsx:153  RenderedStatus
    private static UiNode RenderedStatus(string status, string queuePos) => status switch
    {
        Approved => new UiNode(UiKind.NoticeBox) { Key = "status", Color = "good", Text = Tx.this_interview_was_approved.Text },
        Denied => new UiNode(UiKind.NoticeBox) { Key = "status", Color = "bad", Text = Tx.this_interview_was_denied.Text },
        _ => new UiNode(UiKind.NoticeBox) { Key = "status", Color = "info", Text = Loc.T(Tx.your_answers_have_been_submitted_you_are, queuePos) },
    };

    // tg: Interview.tsx:175  QuestionArea: the answer typed is the window's own until saved
    private static UiNode QuestionArea(TguiContext c, UiValue question, bool isAdmin, bool readOnly)
    {
        string qidx = question.Str("qidx");
        UiValue responseValue = question.Get("response");
        string response = responseValue != null && responseValue.Kind == UiValueKind.String ? responseValue.Text : null;
        string key = "answer:" + qidx;
        string userInput = c.UseState(key, response);

        void SaveResponse() => c.Act("update_answer", ("qidx", question.Get("qidx")), ("answer", c.UseState(key, response)));

        bool changedResponse = userInput != response;
        bool saveAvailable = !readOnly && !string.IsNullOrEmpty(userInput) && changedResponse;
        bool isSaved = !string.IsNullOrEmpty(response) && !changedResponse;

        var section = new UiNode(UiKind.Section)
        {
            Key = "question:" + qidx, Title = Loc.T(Tx.question, qidx),
            Buttons = new UiNode(UiKind.Button)
            {
                Key = "save:" + qidx, Disabled = !saveAvailable, Icon = isSaved ? "check" : "save", Text = isSaved ? Tx.saved.Text : Tx.save.Text,
                OnClick = SaveResponse,
            },
        };
        section.With(new UiNode(UiKind.Box) { Key = "text:" + qidx, Wrap = true, Text = LinkifyText(question.Str("question")) });
        if (readOnly || isAdmin)
            section.With(new UiNode(UiKind.Box) { Key = "quote:" + qidx, Color = "label", Wrap = true, Text = string.IsNullOrEmpty(response) ? Tx.no_response.Text : response });
        else
        {
            section.With(new UiNode(UiKind.TextArea)
            {
                Key = "input:" + qidx, Fluid = true, Height = "120px", Wrap = true, MaxLength = 500,
                Tooltip = Tx.write_your_response_here_max_of_500.Text,
                TextValue = userInput ?? "",
                OnInput = v => c.SetState(key, v),
                OnEnter = SaveResponse,
            });
        }
        return section;
    }
}
