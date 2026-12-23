# machine draft
right-clicking-on-your-target-with-an = ЩЁЛКНИТЕ ПРАВОЙ КНОПКОЙ по цели с пустой рукой.
# machine draft
you-can-no-longer-tackle = Вы больше не можете делать подкаты.
# machine draft
youre-too-angry-to-remember-how-to = Вы слишком злы, чтобы вспомнить, как делать захват!
# machine draft
you-need-free-use-of-your-hands = Для броска нужны свободные руки!
# machine draft
you-must-be-standing-to-tackle = Для захвата нужно стоять!
# machine draft
youre-not-ready-to-tackle = Вы не готовы к захвату!
# machine draft
youre-too-off-balance-to-tackle = Вы слишком потеряли равновесие для захвата!
# machine draft
pounce = наскок
# machine draft
leap = прыжок
# machine draft
s-at = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [pounce] набрасывается
        *[leap] прыгает
    } на { CASE($a3, "acc") }!
# machine draft
you-at = Вы { $a1 ->
         [pounce] набрасываетесь
        *[leap] прыгаете
    } на { CASE($a2, "acc") }!
# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [pounce] делает наскок
        *[leap] прыгает
    }!
# machine draft
you = Вы { $a1 ->
         [pounce] делаете наскок
        *[leap] прыгаете
    }!
# machine draft
tackle = захват
# BandaStation: code/datums/components/tackle.dm
s-tackle-is-blocked-by-softening-the = { CAPITALIZE(CASE($a2, "nom")) } блокирует захват { CASE($a1, "gen") }, смягчяя эффект!
# BandaStation: code/datums/components/tackle.dm
your-tackle-is-blocked-by-softening-the = { CAPITALIZE(CASE($a1, "nom")) } блокирует ваш захват, смягчяя эффект!
# BandaStation: code/datums/components/tackle.dm
blocks-s-tackle-attempt-softening-the-ef = { CAPITALIZE(CASE($a1, "nom")) } блокирует попытку захвата { CASE($a2, "gen") }, смягчяя эффект!
# machine draft
lands-a-solid-on-knocking-them-both = { CAPITALIZE(CASE($a1, "nom")) } проводит { $a2 ->
         [pounce] удачный наскок
        *[tackle] удачный захват
    } против { CASE($a3, "gen") }, и оба тяжело падают!
# machine draft
you-land-a-solid-on-knocking-you = Вы проводите { $a1 ->
         [pounce] удачный наскок
        *[tackle] удачный захват
    } против { CASE($a2, "gen") }, и вы оба тяжело падаете!
# machine draft
lands-a-solid-on-you-knocking-you = { CAPITALIZE(CASE($a1, "nom")) } проводит { $a2 ->
         [pounce] удачный наскок
        *[tackle] удачный захват
    } против вас, и вы оба тяжело падаете!
