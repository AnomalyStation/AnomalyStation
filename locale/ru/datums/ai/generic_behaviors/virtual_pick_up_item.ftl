# machine draft
drops = { CAPITALIZE(CASE($a1, "nom")) } роняет { CASE($a2, "acc") }.
# machine draft
picks-up = { CAPITALIZE(CASE($a1, "nom")) } подбирает { CASE($a2, "acc") }.
# machine draft
looks-around-as-if-lost-something = { CAPITALIZE(CASE($a1, "nom")) } оглядывается, будто что-то потерял{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] и
       *[other] {""}
    }.
# machine draft
delivers-to = { CAPITALIZE(CASE($a1, "nom")) } доставляет { CASE($a2, "acc") } { CASE($a3, "dat") }.
