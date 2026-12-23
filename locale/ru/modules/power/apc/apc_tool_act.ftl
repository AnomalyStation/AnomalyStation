# BandaStation: code/modules/power/apc/apc_tool_act.dm
shoves-into-the-internal-components-of-e = { CAPITALIZE($a1) } засовывает { CASE($a2, "acc") } во внутренние компоненты { CASE($a3, "gen") }, вызывая каскад искр!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cell-already-installed = батарея уже установлена!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
no-connector-for-a-cell = нет разъёма для батареи!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
inserts-the-power-cell-to = { CAPITALIZE($a1) } устанавливает батарею в { CASE($a2, "acc") }!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cell-inserted = батарея установлена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
remove-the-floor-plating = снимите напольное покрытие!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
already-wired = провода уже проведены!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
no-board-to-wire = нет платы для проводки!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
wires-prevent-placing-a-terminal = провода препятствуют установке клеммы!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
need-ten-lengths-of-cable = нужно десять отрезков проводов!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
select-power-input-cable-layer = Выберите слой кабеля ввода питания
# BandaStation: code/modules/power/apc/apc_tool_act.dm
select-cable-layer = Выберите слой кабеля
# BandaStation: code/modules/power/apc/apc_tool_act.dm
starts-addding-cables-to-the-apc-frame = { CAPITALIZE($a1) } начинает проводить проводку к панели ЛКП.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
adding-cables = проводим проводку...
# machine draft
adds-cables-to-the-apc-frame = { CAPITALIZE(CASE($a1, "nom")) } добавляет кабели в каркас ЛКП.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cables-added = провода проведены
# BandaStation: code/modules/power/apc/apc_tool_act.dm
there-is-already-a-board = здесь уже есть плата!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
the-frame-is-damaged = панель повреждена!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
inserts-the-power-control-board-into = { CAPITALIZE($a1) } вставляет модуль контроля питанием в { CASE($a2, "acc") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
inserting-the-board = вставляем плату...
# BandaStation: code/modules/power/apc/apc_tool_act.dm
board-installed = плата установлена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
no-reason-for-repairs = нет причин для ремонта!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
replaces-missing-apcs-cover = { CAPITALIZE($a1) } заменяет отсутствующую крышку ЛКП.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
replacing-apcs-cover = меняем крышку ЛКП...
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cover-replaced = крышка заменена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
remove-the-board-inside = сначала извлеките плату!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
replaces-the-damaged-apc-frame-with-a = { CAPITALIZE($a1) } заменяет сломанную панель ЛКП новой.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
replacing-damaged-frame = меняем сломанную панель...
# BandaStation: code/modules/power/apc/apc_tool_act.dm
replaced-frame = панель заменена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
prying = вскрываем...
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cover-removed = крышка снята
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cover-is-locked = крышка заблокирована!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
wires-prevents-opening-it = провода препятствуют открытию!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locking-the-cover = крышка заблокирована
# BandaStation: code/modules/power/apc/apc_tool_act.dm
disconnect-wires-first = сначала отсоедините провода!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
breaks-the-power-control-board-inside = { CAPITALIZE($a1) } ломает модуль контроля питания в { $a2 }!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
you-hear-a-crack = Вы слышите хруст.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
charred-board-breaks = обугленная плата выброшена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
discards-an-emagged-power-control-board = { CAPITALIZE($a1) } выбрасывает емагнутый модуль контроля питания из { $a2 }!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
emagged-board-discarded = емагнутая плата выброшена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
discards-a-strangely-programmed-power-co = { CAPITALIZE($a1) } выбрасывает странно перепрограммированный модуль контроля питания из { $a2 }!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
reprogrammed-board-discarded = перепрограммированная плата выброшена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
removes-the-power-control-board-from = { CAPITALIZE($a1) } достаёт модуль контроля питания из { $a2 }!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
removed-the-board = плата извлечена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
interface-is-broken = интерфейс сломан!
# machine draft
wires = провода { $a1 ->
        [exposed] открыты
       *[unexposed] скрыты
    }
# BandaStation: code/modules/power/apc/apc_tool_act.dm
exposed = открыта
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unexposed = закрыта
# BandaStation: code/modules/power/apc/apc_attack.dm
removes-from = { CAPITALIZE($a1) } вытаскивает { CASE($a2, "acc") } из { CASE($a3, "gen") }!
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
cell-removed = батарея извлечена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
board-fastened = плата закреплена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
board-unfastened = плата откреплена
# BandaStation: code/modules/power/apc/apc_tool_act.dm
no-board-to-fasten = нет платы, чтобы закрепить!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
no-cover-to-repair = нет крышки для ремонта!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
too-damaged-to-repair = слишком повреждён для ремонта!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
repairing = ремонтируем...
# BandaStation: code/modules/power/apc/apc_tool_act.dm
repaired = отремонтирован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
welds = { CAPITALIZE($a1) } сваривает { CASE($a2, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
welding-the-apc-frame = свариваем панель ЛКП
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cuts-apart-with = { CAPITALIZE($a1) } разрезает на части { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
disassembled-the-broken-frame = сломанная панель разобрана
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cuts-from-the-wall-with = { CAPITALIZE($a1) } вырезает { CASE($a2, "acc") } со стены с помощью { CASE($a3, "gen") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
cut-the-frame-from-the-wall = панель вырезана со стены
# BandaStation: code/modules/power/apc/apc_tool_act.dm
close-the-cover-first = сначала закройте крышку!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
close-the-panel-first = сначала закройте панель!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
nothing-happens = ничего не произошло!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
interface-damaged = интерфейс повреждён
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locked = заблокирован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# BandaStation: code/game/machinery/barsigns.dm
access-denied = в доступе отказано!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
frame-is-too-damaged = панель слишком повреждена!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
fabricates-a-circuit-and-places-it-into = { CAPITALIZE($a1) } создаёт плату и помещает в { CASE($a2, "acc") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
you-adapt-a-power-control-board-and = Вы устанавливаете модуль контроля питанием в { CASE($a1, "acc") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
no-board-for-a-cell = нет платы для батареи!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
fabricates-a-weak-power-cell-and-places = { CAPITALIZE($a1) } создаёт слабую батарею и помещает в { CASE($a2, "acc") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
your-whirrs-with-strain-as-you-create = Вы с гулом создаёте слабую батарею и помещаете в { CASE($a2, "acc") }!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
has-both-board-and-cell = уже с платой и батареей!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
control-board-placed = модуль контроля установлен
# BandaStation: code/modules/power/apc/apc_tool_act.dm
power-cell-installed = батарея установлена
