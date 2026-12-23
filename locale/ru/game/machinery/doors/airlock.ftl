# machine draft
you-hear-a-click-from-the-bottom = Вы слышите щелчок снизу двери.
# machine draft
this-airlock-cycles-on-id = Этот шлюз работает в цикле по ID: { $a1 }.
# machine draft
this-airlock-cycles-with = Этот шлюз работает в цикле с: { $a1 }.
# machine draft
this-airlock-does-not-cycle = Этот шлюз не имеет цикла.
# machine draft
its-access-panel-is-smoking-slightly = Его панель доступа слегка дымится.
# machine draft
theres-a-pinned-to-the-front-you = К передней части прикреплён { CAPITALIZE(CASE($a1, "nom")) }. Отсюда не прочесть.
# machine draft
theres-a-pinned-to-the-front = Спереди приколот{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } { $a1 }...
# machine draft
the-attached-can-be-taken-down-with = Прикреплённый предмет ({ $a1 }) можно снять, нужны { $a2 }.
# machine draft
wirecutters = кусачки
# machine draft
its-been-braced-with = Оно укреплено с помощью { CASE($a1, "gen") }.
# machine draft
its-welded-shut = Приварено намертво.
# machine draft
its-wires-are-exposed = Его провода оголены!
# machine draft
its-wires-are-hidden-behind-a-welded = Его провода скрыты за приваренной железной крышкой.
# machine draft
there-is-some-shredded-plasteel-inside = Внутри немного измельчённой пластали.
# machine draft
its-wires-are-behind-an-inner-layer = Его провода скрыты за внутренним слоем пластали.
# machine draft
there-is-a-welded-plasteel-cover-hiding = Провода скрыты за приваренной пластальной крышкой.
# machine draft
there-is-a-protective-grille-over-its = Над его панелью есть защитная решётка.
# machine draft
it-looks-a-bit-stronger = Выглядит немного сильнее.
# machine draft
it-looks-very-robust = Выглядит очень крепким.
# machine draft
emergency-temporary-access-is-enabled-fo = Экстренный временный доступ включён для ID-карт отдела: { $a1 }.
# machine draft
shift-click-to-it = Shift-клик по { CASE($a1, "dat") }, чтобы { $a2 ->
         [open] открыть
        *[close] закрыть
    }.
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# machine draft
ctrl-click-to-its-bolts = Ctrl-клик по { CASE($a1, "dat") }, чтобы { $a2 ->
         [raise] поднять
        *[drop] опустить
    } болты.
# BandaStation: modular_bandastation/translations/public/ru_emotes.toml
raise = поднять руку
# machine draft
drop = бросить
# machine draft
alt-click-to-it = Alt-клик по { CASE($a1, "dat") }, чтобы { $a2 ->
         [un-electrify] снять напряжение
        *[other] навсегда подать напряжение
    }.
# machine draft
un-electrify = снять напряжение
# machine draft
permanently-electrify = навсегда электризовать
# machine draft
ctrl-shift-click-to-emergency-access = Ctrl-Shift-клик по { CASE($a1, "dat") }, чтобы { $a2 } аварийный доступ.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
disable = выключить
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
enable = включить
# machine draft
airlock-ai-control-has-been-blocked-with = Управление шлюзом через ИИ заблокировано брандмауэром. Взлом невозможен.
# machine draft
unable-to-interface-airlock-is-unrespons = Невозможно подключиться: шлюз не отвечает.
# machine draft
connection-lost-unable-to-locate-airlock = Соединение потеряно! Не удаётся найти шлюз в сети.
# machine draft
connection-lost-unable-to-hack-airlock = Связь потеряна! Не удаётся взломать шлюз.
# machine draft
airlock-ai-control-has-been-blocked-begi = Управление шлюзом через ИИ заблокировано. Начинается поиск неисправностей.
# machine draft
fault-confirmed-airlock-control-wire-dis = Неисправность подтверждена: провод управления шлюзом отключён или перерезан.
# machine draft
attempting-to-hack-into-airlock-this-may = Попытка взлома шлюза. Это может занять некоторое время.
# machine draft
transfer-complete-forcing-airlock-to-exe = Передача завершена. Принуждение шлюза выполнить программу.
# machine draft
receiving-control-information-from-airlo = Получение управляющей информации от шлюза.
# machine draft
you-headbutt-the-airlock = Вы бьёте шлюз головой!
# machine draft
has-no-maintenance-panel = У { CASE($a1, "gen") } нет панели техобслуживания!
# machine draft
you-the-maintenance-panel-of-the-airlock = Вы { $a1 ->
        [open] открываете
       *[close] закрываете
    } панель техобслуживания шлюза.
