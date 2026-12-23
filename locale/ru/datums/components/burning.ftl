# machine draft
burning = { CAPITALIZE(WORD($a1)) } гор{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    }!
# machine draft
you-put-out-the-fire-on = Вы тушите огонь на { CASE($a1, "pre") }.
# machine draft
you-burn-your-hand-on = Вы обжигаете руку о { CASE($a1, "acc") }!
