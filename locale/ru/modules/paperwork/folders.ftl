# machine draft
begins-filing-an-imaginary-death-warrant = { CAPITALIZE(CASE($a1, "nom")) } начинает оформлять воображаемый смертный приговор! Похоже, { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a2) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
right-click-to-remove = <b>Щёлкните правой кнопкой</b>, чтобы убрать { CASE($a1, "acc") }.
# machine draft
insert-into = Вставить в { CASE($a1, "acc") }
# BandaStation: code/game/objects/items/cards_ids.dm
insert = Вставить
# BandaStation: code/modules/loadout/loadout_items.dm
rename = Переименовать
# machine draft
cut-apart = Разрезать
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
folder = папка { $a1 }
# machine draft
text = {" "}- '{ $a1 }'
# machine draft
empty-first = сначала опустошите { CASE($a1, "acc") }!
# machine draft
cut-apart-2 = разрезано
