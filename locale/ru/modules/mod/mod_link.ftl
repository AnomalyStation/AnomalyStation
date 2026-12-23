# machine draft
holocall = голозвонок ({ $a1 })
# machine draft
no-targets-on-freq = нет целей на частоте { $a1 }!
# machine draft
choose-id-to-call-from-frequency = Выберите ID для вызова с частоты { CASE($a1, "gen") }
# machine draft
frequency-set = частота задана
# machine draft
frequency-copied = частота скопирована
# machine draft
would-you-like-to-copy-or-imprint = Хотите скопировать или запечатлеть частоту?
# machine draft
modlink-frequency = Частота MODlink
# machine draft
copy = Копировать
# machine draft
imprint = Запечатлеть
# machine draft
the-modlink-id-is-frequency-is-right = ID МОД-линка: { $a1 }, частота: { $a2 ->
        [unset] не задана
       *[other] { $a2 }
    }. <b>Щёлкните правой кнопкой</b> мультитулом, чтобы скопировать или записать частоту.
# machine draft
unset = не задано
# machine draft
use-in-hand-to-set-name = Используйте в руке, чтобы задать имя.
# machine draft
change-the-visible-name = Изменить видимое имя
# machine draft
set-name = Задать имя
# machine draft
invalid-name = неверное имя!
# machine draft
name-set = имя задано
# machine draft
cell-installed = батарея установлена
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
cell-removed = батарея извлечена
# machine draft
no-cell-installed = батарея не установлена!
# BandaStation: code/modules/mod/modules/modules_ninja.dm
no-charge = нет заряда!
# machine draft
invalid-target = неверная цель!
# machine draft
already-calling = уже звоните!
# machine draft
target-already-in-call = цель уже в вызове!
# machine draft
cant-call = не вызвать!
# machine draft
call-denied = вызов отклонён!
# machine draft
call-accepted = вызов принят
# machine draft
modlink = МОДЛинк
# machine draft
the-battery-charge-reads-right-click-wit = Заряд батареи: { $a1 }%. <b>ПКМ</b> пустой рукой, чтобы извлечь её.
# machine draft
it-is-missing-a-battery-one-can = Батарея отсутствует, её можно установить, нажав по устройству энергоячейкой.
# machine draft
is-calling-you-left-click-this-to = { CAPITALIZE(CASE($a1, "nom")) } ({ $a2 }) вызывает вас! ЛКМ - принять вызов, ПКМ - отклонить.
# machine draft
text = { $a1 }{ $a2 }
    .gen = { CASE($a1, "gen") }{ $a2 }
    .dat = { CASE($a1, "dat") }{ $a2 }
    .acc = { CASE($a1, "acc") }{ $a2 }
    .ins = { CASE($a1, "ins") }{ $a2 }
    .pre = { CASE($a1, "pre") }{ $a2 }
    .gender = { GENDER($a1) }
