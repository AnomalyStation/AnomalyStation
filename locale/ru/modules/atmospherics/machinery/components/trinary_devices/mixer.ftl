# machine draft
turned = { $a1 ->
        [on] включено
       *[off] выключено
    }
# machine draft
pressure-output-on-set-to-kpa = выходное давление: { $a1 } кПа
# machine draft
maximize-target-pressure = Давление на максимум
# machine draft
turn = { $a1 ->
    [off] Выключить
   *[on] Включить
 }
# machine draft
you-cannot-unwrench-turn-it-off-first = Нельзя открутить { CASE($a1, "acc") }, сначала выключите!
