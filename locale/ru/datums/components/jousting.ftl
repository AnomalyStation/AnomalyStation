# machine draft
it-can-be-used-on-a-vehicle = Его можно использовать на транспорте для конных поединков, нанося возможные сбивания с ног и дополнительный урон.
# machine draft
their = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [impales] насаживает { CASE($a3, "acc") } на { CASE($a5, "acc") }
        *[other] таранит { CASE($a3, "acc") } { CASE($a5, "ins") }
    }
# BandaStation: code/modules/antagonists/heretic/structures/carving_knife.dm
impales = нанизываете
# machine draft
slams-into = врезается в
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# machine draft
with = с
# machine draft
and-knocks = {" "}и сбивает { CASE($a1, "acc") } { $a2 ->
         [down] на пол
        *[other] { $a2 }
    }
# machine draft
off-of = с { CASE($a1, "gen") }
# BandaStation: code/game/objects/structures/ladders.dm
down = спускается вниз
