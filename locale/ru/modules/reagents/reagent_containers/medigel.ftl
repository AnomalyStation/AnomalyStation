# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
attempts-to-on-self = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 ->
        [swallow] проглотить { CASE($a3, "acc") }
        [apply] наклеить на себя { CASE($a3, "acc") }
        [spray] распылить на себя { CASE($a3, "acc") }
       *[other] применить на себе { CASE($a3, "acc") }
    }.
# machine draft
you-yourself-with = Вы { $a1 } себя с помощью { CASE($a2, "gen") }.
# machine draft
attempts-to-on = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 } { $a3 } на { CASE($a4, "pre") }.
# machine draft
attempts-to-on-you = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 } { $a3 } на вас.
# machine draft
s-down-with = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }.
# machine draft
s-you-down-with = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } вас с помощью { CASE($a3, "gen") }.
# machine draft
one-full-bottle-can-restore-a-corpse = Один полный флакон может восстановить труп, иссушенный ожогами.
# machine draft
you-will-now-apply-the-medigels-contents = Теперь содержимое медгеля наносится { $a1 }. За одно применение расходуется ед.: { $a2 }.
# machine draft
s-burns-need-to-be-repaired-first = Прежде чем синтплоть уберёт обугливание, нужно залечить ожоги { CASE($a1, "gen") }!
# machine draft
extended-sprays = долгими распылениями
# machine draft
short-bursts = короткими впрысками
