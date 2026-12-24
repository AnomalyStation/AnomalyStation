# machine draft
is-jamming-up-nose-and-into-brain = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } в { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } нос и в { GENDER($a4) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } мозг! Похоже, { GENDER($a5) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a5) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
empty = пусто!
# machine draft
not-enough-left = осталось слишком мало!
# machine draft
choose-what-to-write = Выберите, что написать
# machine draft
scribbles = Каракули
# machine draft
cant-use-there = там не использовать!
# machine draft
you-start-drawing-a-on = Вы начинаете рисовать { $a1 ->
        [rune] руну
        [letter] букву
        [number] цифру
        [symbol] символ
        [drawing] рисунок
        [graffiti] граффити
       *[other] знак препинания
    } на { CASE($a2, "pre") }...
# machine draft
you-hear-spraying = Вы слышите распыление.
# BandaStation: code/datums/storage/storage.dm
no-room = нет места!
# machine draft
you-finish-drawing = Вы заканчиваете рисовать { $a1 ->
        [rune] руну
        [letter] букву
        [number] цифру
        [symbol] символ
        [drawing] рисунок
        [graffiti] граффити
       *[other] знак препинания
    }.
# machine draft
you-spray-a-on = Вы распыляете { $a1 ->
        [rune] руну
        [letter] букву
        [number] цифру
        [symbol] символ
        [drawing] рисунок
        [graffiti] граффити
       *[other] знак препинания
    } на { CASE($a2, "acc") }
# machine draft
moved-too-far-away = вы отошли слишком далеко!
# machine draft
drawing-outline = рисование контура...
# machine draft
you-draw-a-chalk-outline-around = Вы рисуете меловой контур вокруг { CASE($a1, "gen") }.
# machine draft
a-vaguely-shaped-body-outline = Смутный контур тела в форме { CASE($a1, "gen") }.
# machine draft
too-full-to-fold = слишком полно, чтобы сложить!
# machine draft
you-fold-the-into-cardboard = Вы складываете { CASE($a1, "acc") } в картон.
# machine draft
toggle-cap = Переключить крышку
# machine draft
paint = Покраска
# machine draft
coat-with-paint = Покрыть краской
# machine draft
restyle-robotic-limb = Изменить стиль роботизированной конечности
# machine draft
shakes-up-with-a-rattle-and-lifts-2 = { CAPITALIZE(CASE($a1, "nom")) } встряхивает { CASE($a2, "acc") }, гремя шариком, и подносит к { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } рту, распыляя краску на { GENDER($a4) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } зубы!
# machine draft
its-roughly-full = Заполнено примерно на { $a1 }%.
# machine draft
it-is-empty = Пусто.
# machine draft
alt-click-to = Alt+клик по { CASE($a1, "dat") }, чтобы { $a2 }.
# machine draft
take-the-cap-off = снимите колпачок
# machine draft
put-the-cap-on = колпачок надет
# BandaStation: code/game/objects/items/cards_ids.dm
take-the-cap-off-first = сначала снимите колпачок!
# machine draft
sprays-into-the-face-of = { CAPITALIZE(CASE($a1, "nom")) } брызгает { CASE($a2, "ins") } в лицо { CASE($a3, "dat") }!
# machine draft
sprays-into-your-face = { CAPITALIZE(CASE($a1, "nom")) } распыляет { CASE($a2, "acc") } вам в лицо!
# machine draft
already-that-color = { CAPITALIZE(CASE($a1, "nom")) } уже этого цвета!
# machine draft
coats-with-spray-paint = { CAPITALIZE(CASE($a1, "nom")) } покрывает { CASE($a2, "acc") } краской из баллончика!
# machine draft
you-coat-with-spray-paint = Вы покрываете { CASE($a1, "acc") } краской из баллончика.
# machine draft
a-color-that-dark-on-an-object = Такой тёмный цвет на таком предмете? Вряд ли...
# machine draft
invalid-pipe-color = неверный цвет трубы!
# machine draft
painted-in-color = покрашено в { WORD($a1) } цвет
# machine draft
capped = с колпачком
# machine draft
cap-removed = колпачок снят
# machine draft
how-did-you-get-this = Как это к вам попало?
# machine draft
shakes-up-with-a-rattle-and-lifts = { CAPITALIZE(CASE($a1, "nom")) } с дребезгом встряхивает { CASE($a2, "acc") } и подносит ко рту, но ничего не происходит!
# machine draft
mediocre = БЕЗДАРНОСТЬ!!!
# machine draft
witness-me = ОСВИДЕТЕЛЬСТВУЙТЕ МЕНЯ!!!
