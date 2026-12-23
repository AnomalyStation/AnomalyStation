using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Play_FeedbackModels;

namespace Anomaly.Client.Shared;

// Owner: M4a P7 (client interaction). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// docs/ai/specs/interaction.md 9, D128: balloon alerts and the progress bar (the chat is the chat window's).

/// <summary>The balloon alert under the crosshair (tg's <c>balloon_alert</c>, D128): the newest text for a couple of seconds.</summary>
public sealed class BalloonModel
{
    public const double StaySeconds = 2.2;

    private string _text;
    private double _at;

    /// <summary>The <see cref="ServerText.Type"/> the host gives a balloon alert.</summary>
    public const string TextType = "balloon";

    public void Add(string plain, double now)
    {
        plain = Loc.T(plain); // the client's own lines; a server line is already translated and is no key
        if (string.IsNullOrWhiteSpace(plain))
            return;
        _text = plain;
        _at = now;
    }

    /// <summary>The text to show at <paramref name="now"/>, with its alpha; null when none.</summary>
    public string Current(double now, out float alpha)
    {
        alpha = 0;
        if (_text == null)
            return null;
        double age = now - _at;
        if (age >= StaySeconds)
            return null;
        alpha = age < StaySeconds - 0.5 ? 1f : (float)((StaySeconds - age) / 0.5);
        return _text;
    }
}

/// <summary>One timed action's progress bar (tg's <c>/datum/progressbar</c> image, in the private images).</summary>
/// <param name="ImageId">The private image's id.</param>
/// <param name="AttachedTo">The entity it hangs on (0: under the crosshair).</param>
/// <param name="Fraction">0 to 1.</param>
/// <param name="Holder">Version 27: the atom it hangs on wherever that is (an air tank on the back), 0 for none.</param>
/// <param name="HolderName">Version 27: that atom's name, or null.</param>
public readonly record struct ProgressBarInfo(long ImageId, long AttachedTo, double Fraction, long Holder = 0, string HolderName = null);

/// <summary>Reads tg's progress bars out of the replica's private images (<c>prog_bar_NN</c>, NN the percent in steps of 5).</summary>
public static class ProgressBars
{
    private const string Prefix = "prog_bar_";

    /// <summary>The fraction an icon state names ("prog_bar_45" is 0.45); false for any other state.</summary>
    public static bool TryFraction(string iconState, out double fraction)
    {
        fraction = 0;
        if (iconState == null || !iconState.StartsWith(Prefix, StringComparison.Ordinal))
            return false;
        if (!int.TryParse(iconState.AsSpan(Prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int percent))
            return false;
        fraction = Math.Clamp(percent, 0, 100) / 100.0;
        return true;
    }

    /// <summary>The progress bars among the replica's private images now, in image-id order.</summary>
    public static List<ProgressBarInfo> Of(ReplicaWorld world)
    {
        var bars = new List<ProgressBarInfo>();
        foreach (ImageEntry image in world.Images.Values.OrderBy(i => i.Id))
        {
            if (!world.TryGetAppearance(image.Appearance, out AppearanceEntry entry))
                continue;
            if (TryFraction(world.ResolveString(entry.IconState), out double fraction))
                bars.Add(new ProgressBarInfo(image.Id, image.AttachedTo, fraction, image.Holder, Loc.NameOf(world, image.Holder, image.HolderName)));
        }
        return bars;
    }

    /// <summary>
    /// What a bar is for, as its label says (the owner, 2026-10-18: a bare bar did not tell what it counted): the name of what it
    /// hangs on, with a capital ("Airlock" while welding it, "Oxygen tank" while breathing from it); "Action" when it hangs on the
    /// player's own mob (getting up, rolling on the floor, a do_after on oneself) or on nothing named.
    /// </summary>
    public static string Label(in ProgressBarInfo bar, long ownEntity)
    {
        string name = bar.HolderName?.Trim();
        if (string.IsNullOrEmpty(name) || (ownEntity != 0 && bar.Holder == ownEntity))
            return Loc.T(Tx.action);
        name = Loc.T(name);
        return char.ToUpperInvariant(name[0]) + name.Substring(1);
    }

    /// <summary>The bar's percent as drawn ("45%").</summary>
    public static string Percent(double fraction)
        => Math.Round(Math.Clamp(fraction, 0, 1) * 100).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";
}

/// <summary>One progress bar placed on the screen (<see cref="ProgressBarLayout"/>), in viewport pixels.</summary>
/// <param name="Bar">The bar's frame.</param>
/// <param name="Fraction">How full, 0 to 1.</param>
/// <param name="Label">The label over the bar's left end, or null (a bar under its item's action button needs none: the button shows the item).</param>
/// <param name="Percent">The percent over the bar's right end, or null.</param>
/// <param name="LabelBox">Where the label is drawn (its left, top, the width it may take and its height).</param>
/// <param name="PercentBox">Where the percent is drawn, right aligned in it.</param>
public readonly record struct PlacedBar(HudRect Bar, double Fraction, string Label, string Percent, HudRect LabelBox, HudRect PercentBox);

/// <summary>
/// Where the progress bars go (the owner, 2026-10-18): a bar of an item that has an action button (an air tank's volume, version 27's
/// <see cref="Protocol.ScreenEntry.ActionTarget"/>) under that button at the top left, as wide as it; every other bar in a column at the
/// top edge's middle, with its label at the left and its percent at the right on a line above it, the two never sharing pixels (the
/// label is cut to the width the percent leaves).
/// </summary>
public static class ProgressBarLayout
{
    /// <summary>A bar of the top column, in units of the HUD's text scale (k, 2 at 1080p: 200 by 28 pixels, up from 136 by 24).</summary>
    public const float Width = 100, Height = 14, Gap = 8, TextGap = 2;

