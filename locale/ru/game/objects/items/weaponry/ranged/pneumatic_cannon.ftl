# machine draft
youll-need-to-get-closer-to-see = Чтобы разглядеть больше, нужно подойти ближе.
# machine draft
it-has-loaded = Заряжено: { $a1 } { $a2 }.
# machine draft
it-has-loaded-2 = Заряжено: { $a1 }.
# machine draft
the-chamber-has-nothing-loaded = В камере ничего нет.
# machine draft
output-level-set-to = уровень выхода установлен: { $a1 }
# machine draft
is-too-small-for = { CAPITALIZE(CASE($a1, "nom")) } слишком мал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } для { CASE($a2, "gen") }.
# machine draft
youre-fairly-certain-that-putting-a-pneu = Вы почти уверены, что если положить пневматическую пушку в другую пневматическую пушку, это вызовет разрыв пространства-времени.
# machine draft
cant-hold-any-more-items = { CAPITALIZE(CASE($a1, "nom")) } не может вместить больше предметов!
# machine draft
wont-fit-into = { CAPITALIZE(CASE($a1, "nom")) } не помещается в { CASE($a2, "acc") }!
# machine draft
wont-fit-into-2 = { CAPITALIZE(CASE($a1, "nom")) } не помещается в { CASE($a2, "acc") }!
# machine draft
is-too-large-to-fit-into = { CAPITALIZE(CASE($a1, "nom")) } слишком велик, чтобы поместиться в { CASE($a2, "acc") }!
# machine draft
you-load-into = Вы загружаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
has-nothing-loaded = В { CASE($a1, "pre") } ничего не заряжено.
# machine draft
cant-fire-without-a-source-of-gas = { CAPITALIZE(CASE($a1, "nom")) } не может стрелять без источника газа.
# machine draft
lets-out-a-weak-hiss-and-doesnt = { CAPITALIZE(CASE($a1, "nom")) } издаёт слабое шипение и не реагирует!
# machine draft
loses-grip-on-causing-it-to-go = { CAPITALIZE(CASE($a1, "nom")) } теряет хватку на { CASE($a3, "pre") }, из-за чего { $a2 } срабатывает!
# machine draft
slips-out-of-your-hands-and-goes = { CAPITALIZE(CASE($a1, "nom")) } выскальзывает из ваших рук и срабатывает!
# machine draft
fires = { CAPITALIZE(CASE($a1, "nom")) } стреляет из { CASE($a2, "gen") }!
# machine draft
you-fire = Вы стреляете из { CASE($a1, "gen") }!
# machine draft
is-thrown-down-by-the-force-of = { CAPITALIZE(CASE($a1, "nom")) } отбрасывает силой пушки!
# machine draft
slams-into-your-shoulder-knocking-you-do = { CAPITALIZE(CASE($a1, "nom")) } врезается в ваше плечо и сбивает вас с ног!
# machine draft
you-detach-from = Вы отсоединяете { CASE($a1, "acc") } от { CASE($a2, "gen") }.
# machine draft
already-has-a-tank = В { CASE($a1, "pre") } уже есть баллон.
# machine draft
you-hook-up-to = Вы подключаете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
it-has-mounted-onto-it-it-could = Сверху закреплён { CASE($a1, "nom") }. Его можно снять <b>отвёрткой</b>.
# machine draft
use-a-wrench-to-change-the-pressure = Используйте <b>гаечный ключ</b>, чтобы изменить уровень давления. Текущий уровень: <b>{ $a1 ->
        [low] низкий
        [medium] средний
        [high] высокий
       *[other] { $a1 }
    }</b>.
# machine draft
you-cant-bring-yourself-to-fire-you = Вы не можете заставить себя выстрелить из { CASE($a1, "gen") }! Вы не хотите никому навредить...
