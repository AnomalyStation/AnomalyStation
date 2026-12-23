# machine draft
drops = { CAPITALIZE(CASE($a1, "nom")) } роняет { CASE($a2, "acc") }.
# machine draft
picks-up = { CAPITALIZE(CASE($a1, "nom")) } подбирает { CASE($a2, "acc") }.
# machine draft
looks-around-as-if-lost-something = { CAPITALIZE(CASE($a1, "nom")) } оглядывается, будто { $a2 } { $a3 } что-то потерял{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
# machine draft
delivers-to = { CAPITALIZE(CASE($a1, "nom")) } доставляет { CASE($a2, "acc") } { CASE($a3, "dat") }.
