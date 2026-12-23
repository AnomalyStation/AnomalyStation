# machine draft
turn = { $a1 ->
         [off] Выключить
        *[on] Включить
    }
# machine draft
panel = { $a1 ->
         [Close] Закрыть панель
        *[Open] Открыть панель
    }
# machine draft
close-panel = закройте панель!
# machine draft
turned = { $a1 ->
         [on] включено
        *[off] выключено
    }
# machine draft
text = { CASE($a2, "nom") } (качество: { $a1 ->
        [Masterwork] шедевр
        [Supreme] высшее
        [Good] хорошее
        [Decent] приличное
        [Average] среднее
        [Ok] сойдёт
        [Poor] низкое
        [Ugly] уродливое
        [Cracked] с трещинами
       *[other] о боже, за что
    })
    .gen = { CASE($a2, "gen") } (качество: { $a1 ->
        [Masterwork] шедевр
        [Supreme] высшее
        [Good] хорошее
        [Decent] приличное
        [Average] среднее
        [Ok] сойдёт
        [Poor] низкое
        [Ugly] уродливое
        [Cracked] с трещинами
       *[other] о боже, за что
    })
    .dat = { CASE($a2, "dat") } (качество: { $a1 ->
        [Masterwork] шедевр
        [Supreme] высшее
        [Good] хорошее
        [Decent] приличное
        [Average] среднее
        [Ok] сойдёт
        [Poor] низкое
        [Ugly] уродливое
        [Cracked] с трещинами
       *[other] о боже, за что
    })
    .acc = { CASE($a2, "acc") } (качество: { $a1 ->
        [Masterwork] шедевр
        [Supreme] высшее
        [Good] хорошее
        [Decent] приличное
        [Average] среднее
        [Ok] сойдёт
        [Poor] низкое
        [Ugly] уродливое
        [Cracked] с трещинами
       *[other] о боже, за что
    })
    .ins = { CASE($a2, "ins") } (качество: { $a1 ->
        [Masterwork] шедевр
        [Supreme] высшее
        [Good] хорошее
        [Decent] приличное
        [Average] среднее
        [Ok] сойдёт
        [Poor] низкое
        [Ugly] уродливое
        [Cracked] с трещинами
       *[other] о боже, за что
    })
    .pre = { CASE($a2, "pre") } (качество: { $a1 ->
        [Masterwork] шедевр
        [Supreme] высшее
        [Good] хорошее
        [Decent] приличное
        [Average] среднее
        [Ok] сойдёт
        [Poor] низкое
        [Ugly] уродливое
        [Cracked] с трещинами
       *[other] о боже, за что
    })
    .gender = { GENDER($a2) }
# machine draft
rotate = Повернуть
