# machine draft
cuts-the-cable = { CAPITALIZE(CASE($a1, "nom")) } перерезает кабель.
# machine draft
you-cut-the-cable = Вы перерезаете кабель.
# machine draft
total-power-load-excess-power = Общая мощность: { $a1 }{"\u000A"}Нагрузка: { $a2 }{"\u000A"}Избыточная мощность: { $a3 }
# machine draft
the-cable-is-not-powered = На кабеле нет питания.
# machine draft
l1 = L1: { $a1 ->
        [Connect] подключено
       *[Disconnect] отключено
    }.
# machine draft
connect = Подключить
# BandaStation: code/modules/bitrunning/objects/hololadder.dm
disconnect = отключить
# machine draft
l2 = L2: { $a1 ->
        [Connect] подключено
       *[Disconnect] отключено
    }.
# machine draft
l3 = L3: { $a1 ->
        [Connect] подключено
       *[Disconnect] отключено
    }.
# machine draft
you-toggle-l1-connection = Вы переключаете соединение L1.
# machine draft
you-toggle-l2-connection = Вы переключаете соединение L2.
# machine draft
you-toggle-l3-connection = Вы переключаете соединение L3.
# BandaStation: code/game/turfs/closed/walls.dm
you-dont-have-the-dexterity-to-do = У вас недостаточно ловкости для этого!
# machine draft
you-push-the-reset-button = Вы нажимаете кнопку сброса.
# machine draft
cable = { $a1 ->
        [piece] кусок
       *[coil] моток
    } кабеля
# BandaStation: code/game/objects/structures/tables_racks.dm
piece = кусок
# machine draft
coil = виток
# machine draft
a-of-insulated-power-cable = { $a1 ->
        [piece] Кусок
       *[coil] Моток
    } изолированного силового кабеля.
# machine draft
multilayer-cable-hub = многослойный кабельный узел
# machine draft
a-multilayer-cable-hub = Многослойный кабельный узел.
# machine draft
multi-z-layer-cable-hub = мультиуровневый кабельный узел
# machine draft
a-multi-z-layer-cable-hub = Кабельный узел мультиуровня.
# machine draft
limb-not-damaged = конечность не повреждена
# machine draft
starts-to-fix-some-of-the-wires = { CAPITALIZE(CASE($a1, "nom")) } начинает чинить провода в { CASE($a3, "pre") }{ $a2 ->
        [his] {""}
        [her] {""}
        [their] {""}
        [its] {""}
       *[other] {" "}{ $a2 }
    }.
# machine draft
s = { CASE($a1, "gen") }
# machine draft
you-start-fixing-some-of-the-wires = Вы начинаете чинить проводку в { CASE($a2, "pre") }{ $a1 ->
        [your] {""}
       *[other] {" "}у { $a1 }
    }.
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
you-can-only-lay-cables-on-catwalks = Кабели можно прокладывать только на мостках и обшивке!
# machine draft
there-is-no-cable-left = Кабель закончился!
# machine draft
you-cant-lay-cable-at-a-place = Вы не можете проложить кабель так далеко!
# machine draft
theres-already-a-cable-at-that-position = В этой позиции уже есть кабель!
# machine draft
use-it-in-hand-to-change-the = <b>Используйте в руке</b>, чтобы, помимо прочего, сменить слой прокладки.
# machine draft
is-making-a-noose-with-it-looks = { CAPITALIZE(CASE($a1, "nom")) } делает петлю из { CASE($a2, "gen") }! Похоже на попытку самоубийства!
# machine draft
is-strangling-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } душит себя с помощью { CASE($a3, "gen") }! Похоже на попытку самоубийства!
