# machine draft
ballistic = { GENDER($a1) ->
        [female] баллистическая
        [neuter] баллистическое
        [plural] баллистические
       *[male] баллистический
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] баллистической
        [neuter] баллистического
        [plural] баллистических
       *[male] баллистического
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] баллистической
        [neuter] баллистическому
        [plural] баллистическим
       *[male] баллистическому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] баллистическую
        [neuter] баллистическое
        [plural] баллистические
       *[male] баллистический
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] баллистической
        [neuter] баллистическим
        [plural] баллистическими
       *[male] баллистическим
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] баллистической
        [neuter] баллистическом
        [plural] баллистических
       *[male] баллистическом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
