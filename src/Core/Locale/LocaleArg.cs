namespace Anomaly.Core.Locale;

/// <summary>One argument of a translated message.</summary>
public struct LocaleArg
{
    /// <summary>The argument's text: an English name, a number as English shows it, or any text (already translated or not).</summary>
    public string Text;
    /// <summary>The number behind <see cref="Text"/>, when it is one; a plural form is chosen by it.</summary>
    public double? Number;
    /// <summary>The gender the game gives the thing named (a mob's own gender), used when the language has no gender for the name.</summary>
    public string Gender;
    /// <summary>True for text that is shown as it is and never looked up: what a player wrote, or text already translated.</summary>
    public bool Raw;
    /// <summary>The entry of the name in the language, when it is known; null: it is found by <see cref="Text"/>.</summary>
    public (string Group, string Name)? Entry;

    public LocaleArg(string text, double? number = null, string gender = null) { Text = text; Number = number; Gender = gender; }
}
