# machine draft
somehow-it-still-looks-hungry = Почему-то всё ещё выглядит голодным.
# machine draft
its-waddling-more-than-usual-it-seems = { CAPITALIZE($a1) } Он переваливается сильнее обычного. Похоже, он одержим.
# machine draft
is-choking-on = { CAPITALIZE(CASE($a1, "nom")) } давится { CASE($a2, "ins") }!
# machine draft
looks-too-full-to-eat = { CAPITALIZE(CASE($a1, "nom")) } выглядит слишком сыт{ GENDER($a1) ->
        [female] ой
        [plural] ыми
       *[other] ым
    }, чтобы съесть { CASE($a2, "acc") }!
# machine draft
is-gagging-on = { CAPITALIZE(CASE($a1, "nom")) } поперхивается { CASE($a2, "ins") }!
# machine draft
gags = давится!
