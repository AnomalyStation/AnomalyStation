# machine draft
you-begin-righting = Вы начинаете поднимать { CASE($a1, "acc") }.
# machine draft
you-must-first-secure = Сначала нужно закрепить { CASE($a1, "acc") }.
# machine draft
does-not-accept = { CAPITALIZE(CASE($a1, "nom")) } не принимает { CASE($a2, "acc") }!
# machine draft
cant-accept-any-more = { CAPITALIZE(CASE($a1, "nom")) } не может принять больше: { CASE($a2, "nom") }!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
is-stuck-in-your-hand = { CAPITALIZE($a1) } застревает на руке!
# machine draft
you-insert-into-s-input-compartment = Вы вставляете { CASE($a1, "acc") } во входной отсек { CASE($a2, "gen") }.
# machine draft
does-not-respond = { CAPITALIZE(CASE($a1, "nom")) } не отвечает.
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
refuses-some-items = { CAPITALIZE(CASE($a1, "nom")) } отказывается от некоторых предметов!
# machine draft
you-insert-dishes-into-s-compartment = Вы вставляете { $a1 } { $a1 ->
        [one] блюдо
       *[few] блюда
        [many] блюд
    } в отсек { CASE($a2, "gen") }.
# machine draft
you-loaded-items-in = Вы загрузили { $a1 } предметов в { CASE($a2, "acc") }{ $a3 }
# machine draft
and-are-rewarded = , и получаете { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# machine draft
vending-restock = Торговля: пополнение
# machine draft
yields = { CAPITALIZE(CASE($a1, "nom")) } выдаёт { $a2 }{ $a3 }!
# machine draft
and-some = {" "}и немного { CASE($a1, "gen") }
# machine draft
seems-to-resist-your-mental-grasp = { CAPITALIZE(CASE($a1, "nom")) }, похоже, сопротивляется вашей ментальной хватке!
# machine draft
several-free-goodies = несколько бесплатных гостинцев
# machine draft
a-free-goody = бесплатный гостинец
# machine draft
theres-nothing-to-restock = Пополнять нечего!
# machine draft
you-should-probably-unscrew-the-service = Наверное, сначала стоит открутить сервисную панель!
