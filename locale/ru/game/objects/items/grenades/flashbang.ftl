# machine draft
bang = БАХ
# machine draft
goes-off-in-s-hand = { CAPITALIZE(CASE($a1, "nom")) } срабатывает в руке { CASE($a2, "gen") }{ $a3 }!
# machine draft
blowing-to-bloody-shreds = , разрывая { WORD($a1) } { CASE($a2, "acc") } в кровавые клочья
# machine draft
goes-off-in-your-hand = { CAPITALIZE(CASE($a1, "nom")) } срабатывает в вашей руке{ $a2 }!
# machine draft
blowing-your-to-bloody-shreds = , разрывая { GENDER($a1) ->
        [female] вашу
        [neuter] ваше
        [plural] ваши
       *[male] ваш
    } { CASE($a1, "acc") } в кровавые клочья
# machine draft
the-blast-from-bruises-and-burns-you = Взрыв { CASE($a1, "gen") } ушибает и обжигает вас!
# machine draft
pop = ХЛОП
