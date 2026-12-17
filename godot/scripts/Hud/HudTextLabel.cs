using Godot;
using Anomaly.Client.Shared;

namespace Anomaly.Client.Hud;

/// <summary>
/// A short line of the HUD's own text (the cursor mode hint) in the HUD text font, white over a black outline. It draws itself through
/// <see cref="MenuStyle"/>: a label's outline vanishes on the HUD's whole-pixel pixel faces.
/// </summary>
public sealed partial class HudTextLabel : Control
{
    private string _text = "";
    private int _size = 16;

    public HudTextLabel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest; // HUD text is drawn 1:1 (MenuStyle): its pixel faces' whole-step scaling stays sharp
    }

    public string Text
    {
        get => _text;
        set => Set(value ?? "", _size);
    }

    /// <summary>The text size asked for, in screen pixels (a pixel face snaps it, <see cref="MenuStyle.HudPixels"/>).</summary>
    public int FontSize
    {
        get => _size;
        set => Set(_text, value);
    }

    private int Outline => Mathf.Max(1, Mathf.RoundToInt(_size / 4f));

    private void Set(string text, int size)
    {
        (_text, _size) = (text, size);
        Font font = MenuStyle.FontOf(FontRole.HudText);
        int pixels = MenuStyle.HudPixels(FontRole.HudText, _size);
        CustomMinimumSize = font.GetStringSize(_text, HorizontalAlignment.Left, -1, pixels) + Vector2.One * 2 * Outline;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Font font = MenuStyle.FontOf(FontRole.HudText);
        int pixels = MenuStyle.HudPixels(FontRole.HudText, _size);
        var at = new Vector2((Size.X - font.GetStringSize(_text, HorizontalAlignment.Left, -1, pixels).X) / 2f, Outline + font.GetAscent(pixels)).Round();
        MenuStyle.DrawOutline(this, font, at, _text, HorizontalAlignment.Left, -1, pixels, 2 * Outline, Colors.Black);
        MenuStyle.DrawText(this, font, at, _text, HorizontalAlignment.Left, -1, pixels, Colors.White);
    }
}
