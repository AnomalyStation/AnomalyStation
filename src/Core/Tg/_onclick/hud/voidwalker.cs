// Translated from tgstation (snapshot 1d99bd7f): code/_onclick/hud/voidwalker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the voidwalker's HUD, the dextrous HUD in its own style with the resist and combat buttons, the space camouflage
// toggle and the nebula vomit tracker. The var block is generated.

// tg: code/_onclick/hud/voidwalker.dm:1
public partial class datum_hud_dextrous_voidwalker : datum_hud_dextrous
{
    // tg: code/_onclick/hud/voidwalker.dm:5
    public override async DmTask initialize_screen_objects()
    {
        await base.initialize_screen_objects();
        var floor_change = screen_objects[HUD_MOB_FLOOR_CHANGER] as atom_movable_screen;
        floor_change.icon = ui_style;
        floor_change.screen_loc = ui_below_throw;

        await add_screen_object(typeof(atom_movable_screen_resist), HUD_MOB_RESIST, HUD_GROUP_HOTKEYS, ui_style, ui_voidwalker_left_of_hands);
        await add_screen_object(typeof(atom_movable_screen_combattoggle_flashy_voidwalker), HUD_MOB_INTENTS, HUD_GROUP_INFO, ui_style);
        await add_screen_object(typeof(atom_movable_screen_space_camo), HUD_VOIDWALKER_SPACE_CAMO);
        await add_screen_object(typeof(atom_movable_screen_vomit_jump), HUD_VOIDWALKER_VOID_JUMP);
    }
}
