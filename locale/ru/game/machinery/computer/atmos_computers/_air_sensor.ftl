# machine draft
click-with-hand-to-turn-it-off = Щёлкните рукой, чтобы выключить.
# machine draft
sensor-turned-off = датчик выключен
# machine draft
ports-reset = порты сброшены
# machine draft
port = { $a1 ->
         [input] Входной
        *[output] Выходной
    } порт
# machine draft
input = вход
# machine draft
output = выход
# machine draft
configured = { CAPITALIZE(CASE($a1, "nom")) } настроен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# machine draft
has-connected-to-its = { CAPITALIZE(CASE($a1, "nom")) } подключил { CASE($a2, "acc") } к своему { CASE($a3, "dat") }.
# machine draft
has-been-added-to-multitool-buffer = { CAPITALIZE(CASE($a1, "nom")) } добавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в буфер мультитула.
# machine draft
its-in-place = Он <b>прикручен</b> на месте.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
wrenched = прикручена
# machine draft
it-should-be-in-place-to-turn = Чтобы включить его, он должен быть <b>прикручен</b> на месте.
# machine draft
it-could-be-apart = Его можно разобрать <b>сваркой</b>.
# BandaStation: code/modules/food_and_drinks/machinery/smartfridge.dm
welded = приварены
# machine draft
click-with-hand-to-turn-it-on = Нажмите рукой, чтобы включить.
# machine draft
select-sensor-purpose = Выберите назначение датчика
# machine draft
select-sensor-id = Выберите ID датчика
# machine draft
sensor-turned-on = датчик включён
# machine draft
dismantling-sensor = разборка датчика
# machine draft
sensor-dismanteled = датчик разобран
# machine draft
use-a-multitool-to-link-it-to = Используйте мультитул, чтобы связать его с инжектором, вентиляцией или воздушной сигнализацией либо сбросить порты.
# machine draft
dismantle = Разобрать
# machine draft
unwrench = Открутить
# machine draft
wrench = Закрутить
# machine draft
link-logged-injectors-vents = Привязать записанные инжекторы и вентиляции
# machine draft
reset-all-i-o-ports = Сбросить все порты ввода-вывода
