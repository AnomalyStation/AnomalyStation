# machine draft
it-is-currently-set-to-go-in = Сейчас настроено на движение задним ходом.
# machine draft
left-click-with-a-wrench-to-rotate = {"\u000A"}Левый клик <b>гаечным ключом</b>, чтобы повернуть по часовой стрелке.
# machine draft
right-click-with-a-wrench-to-rotate = Правый клик <b>гаечным ключом</b>, чтобы повернуть против часовой стрелки.
# machine draft
left-click-with-a-screwdriver-to-invert = Щёлкните левой кнопкой с <b>отвёрткой</b>, чтобы изменить его направление.
# machine draft
right-click-with-a-screwdriver-to-flip = Щёлкните правой кнопкой с <b>отвёрткой</b>, чтобы перевернуть его ремень.
# machine draft
left-click-with-a-multitool-to-toggle = Щёлкните левой кнопкой <b>мультитулом</b>, чтобы переключить подачу питания на этот конвейер по кабелю. Переключение подключает и отключает.
# machine draft
using-another-conveyor-belt-assembly-on = Использование ещё одной <b>сборки конвейерной ленты</b> на этом разместит <b>новую конвейерную ленту<b> в направлении, куда указывает эта.
# machine draft
you-cannot-place-a-conveyor-belt-on = Нельзя поставить конвейерную ленту поверх другой конвейерной ленты.
# machine draft
struggles-to-pry-up-with = { CAPITALIZE(CASE($a1, "nom")) } с трудом поддевает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-struggle-to-pry-up-with = Вы с трудом поддеваете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
you-remove = Вы убираете { CASE($a1, "acc") }.
# BandaStation: code/game/machinery/_machinery.dm
you-rotate = Вы поворачиваете { CASE($a1, "acc") }.
# machine draft
you-set-s-direction = Вы устанавливаете направление { CASE($a1, "gen") }: { $a2 }.
# machine draft
backwards = назад
# machine draft
back-to-default = обратно по умолчанию
# machine draft
you-set-s-wire-mode = Вы устанавливаете режим проводов { CASE($a1, "gen") }: { $a2 ->
        [on] включён
       *[off] выключен
    }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
you-flip-s-belt = { $a2 ->
        [around] Вы переворачиваете ленту { CASE($a1, "gen") }.
       *[other] Вы возвращаете ленту { CASE($a1, "gen") } в обычное положение.
    }
# machine draft
around = вокруг
# machine draft
back-to-normal = снова норма
# machine draft
set-the-speed-of-the-conveyor-belts = Задайте скорость конвейерных лент в секундах
# machine draft
speed = Скорость
# machine draft
you-change-the-time-between-moves-to = Вы меняете время между перемещениями на { $a1 } { $a1 ->
        [one] секунду
       *[few] секунды
        [many] секунд
    }.
# machine draft
you-detach = Вы отсоединяете { CASE($a1, "acc") }.
# machine draft
you-set-to-configuration = Вы переводите { CASE($a1, "acc") } в { $a2 ->
        [default] конфигурацию по умолчанию
       *[other] одностороннюю конфигурацию
    }.
# machine draft
one-way = в одну сторону
# machine draft
default = по умолчанию
# machine draft
you-set-to-position = Вы устанавливаете { CASE($a1, "acc") } в { $a2 ->
        [inverted] перевёрнутое
       *[normal] обычное
    } положение.
# machine draft
inverted = перевёрнутый
# machine draft
normal = обычный
# machine draft
is-set-to-position-it-can-be = { CAPITALIZE(CASE($a1, "nom")) }: { $a2 ->
        [inverted] перевёрнутое
       *[normal] обычное
    } положение. Повернуть можно <b>гаечным ключом</b>.
# machine draft
you-have-linked-all-nearby-conveyor-belt = Вы связали все ближайшие конвейерные сборки с этим переключателем.
# machine draft
the-conveyor-switch-did-not-detect-any = Переключатель конвейера не обнаружил связанных конвейерных лент в радиусе действия.
# machine draft
you-cannot-place-a-conveyor-belt-under = Вы не можете положить конвейерную ленту под себя!
# machine draft
you-link-the-switch-to-the-conveyor = Вы подключаете переключатель к сборке конвейерной ленты.
# machine draft
is-set-to-configuration-it-can-be = У { CASE($a1, "gen") } выбрана конфигурация: { $a2 }. Изменить её можно <b>отвёрткой</b>.
# machine draft
is-set-to-move-seconds-per-belt = У { CASE($a1, "gen") } время перемещения на одну секцию ленты: { $a2 } сек. Изменить его можно <b>мультитулом</b>.
# machine draft
use-a-conveyor-switch-assembly-on-this = Перед установкой примените к нему сборку переключателя конвейерной ленты, чтобы подключить к рычагу.
# machine draft
detach = Отсоединить
# machine draft
view-wires = Осмотреть провода
# machine draft
extend-current-conveyor-belt = Продлить конвейерную ленту
# machine draft
rotate-conveyor-belt-clockwise = Повернуть конвейерную ленту по часовой стрелке
# machine draft
rotate-conveyor-belt-counterclockwise = Повернуть конвейерную ленту против часовой стрелки
# machine draft
invert-conveyor-belt = Обратить ход конвейерной ленты
# machine draft
flip-conveyor-belt = Перевернуть конвейерную ленту
# machine draft
toggle-conveyor-belt-wire-mode = Переключить проводной режим конвейера
# machine draft
toggle-forwards = Переключить ход вперёд
# machine draft
toggle-backwards = Переключить ход назад
# machine draft
set-speed = Задать скорость
# machine draft
toggle-oneway = Переключить односторонний режим
# machine draft
invert = Обратить
