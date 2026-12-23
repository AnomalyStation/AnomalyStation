# BandaStation: code/modules/projectiles/guns/ballistic.dm
switched-to-semi-automatic = режим - полуавтомат
# machine draft
switched-to-round-burst = переключено на очередь из { $a1 } патронов
# machine draft
reaches-out-for-as-it-ejects-from = { CAPITALIZE(CASE($a1, "nom")) } тянется к { CASE($a2, "dat") }, вылетающей из { CASE($a3, "gen") }, и ловит её... но тут же роняет, потому что гильза горячая. Некруто!
# machine draft
you-reach-out-and-catch-as-it = Вы протягиваете руку и ловите { CASE($a1, "acc") }, вылетающую из { CASE($a2, "gen") }... но тут же роняете её, потому что гильза горячая! Ой! Некруто!
# machine draft
you-hear-someone-reaching-for-something = Вы слышите, как кто-то тянется к чему-то, затем шипение от боли и звук чего-то, гремящего.
# machine draft
reaches-out-for-as-it-ejects-from-2 = { CAPITALIZE(CASE($a1, "nom")) } тянется к { CASE($a2, "dat") }, когда оно вылетает из { CASE($a3, "gen") }... но роняет его невероятно нелепым, комичным образом! Некруто!
# machine draft
you-reach-out-and-catch-as-it-2 = Вы протягиваете руку и ловите { CASE($a1, "acc") }, вылетающий из { CASE($a2, "gen") }... но роняете его невероятно нелепым, комичным образом! Некруто!
# machine draft
you-hear-someone-reaching-for-something-2 = Вы слышите, как кто-то тянется к чему-то, а вскоре за этим следует неловко громкий комичный грохот.
# machine draft
reaches-out-for-as-it-ejects-from-3 = { CAPITALIZE(CASE($a1, "nom")) } тянется за { CASE($a2, "ins") }, вылетающ{ GENDER($a2) ->
        [female] ей
        [neuter] им
        [plural] ими
       *[male] им
    } из { CASE($a3, "gen") }, но не может удержать из-за занятых рук. Некруто!
# machine draft
you-try-and-reach-out-for-as = Вы пытаетесь поймать { CASE($a1, "acc") }, вылетающий из { CASE($a2, "gen") }, но роняете его, потому что ваши руки заняты. Некруто!
# machine draft
you-hear-someone-reaching-for-something-3 = Вы слышите, как кто-то тянется за чем-то, а затем раздаётся металлический лязг.
# machine draft
you-reach-out-and-catch-as-it-3 = Вы протягиваете руку и ловите { CASE($a1, "acc") }, когда { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } выбрасывается из { CASE($a2, "gen") }. Круто.
# machine draft
you-reach-out-and-catch-as-it-4 = Вы протягиваете руку и ловите { CASE($a1, "acc") }, вылетающ{ GENDER($a1) ->
        [female] ую
        [neuter] ее
        [plural] ие
       *[male] ий
    } из { CASE($a2, "gen") }. Круто. Правда, { CASE($a3, "nom") } бол{ GENDER($a3) ->
        [plural] ят
       *[other] ит
    }.
