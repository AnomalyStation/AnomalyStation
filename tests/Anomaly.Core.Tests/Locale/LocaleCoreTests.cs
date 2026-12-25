using Anomaly.Core.Locale;
using Xunit;

namespace Anomaly.Core.Tests.Locale;

/// <summary>The language-neutral locale core: a language's folder, and the forms of names in its messages.</summary>
public class LocaleCoreTests
{
    [Fact]
    public void Message_TakesANamesFormsAndGenderFromTheAttributesOfItsEntry()
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anomaly-names-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "names.ftl"), "saw = пила\n    .acc = пилу\n    .gender = female\nbox = ящик\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "said.ftl"),
                "takes = { CASE($a1, \"accusative\") }, { CASE($a1, \"gen\") }, { CASE($a1, \"nom\") }, { $a1 }: { GENDER($a1) ->\n   *[male] взят\n    [female] взята\n }\n");
            var fluent = new FluentMessages(folder, "ru", english => english is "saw" or "box" ? ("names", english) : null);
            string Takes(LocaleArg arg) => fluent.Render("said", "takes", new[] { arg });

            // a form the entry lacks is its plain form
            Assert.Equal("пилу, пила, пила, пила: взята", Takes(new LocaleArg("saw", gender: "male")));
            // an entry with no gender uses the gender the game gives
            Assert.Equal("ящик, ящик, ящик, ящик: взята", Takes(new LocaleArg("box", gender: "female")));
            // a name with no entry, and text that is never looked up, stay as they are
            Assert.Equal("Ann, Ann, Ann, Ann: взята", Takes(new LocaleArg("Ann", gender: "female")));
            Assert.Equal("saw, saw, saw, saw: взят", Takes(new LocaleArg("saw") { Raw = true }));
            Assert.Empty(fluent.Problems);
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    /// <summary>
    /// A raw text is looked up as a word by CASE, GENDER and WORD only: shown bare it stays the English (or the player's own
    /// text), and a selector goes by the English also when the text is already in the language.
    /// </summary>
    [Fact]
    public void ARawText_IsAWordOnlyForTheFunctions()
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anomaly-words-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "words.ftl"), "she = она\n    .acc = её\n    .gender = female\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "said.ftl"),
                "takes = { $a1 }, { WORD($a1) }, { CASE($a1, \"acc\") }, { GENDER($a1) }, { $a1 ->\n    [open] открыто\n    [She] вот она\n   *[other] иначе\n }\n"
                + "open = раскрыт\n    .acc = раскрытый\n");
            var fluent = new FluentMessages(folder, "ru", null, (english, _) => english == "she" ? ("words", "she") : null);
            string Takes(LocaleArg arg) => fluent.Render("said", "takes", new[] { arg });

            Assert.Equal("she, она, её, female, иначе", Takes(new LocaleArg("she") { Raw = true }));
            Assert.Equal("She, Она, Её, female, вот она", Takes(new LocaleArg("She") { Raw = true }));
            Assert.Equal("SHE, SHE, SHE, other, иначе", Takes(new LocaleArg("SHE") { Raw = true }));
            Assert.Equal("open, open, open, plural, открыто", Takes(new LocaleArg("open", gender: "plural") { Raw = true }));
            Assert.Equal(", , , other, иначе", Takes(new LocaleArg("") { Raw = true }));
            // a name is not a word
            Assert.Equal("she, she, she, male, иначе", Takes(new LocaleArg("she", gender: "male")));
            // a text already in the language: by its English, or by the forms of its own entry
            Assert.Equal("зк, она, её, female, иначе", Takes(new LocaleArg("зк") { Raw = true, English = "she" }));
            Assert.Equal("раскрыт, раскрыт, раскрытый, other, открыто", Takes(new LocaleArg("раскрыт") { Raw = true, English = "open", Entry = ("said", "open") }));
            Assert.Empty(fluent.Problems);
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    [Fact]
    public void Language_LoadsFromAFolder()
    {
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anomaly-locale-" + Guid.NewGuid().ToString("N"));
        string ru = System.IO.Path.Combine(root, "ru");
        System.IO.Directory.CreateDirectory(ru);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(ru, "language.toml"), "name = \"Русский\"\ngenders = \"male female neuter plural\"\n");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "not-a-language"));

            Assert.Equal(new[] { ("ru", "Русский") }, LocaleData.List(root));
            LocaleData lang = LocaleData.Load(ru);
            Assert.Equal("ru", lang.Code);
            Assert.Equal(4, lang.Genders.Length);
        }
        finally { System.IO.Directory.Delete(root, true); }
    }
}

