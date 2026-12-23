# machine draft
it-has-a-slot-in-which-you = В нём есть слот, куда можно установить ядро погодной аномалии.
# machine draft
it-has-installed-unlocking-weather-contr = Установлен { CAPITALIZE(CASE($a1, "nom")) }, открывающий управление погодой.
# machine draft
the-weather-core-slot-is-already-occupie = Слот ядра погоды уже занят.
# machine draft
probably-wont-do-anything-useful-within = { CAPITALIZE(CASE($a1, "nom")) } вряд ли принесёт пользу в { CASE($a2, "pre") }.
# machine draft
you-cant-seem-to-part-ways-with = Вы не можете расстаться с { CASE($a1, "ins") }.
# machine draft
you-install-into = Вы устанавливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
the-hums-as-it-summons-a = { CAPITALIZE(CASE($a1, "nom")) } гудит, призывая { CASE($a2, "acc") }.
# machine draft
someone-summoned-weather-on-the-station = Кто-то вызвал непогоду на станции!
# machine draft
the-emits-a-frustrated-buzz-as-nothing = { CAPITALIZE(CASE($a1, "nom")) } издаёт раздражённый гудок, так как ничего не происходит.
# machine draft
expends-all-of-its-energy-and-disintegra = { CAPITALIZE(CASE($a1, "nom")) } расходует всю свою энергию и распадается!
# machine draft
anomalous = { GENDER($a1) ->
        [female] аномальная
        [neuter] аномальное
        [plural] аномальные
       *[male] аномальный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] аномальной
        [neuter] аномального
        [plural] аномальных
       *[male] аномального
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] аномальной
        [neuter] аномальному
        [plural] аномальным
       *[male] аномальному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] аномальную
        [neuter] аномальное
        [plural] аномальные
       *[male] аномальный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] аномальной
        [neuter] аномальным
        [plural] аномальными
       *[male] аномальным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] аномальной
        [neuter] аномальном
        [plural] аномальных
       *[male] аномальном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
