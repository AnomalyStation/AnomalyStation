# BandaStation: code/modules/events/radiation_leak.dm
wrenching-a-few-valves = закрутить несколько клапанов
# BandaStation: code/modules/events/radiation_leak.dm
tightening-its-bolts = затянуть болты
# machine draft
crowbaring-its-panel = { $a1 ->
        [down] опустить панель ломом
       *[up] поднять панель ломом
    }
# BandaStation: code/game/objects/structures/ladders.dm
down = спускается вниз
# BandaStation: code/game/objects/structures/ladders.dm
up = поднимается наверх
# BandaStation: code/modules/events/radiation_leak.dm
tightening-some-screws = затянуть винты
# machine draft
checking-its = { $a1 ->
        [wires] проверить проводку
       *[circuits] проверить микросхемы
    }
# BandaStation: code/modules/events/radiation_leak.dm
wires = проводку
# BandaStation: code/modules/events/radiation_leak.dm
circuits = микросхемы
# machine draft
welding-its-panel = { $a1 ->
        [open] разрезать панель сваркой
       *[shut] заварить панель
    }
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# BandaStation: code/modules/events/radiation_leak.dm
shut = заварить
# BandaStation: code/modules/events/radiation_leak.dm
analyzing-its-readings = проанализировать показатели
# BandaStation: code/modules/events/radiation_leak.dm
cutting-some-excess-wires = обрезать лишние провода
# BandaStation: code/modules/events/radiation_leak.dm
starts-to-emanate-a-horrible-green-gas = { CAPITALIZE($a1) } начинает испускать ужасный зеленый газ!
# machine draft
its-emanating-a-green-gas-you-could = <i>Он испускает зелёный газ... Вероятно, вы можете остановить его с помощью { CASE($a1, "gen") }.</i>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
or = {" "}или{" "}
# BandaStation: code/modules/events/radiation_leak.dm
the-gas-emanating-from-dissipates = Газ, исходящий от { $a1 } рассеивается.
# BandaStation: code/modules/events/radiation_leak.dm
fixing-leak = устраняем протечку...
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# BandaStation: code/modules/events/radiation_leak.dm
leak-repaired = протечка исправлена
# machine draft
engineering-division = { $a1 }: инженерный отдел
# machine draft
a-radiation-leak-has-been-detected-in = Обнаружена утечка радиации в зоне: { $a1 }. Всему экипажу покинуть опасный участок. Наши { $a2 ->
        [mechanics] механики сообщают
        [engineers] инженеры сообщают
        [scientists] учёные сообщают
        [interns] стажёры сообщают
        [sensors] датчики показывают
       *[readings] приборы показывают
    }, что причиной служит находящийся там механизм. Почините его как можно скорее, чтобы остановить утечку.
# machine draft
an-unknown-area = неизвестная зона
