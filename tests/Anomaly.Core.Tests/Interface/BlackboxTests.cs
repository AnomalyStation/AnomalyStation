using Anomaly.Core.DmShim;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Interface;

/// <summary>
/// The blackbox's feedback variables (controllers/subsystem/blackbox.dm): each of tg's five formats gives the JSON tg's own comment shows
/// (:176-224), a sealed blackbox takes no more records, and without a database the feedback stays in memory and nothing is written.
/// </summary>
public class BlackboxTests
{
    private static string Json(AudioRoom r, string key)
        => r.In(() => Dm.json_encode(((datum_feedback_variable)SSblackbox.feedback_list[key]).json));

    [Fact]
    public void EachFormatGivesTgsJson()
    {
        var r = new AudioRoom(9, 9, seed: 21140);
        r.In(() =>
        {
            SSblackbox.record_feedback("text", "example_text", 1, "sample text");
            SSblackbox.record_feedback("text", "example_text", 1, "other text");
            SSblackbox.record_feedback("amount", "example_amount", 8);
            SSblackbox.record_feedback("amount", "example_amount", 2);
            SSblackbox.record_feedback("tally", "example_tally", 1, "sample data");
            SSblackbox.record_feedback("tally", "example_tally", 4, "sample data");
            SSblackbox.record_feedback("tally", "example_tally", 2, "other data");
            SSblackbox.record_feedback("nested tally", "example_nested", 1, Dm.list("fruit", "orange", "apricot"));
            SSblackbox.record_feedback("nested tally", "example_nested", 2, Dm.list("fruit", "orange", "orange"));
            SSblackbox.record_feedback("nested tally", "example_nested", 3, Dm.list("fruit", "orange", "apricot"));
            SSblackbox.record_feedback("nested tally", "example_nested", 10, Dm.list("fruit", "red", "apple"));
            SSblackbox.record_feedback("nested tally", "example_nested", 1, Dm.list("vegetable", "orange", "carrot"));
            SSblackbox.record_feedback("associative", "example_assoc", 1, Dm.list(Dm.kv("text", "example"), Dm.kv("path", typeof(obj_item)), Dm.kv("number", 4)));
            SSblackbox.record_feedback("associative", "example_assoc", 1, Dm.list(Dm.kv("number", 7), Dm.kv("text", "example"), Dm.kv("other text", "sample")));
        });

        Assert.Equal("""{"data":["sample text","other text"]}""", Json(r, "example_text"));
        Assert.Equal("""{"data":10}""", Json(r, "example_amount"));
        Assert.Equal("""{"data":{"sample data":5,"other data":2}}""", Json(r, "example_tally"));
        Assert.Equal("""{"data":{"fruit":{"orange":{"apricot":4,"orange":2},"red":{"apple":10}},"vegetable":{"orange":{"carrot":1}}}}""", Json(r, "example_nested"));
        Assert.Equal("""{"data":{"1":{"text":"example","path":"/obj/item","number":"4"},"2":{"number":"7","text":"example","other text":"sample"}}}""",
            Json(r, "example_assoc"));
        Assert.Equal("nested tally", r.In(() => ((datum_feedback_variable)SSblackbox.feedback_list["example_nested"]).key_type));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ASealedBlackboxRefusesRecordsAndOnlyOneSealCounts()
    {
        var r = new AudioRoom(9, 9, seed: 21141);
        r.In(() => SSblackbox.record_feedback("tally", "example_tally", 1, "before"));
        Assert.True(r.In(() => Dm.truthy(SSblackbox.Seal())));
        Assert.False(r.In(() => Dm.truthy(SSblackbox.Seal())));
        r.In(() =>
        {
            SSblackbox.record_feedback("tally", "example_tally", 1, "after");
            SSblackbox.record_feedback("amount", "sealed_amount", 1);
            SSblackbox.LogBroadcast(FREQ_COMMON);
        });
        Assert.Equal("""{"data":{"before":1}}""", Json(r, "example_tally"));
        Assert.Null(r.In(() => SSblackbox.feedback_list["sealed_amount"]));
        Assert.Null(r.In(() => SSblackbox.feedback_list["radio_usage"]));
        // the admins' edit of sealed seals it; nothing unseals it
        Assert.False(r.In(() => Dm.truthy(Waiting.Detach(SSblackbox.vv_edit_var("sealed", 0)))));
        Assert.True(r.In(() => Dm.truthy(SSblackbox.@sealed)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WithoutADatabaseADeathIsTheFirstDeathAndNothingIsWritten()
    {
        var r = new AudioRoom(9, 9, seed: 21142);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        Assert.Null(r.In(() => BlackboxDatabaseSeam.Current));
        r.In(() => { bob.last_words = "tell my wife"; SSblackbox.ReportDeath(bob); });
        DmList first = r.In(() => SSblackbox.first_death);
        Assert.Equal(r.In(() => Dm.str(bob.real_name)), first["name"]);
        Assert.Equal("tell my wife", first["last_words"]);
        Assert.Contains("<font color='#FF5555'>", Dm.str(first["damage"]), StringComparison.Ordinal);
        // a second death leaves the first
        r.In(() => { bob.real_name = "Someone Else"; SSblackbox.ReportDeath(bob); });
        Assert.NotEqual("Someone Else", r.In(() => SSblackbox.first_death["name"]));
        r.AssertNoRuntimes();
    }
}
