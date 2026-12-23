# machine draft
closes-on-its-own = { CAPITALIZE(CASE($a1, "nom")) } закрывается сам{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
