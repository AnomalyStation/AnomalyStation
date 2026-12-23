# machine draft
already-has-a-hypernoblium-crystal-inser = В { CASE($a1, "acc") } уже вставлен кристалл гипернобелия!
# machine draft
you-insert-the-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
the-is-already-pressure-resistant = { CAPITALIZE(CASE($a1, "nom")) } уже устойчив{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к давлению!
# machine draft
is-already-pressure-resistant = { CAPITALIZE(CASE($a1, "nom")) } уже устойчив к давлению!
# machine draft
you-see-how-the-changes-color-its = Вы видите, как { CAPITALIZE(CASE($a1, "nom")) } меняет цвет, теперь { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } защищён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } от давления.
# machine draft
the-crystal-can-only-be-used-on = Кристалл можно применить только к одежде и переносным атмосферным устройствам!
# machine draft
pressure-resistant = { GENDER($a1) ->
        [female] устойчивая к давлению
        [neuter] устойчивое к давлению
        [plural] устойчивые к давлению
       *[male] устойчивый к давлению
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] устойчивой к давлению
        [neuter] устойчивого к давлению
        [plural] устойчивых к давлению
       *[male] устойчивого к давлению
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] устойчивой к давлению
        [neuter] устойчивому к давлению
        [plural] устойчивым к давлению
       *[male] устойчивому к давлению
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] устойчивую к давлению
        [neuter] устойчивое к давлению
        [plural] устойчивые к давлению
       *[male] устойчивый к давлению
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] устойчивой к давлению
        [neuter] устойчивым к давлению
        [plural] устойчивыми к давлению
       *[male] устойчивым к давлению
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] устойчивой к давлению
        [neuter] устойчивом к давлению
        [plural] устойчивых к давлению
       *[male] устойчивом к давлению
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
