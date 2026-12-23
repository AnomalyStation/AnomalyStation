# machine draft
eats-if-it-is-signaled-will-die = { CAPITALIZE(CASE($a1, "nom")) } съедает { CASE($a2, "acc") }! Если подать сигнал, { CAPITALIZE(CASE($a3, "nom")) } умр{ GENDER($a3) ->
       *[male] ёт
        [female] ёт
        [neuter] ёт
        [plural] ут
    }!
# machine draft
s-receives-a-signal-killing-instantly = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } получает сигнал и мгновенно убивает { CASE($a3, "acc") }!
# machine draft
recharging = перезарядка!
# machine draft
signaled = сигнал подан
# machine draft
you-transfer-the-frequency-and-code-of = Вы переносите частоту и код { CASE($a1, "gen") } на { CASE($a2, "acc") }
# machine draft
still-recharging = всё ещё перезаряжается...
# machine draft
beep-beep-beep = *бип* *бип* *бип*
# machine draft
as-you-open-you-accidentally-press-a = Когда вы открываете { CASE($a1, "acc") }, вы случайно нажимаете кнопку на { CASE($a2, "pre") }!
