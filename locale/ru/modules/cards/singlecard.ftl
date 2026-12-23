# machine draft
checks-card = { CAPITALIZE(CASE($a1, "nom")) } проверяет свою карту.
# machine draft
the-card-reads = На карте написано: { $a1 }.
# machine draft
the-card-is-blank-write-on-it = Карта пуста. Напишите на ней ручкой.
# machine draft
you-scan-the-card-with-your-x = Вы сканируете карту рентгеновским зрением, и там написано: { $a1 }.
# machine draft
you-need-to-have-the-card-in = Чтобы проверить карту, она должна быть у вас в руке!
# machine draft
the-card-has-a-mark-on-the = На уголке карты есть метка { $a1 }!
# machine draft
rotate-counter-clockwise = Повернуть против часовой стрелки
# machine draft
flip-card = Перевернуть карту
# BandaStation: code/game/objects/structures/tables_racks.dm
deal-card = Раздать карты
# BandaStation: code/game/objects/structures/tables_racks.dm
deal-card-faceup = Раздать карты лицом
# machine draft
recycle-card = Утилизировать карту
# machine draft
combine-cards = Объединить карты
# machine draft
combine-cards-faceup = Соединить карты лицом вверх
# machine draft
write-on-card = Написать на карте
# machine draft
mark-card = Пометить карту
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
deals-a-card = сдаёт карту
# machine draft
you-put-a-mark-in-the-corner = Вы ставите { $a1 ->
        [red] красную
        [blue] синюю
        [black] чёрную
        [green] зелёную
        [yellow] жёлтую
        [orange] оранжевую
        [purple] фиолетовую
        [invisible] невидимую
       *[other] цветную
    } отметку в углу { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }. Жульничество ради победы!
# machine draft
flips-a-card = переворачивает карту
# machine draft
is-slitting-wrists-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } режет себе запястья при помощи { CASE($a3, "gen") }! Похоже, выпала несчастливая карта!
