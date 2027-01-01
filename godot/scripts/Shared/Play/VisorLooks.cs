using System.Linq;
using System.Text.Json;
using Anomaly.Core.Tg;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>How a visor's picture comes over the view or leaves it.</summary>
public enum VisorMove : byte
{
    None,
    Fade,
    SlideDown,
    SlideUp,
}

/// <summary>The view through a thing worn over the eyes: its picture's file name and size (1: the view's), how it goes on and off, whether it has the
/// compass, and how much higher the held things are meanwhile, in screen heights (a frame along the view's lower edge would hide them).</summary>
public sealed record VisorLook(string Picture, VisorMove On, VisorMove Off, float Seconds, bool Compass, float Size = 1f, float Hands = 0f);

/// <summary>
/// The table of godot/assets/visor_looks.json: the looks by name and which item type has which, a subtype taking its nearest listed ancestor's.
/// </summary>
public sealed class VisorLooks
{
    private readonly Dictionary<string, VisorLook> _items = new(StringComparer.Ordinal);

    /// <summary>The look of an item type, null for none.</summary>
    public VisorLook Find(string type)
    {
        for (string t = type; !string.IsNullOrEmpty(t); t = t[..Math.Max(0, t.LastIndexOf('/'))])
            if (_items.TryGetValue(t, out VisorLook look))
                return look;
        return null;
    }

    /// <summary>The pictures the table names, each once.</summary>
    public IEnumerable<string> Pictures => _items.Values.Where(l => l?.Picture != null).Select(l => l.Picture).Distinct();

    /// <summary>Reads the table; what is wrong in it is told in <paramref name="errors"/> and left out.</summary>
    public static VisorLooks Parse(string json, List<string> errors)
    {
        var table = new VisorLooks();
        if (string.IsNullOrWhiteSpace(json))
            return table;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var looks = new Dictionary<string, VisorLook>(StringComparer.Ordinal) { ["none"] = null };
            foreach (JsonProperty entry in doc.RootElement.GetProperty("looks").EnumerateObject())
            {
                JsonElement e = entry.Value;
                string Text(string name) => e.TryGetProperty(name, out JsonElement v) ? v.GetString() : null;
                VisorMove Move(string name)
                {
                    string move = Text(name);
                    if (Enum.TryParse(move?.Replace("_", ""), ignoreCase: true, out VisorMove parsed))
                        return parsed;
                    if (move != null)
                        errors.Add($"look '{entry.Name}': '{move}' is no way to go {name} (slide_down, slide_up, fade, none)");
                    return VisorMove.None;
                }
                float Number(string name, float missing) => e.TryGetProperty(name, out JsonElement v) ? v.GetSingle() : missing;
                looks[entry.Name] = new VisorLook(Text("picture"), Move("on"), Move("off"), Math.Clamp(Number("seconds", 0f), 0f, 10f),
                    e.TryGetProperty("compass", out JsonElement c) && c.GetBoolean(), Math.Clamp(Number("size", 1f), 1f, 4f), Math.Clamp(Number("hands", 0f), 0f, 0.5f));
            }
            foreach (JsonProperty item in doc.RootElement.GetProperty("items").EnumerateObject())
            {
                if (looks.TryGetValue(item.Value.GetString() ?? "", out VisorLook look))
                    table._items[item.Name] = look;
                else
                    errors.Add($"item '{item.Name}': there is no look '{item.Value}'");
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            errors.Add(e.Message);
        }
        return table;
    }
}

/// <summary>
/// The visors over the own eyes, the helmet's outermost: which are worn (the server's markers, <see cref="EyeCover"/>) and how far each has come
/// on or gone off.
/// </summary>
public sealed class VisorView
{
    /// <summary>One slot's visor: its look and how far it is on, 0 to 1.</summary>
    public struct Slot
    {
        public VisorLook Look;
        public float On;
        public bool Leaving;

        /// <summary>How much of the visor is there, 0 gone, 1 in place: it comes fast and settles slowly, and starts off slowly.</summary>
        public readonly float Shown => 1f - (1f - On) * (1f - On);

        /// <summary>The move under way: the look's way on, or its way off.</summary>
        public readonly VisorMove Move => Look == null ? VisorMove.None : Leaving ? Look.Off : Look.On;

        // from its place to where the picture is just out of the view
        private readonly float Way => (1f + (Look?.Size ?? 1f)) / 2f;

        /// <summary>How far down the picture stands from its place, in screen heights: from above (negative) or from below.</summary>
        public readonly float Offset => Move switch
        {
            // on the way down it comes from above, on the way up it left there; the other way round it is below
            VisorMove.SlideDown => (Leaving ? 1f - Shown : Shown - 1f) * Way,
            VisorMove.SlideUp => (Leaving ? Shown - 1f : 1f - Shown) * Way,
            _ => 0f,
        };

        public readonly float Alpha => Move == VisorMove.Fade ? Shown : 1f;
    }

    private static readonly string[] Starts = { EyeCover.Prefix + EyeCover.Eyes + ":", EyeCover.Prefix + EyeCover.Mask + ":", EyeCover.Prefix + EyeCover.Head + ":" };

    /// <summary>The slots from the innermost (the glasses) to the outermost (the helmet), the order they are drawn in.</summary>
    public Slot[] Slots { get; } = new Slot[Starts.Length];

    /// <summary>The outermost visor that is in place, 0 if none is: what is worn under it is not seen.</summary>
    public int Outermost => Math.Max(0, Array.FindLastIndex(Slots, s => s.Look?.Picture != null && !s.Leaving && s.On >= 1f));

