# machine draft
is-too-integrated-into-your-chassis-and = { CAPITALIZE(CASE($a1, "nom")) } слишком сильно интегрирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в ваше шасси и не может быть измельчён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
there-are-in-the-stack = В стопке { $a1 } { $a1 ->
        [one] штука
       *[few] штуки
        [many] штук
    } { CASE($a2, "gen") }.
# machine draft
there-is-in-the-stack = В стопке { $a1 } { CASE($a2, "nom") }.
# machine draft
there-are-in-the-stack-2 = В стопке { $a1 }.
# machine draft
there-is-in-the-stack-2 = В стопке { $a1 }.
# BandaStation: code/game/objects/items/stacks/stack.dm
right-click-with-an-empty-hand-to = <b>ПКМ</b> пустой рукой, чтобы взять определенное количество.
# machine draft
building = строительство...
# machine draft
starts-building = { CAPITALIZE(CASE($a1, "nom")) } начинает строить { CASE($a2, "acc") }.
# machine draft
you-start-building = Вы начинаете строить { CASE($a1, "acc") }...
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# machine draft
built-items = построенные предметы
# machine draft
placed = { $a1 ->
        [floor] пол уложен
       *[wall] стена возведена
    }
# BandaStation: code/game/turfs/open/_open.dm
floor = пол
# machine draft
wall = стена
# machine draft
built-item = построенный предмет
# machine draft
not-enough-material = материала недостаточно!
# machine draft
not-where-you-stand = не там, где вы стоите!
# machine draft
already-one-here = здесь уже есть!
# machine draft
wont-fit-here = сюда не подходит!
# machine draft
cannot-be-made-on-a-wall = нельзя сделать на стене!
# machine draft
must-be-made-on-solid-ground = нужно делать на твёрдой земле!
# machine draft
something-is-in-the-way = что-то мешает!
# machine draft
must-not-be-built-directly-adjacent-to = { CAPITALIZE(CASE($a1, "nom")) } нельзя строить вплотную к другому!
# machine draft
cant-be-adjacent-to-another = нельзя ставить рядом с другим!
# machine draft
cant-be-near-another = нельзя находиться рядом с другим!
# machine draft
cant-be-on-tram = нельзя на трамвае!
# machine draft
must-be-made-on-a-tram = должно быть сделано на трамвае!
# machine draft
you-need-at-least-to-do-this = Для этого нужно как минимум { $a1 } { CASE($a2, "gen") }!
# machine draft
you-need-at-least-to-do-this-2 = Для этого нужно как минимум { $a1 } { CASE($a2, "gen") }!
# machine draft
you-need-at-least-to-do-this-3 = Для этого нужно как минимум { $a1 }!
# machine draft
how-many-sheets-do-you-wish-to = Сколько листов вы хотите достать из этой стопки?
# machine draft
stack-split = Разделить стопку
# machine draft
you-take-sheets-out-of-the-stack = Вы берёте { $a1 } { $a1 ->
        [one] лист
       *[few] листа
        [many] листов
    } из стопки.
# machine draft
your-stack-now-contains = Теперь в стопке { CASE($a1, "gen") }: { $a2 } { CASE($a3, "gen") }.
