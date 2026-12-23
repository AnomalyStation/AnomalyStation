using Anomaly.Core.Locale;
using Xunit;

namespace Anomaly.Core.Tests.Locale;

/// <summary>The language-neutral locale core: PO files, name forms, plural rules and translated templates.</summary>
public class LocaleCoreTests
{
    const string RussianPlural = "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);";

    static LocaleData Russian()
    {
        var lang = new LocaleData { Code = "ru" };
        lang.ReadLanguage("name = \"Русский\"\nplural = \"" + RussianPlural + "\"\ngenders = \"male female neuter plural\"\n");
        lang.AddNames(NamesFile.Parse("""
            ["crowbar"]
            nominative = "лом"
            genitive = "лома"
            accusative = "лом"
            instrumental = "ломом"
            gender = "male"

            ["airlock"]
            nominative = "шлюз"
            accusative = "шлюз"
            gender = "male"

            ["'Asimov' Core AI Module"]
            nominative = "плата \"Азимов\""
            accusative = "плату \"Азимов\""
            gender = "female"
            """));
        return lang;
    }

    [Fact]
    public void PoFile_ReadsEntriesFlagsAndMultilineText()
    {
        PoFile po = PoFile.Parse("""
            msgid ""
            msgstr ""
            "Language: ru\n"

            # imported
            #, fuzzy
            msgid "can't reach!"
            msgstr "не дотянуться!"

            msgctxt "verb"
            msgid "Open"
            msgstr "Открыть"

            msgid ""
            "two "
            "lines\n"
            msgstr "две \"строки\"\n"

            #~ msgid "old"
            #~ msgstr "старое"
            """);
        Assert.Equal("Language: ru\n", po.Header);
        Assert.Equal(3, po.Entries.Count);
        Assert.True(po.Entries[0].Fuzzy);
        Assert.Equal("# imported", Assert.Single(po.Entries[0].Comments));
        Assert.Equal("verb", po.Entries[1].Context);
        Assert.Equal("two lines\n", po.Entries[2].Id);
        Assert.Equal("две \"строки\"\n", po.Entries[2].Str);
    }

    [Fact]
    public void PoFile_WritesWhatItReads()
    {
        var po = new PoFile { Header = "Language: ru\n" };
        po.Entries.Add(new PoEntry { Id = "a \"b\"\n\\c", Str = "д\tе", Fuzzy = true, Context = "x", Comments = { "# note" } });
        PoFile again = PoFile.Parse(po.ToString());
        PoEntry e = Assert.Single(again.Entries);
        Assert.Equal("a \"b\"\n\\c", e.Id);
        Assert.Equal("д\tе", e.Str);
        Assert.True(e.Fuzzy);
        Assert.Equal("x", e.Context);
        Assert.Equal("# note", Assert.Single(e.Comments));
        Assert.Equal(po.Header, again.Header);
    }

    [Theory]
    [InlineData(1, 0), InlineData(21, 0), InlineData(2, 1), InlineData(4, 1), InlineData(22, 1)]
    [InlineData(0, 2), InlineData(5, 2), InlineData(11, 2), InlineData(12, 2), InlineData(14, 2), InlineData(111, 2), InlineData(100, 2)]
    public void PluralRule_Russian(int n, int form) => Assert.Equal(form, new PluralRule(RussianPlural).Index(n));

    [Fact]
    public void PluralRule_OtherLanguagesAreData()
    {
        Assert.Equal(0, new PluralRule(PluralRule.OneOther).Index(1));
        Assert.Equal(1, new PluralRule(PluralRule.OneOther).Index(0));
        var none = new PluralRule("nplurals=1; plural=0;");                    // Japanese, Chinese
        Assert.Equal(0, none.Index(7));
        var french = new PluralRule("nplurals=2; plural=(n > 1);");
        Assert.Equal(0, french.Index(0));
        Assert.Equal(1, french.Index(2));
        var polish = new PluralRule("nplurals=3; plural=(n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);");
        Assert.Equal(1, polish.Index(23));
        Assert.Equal(2, polish.Index(25));
        Assert.Throws<FormatException>(() => new PluralRule("nplurals=2; plural=(n +);"));
    }

