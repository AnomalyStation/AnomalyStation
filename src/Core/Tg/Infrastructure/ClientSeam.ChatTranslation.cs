using Anomaly.Core.DmShim;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.Infrastructure_ClientSeam_ChatTranslation;

namespace Anomaly.Core.Tg;

public partial class client
{
    /// <summary>The player's chat translator is on, set by the two chat translation verbs.</summary>
    [NotHashed]
    public bool chat_translation;
}

public static partial class ClientSeam
{
    /// <summary>DV1742: the verb path the client sends when its chat translator is turned on (<see cref="client.chat_translation"/>); a port verb the stat panel never lists.</summary>
    public const string ChatTranslationOnVerb = "/mob/proc/chat_translation_on";

    /// <summary>DV1742: the verb path that says the translator is off again.</summary>
    public const string ChatTranslationOffVerb = "/mob/proc/chat_translation_off";

    /// <summary>DV1742: the picture in front of the name of a player whose chat translator is on, else nothing.</summary>
    public static string ChatTranslationIcon(client player) => player is not { chat_translation: true } ? ""
        : span_tooltip_subtle(I18n.T(Tx.uses_chat_auto_translation), icon2html("icons/obj/custom/chat_translation.dmi", player, "on")) + " ";

    /// <summary>
    /// DV1742: the same for a said line that names its speaker <paramref name="shown"/>. A line that does not give the speaker's own name
    /// (a mask, a changed voice, an anonymous radio) has no picture: it would tell something about who is behind it.
    /// </summary>
    public static string ChatTranslationIcon(atom_movable speaker, object shown)
    {
        if ((speaker?.GetSource() ?? speaker) is not mob { client.chat_translation: true } who)
            return "";
        // the undisguised voice may carry the ID's honorific ("Dr. Li" for Bo Li)
        object own = Dm.eq(who.get_voice(), who.real_name) ? who.get_voice(Dm.TRUE) : who.real_name;
        return Dm.truthy(own) && Dm.findtext(Dm.str(shown), own) != 0 ? ChatTranslationIcon(who.client) : "";
    }
}
