# BandaStation: code/datums/elements/disarm_attack.dm
you-can-use-it-to-shove-people = Вы можете использовать это для <b>толкания</b>, нажимая <b>ПКМ</b>.
# machine draft
shove = Толкнуть
# machine draft
text = { $a1 }
    .gen = { CASE($a1, "gen") }
    .dat = { CASE($a1, "dat") }
    .acc = { CASE($a1, "acc") }
    .ins = { CASE($a1, "ins") }
    .pre = { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