# machine draft
you-start-cutting-through-the-outer-gril = Вы начинаете прорезать внешнюю решётку.
# machine draft
cut-through-s-outer-grille = { CAPITALIZE(CASE($a1, "nom")) } прорезает внешнюю решётку { CASE($a2, "gen") }.
# machine draft
you-cut-through-s-outer-grille = Вы прорезаете внешнюю решётку { CASE($a1, "gen") }.
# machine draft
cuts-down-from = { CAPITALIZE(CASE($a1, "nom")) } срезает { CASE($a2, "acc") } с { CASE($a3, "gen") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
you-start-prying-away-s = Вы начинаете отдирать слой защиты { CASE($a1, "gen") }.
# machine draft
removes-s-shielding = { CAPITALIZE(CASE($a1, "nom")) } снимает защиту { CASE($a2, "gen") }.
# machine draft
you-remove-s = Вы снимаете слой защиты с { CASE($a1, "gen") }.
# machine draft
panel-is-closed = панель закрыта!
# machine draft
airlock-is-reinforced = шлюз усилен!
# machine draft
raising-bolts = поднятие болтов...
# machine draft
you-begin-cutting-the = Вы начинаете резать защиту...
# machine draft
cuts-through-s-shielding = { CAPITALIZE(CASE($a1, "nom")) } прорезает защитное поле { CASE($a2, "gen") }.
# machine draft
you-cut-through-s = Вы прорезаете защиту { CASE($a1, "gen") }.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
you-hear-welding = Вы слышите звук сварки.
# machine draft
you-need-at-least-sheets-of-to = Нужно как минимум { $a1 } { $a1 ->
        [one] лист
       *[few] листа
        [many] листов
    } { CASE($a2, "gen") }, чтобы укрепить { CASE($a3, "acc") }.
# machine draft
you-start-reinforcing = Вы начинаете укреплять { CASE($a1, "acc") }.
# machine draft
reinforces-with = { CAPITALIZE(CASE($a1, "nom")) } укрепляет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-reinforce-with = Вы укрепляете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
must-be-closed-before-you-can-seal = Прежде чем запечатать, нужно закрыть { CASE($a1, "acc") }!
# machine draft
has-already-been-sealed = { CAPITALIZE(CASE($a1, "nom")) } уже запечатан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
begins-sealing = { CAPITALIZE(CASE($a1, "nom")) } начинает запечатывать { CASE($a2, "acc") }.
# machine draft
you-begin-sealing = Вы начинаете запечатывать { CASE($a1, "acc") }.
# machine draft
for-some-reason-you-cant-attach = По какой-то причине вы не можете прикрепить { CASE($a1, "acc") }!
# machine draft
finishes-sealing = { CAPITALIZE(CASE($a1, "nom")) } заканчивает герметизацию { CASE($a2, "gen") }.
# machine draft
you-finish-sealing = Вы заканчиваете запечатывать { CASE($a1, "acc") }.
# machine draft
pins-to = { CAPITALIZE(CASE($a1, "nom")) } прикалывает { CASE($a2, "acc") } к { CASE($a3, "dat") }.
# machine draft
you-pin-to = Вы прикалываете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
is-blocked-by-a-seal = { CAPITALIZE(CASE($a1, "nom")) } заблокирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } печатью!
# machine draft
begins-welding-the-airlock = { CAPITALIZE(CASE($a1, "nom")) } начинает заваривать шлюз.
# machine draft
you-begin-repairing-the-airlock = Вы начинаете чинить шлюз...
# machine draft
finishes-welding = { CAPITALIZE(CASE($a1, "nom")) } заканчивает сварку { CASE($a2, "gen") }.
# machine draft
you-finish-repairing-the-airlock = Вы заканчиваете чинить шлюз.
# machine draft
the-airlock-doesnt-need-repairing = Шлюз не нуждается в ремонте.
# machine draft
begins-the-airlock = { CAPITALIZE(CASE($a1, "nom")) } начинает { $a2 ->
        [unwelding] разваривать
       *[welding] заваривать
    } шлюз.
# machine draft
you-begin-the-airlock = Вы начинаете { $a1 ->
        [unwelding] разваривать
       *[welding] заваривать
    } шлюз...
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [unwelds] разваривает
       *[other] заваривает
    } { CASE($a3, "acc") }.
