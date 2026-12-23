# machine draft
blobs-to-win = Блобов до победы: { $a1 }/{ $a2 }
# machine draft
text = { CASE($a2, "nom") } ({ $a1 })
    .gen = { CASE($a2, "gen") } ({ $a1 })
    .dat = { CASE($a2, "dat") } ({ $a1 })
    .acc = { CASE($a2, "acc") } ({ $a1 })
    .ins = { CASE($a2, "ins") } ({ $a1 })
    .pre = { CASE($a2, "pre") } ({ $a1 })
    .gender = { GENDER($a2) }
# machine draft
blob-telepathy = <b>[Телепатия блоба] { $a1 }</b> { $a2 }
