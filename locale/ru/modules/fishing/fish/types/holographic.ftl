# machine draft
swallows-whole-it-looks-like-trying-to = { CAPITALIZE(CASE($a1, "nom")) } проглатывает { CASE($a2, "acc") } целиком! Похоже, { CAPITALIZE(CASE($a3, "nom")) } пытается развоплотить { CASE($a4, "acc") }!
# machine draft
slaps-the-to-their-skin-causing-it = { CAPITALIZE(CASE($a1, "nom")) } прижимает { CASE($a2, "acc") } к коже, отчего оно уходит под неё и сливается! Похоже, { GENDER($a3) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a3) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } 0xF800F8 0x000000 { $a4 }!
