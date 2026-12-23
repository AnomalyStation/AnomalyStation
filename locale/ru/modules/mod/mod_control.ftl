# machine draft
fall-apart-completely-destroyed = { CAPITALIZE(CASE($a1, "nom")) } развалива{ GENDER($a1) ->
        [plural] ются
       *[other] ется
    }, полностью уничтожен{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    }!
# machine draft
charge = Заряд: { $a1 }.
# machine draft
no-core = Нет ядра
# machine draft
selected-module = Выбранный модуль: { $a1 }.
# BandaStation: code/__DEFINES/preferences.dm
none = Нет
# machine draft
you-could-equip-it-to-turn-it = Можно надеть это, чтобы включить.
# machine draft
you-could-open-the-cover-with-a = Вы можете открыть крышку <b>отвёрткой</b>.
# machine draft
you-could-close-the-cover-with-a = Вы можете закрыть крышку <b>отвёрткой</b>.
# machine draft
you-could-use-modules-on-it-to = Вы можете использовать на нём <b>модули</b>, чтобы установить их.
# machine draft
you-could-remove-modules-with-a-crowbar = Модули можно снять с помощью <b>лома</b>.
# machine draft
you-could-update-the-access-lock-with = Вы можете обновить замок доступа с помощью <b>ID</b>.
# machine draft
you-could-access-the-wire-panel-with = Вы можете получить доступ к панели проводки с помощью <b>инструмента для проводов</b>.
# machine draft
you-could-remove-with-a-wrench = Вы могли бы убрать { CASE($a1, "acc") } <b>гаечным ключом</b>.
# machine draft
you-could-use-a-mod-core-on = Вы можете использовать на этом <b>ядро МОД</b>, чтобы установить его.
# machine draft
you-could-install-an-ai-or-pai = Вы можете установить ИИ или пИИ с помощью их <b>карты хранения</b>.
# machine draft
you-could-remove-with-an-intellicard = Вы можете извлечь { CASE($a1, "acc") } с помощью <b>интеллиплаты</b>.
# machine draft
you-could-copy-set-link-frequency-with = Вы можете скопировать/задать частоту связи с помощью <b>мультитула</b>.
# machine draft
you-could-examine-it-more-thoroughly = <i>Вы могли бы осмотреть это внимательнее...</i>
# machine draft
text = <i>{ $a1 }</i>
# machine draft
unit-active = устройство активно!
# machine draft
parts-extended = части выдвинуты!
# BandaStation: code/modules/surgery/organs/internal/heart/heart_anomalock.dm
no-core-2 = нет ядра!
# BandaStation: code/modules/surgery/organs/internal/heart/heart_anomalock.dm
removing-core = извлечение ядра...
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# BandaStation: code/modules/surgery/organs/internal/heart/heart_anomalock.dm
core-removed = ядро извлечено
# machine draft
cover = Крышка { $a1 ->
        [closing] закрывается
       *[opening] открывается
    }...
# machine draft
closing = закрывается
# machine draft
opening = открывается
# machine draft
cover-2 = крышка { $a1 ->
        [closed] закрыта
       *[opened] открыта
    }
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# BandaStation: code/game/machinery/_machinery.dm
opened = открыта
# machine draft
cover-closed = крышка закрыта!
# machine draft
insufficient-access = недостаточно доступа!
# machine draft
which-module-to-remove = Какой модуль извлечь?
# machine draft
module-removal = Удаление модуля
# machine draft
no-modules = нет модулей!
# machine draft
already-has-core = уже есть ядро!
# BandaStation: code/modules/surgery/organs/internal/heart/heart_anomalock.dm
core-installed = ядро установлено
# machine draft
access = доступ { $a1 ->
        [locked] заблокирован
       *[unlocked] разблокирован
    }
# BandaStation: code/modules/power/apc/apc_tool_act.dm
locked = заблокирован
# BandaStation: code/modules/power/apc/apc_tool_act.dm
unlocked = разблокирован
# machine draft
electromagnetic-pulse-detected = { $a1 ->
        [Light] Обнаружен слабый электромагнитный импульс!
       *[Strong] Обнаружен сильный электромагнитный импульс!
    }
# machine draft
light = Свет
# machine draft
strong = Сильный
# machine draft
you-feel-heat-up-from-the-emp = Вы чувствуете, как { CAPITALIZE(CASE($a1, "nom")) } нагревается от ЭМИ, слегка обжигая вас.
# machine draft
tries-to-s = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 } { CASE($a3, "acc") } { CASE($a4, "acc") }...
# machine draft
is-trying-to-your = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 } ваш { CASE($a3, "acc") }!
# BandaStation: code/datums/elements/strippable.dm
you-hear-rustling = Вы слышите шорох.
# machine draft
tries-to-press-s-s-power-button = { CAPITALIZE(CASE($a1, "nom")) } пытается нажать кнопку питания { CASE($a3, "gen") } { CASE($a2, "gen") }...
# machine draft
is-trying-to-press-your-s-power = { CAPITALIZE(CASE($a1, "nom")) } пытается нажать кнопку питания вашего { CASE($a2, "gen") }!
# machine draft
s-s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { CASE($a3, "gen") } { CASE($a4, "acc") }.
# machine draft
s-your = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } ваш { CASE($a3, "acc") }!
# machine draft
presses-s-s-power-button = { CAPITALIZE(CASE($a1, "nom")) } нажимает кнопку питания { CASE($a3, "gen") } { CASE($a2, "gen") }.
# machine draft
presses-your-s-power-button = { CAPITALIZE(CASE($a1, "nom")) } нажимает кнопку питания вашего { CASE($a2, "gen") }!
# machine draft
incompatible-with = несовместимо с { CASE($a1, "ins") }!
# machine draft
above-complexity-max = превышена максимальная сложность!
# machine draft
lacking-required-parts = не хватает нужных деталей!
# machine draft
cant-install = нельзя установить!
# machine draft
added = { $a1 } добавлено
# machine draft
access-updated = доступ обновлён
# BandaStation: code/game/machinery/slotmachine.dm
no-power = нет энергии!
# machine draft
has-already-been-coated-with-red-thats = { CAPITALIZE(CASE($a1, "nom")) } уже покрыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } красным, быстрее не получится!
# machine draft
its-too-dangerous-to-smear-on-while = Слишком опасно размазывать { CASE($a1, "acc") } по { CASE($a2, "dat") }, пока { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } активн{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-slather-the-red-gunk-over-making = Вы размазываете красную гадость по { CASE($a1, "dat") }, делая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } быстрее.