    [Fact]
    public void Names_FormsByPrefixAndFallback()
    {
        LocaleData lang = Russian();
        NameForms crowbar = lang.NameOf("crowbar");
        Assert.Equal("ломом", crowbar.Form("ins"));
        Assert.Equal("лома", crowbar.Form("genitive"));
        Assert.Equal("лом", crowbar.Form("dative"));                           // a form the entry lacks: the plain one
        Assert.Equal("male", crowbar.Gender);
        Assert.Same(crowbar, lang.NameOf("Crowbar"));
        Assert.Null(lang.NameOf("unknown thing"));
        Assert.Equal("плату \"Азимов\"", lang.NameOf("'Asimov' Core AI Module").Form("acc"));
    }

    [Fact]
    public void Names_WriteRoundTrips()
    {
        var names = NamesFile.Parse("[\"a \\\"b\\\"\"]\nnominative = \"х\"\ngender = \"neuter\"\n");
        var again = NamesFile.Parse(NamesFile.Write(names));
        Assert.Equal("х", again["a \"b\""].Plain);
        Assert.Equal("neuter", again["a \"b\""].Gender);
    }

    [Fact]
    public void Text_FallsBackToNamesAndCapitalizes()
    {
        LocaleData lang = Russian();
        lang.Add("can't reach!", "не дотянуться!");
        lang.Add(PoFile.Parse("msgctxt \"verb\"\nmsgid \"Open\"\nmsgstr \"Открыть\"\n\nmsgid \"Open\"\nmsgstr \"Открыто\"\n"));
        Assert.Equal("не дотянуться!", lang.Text("can't reach!"));
        Assert.Equal("Не дотянуться!", lang.Text("Can't reach!"));
        Assert.Equal("лом", lang.Text("crowbar"));
        Assert.Equal("Лом", lang.Text("Crowbar"));
        Assert.Equal("Открыть", lang.Text("Open", "verb"));
        Assert.Equal("Открыто", lang.Text("Open"));
        Assert.Null(lang.Text("no such text"));
        Assert.Null(lang.Text(""));
    }

    [Fact]
    public void Template_PositionsFormsGenderAndNumber()
    {
        LocaleData lang = Russian();
        var args = new[] { new LocaleArg("airlock"), new LocaleArg("crowbar") };
        Assert.Equal("Вы начинаете вскрывать шлюз с помощью лома...",
            LocaleTemplate.Render("Вы начинаете вскрывать [1:acc] с помощью [2:gen]...", args, lang));
        Assert.Equal("Ломом по шлюз", LocaleTemplate.Render("[2:Ins] по [1]", args, lang));
        Assert.Equal("шлюз, лом", LocaleTemplate.Render("[], []", args, lang));

        // the name's own gender wins; a name without forms uses the gender the game gives
        Assert.Equal("лом упал", LocaleTemplate.Render("[1] упал[1?|а|о|и]", new[] { new LocaleArg("crowbar") }, lang));
        Assert.Equal("Ann упала", LocaleTemplate.Render("[1] упал[1?|а|о|и]", new[] { new LocaleArg("Ann", gender: "female") }, lang));
        Assert.Equal("They упали", LocaleTemplate.Render("[1] упал[1?|а|о|и]", new[] { new LocaleArg("They", gender: "plural") }, lang));

        Assert.Equal("1 лист", LocaleTemplate.Render("[1] [1#лист|листа|листов]", new[] { new LocaleArg("1", 1) }, lang));
        Assert.Equal("3 листа", LocaleTemplate.Render("[1] [1#лист|листа|листов]", new[] { new LocaleArg("3", 3) }, lang));
        Assert.Equal("25 листов", LocaleTemplate.Render("[1] [1#лист|листа|листов]", new[] { new LocaleArg("25") }, lang));
    }

    [Fact]
    public void Template_LeavesWhatItDoesNotUnderstand()
    {
        LocaleData lang = Russian();
        var args = new[] { new LocaleArg("crowbar") };
        Assert.Equal("[лом] [x] [2] [", LocaleTemplate.Render("\\[[1]] [x] [2] [", args, lang));
        Assert.Equal("без скобок", LocaleTemplate.Render("без скобок", null, lang));
        Assert.Equal(new[] { 1, 2, 1 }, LocaleTemplate.Positions("[] [] [1:acc] \\[ [x]"));
    }

