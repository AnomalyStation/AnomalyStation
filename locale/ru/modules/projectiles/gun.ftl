# BandaStation: code/modules/projectiles/gun.dm
it-has-installed = Установлен { $a1 }.
# BandaStation: code/modules/projectiles/gun.dm
looks-like-could-be-removed-with-some = { CAPITALIZE(CASE($a1, "nom")) } снимается с помощью <b>инструментов</b>.
# BandaStation: code/modules/projectiles/gun.dm
looks-like-firmly-locked-in-look-impossi = Кажется, что крепление { CAPITALIZE(CASE($a1, "gen")) } слишком крепко, { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } невозможно снять.
# machine draft
it-doesnt-have-a-firing-pin-installed = В нём не установлен <b>ударник</b>, и он не будет стрелять.
# BandaStation: code/game/machinery/_machinery.dm
it-looks-slightly-damaged = Имеет незначительные повреждения.
# BandaStation: code/game/machinery/_machinery.dm
it-appears-heavily-damaged = Имеет значительные повреждения.
# BandaStation: code/game/machinery/_machinery.dm
its-falling-apart = Разваливается на части!
# BandaStation: code/modules/projectiles/gun.dm
click = *щёлк*
# machine draft
fires-itself = { CAPITALIZE(CASE($a1, "nom")) } стреляет сам{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }{ $a2 }
# BandaStation: code/game/objects/items/toys.dm
you-hear-a-gunshot = Вы слышите выстрел!
# BandaStation: code/modules/projectiles/gun.dm
fires-point-blank-at-self = { CAPITALIZE(CASE($a1, "nom")) } стреляет { CASE($a2, "gen") } в упор { GENDER($a1) ->
       *[male] сам
        [female] сама
        [neuter] само
        [plural] сами
    } по себе!
