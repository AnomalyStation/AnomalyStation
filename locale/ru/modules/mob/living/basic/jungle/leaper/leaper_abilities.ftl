# machine draft
base-not-suitable = основа не подходит!
# machine draft
is-thrown-clear-of = { CAPITALIZE(CASE($a1, "nom")) } отброшен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } от { CASE($a2, "gen") }!
