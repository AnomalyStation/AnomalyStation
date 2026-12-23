# machine draft
you-hit-but-bounce-off-it = Вы ударяетесь о { CASE($a1, "acc") } и отскакиваете!
# machine draft
sealed-shut = { CAPITALIZE(CASE($a1, "nom")) } наглухо запечатан{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    }!
