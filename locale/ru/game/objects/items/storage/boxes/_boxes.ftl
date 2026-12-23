# machine draft
puts-head-into-and-begins-closing-it = { CAPITALIZE(CASE($a1, "nom")) } засовывает { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } голову в { CASE($a3, "acc") } и начинает закрывать его! Похоже, { GENDER($a4) ->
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
items-inside = внутри предметы!
# machine draft
folded = сложено
# machine draft
is-beating-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } колотит себя { CASE($a3, "ins") }! Похоже, это попытка покончить с собой!
