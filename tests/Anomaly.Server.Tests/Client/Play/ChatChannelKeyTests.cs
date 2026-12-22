using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>The chat window's first-character channel keys (; # *), its channel list, and the rules of its chrome.</summary>
public class ChatChannelKeyTests
{
    private readonly List<SayOut> _sent = new();

    private ChatInputModel Input() => new(_sent.Add);

    private SayOut Entry() => _sent.Last(s => s.Type == SayTypes.Entry);

    private ChatInputModel SentToSecurity()
    {
        var input = Input();
        input.SetRadioPrefixes(new[] { ":s ", ":e " });
        input.SetRadioPrefix(":s ");
        input.Input("first", 0);
        Assert.True(input.Enter());
        Assert.Equal(":s first", Entry().Entry);
        return input;
    }

    private static string ChannelOfTab(string id) => ChatInputModel.ChannelOf(ChatLog.DefaultPages().Single(p => p.Id == id));

    [Fact]
    public void ATabStandsForTheOneChannelItShows()
    {
        Assert.Equal(SayChannels.Say, ChannelOfTab("local"));
        Assert.Equal(SayChannels.Radio, ChannelOfTab("radio"));
        Assert.Equal(SayChannels.Ooc, ChannelOfTab("ooc"));
        foreach (string id in new[] { "main", "combat", "messages", "dead" })
            Assert.Null(ChannelOfTab(id));
        var log = new ChatLog();
        ChatPage own = log.AddPage();
        Assert.Null(ChatInputModel.ChannelOf(own));
        log.ToggleAcceptedType(ChatLog.TypeOoc);
        Assert.Equal(SayChannels.Ooc, ChatInputModel.ChannelOf(own));
        log.ToggleAcceptedType(ChatLog.TypeCombat);
        Assert.Null(ChatInputModel.ChannelOf(own)); // a mixed tab: never OOC by accident
    }

