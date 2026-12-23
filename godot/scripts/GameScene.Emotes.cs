using Godot;
using Anomaly.Client.Hud;
using Anomaly.Client.Shared;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_GameScene_Emotes;

namespace Anomaly.Client;

// M9 slice B (protocol version 39, D256, docs/ai/specs/chat.md 5): the emote wheel on J, drawn by the radial's view (Hud/Radial) from
// Shared/Play/EmoteWheel. A pick sends tg's emote keybinding (PlaySession.Emote); "More..." the hidden verb that opens tg's emote panel.
// The chat channel wheel on Shift+T is the same wheel with the chat's channels: a pick opens the chat's input on it.
public partial class GameScene
{
    private readonly EmoteWheel _emoteWheel = new();
    private Radial _emoteRadial;
    private string _wheelKey; // the physical key that opened the wheel: its release ends the hold, whatever modifier was let go first
    private IReadOnlyList<ChannelChoice> _wheelChannels;

    private void BuildEmoteWheel(CanvasLayer ui)
    {
        _emoteRadial = new Radial();
        ui.AddChild(_emoteRadial);
        _emoteRadial.Bind(_emoteWheel.Model);
    }

    private void UpdateEmoteWheel(double now)
    {
        if (_emoteRadial == null)
            return;
        _emoteWheel.Update(now);
        if (_emoteWheel.IsOpen && _mouse.CursorMode)
        {
            // cursor mode: the pointer aims from the screen's centre, as for the server's radial
            Vector2 pointer = GetViewport().GetMousePosition() - HudLayer.ViewCentre(GetViewport()); // DV786
            _emoteWheel.Model.AimAt(pointer.X, pointer.Y);
        }
        (_emoteRadial.UiScale, _emoteRadial.WheelSize) = (_options.UiScale, _options.RadialScale); // ui-overhaul.md 18
        _emoteRadial.Opacity = _options.RadialOpacity;
        _emoteRadial.Refresh();
    }

    // A wheel's key went down: it opens (a second press closes the wheel a tap left open).
    private bool OnEmoteWheelKey(PlayAction? action)
    {
        bool channels = action == PlayAction.ChannelWheel;
        if (!channels && action != PlayAction.EmoteWheel || channels && _chatWindow == null)
            return false;
        _wheelKey = _pressKey;
        if (_emoteWheel.Sticky)
            _emoteWheel.Close();
        else
        {
            _wheelChannels = channels ? _chatInput.Choices() : null;
            _emoteRadial.Title = channels ? Tx.chat_channel.Text : Tx.emote.Text;
            _emoteWheel.Press(App.NowSeconds, channels ? EmoteWheel.Channels(_wheelChannels) : null);
        }
        GetViewport().SetInputAsHandled();
        return true;
    }

    // The wheel's key went up: the segment aimed at is sent; a tap leaves the wheel open.
    private void OnEmoteWheelKeyUp(InputEventKey key)
    {
        if (_wheelKey != key.PhysicalKeycode.ToString())
            return;
        _wheelKey = null;
        if (_emoteWheel.Release(App.NowSeconds) is RadialEntry entry)
            PickFromWheel(entry);
    }

    // A mouse button while the wheel is open is the wheel's: a left click picks when it waits after a tap, another button closes it.
    private bool OnEmoteWheelMouse(InputEventMouseButton button)
    {
        if (!_emoteWheel.IsOpen)
            return false;
        if (button.Pressed && _emoteWheel.Sticky)
        {
            if (button.ButtonIndex != MouseButton.Left)
                _emoteWheel.Close();
            else if (_emoteWheel.Click() is RadialEntry entry)
                PickFromWheel(entry);
        }
        return true;
    }

    private void PickFromWheel(in RadialEntry entry)
    {
        if (entry.Kind == RadialKind.ChatChannel)
            _chatWindow.FocusChannel(_wheelChannels[entry.Element]);
        else if (entry.Kind == RadialKind.EmotePanel)
            _session.Keybinding(KeybindingCode.VerbEmotePanel);
        else if (EmoteWheel.KeyOf(entry) is string key)
            _session.Emote(key);
    }
}
