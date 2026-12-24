# machine draft
token = Жетон: { $a1 }
# machine draft
account-not-found = Счёт "{ $a1 }" не найден.
# machine draft
you-cannot-send-virtual-money-to-real = Вы не можете отправить виртуальные деньги на настоящие счета.
# machine draft
the-app-is-unable-to-withdraw-from = Приложение не может снять деньги с этой карты.
# machine draft
you-need-to-enter-your-transfer-targets = Вам нужно ввести платёжный токен получателя перевода.
# machine draft
you-need-to-specify-how-much-youre = Нужно указать, сколько вы отправляете.
# machine draft
you-cant-send-to-yourself = Вы не можете отправить { CASE($a1, "acc") } себе.
# machine draft
you-cannot-afford-it = Вы не можете себе этого позволить.
# machine draft
you-received-s-reason-transfer-from = Вы получили { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }. Причина: перевод от { CASE($a3, "gen") }
# machine draft
you-send-s-to-now-you-have = Вы отправляете { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } на счёт { CASE($a3, "gen") }. Теперь у вас { $a4 } { $a4 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
# machine draft
the-app-cant-find-who-youre-trying = Приложение не может найти получателя платежа. Вы правильно ввели платёжный токен?
