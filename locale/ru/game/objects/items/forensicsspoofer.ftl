# machine draft
now = { $a1 ->
        [scanning] теперь сканирование
       *[applying] теперь нанесение
    }
# machine draft
scanning = сканирование
# BandaStation: code/game/objects/items/stacks/medical.dm
applying = обрабатываем
# machine draft
points-at-and-performs-a-forensic-scan = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } на { CASE($a3, "acc") } и проводит судебно-медицинское сканирование.
# machine draft
nothing = ничего!
# machine draft
new-prints-fibers = { $a1 ->
        [no] нет новых отпечатков/волокон
       *[other] новых отпечатков/волокон: { $a1 }
    }
# BandaStation: code/modules/language/spinwarder.dm
no = но
# machine draft
scan-results-unstored-only = Результаты сканирования (только несохранённые):
# machine draft
fiber = Волокна: { $a1 }
# machine draft
fiber-storage-full = Хранилище волокна полно.
# machine draft
fingerprint = Отпечаток: { $a1 }
# machine draft
fingerprint-storage-full = Хранилище отпечатков заполнено.
# machine draft
too-many-prints-cancel-to-discard-all = Слишком много отпечатков, отмена сбросит все
# machine draft
what-to-discard = Что сбросить
# machine draft
no-selected = { $a1 ->
        [fiber] волокно не выбрано!
       *[fingerprint] отпечаток не выбран!
    }
# machine draft
fiber-2 = волокно
# machine draft
fingerprint-2 = отпечаток пальца
# machine draft
please-wait = подождите!
# machine draft
already-present = уже на месте!
# machine draft
added = { $a1 ->
        [fiber] волокно добавлено
       *[fingerprint] отпечаток добавлен
    }
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
unknown = Неизвестный
