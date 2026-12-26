using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>
/// The stack's light as drawn (<see cref="StackLight"/>): what it names and keeps is what sharing the whole stack's light anew would give (<see cref="Whole"/>), and a
/// change names only the levels it reaches.
/// </summary>
public class StackLightTests
{
    private const int Side = 7, W = Side + 1, Low = 3;

    [Fact]
    public void ALightOnAClosedLevelNamesThatLevelAlone()
    {
        var stack = new Stack(20);
        Assert.Equal(Enumerable.Range(0, 20), stack.Update()); // the first time all of them
        Assert.Empty(stack.Update());
        stack.Set(12, 3, 3, 0.7f);
        Assert.Equal(new[] { 12 }, stack.Update());
        stack.AssertDrawn();
    }

    [Fact]
    public void ALightIsCarriedUpAndDownAShaftOfAnyHeight()
    {
        var stack = new Stack(40);
        for (int i = 6; i <= 35; i++)
            stack.Open.Add((4, 4, Low + i));
        stack.Update();
        stack.Set(5, 4, 4, 0.9f); // at the shaft's foot
        Assert.Equal(Enumerable.Range(5, 31), stack.Update());
        stack.AssertDrawn();
        Assert.Equal(0.9f, stack.Red(35, 4, 4), 2);

        stack.Set(5, 4, 4, 0f); // and out again
        Assert.Equal(Enumerable.Range(5, 31), stack.Update());
        stack.AssertDrawn();
        Assert.Equal(0f, stack.Red(35, 4, 4));

        stack.Set(35, 4, 4, 0.7f); // at its top
        Assert.Equal(Enumerable.Range(5, 31), stack.Update());
        stack.AssertDrawn();
        Assert.Equal(0.7f, stack.Red(5, 4, 4), 2);
        Assert.Equal(0f, stack.Red(4, 4, 4));

        stack.Set(20, 4, 4, 0.9f); // half way: both ways
        Assert.Equal(Enumerable.Range(5, 31), stack.Update());
        stack.AssertDrawn();
    }

    [Fact]
    public void ALightThatDoesNotReachTheOpeningStaysOnItsLevel()
    {
        var stack = new Stack(9);
        stack.Open.Add((2, 2, Low + 5));
        stack.Update();
        stack.Set(4, 6, 6, 0.8f); // away from the opening over it
        Assert.Equal(new[] { 4 }, stack.Update());
        stack.Set(5, 2, 2, 0.6f);
        Assert.Equal(new[] { 4, 5 }, stack.Update());
        stack.Set(4, 2, 2, 0.3f); // under the opening, but dimmer than the light above: nothing drawn changes
        Assert.Empty(stack.Update());
        stack.AssertDrawn();
    }

    [Fact]
    public void AnOpeningMadeOrClosedIsFollowed()
    {
        var stack = new Stack(9);
        stack.Set(2, 3, 3, 0.9f);
        stack.Update();

        stack.Open.Add((3, 3, Low + 3));
        stack.Light.OpeningChanged(3, 3, Low + 3);
        stack.Light.OpeningChanged(1, 1, Low + 6); // touched and as it was
        stack.Light.OpeningChanged(3, 3, Low);     // the lowest level has none, and these are off the stack
        stack.Light.OpeningChanged(3, 3, Low - 1);
        stack.Light.OpeningChanged(3, 3, Low + 9);
        Assert.Equal(new[] { 2, 3 }, stack.Update());
        stack.AssertDrawn();
        Assert.Equal(0.9f, stack.Red(3, 3, 3), 2);

        stack.Open.Clear();
        stack.Light.OpeningChanged(3, 3, Low + 3);
        Assert.Equal(new[] { 2, 3 }, stack.Update());
        stack.AssertDrawn();

        stack.Open.Add((3, 3, Low + 3));
        stack.Open.Add((3, 3, Low + 4));
        stack.Light.OpeningsReplaced();
        stack.Update();
        stack.AssertDrawn();
        Assert.Equal(0.9f, stack.Red(4, 3, 3), 2);
    }