    /// <summary>How much higher the held things are now, in screen heights: they rise as the visor comes and sink as it leaves.</summary>
    public float Hands => Slots.Skip(Outermost).Max(s => (s.Look?.Hands ?? 0f) * s.Shown);

    private readonly VisorLook[] _worn = new VisorLook[Starts.Length];
    private readonly Dictionary<string, (int Slot, VisorLook Look)> _markers = new(StringComparer.Ordinal); // each marker's answer, once
    private long _own;

    // the compass comes on as an old lamp once its visor is in place: until when each step lasts, its colour and its strength
    private static readonly (float Until, (float R, float G, float B, float A) Light)[] Flicker =
    {
        (0.12f, (0f, 0f, 0f, 0f)),
        (0.26f, (0.45f, 1f, 0.45f, 0.9f)),
        (0.34f, (0.4f, 0.5f, 1f, 0.2f)),
        (0.48f, (1f, 1f, 1f, 1f)),
        (0.62f, (1f, 0.35f, 0.35f, 0.25f)),
        (0.76f, (0.7f, 1f, 0.7f, 0.9f)),
    };

    private float _inPlace; // seconds the visor with the compass has been in place

    /// <summary>The compass's light, a colour and a strength (0: off): it flickers on when a visor that has one is in place, and is off once that one leaves.</summary>
    public (float R, float G, float B, float A) Compass
    {
        get
        {
            if (_inPlace <= 0f)
                return default;
            foreach ((float until, var light) in Flicker)
                if (_inPlace < until)
                    return light;
            return (1f, 1f, 1f, 1f);
        }
    }

    /// <summary>One frame. A new body (the join, a mind moved to another) has its visors in place at once.</summary>
    public void Update(ReplicaWorld replica, VisorLooks looks, float seconds)
    {
        Array.Clear(_worn);
        if (replica != null)
        {
            foreach (ScreenEntry entry in replica.Screen.Values)
            {
                if (!replica.TryGetAppearance(entry.Appearance, out AppearanceEntry look) || replica.ResolveString(look.IconState) is not string state
                    || !state.StartsWith(EyeCover.Prefix, StringComparison.Ordinal))
                    continue;
                if (!_markers.TryGetValue(state, out (int Slot, VisorLook Look) marker))
                {
                    int slot = Array.FindIndex(Starts, s => state.StartsWith(s, StringComparison.Ordinal));
                    _markers[state] = marker = (slot, slot < 0 ? null : looks.Find(state[Starts[slot].Length..]));
                }
                if (marker.Slot >= 0)
                    _worn[marker.Slot] = marker.Look;
            }
        }
        long own = replica?.OwnEntity ?? 0;
        Step(_worn, seconds, own != _own);
        _own = own;
    }

    /// <summary>Moves each slot toward what is worn: one visor goes off before the next comes on.</summary>
    public void Step(IReadOnlyList<VisorLook> worn, float seconds, bool atOnce = false)
    {
        MoveSlots(worn, seconds, atOnce);
        bool compass = Array.Exists(Slots, s => s.Look is { Compass: true } && !s.Leaving && s.On >= 1f);
        _inPlace = !compass ? 0f : atOnce ? float.MaxValue : _inPlace + seconds;
    }

    private void MoveSlots(IReadOnlyList<VisorLook> worn, float seconds, bool atOnce)
    {
        for (int i = 0; i < Slots.Length; i++)
        {
            ref Slot slot = ref Slots[i];
            if (atOnce)
            {
                slot = new Slot { Look = worn[i], On = worn[i] == null ? 0f : 1f };
                continue;
            }
            if (slot.Look == null && worn[i] != null)
                slot = new Slot { Look = worn[i] };
            if (slot.Look == null)
                continue;
            slot.Leaving = slot.Look != worn[i];
            VisorMove move = slot.Move;
            float share = move == VisorMove.None || slot.Look.Seconds <= 0f ? 1f : seconds / slot.Look.Seconds;
            slot.On = Math.Clamp(slot.On + (slot.Leaving ? -share : share), 0f, 1f);
            if (slot.Leaving && slot.On <= 0f)
                slot = default;
        }
    }
}

/// <summary>How far a worn visor lags behind the turning head: the further, the faster it turns.</summary>
public sealed class VisorSway
{
    /// <summary>The furthest it lags, in screen heights.</summary>
    public const float Furthest = 0.02f;

    private const float LagSeconds = 0.008f, SettleSeconds = 0.09f;

    private float? _yaw;
    private float _pitch;

    /// <summary>The visor's shift on the screen, right and down, in screen heights.</summary>
    public float X { get; private set; }

    public float Y { get; private set; }

    /// <summary>One frame, the view turned by <paramref name="yaw"/> (counterclockwise) and raised by <paramref name="pitch"/>, radians.</summary>
    public void Update(float yaw, float pitch, float seconds)
    {
        if (_yaw is float last && seconds > 0f)
        {
            float k = 1f - MathF.Exp(-seconds / SettleSeconds);
            X += (Lag(MathF.IEEERemainder(yaw - last, MathF.Tau) / seconds) - X) * k;
            Y += (Lag((pitch - _pitch) / seconds) - Y) * k;
        }
        (_yaw, _pitch) = (yaw, pitch);
    }

    private static float Lag(float rate) => Math.Clamp(rate * LagSeconds, -Furthest, Furthest);
}
