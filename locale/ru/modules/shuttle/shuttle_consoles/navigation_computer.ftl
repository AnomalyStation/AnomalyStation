# machine draft
the-syndicate-is-jamming-the-console = Синдикат глушит консоль!
# machine draft
warning-shuttle-connection-severed = Внимание: связь с шаттлом разорвана!
# machine draft
targeting-transit-location-please-wait = Наведение на место транзита, пожалуйста, подождите { $a1 }...
# machine draft
operation-aborted = Операция прервана.
# machine draft
invalid-transit-location = Неверное место транзита.
# machine draft
transit-location-designated = Транзитное место назначено.
# machine draft
jumped-to = Прыжок к { CASE($a1, "dat") }.
# machine draft
unknown-object-detected-in-landing-zone = В зоне посадки обнаружен неизвестный объект. Укажите другое место.
# machine draft
old = { GENDER($a1) ->
        [female] старая
        [neuter] старое
        [plural] старые
       *[male] старый
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] старой
        [neuter] старого
        [plural] старых
       *[male] старого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] старой
        [neuter] старому
        [plural] старым
       *[male] старому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] старую
        [neuter] старое
        [plural] старые
       *[male] старый
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] старой
        [neuter] старым
        [plural] старыми
       *[male] старым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] старой
        [neuter] старом
        [plural] старых
       *[male] старом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
locations = Локации
# machine draft
choose-location-to-jump-to = Выберите, куда прыгнуть
# machine draft
text = ({ $a1 }){ WORD($a2) }
# machine draft
located = ({ $a1 }) { WORD($a2) } — координаты: { $a3 } { $a4 } { $a5 }
# machine draft
locked = ({ $a1 }) { WORD($a2) } — заблокирован
