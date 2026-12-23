# machine draft
swallows-whole-it-looks-like-trying-to = { CAPITALIZE(CASE($a1, "nom")) } глотает { CASE($a2, "acc") } целиком! Похоже, { $a3 } пытается покончить с собой!
# machine draft
smashes-into-neck-destroying-esophagus-i = { CAPITALIZE(CASE($a1, "nom")) } вдавливает { CASE($a2, "acc") } в { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } шею, разрушая { GENDER($a4) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } пищевод! Похоже, { GENDER($a5) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a5) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
