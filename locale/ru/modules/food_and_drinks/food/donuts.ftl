# machine draft
text = { CASE($a2, "nom") } { WORD($a1) }
    .gen = { CASE($a2, "gen") } { WORD($a1) }
    .dat = { CASE($a2, "dat") } { WORD($a1) }
    .acc = { CASE($a2, "acc") } { WORD($a1) }
    .ins = { CASE($a2, "ins") } { WORD($a1) }
    .pre = { CASE($a2, "pre") } { WORD($a1) }
    .gender = { GENDER($a2) }
