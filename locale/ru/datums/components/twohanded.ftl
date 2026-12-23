# BandaStation: code/datums/components/twohanded.dm
cant-wield = невозможно взять в хват!
# BandaStation: code/datums/components/twohanded.dm
cant-wield-with-both-hands = невозможно взять в хват двумя руками!
# BandaStation: code/datums/components/twohanded.dm
cant-carry-in-one-hand = нельзя взять в одну руку!
# BandaStation: code/datums/components/twohanded.dm
holding-something-in-other-hand = что-то держим в другой руке!
# BandaStation: code/datums/components/twohanded.dm
not-enough-hands = не хватает рук!
# BandaStation: code/datums/components/twohanded.dm
you-dedicate-your-module-to = Вы подключаете ваш модуль к { CASE($a1, "dat") }.
# BandaStation: code/datums/components/twohanded.dm
you-grab-with-both-hands = Вы хватаете { CASE($a1, "acc") } двумя руками.
# BandaStation: code/datums/components/twohanded.dm
you-free-up-your-module = Вы убираете свой модуль.
# BandaStation: code/datums/components/twohanded.dm
you-drop = Вы роняете { CASE($a1, "acc") }.
# BandaStation: code/datums/components/twohanded.dm
you-are-now-carrying-with-one-hand = Вы теперь держите { CASE($a1, "acc") } одной рукой.
# machine draft
wielded = { CASE($a1, "nom") } (двумя руками)
    .gen = { CASE($a1, "gen") } (двумя руками)
    .dat = { CASE($a1, "dat") } (двумя руками)
    .acc = { CASE($a1, "acc") } (двумя руками)
    .ins = { CASE($a1, "ins") } (двумя руками)
    .pre = { CASE($a1, "pre") } (двумя руками)
    .gender = { GENDER($a1) }
# machine draft
offhand = { CASE($a1, "nom") } - вторая рука
    .gen = { CASE($a1, "gen") } - вторая рука
    .dat = { CASE($a1, "dat") } - вторая рука
    .acc = { CASE($a1, "acc") } - вторая рука
    .ins = { CASE($a1, "ins") } - вторая рука
    .pre = { CASE($a1, "pre") } - вторая рука
    .gender = { GENDER($a1) }
# machine draft
your-second-grip-on = Вы придерживаете { CASE($a1, "acc") } второй рукой.
