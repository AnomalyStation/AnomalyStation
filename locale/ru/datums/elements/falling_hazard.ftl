# machine draft
falls-on-thankfully-had-a-helmet-on = { CAPITALIZE(CASE($a1, "nom")) } падает на { CASE($a2, "acc") }, к счастью, на { CASE($a3, "pre") } был шлем!
# machine draft
you-are-hit-on-the-head-by = Вас бьёт по голове { CAPITALIZE(CASE($a1, "nom")) }, хорошо, что на вас был шлем!
# machine draft
you-hear-a = Вы слышите { $a1 ->
        [crash] грохот
       *[bonk] глухой стук
    }!
# machine draft
falls-on = { CAPITALIZE(CASE($a1, "nom")) } падает на { CASE($a2, "acc") }!
# machine draft
you-are-by = Вас { $a1 ->
        [crushed] раздавило
       *[hit] ударило
    } { CASE($a2, "ins") }!
