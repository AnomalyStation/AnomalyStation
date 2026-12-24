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
name-plant = { CASE($a1, "nom") } ({ CASE($a2, "nom") })
    .gen = { CASE($a1, "gen") } ({ CASE($a2, "nom") })
    .dat = { CASE($a1, "dat") } ({ CASE($a2, "nom") })
    .acc = { CASE($a1, "acc") } ({ CASE($a2, "nom") })
    .ins = { CASE($a1, "ins") } ({ CASE($a2, "nom") })
    .pre = { CASE($a1, "pre") } ({ CASE($a2, "nom") })
    .gender = { GENDER($a1) }
