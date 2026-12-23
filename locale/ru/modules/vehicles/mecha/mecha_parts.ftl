# machine draft
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашей руке, вы не можете положить { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } в { CASE($a2, "acc") }!
# machine draft
attaches-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляет { CASE($a2, "acc") } к { CASE($a3, "dat") }.
# machine draft
you-attach-to = Вы прикрепляете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
