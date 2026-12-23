# machine draft
s-time-is-up = Время { CASE($a1, "gen") } вышло!
# machine draft
the-timer-is = Таймер: { $a1 }.
# machine draft
counting-down-from = обратный отсчёт с { $a1 }
# machine draft
set-for-seconds = установлено на { $a1 } { $a1 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }
# machine draft
beep-beep-beep = *бип* *бип* *бип*
# machine draft
looks-at-the-timer-and-decides-fate = { CAPITALIZE(CASE($a1, "nom")) } смотрит на таймер и решает свою судьбу! Это похоже на попытку самоубийства!