# BandaStation: code/modules/projectiles/guns/ballistic.dm
already-cocked = повторный взвод { $a1 } невозможен!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
racked = взвод { $a1 }
# BandaStation: code/modules/projectiles/guns/ballistic.dm
dropped = спуск { $a1 }
# BandaStation: code/modules/projectiles/guns/ballistic.dm
doesnt-fit = { CAPITALIZE($a1) } не вставляется!
# BandaStation: code/modules/projectiles/guns/special/syringe_gun.dm
loaded = вставка { CASE($a1, "gen") }
# machine draft
you-cannot-seem-to-get-out-of = Кажется, вы не можете избавиться от { CASE($a1, "gen") } в ваших руках!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
swapped = извлечение { $a1 }
# BandaStation: code/modules/projectiles/guns/ballistic.dm
you-dropped-the-old-but-the-new = Вы извлекаете магазин, но не можете вставить новый. Как неловко.
# BandaStation: code/modules/projectiles/guns/ballistic.dm
unloaded = { $a1 } извлечён
# BandaStation: code/modules/projectiles/guns/ballistic.dm
already-loaded = оружие уже заряжено!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
not-in-hand = не в руке!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
already-has-a-suppressor = уже имеет глушитель!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
cannot-attach = нельзя прикрепить!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
attached = глушитель прикреплён
# machine draft
loaded-2 = { $a1 } { $a2 } загружен{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# machine draft
misfires = { CAPITALIZE(CASE($a1, "nom")) } даёт осечку!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
removed = снятие { CASE($a1, "gen") }
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-empty = пусто!
# machine draft
unloaded-2 = { $a1 } { $a2 } разряжен{ GENDER($a2) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }
# BandaStation: code/modules/projectiles/guns/ballistic.dm
is-putting-the-barrel-of-in-mouth = { CAPITALIZE(CASE($a1, "nom")) } вставляет ствол { CASE($a2, "gen") } себе в рот. Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
blows-brain-out-with = { CAPITALIZE(CASE($a1, "nom")) } выносит себе мозг с помощью { CASE($a4, "gen") }!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
panics-and-starts-choking-to-death = { CAPITALIZE(CASE($a1, "nom")) } паникует и начинает задыхаться до смерти!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
is-pretending-to-blow-brain-out-with = { CAPITALIZE(CASE($a1, "nom")) } притворяется, что выносит себе мозг с помощью { CASE($a4, "gen") }! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!</b>
# BandaStation: code/modules/projectiles/guns/ballistic.dm
its-already-shortened = уже обрезано!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
begins-to-shorten = { CAPITALIZE(CASE($a1, "nom")) } пытается обрезать { CASE($a2, "acc") }.
# BandaStation: code/modules/projectiles/guns/ballistic.dm
you-begin-to-shorten = Вы пытаетесь обрезать { CASE($a1, "acc") }...
# BandaStation: code/modules/projectiles/guns/ballistic.dm
goes-off = { CAPITALIZE(CASE($a1, "nom")) } выстреливает!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
goes-off-in-your-face = { CAPITALIZE(CASE($a1, "nom")) } выстреливает вам в лицо!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
shortens = { CAPITALIZE(CASE($a1, "nom")) } обрезает { CASE($a2, "acc") }!
# BandaStation: code/modules/projectiles/guns/ballistic.dm
you-shorten = Вы обрезаете { CASE($a1, "acc") }.
# machine draft
hold-to-modify = удерживайте для изменения!
# machine draft
cant-modify-while-loaded = нельзя изменять, пока заряжено!
# machine draft
the-bolt-is-in-the-way = болт мешает!
# machine draft
tinkering = возня...
# machine draft
you-modify-now-it-will-fire-rounds = Вы изменяете { CASE($a1, "acc") }. Теперь за раз будет выпущено выстрелов: { $a2 }.
# machine draft
you-reset-now-it-will-fire-rounds = Вы сбрасываете настройки { CASE($a1, "gen") }. Теперь за раз будет выпущено выстрелов: { $a2 }.
# machine draft
as-if-to-add-insult-to-injury = Словно в довершение всех бед, { CASE($a1, "nom") } падает самым удачным образом... чтобы обжечь вам { CASE($a2, "acc") }.
# machine draft
it-has-round-remaining = Осталось патронов: <b>{ $a1 }</b>.
# machine draft
it-does-not-seem-to-have-a = Похоже, патрона в патроннике нет.
# machine draft
the-is-locked-back-and-needs-to = { CAPITALIZE($a1) } на задержке: перед стрельбой или чисткой нагара нужно снять с задержки.
# machine draft
it-has-a-suppressor = Установлен глушитель, { $a1 }
# machine draft
you-get-the-feeling-this-might-explode = У вас такое чувство, что при выстреле эта штука может взорваться...
# machine draft
given-the-state-of-the-gun-there = Учитывая состояние оружия, вероятность осечки составляет { $a1 }%.
# machine draft
you-get-a-feeling-this-might-explode = У вас такое чувство, что эта штука может взорваться, если стрелять неподходящими боеприпасами...
# machine draft
given-the-state-of-the-gun-there-2 = Учитывая состояние оружия, вероятность осечки составляет { $a1 }.
# machine draft
sawn-off = { GENDER($a1) ->
        [female] обрезанная
        [neuter] обрезанное
        [plural] обрезанные
       *[male] обрезанный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] обрезанной
        [neuter] обрезанного
        [plural] обрезанных
       *[male] обрезанного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] обрезанной
        [neuter] обрезанному
        [plural] обрезанным
       *[male] обрезанному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] обрезанную
        [neuter] обрезанное
        [plural] обрезанные
       *[male] обрезанный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] обрезанной
        [neuter] обрезанным
        [plural] обрезанными
       *[male] обрезанным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] обрезанной
        [neuter] обрезанном
        [plural] обрезанных
       *[male] обрезанном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
attached-that-can-be-removed-with-alt = который можно снять с помощью <b>alt+click</b>.
# machine draft
that-is-integral-or-cant-otherwise-be = который встроен или по иной причине не снимается.
