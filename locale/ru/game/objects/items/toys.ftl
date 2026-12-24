# machine draft
is-empty = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
you-fill-the-balloon-with-the-contents = Вы наполняете шарик содержимым { CASE($a1, "gen") }.
# machine draft
a-translucent-balloon-with-some-form-of = Полупрозрачный шарик с какой-то плещущейся внутри жидкостью.
# machine draft
bursts = { CAPITALIZE(CASE($a1, "nom")) } лопается!
# machine draft
you-hear-a-pop-and-a-splash = Вы слышите хлопок и всплеск.
# machine draft
you-must-use-balloons-of-different-colou = Для этого нужно использовать воздушные шары разных цветов!
# machine draft
starts-contorting-up-a-balloon-animal = { CAPITALIZE(CASE($a1, "nom")) } начинает скручивать воздушный шарик в фигурку животного!
# machine draft
you-start-twisting-together-a-balloon-an = Вы начинаете скручивать фигурку из воздушного шарика!
# machine draft
you-hear-balloons-being-contorted = Вы слышите, как скручивают воздушные шары.
# machine draft
you-could-swear-youve-been-hearing-adver = Вы могли бы поклясться, что слышите рекламу «скорого» выхода планшетной версии уже большую часть 3 лет...
# machine draft
set-to = установлено на { CASE($a1, "acc") }
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
turned-off = выключение
# machine draft
consumes-it-looks-like-trying-to-commit = { CAPITALIZE(CASE($a1, "nom")) } поглощает { CASE($a2, "acc") }! Похоже, это попытка покончить с собой!
# machine draft
tries-consuming-but-no-mouth = { CAPITALIZE(CASE($a1, "nom")) } пытается съесть { CASE($a2, "acc") }... но рта-то нет!
# machine draft
panics-and-starts-choking-self-to-death = { CAPITALIZE(CASE($a1, "nom")) } паникует и начинает душить себя до смерти!
# machine draft
regurgitates = { CAPITALIZE(CASE($a1, "nom")) } изрыгает { CASE($a2, "acc") }!
# machine draft
there-cap-left = { $a2 ->
        [one] Остался { $a2 } капсюль.
        [few] Осталось { $a2 } капсюля.
        [many] Осталось { $a2 } капсюлей.
       *[other] Осталось { $a2 } капсюля.
    }
# BandaStation: code/modules/language/calcic.dm
is = ис
# BandaStation: code/modules/language/common.dm
are = ар
# machine draft
its-already-fully-loaded = Уже полностью заряжен!
# machine draft
there-are-no-more-caps = Капсюлей больше нет!
# machine draft
you-reload-cap = Вы перезаряжаете капсулы { CASE($a1, "gen") }.
# BandaStation: code/game/turfs/closed/walls.dm
you-dont-have-the-dexterity-to-do = У вас недостаточно ловкости для этого!
# BandaStation: code/modules/projectiles/gun.dm
click = *щёлк*
# machine draft
fires-at = { CAPITALIZE(CASE($a1, "nom")) } стреляет { CASE($a2, "ins") } в { CASE($a3, "acc") }!
# machine draft
you-fire-at = Вы стреляете { CASE($a1, "ins") } в { CASE($a2, "acc") }!
# BandaStation: code/game/objects/items/toys.dm
you-hear-a-gunshot = Вы слышите выстрел!
# machine draft
text = { CAPITALIZE(CASE($a2, "nom")) }: { $a1 }.
# machine draft
flicked-out = выщелкнуто
# machine draft
pushed-in = вдавлено
# machine draft
it-has-a-lighting-dial-currently-set = У него есть регулятор освещения, сейчас установленный на { $a1 }, который, похоже, можно повернуть <b>отвёрткой</b>.
# machine draft
changed-to = изменено на { $a1 ->
        [red] красный
        [blue] синий
        [green] зелёный
        [purple] фиолетовый
       *[other] { $a1 }
    }
