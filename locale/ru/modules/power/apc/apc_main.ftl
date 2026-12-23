# machine draft
apc = ЛКП { CASE($a1, "gen") }
# BandaStation: code/modules/power/apc/apc_main.dm
toggle-interface-lock = Переключить блокировку интерфейса
# BandaStation: code/modules/power/apc/apc_main.dm
the-cover-is-broken-and-can-probably = Панель сломана, и её можно <i>поддеть</i>, приложив достаточное усилие.
# BandaStation: code/modules/power/apc/apc_main.dm
the-cover-is-missing-but-can-be = Панель отсутствует, но может быть заменена с использованием новой панели.
# machine draft
the-cover-is-and-the-power-cell = Крышка { $a1 ->
        [removed] снята
       *[open] открыта
    }, а энергоячейка { $a2 ->
        [installed] установлена
       *[missing] отсутствует
    }.
# BandaStation: code/modules/power/apc/apc_main.dm
removed = убрана
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/power/apc/apc_main.dm
installed = установлена
# BandaStation: code/modules/clothing/under/_under.dm
missing = отсутствуют
# machine draft
its-wired-up-the-electronics-are-install = Проводка { $a1 ->
        [not] не подключена
       *[other] подключена
    }.{"\u000A"}{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}Электроника { $a2 } установлена.
# BandaStation: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm
not = не является
# machine draft
nt = не
# BandaStation: code/modules/power/apc/apc_main.dm
the-cover-is-closed-something-is-wrong = Панель закрыта. С ней что-то не так. Она не работает.
# BandaStation: code/modules/power/apc/apc_main.dm
the-cover-is-broken-it-may-be = Панель повреждена. Возможно, будет сложно открыть.
# BandaStation: code/modules/power/apc/apc_main.dm
the-cover-is-closed = Панель закрыта.
# BandaStation: code/modules/power/apc/apc_main.dm
the-apc-cover-is-knocked-down = Панель ЛКП сбита!
# BandaStation: code/__DEFINES/modular_computer.dm
equipment = Оборудование
# BandaStation: code/modules/power/apc/apc_main.dm
lighting = Освещение
# BandaStation: code/modules/power/apc/apc_main.dm
environment = Окружение
# machine draft
remote-access-detected = Обнаружен удалённый доступ.{ $a1 }
# BandaStation: code/modules/power/apc/apc_main.dm
interface-unlocked = {" "}Интерфейс разблокирован.
# machine draft
connected-to = Подключено к { CASE($a1, "dat") }.
# machine draft
disconnected-from = Отключено от { CASE($a1, "gen") }.
# BandaStation: code/modules/power/apc/apc_main.dm
remote-access-canceled-interface-locked = Удалённый доступ отменён. Интерфейс заблокирован.
# BandaStation: code/modules/power/apc/apc_main.dm
the-apc-does-not-respond-to-the = ЛКП не отвечает на команду!
# BandaStation: modular_bandastation/translations/public/ru_names/area_power_controller.toml
area-power-controller = локальный контроллер питания
    .gen = локального контроллера питания
    .dat = локальному контроллеру питания
    .acc = локальный контроллер питания
    .ins = локальным контроллером питания
    .pre = локальном контроллере питания
    .gender = male
# machine draft
a-control-terminal-for-the-areas-electri = Терминал управления электросистемами помещения.
# machine draft
toggle-environment-power = Питание системы среды
# machine draft
toggle-equipment-power = Питание оборудования
# machine draft
toggle-lighting-power = Питание освещения
# machine draft
toggle-power = Включить или выключить
