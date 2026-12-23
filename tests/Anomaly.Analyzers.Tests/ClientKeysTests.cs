using Anomaly.Tools.Locale;

namespace Anomaly.Analyzers.Tests;

/// <summary>What <c>assign-keys --client</c> takes for a shown text, and how it rewrites it.</summary>
public class ClientKeysTests
{
    static ClientRewriter Rewrite(string body, string english = "")
        => new("using Anomaly.Client.Shared;\n\nclass C\n{\n    " + body + "\n}\n", "client_C", english);

    static void Becomes(string expected, string body, params string[] entries)
    {
        ClientRewriter result = Rewrite(body);
        Assert.Contains("    " + expected + "\n}", result.Code);
        Assert.Equal(entries, result.Entries);
    }

    [Theory]
    [InlineData("void M() { n.Text = \"No Mark\"; }", "void M() { n.Text = Tx.no_mark.Text; }", "no-mark = No Mark")]
    [InlineData("void M() { n.Text = on ? \"On\" : null; }", "void M() { n.Text = on ? Tx.on.Text : null; }", "on = On")]
    [InlineData("void M() { n.Text = \"Two \" + \"halves [x]\"; }", "void M() { n.Text = Tx.two_halves_x.Text; }", "two-halves-x = Two halves \\[x]")]
    [InlineData("string M(int x) => x switch { 1 => \"One Way\", _ => null };", "string M(int x) => x switch { 1 => Tx.one_way.Text, _ => null };", "one-way = One Way")]
    [InlineData("object M() => I18n.T(\"Only []\", x);", "object M() => Loc.T(Tx.only, x);", "only = Only { $a1 }")]
    [InlineData("object M() => I18n.T(\"Only\");", "object M() => Tx.only.Text;", "only = Only")]
    public void AShownText_NamesAKey(string code, string expected, string entry) => Becomes(expected, code, entry);

    [Theory]
    [InlineData("n.Label = \"Only \" + n + \" credit\" + S(n) + '!';", "n.Label = Loc.T(Tx.only_credit, n, S(n));", "only-credit = Only { $a1 } credit{ $a2 }!")]
    [InlineData("n.Label = $\"Drop {{pod}} to {area} in {n:0.0}s\";", "n.Label = Loc.T(Tx.drop_pod_to_in_s, area, $\"{n:0.0}\");",
        "drop-pod-to-in-s = Drop {\"{\"}pod{\"}\"} to { $a1 } in { $a2 }s")]
    // two values before the first text may be a sum of numbers
    [InlineData("n.Label = a + b + \" items\";", "n.Label = Loc.T(Tx.items, a + b);", "items = { $a1 } items")]
    [InlineData("n.Label = \"Bolts: \" + (up ? \"Up\" : \"Down\");", "n.Label = Loc.T(Tx.bolts, up ? Tx.up.Text : Tx.down.Text);", "up = Up", "down = Down", "bolts = Bolts: { $a1 }")]
    public void ATextWithValues_IsOneKey(string code, string expected, params string[] entries)
        => Becomes("void M() { " + expected + " }", "void M() { " + code + " }", entries.OrderBy(e => Rewrite("void M() { " + code + " }").Entries.IndexOf(e)).ToArray());

    [Theory]
    [InlineData("const string A = \"Fist Fight\";", "constant")]
    [InlineData("void M(string a = \"Fist Fight\") { }", "default value")]
    [InlineData("bool M(string a) => a is \"Fist Fight\";", "pattern")]
    [InlineData("bool M(string a) => a == \"Fist Fight\";", "comparison")]
    [InlineData("object M() => map[\"Fist Fight\"];", "dictionary key")]
    [InlineData("void M() { c.Act(\"set\", (\"mode\", \"Fist Fight\")); }", "call: Act")]
    [InlineData("object M() => data.Str(\"Fist Fight\");", "call: Str")]
    [InlineData("void M() { n.Color = \"Fist Fight\"; }", "name: Color")]
    [InlineData("void M() { GD.Print(\"Fist Fight\"); }", "call: GD")]
    [InlineData("void M() { throw new System.Exception(\"Fist Fight\"); }", "error")]
    public void ALiteralThatIsNotShown_IsLeftAndListed(string code, string reason)
    {
        ClientRewriter result = Rewrite(code);
        Assert.Contains(code, result.Code);
        Assert.Empty(result.Entries);
        Assert.Equal(("Fist Fight", reason), Assert.Single(result.Left.Select(l => (l.Text, l.Reason))));
    }

    /// <summary>A window's own helper named Act makes a button; a call of the window's context sends to the server.</summary>
    [Fact]
    public void ALabelGivenToALocalActHelper_NamesAKey()
    {
        const string code = "void M() { UiNode Act(string key, string text) => new(text, () => c.Act(key)); Act(\"go\", \"Fist Fight\"); c.Act(\"go\", \"Fist Fight\"); }";
        Assert.Contains(" Act(\"go\", Tx.fist_fight.Text); c.Act(\"go\", \"Fist Fight\");", Rewrite(code).Code);
    }

    [Fact]
    public void AComparedText_NamesTheKeyOfTheShownOne()
    {
        const string code = "void M(string x) { var s = data.Str(\"m\"); n.Off = x != \"Low\" || s == \"Low\"; n.Text = \"Low\"; }";
        // the server's value is compared with the server's English
        Assert.Contains("x != Tx.low.Text || s == \"Low\"; n.Text = Tx.low.Text;", Rewrite(code).Code);
    }

    [Fact]
    public void ASecondRun_ChangesNothingAndNewCodeKeepsTheKeysThatExist()
    {
        ClientRewriter first = Rewrite("void M() { n.Text = \"Low\"; n.Label = \"Low \" + x; }");
        string english = string.Join("\n", first.Entries) + "\n";
        Assert.Same(first.Code, new ClientRewriter(first.Code, "client_C", english).Code);

        ClientRewriter more = new(first.Code.Replace("n.Text =", "n.Title = \"Low\"; n.Tooltip = \"High Up\"; n.Text ="), "client_C", english);
        Assert.Contains("n.Title = Tx.low.Text; n.Tooltip = Tx.high_up.Text; n.Text = Tx.low.Text;", more.Code);
        Assert.Equal(new[] { "high-up = High Up" }, more.Entries);
    }
}
