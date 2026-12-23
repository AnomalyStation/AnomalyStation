# machine draft
moves-head-in-the-way-of-s = { CAPITALIZE(CASE($a1, "nom")) } подставляет { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } голову под лезвия { CASE($a3, "gen") }! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
but-fails-to-separate-head-from-body = ...но не удаётся отделить голову { CASE($a1, "gen") } от тела { CASE($a2, "gen") }! Ой!
# machine draft
gets-whacked-in-the-head-by-the = { CAPITALIZE(CASE($a1, "nom")) } получает удар по голове вращающимися лопастями { CASE($a2, "gen") }!
# machine draft
you-get-hit-in-the-head-by = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас по голове, и вы падаете!
# machine draft
youre-too-far-away-to-examine-s = Вы слишком далеко, чтобы осмотреть содержимое { CASE($a1, "gen") }! Зато можно полюбоваться, как оно чудесно вращается...
# machine draft
you-can-see-the-hanging-precariously-off = Вы видите, как { CAPITALIZE(CASE($a1, "nom")) } опасно свисает с порта зарядки...
# machine draft
click-it-with-a-screwdriver-to-eject = Нажмите на него отвёрткой, чтобы извлечь { CASE($a1, "acc") }.
# machine draft
wrench-it-on-a-tile-to-anchor = Закрепите гаечным ключом на плитке, чтобы закрепить и использовать космический ветер.
# machine draft
the-wind-turbine-is-currently-storing-kj = Ветрогенератор сейчас хранит { $a1 } кДж.
# BandaStation: code/modules/food_and_drinks/machinery/coffeemaker.dm
contains = { CAPITALIZE(CASE($a1, "nom")) } содержит:
# machine draft
text = - { CAPITALIZE($a1) }.
# machine draft
remove-the-first = сначала снимите { CASE($a1, "acc") }!
# machine draft
capacitor-removed = конденсатор снят
# machine draft
no-capacitor = нет конденсатора!
# machine draft
already-has-a-capacitor = конденсатор уже есть!
# machine draft
inserted-the = вставлено: { $a1 }
# machine draft
no-capacitor-inserted = конденсатор не вставлен!
# machine draft
already-charging-something = уже что-то заряжается!
# machine draft
not-rechargable = не перезаряжается!
# machine draft
has-finished-recharging = { CAPITALIZE(CASE($a1, "nom")) } завершает перезарядку!
