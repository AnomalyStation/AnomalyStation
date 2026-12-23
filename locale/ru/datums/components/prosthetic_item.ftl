# machine draft
right = правый { $a1 }
# machine draft
left = левый { $a1 }
# machine draft
as-attempts-to-swing-with-it-falls = Когда { CASE($a1, "nom") } пытается замахнуться { CASE($a3, "ins") }, { CASE($a3, "nom") } тут же слета{ GENDER($a3) ->
        [plural] ют
       *[other] ет
    }!
# machine draft
as-you-attempt-to-swing-with-it = Когда вы пытаетесь замахнуться { CASE($a2, "ins") }, { CASE($a2, "nom") } тут же слета{ GENDER($a2) ->
        [plural] ют
       *[other] ет
    }!
