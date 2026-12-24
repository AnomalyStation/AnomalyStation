# machine draft
already-full = уже полно!
# machine draft
need-glass-sheets = нужно листов стекла: { $a1 }!
# machine draft
glass-inserted = стекло вставлено
# machine draft
stuck-in-your-hand = застряло в вашей руке!
# machine draft
light-inserted = лампа вставлена
# machine draft
nothing-usable-in = в { CASE($a1, "pre") } нет ничего полезного!
# machine draft
lights-inserted = лампы вставлены
# machine draft
too-impure = слишком нечисто!
# machine draft
shard-inserted = осколок вставлен
# machine draft
s-lights-are-now-filled-with-plasma = Лампы { CASE($a1, "gen") } теперь наполнены плазмой! Устанавливайте их только в отключённые светильники, иначе они взорвутся!
# machine draft
lights-fragments = { CAPITALIZE(CASE($a1, "nom")) } освещает, осколков: { $a2 }/{ $a3 }
# machine draft
you-finish-with-a-light-tube = Вы заканчиваете { CASE($a1, "acc") }, вставляя лампу.
# machine draft
it-has-light-remaining-plus-fragment = Осталось { $a1 } { $a1 ->
        [one] лампа
       *[few] лампы
        [many] ламп
    } (плюс { $a2 }/{ $a3 } { $a2 ->
        [one] осколок
       *[few] осколка
        [many] осколков
    }).
# machine draft
light-already-installed = лампа уже установлена!
# machine draft
light-replacer-empty = заменитель ламп пуст!
# BandaStation: code/modules/station_goals/meteor_shield.dm
on-cooldown = на перезарядке!
# machine draft
fabricates-a-new-bulb-from-the-broken = { CAPITALIZE(CASE($a1, "nom")) } изготавливает новую лампу из накопленного битого стекла. { $a2 }
# machine draft
shortcircuited = { GENDER($a1) ->
        [female] закороченная
        [neuter] закороченное
        [plural] закороченные
       *[other] закороченный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
        [female] закороченной
        [plural] закороченных
       *[other] закороченного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] закороченной
        [plural] закороченным
       *[other] закороченному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] закороченную
        [neuter] закороченное
        [plural] закороченные
       *[other] закороченный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] закороченной
        [plural] закороченными
       *[other] закороченным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] закороченной
        [plural] закороченных
       *[other] закороченном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
