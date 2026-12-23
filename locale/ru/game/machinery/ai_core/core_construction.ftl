# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchor-it-first = нужно прикрутить к полу!
# machine draft
not-enough = не хватает { CASE($a1, "gen") }!
# machine draft
nothing-to-cut = нечего резать!
# machine draft
wont-budge = не сдвинуть!
# machine draft
wont-fit = { CAPITALIZE(CASE($a1, "nom")) } не влезет!
# machine draft
frame-has-to-be-empty = каркас должен быть пуст!
# machine draft
cant-be-unanchored-while-operational = нельзя открепить во время работы!
# machine draft
nothing-to-screw-in-there = тут нечего прикручивать!
# machine draft
board-secured = плата закреплена
# machine draft
board-unsecured = плата откреплена
# machine draft
cant-reach-the-board = до платы не дотянуться!
# machine draft
isnt-anchored = не закреплено!
# machine draft
processor-is-completely-useless = процессор совершенно бесполезен!
# machine draft
connected-monitor = подключено: монитор{ $a1 }
# machine draft
processor-is-inactive = процессор неактивен!
# machine draft
connecting-neural-network = подключение нейросети...
# machine draft
connected-neural-network = нейросеть подключена
# machine draft
nothing-to-pry-out = нечего выковыривать!
# machine draft
display-is-on = экран включён!
# machine draft
in-the-way = мешает { $a1 ->
        [brain] мозг
       *[MMI] ММИ
    }!
# machine draft
nothing-left-to-cut = больше нечего резать!
# machine draft
adding-cable = прокладка кабеля...
# machine draft
is-useless = { $a1 ->
        [brain] мозг бесполезен
       *[MMI] ММИ бесполезен
    }!
# machine draft
needs-a-processor = нужен процессор!
# machine draft
and-neural-network = {" "}и нейросеть
# machine draft
this-is-inactive-would-you-like-to = Этот объект ({ $a1 }) неактивен. Создать неактивный ИИ?
# machine draft
installing-ai = Установка ИИ: { $a1 }
