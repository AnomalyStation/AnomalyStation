# machine draft
you-run-out-of-blood-to-control = У вас закончилась кровь для управления носителем!
# machine draft
out-of-blood = кровь закончилась!
# machine draft
resists-the-control-of-the-injector = { CAPITALIZE(CASE($a1, "nom")) } сопротивляется контролю инъектора!
# machine draft
cant-control = нет контроля!
# machine draft
text = { CASE($a1, "nom") } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
