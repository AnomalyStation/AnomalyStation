# machine draft
s-is-shredded-by = { CAPITALIZE(CASE($a2, "nom")) } разрывает { CASE($a1, "acc") } { CASE($a1, "gen") }!
# machine draft
is-knocked-off-s-head = { CAPITALIZE(CASE($a1, "nom")) } сбит{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с головы { CASE($a2, "gen") }!
# machine draft
s-hair-is-instantly-shaved-away-by = Волосы { CASE($a1, "gen") } мгновенно сбриваются { CASE($a2, "ins") }!
