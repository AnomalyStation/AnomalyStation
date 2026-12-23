# machine draft
knocks-off-s = { CAPITALIZE(CASE($a1, "nom")) } сбивает { CASE($a3, "acc") } с { CASE($a2, "gen") }!
# machine draft
knocks-off-your = { CAPITALIZE(CASE($a1, "nom")) } сбивает ваш { CASE($a2, "acc") }!
# machine draft
s-get-knocked-off = { CAPITALIZE(CASE($a1, "nom")) } { CASE($a2, "gen") } сбит{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
your-knocked-off = { CAPITALIZE(CASE($a1, "nom")) } { CASE($a2, "gen") } сбит{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
