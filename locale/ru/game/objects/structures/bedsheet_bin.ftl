# BandaStation: code/game/objects/items/stacks/medical.dm
shred-into-cloth = Порвать на ткань
# machine draft
rotate = Повернуть
# machine draft
cover = Укрытие
# machine draft
covered = покрыто
# machine draft
you-tear-up = Вы разрываете { CASE($a1, "acc") }.
# machine draft
smoothed-sheets = простыни разглажены
# machine draft
there-are-no-bed-sheets-in-the = В контейнере нет простыней.
# machine draft
there-is-one-bed-sheet-in-the = В корзине одна простыня.
# machine draft
there-are-bed-sheets-in-the-bin = В контейнере { $a1 } { $a1 ->
        [one] простыня
       *[few] простыни
        [many] простыней
    }.
# machine draft
nchor = { $a1 ->
         [Una] Открепить
        *[A] Закрепить
    }
# machine draft
the-must-be-empty-first = Сначала { CASE($a1, "nom") } должен быть пуст!
# machine draft
you-disassemble-the = Вы разбираете { CASE($a1, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-put-in = Вы помещаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/datums/storage/storage.dm
too-big = не помещается!
# machine draft
nothing-to-hide-under = не под чем прятаться!
# machine draft
already-something-there = там уже что-то есть!
# machine draft
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашей руке, вы не можете спрятать { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } среди листов!
# machine draft
you-hide-among-the-sheets = Вы прячете { CASE($a1, "acc") } среди простыней.
# machine draft
you-take-out-of = Вы вынимаете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
falls-out-of = { CAPITALIZE(CASE($a1, "nom")) } выпадает из { CASE($a2, "gen") }!
# machine draft
you-telekinetically-remove-from = Вы телекинетически снимаете { CASE($a1, "acc") } с { CASE($a2, "gen") }.
# machine draft
disassemble = Разобрать
# machine draft
take-bedsheet = Взять простыню
# machine draft
put-in = Положить
# machine draft
hide-item-in = Спрятать предмет
