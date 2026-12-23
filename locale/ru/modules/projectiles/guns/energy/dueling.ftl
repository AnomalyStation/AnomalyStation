# machine draft
set-your-gun-setting-and-move-steps = Выставьте настройку своего оружия и отойдите на { $a1 } { $a1 ->
        [one] шаг
       *[few] шага
        [many] шагов
    } от противника.
# machine draft
duel-finished-re-engaging-safety = Дуэль окончена. Предохранитель снова включён.
# machine draft
positions-invalid-please-move-to-valid-p = Позиции недопустимы. Перейдите на допустимые позиции на расстоянии ровно { $a1 } { $a1 ->
        [one] шаг
       *[few] шага
        [many] шагов
    } друг от друга, чтобы продолжить.
# machine draft
position-confirmed-confirm-readiness-by = Позиция подтверждена. Подтвердите готовность, один раз нажав на спусковой крючок.
# machine draft
readiness-confirmed-starting-countdown-c = Готовность подтверждена. Начинается обратный отсчёт. Начинайте стрельбу по нулевой отметке.
# machine draft
fire = Огонь!
# machine draft
text = { $a1 }!
# machine draft
pairing-established-pairing-code = Сопряжение установлено. Код сопряжения: { $a1 }
# machine draft
the-pairing-code-is = Код сопряжения: { $a1 }
# machine draft
is-currently-unpaired = { CAPITALIZE(CASE($a1, "nom")) } сейчас не сопряжён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-switch-setting-to-mode = Вы переключаете настройку { CASE($a1, "gen") } в режим { CASE($a2, "gen") }.
# machine draft
is-locked-wait-for-fire-signal-before = { CAPITALIZE(CASE($a1, "nom")) } заблокирован. Дождитесь сигнала ОГОНЬ перед стрельбой.
# machine draft
you-confirm-your-readiness = Вы подтверждаете свою готовность.
# machine draft
to-begin-the-duel-both-participants-need = Чтобы начать дуэль, оба участника должны держать парные дуэльные пистолеты.
# machine draft
safety-system-prevents-shooting-anyone-b = Система безопасности { CASE($a1, "gen") } не даёт стрелять ни в кого, кроме назначенного противника.
