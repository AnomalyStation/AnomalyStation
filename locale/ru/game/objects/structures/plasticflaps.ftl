# machine draft
start-to-melt-from-the-heat = { CAPITALIZE(CASE($a1, "nom")) } начинает плавиться от жара!
# machine draft
melt-away-into-plastic-goo = { CAPITALIZE(CASE($a1, "nom")) } плавится в пластиковую слизь!
# machine draft
are-screwed-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } <b>прикручен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }</b> к полу.
# machine draft
the-floor = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } пол.
# machine draft
you-start-to-the-floor = Вы начинаете { $a1 } пол...
# machine draft
you-hear-rustling-noises = Вы слышите шорох.
# machine draft
you-the-floor = Вы { $a1 } пол.
# machine draft
cuts-apart = { CAPITALIZE(CASE($a1, "nom")) } разрезает { CASE($a2, "acc") } на части.
# machine draft
you-start-to-cut-apart = Вы начинаете разрезать { CASE($a1, "acc") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-hear-cutting = Вы слышите, как кто-то режет.
# machine draft
you-cut-apart = Вы разрезаете { CASE($a1, "acc") } на части.
# machine draft
are-no-longer-screwed-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } больше не <i>прикручены</i> к полу, и занавес можно <b>разрезать</b>.
