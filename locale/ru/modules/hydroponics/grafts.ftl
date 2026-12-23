# machine draft
scan-graft = Сканировать трансплантат
# machine draft
plant-graft = привой растения
    .gen = привоя растения
    .dat = привою растения
    .acc = привой растения
    .ins = привоем растения
    .pre = привое растения
    .gender = male
# machine draft
a-carefully-cut-graft-off-of-a = Аккуратно срезанный привой со свежевыращенного растения. Его можно привить другому растению, чтобы передать ему уникальные черты.
# machine draft
name-plant = { CASE($a1, "nom") } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
