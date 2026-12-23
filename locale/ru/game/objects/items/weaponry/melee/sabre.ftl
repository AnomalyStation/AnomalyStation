# machine draft
tears-through-with-unnatural-ease = { CAPITALIZE(CASE($a1, "nom")) } с неестественной лёгкостью разрывает { CASE($a2, "acc") }!
# machine draft
as-tears-into-your-body-you-feel = Пока { $a1 } рвёт ваше тело, вы чувствуете, как тяжесть власти обрушивается в ваши раны!
# machine draft
is-trying-to-cut-off-all-limbs = { CAPITALIZE(CASE($a1, "nom")) } пытается отрезать все { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } конечности с помощью { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
