# machine draft
begins-to-raise-above-s = { CAPITALIZE(CASE($a1, "nom")) } начинает поднимать { CASE($a2, "acc") } над { CASE($a4, "ins") } { CASE($a3, "gen") }.
# machine draft
begins-to-raise-aiming-to-cave-in = { CAPITALIZE(CASE($a1, "nom")) } начинает поднимать { CASE($a2, "acc") }, собираясь проломить вам { CASE($a3, "acc") }!
# machine draft
brings-heavily-down-on-s = { CAPITALIZE(CASE($a1, "nom")) } с силой обрушивает { CASE($a2, "acc") } на { CASE($a4, "acc") } { CASE($a3, "gen") }.
# machine draft
brings-heavily-down-on-your = { CAPITALIZE(CASE($a1, "nom")) } с силой обрушивает { CASE($a2, "acc") } вам на { CASE($a3, "acc") }!
# machine draft
puts-the-nozzle-to-mouth-it-looks = { CAPITALIZE(CASE($a1, "nom")) } подносит сопло к { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } рту. Похоже, { GENDER($a3) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a3) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } погасить искру жизни!
# machine draft
puts-the-nozzle-to-mouth-the-safetys = { CAPITALIZE(CASE($a1, "nom")) } подносит сопло ко рту { CASE($a2, "gen") }... Предохранитель всё ещё включён!
# machine draft
puts-the-nozzle-to-mouth-is-empty = { CAPITALIZE(CASE($a1, "nom")) } подносит сопло ко рту { CASE($a2, "gen") }... { CAPITALIZE(CASE($a3, "nom")) } пуст!
# machine draft
safety = предохранитель { CASE($a1, "gen") }
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
the-safety-is = Предохранитель { $a1 }.
# machine draft
alt-click-to-empty-it = Alt-клик, чтобы опорожнить.
# machine draft
already-full = уже полно!
# machine draft
cant-refill-with-this-liquid = нельзя заправить этой жидкостью!
# machine draft
has-been-refilled-by-units = { CAPITALIZE(CASE($a1, "nom")) } заправлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на { $a2 } ед.
# machine draft
is-empty = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-empty = пусто!
# machine draft
you-must-be-holding-in-your-hands = Для этого вы должны держать { CASE($a1, "acc") } в руках!
# machine draft
empties-out-onto-the-floor-using-the = { CAPITALIZE(CASE($a1, "nom")) } выливает { CASE($a2, "acc") } на пол через спускной клапан.
# machine draft
you-quietly-empty-out-using-its-release = Вы тихо опустошаете { CASE($a1, "acc") } через выпускной клапан.
# machine draft
text = { $a1 }.
# machine draft
you-remove-the-straw-and-put-it = Вы вынимаете соломинку и кладёте её сбоку от крутого баллона
# machine draft
you-insert-the-straw-readying-it-for = Вы вставляете соломинку, подготавливая её к использованию
