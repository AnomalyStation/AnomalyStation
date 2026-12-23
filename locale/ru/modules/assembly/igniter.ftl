# machine draft
is-trying-to-ignite-self-with-it = { CAPITALIZE(CASE($a1, "nom")) } пытается поджечь { GENDER($a2) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } с помощью { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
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
# machine draft
fiddles-with-and-manages-to-light = { CAPITALIZE(CASE($a1, "nom")) } возится с { CASE($a2, "ins") } и умудряется поджечь { CASE($a3, "acc") }.