# machine draft
its-already-fabulous = Оно уже великолепно!
# machine draft
is-stuck-to-your-hand-you-cant = { CAPITALIZE(CASE($a1, "nom")) } прилип к вашей руке, вы не можете прикрепить { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } к { CASE($a2, "dat") }!
# machine draft
you-attach-the-ends-of-the-two = Вы соединяете концы двух пластиковых мечей, получая одну двухклинковую игрушку! Вы - крутой понарошку.
# machine draft
you-wind-up-it-begins-to-rumble = Вы заводите { CASE($a1, "acc") }, и { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } начина{ GENDER($a1) ->
       *[male] ет
        [female] ет
        [neuter] ет
        [plural] ют
    } греметь.
# machine draft
is-already-active = { CAPITALIZE(CASE($a1, "nom")) } уже активирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
slowly-stops-rattling-and-falls-still-it = { CAPITALIZE(CASE($a1, "nom")) } медленно перестаёт греметь и затихает, его защёлка захлопывается.
# BandaStation: code/game/objects/items/granters/martial_arts/cqc.dm
explodes = { CAPITALIZE(CASE($a1, "nom")) } взрывается!
# machine draft
you-hear-a-snap = Вы слышите щелчок!
# machine draft
you-step-on-the-snap-pop = Вы наступаете на хлопушку!
# machine draft
pulls-the-string-on = { CAPITALIZE(CASE($a1, "nom")) } дёргает за верёвку { CASE($a2, "gen") }.
# machine draft
you-pull-the-string-on = Вы дёргаете за верёвку { CASE($a1, "gen") }.
# machine draft
you-hear-a-string-being-pulled = Вы слышите, как натягивается струна.
# machine draft
presses-the-button-on = { CAPITALIZE(CASE($a1, "nom")) } нажимает кнопку на { CASE($a2, "pre") }.
# machine draft
you-press-the-button-on = Вы нажимаете кнопку на { CASE($a1, "pre") }.
# machine draft
you-hear-a-soft-click = Вы слышите тихий щелчок.
# machine draft
you-hear-the-click-of-a-button = Вы слышите щелчок кнопки.
# machine draft
you-activate-it-plays-a-loud-noise = Вы активируете { CASE($a1, "acc") }, и оно издаёт громкий звук!
# machine draft
violently-explodes = { CAPITALIZE(CASE($a1, "nom")) } яростно взрывается!
# machine draft
presses-a-button-on = { CAPITALIZE(CASE($a1, "nom")) } нажимает кнопку на { CASE($a2, "pre") }.
# machine draft
explosive-simulation-enabled = симуляция взрыва включена
# machine draft
you-short-circuit-whatever-electronics-e = Вы замыкаете всю электронику внутри. "Метеор" вдруг кажется гораздо тяжелее...?
# machine draft
presses-the-big-red-button = { CAPITALIZE(CASE($a1, "nom")) } нажимает большую красную кнопку.
# machine draft
you-press-the-button-it-plays-a = Вы нажимаете кнопку, и раздаётся громкий звук!
# machine draft
the-button-clicks-loudly = Кнопка громко щёлкает.
# machine draft
nothing-happens = Ничего не происходит.
# machine draft
rotates-a-cogwheel-on = { CAPITALIZE(CASE($a1, "nom")) } поворачивает шестерёнку на { CASE($a2, "pre") }.
# machine draft
you-rotate-a-cogwheel-on-it-plays = Вы поворачиваете шестерёнку на { CASE($a1, "pre") }, и она издаёт громкий звук!
# machine draft
you-hear-cogwheels-turning = Вы слышите, как вращаются шестерёнки.
# machine draft
the-cogwheels-are-already-turning = Шестерни уже вращаются!
# machine draft
station-time = Время станции: { $a1 }
# machine draft
that-means-it-is-currently-into-the = Это значит, что сейчас { $a1 } смены.
# machine draft
pulls-back-the-string-on = { CAPITALIZE(CASE($a1, "nom")) } натягивает тетиву на { CASE($a2, "pre") }.
# machine draft
hiss = Шшш!
# machine draft
the-string-on-hasnt-rewound-all-the = Верёвка на { CASE($a1, "pre") } не размоталась до конца!
# machine draft
a-space-life-brand = { CAPITALIZE(CASE($a1, "nom")) } марки «Космическая жизнь».
# machine draft
says = { CAPITALIZE(CASE($a1, "nom")) } говорит "{ $a2 }"
# machine draft
what-would-you-like-to-name-the = Как вы хотите назвать манекен?
# machine draft
doll-name = Имя куклы
# machine draft
you-name-the-dummy-as = Вы называете манекен «{ $a1 }».
# machine draft
text-2 = { $a1 } - { $a2 }
# machine draft
adjusts-the-dial-on = { CAPITALIZE(CASE($a1, "nom")) } крутит регулятор на { CASE($a2, "pre") }.
# machine draft
the-dial-on-jams-up = Диск { CASE($a1, "gen") } заедает
# machine draft
waves-around-the-foam-finger = машет пенопластовым пальцем.
# machine draft
game-starting = Игра начинается!
# machine draft
game-over-your-score-was = ИГРА ОКОНЧЕНА. Ваш счёт: { $a1 }!
# machine draft
bad-mistake = Серьёзная ошибка.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
hugs-you-to-make-you-feel-better = { CAPITALIZE(CASE($a1, "nom")) } обнимает вас, чтобы поднять ваше настроение!
# machine draft
youre-knocked-down-from-a-shove-by = Вас сбивает с ног толчок { CASE($a1, "gen") }!
# BandaStation: code/modules/mob/living/living_defense.dm
grabs-you-aggressively = { CAPITALIZE(CASE($a1, "nom")) } агрессивно хватает вас!
# BandaStation: code/modules/mob/living/basic/basic_defense.dm
youre-punched-by = Вас бьет { $a1 }!
# machine draft
negative-feedback-loop-enabled = отрицательная обратная связь включена
# machine draft
is-too-close-to-use-on = { CAPITALIZE(CASE($a1, "nom")) } слишком близко, чтобы использовать { CASE($a2, "acc") }.
# machine draft
are-stroking-the-head-of-with-a = { CAPITALIZE(CASE($a1, "nom")) } гладят { CASE($a2, "acc") } по голове банхаммером.
# machine draft
are-stroking-your-head-with-a-bangammer = { CAPITALIZE($a1) } гладят вас по голове банхаммером.
# machine draft
you-hear-a-bangammer-stroking-a-head = Вы слышите, как банхаммер гладит чью-то голову.
# machine draft
has-been-banned-for-no-reisin-by = { CAPITALIZE(CASE($a2, "nom")) } банит { CASE($a1, "acc") } БЕЗ ПРИЧИНЫ!
# machine draft
you-have-been-banned-for-no-reisin = Вас забанил { CAPITALIZE(CASE($a1, "nom")) } БЕЗ ПРИЧИНЫ!
# machine draft
you-hear-a-banhammer-banning-someone = Вы слышите, как банхаммер кого-то банит.
# machine draft
you-twirl-around-a-bit-before-losing = Вы немного крутитесь, теряете равновесие и насаживаетесь на { CASE($a1, "acc") }.
# machine draft
nothing-happens-and-appears-on-the-small = Ничего не происходит, а на маленьком дисплее появляется '</span>{ $a1 }<span class='alert'>'.
# machine draft
is-hitting-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } бьёт себя { CASE($a3, "ins") }! Похоже на попытку забанить себя из жизни.
# machine draft
change-blade-color = Изменить цвет клинка
# machine draft
text-3 = { WORD($a1) }{ CASE($a2, "nom") }
    .gen = { WORD($a1) }{ CASE($a2, "gen") }
    .dat = { WORD($a1) }{ CASE($a2, "dat") }
    .acc = { WORD($a1) }{ CASE($a2, "acc") }
    .ins = { WORD($a1) }{ CASE($a2, "ins") }
    .pre = { WORD($a1) }{ CASE($a2, "pre") }
    .gender = { GENDER($a2) }
