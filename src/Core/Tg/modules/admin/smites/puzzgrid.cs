// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/smites/puzzgrid.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/admin/verbs/../smites/puzzgrid.dm:1  ADMIN_VERB(validate_puzzgrids, R_DEBUG, "Validate Puzzgrid Config", ...)
public partial class datum_admin_verb_validate_puzzgrids : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        float line_number = 0;

        foreach (object line in Dm.each(world.file2list(Dm.text("[]/puzzgrids.txt", config.directory))))
        {
            line_number += 1;

            if (Dm.str(line).Length == 0)
                continue;

            object line_json_decoded = safe_json_decode(line);
            if (line_json_decoded == null)
            {
                to_chat(user, span_warning(Dm.text("Line [] in puzzgrids.txt is not a JSON: []", line_number, line)));
                continue;
            }

            datum_puzzgrid puzzgrid = Dm.@new<datum_puzzgrid>();
            object populate_result = puzzgrid.populate(line_json_decoded as DmList);

            if (!Dm.eq(populate_result, TRUE))
                to_chat(user, span_warning(Dm.text("Line [] in puzzgrids.txt is not formatted correctly: []", line_number, populate_result)));
        }

        to_chat(user, span_notice("Validated. If you did not see any errors, you're in the clear."));
        await DmTask.CompletedTask;
    }
}

/// Turns the user into a puzzgrid
// tg: code/modules/admin/smites/puzzgrid.dm:1
public partial class datum_smite_puzzgrid : datum_smite
{
    // tg: code/modules/admin/smites/puzzgrid.dm:8
    public override async DmTask<object> configure(client user = null)
    {
        object timer = await tgui_input_number(user, "How long should other people have to solve the grid? 0 gives infinite time.", "Puzzgrid", @default: 0);
        if (timer == null)
            return FALSE;

        object gib_on_loss = Dm.eq(await tgui_alert(user, "What should happen to them when they lose?", "Puzzgrid", Dm.list("Gib", "New puzzle")), "Gib") ? TRUE : FALSE;

        this.gib_on_loss = gib_on_loss;
        this.timer = Dm.eq(timer, 0) ? null : Dm.num(timer) * SECONDS;

        return TRUE;
    }

    // tg: code/modules/admin/smites/puzzgrid.dm:21
    public override async DmTask effect(client user = null, mob_living target = null)
    {
        await base.effect(user, target);

        datum_puzzgrid puzzgrid = create_random_puzzgrid();
        if (puzzgrid == null)
        {
            to_chat(user, span_warning("Couldn't create a puzzgrid! Maybe the config isn't setup?"));
            return;
        }

        obj_structure_puzzgrid_effect puzzgrid_effect = Dm.@new<obj_structure_puzzgrid_effect>(target.loc, target, puzzgrid, timer, gib_on_loss);
        await target.forceMove(puzzgrid_effect);
        puzzgrid_effect.visible_message(span_warning(Dm.text("[] has suddenly transformed into a fiendishly hard puzzle!", target)));

        playsound(puzzgrid_effect, Dm.resource("sound/effects/magic.ogg"), 70);
    }
}

// tg: code/modules/admin/smites/puzzgrid.dm:34
public partial class obj_structure_puzzgrid_effect : obj_structure
{
    private const string TRAIT_SOURCE = "/obj/structure/puzzgrid_effect"; // "[type]"

    // tg: code/modules/admin/smites/puzzgrid.dm:46
    [DmParams("victim", "puzzgrid", "timer", "gib_on_loss")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        mob_living victim = Dm.arg(__extra, 0) as mob_living;
        if (victim == null)
            return dot;

        this.victim = victim;
        timer = Dm.arg(__extra, 2);
        gib_on_loss = Dm.arg(__extra, 3);

        name = Dm.text("[]'s fiendish curse", victim);

        victim.add_traits(Dm.list(TRAIT_HANDS_BLOCKED, TRAIT_IMMOBILIZED), TRAIT_SOURCE);

        Waiting.Detach(add_puzzgrid_component(Dm.arg(__extra, 1) as datum_puzzgrid));
        return dot;
    }

    // tg: code/modules/admin/smites/puzzgrid.dm:62
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref victim);
        return base.Destroy(force);
    }

    // tg: code/modules/admin/smites/puzzgrid.dm:66
    public virtual async DmTask add_puzzgrid_component(datum_puzzgrid puzzgrid = null)
    {
        await AddComponent(typeof(datum_component_puzzgrid),
            puzzgrid,
            timer,
            Dm.@new<datum_callback>(this, nameof(on_victory)),
            Dm.@new<datum_callback>(this, Dm.truthy(gib_on_loss) ? nameof(loss_gib) : nameof(loss_restart)));
    }

    // tg: code/modules/admin/smites/puzzgrid.dm:75
    public virtual async DmTask on_victory()
    {
        await victim.forceMove(loc);
        await victim.Paralyze(5 * SECONDS);
        victim.visible_message(
            span_notice(Dm.text("[] is unshackled from their fiendish prison!", victim)),
            span_notice("You are unshackled from your fiendish prison!"));

        victim.remove_traits(Dm.list(TRAIT_HANDS_BLOCKED, TRAIT_IMMOBILIZED), TRAIT_SOURCE);

        victim = null;

        qdel(this);
    }

    // tg: code/modules/admin/smites/puzzgrid.dm:90
    public virtual async DmTask loss_gib()
    {
        await victim.forceMove(loc);
        victim.visible_message(
            span_bolddanger(Dm.text("You were unable to free [] from their fiendish prison, leaving them as nothing more than a smattering of mush!", victim)),
            span_bolddanger("Your compatriates were unable to free you from your fiendish prison, leaving you as nothing more than a smattering of mush!"));
        await victim.gib(DROP_ALL_REMAINS);
        victim = null;

        qdel(this);
    }

    // tg: code/modules/admin/smites/puzzgrid.dm:100
    public virtual async DmTask loss_restart()
    {
        datum_puzzgrid puzzgrid = create_random_puzzgrid();
        if (puzzgrid == null)
        {
            await victim.forceMove(loc);
            await victim.Paralyze(5 * SECONDS);
            victim.visible_message(span_bolddanger(Dm.text("Despite completely failing the puzzle, through unbelievable luck, [] manages to break out anyway!", victim)));
            victim.remove_traits(Dm.list(TRAIT_HANDS_BLOCKED, TRAIT_IMMOBILIZED), TRAIT_SOURCE);
            qdel(this);
            victim = null;
            return;
        }

        visible_message(span_danger("The fiendishly hard puzzle shapeshifts into a different, equally as challenging puzzle!"));

        // Defer until after the fail proc finishes, since that will qdel the component.
        _addtimer(Dm.@new<datum_callback>(this, nameof(add_puzzgrid_component), puzzgrid), 0, file: "code/modules/admin/smites/puzzgrid.dm", line: 113);
    }
}
