# machine draft
removed-diode = диод извлечён
# machine draft
removed-crystal-lens = кристаллическая линза снята
# machine draft
already-has-a-diode = уже есть диод!
# machine draft
you-try-to-jam-in-place-but = Вы пытаетесь вклинить { CASE($a1, "acc") } на место, но { CAPITALIZE(CASE($a2, "nom")) } мешает!
# machine draft
installed = установлено: { $a1 }
# machine draft
already-has-a-lens = уже есть линза!
# machine draft
you-try-to-jam-in-front-of = Вы пытаетесь вклинить { CASE($a1, "acc") } перед диодом, но он плохо подходит!
# machine draft
you-press-on-too-hard-and-are = Вы слишком сильно давите на { CASE($a1, "acc") } и телепортируетесь прочь!
# machine draft
you-press-on-too-hard-and-is = Вы слишком сильно давите на { CASE($a1, "acc") }, и { CAPITALIZE(CASE($a2, "nom")) } телепортируется прочь!
# machine draft
you-install-a-in-it-can-now = Вы устанавливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }. Теперь им можно светить сквозь препятствия ценой вдвое большего расхода энергии.
# machine draft
the-diode-is-missing = Диод отсутствует.
# machine draft
it-is-currently-recharging-to-full-and = {" "}сейчас оно заряжается до полного, и
# machine draft
there-is-a-fit-neatly-before-the = Перед фокусирующей линзой аккуратно вставлен <b>{ $a1 }</b>. Его можно <i>извлечь</i> с помощью <i>кусачек</i>.
# machine draft
you-could-examine-it-more-thoroughly = <i>Вы могли бы осмотреть это внимательнее...</i>
# machine draft
is-fit-neatly-into-the-casing = <i>{ CAPITALIZE(CASE($a1, "nom")) } аккуратно вставлен в корпус.</i>
# machine draft
is-secured-in-place-with-a-little = <i>{ CAPITALIZE(CASE($a1, "nom")) } закреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на месте, между ним и фокусирующей линзой остаётся небольшой зазор.</i>
# machine draft
s-size-is-much-smaller-compared-to = <i>Размер { CASE($a1, "gen") } намного меньше, чем у лазеров прошлого поколения, и широкий зазор между ним и фокусирующей линзой, вероятно, вместит <b>какой-нибудь кристалл</b>.</i>
# machine draft
you-point-at-but-nothing-happens = Вы направляете { CASE($a1, "acc") } на { CASE($a2, "acc") }, но ничего не происходит!
# BandaStation: code/game/turfs/closed/walls.dm
you-dont-have-the-dexterity-to-do = У вас недостаточно ловкости для этого!
# machine draft
your-fingers-cant-press-the-button = Ваши пальцы не могут нажать кнопку!
# machine draft
is-too-far-away = { CAPITALIZE(CASE($a1, "nom")) } слишком далеко!
# machine draft
you-cant-point-with-through-walls = Вы не можете указывать { CASE($a1, "ins") } сквозь стены!
# machine draft
you-cant-quite-make-out-your-target = Вы не можете как следует разглядеть цель и не можете посветить на неё.
# machine draft
you-point-at-but-its-still-charging = Вы наводите { CASE($a1, "acc") } на { CASE($a2, "acc") }, но он всё ещё заряжается.
# machine draft
you-point-at-but-appear-to-be = Вы наводите { CASE($a1, "acc") } на { CASE($a2, "acc") }, но, похоже, { WORD($a3) } мертв{ GENDER($a3) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    }!
# machine draft
you-blind-by-shining-in-eyes = Вы ослепляете { CASE($a1, "acc") }, светя { CASE($a2, "ins") } в { WORD($a3) } глаза.
# machine draft
you-fail-to-blind-by-shining-at = Вам не удаётся ослепить { CASE($a1, "acc") }, светя { CASE($a2, "ins") } в { WORD($a3) } глаза!
# machine draft
you-point-at-but-appear-to-be-2 = Вы направляете { CASE($a1, "acc") } на { CASE($a2, "acc") }, но, похоже, { WORD($a3) } не работа{ GENDER($a3) ->
        [plural] ют
       *[other] ет
    }.
# machine draft
your-sensors-were-overloaded-by-a-laser = Ваши датчики перегружены лазером!
# machine draft
you-overload-by-shining-at-sensors = Вы перегружаете { CASE($a1, "acc") }, светя { CASE($a2, "ins") } на { WORD($a3) } датчики.
# machine draft
you-fail-to-overload-by-shining-at = Вам не удаётся перегрузить { CASE($a1, "acc") }, посветив { CASE($a2, "ins") } на { WORD($a3) } датчики!
# machine draft
you-point-at-but-it-seems-to = Вы направляете { CASE($a1, "acc") } на { CASE($a2, "acc") }, но { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } отключ{ GENDER($a1) ->
       *[male] ён
        [female] ена
        [neuter] ено
        [plural] ены
    }.
# machine draft
you-hit-the-lens-of-with-temporarily = Вы бьёте по линзе { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }, временно отключая камеру!
# machine draft
you-miss-the-lens-of-with = Вы промахиваетесь по линзе { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }!
# machine draft
makes-a-grab-for-the-light = { CAPITALIZE(CASE($a1, "nom")) } тянется к свету!
# machine draft
light = СВЕТ!
# machine draft
looks-briefly-distracted-by-the-light = { CAPITALIZE(CASE($a1, "nom")) } на миг отвлекается на свет.
# machine draft
youre-briefly-tempted-by-the-shiny-light = Яркий свет ненадолго соблазняет вас...
# machine draft
stares-at-the-light = { CAPITALIZE(CASE($a1, "nom")) } смотрит на свет.
# machine draft
you-stare-at-the-light = Вы смотрите на свет...
# machine draft
you-point-at = Вы направляете { CASE($a1, "acc") } на { CASE($a2, "acc") }.
# machine draft
s-battery-is-overused-it-needs-time = Батарея { CASE($a1, "gen") } перегружена, ей нужно время на перезарядку!
# machine draft
you-jam-in-too-hard-and-break = Вы вставляете { CASE($a1, "acc") } слишком сильно и ломаете { CASE($a2, "acc") } внутри, отчего вас телепортирует прочь!
# machine draft
you-jam-in-too-hard-and-break-2 = Вы вставляете { CASE($a1, "acc") } слишком сильно и ломаете { CASE($a2, "acc") } внутри, телепортируя { CASE($a3, "acc") } прочь!
# machine draft
a-class-laser-diode-is-installed-it = Установлен лазерный диод класса <b>{ $a1 }</b>. Он <i>привинчен</i>.
# machine draft
a-small-display-reads-out-that-there = Маленький дисплей сообщает, что{ $a1 } осталось <b>{ $a2 }%</b> общего заряда.
