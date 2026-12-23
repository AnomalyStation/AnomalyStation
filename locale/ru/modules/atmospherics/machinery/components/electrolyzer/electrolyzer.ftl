# machine draft
turn = Повернуть { CASE($a1, "acc") }
# machine draft
panel = панель { CASE($a1, "gen") }
# machine draft
chor = { $a1 }хор
# machine draft
is-and-the-panel-is = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, а панель { $a3 }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# machine draft
the-charge-meter-reads = Индикатор заряда показывает { $a1 }%.
# machine draft
there-is-no-power-cell-installed = Элемент питания не установлен.
# machine draft
alt-click-to-toggle = <b>Alt-клик</b>, чтобы переключить { CASE($a1, "acc") }.
# machine draft
it-will-drain-power-from-the = Это будет потреблять энергию из { CASE($a1, "gen") }.
# machine draft
areas-apc = ЛКП зоны
# machine draft
internal-power-cell = внутренняя батарея
# machine draft
open-panel = откройте панель!
# machine draft
cell-inside = внутри батарея!
# machine draft
inserted-cell = батарея вставлена
# machine draft
close-panel = закройте панель!
# machine draft
insert-cell-or-anchor = вставьте батарею или якорь!
# machine draft
turned = повёрнуто { $a1 }
# machine draft
anchor-it-to-drain-power-from-the = <b>Закрепите</b> его, чтобы он брал энергию из ЛКП зоны, а не из внутренней батареи.
