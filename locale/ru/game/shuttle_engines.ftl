# machine draft
is-unbolted-from-the-floor-it-needs = { CAPITALIZE(CASE($a1, "nom")) } не прикручен к полу. Для установки его нужно прикрутить гаечным ключом.
# machine draft
is-bolted-to-the-floor-and-can = { CAPITALIZE(CASE($a1, "nom")) } прикручен к полу, его можно открутить гаечным ключом. Чтобы завершить установку, приварите его к полу.
# machine draft
is-welded-to-the-floor-and-can = { CAPITALIZE(CASE($a1, "nom")) } приварен к полу, его можно отварить. Сейчас он полностью установлен.
# machine draft
weld-to-floor = Приварить к полу
# machine draft
unweld-from-floor = Отварить от пола
# machine draft
wrench-to-floor = Прикрутить к полу
# machine draft
unwrench-from-floor = Открутить от пола
# machine draft
starts-to-weld-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } начинает приваривать { CASE($a2, "acc") } к полу.
# machine draft
you-start-to-weld-to-the-floor = Вы начинаете приваривать { CASE($a1, "acc") } к полу...
# machine draft
you-hear-welding = Вы слышите звук сварки.
# machine draft
starts-to-cut-free-from-the-floor = { CAPITALIZE(CASE($a1, "nom")) } начинает отваривать { CASE($a2, "acc") } от пола.
# machine draft
you-start-to-cut-free-from-the = Вы начинаете отрезать { CASE($a1, "acc") } от пола...
# machine draft
you-cut-free-from-the-floor = Вы отрезаете { CASE($a1, "acc") } от пола.
# machine draft
is-welded-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } приварен{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    } к полу!
# machine draft
needs-to-be-wrenched-to-the-floor = { CAPITALIZE(CASE($a1, "acc")) } нужно прикрутить к полу!
# machine draft
you-weld-to-the-floor = Вы привариваете { CASE($a1, "acc") } к полу.
