# machine draft
eats-s-carcass = { CAPITALIZE(CASE($a1, "nom")) } поедает тушу { CASE($a2, "gen") }.
# machine draft
hunts-down-and-eats = { CAPITALIZE(CASE($a1, "nom")) } выслеживает и съедает { CASE($a2, "acc") }.
# machine draft
twitches-its-alive = { CAPITALIZE(CASE($a1, "nom")) } дёргается. Оно живое!
# machine draft
violently = { CAPITALIZE(CASE($a1, "nom")) } яростно { WORD($a2) } { CASE($a3, "acc") }
# machine draft
seems-to-freak-out-for-a-moment = { CAPITALIZE(CASE($a1, "nom")) }, кажется, на мгновение сходит с ума, а затем перестаёт двигаться...
# machine draft
is-inked-by = { CAPITALIZE(CASE($a1, "nom")) } пачкается чернилами { CASE($a2, "gen") }!
# machine draft
youve-been-inked-by = Вас окатил чернилами { CASE($a1, "nom") }!
