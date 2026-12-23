# machine draft
is-hit-by-turning-to-dust-in = { CAPITALIZE(CASE($a1, "nom")) } поражён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }, обращая { CASE($a3, "acc") } в пыль в ослепительной вспышке света!