    [Fact]
    public void Language_LoadsFromAFolder()
    {
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anomaly-locale-" + Guid.NewGuid().ToString("N"));
        string ru = System.IO.Path.Combine(root, "ru");
        System.IO.Directory.CreateDirectory(ru);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(ru, "language.toml"), "name = \"Русский\"\nplural = \"" + RussianPlural + "\"\ngenders = \"male female neuter plural\"\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(ru, "ui.po"), "msgid \"Settings\"\nmsgstr \"Настройки\"\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(ru, "names.toml"), "[\"crowbar\"]\nnominative = \"лом\"\n");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "not-a-language"));

            Assert.Equal(new[] { ("ru", "Русский") }, LocaleData.List(root));
            LocaleData lang = LocaleData.Load(ru);
            Assert.Equal("ru", lang.Code);
            Assert.Equal("Настройки", lang.Text("Settings"));
            Assert.Equal("лом", lang.Text("crowbar"));
            Assert.Equal(3, lang.Plural.Count);
            Assert.Equal(4, lang.Genders.Length);
        }
        finally { System.IO.Directory.Delete(root, true); }
    }
}

/// <summary>Whole-text translation inside the game's HTML lines.</summary>
public class LocaleHtmlTests
{
    static LocaleData Language()
    {
        var lang = new LocaleData { Code = "ru" };
        lang.Add("You hear a click.", "Вы слышите щелчок.");
        lang.Add("can't reach!", "не дотянуться!");
        lang.Add("This is <b>bold</b> text.", "Это <b>жирный</b> текст.");
        lang.Add("crowbar", "лом");
        return lang;
    }

    [Theory]
    [InlineData("can't reach!", "не дотянуться!")]
    [InlineData("<span class='notice'>You hear a click.</span>", "<span class='notice'>Вы слышите щелчок.</span>")]
    [InlineData("<span class='notice'> You hear a click.\n</span>", "<span class='notice'> Вы слышите щелчок.\n</span>")]
    [InlineData("<span class='a'><span class='b'>You hear a click.</span><br>crowbar</span>", "<span class='a'><span class='b'>Вы слышите щелчок.</span><br>лом</span>")]
    [InlineData("<span>This is <b>bold</b> text.</span>", "<span>Это <b>жирный</b> текст.</span>")]
    [InlineData("<span>Unknown <b>crowbar</b> text</span>", "<span>Unknown <b>лом</b> text</span>")]
    [InlineData("<b>crowbar</b><br/><i>crowbar", "<b>лом</b><br/><i>лом")]
    [InlineData("a < b", "a < b")]
    [InlineData("", "")]
    public void Translate(string html, string expected) => Assert.Equal(expected, LocaleHtml.Translate(html, Language()));

    [Fact]
    public void Translate_ReportsUntranslatedTextRuns()
    {
        var missed = new List<string>();
        LocaleHtml.Translate("<span>Unknown <b>crowbar</b> 12 </span>", Language(), missed.Add);
        Assert.Equal(new[] { "Unknown" }, missed);
        Assert.Equal("<b>x</b>", LocaleHtml.Translate("<b>x</b>", (LocaleData)null));
    }
}

/// <summary>Parts of the locale core that the server-sent records lean on.</summary>
public class LocaleRecordSupportTests
{
    [Fact]
    public void Html_ResolvesCharacterReferencesForTheLookup()
    {
        var lang = new LocaleData { Code = "ru" };
        lang.Add("can't reach <it>!", "не достать <это>!");
        Assert.Equal("не достать &lt;это&gt;!", LocaleHtml.Translate("can&#39;t reach &lt;it&gt;!", lang));
    }

    [Fact]
    public void Html_ALookupThatAnswersNothingSeesEveryCandidate()
    {
        var seen = new List<string>();
        string html = "<span class='a'>One <b>two</b></span> three";
        Assert.Equal(html, LocaleHtml.Translate(html, s => { seen.Add(s); return null; }));
        Assert.Equal(new[] { html, "One <b>two</b>", "One", "two", "three" }, seen);
    }

    [Fact]
    public void Template_ARawArgumentIsNeverLookedUp()
    {
        var lang = new LocaleData { Code = "ru" };
        lang.Add("crowbar", "лом");
        Assert.Equal("лом / crowbar", LocaleTemplate.Render("[1] / [2:acc]", new[] { new LocaleArg("crowbar"), new LocaleArg("crowbar") { Raw = true } }, lang));
    }
}

