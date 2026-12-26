namespace Anomaly.Client.Shared.Light;

// Engine-free: LightLayer sends the light's global shader parameters through it.

/// <summary>
/// The global shader parameters as last sent, so that only a different one is sent again. The engine does not compare: a texture set again, the same
/// one or not, makes it bind every material that reads it anew, and the whole station's materials read the light's. A texture's own content is
/// uploaded into it and needs no sending.
/// </summary>
public sealed class SentUniforms
{
    private readonly Dictionary<string, object> _sent = new();

    /// <summary>Whether <paramref name="value"/> is to be sent: it differs from the last one (a texture: another object), which it then replaces.</summary>
    public bool Take(string name, object value)
    {
        if (_sent.TryGetValue(name, out object last) && Equals(last, value))
            return false;
        _sent[name] = value;
        return true;
    }

    /// <summary>Forgets everything: each value is sent anew (another map or round, whose values another layer may have set in between).</summary>
    public void Clear() => _sent.Clear();
}
