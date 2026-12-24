# machine draft
faction = Фракция: { WORD($a1) }
# machine draft
cost = Цена: { $a1 }
# machine draft
type = Тип: { WORD($a1) } - { WORD($a2) }
# machine draft
power-resolve = Сила/Решимость: { $a1 }/{ $a2 }
# machine draft
ruleset = Набор правил: { $a1 }
# machine draft
trading-card = Коллекционная карта
# machine draft
its-the-back-of-a-trading-card = Это рубашка карточки... не подглядывать!
# machine draft
this-pile-has-too-many-cards-for = В этой стопке слишком много карт для обычной колоды!
# machine draft
you-turn-the-card-over = Вы переворачиваете карту.
# machine draft
has-cards-inside = В { CASE($a1, "pre") } { $a2 } { $a2 ->
        [one] карта
       *[few] карты
        [many] карт
    }.
# machine draft
draws-a-card-from = { CAPITALIZE(CASE($a1, "nom")) } берёт карту из { CASE($a2, "gen") }!
# machine draft
you-draw-a-card-from = Вы берёте карту из { CASE($a1, "gen") }!
# machine draft
shuffles = { CAPITALIZE(CASE($a1, "nom")) } тасует { CASE($a2, "acc") }!
# machine draft
you-shuffle = Вы тасуете { CASE($a1, "acc") }!
# machine draft
wow-check-out-these-cards = Ого! Посмотрите на эти карты!
# machine draft
and-it-came-with-a-flipper-too = ...и в нём ещё и монетка для подбрасывания!
