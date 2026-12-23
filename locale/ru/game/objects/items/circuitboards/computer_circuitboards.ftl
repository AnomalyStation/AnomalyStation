# machine draft
theres-a-small-blinking-light = виден маленький мигающий огонёк!
# machine draft
the-board-is-configured-to = Плата настроена на { $a1 }.
# machine draft
track-all-station-and-mining-alarms = следит за всеми тревогами станции и шахт
# machine draft
track-alarms-on-the-same-z-level = отслеживает тревоги на том же уровне по Z
# machine draft
the-board-mode-can-be-changed-with = Режим платы можно сменить <b>мультитулом</b>.
# machine draft
multitool = мультитул
# machine draft
tracking-set-to = слежение установлено на { $a1 ->
         [station] станцию
        *[z-level] Z-уровень
    }
# BandaStation: code/datums/quirks/positive_quirks/spacer.dm
station = станционной
# machine draft
z-level = Z-уровень
# machine draft
the-board-is-configured-for-tram-id = Плата настроена на ID трамвая { $a1 } и установку { CASE($a2, "gen") }.
# machine draft
window-mounted-or-standalone = Оконный или отдельностоящий?
# machine draft
off-the-rails = Сошёл с рельсов
# machine draft
is-now-aligned-in-installation-mode = { CAPITALIZE(CASE($a1, "nom")) } выровнен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в режиме установки { $a2 }.
# machine draft
which-tram = Какой трам?
# machine draft
is-now-programmed-to-control = { CAPITALIZE(CASE($a1, "nom")) } теперь запрограммирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на управление { CASE($a2, "ins") }.
# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
unknown = Неизвестный
# machine draft
board-mode-is-broken = режим доски сломан!
# machine draft
choose-a-slot-machine-theme = Выберите тему игрового автомата
# machine draft
theme-selection = Выбор темы
# machine draft
you-set-the-board-to-the-theme = Вы устанавливаете для доски тему { CASE($a1, "acc") }.
# machine draft
illegal-slot-machine-loaded = нелегальный игровой автомат загружен
# machine draft
receiver-spectrum-set-to = Спектр приёма установлен: { $a1 }.
# machine draft
broad = Широкий
# machine draft
standard = Стандартный
# machine draft
the-spectrum-chip-is-unresponsive = Чип спектра не отвечает.
# machine draft
you-adjust-s-routing-and-receiver-spectr = Вы настраиваете маршрутизацию и спектр приёмника { CASE($a1, "gen") }, открывая особые поставки и контрабанду.
# machine draft
you-change-the-routing-protocols-allowin = Вы меняете протоколы маршрутизации, позволяя десантной капсуле приземляться в любом месте станции.
# machine draft
you-reset-the-destination-routing-protoc = Вы сбрасываете протоколы маршрутизации назначения и спектр приёмника до заводских настроек.
# machine draft
the-board-is-configured-to-researched-no = Плата настроена { $a1 ->
        [silence] не сообщать
       *[announce] сообщать
    } по радио об исследованных узлах.
# machine draft
the-board-is-and-can-be-with = Плата { $a1 ->
        [locked] заблокирована
       *[unlocked] разблокирована
    }, и её можно { $a2 ->
        [unlocked] разблокировать
       *[locked] заблокировать
    } с помощью ID с доступом к исследованиям.
# machine draft
you-magnetically-trigger-the-locking-mec = Вы магнитным образом запускаете механизм блокировки, заставляя его разблокироваться.
# machine draft
you-overload-the-node-announcement-chip = Вы перегружаете чип оповещения узлов, заставляя объявлять каждый узел в общем канале.
# machine draft
unlock-with = { CAPITALIZE(CASE($a1, "nom")) } открывает { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }.
# machine draft
you-unlock-with = Вы открываете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
you-hear-a-soft-beep = Вы слышите тихий писк.
# machine draft
library-visitor-console = Консоль посетителя библиотеки
# machine draft
defaulting-access-protocols = Возврат к протоколам доступа по умолчанию.
# machine draft
book-inventory-management-console = Консоль управления книжным фондом
# machine draft
access-protocols-successfully-updated = Протоколы доступа успешно обновлены.
# machine draft
console-will-automatically-link-on-shutt = Консоль автоматически свяжется по завершении шаттла.
# machine draft
no-shuttle-available-for-linking = Нет доступного шаттла для связывания.
# machine draft
cannot-link-to-this-kind-of-shuttle = Невозможно привязаться к этому типу шаттла!
# machine draft
the-tram-id-can-be-changed-with = ID трамвая можно изменить <b>мультитулом</b>. Режим установки меняется <b>отвёрткой</b>.
# machine draft
is-set-to-the-theme-you-can = Для { CASE($a1, "gen") } выбрана тема «{ $a2 }». Изменить настройку можно отвёрткой.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locked = заблокирован
# machine draft
no-access = нет доступа!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# machine draft
announcements = оповещения { $a1 ->
        [enabled] включены
       *[disabled] выключены
    }
