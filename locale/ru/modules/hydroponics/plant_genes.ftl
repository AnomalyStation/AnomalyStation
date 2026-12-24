# machine draft
is-squashed = { CAPITALIZE(CASE($a1, "nom")) } раздавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-hear-a-smack = Вы слышите хлопок.
# machine draft
you-feel-energized-as-you-bite-into = Вы чувствуете прилив сил, откусывая { CASE($a1, "acc") }.
# machine draft
your-batteries-are-recharged = Ваши батареи заряжены!
# machine draft
you-slip-through-spacetime = Вы проскальзываете сквозь пространство-время!
# machine draft
you-need-five-lengths-of-cable-to = Нужно пять отрезков кабеля, чтобы сделать батарею { CASE($a1, "gen") }!
# machine draft
you-add-some-cable-to-and-slide = Вы добавляете немного кабеля в { CASE($a1, "acc") } и вставляете его в корпус батареи.
# machine draft
you-are-pricked-by = Вас колет { CASE($a1, "ins") }!
# machine draft
the-is-overtaken-by = { CAPITALIZE(CASE($a1, "nom")) } захвачен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { CASE($a2, "ins") }!
# machine draft
the-spreads = { CAPITALIZE(CASE($a1, "nom")) } распространяется!
# machine draft
lets-out-burst-of-laughter = { CAPITALIZE(CASE($a1, "nom")) } разражается смехом.
# machine draft
releases-freezing-air-consuming-its-nutr = { CAPITALIZE(CASE($a1, "nom")) } выпускает морозный воздух, расходуя питательные вещества, чтобы нагреть содержимое.
# machine draft
releases-a-blast-of-hot-air-consuming = { CAPITALIZE(CASE($a1, "nom")) } выпускает струю горячего воздуха, расходуя питательные вещества, чтобы охладить содержимое.
# machine draft
smudge = пятно ({ $a1 })
    .gen = пятна ({ $a1 })
    .dat = пятну ({ $a1 })
    .acc = пятно ({ $a1 })
    .ins = пятном ({ $a1 })
    .pre = пятне ({ $a1 })
    .gender = neuter
# machine draft
battery = батарея ({ $a1 })
    .gen = батареи ({ $a1 })
    .dat = батарее ({ $a1 })
    .acc = батарею ({ $a1 })
    .ins = батареей ({ $a1 })
    .pre = батарее ({ $a1 })
    .gender = female
# machine draft
a-rechargeable-plant-based-power-cell-th = Перезаряжаемый растительный элемент питания. Ёмкость этого - { $a1 }, и глотать его не стоит.
# machine draft
text = { CASE($a1, "nom") } ({ CASE($a2, "nom") })
    .gen = { CASE($a1, "gen") } ({ CASE($a2, "nom") })
    .dat = { CASE($a1, "dat") } ({ CASE($a2, "nom") })
    .acc = { CASE($a1, "acc") } ({ CASE($a2, "nom") })
    .ins = { CASE($a1, "ins") } ({ CASE($a2, "nom") })
    .pre = { CASE($a1, "pre") } ({ CASE($a2, "nom") })
    .gender = { GENDER($a1) }
# machine draft
make-battery = Сделать батарею из { CASE($a1, "gen") }
