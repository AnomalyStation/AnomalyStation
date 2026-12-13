using System.Linq;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary>
/// DEVIATION(DV809): the compact container view (<see cref="ContainerView.Compact"/>): one opened container's panel of the inventory's storage column
/// (<see cref="StorageColumn.Compact"/>), drawn and picked as the column's, over the hands' row with the world in view around it. Engine-free: no
/// Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
/// </summary>
public static class CompactContainer
{
    /// <summary>
    /// Where the view may stand on <paramref name="metrics"/>: as wide as the hands' row <paramref name="hands"/> with both boxes at the active size
    /// and over it, a panel gap above the largest place its hint strip can take (<see cref="LiveHud.HintSpan"/>), up to a panel gap under the
    /// crosshair drawn now (<paramref name="crosshairReach"/> round the screen's middle, <see cref="KeyChips.SightReach"/>), and ending left of
    /// every alert chip shown now (<paramref name="chips"/>) beside it, as the prompts do (<see cref="LiveHud.LeftOfAlerts"/>). The panel stands on
    /// its bottom and is only as tall as it needs; HudLayer lays it out each frame, so a change of the crosshair, the chips or the window moves it.
    /// </summary>
    public static HudRect Bounds(in HudMetrics metrics, in HandsLayout hands, float crosshairReach, IReadOnlyList<HudRect> chips)
    {
        HudRect span = LiveHud.HintSpan(metrics, hands);
        float gap = MathF.Round(UiTokens.StoragePanelGap * UiTokens.Unit(metrics)), bottom = span.Top - gap;
        float top = MathF.Ceiling(metrics.Height / 2f + crosshairReach) + gap, right = span.Right;
        foreach (HudRect chip in chips)
            if (chip.Top < bottom && top < chip.Bottom)
                right = Math.Min(right, MathF.Floor(chip.Left - UiTokens.DollPanelGap * UiTokens.Unit(metrics)));
        return new HudRect(span.Left, top, Math.Max(0f, right - span.Left), Math.Max(0f, bottom - top));
    }

    /// <summary>
    /// Whether a container opened (<paramref name="storage"/>: held, worn or another) shows in the view: with the option <paramref name="view"/> on
    /// Compact, on the human HUD, while the inventory is not open, the screen has <paramref name="room"/> for it (<see cref="StorageColumn.CompactRoom"/>)
    /// and the storage has a panel in the current session. The normal inventory handles every other opening.
    /// </summary>
    public static bool Opens(ContainerView view, long storage, bool inventoryShown, bool humanHud, bool room,
        IReadOnlyList<CarriedStorage> storages, HotbarModel bar)
        => view == ContainerView.Compact && storage != 0 && !inventoryShown && humanHud && room && HasPanel(storages, bar, storage);

    /// <summary>
    /// Every carried storage whose contents tg shows has a full panel, including the worn belt.
    /// Read from the session's models as they are now, not from the HUD's last frame, so a container listed this frame counts.
    /// </summary>
    public static bool HasPanel(IReadOnlyList<CarriedStorage> storages, HotbarModel bar, long storage)
        => storage != 0 && StorageColumn.Panels(storages).Exists(p => p.Storage == storage);

    /// <summary>
    /// The storage the view keeps open (<paramref name="storage"/>, 0 for none): while it has a panel among this frame's <paramref name="panels"/> on
    /// the human HUD, whatever the cursor and the inventory do; it closes when tg's listing drops it (no longer carried, the other container out of
    /// reach or closed by tg, its contents hidden), on Esc, or when another container replaces it.
    /// </summary>
    public static long Kept(long storage, IReadOnlyList<StoragePanel> panels, bool humanHud)
        => humanHud && storage != 0 && panels.Any(p => p.Storage == storage) ? storage : 0;

    /// <summary>Whether the kept view is drawn this frame: not under the open inventory, which shows the same panel in its column.</summary>
    public static bool Shown(long kept, bool inventoryOpen) => kept != 0 && !inventoryOpen;
}

