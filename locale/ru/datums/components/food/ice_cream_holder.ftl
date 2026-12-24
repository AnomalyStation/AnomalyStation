# machine draft
text = { CASE($a3, "nom") } ({ WORD($a1) }: { $a2 })
    .gen = { CASE($a3, "gen") } ({ WORD($a1) }: { $a2 })
    .dat = { CASE($a3, "dat") } ({ WORD($a1) }: { $a2 })
    .acc = { CASE($a3, "acc") } ({ WORD($a1) }: { $a2 })
    .ins = { CASE($a3, "ins") } ({ WORD($a1) }: { $a2 })
    .pre = { CASE($a3, "pre") } ({ WORD($a1) }: { $a2 })
    .gender = { GENDER($a3) }
# machine draft
text-2 = { CASE($a2, "nom") } ({ CASE($a1, "nom") })
    .gen = { CASE($a2, "gen") } ({ CASE($a1, "nom") })
    .dat = { CASE($a2, "dat") } ({ CASE($a1, "nom") })
    .acc = { CASE($a2, "acc") } ({ CASE($a1, "nom") })
    .ins = { CASE($a2, "ins") } ({ CASE($a1, "nom") })
    .pre = { CASE($a2, "pre") } ({ CASE($a1, "nom") })
    .gender = { GENDER($a2) }
# machine draft
you-could-use-a-ice-cream-vat = вы можете использовать ванну для мороженого, чтобы наполнить его вкусным мороженым...
# machine draft
filled-with-scoops-of-ice-cream = { CAPITALIZE(CASE($a1, "nom")) } наполнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } шариками мороженого со вкусом { CASE($a2, "gen") }.
# machine draft
broken-unhappy = сломлен, несчастен
# machine draft
filled-with-scoops-of-ice-cream-thats = { CAPITALIZE(CASE($a1, "nom")) } наполнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } шариками мороженого { CASE($a2, "gen") }. Это целых { $a3 } { $a3 ->
        [one] шарик
       *[few] шарика
        [many] шариков
    }!
# machine draft
too-many-scoops = слишком много порций!
# machine draft
a-delicious-filled-with-scoops-of-ice = Вкуснейшее угощение: { CASE($a1, "nom") } с шариками мороженого: { $a2 }. Всего шариков: { $a3 }!
# machine draft
the-cone-and-what-it-holds = { WORD($a1) } { WORD($a2) }
