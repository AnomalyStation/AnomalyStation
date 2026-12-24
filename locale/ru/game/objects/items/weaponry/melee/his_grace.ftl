# machine draft
starts-to-look-a-little-girly = { CAPITALIZE(CASE($a1, "nom")) } начинает выглядеть немного... женственно?
# machine draft
begins-to-look-a-little-more-manly = { CAPITALIZE(CASE($a1, "nom")) } начинает выглядеть чуть более... мужественно?
# machine draft
isnt-very-hungry-not-yet = { CAPITALIZE(CASE($a1, "nom")) } не очень голоден. Пока нет.
# machine draft
would-like-a-snack = { CAPITALIZE(CASE($a1, "nom")) } хочет перекусить.
# machine draft
is-quite-hungry-now = { CAPITALIZE(CASE($a1, "nom")) } теперь довольно голоден{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
is-openly-salivating-at-the-sight-of = { CAPITALIZE(CASE($a1, "nom")) } открыто пускает слюни при виде вас. Будьте осторожны.
# machine draft
you-walk-a-fine-line-is-very = Вы ходите по краю. { CAPITALIZE(CASE($a1, "nom")) } очень близко к тому, чтобы сожрать вас.
# machine draft
is-shaking-violently-and-staring-directl = { CAPITALIZE(CASE($a1, "nom")) } яростно трясётся и смотрит прямо на вас.
# machine draft
is-latched-closed = { CAPITALIZE(CASE($a1, "nom")) } заперт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на защёлку.
# machine draft
scrambles-out-of = { CAPITALIZE(CASE($a1, "nom")) } выбирается из { CASE($a2, "gen") }!
# BandaStation: code/modules/bitrunning/netpod/container.dm
you-climb-out-of = Вы выбираетесь из { CASE($a1, "gen") }!
# machine draft
turns-on = { CAPITALIZE(CASE($a1, "nom")) } включает { CASE($a2, "acc") }!
# machine draft
turns-on-you = { CAPITALIZE(CASE($a1, "nom")) } обращается против вас!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
lunges-at = { CAPITALIZE(CASE($a1, "nom")) } бросается на { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/human_defense.dm
lunges-at-you = { CAPITALIZE(CASE($a1, "nom")) } бросается на вас!
# machine draft
begins-to-rattle-thirsts = { CAPITALIZE(CASE($a1, "nom")) } начинает греметь. { CAPITALIZE(CASE($a2, "nom")) } жаждет.
# machine draft
you-flick-s-latch-up-you-hope = Вы откидываете защёлку { CASE($a1, "gen") }. Вы надеетесь, что это хорошая идея.
# machine draft
has-awoken = { CAPITALIZE(CASE($a1, "nom")) } пробуждает { CASE($a2, "acc") }!
# machine draft
all-hail = Славься, { $a1 }!
# machine draft
slowly-stops-rattling-and-falls-still-la = { CAPITALIZE(CASE($a1, "nom")) } медленно перестаёт греметь и затихает, защёлка захлопывается.
# machine draft
swings-open-and-devours = { CAPITALIZE(CASE($a1, "nom")) } распахивается и пожирает { CASE($a2, "acc") }!
# machine draft
consumes-you = { CAPITALIZE(CASE($a1, "nom")) } поглощает вас!
# machine draft
enters-a-frenzy = { CAPITALIZE(CASE($a1, "nom")) } впадает в неистовство!
# machine draft
is-starving = { CAPITALIZE(CASE($a1, "nom")) } голодает!
# machine draft
and-still-power-grows = {" "}И всё же мощь { CASE($a1, "gen") } растёт.
# machine draft
is-very-hungry = { CAPITALIZE(CASE($a1, "nom")) } очень голоден{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ны
    }!
# machine draft
spines-sink-into-your-hand-must-feed = Шипы вонзаются в вашу руку. { CAPITALIZE(CASE($a1, "nom")) } должен немедленно питаться.
# machine draft
power-grows = {" "}Сила { CASE($a1, "gen") } растёт.
# machine draft
is-now-only-very-hungry = { CAPITALIZE(CASE($a1, "nom")) } теперь лишь очень голоден!
# machine draft
your-bloodlust-recedes = Ваша кровожадность утихает.
# machine draft
is-getting-hungry = { CAPITALIZE(CASE($a1, "nom")) } проголодался.
# machine draft
you-feel-s-hunger-within-you = Вы чувствуете голод { CASE($a1, "gen") } внутри себя.
# machine draft
is-now-only-somewhat-hungry = { CAPITALIZE(CASE($a1, "nom")) } теперь лишь немного голоден{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
s-hunger-recedes-a-little = Голод { CASE($a1, "gen") } немного отступает...
# machine draft
is-feeling-snackish = { CAPITALIZE(CASE($a1, "nom")) } хочет перекусить.
# machine draft
begins-to-hunger = { CAPITALIZE(CASE($a1, "nom")) } начинает хотеть есть.
# machine draft
is-now-only-a-little-peckish = { CAPITALIZE(CASE($a1, "nom")) } теперь лишь слегка проголодал{ GENDER($a1) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    }.
# machine draft
s-hunger-recedes-somewhat = Голод { CASE($a1, "gen") } отчасти отступает...
# machine draft
is-satiated = { CAPITALIZE(CASE($a1, "nom")) } сыт{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
s-hunger-recedes = Голод { CASE($a1, "gen") } отступает...
# machine draft
gods-will-be-watching = Боги будут наблюдать.
# machine draft
s-mythical-toolbox-of-three-powers = Мифический ящик с инструментами { CASE($a1, "gen") } с тремя силами
# machine draft
s-bloodlust-overcomes-you-must-be-fed = Жажда крови { CASE($a1, "gen") } захлёстывает вас. { CAPITALIZE(CASE($a2, "acc")) } нужно накормить, иначе едой станете вы.
# machine draft
a-toolbox-painted-bright-green-looking-a = Ящик с инструментами, выкрашенный в ярко-зелёный. От одного взгляда на него становится не по себе.
# machine draft
his-grace = Его Милость
    .gen = Его Милости
    .dat = Его Милости
    .acc = Его Милость
    .ins = Его Милостью
    .pre = Его Милости
    .gender = female
# machine draft
grace = { $a1 ->
        [Her] Её
       *[His] Его
    } Милость
    .gen = { $a1 ->
        [Her] Её
       *[His] Его
    } Милости
    .dat = { $a1 ->
        [Her] Её
       *[His] Его
    } Милости
    .acc = { $a1 ->
        [Her] Её
       *[His] Его
    } Милость
    .ins = { $a1 ->
        [Her] Её
       *[His] Его
    } Милостью
    .pre = { $a1 ->
        [Her] Её
       *[His] Его
    } Милости
    .gender = female
# machine draft
her-grace = Её Милость
    .gen = Её Милости
    .dat = Её Милости
    .acc = Её Милость
    .ins = Её Милостью
    .pre = Её Милости
    .gender = female
# machine draft
a-toolbox-painted-bright-pink-looking-at = Ящик с инструментами, выкрашенный в ярко-розовый. От одного взгляда на него становится не по себе.
# machine draft
a-bloodthirsty-artifact-created-by-a-pro = Кровожадный артефакт, созданный нечестивым обрядом.
# machine draft
a-legendary-toolbox-and-a-distant-artifa = Легендарный ящик с инструментами и далёкий артефакт эпохи Трёх Сил. На трёх его защёлках выгравированы слова «Солнце», «Луна» и «Звёзды». А на боках ящика вырезано слово «Мир».
