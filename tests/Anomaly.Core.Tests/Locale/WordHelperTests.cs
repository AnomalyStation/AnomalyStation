using Anomaly.Core.DmShim;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Locale;

/// <summary>The words the game's helpers put into sentences: tg's English, read from <c>locale/en/misc</c>.</summary>
public class WordHelperTests
{
    [Fact]
    public void PronounsAndZonesAreTgsEnglish()
    {
        var r = new AudioRoom(12, 9, seed: 8811);
        mob_living_carbon_human bob = r.Join(2, 2, "Bob");
        r.In(() =>
        {
            string Of(datum who, object gender) => string.Join(" ", new[]
            {
                who.p_they(gender), who.p_They(gender), who.p_their(gender), who.p_Their(gender), who.p_theirs(gender), who.p_them(null, gender),
                who.p_themselves(gender), who.p_theyre(gender), who.p_Theyre(gender), who.p_theyve(gender), who.p_Theyve(gender),
                who.p_are(gender), who.p_were(gender), who.p_have(gender), who.p_do(gender), "-" + who.p_s(gender), "-" + who.p_es(gender),
            });
            const string it = "it It its Its its it itself it's It's it's It's is was has does -s -es";
            var chair = Dm.@new<obj_structure_chair>(locate(6, 5, 1));
            Assert.Equal("he He his His his him himself he's He's he's He's is was has does -s -es", Of(bob, MALE));
            Assert.Equal("she She her Her hers her herself she's She's she's She's is was has does -s -es", Of(bob, FEMALE));
            Assert.Equal("they They their Their theirs them themselves they're They're they've They've are were have do - -", Of(bob, PLURAL));
            Assert.Equal(it, Of(bob, NEUTER));
            // tg gives an object no p_theirs of its own
            Assert.Equal("she She her Her its her herself she's She's she's She's is was has does -s -es", Of(chair, FEMALE));
            Assert.Equal("they They their Their its them themselves they're They're they've They've are were have do - -", Of(chair, PLURAL));
            Assert.Equal(it, Of(chair, NEUTER));
            Assert.Equal(it, Of(new datum(), null));
            Assert.Equal(("s", "es"), (plural_s("sheet"), plural_s("glass")));

            foreach (var (zone, word) in new[]
            {
                (BODY_ZONE_CHEST, "chest"), (BODY_ZONE_HEAD, "head"), (BODY_ZONE_L_ARM, "left arm"), (BODY_ZONE_R_ARM, "right arm"),
                (BODY_ZONE_L_LEG, "left leg"), (BODY_ZONE_R_LEG, "right leg"), (BODY_ZONE_PRECISE_L_HAND, "left hand"),
                (BODY_ZONE_PRECISE_R_HAND, "right hand"), (BODY_ZONE_PRECISE_L_FOOT, "left foot"), (BODY_ZONE_PRECISE_R_FOOT, "right foot"),
                (BODY_ZONE_PRECISE_GROIN, "groin"), (BODY_ZONE_PRECISE_EYES, "eyes"), (BODY_ZONE_PRECISE_MOUTH, "mouth"),
            }) Assert.Equal(word, parse_zone(zone));
            return 0;
        });
    }

    /// <summary>What the code joins itself ("he's") and the zones it does not name have an entry of the same text.</summary>
    [Fact]
    public void TheJoinedPronounsAndTheOtherZonesHaveEntries()
    {
        string[] words = [.. TextKey.All([typeof(Anomaly.Core.Tg.Texts.misc_pronouns), typeof(Anomaly.Core.Tg.Texts.misc_zones)]).Values.Select(key => key.Text)];
        Assert.Subset(new HashSet<string>(words), new HashSet<string> { "he's", "she's", "it's", "they're", "they've", "eyes", "mouth", "left arm stump" });
        Assert.Equal(words.Length, words.Distinct().Count());
    }

    /// <summary>The phrases of the types' data that sentences take have an entry of the same text.</summary>
    [Fact]
    public void ThePhrasesOfTheTypesDataHaveEntries()
    {
        var r = new AudioRoom(12, 9, seed: 8812);
        r.In(() =>
        {
            HashSet<string> Texts(System.Type group) => [.. TextKey.All([group]).Values.Select(key => key.Text)];
            HashSet<string> phrases = Texts(typeof(Anomaly.Core.Tg.Texts.misc_phrases)), verbs = Texts(typeof(Anomaly.Core.Tg.Texts.misc_verbs));
            var wound = new datum_wound_blunt_bone_severe();
            Assert.Subset(phrases, new HashSet<string> { Dm.str(wound.occur_text), Dm.str(wound.examine_desc), Dm.str(wound.treat_text), wound.name.ToLowerInvariant(), LOCATION_BACKPACK });
            var corgi = Dm.@new<mob_living_basic_pet_dog_corgi>(locate(6, 5, 1));
            Assert.Subset(verbs, new HashSet<string> { Dm.str(corgi.response_help_continuous), Dm.str(corgi.response_disarm_simple) });
            Assert.Equal(("first", "13th"), (thtotext(1), thtotext(13)));
            return 0;
        });
    }

    /// <summary>A duration is made of keyed texts and reads as tg writes it.</summary>
    [Fact]
    public void ADurationIsTgsEnglish()
    {
        Assert.Equal("right now", DisplayTimeText(0));
        Assert.Equal("1 second", DisplayTimeText(10));
        Assert.Equal("2.5 seconds", DisplayTimeText(25));
        Assert.Equal("1 minute and 30 seconds", DisplayTimeText(900));
        Assert.Equal("2 hours and 30 minutes", DisplayTimeText(2 * 36000 + 18000));
        Assert.Equal("1 day and 2 hours", DisplayTimeText(26 * 36000));
    }

    [Fact]
    public void AListIsTgsEnglish_AndATranslationReachesItsItems()
    {
        var r = new AudioRoom(12, 9, seed: 8812);
        r.In(() =>
        {
            Assert.Equal("nothing", english_list(list()));
            Assert.Equal("a", english_list(list("a")));
            Assert.Equal("a and b", english_list(list("a", "b")));
            Assert.Equal("a, b and c", english_list(list("a", "b", "c")));
            Assert.Equal("a, b, c and d", english_list(list("a", "b", "c", "d")));
            Assert.Equal("a; b; c; d; e; f+ or g", english_list(list("a", "b", "c", "d", "e", "f", "g"), and_text: " or ", comma_text: "; ", final_comma_text: "+"));

            I18n.SetRecording(Anomaly.Core.Kernel.World.Current, true);
            I18n.Record four = I18n.Find((string)english_list(list("a", "b", "c", I18n.T(Anomaly.Core.Tg.Texts.misc_speech.hello))));
            Assert.Equal("Hello!", four.Args[1].Text);
            Assert.Equal(Anomaly.Core.Tg.Texts.misc_speech.hello, four.Args[1].Nested.Key);
            Assert.Equal(["", "a", ", ", "b", ", ", "c", " and "], System.Linq.Enumerable.Select(four.Args[0].Nested.Args, arg => arg.Text));

            // a parrot's own words are the game's; another line of it is what somebody taught it
            Assert.NotNull(I18n.Find((string)mob_line("Cracker?")));
            Assert.Null(I18n.Find((string)mob_line("Cracker for the captain?")));
        });
    }
}
