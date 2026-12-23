# BandaStation: code/datums/components/food/edible.dm
it-is = Состав пищи: { $a1 }.
# BandaStation: code/datums/components/food/edible.dm
you-find-this-meal = Это выглядит, как { $a1 } пища.
# BandaStation: code/datums/components/food/edible.dm
you-find-this-meal-edible = Это пища выглядит съедобно.
# BandaStation: code/datums/components/food/edible.dm
you-may-die-from-eating-this-meal = Вы можете умереть, употребив эту пищу.
# BandaStation: code/datums/components/food/edible.dm
you-find-this-meal-disgusting = Эта пища выглядит отвратительно!
# BandaStation: code/datums/components/food/edible.dm
you-find-this-meal-inedible = Эта пища выглядит несъедобной.
# BandaStation: code/datums/components/food/edible.dm
it-is-made-of-terrible-ingredients-short = Пища приготовлена из ужасных ингредиентов, что сокращает эффект...
# BandaStation: code/datums/components/food/edible.dm
it-is-made-of-synthetic-ingredients-shor = Пища приготовлена из синтетических ингредиентов, что сокращает эффект.
# BandaStation: code/datums/components/food/edible.dm
it-is-made-of-average-quality-ingredient = Пища приготовлена из ингредиентов обычного качества.
# BandaStation: code/datums/components/food/edible.dm
it-is-made-of-organic-ingredients-prolon = Пища приготовлена из огранических ингредиентов, что продлевает эффект.
# BandaStation: code/datums/components/food/edible.dm
it-is-made-of-finest-ingredients-prolong = Пища приготовлена из лучших ингредиентов, что продлевает эффект!
# BandaStation: code/datums/components/food/edible.dm
was-made-by-you = Эта пища была изготовлена вами!
# BandaStation: code/datums/components/food/edible.dm
was-bitten-by-someone = Кто-то уже укусил { CASE($a1, "acc") }!
# machine draft
was-bitten-times = { CAPITALIZE(CASE($a1, "nom")) } укушен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } раз: { $a2 }!
# BandaStation: code/datums/components/food/edible.dm
was-bitten-multiple-times = Кто-то уже укусил { CASE($a1, "acc") } множество раз!
# machine draft
reagent-purities = Чистота реагентов:
# machine draft
u-pure = - { $a1 } { $a2 }u: { $a3 }% чистоты
# BandaStation: code/datums/components/food/edible.dm
it-could-use-a-little-more-sodium = Не помешало бы добавить немного хлорида натрия...
# BandaStation: code/datums/components/food/edible.dm
you-dont-feel-like-eating-any-more = Вам сейчас не хочется есть фастфуд!
# BandaStation: code/datums/components/food/edible.dm
voraciously-forces-down-throat = { CAPITALIZE(CASE($a1, "nom")) } прожорливо проталкивает { CASE($a2, "acc") } себе в горло.
# BandaStation: code/datums/components/food/edible.dm
you-voraciously-force-down-your-throat = Вы прожорливо проталкиваете { CASE($a1, "acc") } себе в горло.
# BandaStation: code/datums/components/food/edible.dm
cannot-force-any-more-of-to-go = { CAPITALIZE(CASE($a1, "nom")) } больше не может протолкнуть { CASE($a2, "acc") } себе в горло!
# BandaStation: code/datums/components/food/edible.dm
you-cannot-force-any-more-of-to = Вы больше не можете протолкнуть { CASE($a1, "acc") } себе в горло!
# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { CASE($a3, "acc") }.
# machine draft
you = Вы { $a1 } { CASE($a2, "acc") }.
# machine draft
unwillingly-s-a-bit-of = { CAPITALIZE(CASE($a1, "nom")) } нехотя { $a2 } немного { CASE($a3, "gen") }.
# machine draft
you-unwillingly-a-bit-of = Вы нехотя { $a1 } немного { CASE($a2, "gen") }.
# machine draft
hungrily-s = { CAPITALIZE(CASE($a1, "nom")) } жадно { $a2 } { CASE($a3, "acc") }.
# machine draft
you-hungrily = Вы жадно { $a1 } { CASE($a2, "acc") }.
# machine draft
hungrily-s-gobbling-it-down = { CAPITALIZE(CASE($a1, "nom")) } жадно { $a2 } { CASE($a3, "acc") }, заглатывая целиком!
# machine draft
you-hungrily-gobbling-it-down = Вы жадно { $a1 } { CASE($a2, "acc") }, заглатывая целиком!
# BandaStation: code/datums/components/food/edible.dm
doesnt-seem-to-have-a-mouth = { CAPITALIZE(CASE($a1, "nom")) }, кажется, не имеет рта!
# machine draft
attempts-to = { CAPITALIZE(CASE($a1, "nom")) } пытается { $a2 }.
# BandaStation: code/datums/components/food/edible.dm
feed = накормить { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# BandaStation: code/datums/components/food/edible.dm
stuff-down-s-throat-hole-gross = протолкнуть { CASE($a1, "acc") } в горловую дыру { CASE($a2, "gen") }! Гадость.
# BandaStation: code/datums/components/food/edible.dm
feed-you = накормить вас с помощью { CASE($a1, "gen") }.
# BandaStation: code/datums/components/food/edible.dm
stuff-down-your-throat-hole-gross = протолкнуть { CASE($a1, "acc") } в вашу горловую дыру! Гадость.
# BandaStation: code/datums/components/food/edible.dm
you-feel-someone-trying-to-feed-you = Вы чувствуете, как кто-то пытается вас чем-то накормить
# machine draft
cannot-force-any-more-of-down-s = { CAPITALIZE(CASE($a1, "nom")) } не может протолкнуть больше { CASE($a2, "gen") } в { CASE($a4, "acc") } { CASE($a3, "gen") }
# BandaStation: code/datums/components/food/edible.dm
throat = в ваше горло!
# BandaStation: code/datums/components/food/edible.dm
throat-hole-eugh = в вашу горловую дыру! Уээ.
# machine draft
cannot-force-any-more-of-down-your = { CAPITALIZE(CASE($a1, "nom")) } не может протолкнуть больше { CASE($a2, "gen") } в ваш { CASE($a3, "acc") }
# BandaStation: code/datums/components/food/edible.dm
youre-too-full-to-eat-whats-being = Вы слишком сыты, чтобы съесть то, что вам предлагают!
# BandaStation: code/datums/components/food/edible.dm
forces-to-eat = { CAPITALIZE(CASE($a1, "nom")) } заставляет { CASE($a2, "acc") } съесть { CASE($a3, "gen") }!
# BandaStation: code/datums/components/food/edible.dm
forces-you-to-eat = { CAPITALIZE(CASE($a1, "nom")) } заставляет вас съесть { CASE($a2, "gen") }!
# BandaStation: code/datums/components/food/edible.dm
youre-forced-to-eat-something = Вас заставляют что-то съесть!
# BandaStation: code/datums/components/food/edible.dm
mouth-is-covered = рот закрыт!
# BandaStation: code/datums/components/food/edible.dm
you-try-to-take-a-bite-out = Вы пытаетесь укусить { CASE($a1, "acc") }, но пища просто испаряется!
# BandaStation: code/datums/components/food/edible.dm
you-try-to-feed-but-it-fades = Вы пытаетесь накормить { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }, но пища просто испаряется!
# BandaStation: code/datums/components/food/edible.dm
what-the-hell-was-that-thing = Что это, черт побери, было?!
# BandaStation: code/datums/components/food/edible.dm
that-didnt-taste-very-good = Эта пища была ужасна...
# BandaStation: code/datums/components/food/edible.dm
thats-meal = Это { $a1 } пища.
# BandaStation: code/datums/components/food/edible.dm
there-is-nothing-left-of-oh-no = Ничего более не осталось от { CASE($a1, "gen") }, о нет!
# machine draft
nibbles-away-at = грызёт { CASE($a1, "acc") }.
# BandaStation: code/datums/components/food/edible.dm
burps-from-enjoyment = рыгает от удовольствия.
# BandaStation: code/datums/components/food/edible.dm
yaps-for-more = тявкает, требуя добавки!
# BandaStation: code/datums/components/food/edible.dm
woofs-twice = дважды гавкает.
# BandaStation: code/datums/components/food/edible.dm
looks-at-the-area-where-was = смотрит на место, где была пища.
# BandaStation: code/datums/components/food/edible.dm
eats = { CAPITALIZE(CASE($a1, "nom")) } ест { CASE($a2, "acc") }!
# BandaStation: code/datums/components/food/edible.dm
you-eat = Вы едите { CASE($a1, "acc") }.
# machine draft
slice-of = ломтик { CASE($a1, "gen") }
    .gen = ломтика { CASE($a1, "gen") }
    .dat = ломтику { CASE($a1, "gen") }
    .acc = ломтик { CASE($a1, "gen") }
    .ins = ломтиком { CASE($a1, "gen") }
    .pre = ломтике { CASE($a1, "gen") }
    .gender = male
