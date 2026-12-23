# machine draft
s-hallucination = галлюцинация { CASE($a1, "gen") }
    .gen = галлюцинации { CASE($a1, "gen") }
    .dat = галлюцинации { CASE($a1, "gen") }
    .acc = галлюцинацию { CASE($a1, "gen") }
    .ins = галлюцинацией { CASE($a1, "gen") }
    .pre = галлюцинации { CASE($a1, "gen") }
    .gender = female
# machine draft
text = { $a1 }
    .gen = { CASE($a1, "gen") }
    .dat = { CASE($a1, "dat") }
    .acc = { CASE($a1, "acc") }
    .ins = { CASE($a1, "ins") }
    .pre = { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
slams-into = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }!
# machine draft
smashes-into = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }!
# machine draft
tramples-you-into-the-ground = { CAPITALIZE(CASE($a1, "nom")) } втаптывает вас в землю!
# machine draft
charges-into = { CAPITALIZE(CASE($a1, "nom")) } таранит { CASE($a2, "acc") }!
# machine draft
charges-into-you = { CAPITALIZE(CASE($a1, "nom")) } таранит вас!
