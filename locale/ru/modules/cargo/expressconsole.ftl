# machine draft
you-the-interface = Вы { $a1 ->
        [lock] блокируете
       *[unlock] разблокируете
    } интерфейс.
# machine draft
lock = замок
# machine draft
unlock = отпереть
# machine draft
already-upgraded = уже улучшено!
# machine draft
is-already-linked-to = { CAPITALIZE(CASE($a1, "nom")) } уже связан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с { CASE($a2, "ins") }.
# machine draft
swipes-through = { CAPITALIZE(CASE($a1, "nom")) } проводит { CASE($a2, "ins") } через { CASE($a3, "acc") }!
# machine draft
you-change-the-routing-protocols-allowin = Вы меняете протоколы маршрутизации, позволяя грузовой капсуле приземляться в любом месте станции.
# machine draft
no-beacon-found = Маяк не найден
# machine draft
print-beacon-for = Напечатать маяк для { CASE($a1, "gen") } { CASE($a2, "gen") }
# machine draft
print-beacon-for-2 = Напечатать маяк за { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } ({ $a3 })
# machine draft
sales-are-near-instantaneous-please-choo = Продажи происходят почти мгновенно, выбирайте внимательно.
# machine draft
beacon-error-beacon-missing = ОШИБКА МАЯКА: МАЯК ОТСУТСТВУЕТ
# machine draft
beacon-error-must-be-exposed = ОШИБКА МАЯКА: ДОЛЖЕН БЫТЬ ОТКРЫТ
# machine draft
supply-pod-beacon = Маяк грузового стручка №{ $a1 }
# machine draft
railgun-recalibrating-stand-by = Рельсотрон перекалибруется. Ожидайте.
# machine draft
error-small-crates-may-only-be-purchased = ОШИБКА: Малые ящики могут приобретать только частные счета.
# machine draft
you-insert-the-disk-into-allowing-for = Вы вставляете диск в { CASE($a1, "acc") }, открывая доступ к продвинутым средствам доставки припасов.
# machine draft
error-r0uting-pro7o-ol-malf-ct-on = (&!#@ОШИБКА: R0UTING_#PRO7O&OL СБОЙ(*CT#ON. $UG%ESTE@ ДЕЙ5ТВ#Е: !^/PULS3-%E)ET CIR*)ITB%ARD.
# machine draft
express-supply-console = консоль экспресс-поставок
    .gen = консоли экспресс-поставок
    .dat = консоли экспресс-поставок
    .acc = консоль экспресс-поставок
    .ins = консолью экспресс-поставок
    .pre = консоли экспресс-поставок
    .gender = female
# machine draft
this-console-allows-the-user-to-purchase = Эта консоль позволяет заказать посылку, которая прибудет в 40 раз быстрее: это стало возможным благодаря новой «1500-мм орбитальной рельсовой пушке» от Nanotrasen. Все покупки практически мгновенны - выбирайте внимательно
