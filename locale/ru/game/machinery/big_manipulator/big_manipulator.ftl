# machine draft
nchor = { $a1 }якорь
# machine draft
panel = панель { CASE($a1, "gen") }
# machine draft
is-activated = { CAPITALIZE(CASE($a1, "nom")) } активирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
is-locked-behind-id-authentication = { CAPITALIZE(CASE($a1, "nom")) } заперт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } за аутентификацией по ID!
# machine draft
isnt-attached-to-the-ground = { CAPITALIZE(CASE($a1, "nom")) } не прикреплён к земле!
# machine draft
you-can-see-a-poor-buckled-to = Вы видите, как бедняга { $a1 } пристёгнут к { CASE($a2, "dat") }. Интересно, достаточно ли ему платят.