    [Fact]
    public void AnOpenedTabTakesTheInputAndTheSayKeyToItsChannel()
    {
        var input = SentToSecurity();
        input.OpenTab(SayChannels.Ooc);
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.SelectForSpeech(SayChannels.Radio); // a key with a channel of its own keeps it
        Assert.Equal(SayChannels.Radio, input.Channel);
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.Input("hello", 1);
        Assert.True(input.Enter());
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Ooc, "hello"), Entry());

        input.OpenTab(null); // back to Say, and the say key to the last picked channel
        Assert.Equal(SayChannels.Say, input.Channel);
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Sec", input.Destination);
    }

    [Fact]
    public void ALineBeingTypedKeepsAChannelThatFitsTheOpenedTab()
    {
        var input = Input();
        input.SetRadioPrefixes(new[] { ":s " });
        input.SetChannel(ChatInputModel.Whisper);
        input.Input("psst", 0);
        input.OpenTab(SayChannels.Say);
        Assert.Equal(ChatInputModel.Whisper, input.Channel);
        input.OpenTab(null);
        Assert.Equal(ChatInputModel.Whisper, input.Channel);
        input.OpenTab(SayChannels.Ooc);
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.OpenTab(null); // the OOC tab chose OOC: it does not outlive the tab
        Assert.Equal(SayChannels.Say, input.Channel);
        Assert.Equal("psst", input.Value);
        input.SetRadioPrefix(":s ");
        input.OpenTab(SayChannels.Radio);
        Assert.Equal("Sec", input.Destination);
    }

    [Fact]
    public void InTheLobbyATabNeverLeavesOoc()
    {
        var input = Input();
        input.Lobby = true;
        input.OpenTab(SayChannels.Say);
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.OpenTab(null);
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.Lobby = false; // the round: the tab's channel, not the lobby's OOC
        Assert.Equal(SayChannels.Say, input.Channel);
        input.Lobby = true;
        input.Input("still typing", 0);
        input.Lobby = false;
        Assert.Equal(SayChannels.Ooc, input.Channel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SayRecallsTheLastSubmittedDepartmentFromThePickerOrCycle(bool cycle)
    {
        var input = Input();
        input.SetRadioPrefixes(new[] { ":e ", ":s " });
        if (cycle)
        {
            input.SetRadioPrefix(":e ");
            input.IncrementChannel();
        }
        else
            input.SetRadioPrefix(":s ");
        input.Input("first", 0);
        Assert.True(input.Enter());
        Assert.Null(input.Prefix);
        Assert.Equal(":s first", Entry().Entry);
        input.Departments.SetIncluded(":s ", false); // affects only the cycle
        input.SetRadioPrefixes(new[] { ":s ", ":e " });
        Assert.Null(input.SayBoxChannel(SayChannels.Say)); // a closed log borrows its guarded input
        var bindings = KeyBindings.Defaults();
        bindings.Set(PlayAction.Say, "F23");
        string channel = ChatInputModel.ChannelOfKey(bindings.ActionOfPress("F23", false));
        Assert.Equal(SayChannels.Say, channel);
        input.SelectForSpeech(channel);
        Assert.Equal("Sec", input.ButtonContent);
        Assert.Equal(":s ", Assert.Single(input.Choices(), c => c.Selected).Prefix);
        input.Input("second", 1);
        input.Arrow(true);
        Assert.Equal("first", input.Value);
        Assert.Equal("Sec", input.Destination);
        input.Arrow(false);
        Assert.Equal("second", input.Value);
        Assert.True(input.Enter());
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Say, ":s second"), Entry());
        input.SelectForSpeech(channel);
        Assert.Equal("Sec", input.Destination);
    }

    [Theory]
    [InlineData(SayChannels.Radio)]
    [InlineData(SayChannels.Ooc)]
    [InlineData(SayChannels.Me)]
    [InlineData(SayChannels.Pray)]
    [InlineData(ChatInputModel.Whisper)]
    public void DedicatedSpeechKeysLeaveTheSavedPickAlone(string channel)
    {
        var input = SentToSecurity();
        Assert.Equal(channel, input.SayBoxChannel(channel));
        input.SelectForSpeech(channel);
        Assert.Equal(channel, input.Channel);
        Assert.Null(input.Prefix);
        input.Input("separate", 1);
        Assert.True(input.Enter());
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Sec", input.Destination);
    }

    [Theory]
    [InlineData(";common", SayChannels.Radio, "common")]
    [InlineData("#quiet", SayChannels.Say, "#quiet")]
    [InlineData("*wave", SayChannels.Say, "*wave")]
    [InlineData(":e tools", SayChannels.Say, ":e tools")]
    [InlineData(":s report", SayChannels.Say, ":s report")]
    public void TypedShortcutsOverrideTheRecalledDepartmentForOneLine(string typed, string channel, string entry)
    {
        var input = SentToSecurity();
        input.SelectForSpeech(SayChannels.Say);
        input.Input(typed, 1);
        Assert.True(input.Enter());
        Assert.Equal(new SayOut(SayTypes.Entry, channel, entry), Entry());
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Sec", input.Destination);
    }

    [Fact]
    public void RecalledSayKeepsSs14SlashCommandsOutOfBothRadioInputs()
    {
        var commands = new List<string>();
        void Send(SayOut line)
        {
            if (!ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line, commands.Add))
                _sent.Add(line);
        }

        var input = new ChatInputModel(Send);
        input.SetRadioPrefixes(new[] { ":s " });
        input.SetRadioPrefix(":s ");
        input.Input("first", 0);
        Assert.True(input.Enter());
        input.SelectForSpeech(SayChannels.Say, ControlPreset.Ss14);
        input.Input("/help", 1);
        Assert.True(input.Enter());
        input.SelectForSpeech(SayChannels.Say, ControlPreset.Ss14);
        Assert.Equal("Sec", input.Destination);

        var small = new SayModel(Send);
        small.Open(SayChannels.Radio, recalled: true, preset: ControlPreset.Ss14);
        small.Input("/help", 2);
        small.Enter();
        Assert.Equal(new[] { "help", "help" }, commands);
        Assert.DoesNotContain(_sent, line => line.Entry?.Contains("/help") == true);

        input.SelectForSpeech(SayChannels.Say, ControlPreset.Default);
        input.Input("/help", 3);
        Assert.True(input.Enter());
        Assert.Equal(":s /help", Entry().Entry);
        small.Open(SayChannels.Radio, recalled: false, preset: ControlPreset.Ss14);
        small.Input("/help", 4);
        small.Enter();
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Radio, "/help"), Entry());
    }

    [Fact]
    public void ASubmissionIsRequiredAndAnUnsentDraftKeepsItsOwnDestination()
    {
        var input = SentToSecurity();
        input.SetRadioPrefix(":e ");
        Assert.False(input.Enter());
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Sec", input.Destination);
        input.Focus();
        input.SetRadioPrefix(":e ");
        input.Input("pending", 1);
        input.Blur();
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal(("Engi", "pending"), (input.Destination, input.Value));
        input.Focus();
        input.OnServer(new SayModalMessage(SayModalCommand.Force, 0, false));
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Sec", input.Destination);
        input.SetChannel(SayChannels.Say);
        input.Input("/help", 2);
        Assert.True(input.Enter());
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Sec", input.Destination);
        input.SetChannel(SayChannels.Say);
        input.Input("local", 3);
        Assert.True(input.Enter());
        Assert.Equal(SayChannels.Say, input.SayBoxChannel(SayChannels.Say));
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Say", input.Destination);
    }

    [Fact]
    public void AccessLostBetweenSayAndTheFirstKeyDoesNotSwitchToCommon()
    {
        var input = SentToSecurity();
        input.SelectForSpeech(SayChannels.Say);
        input.Focus();
        input.SetRadioPrefixes(Array.Empty<string>());
        input.Input("first keystroke", 1);
        Assert.Equal("Offline", input.Destination);
        Assert.False(input.Enter());
        Assert.Single(_sent, s => s.Type == SayTypes.Entry);
        input.Input("", 2);
        Assert.Equal(SayChannels.Say, input.SayBoxChannel(SayChannels.Say));
    }

    [Fact]
    public void LosingRecalledAccessLocksTheDraftEvenAfterTheHeadsetReturns()
    {
        var input = SentToSecurity();
        _sent.Clear();
        input.SelectForSpeech(SayChannels.Say);
        input.Input("draft", 1);
        input.SetRadioPrefixes(new[] { ":e " });
        input.SetRadioPrefixes(new[] { ":s ", ":e " });
        Assert.Null(input.SayBoxChannel(SayChannels.Say));
        input.Focus();
        foreach (string channel in new[] { SayChannels.Say, SayChannels.Radio, SayChannels.Ooc })
        {
            input.SelectForSpeech(channel);
            Assert.Equal(("Offline", "draft"), (input.Destination, input.Value));
            Assert.False(input.Enter());
            input.OnServer(new SayModalMessage(SayModalCommand.Force, 0, false));
        }
        Assert.DoesNotContain(_sent, m => m.Type is SayTypes.Entry or SayTypes.Force);
        input.SetRadioPrefix(":e ");
        Assert.True(input.Enter());
        Assert.Equal(":e draft", Entry().Entry);
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal("Engi", input.Destination);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LostAccessOrLobbyClearsMemoryEvenWithoutAnActiveDraft(bool lobby)
    {
        var input = SentToSecurity();
        if (lobby)
        {
            input.Lobby = true;
            input.SetChannel(SayChannels.Pray);
            input.Input("lobby", 1);
            Assert.True(input.Enter());
            input.Lobby = false;
        }
        else
            input.SetRadioPrefixes(Array.Empty<string>());
        input.SetRadioPrefixes(new[] { ":s " });
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal(SayChannels.Say, input.Destination);
        Assert.Equal(SayChannels.Say, Input().SayBoxChannel(SayChannels.Say));
    }

    [Fact]
    public void SmallBoxCyclingAndTheFullPickerShareOnlySubmittedMainChannels()
    {
        var input = Input();
        var small = new SayModel(_sent.Add);
        small.PickedChannelSent += input.RememberMainChannel;
        small.Open(SayChannels.Say);
        small.IncrementChannel(0);
        small.Input("radio", 1);
        small.Enter();
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal(SayChannels.Radio, input.Channel);
        small.Open(input.SayBoxChannel(SayChannels.Say));
        Assert.Equal(SayChannels.Radio, small.ButtonContent);
        small.IncrementChannel(2);
        small.Close();
        Assert.Equal(SayChannels.Radio, input.SayBoxChannel(SayChannels.Say));
        input.SetChannel(SayChannels.Ooc);
        input.Input("public", 3);
        Assert.True(input.Enter());
        Assert.Equal(SayChannels.Ooc, input.SayBoxChannel(SayChannels.Say));
        input.SetChannel(ChatInputModel.Shout);
        input.Input("loud", 4);
        Assert.True(input.Enter());
        Assert.Null(input.SayBoxChannel(SayChannels.Say));
        input.SelectForSpeech(SayChannels.Say);
        Assert.Equal(ChatInputModel.Shout, input.Channel);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("compact_chat=true\n", true)]
    [InlineData("compact_chat=false\n", false)]
    public void CompactChatDefaultsOnAndKeepsTheSavedLayoutAndBindings(string setting, bool compact)
    {
        Assert.True(new PlayOptions().CompactChat);
        var options = PlayOptions.Parse("chat_opacity=35\n" + setting);
        Assert.Equal(compact, options.CompactChat);
        PlayOptions saved = PlayOptions.Parse(options.ToText());
        Assert.Equal(compact, saved.CompactChat);
        Assert.Equal(35, saved.ChatOpacityPercent);
        Assert.Equal(new[] { "Ctrl_T" }, saved.Bindings.KeysOf(PlayAction.CycleChannel));
        Assert.False(saved.TrySet("compact_chat", "broken", out _));
        Assert.Equal(compact, saved.CompactChat);
        Assert.True(saved.TrySet("compact_chat", compact ? "false" : "true", out _));
        Assert.Equal(!compact, PlayOptions.Parse(saved.ToText()).CompactChat);
    }

    [Fact]
    public void ASemicolonFirstPicksTheRadioAndTheKeyLeavesTheText()
    {
        ChatInputModel input = Input();
        input.Input(";hello", 0);
        Assert.Equal(SayChannels.Radio, input.Channel);
        Assert.Equal(SayChannels.Radio, input.ButtonContent);
        Assert.Equal(SayChannels.Radio, input.Theme);
        Assert.Equal("hello", input.Value);
        input.Lobby = false; // the scene refreshes this between typing and sending
        input.Focus();
        Assert.True(input.Enter());
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Radio, "hello"), Entry()); // the radio channel sends ";" + text itself, as before
        Assert.Equal(SayChannels.Say, input.Channel); // the pick was for that line
    }

    [Fact]
    public void AHashFirstPicksTheWhisperAndSendsTgsWhisperKey()
    {
        ChatInputModel input = Input();
        input.Input("#the code", 0);
        Assert.Equal(ChatInputModel.Whisper, input.Channel);
        Assert.Equal(ChatInputModel.Whisper, input.ButtonContent);
        Assert.Equal(SayChannels.Say, input.Theme); // whispers are said: Say's colour
        input.Enter();
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Say, "#the code"), Entry());
    }

    [Fact]
    public void AnAsteriskFirstShowsEmoteAndTheLineKeepsTgsKey()
    {
        ChatInputModel input = Input();
        input.Input("*scream", 0);
        Assert.Equal(SayChannels.Say, input.Channel);
        Assert.Equal("Emote", input.ButtonContent);
        Assert.Equal(SayChannels.Me, input.Theme);
        Assert.Equal("scream", input.Value);
        input.Enter();
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Say, "*scream"), Entry());
        Assert.Null(input.Prefix);
        Assert.Equal("Say", input.ButtonContent);
    }

    [Fact]
    public void AnUnknownEmoteGoesOutAsTypedAndTheServerMakesItACustomEmote()
    {
        ChatInputModel input = Input();
        input.Input("*blorp at the door", 0);
        input.Enter();
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Say, "*blorp at the door"), Entry()); // the entry is the same for any word; the server tells known from unknown (DV1089)
    }

    [Theory]
    [InlineData(ChatInputModel.Whisper)]
    [InlineData(ChatInputModel.Shout)]
    [InlineData(SayChannels.Radio)]
    public void AnEmoteKeyLeavesAWhisperShoutOrRadioForTheSayChannelAndComesBack(string channel)
    {
        ChatInputModel input = Input();
        input.SetChannel(channel);
        input.Input("*wave", 0);
        Assert.Equal(SayChannels.Say, input.Channel);
        input.Enter();
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Say, "*wave"), Entry()); // no "#" in front, no "!!" behind
        Assert.Equal(channel, input.Channel);
    }

    [Theory]
    [InlineData(SayChannels.Me)]
    [InlineData(SayChannels.Ooc)]
    [InlineData(SayChannels.Pray)]
    public void AChannelChosenForQuietTalkReadsTheKeysAsText(string channel)
    {
        ChatInputModel input = Input();
        input.SetChannel(channel);
        foreach (string text in new[] { ";hi", "#hi", "*hi" })
        {
            input.Input(text, 0);
            Assert.Equal(channel, input.Channel);
            Assert.Equal(text, input.Value);
            Assert.Null(input.Prefix);
        }
    }

    [Fact]
    public void ADeletedKeyBringsBackTheChannelBeforeIt()
    {
        ChatInputModel input = Input();
        input.SetChannel(ChatInputModel.Shout);
        input.Input(";", 0);
        Assert.Equal(SayChannels.Radio, input.Channel);
        input.Input("a", 0);
        input.Input("", 0);
        input.BackspaceDelete(); // the text is empty: the key goes
        Assert.Equal(ChatInputModel.Shout, input.Channel);
        input.Input("*", 0);
        Assert.Equal("Emote", input.ButtonContent);
        input.BackspaceDelete();
        Assert.Null(input.Prefix);
        Assert.Equal(ChatInputModel.Shout, input.Channel);
    }

    [Fact]
    public void AKeyAfterTheFirstCharacterIsText()
    {
        ChatInputModel input = Input();
        input.Input("hi", 0);
        input.Input("hi;", 0);
        Assert.Equal(SayChannels.Say, input.Channel);
        Assert.Equal("hi;", input.Value);
    }

    [Fact]
    public void APickByClickOrTabMakesTheKeyChannelTheOwnersNotTheLinesAlone()
    {
        ChatInputModel input = Input();
        input.Input(";", 0);
        input.IncrementChannel(); // Radio -> Me: the player chose
        input.Input("", 0);
        input.BackspaceDelete();
        Assert.Equal(SayChannels.Me, input.Channel);
        input.Input("#", 0);
        input.SetChannel(ChatInputModel.Shout);
        input.Input("go", 0);
        input.Enter();
        Assert.Equal(ChatInputModel.Shout, input.Channel);
    }

    [Fact]
    public void ARadioPrefixStillMovesToTheButtonAndAnEmoteKeyKeepsItsPlace()
    {
        ChatInputModel input = Input();
        input.Input(":e fire", 0);
        Assert.Equal("Engi", input.ButtonContent);
        Assert.Equal("fire", input.Value);
        input.Input(";", 0);
        Assert.Equal("Engi", input.ButtonContent); // a prefix is already chosen: the key is text
        input.Enter();
        input.Input("*", 0);
        input.Input(":e hi", 0);
        Assert.Equal("Emote", input.ButtonContent);
        Assert.Equal(":e hi", input.Value);
    }

    [Fact]
    public void ARadioKeyOnTheRadioChannelAndAWhisperKeyOnTheWhisperAreDroppedOnce()
    {
        ChatInputModel input = Input();
        input.SetChannel(SayChannels.Radio);
        input.Input(";hello", 0);
        Assert.Equal(SayChannels.Radio, input.Channel);
        Assert.Equal("hello", input.Value);
        input.Enter();
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Radio, "hello"), Entry());
        Assert.Equal(SayChannels.Radio, input.Channel); // chosen, not picked by the key
    }

    [Fact]
    public void AKeyReopensTheServersWindowOnTheNewChannel()
    {
        ChatInputModel input = Input();
        input.Focus();
        input.Input("h", 0);
        _sent.Clear();
        input.Input(";h", 1);
        Assert.Equal(new[] { new SayOut(SayTypes.Close), new SayOut(SayTypes.Open, SayChannels.Radio) }, _sent.Where(s => s.Type is SayTypes.Close or SayTypes.Open));
    }

    [Fact]
    public void TheServersForceSayKeepsTheKeyAndReturnsToTheChannel()
    {
        ChatInputModel input = Input();
        input.SetChannel(ChatInputModel.Shout);
        input.Focus();
        input.Input("*scream", 0);
        input.OnServer(new SayModalMessage(SayModalCommand.Force, 0, false));
        Assert.Equal(new SayOut(SayTypes.Force, SayChannels.Say, "*scream"), _sent[^1]);
        Assert.Equal(ChatInputModel.Shout, input.Channel);
    }

    [Fact]
    public void TheLobbyOffersOnlyOocAndPrayAndTheKeysDoNothingThere()
    {
        ChatInputModel input = Input();
        input.Lobby = true;
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.Input(";hi", 0);
        Assert.Equal(";hi", input.Value);
        input.SetRadioPrefixes(new[] { ":e " });
        Assert.All(input.Choices(), c => Assert.Equal(c.Channel is SayChannels.Ooc or SayChannels.Pray, c.Enabled));
    }

    [Fact]
    public void TheChannelListFollowsTabsOrderWithTheHeadsetsDepartmentsUnderRadio()
    {
        ChatInputModel input = Input();
        input.SetChannel(SayChannels.Radio);
        input.SetRadioPrefixes(new[] { ":e ", ":s ", ":zz " });
        IReadOnlyList<ChannelChoice> choices = input.Choices();
        Assert.Equal(new[] { "Say", "Whisper", "Shout", "Radio", "Engi", "Sec", "Me", "OOC", "Pray", "Command" }, choices.Select(c => c.Label)); // an unknown prefix is not listed
        Assert.Equal(new[] { "", "#", "", ";", ":e", ":s", "", "", "", "" }, choices.Select(c => c.Key));
        Assert.Equal("Radio", Assert.Single(choices, c => c.Selected).Label);
        Assert.Equal((SayChannels.Say, ":s "), (choices[5].Channel, choices[5].Prefix));
        Assert.Equal("Engi", choices[4].Theme);
        Assert.Equal(SayChannels.Say, choices[1].Theme);
        input.SetRadioPrefix(":s ");
        Assert.Equal("Sec", Assert.Single(input.Choices(), c => c.Selected).Label);
    }

    [Fact]
    public void TheCycleKeyGoesThroughTheListInOrderWithTheDepartmentsAndWraps()
    {
        ChatInputModel input = Input();
        string[] radio = { ":e ", ":s " };
        input.SetRadioPrefixes(radio);
        var seen = new List<string>();
        for (int i = 0; i < 11; i++)
        {
            seen.Add(input.ButtonContent);
            input.IncrementChannel();
        }
        Assert.Equal(new[] { "Say", "Whisper", "Shout", "Radio", "Engi", "Sec", "Me", "OOC", "Pray", "Command", "Say" }, seen);
        Assert.Null(input.Prefix);
        Assert.Equal(ChatInputModel.Whisper, input.Channel); // the tenth press, past the wrap
    }

    [Fact]
    public void TheCycleKeyWithoutADepartmentListStepsThroughTheChannelsAlone()
    {
        ChatInputModel input = Input();
        input.SetChannel(SayChannels.Radio);
        input.IncrementChannel();
        Assert.Equal(SayChannels.Me, input.Channel);
    }

    [Fact]
    public void TheCycleKeyLeavesADepartmentForTheNextEntryAndAnEmoteKeyForTheNextChannel()
    {
        ChatInputModel input = Input();
        input.SetRadioPrefixes(new[] { ":e ", ":s " });
        input.SetRadioPrefix(":e ");
        input.IncrementChannel();
        Assert.Equal("Sec", input.ButtonContent);
        input.IncrementChannel();
        Assert.Equal(SayChannels.Me, input.Channel);
        Assert.Null(input.Prefix);
        input.SetChannel(ChatInputModel.Shout);
        input.Input("*", 0); // the emote key lives on Say: the cycle goes on from there
        input.IncrementChannel();
        Assert.Equal(ChatInputModel.Whisper, input.Channel);
        Assert.Null(input.Prefix);
    }

    [Fact]
    public void UncheckingEveryDepartmentKeepsTheMainCycleAndTheFullMenu()
    {
        ChatInputModel input = Input();
        input.SetRadioPrefixes(new[] { ":s ", ":e " });
        foreach (string prefix in input.RadioPrefixes)
        {
            Assert.True(input.Departments.Includes(prefix));
            input.Departments.SetIncluded(prefix, false);
        }
        foreach (string expected in new[] { "Whisper", "Shout", "Radio", "Me", "OOC", "Pray", "Command", "Say" })
        {
            input.IncrementChannel();
            Assert.Equal(expected, input.ButtonContent);
        }
        Assert.Equal(input.RadioPrefixes, input.Choices().Where(c => c.Enabled && c.Prefix != null).Select(c => c.Prefix));
        input.SetRadioPrefix(":e ");
        input.Input("check power", 0);
        Assert.True(input.Enter());
        Assert.Equal(":e check power", Entry().Entry);
        input.Departments.SetIncluded(":e ", true);
        input.SetChannel(SayChannels.Radio);
        input.IncrementChannel();
        Assert.Equal("Engi", input.ButtonContent);
        input.Input("hello", 1);
        Assert.True(input.Enter());
        Assert.Equal(":e hello", Entry().Entry);
    }

    [Fact]
    public void SwappingHeadsetsKeepsTheDraftAndDoesNotSendItOnAnotherChannel()
    {
        ChatInputModel input = Input();
        input.SetRadioPrefixes(new[] { ":e ", ":s " });
        input.SetRadioPrefix(":e ");
        input.Input("draft", 0);
        input.SetRadioPrefixes(Array.Empty<string>());
        input.SetRadioPrefixes(new[] { ":m ", ":s " });
        Assert.True(input.DepartmentUnavailable);
        Assert.False(input.Enter());
        Assert.DoesNotContain(_sent, s => s.Type == SayTypes.Entry);
        Assert.Equal("draft", input.Value);
        Assert.DoesNotContain(input.Choices(), c => c.Prefix == ":e ");
        input.IncrementChannel();
        Assert.Equal(":m ", input.Prefix);
        input.SetRadioPrefix(":e "); // a late pick from the first headset
        Assert.Equal(":m ", input.Prefix);
        Assert.True(input.Enter());
        Assert.Equal(":m draft", Entry().Entry);
        input.SetRadioPrefix(":s ");
        input.SetRadioPrefixes(Array.Empty<string>());
        Assert.Null(input.Prefix);
        Assert.Equal(SayChannels.Radio, input.Channel);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DepartmentDraftNeedsAnAllowedPickAcrossLobbyAndHeadsetChanges(bool lobbyFirst)
    {
        ChatInputModel input = Input();
        input.Focus();
        input.SetRadioPrefixes(new[] { ":e " });
        input.SetRadioPrefix(":e ");
        input.Input("draft", 0);
        if (lobbyFirst)
            input.Lobby = true;
        else
            input.SetRadioPrefixes(Array.Empty<string>());
        Assert.False(input.Enter());
        input.OnServer(new SayModalMessage(SayModalCommand.Force, 0, false));

        input.Blur();
        input.Lobby = true;
        input.SetRadioPrefixes(new[] { ":s " });
        input.Focus();
        input.SetChannel(SayChannels.Say); // neither pick is allowed in the lobby
        input.SetRadioPrefix(":s ");
        Assert.True(input.DepartmentUnavailable);
        Assert.Equal("draft", input.Value);
        Assert.False(input.Enter());
        Assert.DoesNotContain(input.Choices(), c => c.Selected);
        Assert.Equal(new[] { SayChannels.Ooc, SayChannels.Pray }, input.Choices().Where(c => c.Enabled).Select(c => c.Channel));

        input.Lobby = false;
        input.SetRadioPrefixes(new[] { ":e ", ":s " }); // the original department returns
        input.Input("edited draft", 1);
        Assert.False(input.Enter());
        Assert.DoesNotContain(_sent, s => s.Type is SayTypes.Entry or SayTypes.Force);
        Assert.Contains(input.Choices(), c => c.Prefix == ":e " && c.Enabled && !c.Selected);
        input.SetRadioPrefix(":e ");
        Assert.True(input.Enter());
        Assert.Equal(":e edited draft", Entry().Entry);
    }

    [Fact]
    public void LobbyDefaultsToOocForAnEmptyInputButRequiresAPickForADepartmentDraft()
    {
        ChatInputModel input = Input();
        input.SetRadioPrefixes(new[] { ":e " });
        input.SetRadioPrefix(":e ");
        input.Lobby = true;
        Assert.False(input.DepartmentUnavailable);
        Assert.Equal(SayChannels.Ooc, Assert.Single(input.Choices(), c => c.Selected).Channel);

        input.Lobby = false;
        input.SetRadioPrefix(":e ");
        input.Input("draft", 0);
        input.Lobby = true;
        Assert.False(input.Enter());
        input.SetChannel(SayChannels.Ooc);
        Assert.True(input.Enter());
        Assert.Equal(new SayOut(SayTypes.Entry, SayChannels.Ooc, "draft"), Entry());

        input.Lobby = false;
        input.SetRadioPrefix(":e ");
        input.Input("discard this", 1);
        input.Lobby = true;
        input.Arrow(up: true);
        input.Input("", 2);
        input.Arrow(up: false);
        Assert.Empty(input.Value);
        Assert.False(input.DepartmentUnavailable);
        Assert.Equal(SayChannels.Ooc, input.Channel);
    }

    [Fact]
    public void DepartmentChoicesFollowEachPlayerAcrossHeadsetsAndSurviveSaving()
    {
        var options = new PlayOptions();
        ChatDepartments alice = options.ChatDepartmentsFor("Alice");
        Assert.DoesNotContain("chat_skip_departments.", options.ToText());
        alice.SetIncluded(":s ", false);
        alice.SetIncluded(":e ", false);
        options.ChatDepartmentsFor("Bob").SetIncluded(":m ", false);
        string saved = options.ToText();
        Assert.DoesNotContain("Alice", saved);
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(saved, errors);
        Assert.Empty(errors);
        Assert.Equal(saved, read.ToText());
        var input = new ChatInputModel(_sent.Add, read.ChatDepartmentsFor("ALICE"));
        input.SetRadioPrefixes(new[] { ":s ", ":m " });
        input.SetChannel(SayChannels.Radio);
        input.IncrementChannel();
        Assert.Equal(":m ", input.Prefix);
        input.SetRadioPrefixes(new[] { ":e ", ":s " });
        input.IncrementChannel();
        Assert.Equal(SayChannels.Me, input.Channel);
        Assert.True(read.ChatDepartmentsFor("Bob").Includes(":e "));
        Assert.False(read.ChatDepartmentsFor("Bob").Includes(":m "));
        Assert.True(read.ChatDepartmentsFor("Carol").Includes(":s "));
        string key = saved.Split('\n').First(l => l.StartsWith("chat_skip_departments.")).Split('=')[0];
        Assert.False(read.TrySet(key, "e!", out _));
        Assert.False(read.TrySet("chat_skip_departments.bad", "e", out _));
        Assert.Equal(saved, read.ToText());
    }

    [Fact]
    public void TheCycleKeySkipsTheChannelsTheLobbyDoesNotAllowAndReopensTheServersWindow()
    {
        ChatInputModel input = Input();
        input.Lobby = true;
        input.IncrementChannel();
        Assert.Equal(SayChannels.Pray, input.Channel);
        input.IncrementChannel();
        Assert.Equal(SayChannels.Ooc, input.Channel);
        input.Lobby = false;
        input.SetChannel(SayChannels.Say);
        input.Focus();
        input.Input("h", 0);
        _sent.Clear();
        input.IncrementChannel();
        Assert.Equal(new[] { new SayOut(SayTypes.Close), new SayOut(SayTypes.Open, SayChannels.Say) }, _sent.Where(s => s.Type is SayTypes.Close or SayTypes.Open)); // Say to Whisper: the window is a say window both ways
        Assert.Equal(ChatInputModel.Whisper, input.Channel);
        input.IncrementChannel(); // Shout
        _sent.Clear();
        input.IncrementChannel(); // Radio
        Assert.Equal(new[] { new SayOut(SayTypes.Close), new SayOut(SayTypes.Open, SayChannels.Radio) }, _sent.Where(s => s.Type is SayTypes.Close or SayTypes.Open));
    }

    [Fact]
    public void HeaderAndActionRowFollowLobbyChangesTogetherAndCloseStaysAvailable()
    {
        ChatInputModel input = Input();
        foreach (bool lobby in new[] { true, false, true })
        {
            input.Lobby = lobby;
            Assert.Equal(!lobby, input.Allowed(ChatChrome.Emotes));
            Assert.Equal(!lobby, input.Allowed(ChatChrome.Message));
            Assert.Equal(!lobby, ChatChrome.HeaderEnabled(ChatChrome.HeaderOption.Emotes, input));
            Assert.Equal(!lobby, ChatChrome.HeaderEnabled(ChatChrome.HeaderOption.Message, input));
        }
    }

    [Fact]
    public void TheHeaderHoldsOnlyTheOptionsAndNoClose()
    {
        Assert.Equal(new[] { ChatChrome.HeaderOption.Emotes, ChatChrome.HeaderOption.Message }, Enum.GetValues<ChatChrome.HeaderOption>());
        Assert.True(ChatChrome.HeaderHeight < TguiWindows.TitleBarHeight, "the header is smaller than tgui's title bar");
    }

    [Fact]
    public void AFloatingWindowAlwaysHasSendAndTheLogHasRoomAtTheLeastSize()
    {
        Assert.False(ChatChrome.Compact(ChatPlace.MinWidth));
        Assert.True(ChatChrome.Compact(200f));
        Assert.False(ChatChrome.Compact(ChatChrome.CompactWidth));
        Assert.True(ChatPlace.MinHeight >= ChatChrome.LeastHeight);
        Assert.True(ChatChrome.ChipCompactWidth < ChatChrome.ChipWidth);
    }
}
