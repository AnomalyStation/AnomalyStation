# machine draft
no-reagent-selected = реагент не выбран!
# machine draft
not-enough = не хватает { CASE($a1, "gen") }!
# machine draft
is-blocked = { CAPITALIZE(CASE($a1, "nom")) } заблокирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
unable-to-inject = не удалось ввести!
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
you-feel-a-tiny-prick = Вы чувствуете крошечный укол!
# machine draft
you-inject-with-the-injector = Вы вводите { CASE($a1, "dat") } содержимое инжектора ({ $a2 }).
# machine draft
unit-injected = введено { $a1 } { $a1 ->
        [one] единица
       *[few] единицы
        [many] единиц
    }
# BandaStation: code/modules/food_and_drinks/machinery/icecream_vat.dm
dispensing = выдается { $a1 }
# machine draft
currently-loaded = Сейчас заряжено: { $a1 }. { $a2 }
# machine draft
currently-loaded-nothing = Сейчас заряжено: ничего.
# machine draft
alt-click-to-change-transfer-amount-curr = <i>Alt+клик</i>, чтобы изменить количество переноса. Сейчас установлено { $a1 } ед.
# machine draft
this-unit-has-no-beverage-apparatus-this = В этом аппарате нет устройства для напитков. Такого быть не должно. Удалите себя, НЕМЕДЛЕННО!
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-full = заполнено!
# machine draft
unit-poured = налито { $a1 } { $a1 ->
        [one] единица
       *[few] единицы
        [many] единиц
    }
