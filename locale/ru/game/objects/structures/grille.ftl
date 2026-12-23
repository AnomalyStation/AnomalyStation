# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
screws = вкручивает
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
cut = разрезаете
# machine draft
unscrewed = отвинчено
# machine draft
you-move-out-of-the-way = Вы убираете { CASE($a1, "acc") } с дороги.
# machine draft
theres-still-too-much-stuff-in-the = На пути всё ещё слишком много вещей!
# machine draft
hits = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") }.
# machine draft
mangles = { CAPITALIZE(CASE($a1, "nom")) } калечит { CASE($a2, "acc") }.
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [unfastens] откручивает
        *[fastens] прикручивает
    } { CASE($a3, "acc") }.
# machine draft
you-fasten-to-the-floor = Вы крепите { CASE($a1, "acc") } к полу.
# machine draft
you-unfasten-from-the-floor = Вы откручиваете { CASE($a1, "acc") } от пола.
# machine draft
rebuilds-the-broken-grille = { CAPITALIZE(CASE($a1, "nom")) } восстанавливает сломанную решётку.
# machine draft
you-rebuild-the-broken-grille = Вы восстанавливаете сломанную решётку.
# machine draft
you-need-at-least-two-sheets-of = Для этого нужно как минимум два листа стекла!
# machine draft
needs-to-be-fastened-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } сначала нужно закрепить на полу!
# machine draft
there-is-already-a-window-there = Там уже есть окно!
# machine draft
you-start-placing-the-window = Вы начинаете устанавливать окно...
# BandaStation: code/modules/food_and_drinks/machinery/griddle.dm
you-place-on = Вы помещаете { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# machine draft
grille-rebuilt = решётка восстановлена
# machine draft
window-already-here = окно уже здесь!
# machine draft
its-secured-in-place-with-the-rods = Закреплено на месте <b>винтами</b>. Прутья, похоже, можно <b>перекусить</b>.
# machine draft
the-anchoring-screws-are-the-rods-look = Крепёжные винты <b>выкручены</b>. Прутья, похоже, можно <b>перекусить</b>.
# machine draft
anchor = Закрепить
# machine draft
deconstruct = Разобрать
# machine draft
unanchor = Открепить
# machine draft
some-things = кое-какие вещи
    .gen = кое-каких вещей
    .dat = кое-каким вещам
    .acc = кое-какие вещи
    .ins = кое-какими вещами
    .pre = кое-каких вещах
    .gender = plural
