# machine draft
deposited-the-is-now = { CAPITALIZE(CASE($a1, "nom")) } внесено! { CAPITALIZE(CASE($a2, "nom")) } теперь { $a3 } { $a4 }.
# machine draft
insufficient-power-halting-siphon = Недостаточно энергии. Откачка остановлена.
# machine draft
depleted-halting-siphon = { CAPITALIZE(CASE($a1, "nom")) } истощён. Откачка прекращена.
# machine draft
redit-withdrawal-underway-in = { $a1 ->
        [C] Идёт снятие кредитов
       *[other] Идёт несанкционированное снятие кредитов
    } в { CASE($a2, "pre") }{ $a3 }
# machine draft
unauthorized-c = Несанкционированный д
# machine draft
siphon-of-station-has-begun = Откачка станции { $a1 } началась!
# machine draft
error-console-not-in-reach-of-station = Ошибка: Консоль вне досягаемости станции, вывод средств невозможен.
# machine draft
station-withdrawal-halted = Вывод станцией { CASE($a1, "ins") } остановлен.
# machine draft
error-console-not-in-reach-of-station-2 = Ошибка: консоль вне зоны досягаемости станции. Откачка остановлена.
# BandaStation: modular_bandastation/translations/public/ru_names/bank_machine.toml
bank-machine = банкомат
    .gen = банкомата
    .dat = банкомату
    .acc = банкомат
    .ins = банкоматом
    .pre = банкомате
    .gender = male
# machine draft
a-machine-used-to-deposit-and-withdraw = Аппарат для внесения и снятия средств станции.
