# machine draft
is-destroyed = { CAPITALIZE(CASE($a1, "nom")) } уничтожен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
attaches-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляет { CASE($a2, "acc") } к { CASE($a3, "dat") }.
# machine draft
you-attach-to = Вы прикрепляете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
starting-repair = начало ремонта
# machine draft
repair-complete = ремонт завершён
# machine draft
error-equipment-control-unit-is-unrespon = Ошибка -- блок управления оборудованием не отвечает.
# machine draft
error-equipment-critically-damaged = Ошибка -- оборудование критически повреждено.
# machine draft
is-incompatible-with = { CAPITALIZE(CASE($a1, "nom")) } несовместим с { CASE($a2, "ins") }!
# machine draft
s-right-arm-is-full = Правая рука { CASE($a1, "gen") } занята!{ $a2 }
# machine draft
try-left-arm = {" "}Попробуйте левую руку!
# machine draft
s-left-arm-is-full = Левая рука { CASE($a1, "gen") } полна!{ $a2 }
# machine draft
try-right-arm = {" "}Попробуйте правую руку!
# machine draft
you-cant-stack-more-of-this-item = Вы не можете положить больше этого предмета поверх самого себя!
# machine draft
this-equipment-slot-is-already-full = Этот слот снаряжения уже занят!
