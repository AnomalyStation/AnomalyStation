# machine draft
spoiled = { GENDER($a1) ->
        [female] испорченная
        [neuter] испорченное
        [plural] испорченные
       *[male] испорченный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] испорченной
        [neuter] испорченного
        [plural] испорченных
       *[male] испорченного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] испорченной
        [neuter] испорченному
        [plural] испорченным
       *[male] испорченному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] испорченную
        [neuter] испорченное
        [plural] испорченные
       *[male] испорченный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] испорченной
        [neuter] испорченным
        [plural] испорченными
       *[male] испорченным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] испорченной
        [neuter] испорченном
        [plural] испорченных
       *[male] испорченном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
