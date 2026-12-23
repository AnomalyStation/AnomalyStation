# machine draft
flashes-a-message-noting-that-the-order = { CAPITALIZE(CASE($a1, "nom")) } выводит сообщение о том, что заказ обрабатывается { CASE($a2, "ins") }.
# machine draft
flashes-a-message-noting-the-order-is-2 = { CAPITALIZE(CASE($a1, "nom")) } выводит сообщение о том, что заказ запускается в вашу точку. Прямо здесь, прямо сейчас!
# machine draft
markets = Рынки
# machine draft
restocked = { CAPITALIZE(CASE($a1, "nom")) } пополнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
flashes-a-message-noting-that-the-order-2 = { CAPITALIZE(CASE($a1, "nom")) } выводит сообщение: заказ будет телепортирован в локацию «{ $a2 }» через 60 секунд.
# machine draft
flashes-a-message-noting-the-order-is = { CAPITALIZE(CASE($a1, "nom")) } выводит сообщение: заказ запускают к станции { $a2 ->
        [north] с севера
        [south] с юга
        [east] с востока
        [west] с запада
       *[other] с направления { $a2 }
    }.