    /// <summary>A bar under an action button: its height and its distance below the button and from the next bar of that button.</summary>
    public const float ItemHeight = 5, ItemGap = 2;

    /// <summary>The label's and percent's font size before the scale.</summary>
    public const float FontSize = 12;

    /// <summary>
    /// Places <paramref name="bars"/>. <paramref name="buttonOf"/> gives the screen rectangle of the action button of an item id (false when it
    /// has none on the screen); <paramref name="measure"/> the width of a text at the font size in pixels, <paramref name="lineHeight"/> the height
    /// of a line. k is the HUD's text scale, <paramref name="viewWidth"/> the screen's width.
    /// </summary>
    public static List<PlacedBar> Place(IReadOnlyList<ProgressBarInfo> bars, long ownEntity, float k, float viewWidth, float lineHeight,
        Func<long, (bool Found, HudRect Rect)> buttonOf, Func<string, float> measure)
    {
        var placed = new List<PlacedBar>(bars.Count);
        var underButton = new Dictionary<long, float>();
        float width = Width * k, height = Height * k;
        float y = 24 * k; // the column's first label line: clear of the top edge
        foreach (ProgressBarInfo bar in bars)
        {
            if (bar.Holder != 0 && bar.Holder != ownEntity && buttonOf(bar.Holder) is (true, HudRect button))
            {
                float top = underButton.TryGetValue(bar.Holder, out float next) ? next : button.Bottom + ItemGap * k;
                underButton[bar.Holder] = top + (ItemHeight + ItemGap) * k;
                var frame = new HudRect(button.Left + 2 * k, top, Math.Max(1f, button.Width - 4 * k), ItemHeight * k);
                placed.Add(new PlacedBar(frame, bar.Fraction, null, null, default, default));
                continue;
            }
            string percent = ProgressBars.Percent(bar.Fraction);
            float percentWidth = measure(percent);
            float left = (viewWidth - width) / 2f;
            var percentBox = new HudRect(left + width - percentWidth, y, percentWidth, lineHeight);
            // the label takes what the percent leaves, less a space: a long name is cut, never drawn over the digits
            float labelRoom = Math.Max(0f, width - percentWidth - 6 * k);
            string label = Fit(ProgressBars.Label(bar, ownEntity), labelRoom, measure);
            var labelBox = new HudRect(left, y, labelRoom, lineHeight);
            var frameTop = new HudRect(left, y + lineHeight + TextGap * k, width, height);
            placed.Add(new PlacedBar(frameTop, bar.Fraction, label, percent, labelBox, percentBox));
            y = frameTop.Bottom + Gap * k;
        }
        return placed;
    }

    /// <summary><paramref name="text"/> cut with an ellipsis to fit <paramref name="room"/> pixels (whole when it fits; empty when nothing does).</summary>
    public static string Fit(string text, float room, Func<string, float> measure)
    {
        if (string.IsNullOrEmpty(text) || measure(text) <= room)
            return text ?? string.Empty;
        for (int n = text.Length - 1; n > 0; n--)
        {
            string cut = text.Substring(0, n).TrimEnd() + "…";
            if (measure(cut) <= room)
                return cut;
        }
        return string.Empty;
    }
}
