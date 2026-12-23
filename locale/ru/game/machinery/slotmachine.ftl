# machine draft
text = { $a1 } { $a2 }
# BandaStation: code/game/machinery/slotmachine.dm
spits-your-coin-back-out = { $a1 } выплевывает монету обратно!
# BandaStation: code/game/machinery/slotmachine.dm
coin-inserted = монета вставлена
# BandaStation: code/game/machinery/slotmachine.dm
holochips-only = принимаются только голочипы!
# machine draft
inserted = { $a1 } { $a2 } вставлен{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# BandaStation: code/game/machinery/slotmachine.dm
coins-only = принимаются только монеты!
# machine draft
already-linked-to = Уже связано с { CASE($a1, "ins") }!
# machine draft
no-bank-account-detected-on-id-card = На ID-карте не обнаружен банковский счёт!
# machine draft
insufficent-funds-for-potential-payout-m = Недостаточно средств для возможной выплаты. Необходимо минимум { $a1 } кредитов!
# machine draft
name-of-your-slot-machine-optional = Название вашего игрового автомата (необязательно)
# machine draft
slot-customization = Настройка слота
# machine draft
slot-machine = Игровой автомат
# machine draft
owned-by-draws-directly-from-account = Принадлежит { CASE($a1, "dat") }, списывает напрямую со счёта { CASE($a2, "gen") }.
# machine draft
you-link-the-slot-machine-to-s = Вы привязываете игровой автомат к счёту { CASE($a1, "gen") }.
# BandaStation: code/game/machinery/slotmachine.dm
error-please-empty-the-machine-balance-b = ОШИБКА! Пожалуйста, опустошите машину перед изменением способа оплаты.
# BandaStation: code/game/machinery/slotmachine.dm
now-using-coins = переключено на монеты
# BandaStation: code/game/machinery/slotmachine.dm
now-using-holochips = переключено на голочипы
# machine draft
machine-rigged = машина заминирована
# machine draft
the-bank-account-of-does-not-have = На банковском счёте { CASE($a1, "gen") } недостаточно средств для выплаты возможного приза, свяжитесь с ним, чтобы он пополнил счёт, или снизьте ставку!
# machine draft
not-enough-energy = Не хватает энергии!
# BandaStation: code/game/machinery/slotmachine.dm
pulls-the-lever-and-the-slot-machine = { $a1 } тянет рычаг и слот-машина начинает крутиться!
# BandaStation: code/game/machinery/slotmachine.dm
no-power = нет энергии!
# BandaStation: code/game/machinery/slotmachine.dm
machine-broken = машина сломана!
# BandaStation: code/game/machinery/slotmachine.dm
already-spinning = машина уже крутится!
# BandaStation: code/game/machinery/slotmachine.dm
insufficient-balance = недостаточно кредитов!
# machine draft
big-loser-prepare-for-your-special-prize = Большой неудачник! Приготовьтесь к особому призу!
# BandaStation: code/game/machinery/slotmachine.dm
jackpot-you-win = ДЖЕКПОТ! Вы выиграли { $a1 } { $a2 }!
# BandaStation: code/game/machinery/slotmachine.dm
congratulations-to-for-winning-the-jackp = Поздравляем { $a1 } с крупным выигрышем в { $a2 }!
# BandaStation: code/game/machinery/slotmachine.dm
big-winner-you-win-a-thousand = Большой выигрыш! Вы выиграли 1000{ $a1 }!
# BandaStation: code/game/machinery/slotmachine.dm
winner-you-win-four-hundred = Выигрыш! Вы выиграли 400{ $a1 }!
# BandaStation: code/game/machinery/slotmachine.dm
won-3-free-games = получено 3 фриспина!
# BandaStation: code/game/machinery/slotmachine.dm
no-luck = неудача!
