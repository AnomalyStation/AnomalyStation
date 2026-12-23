# machine draft
is-dead = { CAPITALIZE(CASE($a1, "nom")) } мёртв{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    }!
# machine draft
doesnt-seem-hungry = Похоже, { CASE($a1, "nom") } не хочет есть!
# machine draft
hand-feeds-to = { CAPITALIZE(CASE($a1, "nom")) } кормит { CASE($a3, "acc") } с руки, давая { CASE($a2, "acc") }.
# machine draft
you-hand-feed-to = Вы кормите { CASE($a2, "acc") } с руки, давая { CASE($a1, "acc") }.
# machine draft
text = { CAPITALIZE($a1) } { $a2 }
