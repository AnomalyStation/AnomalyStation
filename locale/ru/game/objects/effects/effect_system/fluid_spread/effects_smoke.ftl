# machine draft
is-frozen-shut = { CAPITALIZE(CASE($a1, "nom")) } примёрз{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } намертво!
