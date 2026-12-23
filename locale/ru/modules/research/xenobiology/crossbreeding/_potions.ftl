# machine draft
is-too-complex-for-the-potion-to = { CAPITALIZE(CASE($a1, "nom")) } слишком сложн{ GENDER($a1) ->
       *[male] ый
        [female] ая
        [neuter] ое
        [plural] ые
    } для клонирования зельем!
# machine draft
only-works-on-the-living = { CAPITALIZE(CASE($a1, "nom")) } работает только на живых.
# machine draft
does-not-work-on-beings-of-pure = { CAPITALIZE(CASE($a1, "nom")) } не действует на существ чистого зла!
# machine draft
starts-to-feed = { CAPITALIZE(CASE($a1, "nom")) } начинает кормить { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
starts-to-feed-you = { CAPITALIZE(CASE($a1, "nom")) } начинает кормить вас { CASE($a2, "ins") }!
# machine draft
starts-to-drink = { CAPITALIZE(CASE($a1, "nom")) } начинает пить { CASE($a2, "acc") }!
# machine draft
you-start-to-drink = Вы начинаете пить { CASE($a1, "acc") }!
# machine draft
you-feed = Вы кормите { CASE($a1, "acc") } { CASE($a2, "ins") }!
# machine draft
you-drink = Вы пьёте { CASE($a1, "acc") }!
# machine draft
the-love-potion-only-works-on-living = Любовное зелье действует только на живых существ, извращенец!
# machine draft
the-love-potion-does-not-work-on = Любовное зелье не действует на существ чистого зла!
# machine draft
you-cant-drink-the-love-potion-what = Вы не можете выпить любовное зелье. Что вы, нарцисс?
# machine draft
is-already-lovestruck = { CAPITALIZE(CASE($a1, "nom")) } уже влюблён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
starts-to-feed-a-love-potion = { CAPITALIZE(CASE($a1, "nom")) } начинает поить { CASE($a2, "acc") } любовным зельем!
# machine draft
starts-to-feed-you-a-love-potion = { CAPITALIZE(CASE($a1, "nom")) } начинает поить вас любовным зельем!
# machine draft
you-feed-the-love-potion = Вы даёте { CASE($a1, "dat") } любовное зелье!
# machine draft
you-develop-feelings-for-and-anyone-like = У вас появляются чувства к { CASE($a1, "dat") } и ко всем, кто { GENDER($a2) ->
       *[male] ему
        [female] ей
        [neuter] ему
        [plural] им
    } нравится.
# machine draft
the-potion-can-only-be-used-on = Зелье можно использовать только на одежде!
# machine draft
the-is-already-pressure-resistant = { CAPITALIZE(CASE($a1, "nom")) } уже устойчив{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к давлению!
# machine draft
you-slather-the-blue-gunk-over-the = Вы намазываете синюю массу на { CASE($a1, "acc") }, делая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } герметичным.
# machine draft
you-cant-coat-this-with-lavaproofing-flu = Вы не можете покрыть это жидкостью от лавы!
# machine draft
you-slather-the-red-gunk-over-the = Вы намазываете красную массу на { CASE($a1, "acc") }, делая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } лавоупорным.
# machine draft
the-potion-only-works-on-slimes = Зелье действует только на слаймов!
# machine draft
the-slime-is-still-alive = Слайм ещё жив!
# machine draft
the-slime-is-too-unstable-to-return = Слайм слишком нестабилен, чтобы его возвращать!
# machine draft
is-filled-with-renewed-vigor-and-blinks = { CAPITALIZE(CASE($a1, "nom")) } наполняется новыми силами и просыпается!
# machine draft
the-slime-is-dead = Слизень мёртв!
# machine draft
the-slime-already-has-no-chance-of = У слайма уже нет шансов мутировать!
# machine draft
you-feed-the-slime-the-omnistabilizer-it = Вы скармливаете слайму омностабилизатор. В этом цикле он не будет мутировать!
# machine draft
you-pour-the-potion-onto-and-the = Вы выливаете зелье на { CASE($a1, "acc") }, и жидкость застывает в его копию!
# machine draft
pressure-resistant = { GENDER($a1) ->
        [female] герметичная
        [neuter] герметичное
        [plural] герметичные
       *[male] герметичный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] герметичной
        [neuter] герметичного
        [plural] герметичных
       *[male] герметичного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] герметичной
        [neuter] герметичному
        [plural] герметичным
       *[male] герметичному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] герметичную
        [neuter] герметичное
        [plural] герметичные
       *[male] герметичный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] герметичной
        [neuter] герметичным
        [plural] герметичными
       *[male] герметичным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] герметичной
        [neuter] герметичном
        [plural] герметичных
       *[male] герметичном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
lavaproof = { GENDER($a1) ->
        [female] лавостойкая
        [neuter] лавостойкое
        [plural] лавостойкие
       *[male] лавостойкий
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] лавостойкой
        [neuter] лавостойкого
        [plural] лавостойких
       *[male] лавостойкого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] лавостойкой
        [neuter] лавостойкому
        [plural] лавостойким
       *[male] лавостойкому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] лавостойкую
        [neuter] лавостойкое
        [plural] лавостойкие
       *[male] лавостойкий
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] лавостойкой
        [neuter] лавостойким
        [plural] лавостойкими
       *[male] лавостойким
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] лавостойкой
        [neuter] лавостойком
        [plural] лавостойких
       *[male] лавостойком
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
