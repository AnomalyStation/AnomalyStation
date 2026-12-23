# machine draft
you-scan-the-deck-with-your-x = Вы сканируете колоду рентгеновским зрением, и верхняя карта: { $a1 }.
# machine draft
the-top-card-of-the-deck-has = На углу верхней карты колоды стоит отметка { $a1 }!
# machine draft
click-and-drag-the-deck-to-yourself = Нажмите и перетащите колоду на себя, чтобы подобрать.
# machine draft
recycle-mode = Режим утилизации
# machine draft
dealer-mode = Режим дилера
# machine draft
shuffle = Тасовать
# machine draft
draw-card = Взять карту
# machine draft
draw-card-faceup = Взять карту лицом вверх
# machine draft
recycle-card = Утилизировать карту
# machine draft
recycle-cards = Утилизировать карты
# machine draft
shuffles-the-deck = тасует колоду
# machine draft
there-are-no-more-cards-to-draw = Карт для вытягивания больше нет!
# machine draft
draws-a-card = тянет карту
# machine draft
you-must-hold-the-with-both-hands = Чтобы тасовать, нужно держать { CASE($a1, "acc") } обеими руками.
# machine draft
is-stacked-too-high = { CAPITALIZE(CASE($a1, "nom")) } сложен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } слишком высоко!
# machine draft
puts-in-deck = кладёт { $a1 ->
        [card] карту
       *[cards] карты
    } в колоду
# machine draft
is-forced-to-play-52-card-pickup = { CAPITALIZE(CASE($a1, "nom")) } вынужден{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } играть в «52 карты подбирай»!
# machine draft
you-are-forced-to-play-52-card = Вы вынуждены играть в «52 карты подбирай».
# machine draft
is-slitting-wrists-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } режет себе запястья при помощи { CASE($a3, "gen") }! Похоже, удача отвернулась!
