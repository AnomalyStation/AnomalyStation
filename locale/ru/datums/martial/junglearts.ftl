# machine draft
s-tail-down-to-the-ground = { CAPITALIZE(CASE($a1, "nom")) } хвостом валит { CASE($a3, "acc") } на землю!
# machine draft
your-body-twists-as-youre-to-the = Ваше тело скручивается, когда { CASE($a2, "nom") } хвостом тащит вас на землю!
# machine draft
you-hear-a-snap-followed-by-a = Вы слышите хруст, а затем глухой удар!
# machine draft
you-latch-your-tail-to-them-to = Вы обхватываете { CASE($a1, "acc") } хвостом и тащите на землю!
# machine draft
s-tail-in-one-quick-motion = { CAPITALIZE(CASE($a1, "nom")) } одним быстрым движением хлещет { CASE($a3, "acc") } хвостом!
# machine draft
you-feel-a-sharp-sting-as-youre = Вы чувствуете резкую жгучую боль: { CASE($a2, "nom") } хлещет вас!
# machine draft
you-hear-a-sharp-whipping-noise = Вы слышите резкий хлёсткий звук!
# machine draft
in-one-motion-you-quickly = Одним движением вы быстро хлещете { CASE($a2, "acc") }!
# machine draft
s-violently = { CAPITALIZE(CASE($a1, "nom")) } яростно { $a2 ->
        [chomp] кусает
        [gnaw] грызёт
       *[chew] жуёт
    } { CASE($a3, "acc") }!
# machine draft
youre-viciously-ed-by = { CAPITALIZE(CASE($a2, "nom")) } злобно { $a1 ->
        [chomp] кусает
        [gnaw] грызёт
       *[chew] жуёт
    } вас!
# machine draft
you-hear-a-violent-gnawing-sound = Вы слышите яростный грызущий звук!
# machine draft
you-with-vicious-force = Вы со злобной силой { $a1 ->
        [chomp] кусаете
        [gnaw] грызёте
       *[chew] жуёте
    } { CASE($a2, "acc") }!
# machine draft
s = атака { CASE($a1, "gen") }
    .gen = атаки { CASE($a1, "gen") }
    .dat = атаке { CASE($a1, "gen") }
    .acc = атаку { CASE($a1, "gen") }
    .ins = атакой { CASE($a1, "gen") }
    .pre = атаке { CASE($a1, "gen") }
    .gender = female
