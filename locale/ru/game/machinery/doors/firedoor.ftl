# machine draft
it-is-open-but-could-be-pried = Он открыт, но его можно <b>закрыть</b> ломом.
# machine draft
it-is-closed-but-could-be-pried = Он закрыт, но его можно <b>вскрыть</b> ломом.
# machine draft
hold-the-firelock-temporarily-open-by-pr = Удерживайте пожарный шлюз временно открытым, вскрыв его <i>левым кликом</i> и оставаясь рядом.
# machine draft
prying-by-right-clicking-the-firelock-wi = Вскрытие <i>правым кликом</i> по пожарному шлюзу откроет его навсегда.
# machine draft
deconstruction-would-require-it-to-be-we = Для разборки его нужно <b>заварить</b>.
# machine draft
the-bolt-locks-have-been-unscrewed-but = Замки болтов <i>откручены</i>, но сами болты всё ещё <b>затянуты</b> ключом в полу.
# machine draft
there-are-screws-locking-the-bolts-in = Болты удерживаются на месте винтами!
# machine draft
starts-undoing-s-bolts = { CAPITALIZE(CASE($a1, "nom")) } начинает откручивать болты { CASE($a2, "gen") }...
# machine draft
you-start-unfastening-s-floor-bolts = Вы начинаете откручивать болты крепления { CASE($a1, "gen") } к полу...
# machine draft
unfastens-s-bolts = { CAPITALIZE(CASE($a1, "nom")) } откручивает болты { CASE($a2, "gen") }.
# machine draft
you-undo-s-floor-bolts = Вы отпускаете болты пола { CASE($a1, "gen") }.
# machine draft
s-bolts = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [unlocks] отпирает
       *[locks] запирает
    } болты { CASE($a3, "gen") }.
# machine draft
you-s-floor-bolts = Вы { $a1 ->
        [unlock] отпираете
       *[lock] запираете
    } болты пола { CASE($a2, "gen") }.
