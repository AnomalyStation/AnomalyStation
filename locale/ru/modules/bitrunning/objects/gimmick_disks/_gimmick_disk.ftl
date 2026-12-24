# BandaStation: code/modules/bitrunning/objects/gimmick_disks/_gimmick_disk.dm
select-a-gimmick-loadout = Выберите тематический набор снаряжения
# BandaStation: code/modules/bitrunning/objects/disks.dm
bitrunning-program = Программа битраннинга
# BandaStation: code/modules/bitrunning/objects/disks.dm
selected = выбрано
# machine draft
s = { CASE($a2, "nom") } из набора «{ $a1 }»
    .gen = { CASE($a2, "gen") } из набора «{ $a1 }»
    .dat = { CASE($a2, "dat") } из набора «{ $a1 }»
    .acc = { CASE($a2, "acc") } из набора «{ $a1 }»
    .ins = { CASE($a2, "ins") } из набора «{ $a1 }»
    .pre = { CASE($a2, "pre") } из набора «{ $a1 }»
    .gender = { GENDER($a2) }