/// <summary>Whole-text translation inside the game's HTML lines.</summary>
public class LocaleHtmlTests
{
    static string Lookup(string english) => english switch
    {
        "You hear a click." => "Вы слышите щелчок.",
        "can't reach!" => "не дотянуться!",
        "This is <b>bold</b> text." => "Это <b>жирный</b> текст.",
        "crowbar" => "лом",
        "Holds:<br>Nothing." => "Внутри:<br>Ничего.",
        _ => null,
    };

    [Theory]
    [InlineData("can't reach!", "не дотянуться!")]
    [InlineData("<span class='notice'>You hear a click.</span>", "<span class='notice'>Вы слышите щелчок.</span>")]
    [InlineData("<span class='notice'> You hear a click.\n</span>", "<span class='notice'> Вы слышите щелчок.\n</span>")]
    [InlineData("<span class='a'><span class='b'>You hear a click.</span><br>crowbar</span>", "<span class='a'><span class='b'>Вы слышите щелчок.</span><br>лом</span>")]
    [InlineData("<span>This is <b>bold</b> text.</span>", "<span>Это <b>жирный</b> текст.</span>")]
    [InlineData("<span>Unknown <b>crowbar</b> text</span>", "<span>Unknown <b>лом</b> text</span>")]
    [InlineData("<b>crowbar</b><br/><i>crowbar", "<b>лом</b><br/><i>лом")]
    // a block's lines are texts of their own, tags inside them or not; so are the items of a list, and a text of two lines
    [InlineData("<div><legend>crowbar</legend>This is <b>bold</b> text.<br>crowbar</div>", "<div><legend>лом</legend>Это <b>жирный</b> текст.<br>лом</div>")]
    [InlineData("<p><b>crowbar</b>\n\n&bull; This is <b>bold</b> text.\n&bull; crowbar</p>", "<p><b>лом</b>\n\n&bull; Это <b>жирный</b> текст.\n&bull; лом</p>")]
    [InlineData("<div>crowbar<br>Holds:<br>Nothing.<br>crowbar</div>", "<div>лом<br>Внутри:<br>Ничего.<br>лом</div>")]
    [InlineData("<span data-content=\"can&#39;t reach!\" class=\"tooltip\">crowbar</span>", "<span data-content=\"не дотянуться!\" class=\"tooltip\">лом</span>")]
    // a tag that nothing closes, at the start of a line and of the block that holds the line
    [InlineData("<span class='a'>This is <b>bold</b> text.<br><b><span class='b'>crowbar<span class='b'></b></span>", "<span class='a'>Это <b>жирный</b> текст.<br><b><span class='b'>лом<span class='b'></b></span>")]
    [InlineData("<br>\n<br", "<br>\n<br")]
    [InlineData("a < b", "a < b")]
    [InlineData("", "")]
    public void Translate(string html, string expected) => Assert.Equal(expected, LocaleHtml.Translate(html, Lookup));

    [Fact]
    public void Translate_ReportsUntranslatedTextRuns()
    {
        var missed = new List<string>();
        LocaleHtml.Translate("<span>Unknown <b>crowbar</b> 12 </span>", Lookup, missed.Add);
        Assert.Equal(new[] { "Unknown" }, missed);
        Assert.Equal("<b>x</b>", LocaleHtml.Translate("<b>x</b>", null));
    }
}

