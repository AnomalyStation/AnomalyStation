# machine draft
spins-s-chamber = { CAPITALIZE(CASE($a1, "nom")) } прокручивает барабан { CASE($a2, "gen") }.
# machine draft
you-spin-s-chamber = Вы прокручиваете барабан { CASE($a1, "gen") }.
# machine draft
chamber-spun = барабан прокручен
# machine draft
how-long-will-you-pause-before-pulling = Как долго вы будете медлить перед спуском курка (секунды)?
# machine draft
do-you-feel-lucky = Чувствуете удачу?
# machine draft
youre-going-to-pause-second-before-pulli = { $a1 ->
        [0] Вы собираетесь сделать паузу в 0 секунд перед спуском курка... Удачи
        [one] Вы собираетесь сделать паузу в { $a1 } секунду перед спуском курка.
        [few] Вы собираетесь сделать паузу в { $a1 } секунды перед спуском курка.
        [many] Вы собираетесь сделать паузу в { $a1 } секунд перед спуском курка.
       *[other] Вы собираетесь сделать паузу в { $a1 } секунды перед спуском курка.
    }
# machine draft
tries-to-fire-aimed-at-something-else = { CAPITALIZE(CASE($a1, "nom")) } пытается выстрелить из { CASE($a2, "gen") }, нацеленного на что-то другое, но лишь выглядит идиотом.
# machine draft
you-need-to-spin-s-chamber-first = Сначала нужно прокрутить барабан { CASE($a1, "gen") }!
# machine draft
what-a-horrible-night-to-have-a = Какая ужасная ночь... чтобы быть проклятым!
# machine draft
you-need-to-be-holding-the-gun-2 = Чтобы стрелять, нужно держать оружие!
# machine draft
aims-at = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } себе в { CASE($a4, "acc") }...
# machine draft
you-aim-at-your = Вы направляете { CASE($a1, "acc") } себе в { CASE($a2, "acc") }...
# machine draft
loses-nerve-and-puts-down = { CAPITALIZE(CASE($a1, "nom")) } теряет самообладание и опускает { CASE($a3, "acc") }.
# machine draft
you-lose-your-nerve-and-put-down = Вы теряете самообладание и опускаете { CASE($a1, "acc") }.
# machine draft
you-hear-a-click = Вы слышите щелчок!
# machine draft
aims-at-as-it-goes-off = { CAPITALIZE(CASE($a1, "nom")) }{ $a2 } направляет { CASE($a3, "acc") } себе в { CASE($a5, "acc") }, и тут происходит выстрел!
# machine draft
you-aim-at-your-as-it-goes = Вы{ $a1 } направляете { CASE($a2, "acc") } себе в { CASE($a3, "acc") }, и тут происходит выстрел!{ $a4 }
# machine draft
you-hear-a-grunt = Вы слышите кряхтение{ $a1 }!
# machine draft
s-soul-is-captured-by = Душа { CASE($a1, "gen") } захвачена { CASE($a2, "ins") }!
# machine draft
youve-lost-the-gamble-your-soul-is = Вы проиграли пари! Ваша душа потеряна!
# machine draft
is-punished-for-trying-to-cheat-the = { CAPITALIZE(CASE($a1, "nom")) } наказан за попытку обмануть игру!
# machine draft
youve-lost-the-gamble-not-only-is = Вы проиграли пари! Мало того, что ваша душа потеряна, её ещё и уносят за попытку обмануть смерть!
# machine draft
somehow-manages-to-shoot-self-in-the = { CAPITALIZE(CASE($a1, "nom")) } каким-то образом умудряется выстрелить себе в лицо!
# machine draft
you-somehow-shoot-yourself-in-the-face = Вы каким-то образом стреляете себе в лицо! Как, чёрт возьми?!
# machine draft
you-need-to-be-holding-the-gun = Нужно держать оружие в руках, чтобы определить длину паузы!
# machine draft
s-anti-combat-mechanism-prevents-you-fro = Антибоевой механизм { CASE($a1, "gen") } не даёт вам стрелять ни в кого, кроме себя!
# machine draft
russian-roulette-is-stressful-enough-wit = Русская рулетка и без того достаточно нервное занятие, чтобы ещё сосредотачиваться на телекинезе!
# machine draft
points-at-pulls-the-trigger-and-nothing = { CAPITALIZE(CASE($a1, "nom")) }{ $a2 } направляет { CASE($a3, "acc") } себе в { CASE($a5, "acc") }, спускает курок и... ничего не происходит!
# machine draft
you-point-at-your-pull-the-trigger = Вы{ $a1 } направляете { CASE($a2, "acc") } себе в { CASE($a3, "acc") }, спускаете курок и... ничего не происходит!
# machine draft
of-those-are-live-rounds = { $a1 ->
        [None] Боевых патронов среди них нет.
       *[other] Из них боевых патронов: { $a1 }.
    }
# machine draft
it-can-be-spun-with = Барабан можно прокрутить: <b>Альт-клик</b>.
# machine draft
you-can-change-length-of-your-pause = Длину паузы перед спуском курка можно изменить: <b>Alt + правый клик</b>.
# machine draft
cowardly = {" "}трусливо
# machine draft
everything-suddenly-goes-black = {" "}<b>Всё вдруг погружается во тьму.</b>
# machine draft
followed-by-a-thud = , а следом глухой удар
