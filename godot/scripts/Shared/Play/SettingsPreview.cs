using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Play_SettingsPreview;

namespace Anomaly.Client.Shared;

/// <summary>Local Settings examples (DV1098). No reference to a live chat, connection, or player preference store.</summary>
internal sealed class SettingsPreview
{
    public static readonly int[] Heights = { 720, 900, 1080, 1440, 2160 };
    public int Height { get; set; } = 1080;
    public int Width => Height * 16 / 9;
    public bool Compare125 { get; set; }
    public int Zoom { get; private set; } = 200;

    public void StepZoom(int direction) => Zoom = MinimapLayout.Zoom(Zoom, direction);

    /// <summary>Fit the entire chosen resolution inside either monitor. Drawing and picking use this same transform.</summary>
    public HudRect Fit(float width, float height)
    {
        float scale = Math.Max(0, Math.Min(width / Width, height / Height));
        float w = Width * scale, h = Height * scale;
        return new HudRect((width - w) / 2, (height - h) / 2, w, h);
    }

    // The toolbar and caption are outside the monitor. Only the samples below it can scroll.
    public static float MonitorHeight(float width, float available)
    {
        float samples = Math.Min(280, available * 0.30f);
        return Math.Max(0, MathF.Floor(Math.Min(width * 9 / 16, available - samples)));
    }

    // Use the two groups' themed minimums after shortening their captions. Never sacrifice a view control.
    public static (HudRect Choices, HudRect View) Toolbar(float width, float choicesWidth, float choicesHeight,
        float viewWidth, float viewHeight)
    {
        const float gap = 4;
        if (choicesWidth + gap + viewWidth > width)
            return (new HudRect(0, 0, width, choicesHeight), new HudRect(0, choicesHeight + gap, width, viewHeight));
        float height = Math.Max(choicesHeight, viewHeight);
        return (new HudRect(0, 0, width - viewWidth - gap, height), new HudRect(width - viewWidth, 0, viewWidth, height));
    }

    // Trying the headset can temporarily reveal the bag, even when the HUD preference is off.
    private bool _tryHeadset;
    public bool WornOpen { get; private set; }

    public bool BagShown(HudOptions hud) => hud.WornTabShown || _tryHeadset;

    public void TryHeadset() => _tryHeadset = WornOpen = true;

    public void ToggleBag()
    {
        _tryHeadset = false;
        WornOpen = !WornOpen;
    }

    public void OptionsChanged(HudOptions hud)
    {
        _tryHeadset = false;
        WornOpen &= hud.WornTabShown;
    }

    public HudSizeReadout Measurements(PlayOptions options)
    {
        if (!Compare125)
            return HudSizeReadout.For(options, Height);

        // Estimate the shipped 1.25 defaults before fitting, keeping the layout and bindings constant.
        float scale = Height / 1080f, capped = Math.Min(1f, scale);
        bool dock = options.Hud.Layout == HudLayoutKind.Docked;
        float chat = !dock ? 18 * capped : options.Hud.FloatChat ? 13 * scale : 16 * scale * 1.5f / 1.25f;
        return new HudSizeReadout(Round(48 * 1.5f * 1.4f * capped), Round(48 * 1.5f * 1.25f * capped),
            Round(dock ? 360 * scale : 200 * capped), Round(chat));
    }

    public static int Round(float pixels) => Math.Max(1, (int)MathF.Round(pixels, MidpointRounding.AwayFromZero));

    // Reuse the chat picker with a private department filter and no outgoing destination.
    public static readonly (string Prefix, string Name)[] Captain =
    {
        (":c ", Tx.command.Text), (":s ", Tx.security.Text), (":e ", Tx.engineering.Text), (":n ", Tx.science.Text),
        (":m ", Tx.medical.Text), (":u ", Tx.supply.Text), (":v ", Tx.service.Text),
    };
    private readonly ChatInputModel _chat = new(_ => { });
    public bool Loud { get; set; }

    public SettingsPreview()
    {
        _chat.SetRadioPrefixes(Captain.Select(c => c.Prefix).ToArray());
        _chat.SetChannel(SayChannels.Radio);
    }

    public bool RadioOn(string prefix) => _chat.RadioPrefixes.Contains(prefix);
    public bool InCycle(string prefix) => _chat.Departments.Includes(prefix);

    public void SetRadio(string prefix, bool on) => _chat.SetRadioPrefixes(Captain.Select(c => c.Prefix)
        .Where(p => p == prefix ? on : RadioOn(p)).ToArray());

    public void SetCycle(string prefix, bool included)
    {
        _chat.Departments.SetIncluded(prefix, included);
        if (!included && _chat.Prefix == prefix)
            _chat.SetChannel(SayChannels.Radio);
    }

    public void NextChannel() => _chat.IncrementChannel();

    public string Channel => Captain.FirstOrDefault(c => c.Prefix == _chat.Prefix).Name ?? _chat.Channel;
}

/// <summary>Art references are resolved through the same converted sheets and hand corrections as the play HUD.</summary>
internal readonly record struct PreviewSprite(string Sheet, string State, int Direction = 0)
{
    public static PreviewSprite For(string state, UiTheme theme) => state switch
    {
        "blink" or "repulse" => new("icons/mob/actions/actions_spells.dmi", state),
        "jetboot" => new("icons/mob/actions/actions_items.dmi", state),
        "gauze_3" => new("icons/obj/medical/stack_medical.dmi", state),
        "com_headset" => new("icons/obj/clothing/headsets.dmi", state),
        "flashlight" => new("icons/obj/lighting.dmi", state, 2), // East in DMI order (DV1095).
        "head0" or "chest0" or "l_arm0" or "r_arm0" or "l_leg0" or "r_leg0" or "health0" or "mood5" or "stamina_full"
            => new("icons/hud/screen_gen.dmi", state),
        _ => new(HudArt.SheetFor("icons/hud/screen_midnight.dmi", theme), state),
    };
}

/// <summary>The same bounds draw the example and answer its hover and menu requests.</summary>
internal readonly record struct PreviewCell(string Id, string Name, HudRect Box, string[] Layers,
    string Binding = null, string Text = null, bool Inspect = false)
{
    public string Hint => Name + (Binding == null ? "" : " · " + Binding);
    public string KeyLabel(bool show) => !show || Binding is null or "" or "Unbound" || Id is "prev" or "next" ? null : Binding;
    public bool Headset => Id == "ears";
    public bool Half => Box.Height < Box.Width * 0.75f;
}