# BandaStation: code/modules/projectiles/gun.dm
you-fire-point-blank-at-yourself = Вы стреляете из { CASE($a1, "gen") } в упор по себе!
# BandaStation: code/modules/projectiles/gun.dm
fires-point-blank-at = { CAPITALIZE(CASE($a1, "nom")) } стреляет из { CASE($a2, "gen") } в упор по { CASE($a3, "dat") }!
# BandaStation: code/modules/projectiles/gun.dm
you-fire-point-blank-at = Вы стреляете из { CASE($a1, "gen") } в упор по { CASE($a2, "dat") }!
# BandaStation: code/modules/projectiles/gun.dm
fires-point-blank-at-you = { CAPITALIZE(CASE($a1, "nom")) } стреляет из { CASE($a2, "gen") } в упор по вам!
# BandaStation: code/modules/projectiles/gun.dm
fires = { CAPITALIZE(CASE($a1, "nom")) } стреляет из { CASE($a2, "gen") }!
# BandaStation: code/modules/projectiles/gun.dm
you-fire = Вы стреляете из { CASE($a1, "gen") }!
# BandaStation: code/modules/projectiles/gun.dm
breaks-down = { CAPITALIZE(CASE($a1, "nom")) } ломается!
# machine draft
while-trying-to-flip-pulls-the-trigger = Пытаясь прокрутить { CASE($a1, "acc") }, { CAPITALIZE(CASE($a2, "nom")) } случайно нажимает на спуск!
# machine draft
while-trying-to-flip-you-pull-the = Пытаясь прокрутить { CASE($a1, "acc") }, вы случайно нажимаете на спуск!
# BandaStation: code/modules/projectiles/gun.dm
spins-around-finger-by-the-trigger-thats = { CAPITALIZE(CASE($a1, "nom")) } крутит { CASE($a2, "acc") } вокруг пальца. Это довольно круто.
# BandaStation: code/modules/projectiles/gun.dm
you-spin-around-your-finger-by-the = Вы крутите { CASE($a1, "acc") } вокруг пальца. Это довольно круто.
# machine draft
already-holding-up = уже держите { CASE($a1, "acc") } поднятым!
# BandaStation: code/modules/projectiles/gun.dm
cant-hold-yourself-up = вы не можете держать себя на прицеле!
# BandaStation: code/modules/projectiles/gun.dm
use-both-hands = нужно обе руки!
# BandaStation: code/modules/projectiles/gun.dm
you-shoot-yourself-in-the-foot-with = Вы стреляете себе в ногу из { CASE($a1, "gen") }!
# BandaStation: code/modules/projectiles/gun.dm
s-trigger-is-locked-this-weapon-doesnt = Спусковой крючок { CASE($a1, "gen") } заблокирован. Это оружие не имеет установленный ударник!
# BandaStation: code/modules/projectiles/gun.dm
trigger-locked-firing-pin-needed = спуск не работает, нужен ударник!
# BandaStation: code/modules/projectiles/gun.dm
is-lethally-chambered-you-dont-want-to = Летальный снаряд заряжен в { CASE($a1, "pre") }! Вы не хотите рисковать причинить кому-то вред...
# BandaStation: code/modules/projectiles/gun.dm
attempts-to-remove-from-with = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") } с { CASE($a3, "gen") } с помощью { CASE($a4, "gen") }.
# BandaStation: code/modules/projectiles/gun.dm
you-attempt-to-remove-from-it-will = Вы пытаетесь снять { CASE($a1, "acc") } с { CASE($a2, "gen") }. (Займет примерно { $a3 }.)
# BandaStation: code/modules/projectiles/gun.dm
is-pried-out-of-by-destroying-the = { CAPITALIZE(CASE($a3, "nom")) } снимает { CASE($a1, "acc") } с { CASE($a2, "gen") }, уничтожая ударник в процессе.
# machine draft
you-pry-out-with-destroying-the-pin = Вы вытаскиваете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }, уничтожая при этом штифт.
# BandaStation: code/modules/projectiles/gun.dm
is-spliced-out-of-by-melting-part = { CAPITALIZE(CASE($a3, "nom")) } отваривает { CASE($a1, "acc") } с { CASE($a2, "gen") }, расплавляя ударник в процессе.
# BandaStation: code/modules/projectiles/gun.dm
you-splice-out-of-with-melting-part = Вы отвариваете { CASE($a1, "acc") } с { CASE($a2, "gen") }, расплавляя ударник в процессе часть.
# BandaStation: code/modules/projectiles/gun.dm
is-ripped-out-of-by-mangling-the = { CAPITALIZE(CASE($a3, "nom")) } вырывает { CASE($a1, "acc") } с { CASE($a2, "gen") }, повреждая ударник в процессе.
# BandaStation: code/modules/projectiles/gun.dm
you-rip-out-of-with-mangling-the = Вы вырываете { CASE($a1, "acc") } с { CASE($a2, "gen") }, повреждая ударник в процессе.
# BandaStation: code/modules/projectiles/gun.dm
sticks-in-mouth-ready-to-pull-the = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") } себе в рот, готовясь спустить курок...
# BandaStation: code/modules/projectiles/gun.dm
you-stick-in-your-mouth-ready-to = Вы вставляете { CASE($a1, "acc") } себе в рот, готовясь спустить курок...
# BandaStation: code/modules/projectiles/gun.dm
points-at-s-head-ready-to-pull = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } на голову { CASE($a3, "gen") }, готовясь спустить курок...
# BandaStation: code/modules/projectiles/gun.dm
points-at-your-head-ready-to-pull = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } на вашу голову, готовясь спустить курок...
# BandaStation: code/modules/projectiles/gun.dm
decided-not-to-shoot = { CAPITALIZE(CASE($a1, "nom")) } решает не стрелять.
# BandaStation: code/modules/projectiles/gun.dm
has-decided-to-spare = { CAPITALIZE(CASE($a1, "nom")) } решает пощадить { CASE($a2, "acc") }
# BandaStation: code/modules/projectiles/gun.dm
has-decided-to-spare-your-life = { CAPITALIZE(CASE($a1, "nom")) } решает пощадить вашу жизнь!
# BandaStation: code/modules/projectiles/gun.dm
pulls-the-trigger = { CAPITALIZE(CASE($a1, "nom")) } спускает курок!
# machine draft
you-pull-the-trigger = Вы нажимаете на спуск!
# machine draft
as-you-open-you-see-inside = Открывая { CASE($a1, "acc") }, вы видите внутри { CASE($a2, "acc") }! { $a3 }
