using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
using Xunit;

namespace Anomaly.Server.Tests.Locale;

/// <summary>
/// The client's lookup of interface text (<see cref="Loc"/>). The language is the process's own, so the keys here
/// are words no other test shows.
/// </summary>
[Collection("client language")]
public class ClientLocTests
{
    [Fact]
    public void Find_TranslatesWholeTextsAndLabelsBuiltFromParts()
    {
        var lang = new LocaleData { Code = "zz" };
        lang.Add("Zq size", "Размер зк");
        lang.Add("Zq body", "Тело зк");
        lang.Add("zq folder", "папка зк");
        try
        {
            Loc.Set(lang);
            Assert.Equal("Размер зк", Loc.T("Zq size"));
            Assert.Equal("Размер зк: 200%", Loc.T("Zq size: 200%"));
            Assert.Equal("Размер зк: Тело зк", Loc.T("Zq size: Zq body"));
            Assert.Equal("Zq other: Тело зк", Loc.T("Zq other: Zq body"));
            Assert.Equal("▸ Тело зк  · 4", Loc.T("▸ Zq body  · 4"));
            Assert.Equal("папка зк #1000862", Loc.T("zq folder #1000862"));
            Assert.Equal("Zq nothing", Loc.T("Zq nothing"));
            Assert.Null(Loc.Find("Zq nothing"));
        }
        finally { Loc.Set(null); }
        Assert.Equal("Zq size", Loc.T("Zq size"));
    }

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
        void Entry(TextKey key, string fluent)
        {
            int slash = key.Id.LastIndexOf('/');
            string file = Path.Combine(folder, key.Id.Substring(0, slash) + ".ftl");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.AppendAllText(file, key.Id.Substring(slash + 1) + " = " + fluent + "\n");
        }
        Entry(crowbar, "зк лом\n    .gen = зк лома");
        Entry(about, "Зк небольшой лом.");
        Entry(module, "зк модуль");
        Entry(appendixMessage, "зк сообщение");
        Entry(appendix, "зк имя");
        try
        {
            Loc.Set(new LocaleData { Code = "zz" }, new FluentMessages(folder, "ru", Loc.EntryOf));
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
        void Entry(TextKey key, string fluent)
        {
            int slash = key.Id.LastIndexOf('/');
            string file = Path.Combine(folder, key.Id.Substring(0, slash) + ".ftl");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.AppendAllText(file, key.Id.Substring(slash + 1) + " = " + fluent + "\n");
        }
        Entry(kicks, "{ $a1 }: { CASE($a2, \"acc\") }");
        Entry(tool, "зк отвёртка\n    .acc = зк отвёртку");
        Entry(nuke, "зк ключ бомбы\n    .acc = зк ключ от бомбы");
        Entry(stop, "зк стой");
        Entry(on, "зк вкл");
        var lang = new LocaleData { Code = "zz" };
        lang.Add("zq label", "зк надпись");
        string Kick(string who, string what, ulong key) => Loc.Html("zq line", new[] { new Anomaly.Protocol.TextRun(0, new Anomaly.Protocol.TextRecord(kicks.Hash, new[]
        {
            new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Name, who),
            new Anomaly.Protocol.TextArg(Anomaly.Protocol.TextArgKind.Name, what, Key: key),
        })) });
        try
        {
            Loc.Set(lang, new FluentMessages(folder, "ru", Loc.EntryOf));
            Assert.Equal("Ann: зк отвёртку", Kick("Ann", "screwdriver", tool.Hash));
            Assert.Equal("Ann: зк ключ от бомбы", Kick("Ann", "screwdriver", nuke.Hash));
            Assert.Matches("^Ann: зк (отвёртку|ключ от бомбы)$", Kick("Ann", "screwdriver", 0));
            Assert.Matches("^Ann: зк (отвёртку|ключ от бомбы)$", Kick("Ann", "screwdriver", wrench.Hash)); // no entry for the key: by the text
            Assert.Equal("Stop!: зк надпись", Kick("Stop!", "zq label", 0)); // a message's text is no name; an interface text is shown plain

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
        }
        finally { Loc.Set(null); }
        Assert.Equal(":у привет", Loc.SayKeys(":у привет"));
    }
}
