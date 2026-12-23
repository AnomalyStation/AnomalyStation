# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
add-fuel-via-wood-coal-stacks-or = Добавляйте топливо, такое как дрова или уголь, или открытый контейнер с подходящим видом топлива.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
monkey-energy-oil-welding-fuel-ethanol-o = Monkey energy > Oil > Welding fuel > Ethanol. Другие виды топлива вызывают плохие последствия
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
place-any-food-item-on-top-via = Поместите любую еду на верхнюю часть с помощью руки, чтобы начать жарить.
# machine draft
it-can-be-apart = Его можно разобрать <b>ломом</b>.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
pried = ломом
# machine draft
its-in-place = Он <b>прикручен</b> на месте.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchored = прикручена
# machine draft
it-needs-to-be-to-work = Чтобы работать, он должен быть <b>прикручен</b>.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
item-removed = предмет убран
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchor-it-first = нужно прикрутить к полу!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
no-space = заполнено!
# machine draft
you-add-to-the-fuel-stack = Вы добавляете { CASE($a1, "acc") } в запас топлива.
# machine draft
you-transfer-u-to-the-fuel-source = Вы переливаете { $a1 }u в источник топлива.
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
no-fuel-transfered = топливо не добавлено!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchor-first = нужно прикрутить к полу!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
remove-item-first = уберите предмет!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
no-fuel = нет топлива!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
is-stuck-in-your-hand = { CAPITALIZE($a1) } застревает на руке!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
you-put-the-on = Вы положили { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# BandaStation: code/game/objects/items/rcd/RPLD.dm
unanchor-first = нужно открутить!
# BandaStation: modular_bandastation/translations/public/ru_names/Barbeque_grill.toml
barbeque-grill = грилль для барбекю
    .gen = грилля для барбекю
    .dat = гриллю для барбекю
    .acc = грилль для барбекю
    .ins = гриллем для барбекю
    .pre = грилле для барбекю
    .gender = male
# machine draft
just-like-the-old-days-smokes-items = Как в старые добрые времена. Коптит продукты на слабом огне
# machine draft
chor = { $a1 ->
    [Unan] Открепить
   *[An] Закрепить
 }
# machine draft
deconstruct = Разобрать
# machine draft
add-fuel = Добавить топливо
# machine draft
add-item = Положить предмет
