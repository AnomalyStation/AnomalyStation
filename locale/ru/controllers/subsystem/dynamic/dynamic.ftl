# machine draft
has-been-picked-for = { CAPITALIZE(CASE($a1, "nom")) } выбран{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } для { CASE($a2, "gen") }!
