# machine draft
speaks-to-you = { CAPITALIZE(CASE($a1, "nom")) } говорит с вами...
# machine draft
this-song-has-lines-and-a-tempo = "В этой песне <b>{ $a1 }</b> { $a1 ->
        [one] строка
       *[few] строки
        [many] строк
    } и темп <b>{ $a2 }</b>."
# machine draft
multiplying-these-together-gives-a-song = "Умножение этих значений даёт длину песни <b>{ $a1 }</b>."
# machine draft
to-get-a-finishing-effect-from-your = "Чтобы получить завершающий эффект от { CASE($a1, "gen") }, ваши песни должны заканчиваться длиной <b>{ $a2 }</b>."
