# machine draft
you-cant-do-that = Так нельзя!
# machine draft
theres-nothing-attached-to-the-iv-drip = К капельнице ничего не подключено!
# machine draft
cant-inject-into-this = Сюда нельзя вводить!
# machine draft
is-detached-from = { CAPITALIZE(CASE($a1, "nom")) } отсоединён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } от { CASE($a2, "gen") }.
# machine draft
attaches-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляет { CASE($a2, "acc") } к { CASE($a3, "dat") }.
# machine draft
you-attach-to = Вы прикрепляете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
not-empty = не пусто!
# BandaStation: code/datums/components/bayonet_attachable.dm
attached = прикрепление
# machine draft
flow-minimized = поток минимальный
# machine draft
flow-maximized = поток максимальный
# machine draft
pings = { CAPITALIZE(CASE($a1, "nom")) } звякает.
# machine draft
beeps-loudly = { CAPITALIZE(CASE($a1, "nom")) } громко пищит.
# machine draft
begins-attaching-to = { CAPITALIZE(CASE($a1, "nom")) } начинает прикреплять { CASE($a2, "acc") } к { CASE($a3, "dat") }...
# machine draft
you-begin-attaching-to = Вы начинаете прикреплять { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
the-iv-drip-is-now = Капельница теперь в режиме { $a1 ->
         [injecting] введения
        *[other] забора крови
    }.
# machine draft
injecting = введение
# machine draft
taking-blood = забор крови
# machine draft
is = { CAPITALIZE(CASE($a1, "nom")) } - { $a2 }.
# machine draft
attached-is-with-units-of-liquid = Прикреплено: { $a1 }, жидкости в нём { $a2 } ед.
# machine draft
attached-is-an-empty = Прикреплён пустой { CASE($a1, "nom") }.
# machine draft
it-has-an-internal-chemical-storage = Имеется встроенное хранилище химикатов.
# machine draft
no-chemicals-are-attached = Химикаты не подключены.
# machine draft
is-connected = { $a1 ->
         [Nothing] Ничего не подключено.
        *[other] Подключено: { $a1 }.
    }
# BandaStation: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm
nothing = Ничего
# machine draft
the-iv-drip-needle-is-ripped-out = Игла капельницы вырывается из вас, оставляя открытую кровоточащую рану!
# machine draft
set-to = { $a1 ->
    [inject] Режим вливания
   *[other] Режим забора крови
 }
# machine draft
take-needle-out = Вынуть иглу
# machine draft
eject-container = Извлечь ёмкость
# machine draft
load-container = Вставить ёмкость
# machine draft
set-flow-to-min = Установить минимальный поток
# machine draft
set-flow-to-max = Установить максимальный поток
