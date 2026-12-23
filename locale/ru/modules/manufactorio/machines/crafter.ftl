# machine draft
it-is-currently-manufacturing = Сейчас производит <b>{ CASE($a1, "acc") }</b>.
# machine draft
nothing-use-a-multitool-to-set-it = ничего. Используйте мультитул, чтобы задать
# machine draft
it-needs = Требуется:
# machine draft
unit-of = { $a1 } { $a1 ->
        [one] единица
        [few] единицы
       *[many] единиц
    } { CASE($a3, "gen") }
# machine draft
text = { $a1 ->
        [a] {""}
       *[other] { $a1 }{" "}
    }{ $a2 }
# machine draft
of = { $a1 } шт.:
# BandaStation: code/modules/language/common.dm
a = а
# machine draft
set = задано
# machine draft
recipe = Рецепт
# machine draft
crafting-failed = Не удалось создать{ $a1 }
# machine draft
select-recipe = Выбор рецепта
# machine draft
power-failure = Отказ питания!
