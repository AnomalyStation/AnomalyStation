# machine draft
vent-tapped = вент задействован!
# machine draft
youve-successfully-produced-a-boulder-bo = Вы успешно создали валун! Ох, как же устали ваши руки.
# machine draft
this-vent-produces-boulders-containing = Это жерло выдаёт валуны. Размер: { $a1 }. Содержимое: { $a2 }
# machine draft
small = маленький
# machine draft
medium = средний
# machine draft
large = большой
# machine draft
this-vent-can-be-scanned-with-a = Это жерло можно просканировать. Нужен { $a1 }.
# machine draft
mining-scanner = Шахтёрский сканер
# machine draft
this-vent-has-a-low-chance-to = Это жерло с малым шансом создаёт { $a1 } Они могут содержать редкие минералы или странные артефакты.
# machine draft
artifact-boulder = артефактный валун.
# machine draft
begin-defending-ore-vent = Начать защиту рудной жилы?
# machine draft
the-detaches-from-the-and-the-vent = { CAPITALIZE(CASE($a1, "nom")) } отсоединяется от { CASE($a2, "gen") }, и вентиляция снова закрывается!
# machine draft
you-have-been-awarded-mining-points-for = Вам начислено { $a1 } очков шахтёра за ваши старания.
# machine draft
protect-the-node-drone = защитите узел-дрона!
# BandaStation: code/modules/antagonists/spy/spy_uplink.dm
already-scanning = уже заняты сканированием!
# BandaStation: code/modules/bitrunning/server/threats.dm
scanning = сканирование...
# machine draft
vent-scanned = вент просканирован!
# machine draft
youve-been-awarded-mining-points-for-dis = Вам начислено { $a1 } { $a1 ->
        [one] очко
       *[few] очка
        [many] очков
    } добычи за обнаружение рудного жерла.
# machine draft
this-vent-was-first-discovered-by = {"\u000A"}Эта вентиляция впервые обнаружена: { $a1 }.
# machine draft
you-cant-quite-find-the-weakpoint-of = Вы никак не можете найти слабое место { CASE($a1, "gen") }... Возможно, сначала нужно его просканировать?
# machine draft
you-start-striking-with-your-golems-fist = Вы начинаете бить { CASE($a1, "acc") } големским кулаком, пытаясь выколотить валун...
# machine draft
creaks-and-groans-as-the-mining-attempt = { CAPITALIZE(CASE($a1, "nom")) } скрипит и стонет: добыча не удалась, и жерло снова закрывается.
# machine draft
scan-vent = Просканировать жерло
# machine draft
ore-vent = { $a1 ->
         [small] малая
         [medium] средняя
        *[large] крупная
    } рудная жила
    .gen = { $a1 ->
         [small] малой
         [medium] средней
        *[large] крупной
    } рудной жилы
    .dat = { $a1 ->
         [small] малой
         [medium] средней
        *[large] крупной
    } рудной жиле
    .acc = { $a1 ->
         [small] малую
         [medium] среднюю
        *[large] крупную
    } рудную жилу
    .ins = { $a1 ->
         [small] малой
         [medium] средней
        *[large] крупной
    } рудной жилой
    .pre = { $a1 ->
         [small] малой
         [medium] средней
        *[large] крупной
    } рудной жиле
    .gender = female
