# machine draft
remains-until-speedy-delivery-bonus-lost = <b>{ $a1 }</b> остаётся до потери бонуса за быструю доставку в размере <b>{ $a2 }</b> { $a2 ->
        [one] кредита
        [few] кредитов
       *[many] кредитов
    }.
# machine draft
scan-this-in-the-cargo-shuttle-with = Отсканируйте это на грузовом шаттле экспортным сканером, чтобы зарегистрировать свой банковский счёт для чаевых за обработку: <b>{ $a1 }</b> { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# BandaStation: code/game/machinery/civilian_bounty/bounty_cube.dm
is-unsent-in = { CAPITALIZE(CASE($a1, "nom")) } лежит неотправленным в { $a2 }.
# machine draft
text = { CASE($a3, "nom") } на { $a1 } кр.
    .gen = { CASE($a3, "gen") } на { $a1 } кр.
    .dat = { CASE($a3, "dat") } на { $a1 } кр.
    .acc = { CASE($a3, "acc") } на { $a1 } кр.
    .ins = { CASE($a3, "ins") } на { $a1 } кр.
    .pre = { CASE($a3, "pre") } на { $a1 } кр.
    .gender = { GENDER($a3) }
# BandaStation: code/game/machinery/civilian_bounty/bounty_cube.dm
the-sales-tag-indicates-it-was-s = {" "}Торговая бирка показывает, что этот куб-награда для <i>{ $a1 } ({ $a2 })</i> за выполнение заказа "<i>{ $a3 }</i>" .
# machine draft
you-arent-eligible-to-use-this = Вы не можете этим пользоваться!
# machine draft
it-cant-detect-your-bank-account = Он не обнаруживает ваш банковский счёт.
# machine draft
text-2 = { WORD($a1) }{ WORD($a2) }
