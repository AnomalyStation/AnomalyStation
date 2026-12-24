# machine draft
is-so-happy-could-rip-a-seam = {"\u000A"}{ CAPITALIZE(CASE($a1, "nom")) } так счастлив{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, что { GENDER($a1) ->
       *[male] мог бы
        [female] могла бы
        [neuter] могло бы
        [plural] могли бы
    } порвать шов!
# machine draft
has-a-ring-on-finger-it-says = {"\u000A"}{ CAPITALIZE(CASE($a1, "nom")) } носит кольцо на пальце! На нём написано: связан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с моей дорогой { CASE($a2, "ins") }.
# machine draft
looks-so-sad = {"\u000A"}{ CAPITALIZE(CASE($a1, "nom")) } выглядит таким грустным.
# machine draft
lost-ring = {"\u000A"}{ CAPITALIZE(CASE($a1, "nom")) } потерял{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } своё кольцо...
# machine draft
cant-remember-what-sleep-is = {"\u000A"}{ CAPITALIZE(CASE($a1, "nom")) } не помнит, что такое сон.
# machine draft
you-pet-dawww = Вы гладите { CASE($a1, "acc") }. Ути-пути.
# machine draft
you-try-to-pet-but-it-has = Вы пытаетесь погладить { CASE($a1, "acc") }, но внутри нет набивки. Ах...
# machine draft
you-remove-the-grenade-from = Вы достаёте гранату из { CASE($a1, "gen") }.
# machine draft
you-already-murdered-it = Вы уже убили это!
# machine draft
tears-out-the-stuffing-from = { CAPITALIZE(CASE($a1, "nom")) } вырывает набивку из { CASE($a2, "gen") }!
# machine draft
you-rip-a-bunch-of-the-stuffing = Вы вырываете кучу набивки из { CASE($a1, "gen") }. Убийца.
# machine draft
what-a-fool-you-are-is-a = Какой же вы глупец. { CAPITALIZE(CASE($a1, "nom")) } - бог, как можно убить бога? Какая величественная и пьянящая невинность.
# machine draft
there-is-no-escape-no-recall-or = Нет спасения. Здесь не работают ни отзыв, ни вмешательство.
# machine draft
there-is-no-escape-although-recall-or = Спасения нет. Хотя отзыв или вмешательство здесь могут сработать, попытка бежать от огромной силы { CASE($a1, "gen") } будет тщетной.
# machine draft
lays-down-their-weapons-and-begs-for = { CAPITALIZE(CASE($a1, "nom")) } складывает оружие и молит { CASE($a2, "acc") } о пощаде!
# machine draft
you-lay-down-your-weapons-and-beg = Вы складываете оружие и молите { CASE($a1, "acc") } о пощаде.
# machine draft
you-need-to-remove-some-stuffing-first = Сначала нужно убрать часть набивки!
# machine draft
already-has-a-grenade = В { CASE($a1, "pre") } уже есть граната!
# machine draft
slides-into = { CAPITALIZE(CASE($a1, "nom")) } вдвигает { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
you-slide-into = Вы вдвигаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
plays-tag-with = { CAPITALIZE(CASE($a1, "nom")) } играет в салки с { CASE($a2, "ins") }.
# machine draft
theyre-happy = Они счастливы.
# machine draft
rejects-the-advances-of = { CAPITALIZE(CASE($a1, "nom")) } отвергает ухаживания { CASE($a2, "gen") }!
# machine draft
that-didnt-feel-like-it-worked = Не похоже, что это сработало.
# machine draft
realises-who-is-and-turns-away = { CAPITALIZE(CASE($a1, "nom")) } понимает, кто такой { $a2 }, и отворачивается.
# machine draft
makes-kiss = { CAPITALIZE(CASE($a1, "nom")) } заставляет { CASE($a2, "acc") } поцеловать { CASE($a3, "acc") }!
# machine draft
you-make-kiss = Вы заставляете { CASE($a1, "acc") } поцеловать { CASE($a2, "acc") }!
# machine draft
rejects-the-advances-of-maybe-next-time = { CAPITALIZE(CASE($a1, "nom")) } отвергает ухаживания { CASE($a2, "gen") }, может, в другой раз?
# machine draft
that-didnt-feel-like-it-worked-this = В этот раз, кажется, не сработало.
# machine draft
pronounces-and-married-daw = { CAPITALIZE(CASE($a1, "nom")) } объявляет { CASE($a2, "acc") } и { CASE($a3, "acc") } мужем и женой! Ах.
# machine draft
you-pronounce-and-married = Вы объявляете { CASE($a1, "acc") } и { CASE($a2, "acc") } мужем и женой!
# machine draft
is-going-to-break-and-by-bashing = { CAPITALIZE(CASE($a1, "nom")) } сломает { CASE($a2, "acc") } и { CASE($a3, "acc") }, если будет так по ним колотить.
# machine draft
passionately-embraces-in-your-hands-look = { CAPITALIZE(CASE($a1, "nom")) } страстно обнимает { CASE($a2, "acc") } в ваших руках. Отвернитесь, извращенец!
# machine draft
something-drops-at-the-feet-of = Что-то падает к ногам { CASE($a1, "gen") }.
# machine draft
the-miracle-of-oh-god-did-that = Чудо, о боже, неужели это только что вышло из { CASE($a1, "gen") }?!
# machine draft
makes-nuzzle = { CAPITALIZE(CASE($a1, "nom")) } заставляет { CASE($a2, "acc") } потереться о { CASE($a3, "acc") }!
# machine draft
you-make-nuzzle = Вы заставляете { CASE($a1, "acc") } потереться о { CASE($a2, "acc") }!
# machine draft
and-dont-know-what-to-do-with = { CAPITALIZE(CASE($a1, "nom")) } и { CAPITALIZE(CASE($a2, "nom")) } не знают, что делать друг с другом.
# machine draft
is-a-little-baby-of-and = { CAPITALIZE(CASE($a1, "nom")) } - малыш от { CASE($a2, "gen") } и { CASE($a3, "gen") }!
# machine draft
the-two-plushies-angrily-flail-at-each = Две плюшевые игрушки злобно машут друг на друга, но сдаются.
# machine draft
stares-deeply-into-the-eyes-of-and = { CAPITALIZE(CASE($a1, "nom")) } пристально смотрит в глаза { CASE($a2, "gen") }, и оно начинает поглощать { CASE($a3, "acc") }!  Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# machine draft
a-plushie-depicting-an-unsettling-mothpe = Плюшевая игрушка, изображающая тревожного мотылюда. После убийства { $a1 } { $a1 ->
        [one] человека
       *[few] человек
        [many] человек
    } она уже не выглядит такой обнимательной...
# machine draft
person = человек
# machine draft
people = люди
# machine draft
a-plushie-depicting-a-creepy-mothperson = Плюшевая игрушка, изображающая жутковатого мотылюда. Он убил { $a1 } { $a1 ->
        [one] человека
       *[few] человека
        [many] человек
    }! Не думаю, что я хочу его обнимать!
# machine draft
you-hand-over-the-to-and-watch = Вы отдаёте { CASE($a1, "acc") } { CASE($a2, "dat") } и смотрите, как { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } ест...
# machine draft
you = ТЫ.
# machine draft
ratvar = Ратвар?!
# machine draft
die = УМРИ.
# machine draft
rot = ГНИЙ.
# machine draft
nooooo = Неееееет...
# machine draft
not-die-to-y = Не умру. От т-
# machine draft
die-ratv = Умри. Ратв-
# machine draft
sas-tyen-re = Сас тьен ре-
# machine draft
no-i-will-not-be-banished-again = НЕТ! Меня не изгонят снова...
# machine draft
ha = Ха.
# machine draft
rasha-fonn-dest = Ра'ша фонн дест.
# machine draft
you-fool-to-come-here = Глупец. Явился сюда.
# machine draft
jr = { CASE($a1, "nom") } мл.
    .gen = { CASE($a1, "gen") } мл.
    .dat = { CASE($a1, "dat") } мл.
    .acc = { CASE($a1, "acc") } мл.
    .ins = { CASE($a1, "ins") } мл.
    .pre = { CASE($a1, "pre") } мл.
    .gender = { GENDER($a1) }
