# machine draft
panel = Панель { CASE($a1, "gen") }
# machine draft
restock-vending-machine = Пополнить торговый автомат{ $a1 }
# machine draft
and-collect = {" "}и собрать { CASE($a1, "acc") }
# machine draft
its-maintenance-panel-can-be = Его техническую панель можно { $a1 } { $a2 }.
# machine draft
the-machine-may-be-apart = Машину можно { $a1 } на части.
# machine draft
can-be-restocked-with-with-the-panel = { CAPITALIZE(CASE($a1, "nom")) } можно пополнить { CASE($a2, "ins") } при открытой панели.
# machine draft
text = \a { $a1 } { $a2 }
# machine draft
is-fully-stocked = { CAPITALIZE(CASE($a1, "nom")) } полностью заполнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
it-should-have-a-handfull-of-stored = Судя по недостающим предметам, там должна храниться горсть { CASE($a1, "gen") }.
# machine draft
it-should-have-at-least-a-full = Внутри должно быть как минимум целая зарплата в { $a1 }!
