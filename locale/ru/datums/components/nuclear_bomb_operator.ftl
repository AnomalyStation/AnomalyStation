# machine draft
drops-onto-the-ground = { CAPITALIZE(CASE($a1, "nom")) } роняет { CASE($a2, "acc") } на землю!
# machine draft
wait-holding = Постойте... { WORD($a2) } держ{ GENDER($a2) ->
        [plural] ат
       *[other] ит
    } { CASE($a3, "acc") }?
# machine draft
disk-secured = диск закреплён!
# machine draft
disk-dropped = диск выпал!
