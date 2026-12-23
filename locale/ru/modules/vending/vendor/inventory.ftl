# machine draft
sold-out-of = { CAPITALIZE(CASE($a1, "nom")) } распродан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-do-not-possess-an-id-to = У вас нет ID-карты для покупки { CASE($a1, "gen") }.
# machine draft
you-are-not-of-legal-age-to = Вы не достигли возраста, нужного для покупки { CASE($a1, "gen") }.
# machine draft
thank-you-for-shopping-with = Спасибо за покупки в { CASE($a1, "pre") }!
# machine draft
you-take-out-of-the-slot = Вы достаёте { CASE($a1, "acc") } из слота.
# machine draft
falls-onto-the-floor = { CAPITALIZE(CASE($a1, "nom")) } падает на пол!
# machine draft
you-do-not-possess-the-funds-to = У вас нет средств на покупку { CASE($a1, "gen") }.