    [Fact]
    public void ARenewedStackNamesEveryLevel()
    {
        var stack = new Stack(9);
        stack.Open.Add((3, 3, Low + 3));
        stack.Update();
        stack.Light.Renew();
        Assert.Equal(Enumerable.Range(0, 9), stack.Update());
        stack.AssertDrawn();
        Assert.Equal(new[] { 0 }, new Stack(1).Update()); // off multi-z maps
    }

    [Fact]
    public void EveryChangeGivesWhatTheWholeStackWould()
    {
        var random = new Random(7);
        var stack = new Stack(12);
        // the layers as the graphics card holds them: only the named ones are replaced
        var card = new byte[12][];
        for (int round = 0; round < 400; round++)
        {
            for (int n = random.Next(3); n >= 0; n--)
                stack.Set(random.Next(12), random.Next(W), random.Next(W), random.Next(4) * 0.25f);
            if (random.Next(3) == 0)
            {
                (int x, int y, int z) = (random.Next(1, W), random.Next(1, W), Low + random.Next(1, 12));
                if (!stack.Open.Remove((x, y, z)))
                    stack.Open.Add((x, y, z));
                stack.Light.OpeningChanged(x, y, z);
            }
            foreach (int layer in stack.Update())
                card[layer] = (byte[])stack.Light.Drawn(layer).Clone();
            Assert.Equal(stack.Whole(), card.SelectMany(l => l).ToArray());
        }
    }

    private sealed class Stack : ILightCells
    {
        public readonly HashSet<(int, int, int)> Open = new();
        public readonly StackLight Light;
        private readonly byte[][] _grids;

        public Stack(int levels)
        {
            _grids = Enumerable.Range(0, levels).Select(_ => new byte[W * W * 8]).ToArray();
            Light = new StackLight(this, Low, levels);
        }

        public int MaxX => Side;

        public int MaxY => Side;

        public bool IsOpaque(int x, int y, int z) => false;

        public uint BaseLight(int x, int y, int z) => 0;

        public bool IsSpaceTurf(int x, int y, int z) => false;

        public bool OpensBelow(int x, int y, int z) => Open.Contains((x, y, z));

        public void Set(int layer, int c, int j, float r)
        {
            BitConverter.TryWriteBytes(_grids[layer].AsSpan((j * W + c) * 8), (Half)r);
            Light.GridChanged(Low + layer);
        }

        public int[] Update() => Light.Update(z => _grids[z - Low]).ToArray();

        public float Red(int layer, int c, int j) => (float)BitConverter.ToHalf(Light.Drawn(layer), (j * W + c) * 8);

        public void AssertDrawn() => Assert.Equal(Whole(), Enumerable.Range(0, _grids.Length).SelectMany(i => Light.Drawn(i)).ToArray());

        // every pair of levels compared anew, corner by corner, from the bottom up and then from the top down
        public byte[] Whole()
        {
            byte[] all = _grids.SelectMany(g => g).ToArray();
            int level = W * W * 8;
            for (int i = 1; i < _grids.Length; i++)
                Share(i, up: true);
            for (int i = _grids.Length - 1; i >= 1; i--)
                Share(i, up: false);

            void Share(int i, bool up)
            {
                for (int j = 0; j < W; j++)
                    for (int c = 0; c < W; c++)
                    {
                        bool open = false;
                        for (int n = 0; n < 4; n++)
                            open |= c + n % 2 < W && j + n / 2 < W && Open.Contains((c + n % 2, j + n / 2, Low + i));
                        for (int k = 0; open && k < 6; k += 2)
                        {
                            int upper = i * level + (j * W + c) * 8 + k;
                            (int from, int to) = up ? (upper - level, upper) : (upper, upper - level);
                            if (BitConverter.ToHalf(all, from) > BitConverter.ToHalf(all, to))
                                Array.Copy(all, from, all, to, 2);
                        }
                    }
            }
            return all;
        }
    }
}