/// <summary>What <c>I18n.T</c> remembers about a text while its world records.</summary>
public class I18nRecordTests
{
    [Fact]
    public void T_RemembersTheKeyAndArgumentsWhileItsWorldRecords()
    {
        var world = new Anomaly.Core.Kernel.World(113);
        using (world.Enter())
        {
            var has = new Anomaly.Core.DmShim.TextKey("test/has", "[] has [] zw-things and is [].", null);
            var fineKey = new Anomaly.Core.DmShim.TextKey("test/fine", "zw-fine", null);
            var told = new Anomaly.Core.DmShim.TextKey("test/told", "zw-told: []", null);
            // off: nothing is kept
            Anomaly.Core.DmShim.I18n.T(has, "Zw", 3, "zw-fine");
            Assert.Null(Anomaly.Core.DmShim.I18n.Find("Zw has 3 zw-things and is zw-fine."));

            Anomaly.Core.DmShim.I18n.SetRecording(world, true);
            string fine = Anomaly.Core.DmShim.I18n.T(fineKey);
            string text = Anomaly.Core.DmShim.I18n.T(has, "Zw", 3, fine);
            Assert.Equal("Zw has 3 zw-things and is zw-fine.", text);
            Anomaly.Core.DmShim.I18n.Record record = Anomaly.Core.DmShim.I18n.Find(text);
            Assert.Same(has, record.Key);
            Assert.Equal(new[] { Anomaly.Core.DmShim.I18n.ArgKind.Raw, Anomaly.Core.DmShim.I18n.ArgKind.Number, Anomaly.Core.DmShim.I18n.ArgKind.Nested }, record.Args.Select(a => a.Kind));
            Assert.Equal(3, record.Args[1].Number);
            Assert.Same(fineKey, record.Args[2].Nested.Key);
            Assert.Null(Anomaly.Core.DmShim.I18n.Find("Zw"));
            // a text with no key is never recorded
            Assert.Null(Anomaly.Core.DmShim.I18n.Find(Anomaly.Core.DmShim.I18n.T("zw-loose [].", 1)));

            // a text made of a recorded text carries that record
            string outer = Anomaly.Core.DmShim.I18n.T(told, text);
            Anomaly.Core.DmShim.I18n.Arg nested = Assert.Single(Anomaly.Core.DmShim.I18n.Find(outer).Args);
            Assert.Equal(Anomaly.Core.DmShim.I18n.ArgKind.Nested, nested.Kind);
            Assert.Same(record, nested.Nested);

            Anomaly.Core.DmShim.I18n.SetRecording(world, false);
            Assert.Null(Anomaly.Core.DmShim.I18n.Find(text));
        }

        // another world knows nothing of the first one's texts
        var other = new Anomaly.Core.Kernel.World(114);
        using (other.Enter())
        {
            Anomaly.Core.DmShim.I18n.SetRecording(other, true);
            Assert.Null(Anomaly.Core.DmShim.I18n.Find("Zw has 3 zw-things and is zw-fine."));
        }
    }
}

/// <summary>The text keys and the English files behind them (docs/ai/specs/localization.md 3.1 to 3.3).</summary>
public class TextKeyTests
{
    [Fact]
    public void EveryKeyOfTheCodeHasAnEnglishTextAndItsOwnHash()
    {
        int keys = 0;
        var missing = new List<string>();
        foreach (Type type in typeof(Anomaly.Core.Tg.TgState).Assembly.GetTypes())
        {
            if (type.Namespace != "Anomaly.Core.Tg.Texts") continue;
            foreach (System.Reflection.FieldInfo field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var key = (Anomaly.Core.DmShim.TextKey)field.GetValue(null);
                keys++;
                if (key.Template == key.Id) missing.Add(key.Id);
            }
        }
        Assert.True(keys > 20000, "the generated key classes were not found");
        Assert.Empty(missing);
        // the wire names a key by its hash: two keys with one hash would show one's text for the other
        Assert.Equal(keys, Anomaly.Core.DmShim.TextKey.All(typeof(Anomaly.Core.Tg.TgState).Assembly).Count);
    }

