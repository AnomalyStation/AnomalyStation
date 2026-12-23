# machine draft
already-busy = уже занято!
# machine draft
is-the-off-of = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [slicing] отрезает
        [punches] выбивает
        [tears] отрывает
        [prying] отдирает
       *[other] отрезает
    } { CASE($a3, "acc") } у { CASE($a4, "gen") }!
