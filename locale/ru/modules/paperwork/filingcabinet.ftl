# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-put-in = Вы помещаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
you-cant-put-in = Вы не можете положить { CASE($a1, "acc") } в { CASE($a2, "acc") }!
# machine draft
you-begin-to = Вы начинаете { $a1 ->
        [unwrench] откручивать
       *[wrench] прикручивать
    } { CASE($a2, "acc") }.
# machine draft
unwrench = открутить
# machine draft
wrench = гаечный ключ
# machine draft
you-successfully = Вы успешно { $a1 ->
        [unwrench] открутили
       *[wrench] прикрутили
    } { CASE($a2, "acc") }.
# machine draft
you-pull-out-of-at-random = Вы наугад вытаскиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
you-find-nothing-in = Вы ничего не находите в { CASE($a1, "pre") }.
# machine draft
paper = бумага - '{ $a1 }'
