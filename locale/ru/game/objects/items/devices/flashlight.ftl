# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disrupted = сбой!
# machine draft
is-putting-close-to-eyes-and-turning = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к глазам и включает... но { GENDER($a1) ->
        [female] она слепа
        [neuter] оно слепо
        [plural] они слепы
       *[male] он слеп
    }!
# machine draft
is-putting-close-to-eyes-and-turning-2 = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } близко к { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } глазам и включает его! Похоже, { GENDER($a4) ->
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
youre-going-to-need-to-remove-that = Сначала нужно снять { $a1 ->
         [helmet] шлем
         [mask] маску
        *[glasses] очки
    }!
# machine draft
helmet = шлем
# machine draft
mask = маска
# BandaStation: modular_bandastation/translations/public/ru_emotes.toml
glasses = очки (приподнять)
# machine draft
doesnt-have-any-eyes = У { CASE($a1, "gen") } нет глаз!
# machine draft
shines-into-eyes = { CAPITALIZE(CASE($a1, "nom")) } светит { CASE($a2, "ins") } в { WORD($a3) } глаза.
# machine draft
you-direct-to-into-your-eyes = Вы направляете { CASE($a1, "acc") } себе в глаза:{"\u000A"}
# machine draft
youre-not-entirely-certain-what-you-were = Вы не совсем уверены, чего вы ожидали...{"\u000A"}
# machine draft
trippy = Трип!{"\u000A"}
# machine draft
directs-to-s-eyes = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } в глаза { CASE($a3, "gen") }.
# machine draft
you-direct-to-s-eyes = Вы направляете { CASE($a1, "acc") } в глаза { CASE($a2, "gen") }:{"\u000A"}
# machine draft
dont-react-to-the-light = { WORD($a1) } { $a2 ->
        [pupils] зрачки
        [apertures] диафрагмы
        [flashlights] фонарики
       *[other] зрительные органы
    } не реагируют на свет!{"\u000A"}
# machine draft
contract-unevenly = { WORD($a1) } { $a2 ->
        [pupils] зрачки
        [apertures] диафрагмы
        [flashlights] фонарики
       *[other] зрительные органы
    } неравномерно сокращаются!{"\u000A"}
# machine draft
narrow = { WORD($a1) } { $a2 ->
        [pupils] зрачки
        [apertures] диафрагмы
        [flashlights] фонарики
       *[other] зрительные органы
    } сужаются.{"\u000A"}
# machine draft
give-an-eerie-glow = { WORD($a1) } { $a2 ->
        [pupils] зрачки
        [apertures] диафрагмы
        [flashlights] фонарики
       *[other] зрительные органы
    } жутко светятся!{"\u000A"}
# machine draft
eyes-are-webbed-by-fibrous-black-tendril = <b>{ WORD($a1) } глаза опутаны волокнистыми чёрными щупальцами!</b>{"\u000A"}
# machine draft
are-responsive-but-entirely-unfocused = { WORD($a1) } { $a2 ->
        [pupils] зрачки
        [apertures] диафрагмы
        [flashlights] фонарики
       *[other] зрительные органы
    } реагируют, но совершенно не фокусируются.
# machine draft
eyes-are-wide-lazy-and-bloodshot = { WORD($a1) } глаза широко раскрыты, взгляд ленивый, белки налиты кровью.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
and = , и{" "}
# machine draft
text = { $a1 }
# machine draft
directs-to-mouth = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } себе в рот.
# machine draft
you-point-into-your-mouth = Вы направляете { CASE($a1, "acc") } себе в рот:{"\u000A"}
# machine draft
you-cant-see-anything-without-a-mirror = Без зеркала вы ничего не видите.
# machine draft
inside-your-mouth = Во рту у вас: { $a2 }.{"\u000A"}
# BandaStation: code/modules/language/common.dm
are = ар
# BandaStation: code/modules/language/calcic.dm
is = ис
# machine draft
theres-nothing-inside-your-mouth = У вас во рту ничего нет.{"\u000A"}
# machine draft
you-have-implanted-pill = У вас имплантировано таблеток: { $a1 }.{"\u000A"}
# machine draft
directs-to-s-mouth = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } ко рту { CASE($a3, "gen") }.
# machine draft
you-point-into-s-mouth = Вы направляете { CASE($a1, "acc") } в рот { CASE($a2, "dat") }:{"\u000A"}
# machine draft
inside-mouth = Во рту: { $a3 }.{"\u000A"}
# machine draft
doesnt-have-any-organs-in-mouth = У { CASE($a1, "gen") } во рту нет органов.{"\u000A"}
# machine draft
has-pill-implanted-in-teeth = В зубы { CASE($a1, "gen") } вживлено таблеток: { $a2 }.{"\u000A"}
# machine draft
your-lips-appear-blue = Ваши губы синеют!{"\u000A"}
# machine draft
your-lips-appear-healthy = Ваши губы выглядят здоровыми.{"\u000A"}
# machine draft
lips-appear-blue = { WORD($a1) } губы посинели!{"\u000A"}
# machine draft
lips-appear-healthy = { WORD($a1) } губы выглядят здоровыми.{"\u000A"}
# machine draft
you-press-a-finger-to-your-gums = Вы прижимаете палец к своим дёснам:{"\u000A"}
# machine draft
you-press-a-finger-to-gums = Вы прижимаете палец к { WORD($a1) } дёснам:{"\u000A"}
# machine draft
color-returns-slowly = Цвет медленно возвращается!{"\u000A"}
# machine draft
color-does-not-return = Цвет не возвращается!{"\u000A"}
# machine draft
color-returns-quickly = Цвет быстро возвращается.{"\u000A"}
# BandaStation: code/game/turfs/closed/walls.dm
you-dont-have-the-dexterity-to-do = У вас недостаточно ловкости для этого!
# machine draft
doesnt-have-a-head = У { CASE($a1, "gen") } нет головы!
# machine draft
isnt-bright-enough-to-see-anything = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
       *[male] недостаточно яркий
        [female] недостаточно яркая
        [neuter] недостаточно яркое
        [plural] недостаточно яркие
    }, чтобы что-то разглядеть!
