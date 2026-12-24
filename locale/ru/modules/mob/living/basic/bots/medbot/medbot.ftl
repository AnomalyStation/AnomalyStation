# machine draft
medibot = медбот
    .gen = медбота
    .dat = медботу
    .acc = медбота
    .ins = медботом
    .pre = медботе
    .gender = male
# machine draft
a-little-medical-robot-he-looks-somewhat = Маленький медицинский робот. Выглядит несколько разочарованным.
# machine draft
reagent-synthesis-circuits-shorted = микросхемы синтеза реагентов закорочены
# machine draft
buzzes-oddly = { CAPITALIZE(CASE($a1, "nom")) } странно жужжит!
# machine draft
psych-alert-crewmember-recorded-displayi = ПСИХОЛОГИЧЕСКАЯ ТРЕВОГА: член экипажа { $a1 } замечен в антисоциальном поведении (истязание ботов), место: { $a2 }. Запланируйте психиатрическое освидетельствование.
# machine draft
is-healthy-your-programming-prevents-you = { CAPITALIZE(CASE($a1, "nom")) } здоров{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    }! Ваша программа не позволяет лечить раны тех, у кого меньше { $a2 } ед. { $a3 ->
        [brute] механического урона
        [fire] урона от ожогов
        [toxin] токсического урона
        [oxygen] кислородного урона
       *[total] урона
    }.
# machine draft
is-trying-to-tend-the-wounds-of = { CAPITALIZE(CASE($a1, "nom")) } пытается обработать раны { CASE($a2, "gen") }
# machine draft
is-trying-to-tend-your-wounds = { CAPITALIZE(CASE($a1, "nom")) } пытается обработать ваши раны!
# machine draft
tends-the-wounds-of = { CAPITALIZE(CASE($a1, "nom")) } обрабатывает раны { CASE($a2, "gen") }!
# machine draft
tends-your-wounds = { CAPITALIZE(CASE($a1, "nom")) } обрабатывает ваши раны!
# machine draft
places-tools-back-into = { CAPITALIZE(CASE($a1, "nom")) } убирает инструменты обратно в свой корпус.
# machine draft
is-now-healthy = { CAPITALIZE(CASE($a1, "nom")) } теперь здоров{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    }!
# machine draft
new-knowledge-found-surgical-efficacy-im = Получены новые знания! Эффективность хирургии повышена до { $a1 }%!
# machine draft
error-surgical-efficacy-decreased-to = Ошибка! Эффективность хирургии снижена до { $a1 }%!
# machine draft
phd = { CASE($a1, "nom") }, к. м. н.
    .gen = { CASE($a1, "gen") }, к. м. н.
    .dat = { CASE($a1, "dat") }, к. м. н.
    .acc = { CASE($a1, "acc") }, к. м. н.
    .ins = { CASE($a1, "ins") }, к. м. н.
    .pre = { CASE($a1, "pre") }, к. м. н.
    .gender = { GENDER($a1) }
