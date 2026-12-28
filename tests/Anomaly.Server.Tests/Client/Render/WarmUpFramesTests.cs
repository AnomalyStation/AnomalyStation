using System.IO;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Render;

/// <summary>The shaders' warm-up (ShaderWarmUp) draws under the loading screen and is never left in the view when that goes.</summary>
public sealed class WarmUpFramesTests
{
    private int _made, _freed;

    private void Step(WarmUpFrames warmUp) => warmUp.Step(() => _made++, () => _freed++);

    private bool End(WarmUpFrames warmUp) => warmUp.End(() => _freed++);

    [Fact]
    public void ItIsMadeOnceDrawnForItsFramesAndFreed()
    {
        var warmUp = new WarmUpFrames(3);
        for (int step = 0; step < 3; step++)
        {
            Step(warmUp);
            Assert.Equal((1, 0, false), (_made, _freed, warmUp.Done));
        }
        Step(warmUp);
        Assert.Equal((1, 1, true), (_made, _freed, warmUp.Done));

        Step(warmUp);
        Assert.False(End(warmUp));
        Assert.Equal((1, 1), (_made, _freed));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EndedEarlyItIsFreedOnceAndNeverMadeAgain(int steps)
    {
        var warmUp = new WarmUpFrames(3);
        for (int step = 0; step < steps; step++)
            Step(warmUp);
        Assert.True(End(warmUp));
        Assert.Equal((1, 1, true), (_made, _freed, warmUp.Done));

        Assert.False(End(warmUp));
        Step(warmUp);
        Assert.Equal((1, 1), (_made, _freed));
    }

    [Fact]
    public void EndedBeforeItBeganNothingIsMadeOrFreed()
    {
        var warmUp = new WarmUpFrames(3);
        Assert.False(End(warmUp));
        Step(warmUp);
        Assert.Equal((0, 0, true), (_made, _freed, warmUp.Done));
    }

    // The scene itself needs the engine: that the loading screen takes the warm-up with it is read from its code.
    [Fact]
    public void TheLoadingScreenTakesTheWarmUpWithItWhyeverItGoes()
    {
        string loading = File.ReadAllText(RepoFile("godot", "scripts", "GameScene.Loading.cs"));
        string reveal = loading[loading.IndexOf("    private void Reveal(string why)", StringComparison.Ordinal)..];
        Assert.Contains("_warmUp.End();", reveal[..reveal.IndexOf("\n    }", StringComparison.Ordinal)]);
        // and nothing else takes the loading screen away
        string scripts = Path.GetDirectoryName(RepoFile("godot", "scripts", "GameScene.Loading.cs"));
        Assert.Equal(1, Directory.GetFiles(scripts, "GameScene*.cs").Sum(file => File.ReadAllText(file).Split("_cover = null").Length - 1));
    }

    private static string RepoFile(params string[] parts)
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string file = Path.Combine([dir, .. parts]);
            if (File.Exists(file))
                return file;
        }
        throw new FileNotFoundException(Path.Combine(parts));
    }
}
