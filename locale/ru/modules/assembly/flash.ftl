# machine draft
raises-up-to-eyes-and-activates-it-2 = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к глазам и включает... но { WORD($a4) } слеп{ GENDER($a4) ->
         [female] {"а"}
         [neuter] {"о"}
         [plural] {"ы"}
        *[male] {""}
    }!
# machine draft
raises-up-to-eyes-and-activates-it-3 = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к своим глазам и активирует! Похоже на попытку самоубийства!
# machine draft
burns-out = { CAPITALIZE(CASE($a1, "nom")) } перегорает!
# machine draft
emits-a-blinding-light = { CAPITALIZE(CASE($a1, "nom")) } испускает ослепительный свет!
# machine draft
fails-to-blind-with-the-flash = { CAPITALIZE(CASE($a1, "nom")) } не удаётся ослепить { CASE($a2, "acc") } вспышкой!
# machine draft
fails-to-blind-you-with-the-flash = { CAPITALIZE(CASE($a1, "nom")) } не удаётся ослепить вас вспышкой!
# machine draft
fails-to-blind-you = { CAPITALIZE(CASE($a1, "nom")) } не удаётся ослепить вас!
# machine draft
overloads-s-sensors-and-computing-with-t = { CAPITALIZE(CASE($a1, "nom")) } перегружает датчики и вычислительные системы { CASE($a2, "gen") } вспышкой!
# machine draft
you-overload-s-sensors-and-computing-wit = Вы перегружаете датчики и вычислительные системы { CASE($a1, "gen") } вспышкой!
# machine draft
overloads-your-sensors-and-computing = { CAPITALIZE(CASE($a1, "nom")) } перегружает ваши датчики и вычислительные системы!
# machine draft
blinds-with-the-flash = { CAPITALIZE(CASE($a1, "nom")) } ослепляет { CASE($a2, "acc") } вспышкой!
# machine draft
you-blind-with-the-flash = Вы ослепляете { CASE($a1, "acc") } вспышкой!
# machine draft
youre-blinded-by = Вас ослепляет { CASE($a1, "ins") }!
# machine draft
blinds-you-with-the-flash = { CAPITALIZE(CASE($a1, "nom")) } слепит вас вспышкой!
# machine draft
as-you-open-a-very-bright-light = Когда вы открываете { CASE($a1, "acc") }, изнутри бьёт очень яркий свет!
# machine draft
your-photon-projector-implant-overheats = Ваш имплант фотонного проектора перегревается и отключается!
# machine draft
your-photon-projector-is-running-too-hot = Ваш фотонный проектор слишком перегрелся, чтобы использовать его снова так быстро!
# machine draft
is-an-implant-it-cannot-be-unsecured = { CAPITALIZE(CASE($a1, "nom")) } — это имплант! Его нельзя открутить!
# machine draft
emits-a-soothing-light = { CAPITALIZE(CASE($a1, "nom")) } испускает успокаивающий свет...
# machine draft
you-fail-to-hypno-flash = Вам не удаётся загипнотизировать вспышкой { CASE($a1, "acc") }!
# machine draft
such-a-pretty-light = Такой красивый свет...
# machine draft
you-hypno-flash = Вы гипновспышкой бьёте { CASE($a1, "acc") }!
# machine draft
the-light-makes-you-feel-oddly-relaxed = Свет вызывает у вас странное расслабление...
# machine draft
raises-up-to-eyes-and-activates-it = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к глазам и включает... но всё перегорело!
# machine draft
burnt-out = перегоревшая { CASE($a1, "nom") }
    .gen = перегоревшей { CASE($a1, "gen") }
    .dat = перегоревшей { CASE($a1, "dat") }
    .acc = перегоревшую { CASE($a1, "acc") }
    .ins = перегоревшей { CASE($a1, "ins") }
    .pre = перегоревшей { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
