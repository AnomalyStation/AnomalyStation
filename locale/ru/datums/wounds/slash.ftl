# machine draft
its-leaking-blood-from-a-small = Из маленькой { CASE($a1, "gen") } течёт кровь.
# machine draft
its-leaking-blood-from-a = Из { CASE($a1, "gen") } течёт кровь.
# machine draft
its-leaking-blood-from-a-serious = Из-за серьёзной травмы { CASE($a1, "gen") } течёт кровь!
# machine draft
its-leaking-blood-from-a-major = Из-за серьёзной травмы { CASE($a1, "gen") } течёт кровь!!
# BandaStation: code/datums/wounds/slash.dm
the-flesh-on-this-limb-appears-badly = Кожа на этой конечности выглядит сильно порезанной.
# machine draft
the-cuts-on-are-wrapped-with = Порезы на { CASE($a2, "pre") } обёрнуты{" "}
# BandaStation: code/datums/wounds/burns.dm
nearly-ruined = почти спала
# BandaStation: code/datums/wounds/burns.dm
badly-worn = сильно износилась
# BandaStation: code/datums/wounds/slash.dm
slightly-bloodied = слегка запачкана кровью
# BandaStation: code/datums/wounds/burns.dm
clean = чиста
# machine draft
text = { $a1 }!
# machine draft
text-2 = <B>{ $a1 }</B>
# BandaStation: code/datums/wounds/_wounds.dm
youre-already-interacting-with = Вы уже взаимодействуете с { CASE($a1, "ins") }!
# BandaStation: code/datums/wounds/slash.dm
your-mouth-is-covered-you-cant-lick = Ваш рот закрыт, вы не можете лизать раны { CASE($a1, "gen") }!
# BandaStation: code/datums/wounds/slash.dm
you-cant-lick-wounds-without-a-tongue = Вы не можете лизать раны без языка!
# machine draft
begins-licking-the-wounds-on-s = { CAPITALIZE(CASE($a1, "nom")) } начинает зализывать раны на { CASE($a3, "pre") } { CASE($a2, "gen") }.
# machine draft
you-begin-licking-the-wounds-on-s = Вы начинаете зализывать раны на { CASE($a2, "pre") } { CASE($a1, "gen") }...
# machine draft
begins-to-lick-the-wounds-on-your = { CAPITALIZE(CASE($a1, "nom")) } начинает зализывать раны на { CASE($a2, "pre") }.
# machine draft
licks-the-wounds-on-s = { CAPITALIZE(CASE($a1, "nom")) } зализывает раны на { CASE($a3, "pre") } { CASE($a2, "gen") }.
# machine draft
you-lick-some-of-the-wounds-on = Вы зализываете часть ран на { CASE($a2, "pre") } { CASE($a1, "gen") }
# machine draft
licks-the-wounds-on-your = { CAPITALIZE(CASE($a1, "nom")) } зализывает раны на { GENDER($a2) ->
        [female] вашей
        [neuter] вашем
        [plural] ваших
       *[male] вашем
    } { CASE($a2, "pre") }!
# machine draft
you-successfully-lower-the-severity-of-c = Вы успешно уменьшаете тяжесть порезов { $a1 ->
         [your] на себе
        *[other] { $a1 }
    }.
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
s = { CASE($a1, "gen") }
# machine draft
the-cut-on-your-has = Порез на { GENDER($a1) ->
        [female] вашей
        [neuter] вашем
        [plural] ваших
       *[male] вашем
    } { CASE($a1, "pre") }: раны { $a2 }!
# BandaStation: code/datums/wounds/pierce.dm
healed-up = закрылись
# BandaStation: code/datums/wounds/pierce.dm
stopped-bleeding = перестали кровоточить
# machine draft
begins-aiming-directly-at-s = { CAPITALIZE(CASE($a1, "nom")) } начинает целиться из { CASE($a2, "gen") } прямо в { CASE($a4, "acc") } { CASE($a3, "gen") }...
# machine draft
you-begin-aiming-directly-at = Вы начинаете целиться из { CASE($a1, "gen") } прямо в { CASE($a3, "acc") } у { $a2 }...
# machine draft
the-cuts-on-s-scar-over = Порезы на { CASE($a2, "pre") } { CASE($a1, "gen") } зарубцовываются!
# machine draft
begins-expertly-cauterizing-s-with = { CAPITALIZE(CASE($a1, "nom")) } умело начинает прижигать { CASE($a3, "acc") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
begins-cauterizing-s-with = { CAPITALIZE(CASE($a1, "nom")) } начинает прижигать { CASE($a3, "acc") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-cauterizing-with = Вы начинаете прижигать у { $a1 } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }...
# BandaStation: code/datums/wounds/pierce.dm
bleeding = кровотечений
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
cuts = разрезает
# machine draft
cauterizes-some-of-the-on = { CAPITALIZE(CASE($a1, "nom")) } прижигает часть { $a2 ->
         [cuts] порезов
        *[bleeding] кровотечения
    } на { CASE($a3, "pre") }.
# machine draft
you-cauterize-some-of-the-on = Вы прижигаете часть { $a1 ->
         [cuts] порезов
        *[bleeding] кровотечения
    } на { CASE($a2, "pre") }.
# BandaStation: code/datums/wounds/slash.dm
is-cut-open = покрывается заметными разрезами
# BandaStation: code/datums/wounds/slash.dm
is-ripped-open = обнажает глубокий разрез
# BandaStation: code/datums/wounds/slash.dm
is-torn-open = раскрывается огромной зияющей раной
# BandaStation: code/datums/wounds/slash.dm
is-ruptured = широко раскрывается
# machine draft
you-begin-cauterizing-with-keeping-the-h = Вы начинаете прижигать у { $a1 } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, держа в уме подсказки голограммы...
