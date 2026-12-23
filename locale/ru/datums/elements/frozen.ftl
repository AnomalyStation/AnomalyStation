# machine draft
shatters-into-a-million-pieces = { CAPITALIZE(CASE($a1, "nom")) } разбивается на миллион осколков!
# machine draft
frozen = { GENDER($a1) ->
        [female] замороженная
        [neuter] замороженное
        [plural] замороженные
       *[male] замороженный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] замороженной
        [neuter] замороженного
        [plural] замороженных
       *[male] замороженного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] замороженной
        [neuter] замороженному
        [plural] замороженным
       *[male] замороженному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] замороженную
        [neuter] замороженное
        [plural] замороженные
       *[male] замороженный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] замороженной
        [neuter] замороженным
        [plural] замороженными
       *[male] замороженным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] замороженной
        [neuter] замороженном
        [plural] замороженных
       *[male] замороженном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
