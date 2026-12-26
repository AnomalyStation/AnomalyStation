namespace Anomaly.Client.Shared.Light;

/// <summary>
/// The multi-z stack the camera is in, its lowest to its highest level (one level off multi-z maps), and the level it is on. The light's textures hold the
/// whole stack, so they depend on the stack and not on the level.
/// </summary>
public sealed class StackInView
{
    private bool _entered;

    public int Level { get; private set; }

    public int Low { get; private set; }

    public int High { get; private set; }

    public int Count => Math.Max(1, High - Low + 1);

    public bool Contains(int z) => z >= Low && z <= High;

    /// <summary>The camera is on <paramref name="level"/> of the stack <paramref name="low"/> to <paramref name="high"/>; true when that is another stack (or one that grew), whose textures are all to be made.</summary>
    public bool Enter(int level, int low, int high)
    {
        bool other = !_entered || low != Low || high != High;
        (_entered, Level, Low, High) = (true, level, low, high);
        return other;
    }

    /// <summary>The map is gone: the next stack is another one, even with the same levels.</summary>
    public void Leave() => _entered = false;
}
