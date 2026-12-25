using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Guidebook;
using Anomaly.Server.Tests.Locale;
using Texts = Anomaly.Client.Texts;

namespace Anomaly.Server.Tests.Client.Guidebook;

/// <summary>The game's own guidebook pages in another language than English: what they say, how they are found, and that they stay the same pages when the language changes.</summary>
[Collection("client language")]
public class GuidebookLanguageTests
{
    private static GuidebookLoaded Load() => GuidebookWiki.Load(null, KeyBindings.Defaults(), ControlPreset.Default,
        new List<GuidebookSetting> { new("Gameplay", "", "Field of view", "от 50 до 110") }, null);

    [Fact]
    public void The_games_own_pages_are_in_the_language_and_found_by_their_shown_names()
    {
        ClientLocTests.WithLanguage(folder =>
        {
            ClientLocTests.Write(folder, Anomaly.Core.Tg.Texts.misc_labels.made_by_the_game_from_its_own, "Собрано игрой:{\" \"}");
            ClientLocTests.Write(folder, Texts.client_Hud_OptionsPanel.controls, "Управление");
            ClientLocTests.Write(folder, Texts.client_Hud_OptionsPanel.preset, "Набор");
            ClientLocTests.Write(folder, Texts.client_Hud_OptionsPanel.gameplay, "Игра");
            ClientLocTests.Write(folder, Texts.client_Hud_OptionsPanel.field_of_view, "Поле зрения");
            ClientLocTests.Write(folder, Texts.client_Shared_Play_PlayOptions.move_forward, "Идти вперёд");
            ClientLocTests.Write(folder, Texts.client_Shared_Guidebook_GuidebookGenerated.unbound, "(не назначено)");
            ClientLocTests.Write(folder, Texts.client_Shared_Guidebook_GuidebookGenerated.the_keys_set_in_settings_controls_now, "Клавиши из настроек.");
        }, () =>
        {
            GuidebookLoaded loaded = Load();
            int controls = new GuidebookNavigator(loaded.Data).FindPage(GuidebookGenerated.ControlsTitle);
            GuidebookPage page = loaded.Data.Pages[controls];
            Assert.Contains("[b]Набор:[/b] ", page.Sections[0].Text);
            Assert.Contains("[cell]Идти вперёд[/cell]", page.Sections[0].Text);
            Assert.Contains("(не назначено)", page.Sections[0].Text);
            Assert.Equal("Собрано игрой: Клавиши из настроек.", page.Foot);
            GuidebookSection tab = loaded.Data.Pages[^1].Sections[0];
            Assert.Equal(("Игра", "Gameplay", "[table=2][cell]Поле зрения[/cell][cell]от 50 до 110[/cell][/table]"), (tab.Heading, tab.Anchor, tab.Text));

            // by the name the contents show, by a word inside, and by the English name
            Assert.Equal((controls, null), (loaded.Search.Search("управление")[0].Page, loaded.Search.Search("управление")[0].Via));
            Assert.Equal(controls, loaded.Search.Search("вперёд")[0].Page);
            Assert.Equal((controls, "Controls"), (loaded.Search.Search("controls")[0].Page, loaded.Search.Search("controls")[0].Via));
        });
        // in English again: the same page by the same title
        GuidebookLoaded english = Load();
        int again = new GuidebookNavigator(english.Data).FindPage(GuidebookGenerated.ControlsTitle);
        Assert.Contains("[cell]Move forward[/cell]", english.Data.Pages[again].Sections[0].Text);
        Assert.Equal(again, english.Search.Search("controls")[0].Page);
    }
}
