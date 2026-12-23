# machine draft
is-coated-with-a-aura = { CAPITALIZE(CASE($a1, "nom")) } покрыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } аурой { CASE($a2, "gen") }!
# machine draft
s-aura-fades-away = Аура { CASE($a2, "gen") } { CASE($a1, "gen") } угасает...
# machine draft
seem-to-be-covered-in-a-dull = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } покрыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } тусклой серой аурой.
# machine draft
seem-to-be-covered-in-a-glowing = { CAPITALIZE(CASE($a1, "nom")) }, похоже, окружён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } светящейся аурой.
