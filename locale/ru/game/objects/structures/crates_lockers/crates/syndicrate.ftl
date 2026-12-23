# machine draft
locked = заперто!
# machine draft
the-syndicrates-anti-tamper-system-activ = Срабатывает противовзломная система синдиящика!
# machine draft
you-twist-the-key-into-both-locks = Вы поворачиваете ключ сразу в обоих замках, открывая ящик.
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [unlocks] отпирает
        *[locks] запирает
    } { CASE($a3, "acc") }.
# machine draft
you = Вы { $a1 ->
         [unlocked] отпираете
        *[locked] запираете
    } { CASE($a2, "acc") }.
# machine draft
unlock-syndicrate = Разблокировать Синдикейс
