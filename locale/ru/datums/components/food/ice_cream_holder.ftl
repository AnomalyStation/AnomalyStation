# machine draft
text = { $a1 } { $a2 } { $a3 }
# machine draft
text-2 = { WORD($a1) } { $a2 }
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