# machine draft
lands-an-expert-on-knocking-down-hard = { CAPITALIZE(CASE($a1, "nom")) } мастерски выполняет { $a2 } против { CASE($a3, "gen") }, сильно сбивая { CASE($a4, "acc") } с ног и приземляясь на ноги с пассивным захватом!
# machine draft
you-land-an-expert-on-knocking-down = Вы мастерски выполняете { CASE($a1, "acc") } против { CASE($a2, "gen") }, сильно сбивая { CASE($a3, "acc") } с ног и приземляясь на ноги с пассивным захватом!
# machine draft
lands-a-on-briefly-staggering-them-both = { CAPITALIZE(CASE($a1, "nom")) } проводит { CASE($a2, "acc") } против { CASE($a3, "gen") }, ненадолго ошеломляя обоих!
# machine draft
you-land-a-on-briefly-staggering-and = Вы наносите { CASE($a1, "acc") } по { CASE($a2, "dat") }, ненадолго шатая { CASE($a3, "acc") } и себя!
# machine draft
lands-a-on-you-briefly-staggering-you = { CAPITALIZE(CASE($a1, "nom")) } проводит { CASE($a2, "acc") } против вас, ненадолго ошеломляя вас обоих!
# machine draft
lands-a-weak-on-briefly-staggering = { CAPITALIZE(CASE($a1, "nom")) } наносит слабый { CASE($a2, "acc") } по { CASE($a3, "dat") }, ненадолго ошеломляя { CASE($a4, "acc") }!
# machine draft
you-land-a-weak-on-briefly-staggering = Вы наносите слабый { CASE($a1, "acc") } по { CASE($a2, "dat") }, ненадолго ошеломляя { CASE($a3, "acc") }!
# machine draft
lands-a-weak-on-you-staggering-you = { CAPITALIZE(CASE($a1, "nom")) } проводит против вас слабый { CASE($a2, "acc") }, заставляя пошатнуться!
# machine draft
lands-a-dreadful-on-briefly-knocking-to = { CAPITALIZE(CASE($a1, "nom")) } наносит ужасный { CASE($a2, "acc") } по { CASE($a3, "dat") }, ненадолго сбивая { CASE($a4, "acc") } с ног!
# machine draft
you-land-a-dreadful-on-briefly-knocking = Вы проводите ужасный { CASE($a1, "acc") } против { CASE($a2, "gen") }, ненадолго сбивая себя с ног!
# machine draft
lands-a-dreadful-on-you-briefly-knocking = { CAPITALIZE(CASE($a1, "nom")) } наносит вам ужасный { CASE($a2, "acc") }, ненадолго сбивая вас с ног!
# machine draft
botches-and-slams-head-into-knocking-sel = { CAPITALIZE(CASE($a1, "nom")) } портит свой { $a3 } и бьётся головой о { CASE($a5, "acc") }, оглушая себя!
# machine draft
you-botch-your-and-slam-your-head = Вы портите свой { CASE($a1, "acc") } и бьётесь головой о { CASE($a2, "acc") }, оглушая себя!
# machine draft
botches-and-slams-head-into-you-knocking = { CAPITALIZE(CASE($a1, "nom")) } портит свой { $a3 } и бьётся головой о вас, оглушая себя!
# machine draft
youre-really-glad-youre-wearing-protecti = Вы очень рады, что на вас защита!
# machine draft
slams-face-first-into-at-an-awkward = { CAPITALIZE(CASE($a1, "nom")) } врезается лицом в { CASE($a2, "acc") } под неудачным углом, перерубая { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } позвоночник с тошнотворным хрустом! Чёртова хрень!
# machine draft
you-slam-face-first-into-at-an = Вы врезаетесь лицом в { CASE($a1, "acc") } под неудачным углом, перерубая позвоночник с тошнотворным хрустом! Чёртова хрень!
# machine draft
slams-skull-first-into-with-a-sound = { CAPITALIZE(CASE($a1, "nom")) } врезается черепом в { CASE($a2, "acc") } со звуком мятой бумаги, обнажая жуткий излом в { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } черепе! Вот дерьмо!
# machine draft
you-slam-skull-first-into-and-your = Вы врезаетесь черепом в { CASE($a1, "acc") }, и ваши чувства наполняет тёплая жижа, заливающая лицо! Ваш череп раскрыт!
# machine draft
you-slam-face-first-into-and-immediately = Вы врезаетесь лицом в { CASE($a1, "acc") } и тут же теряете сознание!
# machine draft
slams-head-first-into-suffering-major-cr = { CAPITALIZE(CASE($a1, "nom")) } врезается головой в { CASE($a2, "acc") }, получая тяжёлую черепно-мозговую травму!
# machine draft
you-slam-head-first-into-and-the = Вы врезаетесь головой в { CASE($a1, "acc") }, и мир взрывается вокруг вас!
# machine draft
slams-hard-into-knocking-senseless = { CAPITALIZE(CASE($a1, "nom")) } с силой врезается в { CASE($a2, "acc") }, оглушая себя!
# machine draft
you-slam-hard-into-knocking-yourself-sen = Вы сильно врезаетесь в { CASE($a1, "acc") } и теряете сознание!
# machine draft
slams-into = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") }!
# machine draft
you-slam-into = Вы врезаетесь в { CASE($a1, "acc") }!
# machine draft
smacks-into-and-shatters-it-shredding-se = { CAPITALIZE(CASE($a1, "nom")) } врезается в { CASE($a2, "acc") } и разбивает { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }, исполосовав себя стеклом!
# machine draft
you-smacks-into-and-shatter-it-shredding = Вы врезаетесь в { CASE($a1, "acc") } и разбиваете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }, исполосовав себя стеклом!
# machine draft
smacks-into-like-a-bug = { CAPITALIZE(CASE($a1, "nom")) } расшибается о { CASE($a2, "acc") }, как жук!
# machine draft
you-smacks-into-like-a-bug = Вы расшибаетесь о { CASE($a1, "acc") }, как жук!
# machine draft
making-a-mess = , устраивая беспорядок
# machine draft
making-a-big-mess = , устраивая огромный беспорядок
# machine draft
making-a-giant-mess = , устраивая огромный беспорядок
# machine draft
making-a-gnarly-mess = , устраивая жуткий беспорядок
# machine draft
making-a-ginormous-mess = , устраивая гигантский беспорядок!
# machine draft
trips-over-and-slams-into-it-face = { CAPITALIZE(CASE($a1, "nom")) } спотыкается о { CASE($a2, "acc") } и врезается в { GENDER($a2) ->
       *[male] него
        [female] неё
        [neuter] него
        [plural] них
    } лицом вперёд{ $a3 }!
