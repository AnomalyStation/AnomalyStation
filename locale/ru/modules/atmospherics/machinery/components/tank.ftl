# machine draft
a-pipe-port-can-be-opened-with = Порт трубы можно открыть с помощью { CASE($a1, "gen") }.
# machine draft
the-pipe-port-can-be-moved-or = Порт трубы можно переместить или закрыть с помощью { CASE($a1, "gen") }.
# machine draft
you-begin-to-repair-the-cracks-in = Вы начинаете заделывать трещины в газовом баллоне...
# machine draft
the-gas-tank-has-been-fully-repaired = Газовый баллон полностью отремонтирован, все трещины заделаны.
# machine draft
you-begin-cutting-open-the-gas-tank = Вы начинаете вскрывать газовый баллон...
# machine draft
the-tank-seems-to-be-pressurized-are = Баллон, кажется, находится под давлением, вы уверены, что это хорошая идея?
# machine draft
you-finish-cutting-open-the-sealed-gas = Вы заканчиваете вскрытие запечатанного газового баллона, обнажая внутренности.
# machine draft
has-not-been-to-the-floor-yet = { CAPITALIZE(CASE($a1, "nom")) } ещё не { $a2 } к полу.
# machine draft
is-to-the-floor = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } к полу.
# machine draft
is-together-and-now-just-needs-some = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } вместе и теперь ему нужно только немного { CASE($a3, "gen") }.
# machine draft
the-plating-has-been-firmly-attached-and = Обшивка прочно закреплена, и для её отсоединения потребуется { $a1 }, но её всё ещё нужно запечатать с помощью { CASE($a2, "gen") }.
# machine draft
you-begin-taking-apart = Вы начинаете разбирать { CASE($a1, "acc") }.
# machine draft
has-been-taken-apart = { CAPITALIZE(CASE($a1, "nom")) } разобран{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
invalid-material = неверный материал!
# machine draft
this-material-doesnt-seem-rigid-enough-t = Этот материал, кажется, недостаточно жёсткий, чтобы сохранять форму бака...
# machine draft
you-begin-adding-to = Вы начинаете добавлять { CASE($a1, "acc") } в { CASE($a2, "acc") }...
# machine draft
you-dont-have-enough-to-add-all = У вас недостаточно { $a1 }, чтобы добавить всю обшивку. Возможно, { $a2 }.
# machine draft
you-finish-attaching-to = Вы заканчиваете прикреплять { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
you-start-prying-off-the-outer-plating = Вы начинаете отдирать внешнюю обшивку...
# machine draft
you-need-to-wrench-to-the-floor = Вам нужно <b>закрепить гаечным ключом</b> { CASE($a1, "acc") } на полу перед завершением.
# machine draft
you-begin-sealing-the-outer-plating-with = Вы начинаете заваривать внешнюю обшивку сварочным аппаратом...
# machine draft
has-been-sealed-and-is-ready-to = { CAPITALIZE(CASE($a1, "nom")) } запечатан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } и готов{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } принимать газы.
# machine draft
a-holographic-sticker-on-it-says-that = Голографическая наклейка на нём гласит, что максимальное безопасное давление: { $a1 }.
