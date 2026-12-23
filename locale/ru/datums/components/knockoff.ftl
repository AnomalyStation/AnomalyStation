# machine draft
knocks-off-s = { CAPITALIZE(CASE($a1, "nom")) } сбивает { CASE($a3, "acc") } с { CASE($a2, "gen") }!
# machine draft
knocks-off-your = { CAPITALIZE(CASE($a1, "nom")) } сбивает ваш { CASE($a2, "acc") }!
# machine draft
s-get-knocked-off = С { CASE($a1, "gen") } слета{ GENDER($a2) ->
        [plural] ют
       *[other] ет
    } { CASE($a2, "nom") }!
# machine draft
your-knocked-off = С вас слета{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } { CASE($a1, "nom") }!
