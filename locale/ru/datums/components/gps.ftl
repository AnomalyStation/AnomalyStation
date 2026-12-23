# machine draft
alt-click-to-switch-it = Alt-клик, чтобы { $a1 ->
        [off] выключить
       *[on] включить
    } его.
# machine draft
its-busted = Сломано!
# machine draft
is-no-longer-tracking-or-visible-to = { CAPITALIZE(CASE($a1, "nom")) } больше не отслеживается и не виден другим GPS-устройствам.
# machine draft
is-now-tracking-and-visible-to-other = { CAPITALIZE(CASE($a1, "nom")) } теперь отслеживается и виден другим GPS-устройствам.
# machine draft
fizzles-weakly = { CAPITALIZE(CASE($a1, "nom")) } слабо шипит.
# machine draft
enter-the-desired-tag = Введите нужный тег
# machine draft
gps-tag = GPS-метка
# machine draft
text = { CASE($a1, "nom") } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
