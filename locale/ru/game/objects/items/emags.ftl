# BandaStation: code/game/objects/items/cards_ids.dm
shows-you = { CAPITALIZE($a1) } показывает: { $a2 } { $a3 }.
# machine draft
you-show = Вы показываете { CASE($a1, "acc") }.
# machine draft
holds-to-getting-the-two-cards-stuck = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к { CASE($a3, "dat") }, и две карты слипаются!
# machine draft
as-you-hold-to-their-magnets-attract = Когда вы подносите { CASE($a1, "acc") } к { CASE($a2, "dat") }, их магниты притягиваются друг к другу, и они слипаются!
# machine draft
oh-well = Ну что ж.
# machine draft
well-shit-those-are-never-coming-apart = Ну, чёрт. Теперь их никогда не разъединить.
# machine draft
begins-to-heat-up = { CAPITALIZE(CASE($a1, "nom")) } начинает нагреваться!
# BandaStation: code/game/objects/items/granters/martial_arts/cqc.dm
explodes = { CAPITALIZE(CASE($a1, "nom")) } взрывается!
# machine draft
you-use-it-now-has-charge-remaining = Вы используете { CASE($a1, "acc") }. Осталось { $a2 } { $a2 ->
        [one] заряд
        [few] заряда
        [many] зарядов
       *[other] заряда
    }.
# machine draft
it-has-charges-remaining = Осталось зарядов: { $a1 }.
# machine draft
a-small-display-on-the-back-reads = <b>На небольшом дисплее сзади написано:
# machine draft
is-recharging = { CAPITALIZE(CASE($a1, "nom")) } перезаряжается!
# machine draft
the-cannot-be-affected-by-the-a = { CAPITALIZE(CASE($a2, "nom")) } не действует на { CASE($a1, "acc") }! Нужно более специализированное хакерское устройство.
# machine draft
is-unable-to-interface-with-this-it = { CAPITALIZE(CASE($a1, "nom")) } не может подключиться к этому. Похоже, подходит только к электронике шлюзов.
# machine draft
you-use-and-it-interfaces-with-the = Вы используете { CASE($a1, "acc") }, и происходит подключение к консоли связи. Назад дороги нет...
# machine draft
it-can-only-be-used-on-the = Это можно использовать только на консоли связи.
# machine draft
is-used-up = Ресурс { CASE($a1, "gen") } исчерпан.
# machine draft
is-unable-to-interface-with-this-it-2 = { CAPITALIZE(CASE($a1, "nom")) } не может подключиться к этому. Похоже, подключается только к консоли связи.
# machine draft
charge = <b>ЗАРЯД №{ $a1 }: { $a2 } ({ $a3 })</b>
# machine draft
rigged-to-blow = заряжено на взрыв
# machine draft
there-seems-to-be-another-card-stuck = {" "}Похоже, к ней прилипла ещё одна карта... и довольно крепко.
# machine draft
text = { WORD($a1) }-{ WORD($a2) }
# machine draft
text-2 = { WORD($a1) }{ WORD($a2) }
