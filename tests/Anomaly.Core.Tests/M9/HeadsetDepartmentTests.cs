using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.M9;

/// <summary>DV1092 applies to station departments on each headset. The keys still determine access and order.</summary>
public class HeadsetDepartmentTests
{
    [Theory]
    [InlineData(typeof(obj_item_radio_headset_heads_captain))]
    [InlineData(typeof(obj_item_radio_headset_heads_captain_alt))]
    public void CaptainStartsWithSevenDepartmentsAndKeepsRadioTogglesAcrossRecalculation(Type type)
    {
        var r = new AudioRoom(9, 9, seed: 1092);
        var wearer = r.Join(4, 4, "Alice");
        r.In(() =>
        {
            var headset = (obj_item_radio_headset)Dm.@new(type, wearer.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(wearer.equip_to_slot_if_possible(headset, ITEM_SLOT_EARS))));
            string[] departments = { "Command", "Security", "Engineering", "Science", "Medical", "Supply", "Service" };
            Assert.Equal(departments, Dm.each(headset.channels).Cast<string>());
            Assert.All(departments, name => Assert.True(Dm.truthy(headset.channels[name]), name));
            var key = Assert.IsType<obj_item_encryptionkey_heads_captain>(headset.keyslot);
            Assert.False(Dm.truthy(key.channels[RADIO_CHANNEL_ENGINEERING]));

            var ui = Dm.@new<datum_tgui>(wearer, headset, "Radio");
            ui.status = UI_INTERACTIVE;
            void Toggle() => Waiting.NoSleep(headset.ui_act("channel", Dm.list(Dm.kv("channel", RADIO_CHANNEL_ENGINEERING)), ui));
            Toggle();
            headset.recalculateChannels();
            Assert.False(Dm.truthy(headset.can_receive(FREQ_ENGINEERING, RADIO_NO_Z_LEVEL_RESTRICTION)));
            Assert.True(Dm.truthy(headset.can_receive(FREQ_COMMAND, RADIO_NO_Z_LEVEL_RESTRICTION)));
            Toggle();
            headset.recalculateChannels();
            Assert.True(Dm.truthy(headset.can_receive(FREQ_ENGINEERING, RADIO_NO_Z_LEVEL_RESTRICTION)));
            Assert.Equal(departments, Dm.each(headset.channels).Cast<string>());
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void SecondKeyOnlyAddsItsDepartmentsAndSpecialChannelsKeepTheirDefaults()
    {
        var r = new AudioRoom(9, 9, seed: 1092);
        var wearer = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            var headset = Dm.@new<obj_item_radio_headset_headset_srvent>(wearer.loc);
            var key = Dm.@new<obj_item_encryptionkey_heads_captain>(headset);
            headset.keyslot2 = key;
            headset.recalculateChannels();
            Assert.Equal(new[] { "Service", "Entertainment", "Command", "Security", "Engineering", "Science", "Medical", "Supply" },
                Dm.each(headset.channels).Cast<string>());
            Assert.False(Dm.truthy(headset.channels[RADIO_CHANNEL_ENTERTAINMENT]));
            Assert.True(Dm.truthy(headset.channels[RADIO_CHANNEL_ENGINEERING]));
            headset.channels[RADIO_CHANNEL_ENGINEERING] = Dm.FALSE;
            Waiting.NoSleep(key.forceMove(wearer.loc));
            Assert.Equal(new[] { "Service", "Entertainment" }, Dm.each(headset.channels).Cast<string>());
            Assert.False(Dm.truthy(headset.can_receive(FREQ_ENGINEERING, RADIO_NO_Z_LEVEL_RESTRICTION)));
            Waiting.NoSleep(key.forceMove(headset));
            headset.keyslot2 = key;
            headset.recalculateChannels();
            Assert.False(Dm.truthy(headset.channels[RADIO_CHANNEL_ENGINEERING]));
            Assert.True(Dm.truthy(headset.channels[RADIO_CHANNEL_MEDICAL]));

            var other = Dm.@new<obj_item_radio_headset_heads_captain>(wearer.loc);
            Assert.True(Dm.truthy(other.channels[RADIO_CHANNEL_ENGINEERING]));
            var handheld = Dm.@new<obj_item_radio>(wearer.loc);
            handheld.keyslot = Dm.@new<obj_item_encryptionkey_heads_captain>(handheld);
            handheld.recalculateChannels();
            Assert.False(Dm.truthy(handheld.channels[RADIO_CHANNEL_ENGINEERING]));
        });
        r.AssertNoRuntimes();
    }
}
