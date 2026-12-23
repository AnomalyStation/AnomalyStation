# machine draft
currently-at-tier = Сейчас уровень { $a1 }.
# machine draft
can-be-upgraded-by-using-a-tier = Можно улучшить деталью уровня { $a1 }.
# machine draft
can-be-out = { CAPITALIZE(CASE($a1, "acc")) } можно извлечь <b>ломом</b>.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
pried = ломом
# machine draft
is-missing-a = Не хватает { CASE($a1, "gen") }.
# machine draft
its-maintenance-panel-can-be = Техническую панель можно открыть или закрыть <b>отвёрткой</b>.
# BandaStation: code/modules/bitrunning/objects/byteforge.dm
screwed = закрыта
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# machine draft
it-can-rotated-with-a = Можно повернуть, используя { $a1 }
# machine draft
wrench = гаечный ключ
# machine draft
the-full-machine-can-be-apart = Всю машину можно разобрать <b>ломом</b>.
# machine draft
turn-it-off = выключите!
# BandaStation: code/modules/food_and_drinks/machinery/grill.dm
anchor-first = нужно прикрутить к полу!
# machine draft
panel-is-closed = панель закрыта!
# machine draft
no-rotor-installed = ротор не установлен!
# machine draft
is-on = { CAPITALIZE(CASE($a1, "nom")) } включён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
turn-off-the-machine-first = сначала выключите машину!
# machine draft
open-the-maintenance-hatch-first = сначала откройте технический люк!
# machine draft
replaced-part-with-the-one-in-hand = деталь заменена той, что в руке
# machine draft
installed-new-part = новая деталь установлена
# machine draft
open-its-panel-to-change-cable-layer = <b>Открутите</b> панель, чтобы сменить слой кабеля.
# BandaStation: code/game/objects/structures/tables_racks.dm
screw = винтом
# machine draft
the-parts-need-to-be-linked-via = Части нужно связать, используя { $a1 }
# machine draft
multitool = мультитул
# machine draft
open-panel-first = сначала откройте панель!
# machine draft
all-parts-linked = все части связаны
# machine draft
you-store-linkage-information-in-s-buffe = Вы сохраняете данные о связи в буфере { CASE($a1, "gen") }.
# machine draft
rotor-is-broken = ротор сломан!
# machine draft
rotor-is-facing-the-wrong-way = ротор повёрнут не в ту сторону!
# machine draft
missing-compressor = не хватает компрессора!
# machine draft
compressor-not-aligned-with-rotor = компрессор не соосен с ротором!
# machine draft
close-compressor-panel = закройте панель компрессора!
# machine draft
compressor-is-broken = компрессор сломан!
# machine draft
compressor-has-a-missing-part = в компрессоре не хватает детали!
# machine draft
missing-turbine = нет турбины!
# machine draft
turbine-not-aligned-with-rotor = турбина не соосна с ротором!
# machine draft
close-turbine-panel = закройте панель турбины!
# machine draft
turbine-is-broken = турбина сломана!
# machine draft
turbine-is-missing-stator-part = в турбине не хватает статора!
# machine draft
turbine-compressor-are-not-facing-away-f = турбина и компрессор повёрнуты не в противоположные стороны!
# machine draft
deconstruct = Разобрать
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
rotate = Повернуть
# machine draft
part = { $a1 ->
        [Replace] Заменить
       *[Install] Установить
    } деталь
# machine draft
remove-part = Вынуть деталь
# machine draft
change-cable-layer = Сменить слой кабеля
# machine draft
link-parts = Связать части
# machine draft
link-log-parts = Связать или записать части