/// <summary>Parts of the locale core that the server-sent records lean on.</summary>
public class LocaleRecordSupportTests
{
    [Fact]
    public void Html_ResolvesCharacterReferencesForTheLookup()
        => Assert.Equal("не достать &lt;это&gt;!",
            LocaleHtml.Translate("can&#39;t reach &lt;it&gt;!", english => english == "can't reach <it>!" ? "не достать <это>!" : null));

    [Fact]
    public void Html_ALookupThatAnswersNothingSeesEveryCandidate()
    {
        var seen = new List<string>();
        string html = "<span class='a'>One <b>two</b></span> three";
        Assert.Equal(html, LocaleHtml.Translate(html, s => { seen.Add(s); return null; }));
        Assert.Equal(new[] { html, "One <b>two</b>", "One", "two", "three" }, seen);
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

/// <summary>A name that code gave a thing keeps its record for as long as the thing has it, whoever listens meanwhile.</summary>
public class KeptNameTests
{
    [Fact]
    public void ANameMadeByCodeKeepsItsRecordAndAPlayersTextHasNone()
    {
        var world = new Anomaly.Core.Kernel.World(116);
        using (world.Enter())
        {
            var told = new Anomaly.Core.DmShim.TextKey("test/told", "zw-told: []", null);
            var frozen = new Anomaly.Core.DmShim.TextKey("test/frozen", "\\improper zw-frozen []", null);
            Anomaly.Core.DmShim.I18n.Arg Told(object thing)
                => Assert.Single(Anomaly.Core.DmShim.I18n.Find(Anomaly.Core.DmShim.I18n.T(told, thing)).Args);

            // made while nobody asks for records, from the name another thing's type gives
            var screwdriver = new Anomaly.Core.Tg.obj_item_screwdriver();
            screwdriver.name = Anomaly.Core.DmShim.I18n.Kept(frozen, screwdriver.name);
            Anomaly.Core.DmShim.I18n.SetRecording(world, true);
            for (int i = 0; i < 10000; i++) Anomaly.Core.DmShim.I18n.T(told, i); // more than the texts made lately are kept
            GC.Collect();

            foreach (object given in new object[] { screwdriver, screwdriver.name })
            {
                Anomaly.Core.DmShim.I18n.Arg name = Told(given);
                Assert.Equal((Anomaly.Core.DmShim.I18n.ArgKind.Nested, "zw-frozen screwdriver"), (name.Kind, name.Text)); // without \improper's mark
                Assert.Same(frozen, name.Nested.Key);
                Assert.Same(Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver, Assert.Single(name.Nested.Args).Nested.Key);
            }
            // a line shows the name inside tags of its own: found by its value once it was put into a text
            Assert.Same(frozen, Anomaly.Core.DmShim.I18n.Find("zw-" + "frozen " + new string("screwdriver")).Key);

            // the same words written by a player: another string, so no record
            screwdriver.name = new string("zw-frozen screwdriver");
            Assert.Equal(Anomaly.Core.DmShim.I18n.ArgKind.Name, Told(screwdriver).Kind);
            screwdriver.name = new string("wrench");
            Assert.Equal((Anomaly.Core.DmShim.I18n.ArgKind.Name, null), (Told(screwdriver).Kind, Told(screwdriver).Key));
        }
    }

    [Fact]
    public void ANameMadeAgainIsTheSameStringOnlyWithTheSameRecord()
    {
        using (new Anomaly.Core.Kernel.World(118).Enter())
        {
            var shared = new Anomaly.Core.DmShim.TextKey("test/shared", "zw-shared []", null);
            string own = new Anomaly.Core.Tg.obj_item_screwdriver().name;
            string made = Anomaly.Core.DmShim.I18n.Kept(shared, own);
            Assert.Same(made, Anomaly.Core.DmShim.I18n.Kept(shared, own));

            // the same words with a player's text in them: a record of its own, and the first keeps its
            string players = Anomaly.Core.DmShim.I18n.Kept(shared, new string("screwdriver"));
            Assert.Equal(made, players);
            Assert.NotSame(made, players);
            Assert.NotNull(Assert.Single(Anomaly.Core.DmShim.I18n.OfString(made).Args).Nested);
            Assert.Null(Assert.Single(Anomaly.Core.DmShim.I18n.OfString(players).Args).Nested);
        }
    }

    [Fact]
    public void ANameCutBackHasItsRecordAgainAndAPlayersTextHasNone()
    {
        using (new Anomaly.Core.Kernel.World(117).Enter())
        {
            var frozen = new Anomaly.Core.DmShim.TextKey("test/frozen", "zw-frozen []", null);
            string Thawed(string name)
            {
                string made = Anomaly.Core.DmShim.I18n.Kept(frozen, name);
                return Anomaly.Core.DmShim.I18n.LeftOf(made, made.Replace("zw-frozen ", ""));
            }
            string own = Thawed(new Anomaly.Core.Tg.obj_item_screwdriver().name), players = Thawed(new string("screwdriver"));
            Assert.Equal(("screwdriver", "screwdriver"), (own, players));
            Assert.Same(Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver, Anomaly.Core.DmShim.I18n.OfString(own).Key);
            Assert.Null(Anomaly.Core.DmShim.I18n.OfString(players));

            // a heretic's influence: the name as the joined text was, and its record stays when only \improper's mark is taken off
            var pair = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_influences.text;
            string influence = Anomaly.Core.DmShim.I18n.Kept(pair, "aggressive", "cold");
            Assert.Equal(Anomaly.Core.DmShim.Dm.text("\\improper") + "aggressive" + " " + "cold", influence);
            string bare = Anomaly.Core.DmShim.I18n.LeftOf(influence, Anomaly.Core.Tg.GlobalProcs.format_text(influence) as string);
            Assert.Equal(Anomaly.Core.Tg.GlobalProcs.format_text(influence), bare);
            Assert.Same(pair, Anomaly.Core.DmShim.I18n.OfString(bare).Key);
        }
    }

    [Fact]
    public void AnEntrysFormsTakeItsValues()
    {
        string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anomaly-kept-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "names.ftl"), "saw = пила\n    .acc = пилу\n    .gender = female\n"
                + "frozen = { GENDER($a1) ->\n    [female] мёрзлая\n   *[other] мёрзлый\n } { $a1 }\n    .acc = мёрзлую { CASE($a1, \"acc\") }\n    .gender = { GENDER($a1) }\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "said.ftl"), "takes = { CASE($a1, \"acc\") }, { CASE($a1, \"gen\") }, { $a1 }: { GENDER($a1) }\n");
            var fluent = new FluentMessages(folder, "ru", english => english == "saw" ? ("names", "saw") : null);
            var inner = new[] { new LocaleArg("saw") };
            var name = new LocaleArg(fluent.Render("names", "frozen", inner)) { Raw = true, English = "frozen saw", Entry = ("names", "frozen"), EntryArgs = inner };
            Assert.Equal("мёрзлую пилу, мёрзлая пила, мёрзлая пила: female", fluent.Render("said", "takes", new[] { name }));
            Assert.Empty(fluent.Problems);
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }
}

/// <summary>The key a name argument carries: that of its type's name, while the atom still has that name.</summary>
public class NameKeyTests
{
    [Fact]
    public void AnAtomWithItsTypesOwnNameCarriesThatNamesKey()
    {
        var world = new Anomaly.Core.Kernel.World(115);
        using (world.Enter())
        {
            Anomaly.Core.DmShim.I18n.SetRecording(world, true);
            var told = new Anomaly.Core.DmShim.TextKey("test/told", "zw-told: []", null);
            Anomaly.Core.DmShim.I18n.Arg Told(Anomaly.Core.Tg.atom thing)
                => Assert.Single(Anomaly.Core.DmShim.I18n.Find(Anomaly.Core.DmShim.I18n.T(told, thing)).Args);

            var screwdriver = new Anomaly.Core.Tg.obj_item_screwdriver();
            Assert.Same(Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver, Told(screwdriver).Key);
            // another type of the same English name has its own key; a type with no name of its own has its parent's
            Assert.Same(Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver_nuke, Told(new Anomaly.Core.Tg.obj_item_screwdriver_nuke()).Key);
            Assert.Same(Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver, Told(new Anomaly.Core.Tg.obj_item_screwdriver_red()).Key);
            // \improper is no part of the name shown
            Assert.Same(Anomaly.Core.Tg.Texts.types_obj_item.obj_item_ai_module, Told(new Anomaly.Core.Tg.obj_item_ai_module()).Key);
            // named by hand-written code, or renamed: no key
            Assert.Null(Told(new Anomaly.Core.Tg.obj_item_radio()).Key);
            screwdriver.name = "zw-driver";
            Anomaly.Core.DmShim.I18n.Arg renamed = Told(screwdriver);
            Assert.Equal((Anomaly.Core.DmShim.I18n.ArgKind.Name, "zw-driver"), (renamed.Kind, renamed.Text));
            Assert.Null(renamed.Key);

            // a message of the same text made earlier does not take the name's place
            Anomaly.Core.DmShim.I18n.T(new Anomaly.Core.DmShim.TextKey("test/same", "screwdriver", null));
            Assert.Equal(Anomaly.Core.DmShim.I18n.ArgKind.Name, Told(new Anomaly.Core.Tg.obj_item_screwdriver()).Kind);
        }
    }
}

/// <summary>What a mob says out of its type's data has a key; the same words of a player have none.</summary>
public class MobLineTests
{
    [Fact]
    public void AnAnimalsLineIsKnownByItsKeyAndAPlayersIsNot()
    {
        var world = new Anomaly.Core.Kernel.World(118);
        using (world.Enter())
        {
            var dog = new Anomaly.Core.Tg.mob_living_basic_pet_dog_corgi();
            Assert.Null(Anomaly.Core.Tg.GlobalProcs.game_words(dog, "Woof!")); // nobody asks for records
            Anomaly.Core.DmShim.I18n.SetRecording(world, true);

            Anomaly.Core.Tg.obj_item_screwdriver machine = new();
            dog.ckey = "zw-player";
            Assert.Null(Anomaly.Core.Tg.GlobalProcs.game_words(dog, "Woof!"));
            dog.ckey = null;
            Assert.Equal("misc/speech/woof", Anomaly.Core.Tg.GlobalProcs.game_words(dog, "Woof!").Key.Id);
            // say() encodes what it is given
            Assert.StartsWith("misc/speech/", Anomaly.Core.Tg.GlobalProcs.game_words(machine, "I&#39;m still waiting for food").Key.Id);
            Assert.Null(Anomaly.Core.Tg.GlobalProcs.game_words(dog, "zw-woof"));

            // a text marked as a player's own stays theirs, and any text comes back the same
            string own = Anomaly.Core.DmShim.I18n.Verbatim("Bark!");
            Assert.Same(own, Anomaly.Core.Tg.GlobalProcs.mob_line(own));
            Assert.Equal("Bark!", Anomaly.Core.Tg.GlobalProcs.mob_line("Bark!"));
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
        foreach (Type type in Anomaly.Core.Tg.Texts.TextKeyClasses.All)
        {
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
        Assert.Equal(keys, Anomaly.Core.DmShim.TextKey.All(Anomaly.Core.Tg.Texts.TextKeyClasses.All).Count);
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
