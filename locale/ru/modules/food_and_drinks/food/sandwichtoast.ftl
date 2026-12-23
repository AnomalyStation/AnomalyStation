# machine draft
you-imagine-yourself-eating-you-feel-a = Вы представляете, как едите { CASE($a1, "acc") }. Во рту вдруг появляется кислый вкус и ужасное чувство, что вы сделали что-то не так.
# machine draft
ate-it-wrong = съел неправильно!
# machine draft
starts-to-shove-down-throat-the-wrong = { CAPITALIZE(CASE($a1, "nom")) } начинает запихивать { CASE($a2, "acc") } в { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } горло не той стороной! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
