using Anomaly.Client.Shared;
using Anomaly.Core.Tg;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>DV723: the client sends the path the server's use in hand answers to.</summary>
public class UseHeldVerbTests
{
    [Fact]
    public void TheClientsPathsAreTheServers()
    {
        Assert.Equal(ClientSeam.UseHeldVerb, PlayOptions.UseHeldVerb);
        Assert.Equal(ClientSeam.AltUseHeldVerb, PlayOptions.AltUseHeldVerb);
        Assert.Equal(ClientSeam.SwapHeldVerb, PlayOptions.SwapHeldVerb);
        Assert.Equal(ClientSeam.UseHeldEquipsOnVerb, PlayOptions.UseHeldEquipsOnVerb); // DV1086
        Assert.Equal(ClientSeam.UseHeldEquipsOffVerb, PlayOptions.UseHeldEquipsOffVerb);
        Assert.Equal(ClientSeam.ToolClickFallbackOnVerb, PlayOptions.ToolClickFallbackOnVerb); // DV1083
        Assert.Equal(ClientSeam.ToolClickFallbackOffVerb, PlayOptions.ToolClickFallbackOffVerb);
        Assert.Equal(ClientSeam.ChatTranslationOnVerb, PlayOptions.ChatTranslationOnVerb); // DV1742
        Assert.Equal(ClientSeam.ChatTranslationOffVerb, PlayOptions.ChatTranslationOffVerb);
    }
}
