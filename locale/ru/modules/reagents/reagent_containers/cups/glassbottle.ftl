# machine draft
insert-message = Вставить сообщение
# machine draft
toss-message = Бросить сообщение
# machine draft
theres-inside-it-break-it-to-take = внутри находится { $a1 }. Разбейте, чтобы достать, или найдите пляж или океан и бросьте: <b>ПКМ</b>.
# machine draft
you-could-place-a-paper-photo-or = вы могли бы положить в это бумагу, фото или космические деньги...
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-stuck-to-your-hand = прилипло к руке!
# machine draft
tosses-in = { CAPITALIZE(CASE($a1, "nom")) } бросает { CASE($a2, "acc") } в { CASE($a3, "acc") }
# machine draft
you-toss-in = Вы бросаете { CASE($a1, "acc") } в { CASE($a2, "acc") }
# machine draft
you-hear-a-splash = вы слышите всплеск.
# machine draft
has-a-message-already = уже есть сообщение!
# machine draft
message-inserted = сообщение вставлено
# machine draft
smashes = { CAPITALIZE(CASE($a1, "nom")) } разбивает { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
over-head = о свою голову
# machine draft
against-selves = об себя
# machine draft
you-smash = Вы разбиваете { CASE($a1, "acc") } { $a2 }!
# machine draft
over-your-head = над вашей головой
# machine draft
against-yourself = против самих себя
# machine draft
over-s-head = над головой { CASE($a1, "gen") }
# machine draft
against = против { CASE($a1, "gen") }
# machine draft
some-of-s-contents-are-let-loose = Часть содержимого { CASE($a1, "gen") } вырывается наружу!
# machine draft
a-bottle-with-its-neck-smashed-off = Бутылка с отбитым горлышком.
# machine draft
a-carton-with-the-bottom-half-burst = Картонная упаковка с лопнувшей нижней половиной. Можно порезаться бумагой.
# machine draft
such-a-feat-is-beyond-your-skills = Такой подвиг выше ваших телекинетических способностей!
# machine draft
you-fail-your-stunt-and-cut-in = Ваш трюк проваливается, и вы разрезаете { CASE($a1, "acc") } пополам, обливаясь содержимым!
# machine draft
you-elegantly-loosen-the-cork-of-causing = Вы элегантно ослабляете пробку { CASE($a1, "gen") }, и она с силой вылетает из бутылки.
# machine draft
cleanly-slices-off-the-cork-of-causing = { CAPITALIZE(CASE($a1, "nom")) } чисто срезает пробку { CASE($a2, "gen") }, и она с силой вылетает из бутылки.
# machine draft
you-elegantly-slice-the-cork-off-of = Вы элегантно срезаете пробку с { CASE($a1, "gen") }, и она с силой слетает с бутылки.
# machine draft
you-light-on-fire = Вы поджигаете { CASE($a1, "acc") }.
# machine draft
the-flames-spread-too-far-on-it = Пламя слишком сильно разошлось по нему!
# machine draft
you-snuff-out-the-flame-on = Вы гасите пламя на { CASE($a1, "pre") }.
# machine draft
a-pungent-smell-emanates-from-like-fruit = От { CASE($a1, "gen") } исходит резкий запах, будто фрукт выблёвывает свои внутренности.
# machine draft
fumbles-the-sabrage-and-cuts-in-half = { CAPITALIZE(CASE($a1, "nom")) } не справляется с сабражем и разрубает { CASE($a2, "acc") } пополам, обливаясь содержимым!
# machine draft
loosens-the-cork-of-causing-it-to = { CAPITALIZE(CASE($a1, "nom")) } ослабляет пробку { CASE($a2, "gen") }, и та с огромной силой вылетает из бутылки.
# machine draft
broken = { GENDER($a1) ->
        [female] разбитая
        [neuter] разбитое
        [plural] разбитые
       *[male] разбитый
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] разбитой
        [neuter] разбитого
        [plural] разбитых
       *[male] разбитого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] разбитой
        [neuter] разбитому
        [plural] разбитым
       *[male] разбитому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] разбитую
        [neuter] разбитое
        [plural] разбитые
       *[male] разбитый
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] разбитой
        [neuter] разбитым
        [plural] разбитыми
       *[male] разбитым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] разбитой
        [neuter] разбитом
        [plural] разбитых
       *[male] разбитом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
text = { $a2 } «{ $a1 }»
    .gen = { CASE($a2, "gen") } «{ $a1 }»
    .dat = { CASE($a2, "dat") } «{ $a1 }»
    .acc = { CASE($a2, "acc") } «{ $a1 }»
    .ins = { CASE($a2, "ins") } «{ $a1 }»
    .pre = { CASE($a2, "pre") } «{ $a1 }»
    .gender = { GENDER($a2) }
# machine draft
inc = { CAPITALIZE($a1) } { $a2 } Inc.
# machine draft
fluffy-tail-sake = саке «Пушистый хвост»
    .gen = саке «Пушистый хвост»
    .dat = саке «Пушистый хвост»
    .acc = саке «Пушистый хвост»
    .ins = саке «Пушистый хвост»
    .pre = саке «Пушистый хвост»
    .gender = neuter
# machine draft
inubashiris-home-brew = домашнее пойло Инубашири
    .gen = домашнее пойло Инубашири
    .dat = домашнее пойло Инубашири
    .acc = домашнее пойло Инубашири
    .ins = домашнее пойло Инубашири
    .pre = домашнее пойло Инубашири
    .gender = neuter
# machine draft
bag-of-pruno = пакет прюно
    .gen = пакета прюно
    .dat = пакету прюно
    .acc = пакет прюно
    .ins = пакетом прюно
    .pre = пакете прюно
    .gender = male
# machine draft
fermented-prison-wine-made-from-fruit-su = Перебродившее тюремное вино из фруктов, сахара и отчаяния. Лучше не пить его на глазах у службы безопасности.
# machine draft
fiddling-with-cork = возимся с пробкой...
# machine draft
not-strong-enough = не хватает сил!
# machine draft
preparing-to-swing = замахиваемся...