# machine draft
you-trip-over-and-slam-into-it = Вы спотыкаетесь о { CASE($a1, "acc") } и врезаетесь в него лицом{ $a2 }!
# machine draft
goes-flying = { CAPITALIZE(CASE($a1, "nom")) } отлетает{ $a2 }!
# machine draft
dangerously-fast = {" "}опасно быстро
# machine draft
you-are-now-able-to-launch-tackles = Теперь вы можете делать захваты в прыжке! Для этого включите режим броска и{" "}
# machine draft
lands-an-expert-on-you-knocking-you = { CAPITALIZE(CASE($a1, "nom")) } мастерски проводит { $a2 } против вас, сильно сбивая вас с ног и удерживая пассивным захватом!
# machine draft
lands-a-monsterly-reckless-on-knocking-b = { CAPITALIZE(CASE($a1, "nom")) } проводит чудовищно безрассудный { $a2 } против { CASE($a3, "gen") }, и оба теряют сознание!
# machine draft
you-land-a-monsterly-reckless-on-knockin = Вы проводите чудовищно безрассудный { $a1 } против { CASE($a2, "gen") }, и вы оба теряете сознание!
# machine draft
lands-a-monsterly-reckless-on-you-knocki = { CAPITALIZE(CASE($a1, "nom")) } проводит чудовищно безрассудный { $a2 } против вас, и вы оба теряете сознание!
# machine draft
lands-a-monster-on-knocking-senseless-an = { CAPITALIZE(CASE($a1, "nom")) } проводит сокрушительный { $a2 } против { CASE($a3, "gen") }, оглушая жертву и применяя агрессивный захват!
# machine draft
you-land-a-monster-on-knocking-senseless = Вы проводите сокрушительный { $a1 } против { CASE($a2, "gen") }, оглушая жертву и применяя агрессивный захват!
# machine draft
lands-a-monster-on-you-knocking-you = { CAPITALIZE(CASE($a1, "nom")) } проводит сокрушительный { $a2 } против вас, оглушая вас и агрессивно прижимая!
# machine draft
slams-face-first-into-with-a-concerning = { CAPITALIZE(CASE($a1, "nom")) } врезается лицом в { CASE($a2, "acc") } с тревожным хлюпаньем и тут же обмякает!
