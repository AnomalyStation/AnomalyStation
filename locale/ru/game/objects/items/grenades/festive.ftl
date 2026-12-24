# machine draft
gracefully-lights-with = { CAPITALIZE(CASE($a1, "nom")) } изящно поджигает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-shorten-the-fuse-of-with = Вы укорачиваете фитиль { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }.
# machine draft
you-prime = Вы взводите { CASE($a1, "acc") }! { $a2 }!
# machine draft
youve-already-removed-all-of-the-fuse = Вы уже вытащили весь фитиль!
# machine draft
lit = { GENDER($a1) ->
         [female] зажжённая
         [neuter] зажжённое
         [plural] зажжённые
        *[other] зажжённый
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённого
         [plural] зажжённых
        *[other] зажжённого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённому
         [plural] зажжённым
        *[other] зажжённому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] зажжённую
         [neuter] зажжённое
         [plural] зажжённые
        *[other] зажжённый
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённым
         [plural] зажжёнными
        *[other] зажжённым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённом
         [plural] зажжённых
        *[other] зажжённом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
