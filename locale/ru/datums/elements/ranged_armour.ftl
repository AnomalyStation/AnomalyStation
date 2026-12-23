# machine draft
seems-resistant-to = { CAPITALIZE($a1) } кажется устойчивым к { $a2 }!
# machine draft
seems-unharmed-by = Похоже, { CASE($a2, "nom") } не причиняет { CASE($a1, "dat") } вреда!
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }!
