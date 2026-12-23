# machine draft
you-begin-to-wind-up-an-attack = Вы начинаете замахиваться для атаки...
# machine draft
your-attack-was-interrupted = <b>Ваша атака была прервана!</b>
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you-devour-and-a-confluence-of-skill = Вы поглощаете { CASE($a1, "acc") }, и сочетание мастерства и силы гриба усиливает ваши удары! Вам нужно немного времени, чтобы зарядить эти мощные удары.
# machine draft
devours = { CAPITALIZE(CASE($a1, "nom")) } пожирает { CASE($a2, "acc") }.
# machine draft
you-devour = Вы пожираете { CASE($a1, "acc") }.
# machine draft
ed-with-such-inhuman-strength-that-it = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [smash] крушит
        [crack] лупит
       *[punch] бьёт
    } { CASE($a3, "acc") } с такой нечеловеческой силой, что отбрасывает далеко назад!
# machine draft
youre-ed-by-with-such-inhuman-strength = { CAPITALIZE(CASE($a2, "nom")) } { $a1 ->
        [smash] крушит
        [crack] лупит
       *[punch] бьёт
    } вас с такой нечеловеческой силой, что вы отлетаете назад!
# machine draft
you-with-such-inhuman-strength-that-it = Вы { $a1 ->
        [smash] крушите
        [crack] лупите
       *[punch] бьёте
    } { CASE($a2, "acc") } с такой нечеловеческой силой, что отбрасываете далеко назад!
# machine draft
s = атака { CASE($a1, "gen") }
    .gen = атаки { CASE($a1, "gen") }
    .dat = атаке { CASE($a1, "gen") }
    .acc = атаку { CASE($a1, "gen") }
    .ins = атакой { CASE($a1, "gen") }
    .pre = атаке { CASE($a1, "gen") }
    .gender = female
