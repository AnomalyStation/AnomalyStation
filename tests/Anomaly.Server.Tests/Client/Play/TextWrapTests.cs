using Anomaly.Client.Shared.Play;

namespace Anomaly.Server.Tests.Client.Play;

public class TextWrapTests
{
    private static float Chars(string s) => s.Length;

    [Fact]
    public void A_long_text_breaks_between_words_and_keeps_its_own_breaks()
    {
        Assert.Equal("short", TextWrap.Wrap("short", 10, Chars));
        Assert.Equal("one two\nthree four\nfive", TextWrap.Wrap("one two three four five", 10, Chars));
        Assert.Equal("aa bb cc\nnew line", TextWrap.Wrap("aa bb cc\nnew line", 8, Chars));
        Assert.Equal("a\nunbreakableword\nb", TextWrap.Wrap("a unbreakableword b", 5, Chars));
    }
}
