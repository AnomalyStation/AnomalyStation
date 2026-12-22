using System.Text.Json;

namespace Anomaly.Client.Shared.Light;

// Engine-free. The table of godot/assets/light_priorities.json: which lights get a shadow first (docs/ai/specs/light-grid.md section 8).

/// <summary>
/// One tier of the table. <see cref="Instant"/>: its lights get their shadow the moment they appear (short flashes). <see cref="InViewFirst"/>:
/// inside the tier the lights whose light reaches the view go before the others, so more of them are shadowed ahead and a turn of the view
/// changes which ones are; without it the nearest go first all around, and a turn changes nothing.
/// </summary>
public sealed record LightTier(string Name, bool Instant, bool InViewFirst);

/// <summary>
/// Which lights take the shadows first where more are in range than the preset's budget: an ordered list of tiers and the rules that put a
/// light in one (its type or the nearest listed ancestor of it, else whether a mob carries it, else how far it reaches). The file is meant
/// to be edited by hand; <see cref="Parse"/> reports what it cannot use and keeps the built-in table for that part.
/// </summary>
public sealed class LightPriorities
{
    /// <summary>The name of the tier where the other holders' flashlight beams stand (they are spots, counted apart from the lamps).</summary>
    public const string FlashlightsName = "flashlights";

    private readonly Dictionary<string, int> _types = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _found = new(StringComparer.Ordinal); // each asked type's tier, by its nearest listed ancestor (-1: none)
    private readonly List<(float From, int Tier)> _byRange = new();
    private int _carried;

    public IReadOnlyList<LightTier> Tiers { get; private set; }

    /// <summary>The index of the flashlights' tier: the beams take their shadows after every tier before it.</summary>
    public int FlashlightTier { get; private set; }

    /// <summary>The table the game uses (the client loads the file at its start; the tests set their own).</summary>
    public static LightPriorities Active { get; set; } = BuiltIn();

    /// <summary>The tier (an index into <see cref="Tiers"/>, the first first) of a light of this type, carried by a mob or not, reaching <paramref name="range"/> tiles.</summary>
    public int TierOf(string typePath, bool carried, float range)
    {
        if (typePath != null && _types.Count > 0)
        {
            if (!_found.TryGetValue(typePath, out int tier))
            {
                tier = -1;
                for (string t = typePath; !string.IsNullOrEmpty(t); t = t[..Math.Max(0, t.LastIndexOf('/'))])
                    if (_types.TryGetValue(t, out tier))
                        break;
                    else
                        tier = -1;
                _found[typePath] = tier;
            }
            if (tier >= 0)
                return tier;
        }
        if (carried)
            return _carried;
        foreach ((float from, int tier) in _byRange)
            if (range >= from)
                return tier;
        return Tiers.Count - 1;
    }

    /// <summary>The table the file ships with, used where the file is missing or a part of it is broken.</summary>
    public static LightPriorities BuiltIn()
    {
        var table = new LightPriorities
        {
            Tiers = new[]
            {
                new LightTier("effects", true, true), new LightTier(FlashlightsName, false, true), new LightTier("carried", false, true),
                new LightTier("lamps", false, false), new LightTier("glows", false, true),
            },
            FlashlightTier = 1,
            _carried = 2,
        };
        table._types["/obj/effect"] = 0;
        table._types["/obj/projectile"] = 0;
        table._byRange.Add((2.5f, 3));
        table._byRange.Add((0f, 4));
        return table;
    }

    /// <summary>The file's table. Each problem is added to <paramref name="errors"/> (which may be null); a file without usable tiers is the built-in table.</summary>
    public static LightPriorities Parse(string json, List<string> errors = null)
    {
        if (string.IsNullOrWhiteSpace(json))
            return BuiltIn();
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            errors?.Add(e.Message);
            return BuiltIn();
        }
        using (doc)
        {
            JsonElement root = doc.RootElement;
            var tiers = new List<LightTier>();
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("tiers", out JsonElement listed) && listed.ValueKind == JsonValueKind.Array)
                foreach (JsonElement tier in listed.EnumerateArray())
                {
                    string name = tier.ValueKind == JsonValueKind.Object && tier.TryGetProperty("name", out JsonElement n) ? n.GetString() : null;
                    if (string.IsNullOrEmpty(name) || tiers.Exists(t => t.Name == name))
                        errors?.Add($"tiers: a tier needs a name of its own (found '{name}')");
                    else
                        tiers.Add(new LightTier(name, tier.TryGetProperty("instant", out JsonElement i) && i.ValueKind == JsonValueKind.True,
                            tier.TryGetProperty("inViewFirst", out JsonElement v) && v.ValueKind == JsonValueKind.True));
                }
            if (tiers.Count == 0)
            {
                errors?.Add("tiers: none");
                return BuiltIn();
            }
            var table = new LightPriorities { Tiers = tiers };
            int Tier(string where, JsonElement value)
            {
                string name = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                int index = tiers.FindIndex(t => t.Name == name);
                if (index < 0)
                    errors?.Add($"{where}: no tier named '{name}'");
                return index;
            }
            // the beams go last where the file names no tier for them
            table.FlashlightTier = tiers.FindIndex(t => t.Name == FlashlightsName) is >= 0 and int beams ? beams : tiers.Count;
            if (root.TryGetProperty("types", out JsonElement types) && types.ValueKind == JsonValueKind.Object)
                foreach (JsonProperty type in types.EnumerateObject())
                    if (Tier($"types: {type.Name}", type.Value) is >= 0 and int tier)
                        table._types[type.Name.TrimEnd('/')] = tier;
            table._carried = root.TryGetProperty("carried", out JsonElement carried) && Tier("carried", carried) is >= 0 and int c ? c : tiers.Count - 1;
            if (root.TryGetProperty("byRange", out JsonElement ranges) && ranges.ValueKind == JsonValueKind.Array)
                foreach (JsonElement line in ranges.EnumerateArray())
                    if (line.ValueKind == JsonValueKind.Object && line.TryGetProperty("tier", out JsonElement t) && Tier("byRange", t) is >= 0 and int tier)
                        table._byRange.Add((line.TryGetProperty("from", out JsonElement from) && from.TryGetSingle(out float f) ? f : 0f, tier));
            table._byRange.Sort((a, b) => b.From.CompareTo(a.From)); // the farthest reach first, whatever the file's order
            return table;
        }
    }
}
