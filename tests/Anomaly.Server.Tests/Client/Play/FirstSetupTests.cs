using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>D467: the first-run setup's pages, who sees it, and what marks it done.</summary>
public class FirstSetupTests
{
    [Fact]
    public void ItOpensUntilFinishedAndOnlyFinishCloses()
    {
        var options = PlayOptions.Parse("options_version=14\nreverb=true\n");
        Assert.False(options.FirstSetupDone); // an older file has no line: every player sees it once
        Assert.True(FirstSetup.Opens(options, scripted: false, forced: false));
        Assert.False(FirstSetup.Opens(options, scripted: true, forced: false));
        Assert.True(FirstSetup.Opens(options, scripted: true, forced: true));

        var setup = new FirstSetup();
        setup.Skip();
        Assert.True(setup.Last);
        Assert.False(options.FirstSetupDone); // Skip only goes to the last page
        FirstSetup.Finish(options);
        Assert.Contains("first_setup_done=true", options.ToText());
        PlayOptions again = PlayOptions.Parse(options.ToText());
        Assert.True(again.FirstSetupDone);
        Assert.False(FirstSetup.Opens(again, scripted: false, forced: false));
        Assert.DoesNotContain("first_setup_done", new PlayOptions().ToText());
    }

    [Fact]
    public void NextAndBackWalkThePagesInOrder()
    {
        var setup = new FirstSetup();
        Assert.False(setup.CanGoBack);
        var seen = new List<FirstSetupPage> { setup.Page };
        while (!setup.Last)
        {
            setup.Next();
            seen.Add(setup.Page);
        }
        Assert.Equal(Enum.GetValues<FirstSetupPage>(), seen);
        Assert.Equal(FirstSetup.Count, setup.Number);
        setup.Back();
        Assert.Equal(FirstSetupPage.SpeechToText, setup.Page);
    }

    [Fact]
    public void TheLastPageSaysFirstThatEverythingCanBeChangedLaterAndTheKeysFollowThePreset()
    {
        KeyBindings keys = KeyBindings.Defaults();
        Assert.StartsWith("You can change all of these settings at any time in Settings (F10", FirstSetup.TextOf(FirstSetupPage.Done, keys));
        Assert.Contains("Hold N", FirstSetup.TextOf(FirstSetupPage.SpeechToText, keys));
        Assert.Contains(("Throw", "R"), FirstSetup.KeyRows(keys));
        Assert.Contains(("Throw", "Ctrl+Q"), FirstSetup.KeyRows(KeyBindings.Ss14()));
    }
}