# BandaStation: code/modules/antagonists/changeling/powers/mutations.dm
not-ready = не готово!
# machine draft
is-offering-medical-assistance-please-ha = { CAPITALIZE(CASE($a1, "nom")) } оказывает медицинскую помощь; пожалуйста, прекратите свои действия.
# machine draft
created-a-medical-hologram = { CAPITALIZE(CASE($a1, "nom")) } создал медицинскую голограмму!
# machine draft
out-of-fuel = топливо кончилось!
# machine draft
already-lit = уже горит!
# machine draft
lights = { CAPITALIZE(CASE($a1, "nom")) } поджигает { CASE($a2, "acc") }.
# machine draft
you-light = Вы поджигаете { CASE($a1, "acc") }!
# machine draft
holds-to-and-lights-it-like-a = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a3, "acc") } к { CASE($a4, "dat") } и прикуривает, как настоящий романтик.
# machine draft
you-hold-your-to-and-light-it = Вы подносите { CASE($a1, "acc") } к { CASE($a2, "dat") } и поджигаете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }, как настоящий романтик.
# machine draft
lights-with-like-a-true-romantic = { CAPITALIZE(CASE($a1, "nom")) } поджигает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, как настоящий романтик.
# machine draft
you-light-with-like-a-true-romantic = Вы поджигаете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }, как настоящий романтик.
# machine draft
holds-in-the-flame-of-letting-it = { CAPITALIZE(CASE($a1, "nom")) } держит { CASE($a2, "acc") } в пламени { CASE($a3, "gen") }, давая { GENDER($a2) ->
       *[male] ему
        [female] ей
        [neuter] ему
        [plural] им
    } загореться.
# machine draft
lights-ablaze-with-like-a-true-romantic = { CAPITALIZE(CASE($a1, "nom")) } поджигает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, как настоящий романтик.
# machine draft
snuffs = { CAPITALIZE(CASE($a1, "nom")) } тушит { CASE($a2, "acc") }.
# machine draft
blinks-at = { CAPITALIZE(CASE($a1, "nom")) } моргает { CASE($a2, "ins") } на { CASE($a3, "acc") }.
# machine draft
blinks-at-you = { CAPITALIZE(CASE($a1, "nom")) } подмигивает вам { CASE($a2, "ins") }.
# machine draft
now-has-charge = В { CASE($a1, "pre") } теперь { $a2 } { $a2 ->
        [one] заряд
        [few] заряда
        [many] зарядов
       *[other] заряда
    }.
# machine draft
needs-time-to-recharge = { CAPITALIZE(CASE($a1, "nom")) } нужно время на перезарядку!
# machine draft
glowstick-is-spent = химсвет выдохся!
# machine draft
cracks-and-shakes = { CAPITALIZE(CASE($a1, "nom")) } хрустит и трясёт { CASE($a2, "acc") }.
# machine draft
you-crack-and-shake-turning-it-on = Вы встряхиваете { CASE($a1, "acc") }, включая его!
# machine draft
is-trying-to-squirt-s-fluids-into = { CAPITALIZE(CASE($a1, "nom")) } пытается брызнуть себе в глаза содержимым { CASE($a2, "gen") }... но там пусто!
# machine draft
requires-a-pyroclastic-anomaly-core-to-f = {" "}Для работы требуется ядро пирокластической аномалии.
# machine draft
lights-up-using-the-burning-coming-out = { CAPITALIZE(CASE($a1, "nom")) } поджигает { CASE($a2, "acc") } с помощью пламени из { CASE($a3, "gen") }. Чёрт.
# machine draft
core-inserted = ядро вставлено
# machine draft
core-missing = ядро отсутствует!
# machine draft
pressure = { $a1 ->
         [no] Нет давления
        *[low] Низкое давление
    }!
# BandaStation: code/modules/language/spinwarder.dm
no = но
# BandaStation: code/modules/clothing/clothing.dm
low = низких
# machine draft
dies-down = затихает...
# machine draft
is-trying-to-squirt-s-fluids-into-2 = { CAPITALIZE(CASE($a1, "nom")) } пытается впрыснуть жидкости из { CASE($a2, "gen") } себе в глаза... но глаз-то нет!
# machine draft
is-squirting-s-fluids-into-eyes-it = { CAPITALIZE(CASE($a1, "nom")) } впрыскивает жидкости из { CASE($a2, "gen") } себе в глаза! Похоже, это попытка покончить с собой!
# BandaStation: modular_bandastation/translations/public/ru_names/glowstick.toml
glowstick = ХИС
    .gen = ХИСа
    .dat = ХИСу
    .acc = ХИС
    .ins = ХИСом
    .pre = ХИСе
    .gender = male
# machine draft
toggle-light = Включить или выключить свет
# machine draft
lit = { GENDER($a1) ->
         [female] зажжённая
         [neuter] зажжённое
         [plural] зажжённые
        *[other] зажжённый
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённого
         [plural] зажжённых
        *[other] зажжённого
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённому
         [plural] зажжённым
        *[other] зажжённому
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] зажжённую
         [neuter] зажжённое
         [plural] зажжённые
        *[other] зажжённый
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённым
         [plural] зажжёнными
        *[other] зажжённым
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] зажжённой
         [neuter] зажжённом
         [plural] зажжённых
        *[other] зажжённом
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
a-military-grade-glowstick = Химический источник света военного образца.
