# machine draft
inserts-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") } в { CASE($a3, "acc") }!
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-insert-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
you-sense-your-form-change-as-you = Вы ощущаете, как ваша форма меняется, пока вас загружают в { CASE($a1, "acc") }.
# machine draft
you-feel-your-control-fade-as-ejects = Вы чувствуете, как контроль ослабевает, когда { CAPITALIZE(CASE($a1, "nom")) } выбрасывается из { CASE($a2, "gen") }.
# machine draft
s-parts-look-loose = Детали { CASE($a1, "gen") } выглядят разболтанными.
# machine draft
s-parts-look-very-loose = Детали { CASE($a1, "gen") } выглядят совсем разболтанными!
# machine draft
is-in-pristine-condition = { CAPITALIZE(CASE($a1, "nom")) } в идеальном состоянии.
# machine draft
maintenance-panel-is = Панель обслуживания { $a2 ->
        [open] открыта
       *[closed] закрыта
    }.
# machine draft
you-can-use-a-screwdriver-to = Вы можете <b>отвёрткой</b> { $a1 ->
        [open] открыть
       *[close] закрыть
    } её.
# machine draft
control-panel-is = Панель управления { $a2 ->
        [locked] заблокирована
       *[unlocked] разблокирована
    }.
# machine draft
alt-click-to-control-panel = { $a3 ->
        [unlock] Разблокировать
       *[lock] Заблокировать
    } панель управления: Alt-клик{ $a1 }
# machine draft
a-pai-device-installed = Установлено устройство пИИ.
# machine draft
you-can-use-a-hemostat-to-remove = Вы можете извлечь его <b>гемостатом</b>.
# BandaStation: code/game/machinery/barsigns.dm
access-denied = в доступе отказано!
# machine draft
cover-unlocked = крышка разблокирована
# BandaStation: code/game/objects/items/devices/vaporizer.dm
slot-occupied = слот занят!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
turned-off = выключение
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
turned-on = включение
# machine draft
already-sapient = уже разумен!
# machine draft
open-maintenance-panel-first = сначала откройте техпанель!
# machine draft
error = ошибка!
# machine draft
access-panel-must-be-closed = панель доступа должна быть закрыта!
# machine draft
no-access = нет доступа
# machine draft
no-repairs-needed = ремонт не нужен!
# machine draft
maintenance-panel-closed = техпанель закрыта!
# machine draft
open-the-access-panel = откройте панель доступа!
# machine draft
removing-pai = извлекаем пИИ...
# machine draft
personality-already-present = личность уже есть!
# machine draft
slot-inaccessible = слот недоступен!
# machine draft
incompatible-firmware = несовместимая прошивка!
# machine draft
pai-is-inactive = пИИ неактивен!
# machine draft
or-use-your-id-on = {" "}или ID-карта{" "}
# machine draft
name-change = Смена имени
# machine draft
you-repair = Вы чините { CASE($a1, "acc") }.
# machine draft
you-eject-from = Вы вытаскиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
you-feel-yourself-fade-as-your-personali = Вы чувствуете, как угасаете: ваша матрица личности сбрасывается!
# machine draft
personality-matrix-reset = Матрица личности сброшена!
# machine draft
the-bots-personality-download-has-been-d = Загрузка личности в бота отключена!
# machine draft
new-personality-installed-successfully = Новая личность успешно установлена!
# machine draft
this-machine-is-designated-would-you-lik = Это устройство обозначено как { $a1 }. Хотите обновить регистрацию?
# machine draft
do-you-wish-to-be-renamed-to = Хотите, чтобы вас переименовали в { $a1 }?
# machine draft
blows-apart = { CAPITALIZE(CASE($a1, "nom")) } разлетается на части!
# machine draft
override-detected = (#$*#$^^( ОБНАРУЖЕНО ПЕРЕОПРЕДЕЛЕНИЕ
# machine draft
s-interface-is-not-responding = Интерфейс { CASE($a1, "gen") } не отвечает!
# machine draft
controls-are-now = Управление теперь { $a1 ->
        [locked] заблокировано
       *[unlocked] разблокировано
    }.
# machine draft
the-maintenance-panel-is-locked = Техническая панель заблокирована!
# machine draft
the-maintenance-panel-is-now = Техническая панель теперь { $a1 ->
        [opened] открыта
       *[closed] закрыта
    }.
# machine draft
repairs = { CAPITALIZE(CASE($a1, "nom")) } чинит { CASE($a2, "acc") }!
# machine draft
uses-to-pull-out-of = { CAPITALIZE(CASE($a1, "nom")) } вытаскивает { CASE($a3, "acc") } из { CASE($a4, "gen") } с помощью { CASE($a2, "gen") }!
# machine draft
you-pull-out-of-with = Вы вытаскиваете { CASE($a1, "acc") } из { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }.
# machine draft
flies-out-of = { CAPITALIZE(CASE($a1, "nom")) } вылетает из { CASE($a2, "gen") }!
# machine draft
you-are-forcefully-ejected-from = Вас с силой выбрасывает из { CASE($a1, "gen") }!
# machine draft
call-command-to-a-bot-has-been = Команда вызова бота сброшена.
# machine draft
you-overload-s = Вы перегружаете у { CASE($a1, "gen") } узел: { WORD($a2) }.
# machine draft
you-fail-to-repair-s = Вам не удаётся починить у { CASE($a1, "gen") } узел: { WORD($a2) }.
# machine draft
you-reset-the-s = Вы сбрасываете у { CASE($a1, "gen") } узел: { WORD($a2) }.
# machine draft
software-restored-to-standard = Программное обеспечение восстановлено до стандартного.
# machine draft
ejecting-personality-chip = Извлекаю чип личности.
# machine draft
responding = Отвечаю.
