# machine draft
store-bought = { CASE($a1, "nom") } (из магазина)
    .gen = { CASE($a1, "gen") } (из магазина)
    .dat = { CASE($a1, "dat") } (из магазина)
    .acc = { CASE($a1, "acc") } (из магазина)
    .ins = { CASE($a1, "ins") } (из магазина)
    .pre = { CASE($a1, "pre") } (из магазина)
    .gender = { GENDER($a1) }
# machine draft
synthetic = { GENDER($a1) ->
            [female] синтетическая
            [neuter] синтетическое
            [plural] синтетические
           *[other] синтетический
        } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
            [female] синтетической
            [neuter] синтетического
            [plural] синтетических
           *[other] синтетического
        } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
            [female] синтетической
            [neuter] синтетическому
            [plural] синтетическим
           *[other] синтетическому
        } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
            [female] синтетическую
            [neuter] синтетическое
            [plural] синтетические
           *[other] синтетический
        } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
            [female] синтетической
            [neuter] синтетическим
            [plural] синтетическими
           *[other] синтетическим
        } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
            [female] синтетической
            [neuter] синтетическом
            [plural] синтетических
           *[other] синтетическом
        } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
