# BandaStation: code/game/objects/items/cards_ids.dm
shows-you = { $a1 } показывает: { $a2 } { $a3 }.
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
       *[few] заряда
        [many] зарядов
    }{ $a3 }.
# machine draft
it-has-charges-remaining = Осталось зарядов: { $a1 }.
# machine draft
a-small-display-on-the-back-reads = <b>На небольшом дисплее сзади написано:
# machine draft
is-recharging = { CAPITALIZE(CASE($a1, "nom")) } перезаряжается!
