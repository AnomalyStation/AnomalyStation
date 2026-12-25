# BandaStation: code/datums/storage/storage.dm
can-hold = { CAPITALIZE(CASE($a1, "nom")) } может вмещать: { $a2 }
# BandaStation: code/datums/storage/storage.dm
you-can-examine-this-further-to-check = Осмотрите подробнее, чтобы узнать, какие ещё предметы могут поместиться.
# machine draft
text = { $a1 }
# BandaStation: code/datums/storage/storage.dm
closed = закрыто!
# BandaStation: code/datums/storage/storage.dm
too-big = не помещается!
# BandaStation: code/datums/storage/storage.dm
no-room = нет места!
# machine draft
anchored = закреплено!
# BandaStation: code/datums/storage/storage.dm
cant-hold = не может вмещать!
# BandaStation: code/datums/storage/storage.dm
stuck-on-your-hand = застревает на руке!
# machine draft
is-in-the-way = { CAPITALIZE(CASE($a1, "nom")) } мешает!
# machine draft
you-put-to = Вы кладёте { CASE($a1, "acc") } { $a2 ->
        [on] на
       *[other] в
    } { CASE($a3, "acc") }.
# machine draft
puts-to = { CAPITALIZE(CASE($a1, "nom")) } кладёт { CASE($a2, "acc") } { $a3 ->
        [on] на
       *[other] в
    } { CASE($a4, "acc") }.
# BandaStation: code/datums/storage/storage.dm
nothing-to-pick-up = нечего собирать!
# BandaStation: code/datums/storage/storage.dm
picked-up = собрано
# machine draft
you-dump-the-contents-of-into = Вы высыпаете содержимое { CASE($a1, "gen") } в { CASE($a2, "acc") }.
# machine draft
you-start-dumping-out-the-contents-of = Вы начинаете высыпать содержимое { CASE($a1, "gen") } на { CASE($a2, "acc") }...
# machine draft
draws-from = { CAPITALIZE(CASE($a1, "nom")) } достаёт { CASE($a2, "acc") } из { CASE($a3, "gen") }!
# machine draft
you-draw-from = Вы достаёте { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# BandaStation: code/datums/storage/storage.dm
fumbled = не вышло!
# BandaStation: code/datums/storage/storage.dm
will-now-only-pick-up-a-single = теперь будет собирать только один тип
# BandaStation: code/datums/storage/storage.dm
will-now-pick-up-everything = теперь будет собирать всё
# BandaStation: code/datums/storage/storage.dm
will-now-pick-up-one-at-a = теперь будет собирать по одному.
# machine draft
falls-out-of = { CAPITALIZE(CASE($a1, "nom")) } выпадает из { CASE($a2, "gen") }!
# machine draft
not-ported-yet = пока не портировано