# machine draft
you = Вы { $a1 }.
# machine draft
you-dont-have-the-dexterity-to-remove = У вас не хватает ловкости, чтобы снять пломбу!
# machine draft
removes-the-electronics-from-the-airlock = { CAPITALIZE(CASE($a1, "nom")) } извлекает электронику из сборки шлюза.
# machine draft
you-start-to-remove-electronics-from-the = Вы начинаете снимать электронику со сборки шлюза...
# machine draft
remove-the-seal-first = Сначала снимите печать!
# machine draft
the-airlocks-bolts-prevent-it-from-being = Болты шлюза не позволяют его взломать силой!
# machine draft
its-welded-it-wont-budge = Оно приварено, не сдвинется!
# machine draft
you-need-to-be-wielding-to-do = Для этого нужно держать { CASE($a1, "acc") } обеими руками!
# machine draft
the-airlocks-motors-resist-your-efforts = Моторы шлюза сопротивляются вашим попыткам открыть его силой!
# machine draft
despite-your-attempts-refuses-to-open = Несмотря на ваши попытки, { $a1 } отказывается открываться.
# machine draft
paintjob-for-this-airlock = Покраска для этого шлюза
# machine draft
customize = Настроить
# machine draft
this-paint-job-can-only-be-applied = Эту покраску можно наносить только на нестеклянные шлюзы.
# machine draft
main-power-is-already-offline = Основное питание уже отключено.
# machine draft
backup-power-is-already-offline = Резервное питание уже отключено.
# machine draft
cant-un-electrify-the-airlock-the-electr = Нельзя обесточить шлюз - провод электрификации перерезан.
# machine draft
the-electrification-wire-has-been-cut = Провод электрификации перерезан.
# machine draft
the-door-bolt-drop-wire-is-cut = Провод сброса болтов двери перерезан - вы не можете переключать болты двери.
# machine draft
the-door-has-no-power-you-cant = У двери нет питания, вы не можете поднять засовы.
# machine draft
the-airlock-has-been-welded-shut = Шлюз заварен!
# machine draft
the-door-bolts-are-down = Болты двери опущены!
# machine draft
link-broken-unbolting = Связь разорвана, расстыковка.
# machine draft
it-has-labels-indicating-that-it-has = На нём этикетки, указывающие на аварийный механизм открытия с { $a1 } стороны <b>просто руками</b>, даже если нет питания.
# machine draft
you-begin-unlocking-the-airlock-safety-m = Вы начинаете разблокировать предохранительный механизм шлюза...
# machine draft
s-seal-needs-to-be-removed-first = Сначала нужно снять печать { CASE($a1, "gen") }.
# machine draft
s-reinforcement-needs-to-be-removed-firs = Сначала нужно снять усиление { CASE($a1, "gen") }.
# machine draft
refuses-to-budge = { CAPITALIZE(CASE($a1, "nom")) } не поддаётся!
# machine draft
begins-prying-open = { CAPITALIZE(CASE($a1, "nom")) } начинает вскрывать { CASE($a2, "acc") }.
# machine draft
you-begin-digging-your-claws-into-with = Вы изо всех сил вонзаете когти в { CASE($a1, "acc") }!
# machine draft
you-hear-groaning-metal = Вы слышите стон металла...
# machine draft
despite-your-efforts-managed-to-resist-y = Несмотря на ваши усилия, { CAPITALIZE(CASE($a1, "nom")) } смог{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } сопротивляться вашим попыткам открыть его!
# machine draft
alert-cancelled-airlock-control-has-been = Тревога отменена. Управление шлюзом восстановлено без нашей помощи.
# machine draft
upload-access-confirmed-loading-control = Доступ на загрузку подтверждён. Загрузка управляющей программы в ПО шлюза.
# machine draft
theres-already-something-pinned-to-this = К этому шлюзу уже что-то прикреплено! Уберите это кусачками.
# machine draft
airlock = Шлюз
    .gen = Шлюза
    .dat = Шлюзу
    .acc = Шлюз
    .ins = Шлюзом
    .pre = Шлюзе
    .gender = male
# machine draft
it-opens-and-closes = Открывается и закрывается.
# machine draft
bolt = Закрыть на болты
# machine draft
close-2 = Закрыть
# machine draft
close-panel = Закрыть панель
# machine draft
electrify = Пустить ток
# machine draft
open-2 = Открыть
# machine draft
open-panel = Открыть панель
# machine draft
open-ui = Открыть интерфейс
# machine draft
pry-open = Вскрыть
# machine draft
remove-electronics = Вынуть электронику
# machine draft
repair = Починить
# machine draft
set-emergency-access = Включить аварийный доступ
# machine draft
unbolt = Открыть болты
# machine draft
unelectrify = Отключить ток
# machine draft
unset-emergency-access = Выключить аварийный доступ
# machine draft
unweld = Разварить
# machine draft
weld-shut = Заварить
# machine draft
remove-shielding = Снять защиту
# machine draft
cut-shielding = Разрезать защиту
# machine draft
raise-bolts = Поднять болты
# machine draft
weld-the-airlock-shut = завариваете шлюз
# machine draft
unweld-the-airlock = развариваете шлюз
# machine draft
headbutts-the-airlock = { CAPITALIZE(CASE($a1, "nom")) } бьётся головой о шлюз.
# machine draft
headbutts-the-airlock-good-thing-theyre = { CAPITALIZE(CASE($a1, "nom")) } бьётся головой о шлюз. Хорошо, что на голове шлем.
# machine draft
begins-removing-the-seal-from = { CAPITALIZE(CASE($a1, "nom")) } начинает снимать пломбу с { CASE($a2, "gen") }.
# machine draft
you-begin-removing-s-pneumatic-seal = Вы начинаете снимать пневмопломбу с { CASE($a1, "gen") }.
# machine draft
finishes-removing-the-seal-from = { CAPITALIZE(CASE($a1, "nom")) } снимает пломбу с { CASE($a2, "gen") }.
# machine draft
you-finish-removing-s-pneumatic-seal = Вы снимаете пневмопломбу с { CASE($a1, "gen") }.
# machine draft
wires-are-protected = Провода защищены!
