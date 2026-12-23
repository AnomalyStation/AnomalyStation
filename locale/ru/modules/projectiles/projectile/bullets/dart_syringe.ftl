# machine draft
is-deflected = { CAPITALIZE(CASE($a1, "nom")) } отклонён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-are-protected-against = Вы защищены от { CASE($a1, "gen") }!
