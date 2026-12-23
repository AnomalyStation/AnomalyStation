using Anomaly.Client.Shared;
using Godot;

namespace Anomaly.Client;

/// <summary>
/// Godot's translation of the language in use: every control translates its text through the engine's translation
/// server, which asks this object, which looks the English text up in <see cref="Loc"/>. So labels, buttons, tabs,
/// tooltips and list items are translated where they are drawn, with no change at the places that set them, and
/// their <c>Text</c> stays English for the code that reads it back.
/// </summary>
public sealed partial class LocaleTranslation : Translation
{
    private static readonly StringName None = new("");

    public override StringName _GetMessage(StringName srcMessage, StringName context)
    {
        string found = Loc.Find(srcMessage);
        return found == null ? None : found;
    }

    public override StringName _GetPluralMessage(StringName srcMessage, StringName srcPluralMessage, int n, StringName context) =>
        _GetMessage(srcMessage, context);
}
