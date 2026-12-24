# machine draft
plant = { $a1 ->
        [Water] Полить
       *[Feed] Подкормить
    } растение
# machine draft
s-auto-grow-functionality-shuts-off = Функция автороста { CASE($a1, "gen") } отключается!
# machine draft
it-has-planted = Посажено: { CASE($a1, "nom") }.
# machine draft
its-dead = Оно мертво!
# machine draft
its-ready-to-harvest = Готово к сбору урожая.
# machine draft
it-looks-unhealthy = Выглядит нездоровым.
# BandaStation: code/game/atom/atom_examine.dm
its-empty = Пусто.
# machine draft
water = Вода: { $a1 }/{ $a2 }.
# machine draft
nutrient = Питательные вещества: { $a1 }/{ $a2 }.
# machine draft
the-trays-autogrow-is-active-protecting = Автополив лотка активен, защищая его от мутаций видов, сорняков и вредителей.
# machine draft
its-filled-with-weeds = Оно заполнено сорняками!
# machine draft
its-filled-with-tiny-worms = Оно набито крошечными червями!
# machine draft
the-is-overtaken-by-some = На месте { CASE($a1, "gen") } теперь растёт: { CASE($a2, "nom") }!
# machine draft
suddenly-mutates-into = { CAPITALIZE(CASE($a1, "nom")) } вдруг мутирует в { CASE($a2, "acc") }!
# machine draft
suddenly-polymorphs-into = { CAPITALIZE(CASE($a1, "nom")) } внезапно превращается в { CASE($a2, "acc") }!
# machine draft
the-few-weeds-in-seem-to-react = Немногочисленные сорняки в { CASE($a1, "pre") }, кажется, реагируют, но лишь на мгновение...
# machine draft
the-mutated-weeds-in-spawn-some = Мутировавшие сорняки в { CASE($a1, "pre") } порождают { CASE($a2, "acc") }!
# machine draft
the-pests-seem-to-behave-oddly-in = Вредители в { CASE($a1, "pre") } ведут себя странно, но быстро успокаиваются...
# machine draft
the-pests-seem-to-behave-oddly = Вредители ведут себя странно...
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
cannot-be-composted-in-its-current-state = { CAPITALIZE(CASE($a1, "nom")) } нельзя компостировать в нынешнем состоянии.
# machine draft
composts-spreading-it-through = { CAPITALIZE(CASE($a1, "nom")) } компостирует { CASE($a2, "acc") }, распределяя { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } по { CASE($a3, "dat") }
# machine draft
injects-with = { CAPITALIZE(CASE($a1, "nom")) } вводит { CASE($a2, "dat") } { CASE($a3, "acc") }
# machine draft
this-plot-is-completely-devoid-of-weeds = На этой грядке совсем нет сорняков! Её не нужно выпалывать.
# machine draft
uproots-the-weeds = { CAPITALIZE(CASE($a1, "nom")) } вырывает сорняки.
# machine draft
you-remove-the-weeds-from = Вы удаляете сорняки из { CASE($a1, "gen") }.
# machine draft
this-plot-is-empty = Эта грядка пуста.
# machine draft
this-plant-must-be-harvestable-in-order = Чтобы привить это растение, его нужно сначала собрать.
# machine draft
you-cant-take-any-more-cuttings-from = С этого растения больше нельзя брать черенки!
# machine draft
grafts-off-a-limb-from = { CAPITALIZE(CASE($a1, "nom")) } отсекает конечность у { CASE($a2, "gen") }.
# machine draft
you-carefully-graft-off-a-portion-of = Вы осторожно срезаете часть { CASE($a1, "gen") }.
# machine draft
the-tray-is-empty = Лоток пуст.
# machine draft
this-plant-looks-too-unhealty-to-be = Это растение слишком нездорово, чтобы его стричь сейчас.
# machine draft
trait-to-remove-from-the = Черта для удаления у { CASE($a1, "gen") }
# machine draft
you-try-to-integrate-the-grafted-plant = Вы пытаетесь вживить привитую растительную конечность в { CASE($a1, "acc") }, но она отвергает признак, полученный от { CASE($a2, "gen") }.
# machine draft
you-remove-the-dead-plant-from = Вы убираете мёртвое растение из { CASE($a1, "gen") }.
# machine draft
doesnt-have-any-plants-or-weeds = В { CASE($a1, "pre") } нет ни растений, ни сорняков!
# machine draft
starts-digging-out-s-plants = { CAPITALIZE(CASE($a1, "nom")) } начинает выкапывать растения { CASE($a2, "gen") }...
# machine draft
you-start-digging-out-s-plants = Вы начинаете выкапывать растения { CASE($a1, "gen") }...
# machine draft
digs-out-the-plants-in = { CAPITALIZE(CASE($a1, "nom")) } выкапывает растения в { CASE($a2, "pre") }!
# machine draft
you-dig-out-all-of-s-plants = Вы выкапываете все растения { CASE($a1, "gen") }!
# machine draft
must-be-fully-charged-to-lock-in = { CAPITALIZE(CASE($a1, "nom")) } должен быть полностью заряжен, чтобы закрепить мутацию!
# machine draft
isnt-hardy-enough-to-sequence-its-mutati = { CAPITALIZE(CASE($a1, "nom")) } недостаточно вынослив{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, чтобы секвенировать свою мутацию!
# machine draft
has-nothing-else-to-mutate-into = { CAPITALIZE(CASE($a1, "nom")) } больше не может ни во что мутировать!
# machine draft
s-mutation-was-set-to-depleting-s = Мутация { CASE($a1, "gen") } установлена на { CASE($a2, "acc") }, что разряжает батарею { CASE($a3, "gen") }!
# machine draft
remove-the-plants-first = сначала уберите растения!
# machine draft
tray-is-full = лоток полон!
# machine draft
filling-the-tray = заполнение лотка...
# machine draft
you-cant-get-any-extract-out-of = Вы не можете получить экстракт из этого растения.
# machine draft
has-no-power = У { CASE($a1, "gen") } нет питания.
# machine draft
you-s-autogrow-function = Вы { $a1 ->
        [activate] включаете
       *[deactivated] выключаете
    } функцию автороста { CASE($a2, "gen") }{ $a1 ->
        [activate] , поддерживая здоровье лотка ценой высокого расхода энергии
       *[deactivated] {""}
    }.
# machine draft
you-empty-s-nutrient-tank = Вы опустошаете бак с питательными веществами { CASE($a1, "gen") }.
# machine draft
you-harvest-from-the = Вы собираете урожай с { CASE($a1, "gen") }.
# machine draft
you-fail-to-harvest-anything-useful = Вам не удаётся собрать ничего полезного!
# machine draft
you-harvest-items-from-the = Вы собираете { $a1 } предметов с { CASE($a2, "gen") }.
# machine draft
already-has-a-plant-growing-in-it = В { CASE($a1, "pre") } уже растёт растение!
# machine draft
cannot-be-planted-in = { CAPITALIZE(CASE($a1, "nom")) } нельзя посадить в { CASE($a2, "acc") }!
# machine draft
you-plant = Вы сажаете { CASE($a1, "acc") }.
# machine draft
the-status-display-reads-tray-efficiency = Дисплей состояния показывает: эффективность грядки <b>{ $a1 }%</b>.
# machine draft
you-carefully-shear-the-genes-off-of = Вы аккуратно срезаете гены с растения { CASE($a1, "nom") }, и оно выглядит ослабшим.
# machine draft
you-carefully-integrate-the-grafted-plan = Вы аккуратно приживляете привитую ветвь к растению { CASE($a1, "nom") }, наделяя его чертой { $a2 }.
# machine draft
use-ctrl-click-to-activate-autogrow-rmb = <b>Ctrl+клик</b> включает автовыращивание. <b>ПКМ</b> опустошает запас удобрений в лотке.
# machine draft
hydroponics-tray = гидропонный лоток
    .gen = гидропонного лотка
    .dat = гидропонному лотку
    .acc = гидропонный лоток
    .ins = гидропонным лотком
    .pre = гидропонном лотке
    .gender = male
# machine draft
a-basin-used-to-grow-plants-in = Ёмкость для выращивания растений.
# machine draft
clear-tray = Очистить грядку
# machine draft
harvest-plant = Собрать урожай
# machine draft
plant-seed = Посадить семя
# machine draft
remove-dead-plant = Убрать мёртвое растение
# machine draft
remove-weeds = Прополоть
# machine draft
scan-tray-stats = Проверить состояние лотка
# machine draft
empty-nutrients = Слить удобрения
# machine draft
graft-plant = Привить растение
# machine draft
remove-plant-gene = Удалить ген растения
# machine draft
lock-mutation = Закрепить мутацию
# machine draft
compost = В компост
# machine draft
activate-auto-grow = Включить автовыращивание
# machine draft
name-plant = { CASE($a1, "nom") } ({ CASE($a2, "nom") })
    .gen = { CASE($a1, "gen") } ({ CASE($a2, "nom") })
    .dat = { CASE($a1, "dat") } ({ CASE($a2, "nom") })
    .acc = { CASE($a1, "acc") } ({ CASE($a2, "nom") })
    .ins = { CASE($a1, "ins") } ({ CASE($a2, "nom") })
    .pre = { CASE($a1, "pre") } ({ CASE($a2, "nom") })
    .gender = { GENDER($a1) }
# machine draft
plant-trait-removal = Удаление свойства растения
# machine draft
mutation-to-lock = Мутация для блокировки
# machine draft
plant-mutation-locks = Блокировки мутаций растения
# machine draft
are-you-sure-you-wish-to-empty = Вы уверены, что хотите опустошить ёмкость с удобрениями в лотке?
# machine draft
empty-tray-nutrients = Опустошить удобрения лотка?
# machine draft
filled-with = {" "}Заполнено: { WORD($a1) }.
# machine draft
text = { WORD($a1) }{ WORD($a2) }
