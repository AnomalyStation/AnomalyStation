# machine draft
you-cannot-make-here-you-need-a = Вы не можете приготовить { CASE($a1, "acc") } здесь! Нужен стол или хотя бы поднос.
# machine draft
it-can-be-turned-into-with = Это можно превратить в { $a1 } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
it-can-be-turned-into-with-2 = Инструмент: { $a4 }. Получится: { $a2 } ({ $a1 } шт.).
# machine draft
it-can-be-turned-into-some-with = Это можно превратить в { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }!
# machine draft
it-can-be-turned-into-with-3 = Это можно превратить в { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }!
# machine draft
process = Обработать
# machine draft
into = { $a1 ->
        [Cut] Разрезать
        [Slice] Нарезать
        [Flatten] Раскатать
       *[Process] Обработать
    }: получится { $a2 }
