# machine draft
the-status-display-reads-efficiency-at = Дисплей состояния показывает: КПД <b>{ $a1 }</b>%.
# machine draft
someones-inside = Кто-то внутри { CASE($a1, "gen") }!
# machine draft
you-can-barely-make-out-a-form = Вы едва различаете форму, плавающую в { CASE($a1, "pre") }.
# machine draft
seems-empty = { CAPITALIZE(CASE($a1, "nom")) } кажется пустым.
# machine draft
a-beaker-of-u-capacity-is-located = Внутри находится мензурка ёмкостью { $a1 } ед.
# machine draft
its-missing-a-beaker = Не хватает мензурки.
# machine draft
use-to-the-machine = Используйте { $a1 }, чтобы { $a2 ->
        [Close] закрыть
       *[Open] открыть
    } машину.
# machine draft
alt-click = Альт-клик
# machine draft
use-to-turn-the-machine = Используйте { $a1 }, чтобы { $a2 ->
        [Off] выключить
       *[On] включить
    } машину.
# machine draft
ctrl-click = Ctrl-клик
# machine draft
its-maintenance-panel-can-be-open = Техническую панель можно открыть <b>отвёрткой</b>.
# BandaStation: code/modules/bitrunning/objects/byteforge.dm
screwed = закрыта
# machine draft
can-be-apart = { CAPITALIZE(CASE($a1, "acc")) } можно разобрать <b>ломом</b>.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
pried = ломом
# machine draft
can-be-rotated-with-a = { CAPITALIZE(CASE($a1, "acc")) } можно повернуть, используя { $a2 }.
# machine draft
wrench = гаечный ключ
# machine draft
can-be-open = { CAPITALIZE(CASE($a1, "acc")) } можно открыть <b>ломом</b>.
# machine draft
beaker-present = мензурка на месте!
# BandaStation: code/modules/food_and_drinks/machinery/icecream_vat.dm
beaker-inserted = мензурка вставлена
# machine draft
turn-off = выключи!
# machine draft
occupant-inside = внутри кто-то есть!
# machine draft
as-you-begin-prying-a-gush-of = Когда вы начинаете вскрывать { CASE($a1, "acc") }, вам в лицо бьёт поток воздуха... может, стоит передумать?
# machine draft
close-first = сначала закройте!
# machine draft
you-see-kicking-against-the-glass-of = Вы видите, как { $a1 } колотит в стекло { CASE($a2, "gen") }!
# machine draft
you-struggle-inside-kicking-the-release = Вы возитесь внутри { CASE($a1, "gen") }, нажимая на рычаг ногой... (это займёт около { $a2 }.)
# machine draft
you-hear-a-thump-from = Вы слышите глухой стук из { CASE($a1, "gen") }.
# machine draft
successfully-broke-out-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывается из { CASE($a2, "gen") }!
# machine draft
you-successfully-break-out-of = Вы успешно вырываетесь из { CASE($a1, "gen") }!
# machine draft
turned = { $a1 ->
        [on] включено
       *[off] выключено
    }
# machine draft
door = дверь { $a1 ->
        [opened] открыта
       *[closed] закрыта
    }
# machine draft
starts-shoving-inside = { CAPITALIZE(CASE($a1, "nom")) } начинает заталкивать { CASE($a2, "acc") } внутрь { CASE($a3, "gen") }.
# machine draft
you-start-shoving-inside = Вы начинаете заталкивать { CASE($a1, "acc") } внутрь { CASE($a2, "gen") }.
# machine draft
deconstruct = Разобрать
# machine draft
door-2 = { $a1 ->
    [Close] Закрыть дверь
   *[Open] Открыть дверь
 }
# machine draft
insert-beaker = Вставить мензурку
# machine draft
panel = { $a1 ->
    [Close] Закрыть панель
    [close] Закрыть панель
   *[Open] Открыть панель
 }
# machine draft
pry-open = Вскрыть
# machine draft
rotate = Повернуть
# machine draft
turn = { $a1 ->
    [off] Выключить
   *[on] Включить
 }
