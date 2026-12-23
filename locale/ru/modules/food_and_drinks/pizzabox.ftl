# machine draft
it-is-sliced = . Нарезано
# machine draft
wait-what-it-has-inside = { CAPITALIZE($a1) } Что?! Внутри { $a2 }!
# machine draft
the-bomb-seems-inert-use-your-other = { CAPITALIZE($a1) } Бомба кажется инертной. Используйте другую руку, чтобы активировать.
# machine draft
it-looks-like-its-about-to-go = { CAPITALIZE($a1) } Похоже, оно вот-вот сработает!
# machine draft
the-s-tag-reads = { CAPITALIZE($a1) } На бирке { $a2 ->
        [box] коробки
       *[other] верхней коробки
    } написано: { $a3 }.
# machine draft
top-box = верхний ящик
# machine draft
box = коробка
# machine draft
beep = *бип*
# machine draft
removed-bomb = бомба убрана
# machine draft
set-the-bomb-timer = Задать таймер бомбы
# machine draft
pizza-bomb = Пицца-бомба
# machine draft
in-that-activated-has-detonated = { CAPITALIZE(CASE($a1, "nom")) } в { CASE($a2, "pre") }, который активировал { CAPITALIZE(CASE($a3, "nom")) }, взорвался!
# machine draft
bomb-set = бомба заряжена
# machine draft
oops = упс!
# machine draft
looks-unstable = выглядит нестабильным...
# BandaStation: code/modules/bitrunning/netpod/tools.dm
close-it-first = сначала закройте!
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-full = заполнено!
# machine draft
bomb-placed = бомба заложена
# machine draft
already-rigged = уже заминировано!
# machine draft
write-on-s-tag = Напишите на бирке { CASE($a1, "gen") }:
# machine draft
writing-box-tag = написание бирки на коробке...
# machine draft
this-pizza-box-contains = В этой коробке из-под пиццы { $a1 }.
# machine draft
an-unarmed-bomb = невзведённая бомба
# machine draft
an-armed-bomb = взведённая бомба
# machine draft
the-pizza-in-this-pizza-box-contains = Пицца в этой коробке содержит наномашины.
# machine draft
the-pizzas-fall-everywhere = Пиццы разлетаются повсюду!
# machine draft
remove-pizza = Убрать пиццу
# machine draft
remove-bomb = Убрать бомбу
# machine draft
remove-pizza-box = Убрать коробку из-под пиццы
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
close = Закрыть
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
open = Открыть
# BandaStation: code/game/objects/structures/table_frames.dm
deconstruct = Разобрать
# machine draft
stack-pizza-box = Сложить коробки из-под пиццы
# machine draft
place-pizza = Положить пиццу
# machine draft
write-boxtag = Написать бирку
# machine draft
place-bomb = Заложить бомбу
# machine draft
access-wires = Провода доступа
# machine draft
this-pizza-box-is-anomalous-and-will = Эта коробка из-под пиццы аномальна и будет производить бесконечную пиццу.
# machine draft
another-pizza-immediately-appears-in-the = В коробке тут же появляется ещё одна пицца, что за чёрт?
# machine draft
it-appears-to-have-inside-use-your = { CAPITALIZE($a1) } Похоже, внутри { CASE($a2, "nom") }{ $a3 }. Достаньте это другой рукой.
# machine draft
a-pile-of-boxes-suited-for-pizzas = { $a1 ->
    [one] Стопка коробок для пиццы. Похоже, в стопке { $a1 } коробка.
    [few] Стопка коробок для пиццы. Похоже, в стопке { $a1 } коробки.
   *[other] Стопка коробок для пиццы. Похоже, в стопке { $a1 } коробок.
    }
# machine draft
pizza-box = коробка для пиццы
    .gen = коробки для пиццы
    .dat = коробке для пиццы
    .acc = коробку для пиццы
    .ins = коробкой для пиццы
    .pre = коробке для пиццы
    .gender = female
# machine draft
a-box-suited-for-pizzas = Коробка, подходящая для пиццы.
