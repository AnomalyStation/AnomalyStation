# BandaStation: code/game/machinery/slotmachine.dm
no-power = нет энергии!
# machine draft
alloy-stacks-not-allowed = стопки сплава не допускаются
# machine draft
materials-in-stack-are-worthless = материалы в стопке бесполезны
# machine draft
is-stuck-in-hand = { CAPITALIZE(CASE($a1, "nom")) } застрял{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } в руке!
# machine draft
no-id-found = ID не найден
# machine draft
no-bank-account-detected = Банковский счёт не обнаружен!
# machine draft
not-enough-materials-on-the-market-to = На рынке недостаточно материалов для покупки!
# machine draft
there-arent-enough-sheets-on-the-market = На рынке недостаточно листов! Дождитесь, пока будет продано больше листов, прежде чем добавлять ещё.
# machine draft
there-are-already-10-stacks-of-sheets = В заказе уже 10 стопок листов! Дождитесь их прибытия, прежде чем заказывать ещё.
# machine draft
order-exceeds-available-budget-please-se = Заказ превышает доступный бюджет! Отправьте его, прежде чем покупать больше.
# machine draft
not-enough-money-to-start-purchase = Недостаточно денег, чтобы начать покупку!
# BandaStation: code/modules/bitrunning/objects/vendor.dm
thank-you-for-your-purchase-it-will = Благодарим вас за покупку! Товар прибудет следующим грузовым рейсом!
# machine draft
is-currently-liquid-its-value-is-based = { CAPITALIZE(CASE($a1, "nom")) } сейчас жидк{ GENDER($a1) ->
       *[male] ий
        [female] ая
        [neuter] ое
        [plural] ие
    }! Его стоимость зависит от рыночной цены.
# machine draft
s-value-is-still-before-its-value = Стоимость { CASE($a1, "gen") } пока <b>зафиксирована</b>. <b>Продайте это</b>, чтобы превратить стоимость в деньги!
# machine draft
locked-in = заперт внутри
# machine draft
sell-it = Продать
# machine draft
is-worth-from-selling-sheets-of = { CAPITALIZE(CASE($a1, "nom")) } стоит { $a2 } { $a3 } за продажу { $a4 } { $a4 ->
        [one] лист
       *[few] листа
        [many] листов
    } { CASE($a5, "gen") }.
# machine draft
is-starting-to-become-liquid = { CAPITALIZE(CASE($a1, "nom")) } начинает превращаться в жидкость!
# machine draft
becomes-liquid = { CAPITALIZE(CASE($a1, "nom")) } становится жидким{ GENDER($a1) ->
       *[male] {""}
        [female] и
        [neuter] м
        [plural] и
    }!
# machine draft
you-have-created-a-stock-block-worth = Вы создали биржевой блок стоимостью { $a1 } { $a2 }! Продайте его, пока он не стал ликвидным!
