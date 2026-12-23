# machine draft
has-been-summoned = { CAPITALIZE(CASE($a1, "nom")) } призван{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { $a2 }.
# BandaStation: code/modules/antagonists/wizard/equipment/spellbook_entries/assistance.dm
on-your-waist = на вашем поясе
# BandaStation: code/datums/quirks/_quirk.dm
at-your-feet = у ваших ног
# BandaStation: code/modules/antagonists/wizard/equipment/spellbook_entries/defensive.dm
across-your-chest = вам на грудь
