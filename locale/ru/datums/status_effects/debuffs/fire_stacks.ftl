# machine draft
covered-in-something-flammable = { CAPITALIZE(WORD($a1)) } покрыт{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } чем-то горючим.
# BandaStation: code/datums/status_effects/debuffs/fire_stacks.dm
catches-fire = { CAPITALIZE($a1) } загорается!
# BandaStation: code/datums/status_effects/debuffs/fire_stacks.dm
youre-set-on-fire = Вы загорелись!
# machine draft
seem-damp = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [female] ит влажной
        [neuter] ит влажным
        [plural] ят влажными
       *[male] ит влажным
    }.
# machine draft
look-completely-soaked = { CAPITALIZE(WORD($a1)) } насквозь промок{ GENDER($a1) ->
        [female] ла
        [neuter] ло
        [plural] ли
       *[male] {""}
    }.
# machine draft
appear-to-be-dripping-wet = { CAPITALIZE(WORD($a1)) } выгляд{ GENDER($a1) ->
        [female] ит насквозь мокрой
        [neuter] ит насквозь мокрым
        [plural] ят насквозь мокрыми
       *[male] ит насквозь мокрым
    }.
