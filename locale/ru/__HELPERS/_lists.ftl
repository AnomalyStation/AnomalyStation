# machine draft
and = и
# machine draft
list = { $a1 }{ $a2 }{ $a3 }{ $a4 }{ $a5 }{ $a6 }{ $a7 }
    .gen = { CASE($a1, "gen") }{ CASE($a2, "gen") }{ $a3 }{ CASE($a4, "gen") }{ $a5 }{ CASE($a6, "gen") }{ $a7 }
    .dat = { CASE($a1, "dat") }{ CASE($a2, "dat") }{ $a3 }{ CASE($a4, "dat") }{ $a5 }{ CASE($a6, "dat") }{ $a7 }
    .acc = { CASE($a1, "acc") }{ CASE($a2, "acc") }{ $a3 }{ CASE($a4, "acc") }{ $a5 }{ CASE($a6, "acc") }{ $a7 }
    .ins = { CASE($a1, "ins") }{ CASE($a2, "ins") }{ $a3 }{ CASE($a4, "ins") }{ $a5 }{ CASE($a6, "ins") }{ $a7 }
    .pre = { CASE($a1, "pre") }{ CASE($a2, "pre") }{ $a3 }{ CASE($a4, "pre") }{ $a5 }{ CASE($a6, "pre") }{ $a7 }
# machine draft
thing = { $a1 }
# machine draft
spaced = {" "}{ $a1 }{" "}