# machine draft
it-is-unbolted-from-the-floor-the = Он <i>отвинчен</i> от пола. Плату можно вынуть <b>ломом</b>.
# machine draft
it-could-be-reinforced-with-plasteel = Его можно усилить пласталью.
# machine draft
there-are-no-firelock-electronics-in-the = В раме нет <i>электроники пожарного шлюза</i>. Раму можно <b>разварить</b> на части .
# machine draft
can-not-be-reinforced = { CAPITALIZE(CASE($a1, "nom")) } нельзя укрепить.
# machine draft
is-already-reinforced = { CAPITALIZE(CASE($a1, "nom")) } уже укреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-need-more-plasteel-to-reinforce = Вам нужно больше пластали, чтобы укрепить { CASE($a1, "acc") }.
# machine draft
begins-reinforcing = { CAPITALIZE(CASE($a1, "nom")) } начинает укреплять { CASE($a2, "acc") }...
# machine draft
you-begin-reinforcing = Вы начинаете укреплять { CASE($a1, "acc") }...
# machine draft
reinforces = { CAPITALIZE(CASE($a1, "nom")) } укрепляет { CASE($a2, "acc") }.
# machine draft
you-reinforce = Вы укрепляете { CASE($a1, "acc") }.
# machine draft
starts-adding-to = { CAPITALIZE(CASE($a1, "nom")) } начинает добавлять { CASE($a2, "acc") } в { CASE($a3, "acc") }...
# machine draft
you-begin-adding-a-circuit-board-to = Вы начинаете добавлять плату в { CASE($a1, "acc") }...
# machine draft
adds-a-circuit-to = { CAPITALIZE(CASE($a1, "nom")) } добавляет схему в { CASE($a2, "acc") }.
# machine draft
you-insert-and-secure = Вы вставляете и закрепляете { CASE($a1, "acc") }.
# BandaStation: code/modules/power/apc/apc_tool_act.dm
fabricates-a-circuit-and-places-it-into = { CAPITALIZE($a1) } создаёт плату и помещает в { CASE($a2, "acc") }.
# machine draft
you-adapt-a-firelock-circuit-and-slot = Вы подгоняете схему пожарного шлюза и вставляете её в сборку.
# machine draft
begins-removing-the-circuit-board-from = { CAPITALIZE(CASE($a1, "nom")) } начинает вынимать печатную плату из { CASE($a2, "gen") }...
# machine draft
you-begin-prying-out-the-circuit-board = Вы начинаете выковыривать плату из { CASE($a1, "gen") }...
# machine draft
removes-s-circuit-board = { CAPITALIZE(CASE($a1, "nom")) } извлекает плату из { CASE($a2, "gen") }.
# machine draft
you-remove-the-circuit-board-from = Вы вынимаете плату из { CASE($a1, "gen") }.
# machine draft
theres-already-a-firelock-there = Там уже есть противопожарный шлюз.
# machine draft
starts-bolting-down = { CAPITALIZE(CASE($a1, "nom")) } начинает привинчивать { CASE($a2, "acc") }...
# machine draft
you-begin-bolting = Вы начинаете закреплять болтами { CASE($a1, "acc") }...
# machine draft
finishes-the-firelock = { CAPITALIZE(CASE($a1, "nom")) } заканчивает сборку пожарного шлюза.
# machine draft
you-finish-the-firelock = Вы заканчиваете сборку пожарного шлюза.
# machine draft
begins-cutting-apart-s-frame = { CAPITALIZE(CASE($a1, "nom")) } начинает разрезать каркас { CASE($a2, "gen") }...
# machine draft
you-begin-slicing-apart = Вы начинаете разрезать { CASE($a1, "acc") }...
# machine draft
cuts-apart = { CAPITALIZE(CASE($a1, "nom")) } разрезает { CASE($a2, "acc") } на части!
# machine draft
you-cut-into-metal = Вы вырезаете { CASE($a1, "acc") } из металла.
# machine draft
circuit-installed = схема установлена
# machine draft
refuses-to-budge = отказывается поддаваться!
# machine draft
it-is-welded-shut-the-floor-bolts = Дверь <i>заварена</i>. Напольные болты зафиксированы <b>винтами</b>.
# machine draft
this-one-looks-a-bit-sus = { CAPITALIZE($a1) } Выглядит как-то подозрительно...
# machine draft
text = { CASE($a2, "nom") } { $a3 } ({ $a1 })
    .gen = { CASE($a2, "gen") } { $a3 } ({ $a1 })
    .dat = { CASE($a2, "dat") } { $a3 } ({ $a1 })
    .acc = { CASE($a2, "acc") } { $a3 } ({ $a1 })
    .ins = { CASE($a2, "ins") } { $a3 } ({ $a1 })
    .pre = { CASE($a2, "pre") } { $a3 } ({ $a1 })
    .gender = { GENDER($a2) }
# machine draft
holding-firelock-open = удерживает пожарный шлюз открытым
# machine draft
released-firelock = отпускает пожарный шлюз
# machine draft
close = Закрыть
# machine draft
knock = Постучать
# machine draft
open = Открыть
# machine draft
unweld-shut = Разварить
# machine draft
weld-shut = Заварить
# machine draft
bash = Ударить
# machine draft
hold-open = Придержать открытой
# machine draft
open-permanently = Открыть насовсем
# machine draft
unfasten-bolts = Открутить болты
# machine draft
unlock-bolts = Разблокировать болты
# machine draft
knocks-on = { CAPITALIZE(CASE($a1, "nom")) } стучит в { CASE($a2, "acc") }.
# machine draft
you-knock-on = Вы стучите в { CASE($a1, "acc") }.
# machine draft
bashes = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") }!
# machine draft
you-bash = Вы бьёте { CASE($a1, "acc") }!
# machine draft
starts = { CAPITALIZE(CASE($a1, "nom")) } начинает { $a2 ->
        [welding] заваривать
       *[unwelding] разваривать
    } { CASE($a3, "acc") }.
# machine draft
you-start-welding = Вы начинаете сваривать { CASE($a1, "acc") }.
# machine draft
you = Вы { $a1 ->
        [weld] завариваете
       *[unweld] развариваете
    } { CASE($a2, "acc") }.
# machine draft
text-2 = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [welds] заваривает
       *[unwelds] разваривает
    } { CASE($a3, "acc") }.
