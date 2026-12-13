using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// DEVIATION(DV693): the fake supplies held names and ordinary equipment, including the toolbelt dev kit.

public sealed partial class FakeServer
{
    private const string BeltPath = "/obj/item/storage/belt/utility/full", PenPath = "/obj/item/pen", CardPath = "/obj/item/card/id";

    // the fake's SlotDefs indices of the left pocket, the right pocket and the ID slot (cells 8, 9, 10)
    private static readonly int[] HotbarSlotIndices = { 6, 7, 2 };

    // tg's seven tools of /obj/item/storage/belt/utility/full (belt.dm:79), with their tg icons
    private static readonly (string Name, string Path, string Icon, string State)[] BeltTools =
    {
        ("screwdriver", "/obj/item/screwdriver", ToolsIcon, "screwdriver"),
        ("wrench", "/obj/item/wrench", ToolsIcon, "wrench"),
        ("welding tool", "/obj/item/weldingtool", ToolsIcon, "welder"),
        ("crowbar", "/obj/item/crowbar", ToolsIcon, "crowbar"),
        ("wirecutters", "/obj/item/wirecutters", ToolsIcon, "cutters"),
        ("multitool", "/obj/item/multitool", "icons/obj/devices/tool.dmi", "multitool"),
        ("cable coil", "/obj/item/stack/cable_coil", "icons/obj/stack_objects.dmi", "coil"),
    };

    private HotbarMessage _hotbarSent;

    // The kit's types exist from the join on: a tool dropped later is an entity of a type the client knows (a Delta adds no types).
    private void InitHotbar()
    {
        foreach (var tool in BeltTools)
            TypeOf(tool.Path);
        TypeOf(BeltPath);
        TypeOf(PenPath);
        TypeOf(CardPath);
    }

    private Thing NewThing(string name, string path, string icon, string state)
    {
        Thing t = new() { Id = ThingIdBase + _things.Count, Name = name, TypePath = path, TypeIndex = TypeOf(path), Icon = icon, State = state, Where = Where.Slot };
        _things.Add(t);
        return t;
    }

    // The dev command "toolbelt": the kit into the empty belt, left pocket and ID slots.
    private void GiveToolbelt(List<string> replies)
    {
        if (!InventoryOn)
        {
            replies.Add("The fake server's inventory is off (--fake-inventory).");
            return;
        }
        if (_slotItems[BeltSlot] == null)
        {
            Thing belt = NewThing("toolbelt", BeltPath, "icons/obj/clothing/belts.dmi", "utility");
            belt.IsStorage = true;
            foreach (var tool in BeltTools)
            {
                Thing t = NewThing(tool.Name, tool.Path, tool.Icon, tool.State);
                t.IsWelder = tool.Path == "/obj/item/weldingtool";
                t.Where = Where.Storage;
                t.Parent = belt;
                belt.Contents.Add(t);
            }
            _slotItems[BeltSlot] = belt;
        }
        if (_slotItems[HotbarSlotIndices[0]] == null)
            _slotItems[HotbarSlotIndices[0]] = NewThing("pen", PenPath, "icons/obj/service/bureaucracy.dmi", "pen");
        if (_slotItems[HotbarSlotIndices[2]] == null)
            _slotItems[HotbarSlotIndices[2]] = NewThing("identification card", CardPath, "icons/obj/card.dmi", "card_grey");
        replies.Add("You put on a toolbelt of seven tools; a pen and an ID card where there was room.");
    }

    private void BuildHotbar()
    {
        var named = new HotbarMessage { Bar = true, SlotKeys = true, LeftHand = _hands[0]?.Name, RightHand = _hands[1]?.Name };
        if (!named.Equals(_hotbarSent))
            _outbox.Add(Codec.Encode(_hotbarSent = named));
    }
}
