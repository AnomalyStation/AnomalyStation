# machine draft
starts-to-wilt-and-burn = { CAPITALIZE(CASE($a1, "nom")) } начинает вянуть и гореть!
# machine draft
appears-unusually-reactive = { CAPITALIZE(CASE($a1, "nom")) }, похоже, необычно реактивен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }...
