# machine draft
is-edible-by-ghosts = { CAPITALIZE(CASE($a1, "nom")) } съедобн{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } для призраков!
# machine draft
something-tasty = Что-то вкусное!
# machine draft
disappears-completely = { CAPITALIZE(CASE($a1, "nom")) } полностью исчезает!
