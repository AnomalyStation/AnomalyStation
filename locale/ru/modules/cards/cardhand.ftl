# machine draft
there-are-cards = Карт: { $a1 }.
# machine draft
the-hand-contains-a = В руке: { $a1 }
# machine draft
you-scan-the-cardhand-with-your-x = Вы сканируете рентгеновским зрением карточную руку, и там: { $a1 }
# machine draft
there-is-a-mark-on-the-corner = На углу карты в руке карт стоит отметка { $a1 }!
# machine draft
checks-cards = { CAPITALIZE(CASE($a1, "nom")) } проверяет карты { CASE($a2, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
deal-card = Раздать карты
# BandaStation: code/game/objects/structures/tables_racks.dm
deal-card-faceup = Раздать карты лицом
# machine draft
recycle-cards = Утилизировать карты
# machine draft
combine-cards = Объединить карты
# machine draft
combine-cards-faceup = Соединить карты лицом вверх
# machine draft
puts-card-in-deck = кладёт карту в колоду
# machine draft
is-stacked-too-high = { CAPITALIZE(CASE($a1, "nom")) } сложен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } слишком высоко!
# machine draft
you-cant-hold-any-more-cards-in = Вы не можете держать в руке больше карт!
# machine draft
is-slitting-wrists-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } режет себе запястья при помощи { CASE($a3, "gen") }! Похоже, выпала паршивая рука!
