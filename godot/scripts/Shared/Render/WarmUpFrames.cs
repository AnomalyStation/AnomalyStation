namespace Anomaly.Client.Shared;

/// <summary>
/// The life of what is drawn a few frames under the loading screen (the shaders' warm-up): made at the first step, freed when it was drawn for
/// <paramref name="frames"/> frames, or before that when the loading screen goes (<see cref="End"/>).
/// </summary>
public sealed class WarmUpFrames(int frames)
{
    private bool _made;
    private int _drawn;

    /// <summary>It is over: what was made is freed, and nothing is made any more.</summary>
    public bool Done { get; private set; }

    /// <summary>Once a frame until <see cref="Done"/>.</summary>
    public void Step(Action make, Action free)
    {
        if (Done)
            return;
        if (!_made)
        {
            _made = true;
            make();
        }
        else if (++_drawn >= frames)
            End(free);
    }

    /// <summary>Ends it wherever it is: what was made is freed once. True when this call freed it.</summary>
    public bool End(Action free)
    {
        if (Done)
            return false;
        Done = true;
        if (_made)
            free();
        return _made;
    }
}
