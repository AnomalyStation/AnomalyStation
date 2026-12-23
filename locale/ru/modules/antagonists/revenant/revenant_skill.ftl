# machine draft
you-dont-have-enough-essence-to-unlock = Вам не хватает эссенции, чтобы открыть «{ $a1 }»!
# machine draft
you-have-unlocked = Вы открыли «{ $a1 }»!
# machine draft
se = { CASE($a1, "nom") } ({ $a2 }СЭ)
    .gen = { CASE($a1, "gen") } ({ $a2 }СЭ)
    .dat = { CASE($a1, "dat") } ({ $a2 }СЭ)
    .acc = { CASE($a1, "acc") } ({ $a2 }СЭ)
    .ins = { CASE($a1, "ins") } ({ $a2 }СЭ)
    .pre = { CASE($a1, "pre") } ({ $a2 }СЭ)
    .gender = { GENDER($a1) }
# machine draft
e = { CASE($a1, "nom") } ({ $a2 }Э)
    .gen = { CASE($a1, "gen") } ({ $a2 }Э)
    .dat = { CASE($a1, "dat") } ({ $a2 }Э)
    .acc = { CASE($a1, "acc") } ({ $a2 }Э)
    .ins = { CASE($a1, "ins") } ({ $a2 }Э)
    .pre = { CASE($a1, "pre") } ({ $a2 }Э)
    .gender = { GENDER($a1) }
