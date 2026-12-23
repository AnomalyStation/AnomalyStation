// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_spider_spider_abilities_hivemind;

namespace Anomaly.Core.Tg;

/**
 * Sets a directive to be given to all future spiders created by the user.
 * This will be overwritten if used again.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:5
public partial class datum_action_cooldown_mob_cooldown_set_spider_directive : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:20
    public override async DmTask<object> Activate(atom target = null)
    {
        object new_directive = await tgui_input_text(owner, I18n.T(Tx.enter_the_new_directive), I18n.T(Tx.create_directive), Dm.text("[]", current_directive), max_length: MAX_MESSAGE_LEN);
        if (new_directive == null || QDELETED(this) || QDELETED(owner) || !Dm.truthy(await IsAvailable(feedback: TRUE)))
            return null;

        current_directive = Dm.str(new_directive);
        message_admins(Dm.text("[] set its directive to: '[]'.", ADMIN_LOOKUPFLW(owner), current_directive));
        owner.log_message(Dm.text("set its directive to: '[]'.", current_directive), LOG_GAME);
        StartCooldown();
        return null;
    }
}

/**
 * Sends a message to all currently living spiders.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:33
public partial class datum_action_cooldown_mob_cooldown_command_spiders : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:46
    public override async DmTask<object> Activate(atom trigger_flags = null)
    {
        object input = await tgui_input_text(owner, I18n.T(Tx.input_a_command_for_your_legions_to), I18n.T(Tx.command), max_length: MAX_MESSAGE_LEN);
        if (!Dm.truthy(input) || QDELETED(this) || QDELETED(owner) || !Dm.truthy(await IsAvailable(feedback: TRUE)))
            return null;
        spider_command(owner as mob_living, input);
        StartCooldown();
        return null;
    }

    /**
     * Sends a big message to all spiders from the target.
     *
     * Allows the user to send a message to all spiders that exist.  Ghosts will also see the message.
     * Arguments:
     * * user - The spider sending the message
     * * message - The message to be sent
     */
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:61
    public virtual void spider_command(mob_living user = null, object message = null)
    {
        string my_message = format_message(user, message);
        foreach (mob_living_basic spider in Dm.each<mob_living_basic>(GLOB.spidermobs))
            to_chat(spider, my_message);
        foreach (object ghost in Dm.each(GLOB.dead_mob_list))
        {
            string link = FOLLOW_LINK(ghost, user);
            to_chat(ghost, Dm.text("[] []", link, my_message));
        }
        user.log_talk(message, LOG_SAY, tag: "spider command");
    }

    /**
     * Formats the string to have an appropiate size and text color
     */
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:73
    public virtual string format_message(mob_living user = null, object message = null)
    {
        return span_spiderbroodmother(I18n.T(Tx.command_from, user, message));
    }
}

/**
 * Sends a small message to all currently living spiders.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:79
public partial class datum_action_cooldown_mob_cooldown_command_spiders_communication_spiders : datum_action_cooldown_mob_cooldown_command_spiders
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:85
    public override string format_message(mob_living user = null, object message = null)
    {
        return span_spiderscout(I18n.T(Tx.report_from, user, message));
    }
}

/**
 * Sends a smaller message to all currently living spiders.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:91
public partial class datum_action_cooldown_mob_cooldown_command_spiders_warning_spiders : datum_action_cooldown_mob_cooldown_command_spiders
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/hivemind.dm:97
    public override string format_message(mob_living user = null, object message = null)
    {
        return span_spiderbreacher(I18n.T(Tx.warning_from, user, message));
    }
}
