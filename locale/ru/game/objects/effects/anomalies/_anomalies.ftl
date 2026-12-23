# machine draft
loses-its-lustre-as-it-falls-to = { CAPITALIZE(CASE($a1, "nom")) } теряет блеск, падая на землю, слишком мало окружающей энергии для поддержки ещё одного ядра такого типа.
# machine draft
analyzing-s-unstable-field-is-fluctuatin = Анализ... Нестабильное поле { CASE($a1, "gen") } колеблется на частоте { $a2 }, код { $a3 }.
# machine draft
analyzing-s-unstable-field-is-not-fluctu = Анализ... Нестабильное поле { CASE($a1, "gen") } не колеблется на устойчивой частоте.
# machine draft
stable = { GENDER($a1) ->
        [female] стабильная
        [neuter] стабильное
        [plural] стабильные
       *[other] стабильный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] стабильной
        [neuter] стабильного
        [plural] стабильных
        *[other] стабильного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] стабильной
        [neuter] стабильному
        [plural] стабильным
        *[other] стабильному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] стабильную
        [neuter] стабильное
        [plural] стабильные
        *[other] стабильный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] стабильной
        [neuter] стабильным
        [plural] стабильными
        *[other] стабильным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] стабильной
        [neuter] стабильном
        [plural] стабильных
        *[other] стабильном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
hollow = { GENDER($a1) ->
        [female] пустая
        [neuter] пустое
        [plural] пустые
       *[other] пустой
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] пустой
        [neuter] пустого
        [plural] пустых
        *[other] пустого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] пустой
        [neuter] пустому
        [plural] пустым
        *[other] пустому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] пустую
        [neuter] пустое
        [plural] пустые
        *[other] пустой
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] пустой
        [neuter] пустым
        [plural] пустыми
        *[other] пустым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] пустой
        [neuter] пустом
        [plural] пустых
        *[other] пустом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
