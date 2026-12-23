# BandaStation: code/datums/martial/sleeping_carp.dm
violently-twists-s = { CAPITALIZE(CASE($a1, "nom")) } яростно выкручивает { CASE($a3, "acc") } { CASE($a2, "gen") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
violently-twists-your = { CAPITALIZE(CASE($a1, "nom")) } яростно выкручивает вам { CASE($a2, "acc") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-hear-a-sickening-sound-of-bone = Вы слышите мерзкий звук ломающейся кости!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-violently-twist-s = Вы яростно выкручиваете { CASE($a2, "acc") } { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
kicks-square-in-the-chest-sending-them = { CAPITALIZE(CASE($a1, "nom")) } пинает { CASE($a2, "acc") } прямо в грудь, отправляя { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } в полёт!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-are-kicked-square-in-the-chest = { CAPITALIZE(CASE($a1, "nom")) } запустил вас в полёт ударом в грудь!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# BandaStation: code/datums/martial/sleeping_carp.dm
kicks-in-the-head-sending-them-face = { CAPITALIZE(CASE($a1, "nom")) } пинает { CASE($a2, "acc") } в голову, швыряя { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } лицом в пол!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-are-kicked-in-the-head-by = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас по голове, швыряя вас лицом в пол!
# BandaStation: code/datums/martial/sleeping_carp.dm
kicks-in-the-head = { CAPITALIZE(CASE($a1, "nom")) } пинает { CASE($a2, "acc") } в голову!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-are-kicked-in-the-head-by-2 = { CAPITALIZE(CASE($a1, "gen")) } пинает вас по голове!
# BandaStation: code/datums/martial/sleeping_carp.dm
violently-slams-knee-into = { CAPITALIZE(CASE($a1, "nom")) } яростно бьёт коленом { CASE($a3, "acc") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-slam-your-knee-straight-into = Вы бьёте { CASE($a1, "acc") } коленом!
# BandaStation: code/datums/martial/sleeping_carp.dm
carefully-pinch-a-nerve-in-s-neck = { CAPITALIZE(CASE($a1, "nom")) } аккуратно бьёт по нерву на шее { CASE($a2, "gen") }, вырубая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }!
# BandaStation: code/datums/martial/sleeping_carp.dm
pinches-something-in-your-neck-and-you = { CAPITALIZE(CASE($a1, "nom")) } бьёт в какое-то место на вашей шее, выводя вас из сознания!
# BandaStation: code/datums/martial/cqc.dm
snaps-the-neck-of = { CAPITALIZE($a1) } сворачивает шею { CASE($a2, "dat") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
your-neck-is-snapped-by = { CAPITALIZE(CASE($a1, "nom")) } свернул вашу шею!
# BandaStation: code/datums/martial/cqc.dm
you-hear-a-sickening-snap = Вы слышите мерзкий хруст!
# BandaStation: code/datums/martial/cqc.dm
in-a-swift-motion-you-snap-the = Одним быстрым движением вы сворачиваете шею { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-deflect = Вы отражаете { CASE($a1, "acc") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
carefully-dodges-s = { CAPITALIZE(CASE($a1, "nom")) } аккуратно уклоняется от { CASE($a3, "gen") } { CASE($a2, "gen") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-take-great-care-to-remain-untouched = Вы прилагаете значительные усилия чтобы уклониться от { CASE($a2, "gen") } { CASE($a1, "gen") }!
# machine draft
cleanly-avoids-with-incredible-speed = { CAPITALIZE(CASE($a1, "nom")) } чисто уворачивается от { CASE($a2, "gen") } с невероятной скоростью!
# machine draft
you-dodge = Вы уворачиваетесь от { CASE($a1, "gen") }
# BandaStation: code/datums/martial/sleeping_carp.dm
you-club-yourself-over-the-head-with = Вы огреваете себя по голове { CASE($a1, "ins") }.
# BandaStation: code/datums/martial/sleeping_carp.dm
it-would-be-dishonorable-to-attack-a = Было бы бесчестно нападать на врага, пока он не может отбиться.
# machine draft
s-with = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [club] дубасит
        [smack] шлёпает
        [broadside] бьёт плашмя
        [beat] колотит
       *[slam] лупит
    } { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }!
# machine draft
s-you-with = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [club] дубасит
        [smack] шлёпает
        [broadside] бьёт плашмя
        [beat] колотит
       *[slam] лупит
    } вас с помощью { CASE($a3, "gen") }!
# machine draft
you-with = Вы { $a1 ->
        [club] дубасите
        [smack] шлёпаете
        [broadside] бьёте плашмя
        [beat] колотите
       *[slam] лупите
    } { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# BandaStation: code/datums/martial/sleeping_carp.dm
collapses = { CAPITALIZE($a1) } падает!
# BandaStation: code/datums/martial/sleeping_carp.dm
your-legs-give-out = Ваши ноги подкашиваются!
# BandaStation: code/datums/martial/sleeping_carp.dm
delivers-a-heavy-hit-to-s-head = { CAPITALIZE(CASE($a1, "nom")) } наносит сокрушительный удар голове { CASE($a2, "gen") }, вырубая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }!
# BandaStation: code/datums/martial/boxing.dm
youre-knocked-unconscious-by = Вас вырубает { $a1 }!
# BandaStation: code/datums/martial/sleeping_carp.dm
you-deliver-a-heavy-hit-to-s = Вы наносите сокрушительный удар голове { CASE($a1, "gen") }, вырубая { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }!
# machine draft
effortlessly-swats-aside-can-block-bulle = { CAPITALIZE(CASE($a1, "nom")) } без труда отбивает { CASE($a2, "acc") }! { CAPITALIZE(WORD($a3)) } { GENDER($a3) ->
        [female] умеет
        [neuter] умеет
        [plural] умеют
       *[male] умеет
    } отбивать пули голыми руками!
# machine draft
s-grab = захват { CASE($a1, "gen") }
    .gen = захвата { CASE($a1, "gen") }
    .dat = захвату { CASE($a1, "gen") }
    .acc = захват { CASE($a1, "gen") }
    .ins = захватом { CASE($a1, "gen") }
    .pre = захвате { CASE($a1, "gen") }
    .gender = male
