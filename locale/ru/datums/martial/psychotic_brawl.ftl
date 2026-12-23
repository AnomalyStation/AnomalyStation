# BandaStation: code/datums/martial/cqc.dm
violently-grabs = { CAPITALIZE($a1) } яростно хватает { CASE($a2, "acc") }!
# machine draft
youre-violently-grabbed-by = { CAPITALIZE(CASE($a1, "nom")) } грубо хватает вас!
# BandaStation: code/datums/martial/cqc.dm
you-hear-sounds-of-aggressive-fondling = Вы слышите звуки яростной борьбы!
# BandaStation: code/datums/martial/cqc.dm
you-violently-grab = Вы яростно хватаете { CASE($a1, "acc") }!
# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a3, "acc") } головой!
# machine draft
youre-ed-by = { CAPITALIZE(CASE($a2, "nom")) } бьёт вас головой!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you = Вы бьёте { CASE($a2, "acc") } головой!
# machine draft
s-with-such-inhuman-strength-that-it = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [kick] пинает
        [slam] швыряет
       *[hit] бьёт
    } { CASE($a3, "acc") } с такой нечеловеческой силой, что отбрасывает далеко назад!
# machine draft
youre-ed-by-with-such-inhuman-strength = { CAPITALIZE(CASE($a2, "nom")) } { $a1 ->
        [kick] пинает
        [slam] швыряет
       *[hit] бьёт
    } вас с такой нечеловеческой силой, что вы отлетаете назад!
# machine draft
you-with-such-inhuman-strength-that-it = Вы { $a1 ->
        [kick] пинаете
        [slam] швыряете
       *[hit] бьёте
    } { CASE($a2, "acc") } с такой нечеловеческой силой, что отбрасываете далеко назад!
# machine draft
s-grab = захват { CASE($a1, "gen") }
    .gen = захвата { CASE($a1, "gen") }
    .dat = захвату { CASE($a1, "gen") }
    .acc = захват { CASE($a1, "gen") }
    .ins = захватом { CASE($a1, "gen") }
    .pre = захвате { CASE($a1, "gen") }
    .gender = male
# machine draft
s-2 = атака { CASE($a1, "gen") }
    .gen = атаки { CASE($a1, "gen") }
    .dat = атаке { CASE($a1, "gen") }
    .acc = атаку { CASE($a1, "gen") }
    .ins = атакой { CASE($a1, "gen") }
    .pre = атаке { CASE($a1, "gen") }
    .gender = female
