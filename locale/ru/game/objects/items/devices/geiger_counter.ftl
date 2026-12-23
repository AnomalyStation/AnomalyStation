# machine draft
alt-click-it-to-clear-stored-radiation = Alt-клик, чтобы сбросить накопленные уровни радиации.
# machine draft
ambient-radiation-level-count-reports-th = Счётчик фонового излучения сообщает, что всё в порядке.
# machine draft
ambient-radiation-levels-slightly-above = Фоновый уровень радиации немного выше среднего.
# machine draft
ambient-radiation-levels-above-average = Фоновый уровень радиации выше среднего.
# machine draft
ambient-radiation-levels-highly-above-av = Фоновый уровень радиации значительно выше среднего.
# machine draft
ambient-radiation-levels-reaching-critic = Фоновый уровень радиации достигает критического!
# machine draft
switch = { $a1 ->
         [on] включить
        *[off] выключить
    }
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# BandaStation: code/modules/clothing/belts/polymorph_belt.dm
scans-with = { CAPITALIZE($a1) } просканировал { $a2 } через { $a3 }.
# machine draft
you-scan-s-radiation-levels-with = Вы сканируете уровень радиации { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }...
# machine draft
is-free-of-radioactive-contamination = { CAPITALIZE($a1) } { $a2 ->
         [Subject] Субъект свободен
        *[Target] Цель свободна
    } от радиоактивного заражения.
# machine draft
subject = Субъект
# BandaStation: code/modules/antagonists/revolution/revolution.dm
target = Цель
# machine draft
must-be-on-to-reset-its-radiation = { CAPITALIZE(CASE($a1, "nom")) } должен быть включён, чтобы сбросить уровень радиации!
# machine draft
you-flush-s-radiation-counts-resetting-i = Вы сбрасываете счётчик радиации { CASE($a1, "gen") } до нормы.
