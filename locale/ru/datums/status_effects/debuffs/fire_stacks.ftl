# machine draft
covered-in-something-flammable = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } покрыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } чем-то горючим.
# BandaStation: code/datums/status_effects/debuffs/fire_stacks.dm
catches-fire = { $a1 } загорается!
# BandaStation: code/datums/status_effects/debuffs/fire_stacks.dm
youre-set-on-fire = Вы загорелись!
# machine draft
seem-damp = { CAPITALIZE(CASE($a1, "nom")) } кажется влажным{ GENDER($a1) ->
       *[male] {""}
        [female] и
        [neuter] и
        [plural] и
    }.
# machine draft
look-completely-soaked = { CAPITALIZE(CASE($a1, "nom")) } выглядит насквозь промокшим{ $a2 }.
# machine draft
appear-to-be-dripping-wet = { CAPITALIZE(CASE($a1, "nom")) } выглядит насквозь мокрым.