    [Fact]
    public void AnEnglishTextReadsAsADmTextTemplate()
    {
        var problems = new List<string>();
        var texts = Anomaly.Core.DmShim.TextGroup.Parse(
            "pry = You pry { $a1 } with \\the { $a2 }.\n"
            + "edges = {\" \"}two lines{\"\\u000A\"}and a brace {\"{\"} \\[kept\\]{\" \"}\n"
            + "swapped = { $a2 } gives { $a1 } to { $a2 }\n"
            + "empty = {\"\"}\n"
            + "many =\n    first\n    second\n"
            + "wrong = { $a1 ->\n    [one] a\n   *[other] b\n }\n"
            + "named = hello { $name }\n", problems);
        Assert.Equal(("You pry [] with \\the [].", null), texts["pry"]);
        Assert.Equal(" two lines\nand a brace { \\[kept\\] ", texts["edges"].Template);
        Assert.Equal("[] gives [] to []", texts["swapped"].Template);
        Assert.Equal(new[] { 1, 0, 1 }, texts["swapped"].Order);
        Assert.Equal("", texts["empty"].Template);
        Assert.Equal("first\nsecond", texts["many"].Template);
        // English is plain text and arguments: anything else is named, not shown
        Assert.False(texts.ContainsKey("wrong"));
        Assert.False(texts.ContainsKey("named"));
        Assert.Equal(2, problems.Count);
    }

    [Fact]
    public void AKeyRendersItsEnglishWithTheArgumentsInTheTextsOrder()
    {
        var swapped = new Anomaly.Core.DmShim.TextKey("test/swapped", "[] gives [] to []", new[] { 1, 0, 1 });
        Assert.Equal("B gives A to B", Anomaly.Core.DmShim.I18n.T(swapped, "A", "B"));
        var plain = new Anomaly.Core.DmShim.TextKey("test/plain", "50% \\[done\\]", null);
        Assert.Equal("50% [done]", Anomaly.Core.DmShim.I18n.T(plain));
        Assert.Equal(Anomaly.Core.DmShim.Dm.text("[] has \\a []", "Ann", "apple"), Anomaly.Core.DmShim.I18n.T(new Anomaly.Core.DmShim.TextKey("test/has", "[] has \\a []", null), "Ann", "apple"));
    }
}

/// <summary>The language files of <c>locale/</c>: every translation reads as Fluent and belongs to a key that exists.</summary>
public class LanguageFilesTests
{
    private static string LocaleRoot()
    {
        for (var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "AnomalyStation.sln"))) return System.IO.Path.Combine(dir.FullName, "locale");
        throw new InvalidOperationException("AnomalyStation.sln not found above the tests");
    }

    [Fact]
    public void EveryTranslationFileReadsAndNamesOnlyKeysEnglishHas()
    {
        string root = LocaleRoot(), english = System.IO.Path.Combine(root, "en");
        var wrong = new List<string>();
        int messages = 0;
        foreach (string language in System.IO.Directory.GetDirectories(root))
        {
            if (System.IO.Path.GetFileName(language) == "en") continue;
            var fluent = new FluentMessages(language, System.IO.Path.GetFileName(language), null);
            foreach (string file in System.IO.Directory.EnumerateFiles(language, "*.ftl", System.IO.SearchOption.AllDirectories))
            {
                string group = System.IO.Path.GetRelativePath(language, file).Replace('\\', '/');
                if (group.StartsWith("_obsolete/", StringComparison.Ordinal)) continue;
                group = group.Substring(0, group.Length - ".ftl".Length);
                string source = System.IO.Path.Combine(english, group + ".ftl");
                if (!System.IO.File.Exists(source)) { wrong.Add(group + ": no English file"); continue; }
                var keys = Anomaly.Core.DmShim.TextGroup.Parse(System.IO.File.ReadAllText(source), null);
                var bundle = fluent.Bundle(System.IO.File.ReadAllText(file), group);
                foreach (string name in bundle.GetMessageEnumerable())
                {
                    messages++;
                    if (!keys.ContainsKey(name)) wrong.Add(group + "/" + name + ": English has no such key");
                }
            }
            wrong.AddRange(fluent.Problems);
        }
        Assert.True(messages > 0, "no translation was found under " + root);
        Assert.True(wrong.Count == 0, wrong.Count + " problems, the first: " + string.Join("; ", wrong.GetRange(0, Math.Min(5, wrong.Count))));
    }
}
