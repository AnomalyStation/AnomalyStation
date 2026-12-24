# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
enter-the-custom-name-for-this-beacon = Введите новое название для маяка
# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
beacon-reclassification = Реклассификация маяка
# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
beacon-renamed = маяк переименован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locked = заблокирован
# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
khz-is-printed-on-the-side = На корпусе написана рабочая частота: '{ $a1 } кГц'.
# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
the-blinking-red-light-on-the-front = Мигающая красная лампа на передней панели указывает на то, что маяк ЗАБЛОКИРОВАН.
# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
the-blinking-green-light-on-the-front = Мигающая зеленая лампа на передней панели указывает на то, что маяк доступен для навигации.
# BandaStation: code/modules/shuttle/misc/spaceship_navigation_beacon.dm
the-backside-has-instructions-in-various = На задней панели есть инструкции на множестве галактических языков, подробно описывающих как установить прибор <b>руками</b> без специальных инструментов.
# BandaStation: modular_bandastation/translations/public/ru_names/radio_navigation_gigabeacon.toml
radio-navigation-gigabeacon = радионавигационный гигамаяк
    .gen = радионавигационного гигамаяка
    .dat = радионавигационному гигамаяку
    .acc = радионавигационный гигамаяк
    .ins = радионавигационным гигамаяком
    .pre = радионавигационном гигамаяке
    .gender = male
# machine draft
a-device-that-constantly-transmits-its-p = Устройство, постоянно передающее своё положение на нескольких распространённых морских навигационных частотах. Используется для создания навигационных точек для шаттлов в неисследованных и неосвоенных районах.
# machine draft
text = { $a1 } { $a2 }-{ $a3 }
    .gen = { CASE($a1, "gen") } { $a2 }-{ $a3 }
    .dat = { CASE($a1, "dat") } { $a2 }-{ $a3 }
    .acc = { CASE($a1, "acc") } { $a2 }-{ $a3 }
    .ins = { CASE($a1, "ins") } { $a2 }-{ $a3 }
    .pre = { CASE($a1, "pre") } { $a2 }-{ $a3 }
    .gender = { GENDER($a1) }
# machine draft
edit-beacon-name = Изменить название маяка
# machine draft
lock-unlock-beacon = Запереть или отпереть маяк
# machine draft
text-2 = { CASE($a1, "nom") } { $a2 }
    .gen = { CASE($a1, "gen") } { $a2 }
    .dat = { CASE($a1, "dat") } { $a2 }
    .acc = { CASE($a1, "acc") } { $a2 }
    .ins = { CASE($a1, "ins") } { $a2 }
    .pre = { CASE($a1, "pre") } { $a2 }
    .gender = { GENDER($a1) }
# machine draft
sector-grid-coordinates-east-north = { CAPITALIZE(CASE($a1, "nom")) }, сектор { $a2 }, { $a3 }, координаты сетки: { $a4 } на восток, { $a5 } на север.
# machine draft
beacon-locked = Маяк заблокирован
# machine draft
beacon-operational = Маяк работает
