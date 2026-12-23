# machine draft
right = правый { $a1 }
# machine draft
left = левый { $a1 }
# machine draft
as-attempts-to-swing-with-it-falls = Когда { CAPITALIZE(CASE($a1, "nom")) } пытается замахнуться { CASE($a2, "ins") } { CASE($a3, "ins") }, { GENDER($a3) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } слетает!
# machine draft
as-you-attempt-to-swing-with-it = Когда вы пытаетесь замахнуться { CASE($a1, "ins") } { CASE($a2, "ins") }, { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } слетает!
