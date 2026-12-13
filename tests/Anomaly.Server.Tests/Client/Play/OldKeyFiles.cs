using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>Options files in the form older versions wrote, with every row of each saved layout.</summary>
internal static class OldKeyFiles
{
    private static readonly (ControlPreset Preset, string Prefix)[] Layouts =
    {
        (ControlPreset.Default, "bind."), (ControlPreset.ClassicTg, "classic_tg_bind."), (ControlPreset.Ss14, "ss14_bind."),
    };

    public static string PrefixOf(ControlPreset preset) => Layouts.Single(l => l.Preset == preset).Prefix;

    public static bool IsBindingLine(string line) => Layouts.Any(l => line.StartsWith(l.Prefix, StringComparison.Ordinal));

    public static Dictionary<string, string> KeysById(KeyBindings keys) =>
        KeyBindings.AllActions.ToDictionary(KeyBindings.IdOf, action => string.Join(',', keys.KeysOf(action)));

    /// <summary>Collects each requested layout (all three by default) and restores the active preset.</summary>
    public static Dictionary<ControlPreset, Dictionary<string, string>> LayoutsOf(PlayOptions options, params ControlPreset[] presets)
    {
        ControlPreset inUse = options.ControlPreset;
        var all = new Dictionary<ControlPreset, Dictionary<string, string>>();
        foreach (ControlPreset preset in presets.Length > 0 ? presets : Layouts.Select(l => l.Preset))
        {
            options.LoadControlPreset(preset);
            all[preset] = KeysById(options.Bindings);
        }
        options.LoadControlPreset(inUse);
        return all;
    }

    /// <summary>Replaces the key lines with complete layouts for the requested presets.</summary>
    public static string Of(PlayOptions options, params ControlPreset[] presets)
    {
        var sb = new StringBuilder();
        foreach (string line in options.ToText().Split('\n'))
            if (line.Length > 0 && !IsBindingLine(line))
                sb.Append(line).Append('\n');
        foreach (KeyValuePair<ControlPreset, Dictionary<string, string>> layout in LayoutsOf(options, presets))
            foreach (KeyValuePair<string, string> row in layout.Value)
                sb.Append(PrefixOf(layout.Key)).Append(row.Key).Append('=').Append(row.Value).Append('\n');
        return sb.ToString();
    }
}
