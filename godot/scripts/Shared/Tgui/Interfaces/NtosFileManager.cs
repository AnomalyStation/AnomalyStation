using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_NtosFileManager;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/NtosFileManager.tsx (M9 slice E: the File Manager app).
// Engine-free (compiled into the tests too). Button.Input is an input that commits the new name. The print dialog (PrintDialog,
// :57-205) prints an image file on a format's paper or canvas: the preview shows the image, at most 200 pixels a side, over the paper
// (tg lays the image over the white paper with CSS positions; the kit draws the two side by side), and the offsets' sliders.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class NtosFileManager
{
    // tg: NtosFileManager.tsx:207
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool usbConnected = data.Truthy("usbconnected");
        IReadOnlyList<UiValue> files = data.Get("files")?.Items ?? Array.Empty<UiValue>();
        IReadOnlyList<UiValue> usbFiles = data.Get("usbfiles")?.Items ?? Array.Empty<UiValue>();
        string toPrint = c.UseState("toPrint", "");
        bool printingFromUsb = c.UseState("printingFromUsb", false);

        var content = new List<UiNode>
        {
            new UiNode(UiKind.Section) { Key = "files" }.With(FileTable(c, "files", files, usbConnected, false,
                upload: name => c.Act("PRG_copytousb", ("name", name)),
                delete: name => c.Act("PRG_deletefile", ("name", name)),
                rename: (name, newName) => c.Act("PRG_renamefile", ("name", name), ("new_name", newName)),
                toggleSilence: name => c.Act("PRG_togglesilence", ("name", name)),
                print: name => { c.SetState("toPrint", name); c.SetState("printingFromUsb", false); })),
        };
        if (usbConnected)
        {
            content.Add(new UiNode(UiKind.Section) { Key = "usb", Title = Tx.data_disk.Text }.With(FileTable(c, "usb", usbFiles, usbConnected, true,
                upload: name => c.Act("PRG_copyfromusb", ("name", name)),
                delete: name => c.Act("PRG_usbdeletefile", ("name", name)),
                rename: (name, newName) => c.Act("PRG_usbrenamefile", ("name", name), ("new_name", newName)),
                toggleSilence: null,
                print: name => { c.SetState("toPrint", name); c.SetState("printingFromUsb", true); })));
        }

        UiNode screen = new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Grow = 1, Scrollable = true }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(content)));
        UiValue printed = toPrint.Length == 0 ? null : (printingFromUsb ? usbFiles : files).FirstOrDefault(f => f.Str("name") == toPrint && f.Truthy("printable"));
        IReadOnlyList<UiValue> printTypes = data.Get("printTypes")?.Items ?? Array.Empty<UiValue>();
        if (printed != null && printTypes.Count > 0)
            screen = new UiNode(UiKind.Dimmer) { Key = "print", Fill = true }.With(screen, PrintDialog(c, printed, printTypes, printingFromUsb));
        return NtosWindow.Render(c, 575, 700, null, screen);
    }

    // tg: NtosFileManager.tsx:57  PrintDialog
    private static UiNode PrintDialog(TguiContext c, UiValue file, IReadOnlyList<UiValue> printTypes, bool fromUsb)
    {
        string name = file.Str("name");
        double imageWidth = file.Num("image_width"), imageHeight = file.Num("image_height");
        // the format whose size is nearest the image's, as tg's first sort
        UiValue nearest = printTypes.OrderBy(t => Math.Abs(t.Num("width") - imageWidth) + Math.Abs(t.Num("height") - imageHeight)).First();
        string chosen = c.UseState("printType", "");
        UiValue printType = printTypes.FirstOrDefault(t => Key(t) == chosen) ?? nearest;
        double width = printType.Num("width"), height = printType.Num("height");
        double minOffsetX = Math.Min(width - imageWidth, 0), maxOffsetX = Math.Max(width - imageWidth, 0);
        double minOffsetY = Math.Min(height - imageHeight, 0), maxOffsetY = Math.Max(height - imageHeight, 0);
        double offsetX = Math.Clamp(c.UseState("offsetX", 0.0), minOffsetX, maxOffsetX);
        double offsetY = Math.Clamp(c.UseState("offsetY", 0.0), minOffsetY, maxOffsetY);
        double pixelRatio = 200 / Math.Max(Math.Max(width, imageWidth), Math.Max(Math.Max(height, imageHeight), 1));

        void Close()
        {
            c.SetState("toPrint", "");
            c.SetState("printingFromUsb", false);
            c.SetState("printType", "");
            c.SetState("offsetX", 0.0);
            c.SetState("offsetY", 0.0);
        }

        var formats = printTypes.Select(t => new UiNode(UiKind.StackItem) { Key = "format:" + Key(t) }.With(new UiNode(UiKind.Button)
        {
            Text = t.Str("displayText"),
            Selected = Key(t) == Key(printType),
            OnClick = () => c.SetState("printType", Key(t)),
        }));
        bool imageWider = imageWidth > width, imageTaller = imageHeight > height;
        var preview = new UiNode(UiKind.Stack) { Key = "preview", Align = "center", Justify = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "image" }.With(new UiNode(UiKind.Box)
            {
                Key = "image",
                DmIcon = file.Str("image_ref"),
                DmIconState = "",
                Width = Math.Round(imageWidth * pixelRatio) + "px",
                Height = Math.Round(imageHeight * pixelRatio) + "px",
            }),
            new UiNode(UiKind.StackItem) { Key = "paper" }.With(new UiNode(UiKind.Box)
            {
                Key = "paper",
                Background = "white",
                Width = Math.Round(width * pixelRatio) + "px",
                Height = Math.Round(height * pixelRatio) + "px",
            }));
        return new UiNode(UiKind.Section) { Key = "dialog", Title = Tx.print.Text, Background = "primary" }.With(new UiNode(UiKind.Stack) { Fill = true, Justify = "space-between" }.With(
            new UiNode(UiKind.StackItem) { Key = "formats" }.With(new UiNode(UiKind.Section) { Title = Tx.formats.Text }.With(
                new UiNode(UiKind.Stack) { Vertical = true }.With(formats))),
            new UiNode(UiKind.StackItem) { Key = "settings", Grow = 1 }.With(new UiNode(UiKind.Stack) { Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "preview", Grow = 1, Align = "center" }.With(preview),
                new UiNode(UiKind.StackItem) { Key = "offsets" }.With(new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Key = "x", Label = Tx.x_offset.Text }.With(new UiNode(UiKind.Slider)
                    {
                        Key = "offsetX",
                        MinValue = imageWider ? -maxOffsetX : minOffsetX,
                        MaxValue = imageWider ? -minOffsetX : maxOffsetX,
                        Value = imageWider ? -offsetX : offsetX,
                        OnChange = value => c.SetState("offsetX", imageWider ? -value : value),
                    }),
                    new UiNode(UiKind.LabeledItem) { Key = "y", Label = Tx.y_offset.Text }.With(new UiNode(UiKind.Slider)
                    {
                        Key = "offsetY",
                        MinValue = imageTaller ? -maxOffsetY : minOffsetY,
                        MaxValue = imageTaller ? -minOffsetY : maxOffsetY,
                        Value = imageTaller ? -offsetY : offsetY,
                        OnChange = value => c.SetState("offsetY", imageTaller ? -value : value),
                    }))),
                new UiNode(UiKind.StackItem) { Key = "buttons" }.With(new UiNode(UiKind.Stack) { Justify = "end" }.With(
                    new UiNode(UiKind.StackItem) { Key = "print" }.With(new UiNode(UiKind.Button)
                    {
                        Text = Tx.print.Text,
                        OnClick = () =>
                        {
                            c.Act(fromUsb ? "PRG_usbprint" : "PRG_print", ("name", name), ("width", width), ("height", height), ("typepath", printType.Str("typepath")),
                                ("offsetX", offsetX), ("offsetY", offsetY));
                            Close();
                        },
                    }),
                    new UiNode(UiKind.StackItem) { Key = "cancel" }.With(new UiNode(UiKind.Button) { Text = Tx.cancel.Text, OnClick = Close })))))));
    }

    private static string Key(UiValue printType) => printType.Str("typepath") + ":" + TguiFormat.JsNumber(printType.Num("width")) + "x" + TguiFormat.JsNumber(printType.Num("height"));

    // tg: NtosFileManager.tsx:298  FileTable
    private static UiNode FileTable(TguiContext c, string table, IReadOnlyList<UiValue> files, bool usbConnected, bool usbMode,
        Action<string> upload, Action<string> delete, Action<string, string> rename, Action<string> toggleSilence, Action<string> print)
    {
        var rows = new List<UiNode>
        {
            new UiNode(UiKind.TableRow) { Key = "head" }.With(
                new UiNode(UiKind.TableCell) { Bold = true, Text = Tx.file.Text },
                new UiNode(UiKind.TableCell) { Bold = true, Text = Tx.type.Text },
                new UiNode(UiKind.TableCell) { Bold = true, Text = Tx.size.Text }),
        };
        foreach (UiValue file in files)
        {
            string name = file.Str("name");
            bool undeletable = file.Truthy("undeletable");
            var buttons = new List<UiNode>();
            if (file.Truthy("alert_able"))
            {
                bool silenced = file.Truthy("alert_silenced");
                buttons.Add(new UiNode(UiKind.Button) { Key = "silence", Icon = silenced ? "bell-slash" : "bell", Color = silenced ? "red" : "default", Tooltip = silenced ? Tx.unmute_alerts.Text : Tx.mute_alerts.Text, OnClick = () => toggleSilence?.Invoke(name) });
            }
            if (!undeletable)
            {
                buttons.Add(c.ButtonConfirm(table + ":delete:" + name, new UiNode(UiKind.Button) { Icon = "trash", Tooltip = Tx.delete.Text, OnClick = () => delete(name) }));
                if (usbConnected)
                    buttons.Add(new UiNode(UiKind.Button) { Key = "transfer", Icon = usbMode ? "download" : "upload", Tooltip = usbMode ? Tx.download.Text : Tx.upload.Text, OnClick = () => upload(name) });
            }
            if (file.Truthy("printable"))
                buttons.Add(new UiNode(UiKind.Button) { Key = "print", Icon = "print", Tooltip = Tx.print.Text, OnClick = () => print(name) });
            rows.Add(new UiNode(UiKind.TableRow) { Key = "file:" + name, Candystripe = true }.With(
                new UiNode(UiKind.TableCell).With(!undeletable
                    ? new UiNode(UiKind.Input) { Key = "rename", Fluid = true, TextValue = name, OnCommit = v => rename(name, v) }
                    : new UiNode(UiKind.Box) { Key = "name", Text = name }),
                new UiNode(UiKind.TableCell) { Text = file.Str("type") },
                new UiNode(UiKind.TableCell) { Text = TguiFormat.JsNumber(file.Num("size")) },
                new UiNode(UiKind.TableCell).With(buttons)));
        }
        return new UiNode(UiKind.Table).With(rows);
    }
}
