using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>What the light layer sends to the shaders (<see cref="SentUniforms"/>, <see cref="StackInView"/>): only what is different, and everything for another stack or map.</summary>
public class LightHandoverTests
{
    [Fact]
    public void ATextureIsSentOnlyWhenItIsAnotherObject()
    {
        var sent = new SentUniforms();
        object texture = new();
        Assert.True(sent.Take(LightGridUniforms.Grid, texture));
        Assert.False(sent.Take(LightGridUniforms.Grid, texture));
        Assert.True(sent.Take(LightGridUniforms.Cells, texture)); // each name of its own
        Assert.True(sent.Take(LightGridUniforms.Grid, new object()));
        Assert.True(sent.Take(LightGridUniforms.Grid, texture)); // the first one again after another
    }

    [Fact]
    public void AValueIsSentOnlyWhenItChanged()
    {
        var sent = new SentUniforms();
        Assert.True(sent.Take(LightGridUniforms.GridSize, (256f, 2304f)));
        Assert.False(sent.Take(LightGridUniforms.GridSize, (256f, 2304f)));
        Assert.True(sent.Take(LightGridUniforms.GridSize, (128f, 2304f))); // another map size
        Assert.True(sent.Take(LightGridUniforms.Strength, 0f));
        Assert.False(sent.Take(LightGridUniforms.Strength, 0f));
    }

    [Fact]
    public void ANewRoundSendsEverythingAnew()
    {
        var sent = new SentUniforms();
        object texture = new();
        sent.Take(LightGridUniforms.Grid, texture);
        sent.Take(LightGridUniforms.Cap, 1.3f);
        sent.Clear();
        Assert.True(sent.Take(LightGridUniforms.Grid, texture));
        Assert.True(sent.Take(LightGridUniforms.Cap, 1.3f));
    }

    [Fact]
    public void OnlyAnotherStackIsMadeAnew()
    {
        var stack = new StackInView();
        Assert.True(stack.Enter(4, 1, 9)); // the first
        for (int z = 1; z <= 9; z++)
            Assert.False(stack.Enter(z, 1, 9)); // stairs and ladders
        Assert.Equal((9, 1, 9, 9), (stack.Level, stack.Low, stack.High, stack.Count));

        Assert.True(stack.Enter(12, 12, 12)); // a shuttle's level
        Assert.True(stack.Contains(12) && !stack.Contains(9));
        Assert.Equal(1, stack.Count);
        Assert.True(stack.Enter(4, 1, 9)); // and back
        Assert.True(stack.Enter(4, 1, 10)); // a level was added on top
        Assert.False(stack.Enter(5, 1, 10));

        stack.Leave(); // another round or map with the same levels
        Assert.True(stack.Enter(5, 1, 10));
    }
}
