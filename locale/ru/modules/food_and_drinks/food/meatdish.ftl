# machine draft
a-nugget-vaguely-shaped-like-a = Наггет { $a1 ->
        [fish] из рыбы
       *[other] из «курицы»
    }, отдалённо напоминающий по форме { $a2 ->
        [star] звезду
        [lizard] ящерицу
        [corgi] корги
       *[lump] комок
    }.
# machine draft
text = { CASE($a1, "nom") }
    .gen = { CASE($a1, "gen") }
    .dat = { CASE($a1, "dat") }
    .acc = { CASE($a1, "acc") }
    .ins = { CASE($a1, "ins") }
    .pre = { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
chop = Нарубить
# machine draft
cut = Разрезать
# machine draft
flatten = Раскатать
# machine draft
slice = Нарезать