/// <summary>How to present one native storage window. Close names the server's screen button, never the storage entity.</summary>
public readonly record struct StorageWindowChange(long Open = 0, long Dismiss = 0, long Close = 0)
{
    public void SendClose(PlaySession session)
    {
        if (Close != 0)
            session.Click(new ClickTarget(TargetKind.Screen, Close, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None);
    }
}

/// <summary>
/// DEVIATION(DV1093): a held container opened with SS14 faithful's use-in-hand keys keeps tg's viewer until the actual view closes.
/// Only Z can toggle a view Z opened. A storage is always listed while carried, even before the server accepts an open.
/// </summary>
public sealed class HeldStorageView
{
    private long _requested, _discard; // storage awaiting a first window and storage whose late replies should close unseen
    private long _panel, _button; // storage behind the view and the last native close button handled
    private double _until;
    private bool _requestedByZ, _ownsView, _toggle, _openedEmpty;

    public static bool Enabled(PlayOptions options, bool humanHud)
        => humanHud && options.ControlPreset == ControlPreset.Ss14 && options.UseInHandOnSelf;

    /// <summary>A panel opened here, as opposed to a panel already in the player's inventory.</summary>
    public long Owned => _ownsView ? _panel : 0;

    /// <summary>DV1093: only transfer ownership if removing Compact opens the inventory. Keep watching the native window either way.</summary>
    public bool TransferCompact(long compact, bool inventoryShown)
    {
        if (compact == 0 || compact != Owned)
            return false;
        _ownsView = !inventoryShown;
        return _ownsView;
    }

    /// <summary>A refresh after the last item leaves has no item IDs. Keep the same held view unless another container opened.</summary>
    public long EmptyTarget(StoragesModel storages, long actedOn)
    {
        if (_panel == 0 || Hand(storages, _panel)?.Items.Count != 0)
            return actedOn;
        if (storages.At(StoragePlace.Other) != null)
            return 0;
        foreach (CarriedStorage storage in storages.Storages)
            if (storage.Entity == actedOn && storage.Items.Count == 0)
                return actedOn;
        return _panel;
    }

    private static CarriedStorage Hand(StoragesModel storages, long item)
    {
        for (int i = 0; i < storages.Storages.Count; i++)
        {
            var storage = storages.Storages[i];
            if (storage.Entity == item && storage.Place == StoragePlace.Hand && !storage.Hidden && !storage.Locked)
                return storage;
        }
        return null;
    }

    /// <summary>DV723 with the fill-ins on. The server decides the first use, including a box that may fold.</summary>
    public StorageWindowChange Use(PlaySession session, long held, bool alternate, bool humanHud, bool inventory, long compact, double now)
    {
        if (Enabled(session.Options, humanHud))
        {
            if (TryUse(session.Storages, held, alternate, inventory, compact, now, out var change))
                return change;
        }
        else
            Clicked(held);
        session.RunVerb(alternate ? PlayOptions.AltUseHeldVerb : PlayOptions.UseHeldVerb);
        return default;
    }

    internal bool TryUse(StoragesModel storages, long held, bool alternate, bool inventory, long compact, double now, out StorageWindowChange change)
    {
        change = default;
        if (Hand(storages, held) is not { } storage)
            return false;

        // The box may have emptied since Z opened it. Let tg decide whether to fold it.
        if (!alternate && _toggle && _panel == held && _ownsView && (inventory ? compact != held : compact == held)
            && (storage.Items.Count != 0 || _openedEmpty))
        {
            change = new(Dismiss: held, Close: _button);
            _discard = held; // a contents refresh may already have replaced the button in flight
            _panel = 0;
            return true;
        }

        if (_requested == held && now < _until && !alternate && _requestedByZ && storage.Items.Count != 0)
        {
            // Two taps before the answer cancel the panel. Still deliver native uses (a quick-empty bag, for example)
            // until a real storage window proves this item opens. A third tap restores the opening.
            _discard = _discard == held ? 0 : held;
            return false;
        }
        if (_requested != 0 && _requested != held)
            _discard = _requested;
        if (_discard == held)
            _discard = 0;
        _requested = held;
        _requestedByZ = !alternate;
        _until = now + InventoryRules.ActedOnSeconds;
        return false;
    }

    /// <summary>Discard the answer to a use that is still in flight. A later explicit use can request the same item again.</summary>
    public void CancelRequest()
    {
        if (_requested != 0)
            _discard = _requested;
        _requested = 0;
    }

    /// <summary>After a direct click on the storage, a window for it belongs to that click.</summary>
    public void Clicked(long item)
    {
        if (_requested == item)
            _requested = 0;
        if (_discard == item)
            _discard = 0;
    }

    /// <summary>Respond once per close button. A contents refresh can replace the button without closing the view.</summary>
    public StorageWindowChange Update(StoragesModel storages, long held, bool enabled, bool inventory, long compact,
        long listed, long close, double now)
    {
        if (_requested != 0 && (!enabled || _requested != held || now >= _until || Hand(storages, held) == null))
            CancelRequest();

        long dismiss = 0;
        if (_panel != 0)
        {
            if (held != _panel)
                _toggle = false;
            bool shown = inventory || compact == _panel;
            bool same = close != 0 && (close == _button || listed == _panel);
            if (same && enabled && shown && Hand(storages, _panel) is { } storage)
            {
                if (_requested == _panel && _button != close)
                {
                    _toggle |= _requestedByZ;
                    _openedEmpty = storage.Items.Count == 0;
                    _requested = 0;
                }
                _button = close;
                return default;
            }
            if (shown && _ownsView)
                dismiss = _panel;
            if (same)
            {
                _discard = _panel;
                _panel = 0;
                _button = close;
                return new(Dismiss: dismiss, Close: close);
            }
            _panel = 0;
        }

        if (close == 0 && _button != 0)
        {
            _button = 0;
            if (_discard != _requested)
                _discard = 0;
        }
        if (close == 0 || close == _button)
            return new(Dismiss: dismiss);

        // A drop can turn the late answer into an "other" window before the client sees it.
        if (listed == 0 && (_discard == 0 || storages.At(StoragePlace.Other)?.Entity != _discard))
            return new(Dismiss: dismiss);
        _button = close;
        if (listed == 0 || _discard == listed)
        {
            if (_requested == listed)
                _requested = 0;
            return new(Dismiss: dismiss, Close: close);
        }
        if (_requested != listed)
            return new(Open: listed, Dismiss: dismiss, Close: close); // DV696: ordinary listed openings close tg's window immediately

        _requested = 0;
        _panel = listed;
        _toggle = _requestedByZ;
        _openedEmpty = Hand(storages, listed).Items.Count == 0;
        bool replacingInventory = dismiss != 0 && compact != dismiss;
        _ownsView = (!inventory || replacingInventory) && compact != listed;
        return new(Open: _ownsView ? listed : 0, Dismiss: dismiss);
    }
}
