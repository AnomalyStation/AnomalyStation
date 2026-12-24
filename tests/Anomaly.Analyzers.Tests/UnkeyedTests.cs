using Anomaly.Tools.Locale;

namespace Anomaly.Analyzers.Tests;

/// <summary>What <c>unkeyed</c> takes for a message with no key, and how <c>--wrap</c> rewrites it.</summary>
public class UnkeyedTests
{
    static string Wrap(string body, string method = "M", string type = "C")
    {
        string head = $"class {type}\n{{\n    void {method}()\n    {{\n        ", tail = "\n    }\n}\n";
        Unkeyed.Scan(head + body + tail, out string wrapped);
        return wrapped.Substring(head.Length, wrapped.Length - head.Length - tail.Length);
    }

    [Theory]
    [InlineData("to_chat(user, span_notice(\"It is locked.\"));", "to_chat(user, span_notice(I18n.T(\"It is locked.\")));")]
    [InlineData("user.visible_message(Dm.text(\"[] opens [].\", user, this));", "user.visible_message(I18n.T(\"[] opens [].\", user, this));")]
    [InlineData("say(pick(\"Woof!\", loud ? \"Bark!\" : null));", "say(pick(I18n.T(\"Woof!\"), loud ? I18n.T(\"Bark!\") : null));")]
    // a phrase inside a message has a key too; one word stays a value that a translation chooses by
    [InlineData("to_chat(user, Dm.text(\"It is [], [].\", open ? \"open\" : \"shut\", Dm.text(\"kept by []\", x)));", "to_chat(user, I18n.T(\"It is [], [].\", open ? \"open\" : \"shut\", I18n.T(\"kept by []\", x)));")]
    // a message put together in a variable
    [InlineData("string msg = \"It hums\"; msg += Dm.text(\", and [] glows.\", x); msg += \" Odd!\"; to_chat(user, msg);",
        "string msg = I18n.T(\"It hums\"); msg = I18n.T(\"[], and [] glows.\", msg, x); msg = I18n.T(\"[] Odd!\", msg); to_chat(user, msg);")]
    // an objective is read long after it is set
    [InlineData("goal.explanation_text = Dm.text(\"Steal [].\", x);", "goal.explanation_text = I18n.Kept(\"Steal [].\", x);")]
    public void AShownText_IsWrapped(string code, string expected) => Assert.Equal(expected, Wrap(code));

    [Theory]
    [InlineData("to_chat(user, I18n.T(Tx.it_is, open ? \"open now\" : \"shut\"));")]          // has a key
    [InlineData("log_game(\"It is locked.\");")]                                             // nobody is shown it
    [InlineData("if (msg == \"It is locked.\") return;")]                                     // compared
    [InlineData("string choice = \"Go on\"; if (choice == \"Go on\") to_chat(user, choice);")]  // compared by its variable
    [InlineData("to_chat(user, \"<b>\" + name + \"</b>\");")]                                 // no words
    [InlineData("to_chat(user, \"Its name: \" + name);")]                                     // a piece of a joined text
    [InlineData("to_chat(user, \"The \\\\ key\");")]                                          // Dm.text would read the backslash
    [InlineData("tgui_alert(user, text, title, Dm.list(\"Go on\", \"Stop\"));")]              // the answer is compared
    public void AnythingElse_StaysAsItIs(string code) => Assert.Equal(code, Wrap(code));

    [Fact]
    public void WhatAdminsSee_StaysAsItIs()
    {
        const string code = "to_chat(user, \"It is locked.\");";
        Assert.Equal(code, Wrap(code, method: "vv_do_topic"));
        Assert.Equal(code, Wrap(code, type: "event_admin_setup"));
        Assert.Equal("if (!check_rights(R_FUN)) return; " + code, Wrap("if (!check_rights(R_FUN)) return; " + code));
    }

    [Fact]
    public void TextsOfTheTypesData_AreTakenAsAPlayerReadsThem()
    {
        Assert.Equal(["It says \"no\".", "A <b>bold</b> one (really)", "Line\nline", "Field: \\[___]"], global::Anomaly.Tools.Locale.Words.TextsOf(
            """Dm.kv("It says \"no\".", 1), "<span class='notice'>A <b>bold</b> one (really)</span>", " Line\nline ", "Field: [___]", "Give us %PAYOFF", "3", "/proc/x" """));
        string file = System.IO.Path.GetTempFileName() + ".json";
        System.IO.File.WriteAllText(file, """{"nodes": [{"id": "node one", "name": "Go on"}], "lines": ["First.", "@pick(word) second."], "name": "Third", "word": ["A ", "The "]}""");
        try
        {
            // a picked word is a value of its line; a word file has the line with each word
            Assert.Equal(["Go on", "First.", "[] second.", "Third"], global::Anomaly.Tools.Locale.Words.LinesOf(file, "name|lines"));
            Assert.Equal(["Go on", "First.", "A  second.", "The  second.", "Third"], global::Anomaly.Tools.Locale.Words.LinesOf(file, "name|lines", words: true));
        }
        finally { System.IO.File.Delete(file); }
    }

    [Fact]
    public void WordsByWeightKeywordsOfACardAndAForm_AreTakenFromTheirFiles()
    {
        string file = System.IO.Path.GetTempFileName() + ".json";
        try
        {
            System.IO.File.WriteAllText(file, """{"noun": {"a cult": 1, "an emag": 4}, "cards": [{"rules": "{$Fury} {$Holy}"}, {"rules": "{$On Summon}: Draw a card."}]}""");
            Assert.Equal(["a cult", "an emag"], global::Anomaly.Tools.Locale.Words.LinesOf(file, "noun", words: true));
            Assert.Equal(["[]: Draw a card."], global::Anomaly.Tools.Locale.Words.LinesOf(file, "rules"));
            // the texts between the tags; a line's blank has none
            System.IO.File.WriteAllText(file, """[{"info": ["<h1><b>Court order</b></h1>", "<p>[___]</p>", "<p>[__] GST</p>"]}]""");
            Assert.Equal(["Court order", "\\[__] GST"], global::Anomaly.Tools.Locale.Words.Forms(file));
        }
        finally { System.IO.File.Delete(file); }
    }
}
