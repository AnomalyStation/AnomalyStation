using Anomaly.Client.Shared;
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
        lang.ReadLanguage("name = \"Test\"\nplural = \"nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);\"\n");
        lang.Add("Zq size", "Размер зк");
        lang.Add("Zq body", "Тело зк");
        lang.Add("zq folder", "папка зк");
        lang.Add("[] zq of []", "[2]: [1] [1#штука|штуки|штук]");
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
            Assert.Equal("12: 3 штуки", Loc.F("[] zq of []", 3, 12));
            Assert.Equal("7 untranslated 2", Loc.F("[] untranslated []", 7, 2));
        }
        finally { Loc.Set(null); }
        Assert.Equal("Zq size", Loc.T("Zq size"));
        Assert.Equal("3 zq of 12", Loc.F("[] zq of []", 3, 12));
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
