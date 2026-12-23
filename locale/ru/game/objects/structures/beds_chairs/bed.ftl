# BandaStation: code/game/objects/structures/tables_racks.dm
lays-down-on = { CAPITALIZE($a1) } ложится на { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-lay-down-on = Вы ложитесь на { CASE($a1, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
lays-down-on-2 = { CAPITALIZE($a1) } кладёт { CASE($a2, "acc") } на { CASE($a3, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
lays-you-down-on = { CAPITALIZE($a1) } кладёт вас на { CASE($a2, "acc") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
gets-up-from = { CAPITALIZE($a1) } встаёт с { CASE($a2, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
you-get-up-from = Вы встаёте с { CASE($a1, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
pulls-up-from = { CAPITALIZE($a1) } отстёгивает { CASE($a2, "acc") } с { CASE($a3, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
pulls-you-up-from = { CAPITALIZE($a1) } отстёгивает вас с { CASE($a2, "gen") }.
# BandaStation: code/game/objects/structures/tables_racks.dm
its-held-together-by-a-couple-of = Он скрепляется парой <b>болтов</b>.
# machine draft
the-brakes-are-applied-they-can-be = Тормоза включены. Их можно отпустить Alt-кликом.
# machine draft
the-brakes-can-be-applied-with-an = Тормоза можно включить Alt-кликом.
# machine draft
you-can-fold-it-up-with-a = Это можно сложить щелчком правой кнопки.
# machine draft
brakes = { $a1 ->
        [applied] тормоза включены
       *[released] тормоза отпущены
    }
# machine draft
applied = применено
# machine draft
released = отпущено
# machine draft
you-already-have-a-medical-bed-docked = У вас уже пристыкована медицинская кровать!
# machine draft
unbuckles-all-creatures-from = { CAPITALIZE(CASE($a1, "nom")) } отстёгивает всех существ от { CASE($a2, "gen") }.
# machine draft
collects = { CAPITALIZE(CASE($a1, "nom")) } собирает { CASE($a2, "acc") }.
# machine draft
you-collect = Вы собираете { CASE($a1, "acc") }.
# machine draft
collapses = { CAPITALIZE(CASE($a1, "nom")) } складывает { CASE($a2, "acc") }.
# machine draft
you-collapse = Вы складываете { CASE($a1, "acc") }.
# machine draft
already-has-a-roller-bed-loaded = В { CASE($a1, "acc") } уже загружена каталка!
# machine draft
loads = { CAPITALIZE(CASE($a1, "nom")) } заряжает { CASE($a2, "acc") }.
# machine draft
you-load-into = Вы загружаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
the-dock-is = { $a1 ->
        [loaded] Док занят.
       *[empty] Док пуст.
    }
# machine draft
loaded = заряжено
# machine draft
empty = пусто
# machine draft
deploys = { CAPITALIZE(CASE($a1, "nom")) } разворачивает { CASE($a2, "acc") }.
# machine draft
you-deploy = Вы разворачиваете { CASE($a1, "acc") }.
# machine draft
the-dock-is-empty = Док пуст!
# machine draft
s-bed = кровать { CASE($a1, "gen") }
# machine draft
s-bed-looks-comfy = Кровать { CASE($a1, "gen") }! Выглядит удобно.
# machine draft
apply-brakes = Поставить на тормоз
# machine draft
dismantle = Разобрать
# machine draft
fold-up = Сложить
# machine draft
release-brakes = Снять с тормоза
# machine draft
unbuckle = Отстегнуть
