using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Maptext;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Anomaly.Protocol;
using Xunit;

namespace Anomaly.Server.Tests.Locale;

/// <summary>The language is the process's own: the tests that set one run alone, so no other test reads a text of theirs.</summary>
[CollectionDefinition("client language", DisableParallelization = true)]
public class ClientLanguageCollection
{
}

/// <summary>
/// The client's lookup of interface text (<see cref="Loc"/>). The language is the process's own, so a test sets one
/// made for it and takes it off again.
/// </summary>
[Collection("client language")]
public class ClientLocTests
{
    private static readonly TextKey YourName = Anomaly.Client.Texts.client_ConnectScreen.your_name; // "your name"

    // an entry of a language made for the test
    internal static void Write(string folder, TextKey key, string fluent)
    {
        int slash = key.Id.LastIndexOf('/');
        string file = Path.Combine(folder, key.Id.Substring(0, slash) + ".ftl");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.AppendAllText(file, key.Id.Substring(slash + 1) + " = " + fluent + "\n");
    }

    internal static void WithLanguage(Action<string> write, Action check)
    {
        string folder = Path.Combine(Path.GetTempPath(), "anomaly-client-loc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            write(folder);
            Loc.Set(new LocaleData { Code = "zz" }, new FluentMessages(folder, "ru", Loc.EntryOf, Loc.WordOf));
            check();
            Assert.Empty(Loc.Messages.Problems);
        }
        finally
        {
            Loc.Set(null);
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Find_TranslatesWholeTextsAndLabelsBuiltFromParts()
    {
        WithLanguage(folder =>
        {
            Write(folder, Anomaly.Client.Texts.client_ConnectScreen.host, "Хост зк");
            Write(folder, Anomaly.Client.Texts.client_ConnectScreen.port, "Порт зк");
            Write(folder, YourName, "имя зк");
        }, () =>
        {
            Assert.Equal("Хост зк", Loc.T("Host"));
            Assert.Equal("Хост зк: 200%", Loc.T("Host: 200%"));
            Assert.Equal("Хост зк: Порт зк", Loc.T("Host: Port"));
            Assert.Equal("Zq other: Порт зк", Loc.T("Zq other: Port"));
            Assert.Equal("▸ Порт зк  · 4", Loc.T("▸ Port  · 4"));
            Assert.Equal("имя зк #1000862", Loc.T("your name #1000862"));
            Assert.Equal("Имя зк", Loc.T("Your name"));
            Assert.Equal("Zq nothing", Loc.T("Zq nothing"));
            Assert.Null(Loc.Find("Zq nothing"));
        });
        Assert.Equal("Host", Loc.T("Host"));
    }

    /// <summary>Of two keys with one English text the interface's own comes first, then its labels held with no key, then the rest.</summary>
    [Fact]
    public void AText_TakesTheInterfacesKeyBeforeATypesName()
    {
        var types = TextKey.All(Anomaly.Core.Tg.Texts.TextKeyClasses.All).Values
            .Where(key => key.Id.StartsWith("types/") && !key.Id.EndsWith("--desc") && key.Shown != null).ToLookup(key => key.Shown);
        TextKey shown = TextKey.All(Anomaly.Client.Texts.TextKeyClasses.All).Values.First(key => key.Shown != null && types.Contains(key.Shown));
        TextKey label = TextKey.All([typeof(Anomaly.Core.Tg.Texts.misc_labels)]).Values.First(key => types.Contains(key.Shown));
        WithLanguage(folder =>
        {
            Write(folder, types[shown.Shown].First(), "зк имя");
            Write(folder, shown, "зк надпись");
            Write(folder, types[label.Shown].First(), "зк имя типа");
            Write(folder, label, "зк метка");
        }, () =>
        {
            Assert.Equal("зк надпись", Loc.T(shown.Shown), ignoreCase: true);
            Assert.Equal("зк метка", Loc.T(label.Shown), ignoreCase: true);
        });
    }

    /// <summary>
    /// A text of a window's data that was made with values is shown from its record, alone, in a label joined by the client and as a value of the
    /// client's own text; a text put together from pieces has each piece translated, by its record or its English, between its tags too.
    /// </summary>
    [Fact]
    public void AWindowsMadeText_IsShownFromItsRecord()
    {
        TextKey wine = Anomaly.Core.Tg.Texts.modules_reagents_chemistry_reagents_drinks_alcohol_reagents.mixed_wine;
        TextKey joined = Anomaly.Core.Tg.Texts.__HELPERS__string_lists.joined, search = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_StackCrafting.amount;
        WithLanguage(folder =>
        {
            Write(folder, wine, "зк вино ({ $a1 })\n    .gen = зк вина ({ $a1 })");
            Write(folder, YourName, "имя зк");
            Write(folder, joined, "{ WORD($a1) }"); // it is only its pieces in every language, whatever a language says of it
            Write(folder, search, "Нет { CASE($a1, \"gen\") }");
        }, () =>
        {
            Assert.Null(Loc.Find("Mixed zq Wine"));
            Loc.Learn(new Dictionary<string, TextRecord>
            {
                ["Mixed zq Wine"] = new(wine.Hash, [new TextArg(TextArgKind.Raw, "zq")]),
                ["<b>your name</b>, typed your name, Mixed zq Wine"] = new(joined.Hash,
                    [new TextArg(TextArgKind.Raw, "<b>your name</b>"), new TextArg(TextArgKind.Raw, ", "), new TextArg(TextArgKind.Verbatim, "typed your name"), new TextArg(TextArgKind.Raw, ", "),
                        new TextArg(TextArgKind.Nested, "Mixed zq Wine", Nested: new(wine.Hash, [new TextArg(TextArgKind.Raw, "zq")]))]),
            });
            Assert.Equal("зк вино (zq)", Loc.T("Mixed zq Wine"));
            Assert.Equal("зк вино (zq): 5", Loc.T("Mixed zq Wine: 5"));
            Assert.Equal("Нет зк вина (zq)", Loc.T(search, "Mixed zq Wine"));
            Assert.True(Loc.Matches("вино", "Mixed zq Wine"));
            Assert.Equal("<b>имя зк</b>, typed your name, зк вино (zq)", Loc.TextOf("<b>your name</b>, typed your name, Mixed zq Wine"));
            Assert.Equal("<h1>зк вино (zq)</h1><p>имя зк</p>", Loc.Page("<h1>Mixed zq Wine</h1><p>your name</p>"));
        });
        Assert.Equal("Mixed zq Wine", Loc.T("Mixed zq Wine"));
    }

    [Fact]
    public void AnAmount_IsShownWithItsUnitAndAListSortedAsItIsShown()
    {
        var units = typeof(Anomaly.Client.Texts.client_Shared_Locale_Loc);
        TextKey Unit(string name) => (TextKey)units.GetField("unit_" + name).GetValue(null);
        WithLanguage(folder =>
        {
            Write(folder, Unit("u"), "{ $a1 } зк");
            Write(folder, Unit("k"), "{ $a1 } К");
            Write(folder, Unit("sheets"), "{ $a1 } { $a1 ->\n    [one] лист\n    [few] листа\n   *[many] листов\n }");
            Write(folder, YourName, "аа зк");
            Write(folder, Anomaly.Client.Texts.client_ConnectScreen.host, "яя зк");
        }, () =>
        {
            Assert.Equal("10 зк", Loc.T("10u"));
            Assert.Equal("293.15 К", Loc.T("293.15 K"));
            Assert.Equal("аа зк 10 зк", Loc.T("your name 10u"));
            Assert.Equal("аа зк: 2 зк", Loc.T("your name: 2u"));
            Assert.Equal(["1 лист", "3 листа", "5 листов"], new[] { "1 sheet", "3 sheets", "5 sheets" }.Select(Loc.T));
            Assert.Equal("5 kW", Loc.T("5 kW")); // the language has no such unit
            Assert.Equal(["your name", "Host"], new[] { "Host", "your name" }.OrderBy(text => text, Loc.Order));
        });
        Assert.Equal(["Host", "your name"], new[] { "your name", "Host" }.OrderBy(text => text, Loc.Order));
        Assert.Equal("10u", Loc.T("10u"));
    }

    [Fact]
    public void ALabelOfAnAction_IsShownByItsRecordElseByItsEnglish()
    {
        TextKey insert = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_carbon_context.headpat;
        WithLanguage(folder =>
        {
            Write(folder, insert, "Погладить зк");
            Write(folder, Anomaly.Client.Texts.client_Shared_Play_KeyChips.use, "Применить зк");
            Write(folder, Anomaly.Client.Texts.client_Shared_Play_LiveHud.drop, "Бросить зк");
        }, () =>
        {
            KeyBindings keys = KeyBindings.Defaults();
            var hints = new ContextHintsMessage { HeldUse = "Use", HeldAlt = "Zq label", Hints = { new ContextHint(ClickButton.Left, ClickModifiers.None, "Zq label") } };
            Assert.Equal(["Применить зк", "Zq label", "Бросить зк"], LiveHud.HintLines(keys, hints).Select(line => line.Text));
            hints.LabelRecords = new() { ["Zq label"] = new TextRecord(insert.Hash, []) };
            Assert.Equal(["Применить зк", "Погладить зк", "Бросить зк"], LiveHud.HintLines(keys, hints).Select(line => line.Text));
            foreach (HintMode mode in new[] { HintMode.Classic, HintMode.All })
                Assert.Equal("Погладить зк", KeyChips.Prompts(hints, keys, mode)[0].Text);
            RadialEntry entry = RadialModel.Build(hints, 0, false)[0];
            Assert.Equal(("Zq label", "Погладить зк"), (entry.Label, entry.Text)); // the server is still named the English one
            Assert.Equal(entry, RadialModel.Build(hints, 0, false)[0]); // an equal answer replaces nothing
        });
    }

    [Fact]
    public void TheTitleAtTheRoundsStart_HasItsJobAndAreaInTheLanguage()
    {
        string Title(string typed) => "<span style='font-family: \"Pixellari\"; font-size: 12pt'>" + typed + "</span>";
        const string Whole = "\n\t\tASSISTANT - ZQ - ASSISTANT\n\t\tASSISTANT\n\t\tBRIDGE\n\t\t2563-12-23\n\t";
        Assert.Equal(Title(Whole), SpawnTitle.InLanguage(Title(Whole))); // English
        WithLanguage(folder =>
        {
            Write(folder, Anomaly.Core.Tg.Texts.misc_jobs.assistant, "Ассистент зк");
            Write(folder, Anomaly.Core.Tg.Texts.types_area_station.area_station_command_bridge, "Мостик зк");
        }, () =>
        {
            Assert.Equal(Title("\n\t\tASSISTANT - ZQ - АССИСТЕНТ ЗК\n\t\tASSISTANT\n\t\tМОСТИК ЗК\n\t\t2563-12-23\n\t"), SpawnTitle.InLanguage(Title(Whole)));
            // while it is typed, a job or an area waits for its whole line
            Assert.Equal(Title("\n\t\tZQ - "), SpawnTitle.InLanguage(Title("\n\t\tZQ - ASSIST")));
            Assert.Equal(Title("\n\t\tZQ"), SpawnTitle.InLanguage(Title("\n\t\tZQ")));
            Assert.Equal(Title("\n\t\tZQ - АССИСТЕНТ ЗК\n\t\tST\n\t\t"), SpawnTitle.InLanguage(Title("\n\t\tZQ - ASSISTANT\n\t\tST\n\t\tBRI")));
            Assert.Equal(Title("ASSISTANT - ASSISTANT"), SpawnTitle.InLanguage(Title("ASSISTANT - ASSISTANT"))); // another text of that font
        });
    }

    /// <summary>A tooltip comes with no records: its line about an item's force is one text, so the value agrees with the label.</summary>
    [Fact]
    public void AnItemsForce_IsOneTextWithItsLabel()
        => WithLanguage(folder =>
        {
            Write(folder, Anomaly.Core.Tg.Texts.game_objects_items.force_low, "<b>Сила:</b> низкая");
            Write(folder, Anomaly.Core.Tg.Texts.misc_phrases.low, "низких");
        }, () => Assert.Equal("Zq thing<br><b>Сила:</b> низкая", Loc.Html("Zq thing<br><b>Force:</b> low")));

    /// <summary>What windows make of the names in their data: a job alone or after a name, amounts, lists. Names nobody knows stay.</summary>
    [Fact]
    public void NamesInWindowData_AreShownInTheLanguageAndFoundByIt()
        => WithLanguage(folder =>
        {
            Write(folder, Anomaly.Core.Tg.Texts.misc_jobs.assistant, "Ассистент зк");
            Write(folder, Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar, "зк лом");
            Write(folder, Anomaly.Core.Tg.Texts.types_obj_item.obj_item_wrench, "зк ключ");
        }, () =>
        {
            string crowbar = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar.Shown, wrench = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_wrench.Shown;
            Assert.Equal("Ассистент зк", Loc.T("Assistant"));
            Assert.Equal("Zq Bell (Ассистент зк)", Loc.T("Zq Bell (Assistant)"));
            Assert.Equal("Zq Bell | Ассистент зк", Loc.T("Zq Bell | Assistant"));
            Assert.Equal("<i>Assistant</i>", Loc.Html("<i>Assistant</i>")); // in a chat line it may be what someone said

            Assert.Equal("3x зк лом", Loc.T("3x " + crowbar));
            Assert.Equal("зк лом 2.5u", Loc.T(crowbar + " 2.5u"));
            Assert.Equal("зк лом (12)", Loc.T(crowbar + " (12)"));
            Assert.Equal("зк лом 2x, зк ключ", Loc.T($"{crowbar} 2x, {wrench}"));
            Assert.Equal("Зк лом\u00A04x", Loc.T(TguiFormat.CssCapitalize(crowbar) + "\u00A04x")); // the crafting window: a space that breaks no line
            Assert.Null(Loc.Find($"Zq take it, {wrench}")); // a sentence, not a list of names

            Assert.True(Loc.Matches("ЛОМ", crowbar));
            Assert.True(Loc.Matches(crowbar.ToUpperInvariant(), wrench, crowbar));
            Assert.False(Loc.Matches("лом", wrench, null));
            Assert.Equal([crowbar], new[] { crowbar, wrench }.Where(Anomaly.Client.Shared.Tgui.TguiFormat.CreateSearch<string>(" лом ", name => name)));
        });

    [Fact]
    public void AnEmotesName_IsFoundByItsEnglish()
        => WithLanguage(folder => Write(folder, Anomaly.Core.Tg.Texts.misc_emotes.airguitar, "зк гитарист"), () =>
        {
            Assert.Equal("зк гитарист", Loc.T("airguitar"));
            Assert.Equal("Зк гитарист", Loc.T("Airguitar"));
        });

    /// <summary>
    /// A text that arrives with no key, and a name inside a message, is found by its English: a type's name before a
    /// message of the same text, and without regard to the capitals tg's code gives it.
    /// </summary>
    [Fact]
    public void AText_IsFoundByItsEnglishTheNamesOfTypesFirst()
    {
        TextKey crowbar = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar;
        TextKey about = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar__desc;
        TextKey module = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_ai_module;       // \improper AI module
        TextKey appendixMessage = Anomaly.Core.Tg.Texts.modules_surgery_organs_internal_appendix__appendix.appendix;
        TextKey appendix = TextKey.All(Anomaly.Core.Tg.Texts.TextKeyClasses.All).Values.First(key => key.Id.StartsWith("types/")
            && !key.Id.EndsWith("--desc") && string.Equals(key.Shown, appendixMessage.Shown, StringComparison.OrdinalIgnoreCase));
        string folder = Path.Combine(Path.GetTempPath(), "anomaly-client-loc-" + Guid.NewGuid().ToString("N"));
        void Entry(TextKey key, string fluent) => Write(folder, key, fluent);
        Entry(crowbar, "зк лом\n    .gen = зк лома");
        Entry(about, "Зк небольшой лом.");
        Entry(module, "зк модуль");
        Entry(appendixMessage, "зк сообщение");
        Entry(appendix, "зк имя");
        try
        {
            Loc.Set(new LocaleData { Code = "zz" }, new FluentMessages(folder, "ru", Loc.EntryOf, Loc.WordOf));
            Assert.Equal("зк лом", Loc.T(crowbar.Shown));
            string capital = char.ToUpperInvariant(crowbar.Shown[0]) + crowbar.Shown.Substring(1);
            Assert.Equal("Зк лом", Loc.T(capital));
            Assert.Equal("Зк лом", Loc.T(crowbar.Shown.ToUpperInvariant()));
            Assert.Equal("зк модуль", Loc.T("AI module"));
            Assert.Equal("<i>Зк небольшой лом.</i>", Loc.Html("<i>" + about.Shown + "</i>"));
            Assert.Null(Loc.Find("zq no such text"));

            Assert.Equal(("types/obj.item", "obj-item-crowbar"), Loc.EntryOf(capital));
            Assert.Equal(appendix.Id, Loc.EntryOf(appendixMessage.Shown) is var (group, name) ? group + "/" + name : null);
            Assert.Null(Loc.EntryOf("zq no such text"));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally
        {
            Loc.Set(null);
            Directory.Delete(folder, true);
        }
    }

    /// <summary>
    /// A name inside a message is its type's own entry when the server gave the key, so two types of one English name
    /// differ; with no key only a name of that English is taken, and other text is never matched ignoring case.
    /// </summary>
    [Fact]
    public void AName_IsFoundByItsKeyElseAmongTheNamesOnly()
    {
        TextKey kicks = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_alien_larva_larva_defense.kicks;
        TextKey tool = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver;
        TextKey nuke = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_screwdriver_nuke;
        TextKey wrench = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_wrench;
        TextKey stop = Anomaly.Core.Tg.Texts.datums_brain_damage_special.stop; // "Stop!"
        TextKey on = Anomaly.Core.Tg.Texts.datums_wires_explosive.on;
        Assert.Equal(tool.Shown, nuke.Shown);
        string folder = Path.Combine(Path.GetTempPath(), "anomaly-client-loc-" + Guid.NewGuid().ToString("N"));
        void Entry(TextKey key, string fluent) => Write(folder, key, fluent);
        Entry(kicks, "{ $a1 }: { CASE($a2, \"acc\") }");
        Entry(tool, "зк отвёртка\n    .acc = зк отвёртку");
        Entry(nuke, "зк ключ бомбы\n    .acc = зк ключ от бомбы");
        Entry(stop, "зк стой");
        Entry(on, "зк вкл");
        Entry(YourName, "зк надпись");
        string Kick(string who, string what, ulong key) => Loc.Html("zq line", new[] { new Anomaly.Protocol.TextRun(0, new Anomaly.Protocol.TextRecord(kicks.Hash, new[]
        {
            new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Name, who),
            new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Name, what, Key: key),
        })) });
        try
        {
            Loc.Set(new LocaleData { Code = "zz" }, new FluentMessages(folder, "ru", Loc.EntryOf, Loc.WordOf));
            Assert.Equal("Ann: зк отвёртку", Kick("Ann", "screwdriver", tool.Hash));
            Assert.Equal("Ann: зк ключ от бомбы", Kick("Ann", "screwdriver", nuke.Hash));
            Assert.Matches("^Ann: зк (отвёртку|ключ от бомбы)$", Kick("Ann", "screwdriver", 0));
            Assert.Matches("^Ann: зк (отвёртку|ключ от бомбы)$", Kick("Ann", "screwdriver", wrench.Hash)); // no entry for the key: by the text
            Assert.Equal("Stop!: зк надпись", Kick("Stop!", YourName.Shown, 0)); // a message's text is no name; an interface text is shown plain

            Assert.Equal("зк стой", Loc.T("Stop!"));
            Assert.Equal("STOP!", Loc.T("STOP!"));
            Assert.Equal("stop!", Loc.T("stop!"));
            Assert.Equal("Зк вкл", Loc.T("On"));
            Assert.Equal("ON", Loc.T("ON"));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally
        {
            Loc.Set(null);
            Directory.Delete(folder, true);
        }
    }

    /// <summary>
    /// A word that code passes into a sentence ("he", "chest", an attack verb) is found where the translation asks for it, and
    /// nowhere else: a player's text equal to one is shown as it was written, as a value and as a whole text.
    /// </summary>
    [Fact]
    public void AWordOfASentence_IsTranslatedOnlyWhereTheTranslationAsks()
    {
        TextKey kicks = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_alien_larva_larva_defense.kicks;
        TextKey pulses = Anomaly.Core.Tg.Texts.modules_mob_mob.pulses_red_as_absorbs_magic_energy;
        TextKey stop = Anomaly.Core.Tg.Texts.datums_brain_damage_special.stop; // "Stop!"
        string Line(TextKey key, params Anomaly.Protocol.TextArg[] args)
            => Loc.Html("zq line", [new Anomaly.Protocol.TextRun(0, new Anomaly.Protocol.TextRecord(key.Hash, args))]);
        static Anomaly.Protocol.TextArg Raw(string text) => new(Anomaly.Protocol.TextArgKind.Raw, text);
        TextKey examined = Anomaly.Core.Tg.Texts.game_atom_atom_examine.text; // "<i>[]</i>", around a description
        TextKey described = Anomaly.Core.Tg.Texts.misc_descriptions.free_pills_at_no_cost_how_could;
        WithLanguage(folder =>
        {
            Write(folder, described, "зк тир");
            Write(folder, Anomaly.Core.Tg.Texts.misc_jobs.assistant, "Зк ассистент\n    .pre = Зк ассистенте");
            Write(folder, Anomaly.Core.Tg.Texts.misc_pronouns.he, "зк он\n    .gender = male");
            Write(folder, Anomaly.Core.Tg.Texts.misc_zones.chest, "зк грудь\n    .pre = зк груди");
            Write(folder, Anomaly.Core.Tg.Texts.misc_verbs.slashes, "зк режет");
            Write(folder, Anomaly.Core.Tg.Texts.misc_verbs.ineffectively, "зк зря");
            Write(folder, Anomaly.Core.Tg.Texts.misc_verbs.without_leaving_a_mark, ", зк без следа!");
            Write(folder, kicks, "{ GENDER($a1) }: { WORD($a1) } { WORD($a2) }");
            Write(folder, pulses, "{ $a1 }: { CASE($a2, \"pre\") }");
            Write(folder, stop, "зк стой\n    .pre = зк стое");
            Write(folder, Anomaly.Core.Tg.Texts.misc_verbs.cut, "зк режете");
            Write(folder, Anomaly.Core.Tg.Texts.misc_things.apple_tree, "Зк яблоня\n    .pre = Зк яблоне");
            Write(folder, Anomaly.Core.Tg.Texts.misc_phrases.cut, "зк порез\n    .pre = зк порезе");
            Write(folder, Anomaly.Core.Tg.Texts.modules_language_monkey.monkey, "зк обезьяна ({ $a1 })\n    .pre = зк обезьяне ({ $a1 })\n    .gender = female");
            Write(folder, Anomaly.Core.Tg.Texts.__HELPERS__lists.list, "{ $a1 }{ $a2 }{ $a3 }{ $a4 }\n    .pre = { CASE($a1, \"pre\") }{ CASE($a2, \"pre\") }{ $a3 }{ CASE($a4, \"pre\") }");
            Write(folder, Anomaly.Core.Tg.Texts.modules_mob_living_living.text, "{ $a1 } ({ $a2 })\n    .pre = { CASE($a1, \"pre\") } ({ $a2 })\n    .gender = { GENDER($a1) }");
        }, () =>
        {
            Assert.Equal("male: Зк он зк режет", Line(kicks, Raw("He"), Raw("slashes")));
            Assert.Equal("chest: зк груди", Line(pulses, Raw("chest"), Raw("chest")));
            // a phrase the code joined from words is said word by word; one that is an entry as a whole, as that entry
            Assert.Equal("male: Зк он зк зря зк режет", Line(kicks, Raw("He"), Raw("ineffectively slashes")));
            Assert.Equal("male: Зк он , зк без следа!", Line(kicks, Raw("He"), Raw(", without leaving a mark!")));
            Assert.Equal("male: Зк он .", Line(kicks, Raw("He"), Raw(".")));
            // a word that is a verb and a noun: the verb where the sentence asks for a word, the noun where it asks for a form
            Assert.Equal("male: Зк он зк режете", Line(kicks, Raw("He"), Raw("cut")));
            Assert.Equal("chest: зк порезе", Line(pulses, Raw("chest"), Raw("cut")));
            // a word that code picked with the space after it, and a job in small letters
            Assert.Equal("male: Зк он  зк режет", Line(kicks, Raw("He "), Raw("slashes")));
            Assert.Equal("chest: зк груди", Line(pulses, Raw("chest"), Raw("chest "))); // the line's own end has no space
            Assert.Equal("chest: зк ассистенте", Line(pulses, Raw("chest"), Raw("assistant")));
            Assert.Equal("chest: Зк ассистенте", Line(pulses, Raw("chest"), Raw("Assistant")));
            // a description picked from a list has no record: inside a text that is only marks around it, it is found by its English; a word or a name is not
            Assert.Equal("<i>зк тир</i>", Loc.Html("<i>a shot</i>", [new Anomaly.Protocol.TextRun(0, new Anomaly.Protocol.TextRecord(examined.Hash, [Raw(described.Shown)]))]));
            Assert.Equal("<i>chest</i>", Loc.Html("<i>chest</i>", [new Anomaly.Protocol.TextRun(0, new Anomaly.Protocol.TextRecord(examined.Hash, [Raw("chest")]))]));
            // a plant's name, which code puts in small letters
            Assert.Equal("chest: Зк яблоне", Line(pulses, Raw("chest"), Raw("Apple Tree")));
            Assert.Equal("chest: зк яблоне", Line(pulses, Raw("chest"), Raw("apple tree")));
            // a text with a key of its own gives the forms of that key's entry
            Assert.Equal("chest: зк стое", Line(pulses, Raw("chest"),
                new(Anomaly.Protocol.TextArgKind.Nested, "Stop!", Nested: new Anomaly.Protocol.TextRecord(stop.Hash, []))));
            // a name code made with a number has its forms with the number in them, and those of the name it was made from
            var monkey = new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Nested, "monkey (517)", Nested: new Anomaly.Protocol.TextRecord(
                Anomaly.Core.Tg.Texts.modules_language_monkey.monkey.Hash, [new(Anomaly.Protocol.TextArgKind.Number, "517", 517)]));
            Assert.Equal("chest: зк обезьяне (517)", Line(pulses, Raw("chest"), monkey));
            Assert.Equal("female: зк обезьяна (517) зк режет", Line(kicks, monkey, Raw("slashes")));
            // a text that is only its value passes the value's forms on
            Assert.Equal("\\the []", Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_human_defense.text.Template);
            Assert.Equal("chest: зк обезьяне (517)", Line(pulses, Raw("chest"), new(Anomaly.Protocol.TextArgKind.Nested, "monkey (517)",
                Nested: new Anomaly.Protocol.TextRecord(Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_human_defense.text.Hash, [monkey]))));
            var numbered = new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Nested, "chest (3)", Nested: new Anomaly.Protocol.TextRecord(
                Anomaly.Core.Tg.Texts.modules_mob_living_living.text.Hash, [Raw("chest"), new(Anomaly.Protocol.TextArgKind.Number, "3", 3)]));
            Assert.Equal("chest: зк груди (3)", Line(pulses, Raw("chest"), numbered));
            // a list put together from its things gives each of them in the form the sentence asks the list for
            var things = new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Nested, "chest and monkey (517)", Nested: new Anomaly.Protocol.TextRecord(
                Anomaly.Core.Tg.Texts.__HELPERS__lists.list.Hash, [Raw(""), Raw("chest"), Raw(" and "), monkey, Raw(""), Raw(""), Raw("")]));
            Assert.Equal("chest: зк груди and зк обезьяне (517)", Line(pulses, Raw("chest"), things));
            foreach (string word in new[] { "he", "He", "chest", "slashes" })
            {
                Assert.Null(Loc.Find(word));
                Assert.Equal(word, Loc.T(word));
                Assert.Equal("<b>" + word + "</b>", Loc.Html("<b>" + word + "</b>"));
            }
        });
    }

    [Fact]
    public void EveryKeyOfTheClientHasAnEnglishText()
    {
        TextKey[] keys = TextKey.All(Anomaly.Client.Texts.TextKeyClasses.All).Values.ToArray();
        Assert.True(keys.Length > 5000, "the client's key classes were not found");
        Assert.All(keys, key => Assert.StartsWith("client/", key.Id));
        Assert.Empty(keys.Where(key => key.Template == key.Id).Select(key => key.Id));
    }

    /// <summary>In English a text with values is what <c>+</c> made of them; a language gives its own message.</summary>
    [Fact]
    public void ATextWithValues_IsTheJoinedEnglishOrTheLanguagesMessage()
    {
        TextKey settings = Anomaly.Client.Texts.client_Shared_Play_SettingsGroups.settings; // "· [] settings"
        TextKey stripping = Anomaly.Client.Texts.client_Shared_Play_StripView.stripping;     // "Stripping: []"
        TextKey crowbar = Anomaly.Core.Tg.Texts.types_obj_item.obj_item_crowbar;
        const string text = "[a] \\the \\";
        void English()
        {
            Assert.Equal("· " + 21 + " settings", Loc.T(settings, 21));
            Assert.Equal("· " + 0.1f + " settings", Loc.T(settings, 0.1f));
            Assert.Equal("· " + 1234567.25 + " settings", Loc.T(settings, 1234567.25));
            Assert.Equal("· " + null + " settings", Loc.T(settings, null));
            Assert.Equal("· " + null + " settings", Loc.T(settings, (string)null));
            Assert.Equal("· " + text + " settings", Loc.T(settings, text));
        }
        English();

        string folder = Path.Combine(Path.GetTempPath(), "anomaly-client-loc-" + Guid.NewGuid().ToString("N"));
        void Entry(TextKey key, string fluent) => Write(folder, key, fluent);
        Entry(YourName, "имя зк");
        Entry(stripping, "зк { CASE($a1, \"acc\") }");
        Entry(crowbar, "зк лом\n    .acc = зк лома");
        try
        {
            var lang = new LocaleData { Code = "zz" };
            Loc.Set(lang, new FluentMessages(folder, "ru", Loc.EntryOf, Loc.WordOf));
            English(); // the language has no message for this key
            Assert.Equal("· имя зк settings", Loc.T(settings, YourName.Shown)); // its value is still shown in the language
            Assert.Equal("зк имя зк", Loc.T(stripping, YourName.Shown));
            Assert.Equal("зк зк лома", Loc.T(stripping, crowbar.Shown));
            Assert.Equal("зк Ann", Loc.T(stripping, "Ann"));

            Entry(settings, "{ $a1 ->\n    [one] { $a1 } зк\n    [few] { $a1 } зка\n   *[other] { $a1 } зков\n }");
            Loc.Set(lang, new FluentMessages(folder, "ru", Loc.EntryOf, Loc.WordOf));
            Assert.Equal("21 зк", Loc.T(settings, 21));
            Assert.Equal("3 зка", Loc.T(settings, 3f));
            Assert.Equal("11 зков", Loc.T(settings, "11"));   // a number a window wrote out is still a number
            Assert.Equal("0.1 зков", Loc.T(settings, 0.1f).Replace(',', '.'));
            Assert.Empty(Loc.Messages.Problems);
        }
        finally
        {
            Loc.Set(null);
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void SayKeys_TakesTheLatinKeyOfTheLanguagesLayout()
    {
        var lang = new LocaleData { Code = "zz" };
        lang.ReadLanguage("layout = \"йцукенгшщзхъфывапролджэячсмитьбю\"\nlayout_latin = \"qwertyuiop[]asdfghjkl;'zxcvbnm,.\"\n");
        try
        {
            Loc.Set(lang);
            Assert.Equal(":e привет", Loc.SayKeys(":у привет"));
            Assert.Equal(".h тест", Loc.SayKeys(".Р тест"));
            Assert.Equal(":e hello", Loc.SayKeys(":e hello"));
            Assert.Equal("привет: у", Loc.SayKeys("привет: у"));
            Assert.Equal(":)", Loc.SayKeys(":)"));
            // a whisper: the first letter after "#" is the player's own, a key may follow the "#"
            Assert.Equal("#это по секрету", Loc.SayKeys("#это по секрету"));
            Assert.Equal("#:e тихо", Loc.SayKeys("#:у тихо"));
        }
        finally { Loc.Set(null); }
        Assert.Equal(":у привет", Loc.SayKeys(":у привет"));
    }
}
