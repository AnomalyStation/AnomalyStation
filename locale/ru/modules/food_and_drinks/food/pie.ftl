# machine draft
is-creamed-by = { CAPITALIZE(CASE($a1, "nom")) } залит{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } кремом из { CASE($a2, "gen") }!
# machine draft
youve-been-creamed-by = Вас закидал кремом { CASE($a1, "nom") }!
